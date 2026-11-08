using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// Stage 0 of sceneStart.js (:72-124, 324-412) driven step by step with the camera at (0,0). Expectations are computed
/// here from the JS formulas over the same step arithmetic: a double timer adding FixedStepClock.StepSeconds.
/// </summary>
public class StartSceneTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private sealed record StepRecord(
        int Step, IReadOnlyList<SpriteRequest> Requests, int Fanfare, int Toejam, int Stage, double Timer);

    /// <summary>Enter, then <paramref name="steps"/> Updates, each with a fresh list; step k is record k − 1.</summary>
    private static List<StepRecord> Drive(int steps)
    {
        var camera = new GameCamera();
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
        var game = new GameScene(camera, sound, sprites, new Random(1),
            new PartyScene(sound, sprites, new Random(1), new InstantOpenCodeChecker()));
        var scene = new StartScene(camera, sound, new Random(12345), sprites, game);
        var scenes = new SceneManager([scene, game]);
        scene.Enter();

        var records = new List<StepRecord>();
        for (var k = 1; k <= steps; k++)
        {
            camera.Reset();
            var draw = new StepDrawList();
            scene.Update(new StepContext(default, draw, scenes));
            records.Add(new StepRecord(
                k,
                draw.Requests.Select(r => Assert.IsType<SpriteRequest>(r)).ToList(),
                backend.PlayCount("fanfare"),
                backend.PlayCount("toejam_1"),
                scene.Stage,
                scene.Timer));
        }

        return records;
    }

    /// <summary>The timer value step k starts with: k − 1 additions of the widened float step.</summary>
    private static double TimerBefore(int k)
    {
        var t = 0.0;
        for (var i = 1; i < k; i++)
        {
            t += FixedStepClock.StepSeconds;
        }

        return t;
    }

    private static int FirstStep(Func<int, bool> predicate)
    {
        var k = 1;
        while (!predicate(k))
        {
            k++;
        }

        return k;
    }

    private static IEnumerable<SpriteRequest> Tex(StepRecord r, string tex) => r.Requests.Where(q => q.Tex == tex);

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    [Fact]
    public void Step1_DrawsStartColourRect()
    {
        var rect = Assert.Single(Tex(Drive(1)[0], "whitepixel"));

        Assert.Equal((0f, 0f, 800f, 600f, 0f, 0.2f), (rect.X, rect.Y, rect.W, rect.H, rect.RotDeg, rect.Depth));
        Near(255f / 255f, rect.R, 1e-6);
        Near(192f / 255f, rect.G, 1e-6);
        Near(203f / 255f, rect.B, 1e-6);
        Assert.Equal(1f, rect.A);
        Assert.Equal((0f, 0f, 1f, 1f), (rect.U0, rect.V0, rect.U1, rect.V1));
    }

    [Fact]
    public void Step48_RectColour_MatchesFormulaAndReferenceFrame()
    {
        var rect = Assert.Single(Tex(Drive(48)[47], "whitepixel"));

        var fracSection = TimerBefore(48) / 5.0 / 0.333;
        var expected = (R: 255.0 * (1 - fracSection), G: 192.0 * (1 - fracSection), B: 203.0 * (1 - fracSection));

        Near(expected.R, rect.R * 255.0, 1.0);
        Near(expected.G, rect.G * 255.0, 1.0);
        Near(expected.B, rect.B * 255.0, 1.0);
        // The reference frame shows (135,102,107).
        Near(135, rect.R * 255.0, 1.0);
        Near(102, rect.G * 255.0, 1.0);
        Near(107, rect.B * 255.0, 1.0);
    }

    [Fact]
    public void Timeline_FaceFanfareShatterMusicStage()
    {
        var records = Drive(310);

        // Face: the first step whose frac_all (timer before the step / 5) reaches 0.333.
        var faceStep = FirstStep(k => TimerBefore(k) / 5.0 >= 0.333);
        Assert.Equal(101, faceStep);
        var firstFace = records.First(r => Tex(r, "superbrown_startface").Any(q => q.W == 800f));
        Assert.Equal(faceStep, firstFace.Step);
        var face = Assert.Single(Tex(firstFace, "superbrown_startface"));
        Assert.Equal((0f, 0f, 800f, 600f, 0f, 0.2f, 1f, 1f, 1f, 1f),
            (face.X, face.Y, face.W, face.H, face.RotDeg, face.Depth, face.R, face.G, face.B, face.A));
        Assert.Empty(Tex(firstFace, "whitepixel"));
        Assert.NotEmpty(Tex(records[faceStep - 2], "whitepixel"));

        // Fanfare exactly once, on the face's first step.
        Assert.Equal(0, records[faceStep - 2].Fanfare);
        Assert.Equal(1, records[faceStep - 1].Fanfare);
        Assert.Equal(1, records[^1].Fanfare);

        // Shatter: the first step whose frac_all reaches 0.5 draws 660 fragments.
        var shatterStep = FirstStep(k => TimerBefore(k) / 5.0 >= 0.5);
        Assert.Equal(151, shatterStep);
        var firstShatter = records.First(r => Tex(r, "superbrown_startface").Any(q => q.W == 800f / 30));
        Assert.Equal(shatterStep, firstShatter.Step);
        Assert.Equal(660, Tex(firstShatter, "superbrown_startface").Count());
        Assert.All(Tex(firstShatter, "superbrown_startface"), q => Assert.Equal(800f / 30, q.W));
        Assert.Single(Tex(records[shatterStep - 2], "superbrown_startface"));

        // toejam_1: the first step whose timer after the step passes 5; played once only (Q18).
        var musicStep = FirstStep(k => TimerBefore(k + 1) > 5.0);
        Assert.Equal(300, musicStep);
        Assert.All(records.Take(musicStep - 1), r => Assert.Equal(0, r.Toejam));
        Assert.Equal(1, records[musicStep - 1].Toejam);
        Assert.Equal(1, records[^1].Toejam);

        // Stage 1 on the next step; the timer holds at 5.
        Assert.Equal(0, records[musicStep - 1].Stage);
        Assert.Equal(5.0, records[musicStep - 1].Timer);
        Assert.Equal(1, records[musicStep].Stage);
        Assert.All(records.Skip(musicStep - 1), r => Assert.Equal(5.0, r.Timer));

        // Stage 1's first step (talking-heads sub-state 0, sceneStart.js:144-150) draws the background only; CY slides
        // in from the next step (sub-state 1).
        Assert.All(records[musicStep + 1].Requests, q => Assert.Equal("bg_pink_repeat", q.Tex));
        Assert.All(records.Skip(musicStep + 2), r => Assert.Single(Tex(r, "cy-introface")));
    }

    [Fact]
    public void Background_TilesCoverView_AndScrollRight()
    {
        var records = Drive(100);
        var percent = 0.0;
        double? previousLeft = null;

        foreach (var r in records)
        {
            var tiles = Tex(r, "bg_pink_repeat").ToList();
            Assert.NotEmpty(tiles);
            foreach (var t in tiles)
            {
                Assert.Equal((800f, 600f, 0f, 0.99f), (t.W, t.H, t.RotDeg, t.Depth));
                Assert.Equal((1f, 1f, 1f, 1f), (t.R, t.G, t.B, t.A));
                Assert.Equal((0f, 0f, 1f, 1f), (t.U0, t.V0, t.U1, t.V1));
                Assert.False(t.Gui);
            }

            // A full grid of 800×600 tiles whose union covers [−400,400]×[−300,300].
            var xs = tiles.Select(t => t.X).Distinct().OrderBy(x => x).ToList();
            var ys = tiles.Select(t => t.Y).Distinct().OrderBy(y => y).ToList();
            Assert.Equal(xs.Count * ys.Count, tiles.Count);
            for (var i = 1; i < xs.Count; i++) Near(800, xs[i] - xs[i - 1], 1e-3);
            for (var i = 1; i < ys.Count; i++) Near(600, ys[i] - ys[i - 1], 1e-3);
            Assert.True(xs[0] - 400f <= -400f && xs[^1] + 400f >= 400f, $"step {r.Step}: x not covered");
            Assert.True(ys[0] - 300f <= -300f && ys[^1] + 300f >= 300f, $"step {r.Step}: y not covered");

            // sceneStart.js:370-380 with WorldLeft −400: sx = −400 − 400 + percent·800, wrapped to ≤ −400.
            percent += FixedStepClock.StepSeconds * 0.4;
            var sx = -400.0 - 400.0 + percent * 800.0;
            while (sx > -400.0) sx -= 800.0;
            var left = xs[0] - 400.0;
            Near(sx, left, 1e-3);
            // sy = −600 (sceneStart.js:382-387): bottom row centred at −300.
            Near(-300, ys[0], 1e-3);

            // Moves right by (1/60)·0.4·800 ≈ 5.3333 px per step, modulo 800.
            if (previousLeft is { } prev)
            {
                var delta = ((left - prev) % 800.0 + 800.0) % 800.0;
                Near(S * 0.4 * 800.0, delta, 1e-3);
            }

            previousLeft = left;
        }

        // The tiles wrapped at least once in 100 steps (533 px of travel).
        Assert.True(records[^1].Requests.Where(q => q.Tex == "bg_pink_repeat").Min(q => q.X) - 400f < -800f);
    }
}
