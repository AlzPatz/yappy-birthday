using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// Stage 1 of sceneStart.js (:112-119, 126-322, 414-480): the heads, the conversation timeline, the music fade, the
/// outro and the change to Game. Driven from Enter with the camera at (0,0), a seeded Random and a fake sound backend,
/// in the GameLoop order (scene Update, sound.Update, ApplyPendingChange). Expectations are computed here from the JS
/// durations (mainScreen.js:81-87) over the same step arithmetic: a double count adding FixedStepClock.StepSeconds.
/// </summary>
public class TalkingHeadsTests
{
    private const int LastStep = 2822;

    // sceneStart.js:414-429.
    private const double SbX = -400.0 + 25.0 + 0.5 * 262.0;
    private const double SbFinal = -300.0 + 0.5 * 312.0;
    private const double SbStart = SbFinal - 1.2 * 312.0;
    private const double CyX = 400.0 - 25.0 - 0.5 * 242.0;
    private const double CyFinal = -300.0 + 0.5 * 336.0;
    private const double CyStart = CyFinal - 1.2 * 336.0;

    private sealed record StepRecord(
        int Step,
        int StageBefore,
        int SubBefore,
        IReadOnlyList<SceneRequest> Requests,
        int TalkingCy,
        int TalkingBrown,
        int Toejam,
        int ToejamVolumeEntriesBeforeSoundUpdate,
        bool Fading,
        float? ToejamVolume,
        bool Applied,
        string Current);

    private sealed record Run(List<StepRecord> Records, FakeSoundBackend Backend);

    private static Run Drive(int steps)
    {
        var camera = new GameCamera();
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
        var game = new GameScene(camera, sound, sprites, new Random(1),
            new PartyScene(sound, sprites, new Random(1), new InstantOpenCodeChecker()));
        var scene = new StartScene(camera, sound, new Random(4242), sprites, game);
        var scenes = new SceneManager([scene, game]);
        scene.Enter();
        // The load volumes are not part of the fade.
        backend.VolumeHistory.Clear();

        var records = new List<StepRecord>();
        for (var k = 1; k <= steps; k++)
        {
            camera.Reset();
            var stageBefore = scene.Stage;
            var subBefore = scene.TalkingHeadsStage;
            var draw = new StepDrawList();
            scenes.Current.Update(new StepContext(default, draw, scenes));
            var entries = backend.VolumeHistory.Count(v => v.Name == "toejam_1");
            sound.Update(FixedStepClock.StepSeconds);
            var applied = scenes.ApplyPendingChange();
            records.Add(new StepRecord(
                k,
                stageBefore,
                subBefore,
                draw.Requests.ToList(),
                backend.PlayCount("talking_cy"),
                backend.PlayCount("talking_brown"),
                backend.PlayCount("toejam_1"),
                entries,
                sound.IsFading("toejam_1"),
                backend.VolumeHistory.Where(v => v.Name == "toejam_1").Select(v => (float?)v.Volume).LastOrDefault(),
                applied,
                scenes.Current.Name));
        }

        return new Run(records, backend);
    }

    /// <summary>Additions of the widened float step until a double count starting at 0 reaches <paramref name="d"/>.</summary>
    private static int StepsToReach(double d)
    {
        var count = 0.0;
        var n = 0;
        while (count < d)
        {
            count += FixedStepClock.StepSeconds;
            n++;
        }

        return n;
    }

    /// <summary>The count after <paramref name="n"/> additions, clamped to <paramref name="d"/> (sceneStart.js:153-156).</summary>
    private static double CountAfter(int n, double d)
    {
        var count = 0.0;
        for (var i = 0; i < n; i++)
        {
            count += FixedStepClock.StepSeconds;
        }

        return count >= d ? d : count;
    }

    private static double Ease(double f) => 1.0 - (1.0 - f) * (1.0 - f);

    private static IEnumerable<SpriteRequest> Tex(StepRecord r, string tex) =>
        r.Requests.OfType<SpriteRequest>().Where(q => q.Tex == tex);

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private static StepRecord At(Run run, int step) => run.Records[step - 1];

