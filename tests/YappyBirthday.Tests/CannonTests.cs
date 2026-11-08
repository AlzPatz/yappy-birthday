using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>cannon.js with the Game's tuning (mainScreen.js:247-257), seeded, with Q2 and Q3 fixed.</summary>
public class CannonTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private sealed class Rig
    {
        public Rig(int seed)
        {
            Sound = new SoundManager(Backend);
            SoundTable.LoadAll(Sound, "/any");
            Hitboxes = new HitboxManager();
            Presents = new PresentManager(Hitboxes, new GameCamera(), (_, _, _) => { });
            Cannon = new Cannon(Sound, new Random(seed), Presents);
            Cannon.Init();
        }

        public FakeSoundBackend Backend { get; } = new();
        public SoundManager Sound { get; }
        public HitboxManager Hitboxes { get; }
        public PresentManager Presents { get; }
        public Cannon Cannon { get; }

        public int Step { get; private set; }

        /// <summary>One round step: the cannon with fraction n · S / 99 (Q2), then the presents.</summary>
        public StepDrawList Next()
        {
            Step++;
            var draw = new StepDrawList();
            Cannon.Update(Step * S / 99.0, draw);
            Presents.Update(draw);
            return draw;
        }
    }

    [Fact]
    public void Init_Numbers()
    {
        var c = new Rig(1).Cannon;
        Assert.Equal(21, c.MinTotalNumPresents);
        Assert.Equal(99.0 / 21.0, c.AvSpacing);
        Assert.Equal(Math.Min(0.4 * (99.0 / 21.0), 2.0), c.MinSpacing);
        Assert.Equal(10.0 * (1.0 / (c.AvSpacing - c.MinSpacing)), c.PresentChance);
        Near(Math.Sqrt(2.0 * 4.9 * ((300.0 + 146.0) * (10.0 / 800.0))), c.MaxYSpeed, 1e-12);
        Near(Math.Sqrt(2.0 * 4.9 * ((0.0 + 146.0) * (10.0 / 800.0))), c.MinYSpeed, 1e-12);
        Assert.Equal((0, 0.0, 0.0, 0.0), (c.NumPresentsFired, c.X, c.CountLastPresent, c.ChangeCount));
        Assert.Equal(-146.0, Cannon.LaunchY);
        Assert.Equal(-166.0, Cannon.Y);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(31337)]
    public void FirstShot_BrakesToExactZero_Q2Q3(int seed)
    {
        var rig = new Rig(seed);
        var c = rig.Cannon;

        rig.Next();
        Assert.Equal(CannonState.Firing, c.State);
        Assert.Equal(0, rig.Backend.PlayCount("cannon"));

        rig.Next();
        Assert.Equal(0.0, c.XVel);
        Assert.Equal(0, rig.Backend.PlayCount("cannon"));
        Assert.Equal(CannonState.Firing, c.State);

        rig.Next();
        Assert.Equal(1, rig.Backend.PlayCount("cannon"));
        Assert.Equal(1, c.NumPresentsFired);
        Assert.Equal(CannonState.Pausing, c.State);
        Assert.Single(rig.Presents.Presents, p => p.Active);

        // Q3: no creep and no wheel turn through the 0.3 s pause.
        var (x, rot) = (c.X, c.WheelRotation);
        for (var k = 0; k < 17; k++)
        {
            rig.Next();
            Assert.Equal(CannonState.Pausing, c.State);
            Assert.Equal((x, rot, 0.0), (c.X, c.WheelRotation, c.XVel));
        }

        // The 18th pause step passes 0.3 s (18 · S > 0.3).
        rig.Next();
        Assert.Equal(CannonState.Moving, c.State);
        Assert.Equal((x, rot), (c.X, c.WheelRotation));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(31337)]
    public void Guarantee_Holds_Over99s_AndMotionFollowsTheRules(int seed)
    {
        var rig = new Rig(seed);
        var c = rig.Cannon;
        var seen = new bool[PresentManager.GameMaxNumberPresents];
        var apexes = 0;

        while (rig.Step < 5940)
        {
            var rotBefore = c.WheelRotation;
            var d = rig.Next();
            var n = rig.Step;

            // Lag allowance of 41 steps: 20 brake steps from 300 px/s (15 px/s per step), 18 pause steps, and the
            // transitions; the threshold moves by one only every 99/21 s (≈ 283 steps).
            if (n > 41)
            {
                var required = Math.Floor(((n - 41) * S / 99.0) * 21.0) + 1.0;
                Assert.True(c.NumPresentsFired >= required, $"step {n}: fired {c.NumPresentsFired} < {required}");
            }

            // cannon.js:129: the wheels turn by the distance rolled this step.
            Near(rotBefore - (((c.XVel * S) / 18.0) * (360.0 / (2.0 * Math.PI))), c.WheelRotation, 1e-9);

            // The range flips at −100 / 250, then the cannon decelerates at 900 px/s² from up to 300 px/s:
            // 5 px past the end on the flip step plus Σ 15·k·S for k = 1..19 ≈ 47.5 px. 60 px is that bound rounded up
            // (provisional; seeds 1, 7 and 31337 are the evidence).
            Assert.InRange(c.X, -100.0 - 60.0, 250.0 + 60.0);

            // The base and the wheels are drawn every step.
            Assert.Single(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "cannon_base");
            Assert.Equal(2, d.Requests.OfType<SpriteRequest>().Count(q => q.Tex == "cannon_wheel"));

            // Every newly launched present's apex (computed from vy) is within present_min_y .. present_max_y.
            for (var i = 0; i < seen.Length; i++)
            {
                var p = rig.Presents.Presents[i];
                if (p.Active && !seen[i])
                {
                    // Created this step at the launch point and moved once: undo one Euler step to its launch vy.
                    var vy0 = p.Vy - (-4.9 * S);
                    var apexPx = ((-146.0 * (10.0 / 800.0)) + ((vy0 * vy0) / (2.0 * 4.9))) * 80.0;

                    // ± 1e-9 px: the round-off of the sqrt / square round trip at either end.
                    Assert.InRange(apexPx, -1e-9, 300.0 + 1e-9);
                    Assert.True(vy0 >= c.MinYSpeed - 1e-12 && vy0 < c.MaxYSpeed + 1e-12);
                    apexes++;
                }

                seen[i] = p.Active;
            }
        }

        Assert.True(c.NumPresentsFired >= 21, $"fired {c.NumPresentsFired}");
        Assert.True(apexes >= 21);
        Assert.Equal(c.NumPresentsFired, rig.Backend.PlayCount("cannon"));
    }

    [Fact]
    public void EjectionCloud_FadesOverOneSecond()
    {
        var rig = new Rig(3);
        rig.Next();
        rig.Next();
        var d = rig.Next();
        var x = rig.Cannon.X;

        // cannon.js:53-64: at (x, y + 96) = (x, −70); drawn at 1 − count.
        var cloud = Assert.Single(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "cannon_eject");
        Assert.Equal(((float)x, -70f, 70f, 70f, 0.42f), (cloud.X, cloud.Y, cloud.W, cloud.H, cloud.Depth));
        Near(1.0 - S, cloud.A, 1e-6);
    }
}
