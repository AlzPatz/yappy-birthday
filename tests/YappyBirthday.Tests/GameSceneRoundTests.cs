using System.Globalization;
using System.Numerics;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// The round (sceneGame.js:287-409, 426-699, 879-944) driven from Enter: P4a's scripted tutorial (target hit on step
/// 898, game_start set on 1078), then the scripted releases below. Step numbers follow from the step arithmetic: a count
/// zeroed on step N first equals its duration D on step N + D/S (clamp-then-==), as P4a's own tests.
/// </summary>
public partial class GameSceneTests
{
    // A release on 1798 is too early (count reaches 12 on 1799); the release on 1800 starts the countdown.
    private const string RoundStart = TargetShot + ",1798:release,1800:release";

    private static double CyY(double fraction) => -300.0 + 400.0 + -635.2 + (Quadin(fraction) * (-232.0 - -635.2));

    private static string TimeText(double remaining)
    {
        var t = remaining.ToString("F1", CultureInfo.InvariantCulture);
        return "Time : " + (t.Length == 3 ? "0" + t : t);
    }

    private static TextRequest Hud(string text, float x, float r, float g, float b, float a) =>
        new(true, text, "bubblegum_64", 64f, x, 20f, 0.2f, Justify.Left, r, g, b, a);

    private static void NearColour(SpriteRequest q, float f, float r, float g, float b, float a)
    {
        Near(f * r, q.R, 1e-6);
        Near(f * g, q.G, 1e-6);
        Near(f * b, q.B, 1e-6);
        Near(f * a, q.A, 1e-6);
    }

