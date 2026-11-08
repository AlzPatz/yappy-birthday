using System.Collections;
using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Tools;

namespace YappyBirthday.Tests;

/// <summary>
/// sceneGame.js driven from Enter step by step (seeded Random, fake sound backend, scripted input through StepInput and
/// YAPPY_INPUT_SCRIPT's parser), in the GameLoop order (scene Update, sound Update, ApplyPendingChange). "Step N" is
/// the Nth Update after Enter. Expectations are computed here from the JS formulas with the same double step
/// arithmetic. The round itself (game_start_cy to the Party) is in GameSceneRoundTests.cs.
/// </summary>
public partial class GameSceneTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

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

    private sealed class Harness
    {
        private static readonly FrameInput NoMouse = new(false, false, false, false, false, false, Vector2.Zero);

        private readonly SceneManager _scenes;
        private readonly StepInput _input;
        private readonly List<(int Step, string Name)> _plays = [];
        private int _seenCalls;

        public Harness(string? script = null)
        {
            Sound = new SoundManager(Backend);
            SoundTable.LoadAll(Sound, "/any");
            Sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
            Party = new PartyScene(Sound, Sprites, new Random(31337), new InstantOpenCodeChecker());
            Scene = new GameScene(Camera, Sound, Sprites, new Random(31337), Party);
            _scenes = new SceneManager([Scene, Party]);
            var env = new Hashtable();
            if (script is not null)
            {
                env[InputScriptSettings.Key] = script;
            }

            _input = new StepInput([], InputScriptSettings.Parse(env).Events);
            Scene.Enter();
            CollectPlays();
        }

        public GameCamera Camera { get; } = new();

        public FakeSoundBackend Backend { get; } = new();

        public SoundManager Sound { get; }

        public SpriteBatch Sprites { get; }

        public GameScene Scene { get; }

        public PartyScene Party { get; }

        public IScene Current => _scenes.Current;

        public int Step { get; private set; }

        public GameStage StageBefore { get; private set; }

        /// <summary>The camera position at the end of the last step's scene Update (the render camera).</summary>
        public Vector2 CameraAfterUpdate { get; private set; }

        public StepDrawList Next()
        {
            Step++;
            Camera.Reset();
            _input.Frame(NoMouse);
            var state = _input.Consume(Step);
            StageBefore = Scene.Stage;
            var draw = new StepDrawList();
            _scenes.Current.Update(new StepContext(state, draw, _scenes));
            CameraAfterUpdate = Camera.Position;
            Sound.Update(FixedStepClock.StepSeconds);
            _scenes.ApplyPendingChange();
            CollectPlays();
            return draw;
        }

        /// <summary>The steps on which <paramref name="name"/> was played (0 = Enter).</summary>
        public int[] PlaySteps(string name) => _plays.Where(p => p.Name == name).Select(p => p.Step).ToArray();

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

    private static List<SpriteRequest> Sprites(StepDrawList d) => d.Requests.OfType<SpriteRequest>().ToList();

    private static IEnumerable<SpriteRequest> Tex(StepDrawList d, string tex) => Sprites(d).Where(q => q.Tex == tex);

    /// <summary>
    /// The background fireworks' textures: a rocket may launch on any step (chance 0.01, mainScreen.js:55), so exact
    /// draw-order assertions leave these out.
    /// </summary>
    private static readonly string[] Fx = ["firework", "star-small", "bg_particle"];

    private static List<SpriteRequest> NonFx(StepDrawList d) => Sprites(d).Where(q => !Fx.Contains(q.Tex)).ToList();

    private static SpriteRequest Plain(string tex, float x, float y, float w, float h, float depth) =>
        new(false, tex, x, y, w, h, 0f, depth, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

    /// <summary>landscape.js, castle.js, level.js: drawn every step.</summary>
    private static void AssertScenery(StepDrawList d)
    {
        Assert.Equal(Plain("landscape", 0f, 0f, 800f, 600f, 0.8f), Assert.Single(Tex(d, "landscape")));
        Assert.Equal(Plain("landscape-front", 0f, 0f, 800f, 600f, 0.78f), Assert.Single(Tex(d, "landscape-front")));
        Assert.Equal(Plain("castle", 155f, -70f, 180f, 165f, 0.77f), Assert.Single(Tex(d, "castle")));
        Assert.Equal(Plain("platform", 0f, -236f, 800f, 128f, 0.75f), Assert.Single(Tex(d, "platform")));
        Assert.Equal(2, Tex(d, "sky").Count());
    }

    private static readonly string[] StillRig =
        ["sb-body", "sb-shoulder", "bow", "sb-hand-fingers", "sb-arm", "sb-hand-fingers", "sb-arm", "arrow"];

    private static readonly string[] SceneryOrder = ["sky", "sky", "landscape", "landscape-front", "castle", "platform"];

    [Fact]
    public void Enter_InitialState()
    {
        var h = new Harness();
        var s = h.Scene;

        Assert.Equal("Game", s.Name);
        Assert.Equal((GameStage.FirstIntro, 0, 0.0, 0.0, 0.0), (s.Stage, s.SubStage, s.Fraction, s.Count, s.Score));
        Assert.Equal((0.0, 1200.0), (s.SkyX0, s.SkyX1));
        Assert.Equal(SuperbrownState.Still, s.Superbrown.State);
        Assert.All(s.Arrows.Arrows, a => Assert.False(a.Active));
        Assert.Equal(new[] { 0 }, h.PlaySteps("toejam_2"));
        Assert.Equal(("FILLER", 0f, 26f), (s.BannerText.Text, s.BannerText.X, s.BannerText.Y));

        // Exit stops nothing (toejam_2 keeps playing).
        s.Exit();
        Assert.DoesNotContain(h.Backend.Calls, c => c.StartsWith("Stop:", StringComparison.Ordinal));
    }

    [Fact]
    public void Intro_PanFadeSceneryAndSky()
    {
        var h = new Harness();
        double x0 = 0.0, x1 = 1200.0;
        var wrapped0 = false;
        var wrapped1 = false;

        // Tile 0 first drops below −1000 near step 1200 (1000 / (S·50)); tile 1 starts 1200 further right,
        // so its first wrap comes near step 2640. Run to 3000 so both wraps (and the x1 = x0 + 1200 re-sync
        // after tile 1 wraps) are exercised.
        while (h.Step < 3000)
        {
            var d = h.Next();
            var n = h.Step;

            // sky.js:13-28, as written.
            x0 -= S * 50.0;
            x1 -= S * 50.0;
            if (x0 < -400 - 600.0)
            {
                x0 += 2400.0;
                wrapped0 = true;
            }

            if (x1 < -400.0 - 600.0)
            {
                x1 += 2400.0;
                wrapped1 = true;
            }

            if (x0 < x1)
            {
                x1 = x0 + 1200.0;
            }

            var sky = Tex(d, "sky").ToList();
            Assert.Equal(2, sky.Count);
            Assert.Equal(Plain("sky", (float)x0, 200f, 1200f, 600f, 0.95f), sky[0]);
            Assert.Equal(Plain("sky", (float)x1, 200f, 1200f, 600f, 0.95f), sky[1]);
            Assert.Equal((x0, x1), (h.Scene.SkyX0, h.Scene.SkyX1));
            Near(1200.0, Math.Abs(x1 - x0), 1e-6);
            if (!wrapped0 && !wrapped1)
            {
                Near(-n * S * 50.0, x0, 1e-6);
                Near((-n * S * 50.0) + 1200.0, x1, 1e-6);
            }

            AssertScenery(d);

            if (n == 1)
            {
                // Update order (sceneGame.js:123-133): superbrown (still), sky, landscape, castle, level, then the stage.
                Assert.Equal(
                    StillRig.Concat(SceneryOrder).Append("whitepixel"),
                    NonFx(d).Select(q => q.Tex));

                var f = S / 5.0;
                var camY = 200.0 + (Quadin(f) * (0.0 - 200.0));
                Assert.Equal(0f, h.Camera.Position.X);
                Near(camY, h.Camera.Position.Y, 1e-4);
                var black = Assert.Single(Tex(d, "whitepixel"));
                Assert.Equal((h.Camera.Position.X, h.Camera.Position.Y), (black.X, black.Y));
                Assert.Equal((800f, 600f, 0f, 0.2f), (black.W, black.H, black.RotDeg, black.Depth));
                Assert.Equal((0f, 0f, 0f), (black.R, black.G, black.B));
                Near(1.0 - f, black.A, 1e-6);
            }

            if (n == 149)
            {
                Near(50.67, h.Camera.Position.Y, 0.01);
            }

            if (n <= 300)
            {
                Assert.Equal(GameStage.FirstIntro, h.StageBefore);
                var f = CountAfter(n, 5.0) / 5.0;
                var black = Assert.Single(Tex(d, "whitepixel"));
                Near(1.0 - f, black.A, 1e-6);
                Near(200.0 + (Quadin(f) * -200.0), black.Y, 1e-4);
            }
            else
            {
                Assert.Equal(GameStage.TutorialIntroduction, h.StageBefore);
                Assert.Empty(Tex(d, "whitepixel"));
                Assert.Equal(Vector2.Zero, h.Camera.Position);
            }

            if (n == 299)
            {
                Assert.True(h.Camera.Position.Y > 0f);
                Assert.Equal(GameStage.FirstIntro, h.Scene.Stage);
            }

            if (n == 2000)
            {
                // Within 2,000 steps the sky has wrapped (tile 0), still 1200 apart.
                Assert.True(wrapped0);
            }

            if (n == 300)
            {
                // The last first_intro step ends with the camera at (0, 0) and the next stage set.
                Assert.Equal(Vector2.Zero, h.Camera.Position);
                Assert.Equal((GameStage.TutorialIntroduction, 0, 0.0), (h.Scene.Stage, h.Scene.SubStage, h.Scene.Count));
            }
        }

        Assert.True(wrapped0 && wrapped1);
        Assert.Equal(new[] { 0 }, h.PlaySteps("toejam_2"));
    }

    [Fact]
    public void CyIn_FromFixedBounds()
    {
        var h = new Harness();
        while (h.Step < 361)
        {
            var d = h.Next();
            if (h.Step <= 300)
            {
                Assert.Empty(Tex(d, "cy-introface"));
                continue;
            }

            // sceneGame.js:701-722 with cameraWorldBottom −300: −535.2 at f = 0, −132 at f = 1.
            var f = h.Step <= 360 ? CountAfter(h.Step - 300, 1.0) : 1.0;
            var cy = Assert.Single(Tex(d, "cy-introface"));
            Assert.Equal((254f, 242f, 336f, 0f, 0.3f), (cy.X, cy.W, cy.H, cy.RotDeg, cy.Depth));
            Near(-300.0 + 400.0 + -635.2 + (Quadin(f) * (-232.0 - -635.2)), cy.Y, 1e-3);
        }

        var last = Assert.Single(Tex(h.Next(), "cy-introface"));
        Near(-132.0, last.Y, 1e-3);
    }

    private const string TargetShot = "719:release,730:release,791:move=780/270,800:press,860:release";

    [Fact]
    public void Tutorial_TimelineThenTargetShot_ThenGameStartCy()
    {
        var h = new Harness(TargetShot);
        var s = h.Scene;
        double fireDp = double.NaN;

        while (h.Step < 1200)
        {
            var d = h.Next();
            var n = h.Step;
            AssertScenery(d);

            if (n == 719)
            {
                // Fraction is not yet 1: the release is ignored.
                Assert.Equal((GameStage.TutorialIntroduction, 1), (s.Stage, s.SubStage));
                Assert.Empty(h.PlaySteps("select"));
            }

            if (n == 720)
            {
                Assert.Equal(1.0, s.Fraction);
            }

            if (n == 730)
            {
                Assert.Equal(new[] { 730 }, h.PlaySteps("select"));
                Assert.Equal((GameStage.TutorialIntroduction, 2, 0.0), (s.Stage, s.SubStage, s.Count));
            }

            if (n > 730 && n < 790)
            {
                var target = Assert.Single(Tex(d, "target"));
                Near(CountAfter(n - 730, 1.0), target.A, 1e-6);
            }

            if (n == 789)
            {
                Assert.Equal(GameStage.TutorialIntroduction, s.Stage);
            }

            if (n == 790)
            {
                Assert.Equal(GameStage.TutorialTargetPractice, s.Stage);
                Assert.Equal(SuperbrownState.Aiming, s.Superbrown.State);

                var target = s.Hitboxes.Hitboxes[0];
                Assert.True(target.Active && target.Sticky && !target.Persists);
                Assert.Equal((325.0, 20.0, 66.0, 0.0), (target.X, target.W, target.H, target.Angle));
                Near(-167.7, target.Y, 1e-9);

                var ground = s.Hitboxes.Hitboxes[1];
                Assert.True(ground.Active && ground.Sticky && ground.Persists);
                Assert.Equal((0.0, -274.0, 800.0, 78.0, 0.0), (ground.X, ground.Y, ground.W, ground.H, ground.Angle));
                Assert.All(s.Hitboxes.Hitboxes.Skip(2), b => Assert.False(b.Active));

                Assert.Equal("Tutorial Passed!", s.BannerText.Text);
                Assert.Equal(-0.5f * h.Sprites.MeasureString("Tutorial Passed!", "bubblegum_64", 52f), s.BannerText.X);
                Assert.Equal(26f, s.BannerText.Y);
            }

            if (n == 791)
            {
                // Aiming at window (780, 270) = world (380, 30) from the pivot (−358, −180).
                Near(90.0 + (Math.Atan2(210.0, 738.0) * 180.0 / Math.PI), s.Superbrown.Angle, 1e-9);
            }

            if (n == 800)
            {
                Assert.True(s.Superbrown.IsDrawing);
            }

            if (n == 860)
            {
                Assert.Equal(SuperbrownState.Firing, s.Superbrown.State);
                fireDp = s.Superbrown.DrawPercentage;
                Assert.Empty(h.PlaySteps("bow_release"));
                Assert.All(s.Arrows.Arrows, a => Assert.False(a.Active));
            }

            if (n == 861)
            {
                Assert.Equal(new[] { 861 }, h.PlaySteps("bow_release"));
                var a = Assert.Single(s.Arrows.Arrows, x => x.Active);
                Assert.Equal(1.0 - fireDp, a.Power);
                Near(1.0, a.Power, 1e-6);
                // The arrow moves on the fire step itself (arrows update after superbrown): its 1st step.
                Assert.Equal(S, a.Count);
            }

            if (n > 861 && n < 898)
            {
                Assert.Empty(h.PlaySteps("keypad_beep"));
                Assert.False(s.Arrows.Arrows[0].IsFrozen);
                Assert.Equal(GameStage.TutorialTargetPractice, s.Stage);
            }

            if (n == 898)
            {
                Assert.Equal(new[] { 898 }, h.PlaySteps("keypad_beep"));
                Assert.Equal(new[] { 898 }, h.PlaySteps("cheer"));
                Assert.Equal(SuperbrownState.Still, s.Superbrown.State);
                Assert.Equal((GameStage.PassedTutorials, 0.0), (s.Stage, s.Count));
                Assert.False(s.Hitboxes.Hitboxes[0].Active);
                Assert.True(s.Hitboxes.Hitboxes[1].Active);

                var a = s.Arrows.Arrows[0];
                Assert.True(a.IsFrozen && !a.CanCollide && a.Active);
                // The arrow's 38th step.
                Assert.Equal(CountAfter(38, 8.0), a.Count);

                // The segment pos ± n · 40 crosses the target box's left side x = 315, y in [−200.7, −134.7]
                // (an edge the JS's bow-tie corner order did not have, Q9).
                var (sx0, sy0) = (a.X - (a.Nx * 40.0), a.Y - (a.Ny * 40.0));
                var (sx1, sy1) = (a.X + (a.Nx * 40.0), a.Y + (a.Ny * 40.0));
                Assert.True(sx0 < 315.0 && sx1 > 315.0, $"segment x {sx0} → {sx1}");
                var yAt = sy0 + ((315.0 - sx0) / (sx1 - sx0) * (sy1 - sy0));
                Assert.InRange(yAt, -200.7, -134.7);
                // Its tip is still left of the right side: the left side is the one it went through.
                Assert.True(sx1 < 335.0);
            }

            if (n > 898 && n <= 1078)
            {
                Assert.Equal(GameStage.PassedTutorials, h.StageBefore);
            }

            if (n == 988)
            {
                // Fraction 0.5 of the 3 s: banner, text and the green thumb up.
                var thumb = Assert.Single(Tex(d, "thumb_up"));
                Assert.Equal((0f, 0f, 128f, 0.28f, 0f, 1f, 0f, 1f),
                    (thumb.X, thumb.Y, thumb.W, thumb.Depth, thumb.R, thumb.G, thumb.B, thumb.A));
                Assert.Single(d.Requests.OfType<TextRequest>());
            }

            if (n == 1077)
            {
                Assert.Equal(GameStage.PassedTutorials, s.Stage);
            }

            if (n == 1078)
            {
                Assert.Equal((GameStage.GameStart, 0.0), (s.Stage, s.Count));
            }

            if (n == 1079)
            {
                // game_start runs once (sceneGame.js:287-297): game_start_cy, count 0, CY talks. No stage draw.
                Assert.Equal(GameStage.GameStart, h.StageBefore);
                Assert.Equal((GameStage.GameStartCy, 0.0), (s.Stage, s.Count));
                Assert.Equal(new[] { 360, 1079 }, h.PlaySteps("talking_cy"));
                Assert.Empty(Tex(d, "cy-introface"));
            }

            if (n >= 1080)
            {
                // game_start_cy: CY in over the first 20 % of the 12 s (sceneGame.js:306-309).
                Assert.Equal(GameStage.GameStartCy, s.Stage);
                var f = CountAfter(n - 1079, 12.0) / 12.0;
                var cy = Assert.Single(Tex(d, "cy-introface"));
                var expected = f <= 0.2 ? f / 0.2 : 1.0;
                Near(-300.0 + 400.0 + -635.2 + (Quadin(expected) * (-232.0 - -635.2)), cy.Y, 1e-3);
                Assert.Equal(f > 0.2, Tex(d, "speechbubble").Any());
                Assert.Equal(1, s.Arrows.Arrows.Count(a => a.Active));
            }
        }

        Assert.Equal(new[] { 0 }, h.PlaySteps("toejam_2"));
        Assert.Equal(new[] { 360, 1079 }, h.PlaySteps("talking_cy"));
        Assert.Equal(new[] { 730 }, h.PlaySteps("select"));
        Assert.Equal(new[] { 861 }, h.PlaySteps("bow_release"));
        Assert.Equal(new[] { 898 }, h.PlaySteps("keypad_beep"));
        Assert.Equal(new[] { 898 }, h.PlaySteps("cheer"));
    }

    [Fact]
    public void GroundShot_FreezesOn41stStep_FadesAndExpiresOn480th()
    {
        var h = new Harness("730:release,791:move=780/330,800:press,860:release");
        var s = h.Scene;
        (double X, double Y) mid = default, unit = default;
        double dp = double.NaN;
        (double X, double Y) frozenAt = default;
        double modelX = 0, modelY = 0;

        while (h.Step < 1400)
        {
            h.Next();
            var n = h.Step;

            if (n == 790)
            {
                Assert.Equal(GameStage.TutorialTargetPractice, s.Stage);
            }

            if (n == 860)
            {
                Assert.Equal(SuperbrownState.Firing, s.Superbrown.State);
                (mid, unit, dp) = (s.Superbrown.ArrowMiddlePos, s.Superbrown.Unit, s.Superbrown.DrawPercentage);
            }

            if (n == 861)
            {
                Assert.Equal(new[] { 861 }, h.PlaySteps("bow_release"));
            }

            if (n > 861 && n < 901)
            {
                Assert.False(s.Arrows.Arrows[0].IsFrozen);
                Assert.Empty(h.PlaySteps("keypad_beep"));
            }

            if (n == 901)
            {
                // The arrow's 41st step (fired on 861): the Euler flight of arrowManager.js:40-60, in metres.
                var v = 1.5 + ((1.0 - dp) * 10.5);
                double x = mid.X, y = mid.Y, vx = unit.X * v, vy = unit.Y * v;
                for (var k = 0; k < 41; k++)
                {
                    var xm = x * (10.0 / 800.0);
                    var ym = y * (10.0 / 800.0);
                    vy += -9.8 * S;
                    xm += vx * S;
                    ym += vy * S;
                    x = xm * 80.0;
                    y = ym * 80.0;
                }

                (modelX, modelY) = (x, y);
                var a = s.Arrows.Arrows[0];
                Assert.True(a.Active && a.IsFrozen && !a.CanCollide);
                Assert.Equal(new[] { 901 }, h.PlaySteps("keypad_beep"));
                Near(modelX, a.X, 1e-6);
                Near(modelY, a.Y, 1e-6);
                Near(344.4, a.X, 0.1);
                Near(-224.7, a.Y, 0.1);
                frozenAt = (a.X, a.Y);
                Assert.Equal(GameStage.TutorialTargetPractice, s.Stage);
            }

            if (n > 901 && n <= 1340)
            {
                var a = s.Arrows.Arrows[0];
                Assert.True(a.IsFrozen);
                Assert.Equal(frozenAt, (a.X, a.Y));

                var count = CountAfter(n - 860, 8.0);
                Assert.Equal(count, a.Count);
                var f = count / 8.0;
                if (count <= 8.0 - 0.8)
                {
                    Assert.Equal(1.0, a.Opacity);
                }
                else
                {
                    Near(1.0 - ((f - 0.9) / 0.1), a.Opacity, 1e-12);
                }

                // The 480th step (861 + 479) is the last.
                Assert.Equal(n < 1340, a.Active);
            }

            if (n > 1340)
            {
                Assert.All(s.Arrows.Arrows, a => Assert.False(a.Active));
            }
        }

        // A frozen arrow is never tested again: the persistent ground box beeps once only, the target never.
        Assert.Equal(new[] { 901 }, h.PlaySteps("keypad_beep"));
        Assert.Empty(h.PlaySteps("cheer"));
        Assert.Equal(GameStage.TutorialTargetPractice, s.Stage);
        Assert.True(s.Hitboxes.Hitboxes[0].Active);
    }

    [Theory]
    [InlineData("thumb_up", 0f, 1f, 0f, 1f)]
    [InlineData("thumb_down", 1f, 0f, 0f, 1f)]
    public void BannerSequence_ThreeSections(string thumb, float r, float g, float b, float a)
    {
        var h = new Harness();
        var bannerH = 600.0 * (333.0 / 512.0);

        var early = new StepDrawList();
        h.Scene.DrawBannerSequence(early, 0.15, thumb, r, g, b, a);
        var banner = Assert.IsType<SpriteRequest>(Assert.Single(early.Requests));
        Assert.Equal(("banner", 0f, 0f, 600f, 0.3f), (banner.Tex, banner.X, banner.Y, banner.W, banner.Depth));
        Near(390.234, banner.H, 1e-3);
        Near(bannerH, banner.H, 1e-4);
        var o = Quadin(0.5);
        Near(o, banner.R, 1e-6);
        Near(o, banner.A, 1e-6);
        Assert.Equal((banner.R, banner.R, banner.R), (banner.G, banner.B, banner.A));

        var middle = new StepDrawList();
        h.Scene.DrawBannerSequence(middle, 0.5, thumb, r, g, b, a);
        Assert.Equal(3, middle.Requests.Count);
        var text = Assert.IsType<TextRequest>(middle.Requests[0]);
        Assert.Equal(("bubblegum_64", 52f, 0.2f, 26f), (text.Font, text.Size, text.Depth, text.Y));
        Assert.Equal((0f, 0f, 1f, 1f), (text.R, text.G, text.B, text.A));
        var full = Assert.IsType<SpriteRequest>(middle.Requests[1]);
        Assert.Equal(("banner", 1f, 1f, 1f, 1f), (full.Tex, full.R, full.G, full.B, full.A));
        var t = Assert.IsType<SpriteRequest>(middle.Requests[2]);
        Assert.Equal((thumb, 0f, 0f, 128f, 0.28f), (t.Tex, t.X, t.Y, t.W, t.Depth));
        Near(150.857, t.H, 1e-3);
        Assert.Equal((r, g, b, a), (t.R, t.G, t.B, t.A));

        var late = new StepDrawList();
        h.Scene.DrawBannerSequence(late, 0.85, thumb, r, g, b, a);
        var lateBanner = Assert.IsType<SpriteRequest>(Assert.Single(late.Requests));
        Assert.Equal("banner", lateBanner.Tex);
        Near(o, lateBanner.A, 1e-6);
    }

    [Fact]
    public void BannerText_XIsSettable()
    {
        var h = new Harness();
        h.Scene.BannerText.X = -123.5f;
        var d = new StepDrawList();
        h.Scene.BannerText.Draw(d, 1.0);
        var text = Assert.IsType<TextRequest>(Assert.Single(d.Requests));
        Assert.Equal((-123.5f, 26f, "FILLER"), (text.X, text.Y, text.Text));
    }
}
