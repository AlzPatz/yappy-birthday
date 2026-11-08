using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>presentManager.js with hitboxManager.js's present boxes, Q20 fixed.</summary>
public class PresentManagerTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private sealed class Rig
    {
        public Rig() => Presents = new PresentManager(Hitboxes, new GameCamera(), (p, x, y) => Hits.Add((p, x, y)));

        public HitboxManager Hitboxes { get; } = new();
        public PresentManager Presents { get; }
        public List<(Present P, double X, double Y)> Hits { get; } = [];

        public StepDrawList Next()
        {
            var d = new StepDrawList();
            Presents.Update(d);
            return d;
        }
    }

    [Fact]
    public void Create_SetsFieldsAndRegistersBox()
    {
        var rig = new Rig();
        var p = rig.Presents.Create(12.5, -40.0, 0.5, 6.0, 90.0, 2)!;
        Assert.NotNull(p);
        Assert.True(p.Active && !p.IsFrozen);
        Assert.Equal((12.5, -40.0, 0.5, 6.0, 90.0, 2, 0.0, 1.0, 1.0),
            (p.X, p.Y, p.Vx, p.Vy, p.Vr, p.Type, p.Angle, p.Opacity, p.Life));
        Assert.True(p.HitboxIndex >= 0);
        var box = rig.Hitboxes.Hitboxes[p.HitboxIndex];
        Assert.True(box.Active && !box.Persists && !box.Sticky);
        Assert.Equal((12.5, -40.0, 40.0, 40.0, 0.0), (box.X, box.Y, box.W, box.H, box.Angle));

        // 20 slots (mainScreen.js:166): the 21st has none.
        for (var i = 1; i < 20; i++)
        {
            Assert.NotNull(rig.Presents.Create(0, 0, 0, 0, 0, 0));
        }

        Assert.Null(rig.Presents.Create(0, 0, 0, 0, 0, 0));
        Assert.All(rig.Presents.Presents, q => Assert.True(q.Active));
    }

    [Fact]
    public void Update_EulerWithGravity_AndDraw()
    {
        var rig = new Rig();
        var p = rig.Presents.Create(-30.0, -146.0, 0.7, 6.5, 200.0, 1)!;
        double x = -30.0, y = -146.0, vy = 6.5, angle = 0.0;

        for (var k = 1; k <= 60; k++)
        {
            var d = rig.Next();

            // presentManager.js:45-59: × 10/800 into metres, vy first, back × 80.
            var xm = x * (10.0 / 800.0);
            var ym = y * (10.0 / 800.0);
            vy += -4.9 * S;
            xm += 0.7 * S;
            ym += vy * S;
            angle += 200.0 * S;
            if (angle > 360.0)
            {
                angle -= 360.0;
            }

            x = xm * 80.0;
            y = ym * 80.0;
            Near(x, p.X, 1e-9);
            Near(y, p.Y, 1e-9);
            Near(vy, p.Vy, 1e-9);
            Near(angle, p.Angle, 1e-9);

            var q = Assert.Single(d.Requests.OfType<SpriteRequest>());
            Assert.Equal(("present_1", (float)p.X, (float)p.Y, 40f, 40f, (float)p.Angle, 0.49f, 1f),
                (q.Tex, q.X, q.Y, q.W, q.H, q.RotDeg, q.Depth, q.A));
        }

        Assert.False(p.IsFrozen);
    }

    [Fact]
    public void Hitbox_FollowsPresent_RotatedRectangle()
    {
        var rig = new Rig();
        var p = rig.Presents.Create(0.0, -146.0, -0.4, 7.0, -300.0, 0)!;
        var index = p.HitboxIndex;

        for (var k = 0; k < 90; k++)
        {
            rig.Next();
            var box = rig.Hitboxes.Hitboxes[index];
            Assert.True(box.Active);
            Assert.Equal((p.X, p.Y, p.Angle), (box.X, box.Y, box.Angle));

            // The corners TL, TR, BR, BL are (±20, ±20) rotated by Angle about the centre (hitboxManager.js:98-135, Q8/Q9).
            (double X, double Y)[] local = [(-20.0, 20.0), (20.0, 20.0), (20.0, -20.0), (-20.0, -20.0)];
            var rad = p.Angle * Math.PI / 180.0;
            for (var c = 0; c < 4; c++)
            {
                var (lx, ly) = local[c];
                Near((lx * Math.Cos(rad)) - (ly * Math.Sin(rad)) + p.X, box.Corners[c].X, 1e-9);
                Near((lx * Math.Sin(rad)) + (ly * Math.Cos(rad)) + p.Y, box.Corners[c].Y, 1e-9);
            }

            // A true rectangle: all four sides 40 long.
            for (var c = 0; c < 4; c++)
            {
                var a = box.Corners[c];
                var b = box.Corners[(c + 1) % 4];
                Near(40.0, Math.Sqrt(((a.X - b.X) * (a.X - b.X)) + ((a.Y - b.Y) * (a.Y - b.Y))), 1e-9);
            }
        }
    }

    [Fact]
    public void FreezesBelowMinus222_ThenFadesOver120Steps_Q20()
    {
        var rig = new Rig();
        var first = rig.Presents.Create(0, 0, 0, 0, 0, 0)!;
        var firstBox = first.HitboxIndex;
        Assert.Equal(0, firstBox);

        var freezeStep = 0;
        for (var k = 1; k < 200 && freezeStep == 0; k++)
        {
            var yBefore = first.Y;
            rig.Next();
            if (first.IsFrozen)
            {
                freezeStep = k;

                // Frozen on the first step its box centre is below cameraWorldBottom + (128 − 50) = −222.
                Assert.True(first.Y < -222.0 && yBefore >= -222.0, $"{yBefore} → {first.Y}");
                Assert.Equal(1.0, first.Life);
                Assert.Equal(-1, first.HitboxIndex);
                Assert.False(rig.Hitboxes.Hitboxes[firstBox].Active);
            }
            else
            {
                Assert.True(rig.Hitboxes.Hitboxes[firstBox].Active);
            }
        }

        Assert.True(freezeStep > 0);

        // A newer present takes the freed box slot; vy 5 m/s keeps it in the air for ≈ 150 steps (> 120).
        var second = rig.Presents.Create(0, 0, 0, 5, 0, 1)!;
        Assert.Equal(firstBox, second.HitboxIndex);
        var frozenY = first.Y;

        for (var k = 1; k <= 130; k++)
        {
            var d = rig.Next();
            Assert.Equal(frozenY, first.Y);
            Assert.False(second.IsFrozen);

            // Q20: the older present never deregisters the slot the newer one now holds.
            Assert.True(rig.Hitboxes.Hitboxes[second.HitboxIndex].Active, $"frozen step {k}");

            if (k < 120)
            {
                Assert.True(first.Active);
                Near(Math.Max(0.0, 1.0 - (k * 0.5 * S)), first.Life, 1e-12);
                var drawn = Assert.Single(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "present_0");
                Near(first.Life, drawn.A, 1e-6);
            }
            else if (k == 120)
            {
                // Drawn at 0 on its last step, then gone.
                Assert.Equal(0.0, first.Life);
                Assert.False(first.Active);
                Assert.Equal(0f, Assert.Single(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "present_0").A);
            }
            else
            {
                Assert.False(first.Active);
                Assert.DoesNotContain(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "present_0");
            }
        }
    }

    [Fact]
    public void OnHit_ReceivesPresentAndItsPosition()
    {
        var rig = new Rig();
        var p = rig.Presents.Create(10.0, -100.0, 0.3, 4.0, 45.0, 0)!;
        rig.Next();
        rig.Next();

        rig.Hitboxes.Hitboxes[p.HitboxIndex].OnHit!();
        var hit = Assert.Single(rig.Hits);
        Assert.Same(p, hit.P);
        Assert.Equal((p.X, p.Y), (hit.X, hit.Y));
    }

    [Fact]
    public void Reset_ClearsEverySlot()
    {
        var rig = new Rig();
        rig.Presents.Create(0, 0, 0, 0, 0, 0);
        rig.Presents.Reset();
        Assert.Equal(20, rig.Presents.Presents.Count);
        Assert.All(rig.Presents.Presents, q => Assert.False(q.Active));
    }
}