    /// <summary>The shared checks of game_start_cy, the countdown and the running round (steps 1079 to 7980).</summary>
    private static void CheckUpToEndGame(Harness h, StepDrawList d, ref double runCount)
    {
        var s = h.Scene;
        var n = h.Step;

        if (n == 1079)
        {
            Assert.Equal((GameStage.GameStartCy, 0.0), (s.Stage, s.Count));
            Assert.Equal(new[] { 360, 1079 }, h.PlaySteps("talking_cy"));
            Assert.Equal(
                new[]
                {
                    "OK, you got the skills", "Let's put you to the test", "You need to shoot the presents",
                    "Hit 12 presents", "In 99 seconds", "Tap to Begin!",
                },
                s.Bubble.Lines.Select(l => l.Text));
        }

        if (n == 1798)
        {
            // Count is not yet 12: the release is ignored.
            Assert.True(s.Count < 12.0);
            Assert.Equal(GameStage.GameStartCy, s.Stage);
            Assert.Equal(new[] { 730 }, h.PlaySteps("select"));
        }

        if (n == 1799)
        {
            Assert.Equal(12.0, s.Count);
            Assert.Equal(GameStage.GameStartCy, s.Stage);
        }

        if (n == 1800)
        {
            Assert.Equal(new[] { 730, 1800 }, h.PlaySteps("select"));
            Assert.Equal((GameStage.GameCountDown, 0.0), (s.Stage, s.Count));
        }

        if (n is 1824 or 1884 or 1944 or 2016)
        {
            // CY out over the first half of the countdown (sceneGame.js:329-335), the digits / PLAY! over it.
            var f = CountAfter(n - 1800, 4.0) / 4.0;
            var cy = Assert.Single(Tex(d, "cy-introface"));
            Near(CyY(1.0 - (Math.Min(f, 0.5) / 0.5)), cy.Y, 1e-3);
            var per = Math.Min(3, (int)Math.Floor(f / 0.25));
            var text = Assert.Single(d.Requests.OfType<TextRequest>());
            Assert.Equal(per == 3 ? "PLAY!" : (3 - per).ToString(CultureInfo.InvariantCulture), text.Text);
        }

        if (n == 2039)
        {
            Assert.Equal(GameStage.GameCountDown, s.Stage);
        }

        if (n == 2040)
        {
            Assert.Equal(new[] { 898, 1801, 1860, 1920, 1980 }, h.PlaySteps("keypad_beep"));
            Assert.Equal((GameStage.GameRunning, 0.0, 0.0), (s.Stage, s.Count, s.Score));
            Assert.Equal(SuperbrownState.Aiming, s.Superbrown.State);
            var ground = s.Hitboxes.Hitboxes[0];
            Assert.True(ground.Active && ground.Sticky && ground.Persists);
            Assert.Equal((0.0, -274.0, 800.0, 78.0, 0.0), (ground.X, ground.Y, ground.W, ground.H, ground.Angle));
            Assert.All(s.Hitboxes.Hitboxes.Skip(1), b => Assert.False(b.Active));
            Assert.All(s.Presents.Presents, p => Assert.False(p.Active));
            Assert.Equal((1f, 0f, 0f, 1f), s.ScoreColour);
        }

        if (n > 2040 && n <= 7980)
        {
            Assert.Equal(GameStage.GameRunning, h.StageBefore);
            runCount += FixedStepClock.StepSeconds;
            if (runCount > 99.0)
            {
                runCount = 99.0;
            }

            // On 7980 the count reaches 99 inside RunGameLogic, which then calls SetUpEndGame and zeroes it
            // (sceneGame.js:483); the HUD drawn that step still shows the clamped 99.
            Assert.Equal(n == 7980 ? 0.0 : runCount, s.Count);
            if (n == 7980)
            {
                Assert.Equal(99.0, runCount);
            }

            var texts = d.Requests.OfType<TextRequest>().ToList();
            Assert.Equal(2, texts.Count);
            Assert.Equal(Hud(TimeText(99.0 - runCount), 450f, 0f, 1f, 0f, 1f), texts[0]);
            var (r, g, b, a) = s.ScoreColour;
            var score = s.Score.ToString("F0", CultureInfo.InvariantCulture);
            Assert.Equal(Hud("Score : " + score + "/12", 20f, r, g, b, a), texts[1]);

            // Q2: the cannon fires on the round's 3rd step whatever its direction.
            Assert.Equal(n < 2043 ? Array.Empty<int>() : new[] { 2043 }, h.PlaySteps("cannon").Take(1).ToArray());
        }

        if (n == 2041)
        {
            Assert.Equal("Time : 99.0", d.Requests.OfType<TextRequest>().First().Text);
            Assert.Equal(CannonState.Firing, s.Cannon.State);
        }

        if (n == 2043)
        {
            Assert.Equal(1, s.Cannon.NumPresentsFired);
            Assert.Equal(0.0, s.Cannon.XVel);
            Assert.Single(s.Presents.Presents, p => p.Active);
        }

        if (n == 2070)
        {
            Assert.Equal("Time : 98.5", d.Requests.OfType<TextRequest>().First().Text);
        }

        if (n == 7680)
        {
            Assert.Equal("Time : 05.0", d.Requests.OfType<TextRequest>().First().Text);
        }

        if (n == 7979)
        {
            Assert.Equal(GameStage.GameRunning, s.Stage);
        }

        if (n == 7980)
        {
            Assert.Equal("Time : 00.0", d.Requests.OfType<TextRequest>().First().Text);
            Assert.Equal((GameStage.EndGame, 0.0, 0.0), (s.Stage, s.Count, s.TimeRemaining));
            Assert.Equal(SuperbrownState.Still, s.Superbrown.State);

            // Q21: one beep as each whole second is crossed under 5 s; no other beep in the round.
            Assert.Equal(
                new[] { 898, 1801, 1860, 1920, 1980, 7680, 7740, 7800, 7860, 7920 }, h.PlaySteps("keypad_beep"));
        }
    }

    private static void AssertNoStop(Harness h) =>
        Assert.DoesNotContain(h.Backend.Calls, c => c.StartsWith("Stop:", StringComparison.Ordinal));