    /// <summary>The first step of each sub-state 0..8, computed from the stage-0 end and the JS durations.</summary>
    private static int[] SubStateStarts()
    {
        // Stage 0: toejam_1 on the step whose timer passes 5 (sceneStart.js:105), stage 1 the step after, and the
        // first stage-1 Update (sub-state 0) the step after that.
        var t = 0.0;
        var music = 0;
        while (t <= 5.0)
        {
            t += FixedStepClock.StepSeconds;
            music++;
        }

        var starts = new int[9];
        starts[0] = music + 2;
        starts[1] = starts[0] + 1;
        double[] durations = [1.5, 8.0, 1.5, 6.0, 8.0, 8.0, 8.0];
        for (var i = 0; i < durations.Length; i++)
        {
            starts[i + 2] = starts[i + 1] + StepsToReach(durations[i]);
        }

        return starts;
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.5)]
    [InlineData(1.0)]
    public void Heads_FollowEasedSlide(double f)
    {
        var draw = new StepDrawList();
        StartScene.DrawCyIn(draw, f);
        StartScene.DrawBrIn(draw, f);

        Assert.Equal(2, draw.Requests.Count);
        var cy = Assert.IsType<SpriteRequest>(draw.Requests[0]);
        var br = Assert.IsType<SpriteRequest>(draw.Requests[1]);

        Assert.Equal(("cy-introface", false), (cy.Tex, cy.Gui));
        Near(CyX, cy.X, 1e-4);
        Near(CyStart + Ease(f) * (CyFinal - CyStart), cy.Y, 1e-3);
        Assert.Equal((242f, 336f, 0f, 0.6f), (cy.W, cy.H, cy.RotDeg, cy.Depth));
        Assert.Equal((1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f), (cy.R, cy.G, cy.B, cy.A, cy.U0, cy.V0, cy.U1, cy.V1));

        Assert.Equal(("sb-introface", false), (br.Tex, br.Gui));
        Near(SbX, br.X, 1e-4);
        Near(SbStart + Ease(f) * (SbFinal - SbStart), br.Y, 1e-3);
        Assert.Equal((262f, 312f, 0f, 0.6f), (br.W, br.H, br.RotDeg, br.Depth));
        Assert.Equal((1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f), (br.R, br.G, br.B, br.A, br.U0, br.V0, br.U1, br.V1));
    }

    [Fact]
    public void Heads_LiteralPositions()
    {
        // The ticket's worked values (sceneStart.js:414-433).
        Assert.Equal((254.0, -244.0), (CyX, SbX));
        double[] fs = [0.0, 0.5, 1.0];
        double[] cyYs = [-535.2, -232.8, -132.0];
        double[] brYs = [-518.4, -237.6, -144.0];
        for (var i = 0; i < fs.Length; i++)
        {
            var draw = new StepDrawList();
            StartScene.DrawCyIn(draw, fs[i]);
            StartScene.DrawBrIn(draw, fs[i]);
            Near(254.0, ((SpriteRequest)draw.Requests[0]).X, 1e-4);
            Near(cyYs[i], ((SpriteRequest)draw.Requests[0]).Y, 1e-3);
            Near(-244.0, ((SpriteRequest)draw.Requests[1]).X, 1e-4);
            Near(brYs[i], ((SpriteRequest)draw.Requests[1]).Y, 1e-3);
        }
    }

    [Fact]
    public void Timeline_SubStatesSoundsFadeAndChangeToGame()
    {
        var starts = SubStateStarts();
        Assert.Equal(new[] { 302, 303, 393, 873, 963, 1323, 1803, 2283, 2763 }, starts);
        var change = starts[8] + StepsToReach(1.0) - 1;
        Assert.Equal(LastStep, change);

        var run = Drive(change);
        var records = run.Records;

        // Every stage-1 step runs the expected sub-state.
        Assert.All(records.Where(r => r.Step < starts[0]), r => Assert.Equal(0, r.StageBefore));
        for (var s = 0; s < 9; s++)
        {
            var end = s < 8 ? starts[s + 1] : change + 1;
            for (var k = starts[s]; k < end; k++)
            {
                Assert.Equal((1, s), (At(run, k).StageBefore, At(run, k).SubBefore));
            }
        }

        // Heads and bubble.
        Assert.Empty(Tex(At(run, starts[0]), "cy-introface"));
        Assert.Single(Tex(At(run, starts[1]), "cy-introface"));
        Assert.Equal(starts[3], records.First(r => Tex(r, "sb-introface").Any()).Step);
        Assert.Equal(starts[2], records.First(r => Tex(r, "speechbubble").Any()).Step);

        // toejam_1: played once (step 300) and never stopped, including after the change applied Exit.
        Assert.All(records.Where(r => r.Step < starts[0] - 2), r => Assert.Equal(0, r.Toejam));
        Assert.All(records.Where(r => r.Step >= starts[0] - 2), r => Assert.Equal(1, r.Toejam));
        Assert.DoesNotContain("Stop:toejam_1", run.Backend.Calls);

        // Talking samples: one per Setup (Q13), in order cy, brown, cy, brown, cy, on the steps that end sub-states 1, 3,
        // 4, 5 and 6.
        Assert.Equal(
            new[] { "Play:talking_cy", "Play:talking_brown", "Play:talking_cy", "Play:talking_brown", "Play:talking_cy" },
            run.Backend.Calls.Where(c => c.StartsWith("Play:talking_", StringComparison.Ordinal)));
        var talkSteps = records
            .Where(r => r.TalkingCy + r.TalkingBrown > (r.Step == 1 ? 0 : records[r.Step - 2].TalkingCy + records[r.Step - 2].TalkingBrown))
            .Select(r => r.Step);
        Assert.Equal(new[] { starts[2] - 1, starts[4] - 1, starts[5] - 1, starts[6] - 1, starts[7] - 1 }, talkSteps);
        Assert.Equal(new[] { 392, 962, 1322, 1802, 2282 }, talkSteps);
        Assert.All(records.Where(r => r.Step < 392), r => Assert.Equal(0, r.TalkingCy + r.TalkingBrown));

        // The fade (sceneStart.js:278): once, on the last step of sub-state 7.
        var fadeStep = starts[8] - 1;
        Assert.Equal(2762, fadeStep);
        Assert.All(records.Where(r => r.Step < fadeStep), r =>
        {
            Assert.Equal(0, r.ToejamVolumeEntriesBeforeSoundUpdate);
            Assert.False(r.Fading);
        });
        Assert.Equal(1, At(run, fadeStep).ToejamVolumeEntriesBeforeSoundUpdate);
        Assert.Equal(("toejam_1", 0.9f), run.Backend.VolumeHistory.First(v => v.Name == "toejam_1"));
        Assert.All(records.Where(r => r.Step >= fadeStep), r => Assert.True(r.Fading));
        // The ramp (from 0.9 to 0 over 3000 ms) is advanced once per step from the fade's own step, as the GameLoop
        // runs sound.Update after the scene: 2822 − 2762 + 1 = 61 advances by the change, about 2 s still to run.
        var advances = change - fadeStep + 1;
        var expectedVolume = 0.9 - 0.9 * (advances * (double)FixedStepClock.StepSeconds) / 3.0;
        Near(expectedVolume, At(run, change).ToejamVolume!.Value, 1e-3);

        // The change to Game: requested on the outro's last step only and applied after it.
        Assert.All(records.Where(r => r.Step < change), r =>
        {
            Assert.False(r.Applied);
            Assert.Equal("Start", r.Current);
        });
        Assert.True(At(run, change).Applied);
        Assert.Equal("Game", At(run, change).Current);
        // The background still draws on that step (sceneStart.js:123).
        Assert.NotEmpty(Tex(At(run, change), "bg_pink_repeat"));
    }

    [Fact]
    public void Timeline_BubbleLinesSidesAndColours()
    {
        var starts = SubStateStarts();
        var run = Drive(starts[8]);

        // sceneStart.js:163, 196, 217, 238, 258: the lines each speech sub-state types, its side's x and colour.
        var speeches = new (int Sub, string[] Lines, float BubbleX, float R, float G, float U0)[]
        {
            (2, new[] { "Hey Super Brown!", "Coming to Yaping's Party?", "It's at the Castle", "Everyone is going.." }, -75f, 0f, 0.5f, 1f),
            (4, new[] { "GRUMP!", "I forgot to buy a present", "and now I am too scared to go" }, 90f, 0.5f, 0f, 0f),
            (5, new[] { "Don't worry brown!", "She would love to see you", "But, you could always try", "and win some presents?" }, -75f, 0f, 0.5f, 1f),
            (6, new[] { "Win Presents?", "Seems quite convenient", "is this a set up?", "Oh, I suppose I could try..." }, 90f, 0.5f, 0f, 0f),
            (7, new[] { "Sure, you can win presents", "at the archery club", "Good luck Brown", "You Grumpy Idiot!" }, -75f, 0f, 0.5f, 1f),
        };

        foreach (var (sub, lines, bubbleX, r, g, u0) in speeches)
        {
            var steps = run.Records.Where(x => x.StageBefore == 1 && x.SubBefore == sub).ToList();
            var texts = steps.SelectMany(x => x.Requests.OfType<TextRequest>()).ToList();
            Assert.NotEmpty(texts);
            Assert.All(steps, x => Assert.True(x.Requests.OfType<TextRequest>().Count() <= 1));
            Assert.All(texts, t =>
            {
                Assert.Contains(lines, l => l == t.Text || l.StartsWith(t.Text[..^1], StringComparison.Ordinal));
                Assert.Equal((r, g, 0f, 1f), (t.R, t.G, t.B, t.A));
                Assert.Equal((181f, 0.2f, Justify.Left, "bubblegum_32", 32f), (t.Y, t.Depth, t.Justify, t.Font, t.Size));
            });
            foreach (var line in lines)
            {
                Assert.Contains(texts, t => t.Text == line);
            }

            Assert.All(steps.SelectMany(x => Tex(x, "speechbubble")), b => Assert.Equal((bubbleX, u0), (b.X, b.U0)));
        }

        // Sub-state 3 draws the bubble at 1.0 (alpha ≤ 0, dropped by the batch) and no text.
        var brIn = run.Records.Where(x => x.StageBefore == 1 && x.SubBefore == 3).ToList();
        Assert.All(brIn, x =>
        {
            Assert.Empty(x.Requests.OfType<TextRequest>());
            Assert.True(Assert.Single(Tex(x, "speechbubble")).A <= 1e-6f);
        });
    }

    [Fact]
    public void Outro_HeadsSlideOutThenBlackRect()
    {
        var starts = SubStateStarts();
        var run = Drive(LastStep);

        var sawHeads = false;
        var sawBlack = false;
        for (var k = starts[8]; k <= LastStep; k++)
        {
            var r = At(run, k);
            // sceneStart.js:284-288: count after (k − first + 1) additions, clamped to duration_th_outro 1.0.
            var frac = CountAfter(k - starts[8] + 1, 1.0) / 1.0;
            Assert.Empty(Tex(r, "speechbubble"));
            Assert.Empty(r.Requests.OfType<TextRequest>());
            if (frac <= 0.5)
            {
                sawHeads = true;
                var sub = 1.0 - frac / 0.5;
                var expected = new StepDrawList();
                StartScene.DrawCyIn(expected, sub);
                StartScene.DrawBrIn(expected, sub);
                Assert.Equal((SpriteRequest)expected.Requests[0], Assert.Single(Tex(r, "cy-introface")));
                Assert.Equal((SpriteRequest)expected.Requests[1], Assert.Single(Tex(r, "sb-introface")));
                Near(CyStart + Ease(sub) * (CyFinal - CyStart), Assert.Single(Tex(r, "cy-introface")).Y, 1e-3);
                Near(SbStart + Ease(sub) * (SbFinal - SbStart), Assert.Single(Tex(r, "sb-introface")).Y, 1e-3);
                Assert.Empty(Tex(r, "whitepixel"));
            }
            else
            {
                sawBlack = true;
                Assert.Empty(Tex(r, "cy-introface"));
                Assert.Empty(Tex(r, "sb-introface"));
                Assert.Equal(
                    new SpriteRequest(false, "whitepixel", 0f, 0f, 800f, 600f, 0f, 0.2f,
                        0f, 0f, 0f, (float)((frac - 0.5) / 0.5), 0f, 0f, 1f, 1f),
                    Assert.Single(Tex(r, "whitepixel")));
            }
        }

        Assert.True(sawHeads && sawBlack);
        Assert.Equal(1f, Assert.Single(Tex(At(run, LastStep), "whitepixel")).A);
    }
}
