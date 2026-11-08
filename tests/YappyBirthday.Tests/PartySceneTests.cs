using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Secret;

namespace YappyBirthday.Tests;

/// <summary>
/// sceneParty.js and keypad.js driven from Enter step by step (seeded Random, fake sound backend, fake code checker),
/// in the GameLoop order (scene Update, sound Update, ApplyPendingChange). "Step N" is the Nth Update after Enter.
/// Expectations are computed here from the JS formulas with the same double step arithmetic. Codes and messages are
/// made up ("1234", "4071", "test message").
/// </summary>
public class PartySceneTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    // castle_height, castle_end_height (sceneParty.js:22, 29).
    private const double CastleH = 512.0 * (644.0 / 630.0);
    private const double CastleEndH = 256.0 * (644.0 / 630.0);

    // keypad.js:28-31.
    private static readonly double[] KX0 = [0.1, 0.4, 0.64];
    private static readonly double[] KX1 = [0.36, 0.61, 0.9];
    private static readonly double[] KY0 = [0.1, 0.3, 0.52, 0.73];
    private static readonly double[] KY1 = [0.27, 0.49, 0.71, 1.0];

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private static double Quadin(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary>A double count after <paramref name="n"/> additions of the widened step, clamped (&gt;) to <paramref name="d"/>.</summary>
    private static double CountAfter(int n, double d)
    {
        var count = 0.0;
        for (var i = 0; i < n; i++)
        {
            count += FixedStepClock.StepSeconds;
            if (count > d)
            {
                count = d;
            }
        }

        return count;
    }

    /// <summary>A left release with the mouse at window pixel (<paramref name="x"/>, <paramref name="y"/>).</summary>
    private static StepInputState Release(float x, float y, bool overWindow = true) =>
        new(false, true, false, false, false, false, new Vector2(x, y), overWindow);

    private static List<SpriteRequest> Tex(StepDrawList d, string tex) =>
        d.Requests.OfType<SpriteRequest>().Where(q => q.Tex == tex).ToList();

    private static List<TextRequest> Texts(StepDrawList d) => d.Requests.OfType<TextRequest>().ToList();

    private static TextRequest CodeText(string text, float r, float g, float b) =>
        new(false, text, "bubblegum_32", 32f, 0f, 174f, 0.1f, Justify.Centre, r, g, b, 1f);

    private sealed class Harness
    {
        private readonly SceneManager _scenes;
        private readonly List<(int Step, string Name)> _plays = [];
        private int _seenCalls;

        public Harness(ICodeChecker checker, int seed = 31337)
        {
            Sound = new SoundManager(Backend);
            SoundTable.LoadAll(Sound, "/any");
            Sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
            Party = new PartyScene(Sound, Sprites, new Random(seed), checker);
            _scenes = new SceneManager([Party]);

            // As the Game leaves it (sceneGame.js:116): toejam_2 fading 0.9 → 0 over 3 s.
            Sound.Fade("toejam_2", 0.9f, 0f, 3000f);
            Party.Enter();
            CollectPlays();
        }

        public FakeSoundBackend Backend { get; } = new();

        public SoundManager Sound { get; }

        public SpriteBatch Sprites { get; }

        public PartyScene Party { get; }

        public int Step { get; private set; }

        public PartyStage StageBefore { get; private set; }

        public KeypadStage KeypadStageBefore { get; private set; }

        public StepDrawList Next(StepInputState input = default)
        {
            Step++;
            StageBefore = Party.Stage;
            KeypadStageBefore = Party.KeypadStage;
            var draw = new StepDrawList();
            Party.Update(new StepContext(input, draw, _scenes));
            Sound.Update(FixedStepClock.StepSeconds);
            _scenes.ApplyPendingChange();
            CollectPlays();
            return draw;
        }

        /// <summary>The steps on which <paramref name="name"/> was played (0 = Enter).</summary>
        public int[] PlaySteps(string name) => _plays.Where(p => p.Name == name).Select(p => p.Step).ToArray();

        public string[] PlaysOn(int step) => _plays.Where(p => p.Step == step).Select(p => p.Name).ToArray();

        private void CollectPlays()
        {
            for (; _seenCalls < Backend.Calls.Count; _seenCalls++)
            {
                var call = Backend.Calls[_seenCalls];
                if (call.StartsWith("Play:", StringComparison.Ordinal))
                {
                    _plays.Add((Step, call["Play:".Length..]));
                }
            }
        }
    }

    private static void AssertBackgrounds(StepDrawList d, float a)
    {
        Assert.Equal(new SpriteRequest(false, "keypad", 0f, -50f, 258f, 289f, 0f, 0.2f, a, a, a, a, 0f, 0f, 1f, 1f),
            Assert.Single(Tex(d, "keypad")));
        Assert.Equal(new SpriteRequest(false, "code", 0f, 174f, 398f, 135f, 0f, 0.2f, a, a, a, a, 0f, 0f, 1f, 1f),
            Assert.Single(Tex(d, "code")));
    }

    private static void AssertNoStop(Harness h) =>
        Assert.DoesNotContain(h.Backend.Calls, c => c.StartsWith("Stop:", StringComparison.Ordinal));

    [Fact]
    public void Constructor_TakesNoCamera_Q14()
    {
        var ctor = Assert.Single(typeof(PartyScene).GetConstructors());
        Assert.Equal(
            new[] { typeof(SoundManager), typeof(SpriteBatch), typeof(Random), typeof(ICodeChecker) },
            ctor.GetParameters().Select(p => p.ParameterType));
    }

    [Fact]
    public void Enter_InitSettings()
    {
        var h = new Harness(new FakeCodeChecker("4071"));
        var p = h.Party;

        Assert.Equal("Party", p.Name);
        Assert.Equal((PartyStage.IntroTalking, 0.0, false), (p.Stage, p.Count, p.Done));
        Assert.Equal(BubbleSide.Right, p.Bubble.Side);
        Assert.Equal(new[] { "Hurray! Party Time!", "Happy Birthday Yaping!" }, p.Bubble.Lines.Select(l => l.Text));
        Assert.Equal(new[] { 0 }, h.PlaySteps("bbboys"));
        Assert.Equal(new[] { 0 }, h.PlaySteps("talking_cy"));
        Assert.Equal("", p.Keypad.InputCode);

        // sceneParty.js:75-77.
        Assert.Equal((4.0, -98.0), (p.Particles.PixelsToMetres, p.Particles.Gravity));

        // sceneParty.js:78-79.
        Assert.Equal((true, 4.0, -98.0, 10, 25.0),
            (p.Explosions.IsFace, p.Explosions.PixelsToMetres, p.Explosions.Gravity, p.Explosions.NumDust,
                p.Explosions.Dimension));

        // sceneParty.js:80-99.
        var f = p.Fireworks;
        Assert.Equal((0.0, -146.0, -100.0, 100.0, 300.0, 200.0),
            (f.OriginX, f.OriginY, f.TargetLeft, f.TargetTop, f.TargetRight, f.TargetBottom));
        Assert.Equal((4.0, false, 25.0, 1.2, 1.9, 0.1, -98.0),
            (f.PixelsToMetres, f.IsBackground, f.FwLen, f.BurnTime, f.TotalTime, f.Chance, f.Gravity));
        Assert.Equal(0.9, f.DrawDepth, 12);
        Assert.Equal((300.0, 800.0), (f.ExploMinV, f.ExploMaxV));
        Assert.Equal(10.0, FireworkManager.ExploMaxRot);

        // Exit stops nothing.
        p.Exit();
        AssertNoStop(h);
    }

    [Fact]
    public void Timeline_Steps1To1967()
    {
        var h = new Harness(new FakeCodeChecker("4071"));
        var dropEnd = double.NaN;
        var firstHbyap = -1;

        while (h.Step < 1967)
        {
            var d = h.Next();
            var n = h.Step;

            if (n == 1)
            {
                // toejam_2's fade (started before Enter) is still running: the Party does not touch it.
                Assert.True(h.Sound.IsFading("toejam_2"));
            }

            var cy = Tex(d, "cy-introface");
            var sb = Tex(d, "sb-introface");
            var bubble = Tex(d, "speechbubble");
            var castle = Tex(d, "castle");
            var hbyap = Tex(d, "hbyap");
            var rockets = Tex(d, "firework");

            if (n <= 816)
            {
                // intro_talking (sceneParty.js:339-402).
                Assert.Equal(PartyStage.IntroTalking, h.StageBefore);
                var f = CountAfter(n, 16.0) / 16.0;
                var c = Assert.Single(castle);
                Near(600.0 + (Quadin(f) * (-46.0 - 600.0)), c.Y, 1e-3);
                Assert.Equal((float)PartyScene.CastleDropY(f), c.Y);
                Assert.Equal((0f, 512f, (float)CastleH, 0.8f, 1f), (c.X, c.W, c.H, c.Depth, c.A));

                // CY: x 254, final y −132, start y −535.2, depth_game_heads 0.3 (mainScreen.js:23).
                // Brown: x −244, final y −144, start y −518.4, depth_th_heads 0.6 (mainScreen.js:20).
                const double cyStart = -535.2, cyFinal = -132.0, sbStart = -518.4, sbFinal = -144.0;
                if (n <= 815)
                {
                    var q = Assert.Single(cy);
                    Assert.Equal((254f, 242f, 336f, 0.3f), (q.X, q.W, q.H, q.Depth));
                }

                if (n >= 192 && n <= 815)
                {
                    var q = Assert.Single(sb);
                    Assert.Equal((-244f, 262f, 312f, 0.6f), (q.X, q.W, q.H, q.Depth));
                }

                if (n <= 95)
                {
                    // Eased at the call and again inside draw_cy_in, as written.
                    Near(cyStart + (Quadin(Quadin(f / 0.1)) * (cyFinal - cyStart)), cy[0].Y, 1e-3);
                    Assert.Empty(sb);
                    Assert.Empty(bubble);
                }
                else if (n <= 191)
                {
                    Near(cyFinal, cy[0].Y, 1e-3);
                    Assert.Single(bubble);
                    Assert.Empty(sb);
                }
                else if (n <= 287)
                {
                    Near(cyFinal, cy[0].Y, 1e-3);
                    Near(sbStart + (Quadin(Quadin((f - 0.2) / 0.1)) * (sbFinal - sbStart)), sb[0].Y, 1e-3);
                    Assert.Empty(bubble);
                }
                else if (n <= 671)
                {
                    Near(cyFinal, cy[0].Y, 1e-3);
                    Near(sbFinal, sb[0].Y, 1e-3);
                    Assert.Single(bubble);
                }
                else if (n <= 815)
                {
                    var g = Quadin(1.0 - ((f - 0.7) / 0.15));
                    Near(cyStart + (Quadin(g) * (cyFinal - cyStart)), cy[0].Y, 1e-3);
                    Near(sbStart + (Quadin(g) * (sbFinal - sbStart)), sb[0].Y, 1e-3);
                    Assert.Empty(bubble);
                }
                else
                {
                    // Step 816: the last intro_talking step; the castle has not finished its drop (Q23).
                    Assert.Empty(cy);
                    Assert.Empty(sb);
                    Assert.Empty(bubble);
                    Near(-31.47, c.Y, 0.01);
                    Assert.Equal((PartyStage.StartOfFireworks, 0.0), (h.Party.Stage, h.Party.Count));
                    dropEnd = h.Party.CastleDropEndY;
                    Assert.Equal(PartyScene.CastleDropY(f), dropEnd);
                }

                if (n < 816)
                {
                    Assert.Equal(PartyStage.IntroTalking, h.Party.Stage);
                }
            }
            else
            {
                Assert.Empty(cy);
                Assert.Empty(sb);
                Assert.Empty(bubble);
            }

            if (n >= 817 && n <= 936)
            {
                // start_of_fireworks (sceneParty.js:301-337), Q23: the base eases from the drop's end.
                Assert.Equal(PartyStage.StartOfFireworks, h.StageBefore);
                var c = Assert.Single(castle);
                var (w, hh, _, y) = PartyScene.CastleShrink(CountAfter(n - 816, 2.0) / 2.0, dropEnd);
                Assert.Equal(((float)w, (float)hh, (float)y, 0f, 0.8f), (c.W, c.H, c.Y, c.X, c.Depth));
                if (n == 817)
                {
                    Near(507.75, c.W, 0.01);
                    Near(-33.88, c.Y, 0.01);
                }

                Assert.Equal(n == 936 ? PartyStage.Fireworks : PartyStage.StartOfFireworks, h.Party.Stage);
            }

            if (n <= 936)
            {
                Assert.Empty(rockets);
                Assert.Empty(hbyap);
            }

            if (n >= 937 && n <= 1836)
            {
                // fireworks (sceneParty.js:228-299).
                Assert.Equal(PartyStage.Fireworks, h.StageBefore);
                var c = Assert.Single(castle);
                Assert.Equal((0f, 256f, (float)CastleEndH, 0.8f), (c.X, c.W, c.H, c.Depth));
                Near(-176.844, c.Y, 1e-3);
                Near(261.689, c.H, 1e-3);
                Assert.Equal((float)(-46.0 - (0.5 * CastleH) + (0.5 * CastleEndH)), c.Y);

                // The fireworks' Update runs after the stage's draws.
                var castleIndex = d.Requests.ToList().FindIndex(r => r is SpriteRequest { Tex: "castle" });
                var rocketIndices = d.Requests.Select((r, i) => (r, i))
                    .Where(t => t.r is SpriteRequest { Tex: "firework" }).Select(t => t.i);
                Assert.All(rocketIndices, i => Assert.True(i > castleIndex));

                var fraction = CountAfter(n - 936, 15.0) / 15.0;
                if (fraction > 0.5)
                {
                    var fr = (fraction - 0.5) / 0.5;
                    var ff = fr <= 0.2 ? Quadin(fr / 0.2) : fr > 0.8 ? Quadin((1.0 - fr) / 0.2) : 1.0;
                    var q = Assert.Single(hbyap);
                    var o = (float)ff;
                    Assert.Equal(new SpriteRequest(false, "hbyap", 0f, 100f, 600f, 380f, 0f, 0.2f, o, o, o, o, 0f, 0f, 1f, 1f), q);
                    if (firstHbyap < 0)
                    {
                        firstHbyap = n;
                    }

                    if (n >= 1476 && n <= 1745)
                    {
                        Assert.Equal(1f, q.A);
                    }

                    if (n == 1746)
                    {
                        // The fade-out branch starts here (fr > 0.8); its alpha is 1 − 2e-13, a float 1.
                        Assert.True(fr > 0.8 && ff < 1.0);
                    }

                    if (n >= 1747)
                    {
                        Assert.True(q.A < 1f, $"step {n}: {q.A}");
                    }
                }
                else
                {
                    Assert.Empty(hbyap);
                }

                Assert.Equal(n == 1836 ? PartyStage.Keypad : PartyStage.Fireworks, h.Party.Stage);
            }

            if (n >= 1837)
            {
                // Q16 kept: the castle and rockets in flight vanish at the keypad.
                Assert.Empty(castle);
                Assert.Empty(rockets);
                Assert.Empty(hbyap);
                Assert.Equal(PartyStage.Keypad, h.StageBefore);
                Assert.Equal(PartyStage.Keypad, h.Party.Stage);
            }

            if (n >= 1837 && n <= 1896)
            {
                // keypad IN (sceneParty.js:176-190).
                Assert.Equal(KeypadStage.In, h.KeypadStageBefore);
                AssertBackgrounds(d, (float)Quadin(CountAfter(n - 1836, 1.0) / 1.0));
                Assert.Empty(Tex(d, "keypad_light"));
                Assert.Equal(n == 1896 ? KeypadStage.Entry : KeypadStage.In, h.Party.KeypadStage);
            }

            if (n >= 1897)
            {
                Assert.Equal(KeypadStage.Entry, h.KeypadStageBefore);
                AssertBackgrounds(d, 1f);
                Assert.Equal(12, Tex(d, "keypad_light").Count);
                Assert.Empty(Texts(d));
            }

            if (n < 1837)
            {
                Assert.Empty(Tex(d, "keypad"));
                Assert.Empty(Tex(d, "code"));
            }
        }

        Assert.Equal(1386, firstHbyap);
        Assert.Equal(new[] { 0 }, h.PlaySteps("bbboys"));
        Assert.Equal(new[] { 0 }, h.PlaySteps("talking_cy"));
        Assert.Equal(new[] { 192 }, h.PlaySteps("talking_brown"));

        // Loud launches only, and only in the fireworks stage.
        var launches = h.PlaySteps("firework_launch");
        Assert.NotEmpty(launches);
        Assert.All(launches, s => Assert.InRange(s, 937, 1836));
        Assert.Empty(h.PlaySteps("firework_launch_quiet"));
        Assert.Empty(h.PlaySteps("firework_pop_1_quiet"));
        Assert.Empty(h.PlaySteps("firework_pop_2_quiet"));
        AssertNoStop(h);
    }

    /// <summary>Runs to step 1906, keying 1, 2, 3, 4, backspace, 4, submit on steps 1900–1906.</summary>
    private static Harness EnterCode(ICodeChecker checker)
    {
        var fake = checker as FakeCodeChecker;
        var h = new Harness(checker);
        while (h.Step < 1899)
        {
            h.Next();
        }

        Assert.Equal((PartyStage.Keypad, KeypadStage.Entry), (h.Party.Stage, h.Party.KeypadStage));

        // "1", "2", "3", "4", backspace, "4", submit (window pixels, as the reference frames' clicks).
        (float X, float Y)[] presses = [(330, 259), (401, 259), (470, 259), (330, 320), (330, 455), (330, 320), (470, 455)];
        string[] codes = ["1", "12", "123", "1234", "123", "1234", "1234"];
        for (var i = 0; i < presses.Length; i++)
        {
            var d = h.Next(Release(presses[i].X, presses[i].Y));
            var n = h.Step;
            Assert.Equal(1900 + i, n);
            Assert.Equal(codes[i], h.Party.Keypad.InputCode);
            AssertBackgrounds(d, 1f);
            Assert.Equal(12, Tex(d, "keypad_light").Count);

            if (n == 1900)
            {
                Assert.Equal((float)(1.0 - S), Tex(d, "keypad_light")[0].A);
            }

            if (n == 1905)
            {
                Assert.Equal(CodeText("1234", 1f, 1f, 1f), Assert.Single(Texts(d)));
                Assert.Equal((float)(1.0 - S), Tex(d, "keypad_light")[3].A);
            }

            if (n == 1906)
            {
                Assert.Equal(KeypadStage.Checking, h.Party.KeypadStage);
                Assert.NotNull(h.Party.PendingCheck);
                if (fake != null)
                {
                    Assert.Equal(1, fake.BeginCount);
                    Assert.Equal("1234", fake.LastCode);
                }

                Assert.Equal(CodeText("1234", 1f, 1f, 1f), Assert.Single(Texts(d)));
            }
            else
            {
                Assert.Equal(KeypadStage.Entry, h.Party.KeypadStage);
                if (fake != null)
                {
                    Assert.Equal(0, fake.BeginCount);
                }
            }
        }

        Assert.Equal(new[] { 1900, 1901, 1902, 1903, 1904, 1905 }, h.PlaySteps("keypad_beep"));
        Assert.Equal(new[] { 1906 }, h.PlaySteps("select"));
        return h;
    }

    [Fact]
    public void Keypad_WrongCode_ClearsAndShowsWrong_NoBlackStep_Q22_Q15()
    {
        var checker = new FakeCodeChecker("4071");
        var h = EnterCode(checker);

        // Step 1907: the result is acted on before the step's draws, and the keypad is drawn (not black, Q22).
        var d = h.Next();
        Assert.Equal(KeypadStage.Checking, h.KeypadStageBefore);
        Assert.Equal(new[] { 1907 }, h.PlaySteps("boo"));
        Assert.Empty(h.PlaySteps("cheer"));
        Assert.Equal(KeypadStage.Entry, h.Party.KeypadStage);
        Assert.Equal("", h.Party.Keypad.InputCode);
        Assert.True(h.Party.Keypad.ShowWrongCode);
        Assert.Null(h.Party.PendingCheck);
        Assert.Null(h.Party.OpenedMessage);
        AssertBackgrounds(d, 1f);
        Assert.Equal(12, Tex(d, "keypad_light").Count);
        Assert.Equal(CodeText("wrong code", 1f, 0f, 0f), Assert.Single(Texts(d)));

        // The next digit removes "wrong code".
        d = h.Next(Release(470, 259));
        Assert.Equal(new[] { "keypad_beep" }, h.PlaysOn(1908));
        Assert.Equal("3", h.Party.Keypad.InputCode);
        Assert.False(h.Party.Keypad.ShowWrongCode);
        Assert.Equal(CodeText("3", 1f, 1f, 1f), Assert.Single(Texts(d)));
        Assert.Equal(1, checker.BeginCount);
        AssertNoStop(h);
    }

    [Fact]
    public void Keypad_RightCode_CheerExitToFinalMessage()
    {
        var checker = new FakeCodeChecker("1234");
        var h = EnterCode(checker);

        var d = h.Next();
        Assert.Equal(1907, h.Step);
        Assert.Equal(new[] { 1907 }, h.PlaySteps("cheer"));
        Assert.Empty(h.PlaySteps("boo"));
        Assert.Equal((KeypadStage.Exit, 0.0), (h.Party.KeypadStage, h.Party.Count));
        Assert.Equal(FakeCodeChecker.Message, h.Party.OpenedMessage);
        Assert.Null(h.Party.PendingCheck);
        AssertBackgrounds(d, 1f);

        while (h.Step < 1967)
        {
            d = h.Next();
            var n = h.Step;
            Assert.Equal(KeypadStage.Exit, h.KeypadStageBefore);
            AssertBackgrounds(d, (float)(1.0 - Quadin(CountAfter(n - 1907, 1.0) / 1.0)));
            Assert.Empty(Tex(d, "keypad_light"));
            Assert.Empty(Texts(d));
            if (n < 1967)
            {
                Assert.Equal((PartyStage.Keypad, false), (h.Party.Stage, h.Party.FinalFirstStart));
            }
        }

        Assert.Equal((PartyStage.FinalMessage, 0.0, true), (h.Party.Stage, h.Party.Count, h.Party.FinalFirstStart));

        // final_message's first step is init (P5b): it sets the scroll up and draws nothing, so only explosions and
        // particles draw.
        d = h.Next();
        Assert.Equal(PartyStage.FinalMessage, h.StageBefore);
        Assert.Empty(Texts(d));
        Assert.All(d.Requests.OfType<SpriteRequest>(), q => Assert.Contains(q.Tex, new[] { "star-large", "bg_particle" }));
        Assert.Equal(1, checker.BeginCount);
        AssertNoStop(h);
    }

    [Fact]
    public void Keypad_PendingCheck_DrawsAndIgnoresInput_ActsOnArrival()
    {
        var checker = new FakeCodeChecker("4071", pendingPolls: 30);
        var h = EnterCode(checker);

        while (h.Step < 1936)
        {
            var next = h.Step + 1;
            var d = next == 1920 ? h.Next(Release(330, 259)) : h.Next();
            var n = h.Step;
            Assert.Equal(KeypadStage.Checking, h.KeypadStageBefore);
            Assert.Equal(KeypadStage.Checking, h.Party.KeypadStage);
            Assert.Empty(h.PlaysOn(n));
            Assert.Equal("1234", h.Party.Keypad.InputCode);
            AssertBackgrounds(d, 1f);
            Assert.Equal(12, Tex(d, "keypad_light").Count);
            Assert.Equal(CodeText("1234", 1f, 1f, 1f), Assert.Single(Texts(d)));
        }

        var last = h.Next();
        Assert.Equal(1937, h.Step);
        Assert.Equal(new[] { 1937 }, h.PlaySteps("boo"));
        Assert.Equal(KeypadStage.Entry, h.Party.KeypadStage);
        Assert.Equal(CodeText("wrong code", 1f, 0f, 0f), Assert.Single(Texts(last)));
        Assert.Equal(1, checker.BeginCount);
    }

    // P5b: a made-up message, encrypted with the made-up code EnterCode types.
    private const string ScrollMessage = "LFirst line-CMiddle-RRight edge-L-CThe End";

    private static string WriteMessageFile(DirectoryInfo dir, string code)
    {
        var path = Path.Combine(dir.FullName, "message.enc");
        File.WriteAllBytes(path, SecretMessageFile.Encrypt(ScrollMessage, code, SecretMessageFile.MinIterations));
        return path;
    }

    [Fact]
    public void FinalMessage_Timeline_Steps1968To10000()
    {
        var dir = Directory.CreateTempSubdirectory("yappy-party-");
        try
        {
            var checker = new FileCodeChecker(WriteMessageFile(dir, "1234"), work => Task.FromResult(work()));
            var h = EnterCode(checker);
            Assert.True(checker.HasFile);

            var d = h.Next();
            Assert.Equal(1907, h.Step);
            Assert.Equal(new[] { 1907 }, h.PlaySteps("cheer"));
            Assert.Equal(ScrollMessage, h.Party.OpenedMessage);

            // The display_message timer: 4800 widened steps reach 80 (4799 don't); 60 reach 1 (59 don't).
            Assert.Equal(80.0, CountAfter(4800, 80.0));
            Assert.True(CountAfter(4799, 80.0) < 80.0);
            Assert.Equal(1.0, CountAfter(60, 1.0));
            Assert.True(CountAfter(59, 1.0) < 1.0);

            while (h.Step < 10000)
            {
                d = h.Next();
                var n = h.Step;
                var scroll = Tex(d, "scroll");
                var texts = Texts(d);

                if (n < 1968)
                {
                    // The keypad's EXIT (1908–1967); final_message is set on 1967.
                    Assert.Equal(PartyStage.Keypad, h.StageBefore);
                    Assert.Equal(n == 1967 ? PartyStage.FinalMessage : PartyStage.Keypad, h.Party.Stage);
                    Assert.Empty(scroll);
                    Assert.Empty(texts);
                    continue;
                }

                Assert.Equal(PartyStage.FinalMessage, h.StageBefore);
                Assert.Equal(PartyStage.FinalMessage, h.Party.Stage);

                if (n == 1968)
                {
                    // init: the scroll is set up with the opened message; nothing draws.
                    Assert.Equal(FinalStage.DisplayMessage, h.Party.FinalStage);
                    Assert.Equal(0.0, h.Party.Count);
                    Assert.False(h.Party.FinalFirstStart);
                    Assert.Empty(scroll);
                    Assert.Empty(texts);
                    Assert.Equal(4, h.Party.Scroll.NumLines);
                    Assert.Equal("The End", h.Party.Scroll.FinalText);
                    Assert.Equal(651.0, h.Party.Scroll.Distance);
                    continue;
                }

                var q = Assert.Single(scroll);
                Assert.Equal((0f, 0f, 600f, 450f, 0.3f), (q.X, q.Y, q.W, q.H, q.Depth));

                if (n <= 6768)
                {
                    var frac = CountAfter(n - 1968, 80.0) / 80.0;
                    if (n <= 2447)
                    {
                        // The scroll alone fades in (frac < 0.1).
                        Assert.True(frac < 0.1, $"step {n}: frac {frac}");
                        Assert.Equal((float)Quadin(frac / 0.1), q.A);
                        Assert.True(q.A < 1f, $"step {n}: {q.A}");
                        Assert.Empty(texts);
                    }
                    else
                    {
                        // The lines scroll: every line is submitted every step.
                        Assert.True(frac >= 0.1, $"step {n}: frac {frac}");
                        Assert.Equal(1f, q.A);
                        Assert.Equal(new[] { "First line", "Middle", "Right edge", "" }, texts.Select(t => t.Text));
                        var f = (frac - 0.1) / 0.9;
                        Assert.Equal((float)(-225.0 + (f * 651.0)), texts[0].Y);
                    }

                    if (n < 6768)
                    {
                        Assert.Equal(FinalStage.DisplayMessage, h.Party.FinalStage);
                        Assert.Equal(CountAfter(n - 1968, 80.0), h.Party.Count);
                        Assert.True(h.Party.Count < 80.0);
                    }
                    else
                    {
                        // count == 80 on 6768: count 0, lastlast.
                        Assert.Equal(80.0, CountAfter(n - 1968, 80.0));
                        Assert.Equal((FinalStage.LastLast, 0.0), (h.Party.FinalStage, h.Party.Count));
                    }
                }
                else
                {
                    // lastlast from 6769: the scroll at 1 and the final line fading in, then held at full alpha.
                    Assert.Equal(FinalStage.LastLast, h.Party.FinalStage);
                    Assert.Equal(1f, q.A);
                    var t = Assert.Single(texts);
                    var a = (float)(CountAfter(n - 6768, 1.0) / 1.0);
                    Assert.Equal(new TextRequest(false, "The End", "bubblegum_32", 28f, 0f, 0f, 0.1f, Justify.Centre,
                        0f, 0.5f * a, a, a), t);
                    if (n < 6828)
                    {
                        Assert.True(t.A < 1f, $"step {n}: {t.A}");
                    }
                    else
                    {
                        Assert.Equal(1f, t.A);
                        Assert.Equal(1.0, h.Party.Count);
                    }
                }
            }
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void FinalMessage_WrongCodeFirst_ShowsWrongCode_NoMessage()
    {
        var dir = Directory.CreateTempSubdirectory("yappy-party-");
        try
        {
            // The file opens with "4071"; EnterCode types "1234".
            var checker = new FileCodeChecker(WriteMessageFile(dir, "4071"), work => Task.FromResult(work()));
            var h = EnterCode(checker);

            var d = h.Next();
            Assert.Equal(new[] { 1907 }, h.PlaySteps("boo"));
            Assert.Empty(h.PlaySteps("cheer"));
            Assert.Equal((PartyStage.Keypad, KeypadStage.Entry), (h.Party.Stage, h.Party.KeypadStage));
            Assert.Equal(CodeText("wrong code", 1f, 0f, 0f), Assert.Single(Texts(d)));
            Assert.Null(h.Party.OpenedMessage);
            Assert.Empty(h.Party.Scroll.Lines);
            Assert.Equal(FinalStage.Init, h.Party.FinalStage);

            for (var i = 0; i < 60; i++)
            {
                d = h.Next();
                Assert.Equal(PartyStage.Keypad, h.Party.Stage);
                Assert.Empty(Tex(d, "scroll"));
            }
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void FinalMessage_MissingFile_AnyCodeShowsPlaceholder()
    {
        var dir = Directory.CreateTempSubdirectory("yappy-party-");
        try
        {
            var checker = new FileCodeChecker(Path.Combine(dir.FullName, "message.enc"));
            var h = EnterCode(checker);
            Assert.False(checker.HasFile);

            h.Next();
            Assert.Equal(new[] { 1907 }, h.PlaySteps("cheer"));
            Assert.Equal(FileCodeChecker.PlaceholderMessage, h.Party.OpenedMessage);

            var pieces = FileCodeChecker.PlaceholderMessage.Split('-');
            var expected = pieces[..^1].Select(p => p[1..]).ToArray();
            var sawLines = false;
            while (h.Step < 3000)
            {
                var d = h.Next();
                if (h.Step >= 1968)
                {
                    Assert.Equal(PartyStage.FinalMessage, h.Party.Stage);
                }

                if (h.Step >= 2448)
                {
                    Assert.Equal(expected, Texts(d).Select(t => t.Text));
                    sawLines = true;
                }
            }

            Assert.True(sawLines);
            Assert.Equal(expected, h.Party.Scroll.Lines.Select(l => l.Text));
            Assert.Equal(pieces[^1][1..], h.Party.Scroll.FinalText);
        }
        finally
        {
            dir.Delete(true);
        }
    }

    [Fact]
    public void Keypad_Geometry_EdgesAndOverWindow()
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var k = new Keypad(sound);

        Assert.Equal(12, k.Buttons.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, -2, 0, -1 }, k.Buttons.Select(b => b.Val));

        // keypad.js:35-56 spot values.
        var one = k.Buttons[0];
        Near(-103.2, one.Px0, 1e-9);
        Near(-36.12, one.Px1, 1e-9);
        Near(16.47, one.Py1, 1e-9);
        Near(65.6, one.Py0, 1e-9);
        var submit = k.Buttons[11];
        Near(36.12, submit.Px0, 1e-9);
        Near(103.2, submit.Px1, 1e-9);
        Near(-194.5, submit.Py1, 1e-9);
        Near(-116.47, submit.Py0, 1e-9);

        for (var i = 0; i < 12; i++)
        {
            var (row, col) = (i / 3, i % 3);
            var b = k.Buttons[i];
            Assert.Equal((KX0[col], KY0[row], KX1[col], KY1[row]), (b.Tx0, b.Ty0, b.Tx1, b.Ty1));
            Near(0.5 * (b.Px0 + b.Px1), b.X, 1e-12);
            Near(0.5 * (b.Py0 + b.Py1), b.Y, 1e-12);
            Near(b.Px1 - b.Px0, b.W, 1e-12);
            Near(b.Py0 - b.Py1, b.H, 1e-12);
        }

        // Lights carry the JS fractions as UVs, unflipped (keypad.js:115-118).
        var d = new StepDrawList();
        k.UpdateAnimation(d);
        var lights = Tex(d, "keypad_light");
        Assert.Equal(12, lights.Count);
        for (var i = 0; i < 12; i++)
        {
            var (row, col) = (i / 3, i % 3);
            var b = k.Buttons[i];
            Assert.Equal(
                ((float)b.X, (float)b.Y, (float)b.W, (float)b.H, 0.1f, 0f),
                (lights[i].X, lights[i].Y, lights[i].W, lights[i].H, lights[i].Depth, lights[i].A));
            Assert.Equal(((float)KX0[col], (float)KY0[row], (float)KX1[col], (float)KY1[row]),
                (lights[i].U0, lights[i].V0, lights[i].U1, lights[i].V1));
        }

        // Exactly on submit's bottom edge: world y −194.5 is exactly representable, and the test is strict.
        var edge = Release(470f, 494.5f);
        Assert.Equal(new Vector2(70f, -194.5f), edge.MouseWorld);
        Assert.Equal(-194.5, submit.Py1);
        Assert.False(k.CheckInput(edge));
        Assert.Equal("", k.InputCode);

        // Not over the window: nothing.
        Assert.False(k.CheckInput(Release(330f, 259f, overWindow: false)));
        Assert.Equal("", k.InputCode);
        Assert.DoesNotContain(backend.Calls, c => c.StartsWith("Play:", StringComparison.Ordinal));

        // The same point over the window keys "1".
        Assert.False(k.CheckInput(Release(330f, 259f)));
        Assert.Equal("1", k.InputCode);
        Assert.Equal(1, backend.PlayCount("keypad_beep"));
    }

    [Fact]
    public void Castle_DropAndShrink_Q23()
    {
        foreach (var n in new[] { 1, 480 })
        {
            var f = CountAfter(n, 16.0) / 16.0;
            Near(600.0 + (Quadin(f) * (-46.0 - 600.0)), PartyScene.CastleDropY(f), 1e-9);
        }

        var dropEnd = PartyScene.CastleDropY(CountAfter(816, 16.0) / 16.0);
        Near(-31.47, dropEnd, 0.01);
        foreach (var f in new[] { 0.5, 1.0 })
        {
            var s = PartyScene.CastleShrink(f, dropEnd);
            Near(512.0 + (Quadin(f) * (256.0 - 512.0)), s.Width, 1e-9);
            Near(CastleH + (Quadin(f) * (CastleEndH - CastleH)), s.Height, 1e-9);
        }

        // At rest the base is castle_base_y, wherever the drop ended.
        foreach (var end in new[] { dropEnd, -46.0, 0.0, 120.0 })
        {
            var s = PartyScene.CastleShrink(1.0, end);
            Near(-46.0 - (0.5 * CastleH), s.Base, 1e-9);
            Near(-307.689, s.Base, 1e-3);
        }

        // No jump: the shrink starts where the drop left the castle.
        Near(dropEnd, PartyScene.CastleShrink(0.0, dropEnd).Y, 1e-9);
    }

    [Fact]
    public void Fireworks_PartySettings_Seeded()
    {
        const int seed = 424242;
        var h = new Harness(new FakeCodeChecker("4071"), seed);

        // A twin scene on an identically seeded Random reaches the same Random state after Enter.
        var twinRandom = new Random(seed);
        var twin = new PartyScene(h.Sound, h.Sprites, twinRandom, new FakeCodeChecker("4071"));
        twin.Enter();

        var p = h.Party;
        Assert.Equal((300.0, 800.0), (p.Fireworks.ExploMinV, p.Fireworks.ExploMaxV));
        Assert.True(p.Fireworks.Generate());
        var rocket = p.Fireworks.Rockets[0];
        Assert.Equal((0.0, -146.0, 0.0), (rocket.X, rocket.Y, rocket.Timer));

        // fireworkManager.js:56-68: the aim point lies in the target box.
        var tx = -100.0 + (twinRandom.NextDouble() * (300.0 - -100.0));
        var ty = 200.0 + (twinRandom.NextDouble() * (100.0 - 200.0));
        Assert.InRange(tx, -100.0, 300.0);
        Assert.InRange(ty, 100.0, 200.0);
        var dx = (tx - 0.0) * 4.0;
        var dy = (ty - -146.0) * 4.0;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        Near(dx / len, rocket.Nx, 1e-12);
        Near(dy / len, rocket.Ny, 1e-12);

        Near((50.0 / 110.0) * 25.0, p.Fireworks.FwWidth, 1e-12);
        Near(11.36, p.Fireworks.FwWidth, 0.01);
        Near(55.0, p.Fireworks.FwHeight, 1e-9);
        Assert.Equal(1, h.Backend.PlayCount("firework_launch"));
        Assert.Equal(0, h.Backend.PlayCount("firework_launch_quiet"));

        for (var k = 1; k <= 114; k++)
        {
            var d = new StepDrawList();
            rocket.Update(d);
            var pops = h.Backend.PlayCount("firework_pop_1") + h.Backend.PlayCount("firework_pop_2");
            var quietPops = h.Backend.PlayCount("firework_pop_1_quiet") + h.Backend.PlayCount("firework_pop_2_quiet");
            Assert.Equal(0, quietPops);

            var q = Assert.Single(Tex(d, "firework"));
            Assert.Equal(((float)(0.9 + (0.001 * 0)), (float)p.Fireworks.FwWidth, (float)p.Fireworks.FwHeight),
                (q.Depth, q.W, q.H));

            if (k < 114)
            {
                // 113 · S < 1.9.
                Assert.True(rocket.Active);
                Assert.Equal(0, pops);
                Assert.DoesNotContain(p.Explosions.Pieces, piece => piece.Active);
            }
            else
            {
                // 114 · S ≥ 1.9: the pop, 30 stars at 300..800 in the module's units (sceneParty.js:98-99).
                Assert.False(rocket.Active);
                Assert.Equal(1, pops);
                var stars = p.Explosions.Pieces.Where(piece => piece.Active).ToList();
                Assert.Equal(30, stars.Count);
                Assert.All(stars, piece =>
                {
                    Assert.InRange(Math.Sqrt((piece.Vx * piece.Vx) + (piece.Vy * piece.Vy)), 300.0 - 1e-9, 800.0 + 1e-9);
                    Assert.True(Math.Abs(piece.Vr) <= FireworkManager.ExploMaxRot * ExplosionManager.StarSpinScale);
                });
            }

            p.Explosions.Update(d);
            p.Particles.Update(d);

            if (k == 114)
            {
                var starSprites = Tex(d, "star-large");
                Assert.Equal(30, starSprites.Count);
                Assert.All(starSprites, s => Assert.Equal((25f, 25f), (s.W, s.H)));
                Assert.Equal(10, Tex(d, "bg_particle").Count);
            }
        }

        // A second rocket's depth is depth_fireworks + 0.001 · slot.
        var third = new Harness(new FakeCodeChecker("4071"), 7);
        Assert.True(third.Party.Fireworks.Generate());
        Assert.True(third.Party.Fireworks.Generate());
        var depthDraw = new StepDrawList();
        third.Party.Fireworks.Rockets[0].Update(depthDraw);
        third.Party.Fireworks.Rockets[1].Update(depthDraw);
        Assert.Equal(new[] { (float)0.9, (float)(0.9 + 0.001) }, Tex(depthDraw, "firework").Select(r => r.Depth));

        // The Game keeps 40..80 (fireworkManager.js:8-9).
        var game = new GameScene(new GameCamera(), h.Sound, h.Sprites, new Random(1), p);
        game.Enter();
        Assert.Equal((40.0, 80.0), (FireworkManager.DefaultExploMinV, FireworkManager.DefaultExploMaxV));
        Assert.Equal((40.0, 80.0), (game.Fireworks.ExploMinV, game.Fireworks.ExploMaxV));
    }
}