    [Fact]
    public void LostRound_Timeline()
    {
        var h = new Harness(RoundStart + ",8700:move=400/450,8701:release");
        var s = h.Scene;
        var runCount = 0.0;

        while (h.Step < 8775)
        {
            var d = h.Next();
            var n = h.Step;
            CheckUpToEndGame(h, d, ref runCount);

            if (n == 7980)
            {
                Assert.Equal(new[] { 7980 }, h.PlaySteps("boo"));
                Assert.Equal(new[] { 898 }, h.PlaySteps("cheer"));
                Assert.False(s.GameWon);
                Assert.Equal("You lose :(", s.BannerText.Text);
                Assert.Equal(-0.5f * h.Sprites.MeasureString("You lose :(", "bubblegum_64", 52f), s.BannerText.X);
                Assert.Equal(
                    new[]
                    {
                        "Oh no, unlucky brown...", "You need to win more presents", "I know you can do it!",
                        "Please try again", "Tap below...",
                    },
                    s.Bubble.Lines.Select(l => l.Text));
            }

            if (n == 8088)
            {
                // Fraction 0.15: the banner sequence at 0.5 (banner, text, the red thumb down); nothing else of the end.
                var thumb = Assert.Single(Tex(d, "thumb_down"));
                Assert.Equal((1f, 0f, 0f, 1f), (thumb.R, thumb.G, thumb.B, thumb.A));
                Assert.Single(Tex(d, "banner"));
                Assert.Empty(Tex(d, "thumb_up"));
                Assert.Empty(Tex(d, "cy-introface"));
                Assert.Empty(Tex(d, "speechbubble"));
                Assert.Empty(Tex(d, "button_restart"));
            }

            if (n == 8195)
            {
                Assert.Equal(new[] { 360, 1079 }, h.PlaySteps("talking_cy"));
            }

            if (n == 8196)
            {
                Assert.Equal(new[] { 360, 1079, 8196 }, h.PlaySteps("talking_cy"));
            }

            if (n == 8232)
            {
                // Fraction 0.35: CY in, double eased (sceneGame.js:549-551 then draw_cy_in).
                var f = CountAfter(n - 7980, 12.0) / 12.0;
                var cy = Assert.Single(Tex(d, "cy-introface"));
                Near(CyY(Quadin((f - 0.3) / (0.4 - 0.3))), cy.Y, 1e-3);
                Assert.Empty(Tex(d, "banner"));
                Assert.Empty(Tex(d, "speechbubble"));
            }

            if (n == 8412)
            {
                // Fraction 0.6: CY and the bubble.
                Assert.Single(Tex(d, "cy-introface"));
                Assert.Single(Tex(d, "speechbubble"));
                Assert.Empty(Tex(d, "button_restart"));
            }

            if (n == 8628)
            {
                // Fraction 0.9: the restart button alone, at x 0.
                var f = (float)Quadin(((CountAfter(n - 7980, 12.0) / 12.0) - 0.8) / (1.0 - 0.8));
                var button = Assert.Single(Tex(d, "button_restart"));
                Assert.Equal((false, 0f, -150f, 138f, 138f, 0f, 0.1f),
                    (button.Gui, button.X, button.Y, button.W, button.H, button.RotDeg, button.Depth));
                NearColour(button, f, 0f, 1f, 0f, 1f);
                Assert.Empty(Tex(d, "button_heart"));
            }

            if (n == 8700)
            {
                // Count reaches 12 here; no release, so nothing changes.
                Assert.Equal((GameStage.EndGame, 12.0), (s.Stage, s.Count));
                Assert.Equal(new[] { 730, 1800 }, h.PlaySteps("select"));
            }

            if (n == 8701)
            {
                Assert.Equal(new[] { 730, 1800, 8701 }, h.PlaySteps("select"));
                Assert.Equal((GameStage.ResetGame, 0.0), (s.Stage, s.Count));
            }

            if (n == 8760)
            {
                Assert.Equal(GameStage.ResetGame, s.Stage);
            }

            if (n == 8761)
            {
                Assert.Equal((GameStage.GameCountDown, 0.0), (s.Stage, s.Count));
            }

            if (n == 8762)
            {
                // last_per was reset by restartGame: the countdown beeps again from its first step.
                Assert.Equal(
                    new[] { 898, 1801, 1860, 1920, 1980, 7680, 7740, 7800, 7860, 7920, 8762 },
                    h.PlaySteps("keypad_beep"));
                Assert.Equal("3", Assert.Single(d.Requests.OfType<TextRequest>()).Text);
            }
        }

        Assert.Equal(new[] { 360, 1079, 8196 }, h.PlaySteps("talking_cy"));
        Assert.Equal(new[] { 898 }, h.PlaySteps("cheer"));
        Assert.Equal("Game", h.Current.Name);
        AssertNoStop(h);
    }

