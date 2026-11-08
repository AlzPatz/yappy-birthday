using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// fireworkManager.js, simpleFirework.js, explosions.js and particles.js with the Game's settings (sceneGame.js:40-60):
/// Q5 (degrees, scaled by StarSpinScale), Q7 (dust), the 0-life exhaust skip and the explosion depth fix.
/// </summary>
public class FireworksTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private sealed class Rig
    {
        public Rig(int seed, double chance)
        {
            Sound = new SoundManager(Backend);
            SoundTable.LoadAll(Sound, "/any");
            var random = new Random(seed);
            Particles = new ParticleManager(random);
            Particles.Init(50.0 / 180.0, -9.8);
            Explosions = new ExplosionManager(Particles, Sound, random);
            Explosions.Init(false, 50.0 / 180.0, -9.8, 10, 10.0);
            Fireworks = new FireworkManager(Particles, Explosions, Sound, random);
            Fireworks.Init(155, -70, -25, 290, 335, 10, 3.0, true, 10, 1.8, 3, chance, -9.8, 0.78);
        }

        public FakeSoundBackend Backend { get; } = new();
        public SoundManager Sound { get; }
        public ParticleManager Particles { get; }
        public ExplosionManager Explosions { get; }
        public FireworkManager Fireworks { get; }

        /// <summary>The Game's slot order (sceneGame.js:130-132), into one list.</summary>
        public StepDrawList Next()
        {
            var d = new StepDrawList();
            Fireworks.Update(d);
            Explosions.Update(d);
            Particles.Update(d);
            return d;
        }
    }

    private static List<SpriteRequest> Tex(StepDrawList d, string tex) =>
        d.Requests.OfType<SpriteRequest>().Where(q => q.Tex == tex).ToList();

    [Fact]
    public void Chance_IsPerStep()
    {
        var none = new Rig(5, 0.0);
        for (var k = 0; k < 2000; k++)
        {
            none.Next();
        }

        Assert.Equal(0, none.Backend.PlayCount("firework_launch_quiet"));
        Assert.All(none.Fireworks.Rockets, r => Assert.False(r.Active));

        var every = new Rig(5, 1.0);
        for (var k = 1; k <= 60; k++)
        {
            every.Next();
            Assert.Equal(Math.Min(k, 50), every.Backend.PlayCount("firework_launch_quiet"));
            Assert.Equal(Math.Min(k, 50), every.Fireworks.Rockets.Count(r => r.Active));
        }

        Assert.Equal(0, every.Backend.PlayCount("firework_launch"));
        Assert.False(every.Fireworks.Generate());
    }

    [Fact]
    public void Generate_MatchesFormulas()
    {
        const int seed = 424242;
        var rig = new Rig(seed, 0.0);
        var twin = new Random(seed);

        Assert.True(rig.Fireworks.Generate());
        var rocket = rig.Fireworks.Rockets[0];

        // fireworkManager.js:56-75.
        var tx = -25.0 + (twin.NextDouble() * 360.0);
        var ty = 10.0 + (twin.NextDouble() * 280.0);
        var dx = (tx - 155.0) * 3.0;
        var dy = (ty - -70.0) * 3.0;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        var (nx, ny) = (dx / len, dy / len);
        var acc = 0.5 * (((2.0 * dy) / (1.8 * 1.8)) - -9.8) / ny;
        Near(nx, rocket.Nx, 1e-12);
        Near(ny, rocket.Ny, 1e-12);
        Near(acc, rocket.Acc, 1e-12 * Math.Abs(acc));

        // simpleFirework.js:19-21: r, g, b in that order.
        Near(0.25 + (0.75 * twin.NextDouble()), rocket.R, 1e-15);
        Near(0.25 + (0.75 * twin.NextDouble()), rocket.G, 1e-15);
        Near(0.25 + (0.75 * twin.NextDouble()), rocket.B, 1e-15);
        Assert.True(rocket.Active);
        Assert.Equal((155.0, -70.0, 0.0), (rocket.X, rocket.Y, rocket.Timer));
        Assert.Equal(1, rig.Backend.PlayCount("firework_launch_quiet"));

        Near((50.0 / 110.0) * 10.0, rig.Fireworks.FwWidth, 1e-12);
        Near((110.0 / 50.0) * 10.0, rig.Fireworks.FwHeight, 1e-12);

        // The first update draws it along its direction (velocity was 0, so n is the launch n).
        var d = rig.Next();
        var q = Assert.Single(Tex(d, "firework"));
        Assert.Equal((float)(-90.0 + (Math.Atan2(rocket.Ny, rocket.Nx) * (180.0 / Math.PI))), q.RotDeg);
        Assert.Equal((0.78f, (float)rig.Fireworks.FwWidth, (float)rig.Fireworks.FwHeight, 1f),
            (q.Depth, q.W, q.H, q.A));
        Assert.Equal(((float)rocket.R, (float)rocket.G, (float)rocket.B), (q.R, q.G, q.B));

        // A second rocket's depth is draw_depth + 0.001 · index.
        Assert.True(rig.Fireworks.Generate());
        var d2 = rig.Next();
        Assert.Contains(Tex(d2, "firework"), r => r.Depth == (float)(0.78 + 0.001));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99)]
    [InlineData(31337)]
    public void Pops_At3s_With30Stars_10Dust_QuietPop_Q7(int seed)
    {
        var rig = new Rig(seed, 0.0);
        Assert.True(rig.Fireworks.Generate());
        var rocket = rig.Fireworks.Rockets[0];

        for (var k = 1; k <= 181; k++)
        {
            var d = rig.Next();
            var pops = rig.Backend.PlayCount("firework_pop_1_quiet") + rig.Backend.PlayCount("firework_pop_2_quiet");
            if (k < 180)
            {
                Assert.True(rocket.Active);
                Assert.Single(Tex(d, "firework"));
                Assert.Empty(Tex(d, "star-small"));
                Assert.Equal(0, pops);
                if (rocket.Timer <= 1.8)
                {
                    Assert.NotEmpty(Tex(d, "bg_particle"));
                }
            }
            else if (k == 180)
            {
                // 180 · S ≥ 3: drawn once more, then it bursts.
                Assert.False(rocket.Active);
                Assert.Single(Tex(d, "firework"));
                Assert.Equal(30, Tex(d, "star-small").Count);
                Assert.Equal(10, Tex(d, "bg_particle").Count);
                Assert.Equal(1, pops);
            }
            else
            {
                Assert.Empty(Tex(d, "firework"));
                Assert.Equal(30, Tex(d, "star-small").Count);
            }
        }

        Assert.Equal(0, rig.Backend.PlayCount("firework_pop_1") + rig.Backend.PlayCount("firework_pop_2"));
    }

    [Fact]
    public void StarRotation_InDegrees_WithSpinScale_Q5()
    {
        Assert.Equal(0.25, ExplosionManager.StarSpinScale);
        var rig = new Rig(77, 0.0);
        rig.Explosions.Trigger(0, 0, 40, 80, 10);
        var pieces = rig.Explosions.Pieces.Take(30).ToList();
        Assert.All(pieces, p => Assert.True(p.Active && Math.Abs(p.Vr) <= 10.0 * 0.25));
        var model = new double[30];

        for (var k = 1; k <= 48; k++)
        {
            var d = new StepDrawList();
            rig.Explosions.Update(d);
            var stars = Tex(d, "star-small");
            Assert.Equal(30, stars.Count);
            for (var i = 0; i < 30; i++)
            {
                model[i] += S * pieces[i].Vr;
                if (model[i] > 2.0 * Math.PI)
                {
                    model[i] -= 2.0 * Math.PI;
                }

                Assert.Equal(model[i], pieces[i].Angle);
                Assert.Equal((float)(model[i] * 180.0 / Math.PI), stars[i].RotDeg);
                Assert.Equal((10f, 10f), (stars[i].W, stars[i].H));
            }
        }

        // The 48th step (48 · S > 0.8) was the last.
        Assert.All(pieces, p => Assert.False(p.Active));
    }

    [Fact]
    public void ExplosionDepth_AllSlotsBelowLandscapeFront()
    {
        var rig = new Rig(8, 0.0);
        for (var t = 0; t < 10; t++)
        {
            rig.Explosions.Trigger(0, 0, 40, 80, 10);
        }

        Assert.All(rig.Explosions.Pieces, p => Assert.True(p.Active));

        // An 11th burst finds no free piece: a no-op apart from its sound and dust.
        rig.Explosions.Trigger(0, 0, 40, 80, 10);

        var d = new StepDrawList();
        rig.Explosions.Update(d);
        var stars = Tex(d, "star-small");
        Assert.Equal(300, stars.Count);
        Assert.All(stars, q => Assert.True(q.Depth < 0.78f, $"depth {q.Depth}"));
        Assert.Equal(stars.Max(q => q.Depth), stars[299].Depth);
        Assert.True(ExplosionManager.DepthOf(299) < 0.78f);
        Assert.True(ExplosionManager.DepthOf(299) > ExplosionManager.DepthOf(298));
        Assert.Equal(300, stars.Select(q => q.Depth).Distinct().Count());

        // Still behind the castle (0.77, castle.js / mainScreen.js:27), as the JS's stars were.
        Assert.True(ExplosionManager.DepthOf(0) > 0.77f);
    }

    [Fact]
    public void Exhaust_NeverZeroLife_PoolSaturates()
    {
        var rig = new Rig(12, 1.0);
        var sawFull = false;
        for (var k = 1; k <= 100; k++)
        {
            var d = new StepDrawList();
            rig.Fireworks.Update(d);

            var active = rig.Particles.Particles.Count(p => p.Active);
            if (active == ParticleManager.MaxNum)
            {
                sawFull = true;

                // A full pool: both generators are no-ops.
                var before = rig.Particles.Particles.Select(p => (p.X, p.Y, p.Lifetime)).ToList();
                rig.Particles.GenExhaust(0, 0, 0, 1);
                rig.Particles.GenExploDust(0, 0, 10, 80, 160);
                Assert.Equal(before, rig.Particles.Particles.Select(p => (p.X, p.Y, p.Lifetime)).ToList());
            }

            Assert.All(rig.Particles.Particles.Where(p => p.Active), p =>
            {
                Assert.True(p.Lifetime > 0.0);
                Assert.False(double.IsNaN(p.R) || double.IsNaN(p.G) || double.IsNaN(p.B));
                Assert.False(double.IsNaN(p.Vx) || double.IsNaN(p.Vy));
            });

            rig.Particles.Update(d);
            Assert.All(Tex(d, "bg_particle"), q => Assert.False(float.IsNaN(q.A) || float.IsNaN(q.R)));
        }

        Assert.True(sawFull);
    }

    [Fact]
    public void Exhaust_FollowsTheFormula()
    {
        const int seed = 2024;
        var rig = new Rig(seed, 0.0);
        var twin = new Random(seed);
        rig.Particles.GenExhaust(5.0, 6.0, 0.6, 0.8);

        // particles.js:34-75: for each of 10 tries, probability draw then dir_rep.
        for (var n = 0; n < 10; n++)
        {
            Assert.True(twin.NextDouble() < 1.0);
            var dirRep = (twin.NextDouble() * 2.0) - 1.0;
            var intensity = Math.Abs(dirRep);
            var (vnx, vny) = (-0.6, -0.8);
            var (hnx, hny) = (-vny, vnx);
            var dx = (dirRep * hnx) + vnx;
            var dy = (dirRep * hny) + vny;
            var len = Math.Sqrt((dx * dx) + (dy * dy));
            var p = rig.Particles.Particles[n];
            Assert.True(p.Active);
            Assert.Equal((5.0, 6.0, 0.0), (p.X, p.Y, p.Count));
            Near(dx / len * 50.0, p.Vx, 1e-12);
            Near(dy / len * 50.0, p.Vy, 1e-12);
            Near((1.0 - intensity) * 0.6, p.Lifetime, 1e-15);
            Assert.Equal((1.0, 1.0 - intensity, 0.0), (p.R, p.G, p.B));
        }
    }

    [Fact]
    public void ExploDust_Q7_RunsNumTimes()
    {
        var rig = new Rig(3, 0.0);
        rig.Particles.GenExploDust(1.0, 2.0, 10, 80.0, 160.0);
        var dust = rig.Particles.Particles.Where(p => p.Active).ToList();
        Assert.Equal(10, dust.Count);
        Assert.All(dust, p =>
        {
            var speed = Math.Sqrt((p.Vx * p.Vx) + (p.Vy * p.Vy));
            Assert.InRange(speed, 80.0 - 1e-9, 160.0 + 1e-9);
            Assert.Equal(0.6, p.Lifetime);
            Assert.InRange(p.R, 0.6, 1.0);
            Assert.InRange(p.G, 0.0, 1.0);
            Assert.Equal(0.0, p.B);
        });
    }

    [Fact]
    public void Particle_AtLandscapeDepth_DrawnAfter_LandsInFront()
    {
        var rig = new Rig(4, 0.0);
        var list = new StepDrawList();
        list.Draw("landscape", 0, 0, 800, 600, 0, 0.8f, 1, 1, 1, 1, 0, 0, 1, 1);
        rig.Particles.GenExploDust(0, 0, 1, 10, 10);
        rig.Particles.Update(list);

        var particle = Assert.IsType<SpriteRequest>(list.Requests[1]);
        Assert.Equal(("bg_particle", 0.8f), (particle.Tex, particle.Depth));

        var batch = new SpriteBatch(new Dictionary<string, BitmapFont>());
        list.ReplayInto(batch);
        var quads = batch.Flush().ToList();
        var landscape = quads.FindIndex(q => q.Texture == "landscape");
        var spark = quads.FindIndex(q => q.Texture == "bg_particle");
        Assert.True(landscape >= 0 && spark >= 0);

        // Equal JS depth keeps submission order (later on top): the spark comes later and gets the smaller depth.
        Assert.True(spark > landscape);
        Assert.True(quads[spark].Depth < quads[landscape].Depth);
    }
}
