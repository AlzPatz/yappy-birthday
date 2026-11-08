using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>popManager.js with Q4 fixed (the fade divides by main.pop_frac_fading).</summary>
public class PopManagerTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private static double Quadin(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    private static (PopManager Pops, FakeSoundBackend Backend) Make()
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        return (new PopManager(sound), backend);
    }

    [Fact]
    public void Create_PlaysPopEvenWhenFull()
    {
        var (pops, backend) = Make();
        for (var i = 0; i < 31; i++)
        {
            pops.Create(i, -i);
            Assert.Equal(i + 1, backend.PlayCount("pop"));
        }

        Assert.Equal(30, pops.Pops.Count(p => p.Active));
        Assert.Equal((29.0, -29.0), (pops.Pops[29].X, pops.Pops[29].Y));
    }

    [Fact]
    public void Opacity_Q4()
    {
        var (pops, _) = Make();
        pops.Create(0, 0);
        pops.Create(15, 25);
        var life = 0.8;
        var fullSteps = 0;

        for (var k = 1; k <= 50; k++)
        {
            var d = new StepDrawList();
            pops.Update(d);
            var drawn = d.Requests.OfType<SpriteRequest>().ToList();

            if (k <= 48)
            {
                // popManager.js:36-46 with Q4, computed here.
                life -= S;
                if (life < 0.0)
                {
                    life = 0.0;
                }

                var f = life / 0.8;
                f = f <= 0.4 ? f / 0.4 : 1.0;
                var o = Quadin(f);

                Assert.Equal(2, drawn.Count);
                for (var slot = 0; slot < 2; slot++)
                {
                    var q = drawn[slot];
                    Assert.False(float.IsNaN(q.A));
                    Near(o, q.A, 1e-6);
                    Assert.Equal((q.A, q.A, q.A), (q.R, q.G, q.B));
                    Assert.Equal(("pop", 120f, 120f, 0f, (float)(0.4 + (0.001 * slot))),
                        (q.Tex, q.W, q.H, q.RotDeg, q.Depth));
                }

                Assert.Equal((15f, 25f), (drawn[1].X, drawn[1].Y));
                if (o == 1.0)
                {
                    fullSteps++;
                }

                Assert.True(pops.Pops[0].Active);
            }

            if (k == 48)
            {
                // The 48th step (48 · S > 0.8) floors the life at 0: drawn at 0.
                Assert.Equal(0.0, pops.Pops[0].Life);
                Assert.Equal(0f, drawn[0].A);
            }

            if (k == 49)
            {
                // life == 0: inactive, not drawn.
                Assert.Empty(drawn);
                Assert.False(pops.Pops[0].Active);
            }
        }

        // Full opacity for the first 60 % of the 48-step life: 28 steps (life > 0.32 while k · S < 0.48).
        Assert.Equal(28, fullSteps);
    }
}