    /// <summary>Scores 12 through the public hit path on step 2099 (collected as step 2100's plays).</summary>
    private static void ScoreTwelve(Harness h)
    {
        var s = h.Scene;
        for (var i = 0; i < 12; i++)
        {
            Assert.Equal((1f, 0f, 0f, 1f), s.ScoreColour);
            var p = s.Presents.Create(0, 0, 0, 5, 0, 0)!;
            Assert.NotNull(p);
            var box = p.HitboxIndex;
            Assert.True(box >= 0 && s.Hitboxes.Hitboxes[box].Active);
            s.ProcessPresentHit(p, p.X, p.Y);
            Assert.False(p.Active);
            Assert.False(s.Hitboxes.Hitboxes[box].Active);
        }

        Assert.Equal(12.0, s.Score);
        Assert.Equal((1f, 1f, 0f, 1f), s.ScoreColour);
        Assert.Equal(12, h.Backend.PlayCount("pop"));
    }

    private static void CheckWonEndGame(Harness h, StepDrawList d)
    {
        var s = h.Scene;
        var n = h.Step;

        if (n == 2100)
        {
            Assert.Equal(Enumerable.Repeat(2100, 12), h.PlaySteps("pop"));

            // The 12 pops are drawn this step, at full opacity, 120×120 at (0, 0).
            var pops = Tex(d, "pop").ToList();
            Assert.Equal(12, pops.Count);
            Assert.All(pops, q => Assert.Equal((0f, 0f, 120f, 120f, 1f), (q.X, q.Y, q.W, q.H, q.A)));
        }

        if (n == 7980)
        {
            Assert.Equal(new[] { 898, 7980 }, h.PlaySteps("cheer"));
            Assert.Empty(h.PlaySteps("boo"));
            Assert.True(s.GameWon);
            Assert.Equal("Game Won!!!", s.BannerText.Text);
            Assert.Equal(-0.5f * h.Sprites.MeasureString("Game Won!!!", "bubblegum_64", 52f), s.BannerText.X);
            Assert.Equal(
                new[]
                {
                    "Hey, Great Work Brown!", "You won enough presents", "Will you...", "Play again?",
                    "or Party? (Heart)", "Tap below...",
                },
                s.Bubble.Lines.Select(l => l.Text));
        }

        if (n == 8088)
        {
            var thumb = Assert.Single(Tex(d, "thumb_up"));
            Assert.Equal((0f, 1f, 0f, 1f), (thumb.R, thumb.G, thumb.B, thumb.A));
            Assert.Empty(Tex(d, "thumb_down"));
            Assert.Empty(Tex(d, "cy-introface"));
        }

        if (n == 8232)
        {
            var f = CountAfter(n - 7980, 12.0) / 12.0;
            Near(CyY(Quadin((f - 0.3) / (0.4 - 0.3))), Assert.Single(Tex(d, "cy-introface")).Y, 1e-3);
        }

        if (n == 8412)
        {
            Assert.Single(Tex(d, "speechbubble"));
        }

        if (n == 8628)
        {
            var f = (float)Quadin(((CountAfter(n - 7980, 12.0) / 12.0) - 0.8) / (1.0 - 0.8));
            var restart = Assert.Single(Tex(d, "button_restart"));
            Assert.Equal((-200f, -150f, 138f, 138f, 0.1f), (restart.X, restart.Y, restart.W, restart.H, restart.Depth));
            NearColour(restart, f, 0f, 1f, 0f, 1f);
            var heart = Assert.Single(Tex(d, "button_heart"));
            Assert.Equal((0f, -150f, 138f, 138f, 0.1f), (heart.X, heart.Y, heart.W, heart.H, heart.Depth));
            NearColour(heart, f, 1f, 0.08f, 0.6f, 1f);
        }
    }

    [Fact]
    public void WonRound_Timeline_HeartToParty()
    {
        var h = new Harness(RoundStart + ",8700:move=400/450,8701:release");
        var s = h.Scene;
        var runCount = 0.0;

        while (h.Step < 8941)
        {
            var d = h.Next();
            var n = h.Step;
            CheckUpToEndGame(h, d, ref runCount);
            CheckWonEndGame(h, d);

            if (n == 2099)
            {
                ScoreTwelve(h);
            }

            if (n == 2101)
            {
                var score = d.Requests.OfType<TextRequest>().Last();
                Assert.Equal(Hud("Score : 12/12", 20f, 1f, 1f, 0f, 1f), score);
            }

            if (n == 8701)
            {
                Assert.Equal(new[] { 730, 1800, 8701 }, h.PlaySteps("select"));
                Assert.Equal((GameStage.HeadingToParty, 0.0), (s.Stage, s.Count));
            }

            if (n == 8772)
            {
                // Fraction ≤ 0.3: CY and the buttons fade; the camera has not moved.
                Assert.Empty(Tex(d, "whitepixel"));
                Assert.Equal(Vector2.Zero, h.CameraAfterUpdate);
                var g = (float)(1.0 - Quadin(CountAfter(72 - 1, 4.0) / 4.0 / 0.3));
                NearColour(Assert.Single(Tex(d, "button_heart")), g, 1f, 0.08f, 0.6f, 1f);
            }

            if (n == 8773)
            {
                // The pan starts (sceneGame.js:92-114): render camera up, black rect at it with alpha h.
                var hFrac = ((CountAfter(72, 4.0) / 4.0) - 0.3) / (1.0 - 0.3);
                var black = Assert.Single(Tex(d, "whitepixel"));
                Near(hFrac, black.A, 1e-6);
                Assert.Equal((800f, 600f, 0.2f, 0f, 0f, 0f), (black.W, black.H, black.Depth, black.R, black.G, black.B));
                Assert.Equal(0f, h.CameraAfterUpdate.X);
                Near(200.0 + ((1.0 - Quadin(hFrac)) * (0.0 - 200.0)), h.CameraAfterUpdate.Y, 1e-4);
                Assert.Equal((h.CameraAfterUpdate.X, h.CameraAfterUpdate.Y), (black.X, black.Y));
                Assert.Empty(Tex(d, "button_heart"));
            }

            if (n == 8940)
            {
                Assert.Equal("Game", h.Current.Name);
                Assert.False(h.Sound.IsFading("toejam_2"));
                Assert.DoesNotContain(h.Backend.VolumeHistory, v => v.Name == "toejam_2");
            }
        }

        // Step 8941: count 4, the fade starts at 0.9 and the Party is entered after the step.
        Assert.Equal(1, h.Backend.VolumeHistory.Count(v => v == ("toejam_2", 0.9f)));
        Assert.True(h.Sound.IsFading("toejam_2"));
        Assert.Equal("Party", h.Current.Name);
        Assert.Same(h.Party, h.Current);
        Assert.Equal(new[] { 0 }, h.PlaySteps("toejam_2"));
        AssertNoStop(h);
    }

    [Fact]
    public void WonRound_RestartButton()
    {
        var h = new Harness(RoundStart + ",8700:move=200/450,8701:release");
        var s = h.Scene;
        var runCount = 0.0;

        while (h.Step < 8762)
        {
            var d = h.Next();
            var n = h.Step;
            CheckUpToEndGame(h, d, ref runCount);
            CheckWonEndGame(h, d);
            if (n == 2099)
            {
                ScoreTwelve(h);
            }

            if (n == 8701)
            {
                Assert.Equal(new[] { 730, 1800, 8701 }, h.PlaySteps("select"));
                Assert.Equal((GameStage.ResetGame, 0.0), (s.Stage, s.Count));

                // The end-game step that saw the release drew the buttons at full colour.
                NearColour(Assert.Single(Tex(d, "button_restart")), 1f, 0f, 1f, 0f, 1f);
            }

            if (n == 8702)
            {
                // reset_game's first step (sceneGame.js:377-390): CY held, the buttons at 1 − quadin(S / 1).
                var f = (float)(1.0 - Quadin(CountAfter(1, 1.0)));
                NearColour(Assert.Single(Tex(d, "button_heart")), f, 1f, 0.08f, 0.6f, 1f);
                Assert.Single(Tex(d, "cy-introface"));
            }
        }

        Assert.Equal(GameStage.GameCountDown, s.Stage);
        Assert.Equal("Game", h.Current.Name);
        AssertNoStop(h);
    }

    [Fact]
    public void EndGame_LostReleasesJustOutsideTheButtonDoNothing()
    {
        // World x = window x − 400: 469 → 69 and 331 → −69 are the restart button's edges (cx 0, strict tests).
        var h = new Harness(RoundStart
            + ",8700:move=469/450,8701:release,8702:move=331/450,8703:release,8704:move=400/450,8705:release");
        while (h.Step < 8705)
        {
            h.Next();
            if (h.Step is 8701 or 8703 or 8704)
            {
                Assert.Equal(GameStage.EndGame, h.Scene.Stage);
                Assert.Equal(new[] { 730, 1800 }, h.PlaySteps("select"));
            }
        }

        Assert.Equal(new[] { 730, 1800, 8705 }, h.PlaySteps("select"));
        Assert.Equal(GameStage.ResetGame, h.Scene.Stage);
    }

    [Fact]
    public void EndGame_WonReleasesJustOutsideTheButtonsDoNothing()
    {
        // 131 → −269 and 269 → −131 are the restart button's edges (cx −200); 331 → −69 and 469 → 69 the heart's (cx 0).
        var h = new Harness(RoundStart
            + ",8700:move=131/450,8701:release,8702:move=269/450,8703:release,8704:move=331/450,8705:release"
            + ",8706:move=469/450,8707:release,8708:move=200/450,8709:release");
        while (h.Step < 8709)
        {
            h.Next();
            if (h.Step == 2099)
            {
                ScoreTwelve(h);
            }

            if (h.Step is >= 8700 and < 8709)
            {
                Assert.Equal(GameStage.EndGame, h.Scene.Stage);
                Assert.Equal(new[] { 730, 1800 }, h.PlaySteps("select"));
            }
        }

        Assert.True(h.Scene.GameWon);
        Assert.Equal(new[] { 730, 1800, 8709 }, h.PlaySteps("select"));
        Assert.Equal(GameStage.ResetGame, h.Scene.Stage);
    }

    [Fact]
    public void CountDown_DrawAtFractions()
    {
        var h = new Harness();
        foreach (var (fraction, text) in new[] { (0.1, "3"), (0.35, "2"), (0.6, "1"), (0.9, "PLAY!") })
        {
            // sceneGame.js:879-940, computed here.
            var per = (int)Math.Floor(fraction / 0.25);
            if (per == 4)
            {
                per = 3;
            }

            var frac = (fraction - (per * 0.25)) / 0.25;
            double a;
            if (per < 3)
            {
                a = 3.0 * (1.0 - frac);
                a = a > 1.0 ? 1.0 : Quadin(a);
            }
            else
            {
                a = (Math.Sin(4.0 * 2.0 * Math.PI * frac) + 1.0) * 0.5;
            }

            var beeps = h.Backend.PlayCount("keypad_beep");
            var list = new StepDrawList();
            h.Scene.DrawGameCountDown(list, fraction);
            Assert.Equal(beeps + 1, h.Backend.PlayCount("keypad_beep"));

            var t = Assert.IsType<TextRequest>(Assert.Single(list.Requests));
            Assert.Equal((false, text, "bubblegum_64", 128f, 0f, 64f, 0.3f, Justify.Centre),
                (t.Gui, t.Text, t.Font, t.Size, t.X, t.Y, t.Depth, t.Justify));
            Near(0.8 * a, t.R, 1e-6);
            Assert.Equal(0f, t.G);
            Near(0.4 * a, t.B, 1e-6);
            Near(a, t.A, 1e-6);
            if (per < 3)
            {
                Assert.Equal(1.0, a);
            }
            else
            {
                Near((Math.Sin(8.0 * Math.PI * 0.6) + 1.0) / 2.0, a, 1e-9);
            }
        }

        // last_per has advanced past 3: a fifth call does not beep.
        var before = h.Backend.PlayCount("keypad_beep");
        h.Scene.DrawGameCountDown(new StepDrawList(), 1.0);
        Assert.Equal(before, h.Backend.PlayCount("keypad_beep"));
    }

    [Fact]
    public void Pops_AreBuiltOnceAndNotResetByTheCountdown()
    {
        var h = new Harness(RoundStart);
        PopManager? pops = null;
        while (h.Step < 2041)
        {
            h.Next();
            if (h.Step == 1)
            {
                pops = h.Scene.Pops;
            }

            if (h.Step == 2030)
            {
                // A pop made during the countdown survives its end (sceneGame.js:35-36: never reset).
                h.Scene.Pops.Create(10, 20);
            }
        }

        Assert.Same(pops, h.Scene.Pops);
        var pop = Assert.Single(h.Scene.Pops.Pops, p => p.Active);
        Assert.Equal((10.0, 20.0), (pop.X, pop.Y));
    }
}
