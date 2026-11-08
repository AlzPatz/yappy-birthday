using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>hitboxManager.js with the Q8, Q9 and Q19 fixes.</summary>
public class HitboxManagerTests
{
    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    /// <summary>An arrow whose segment (pos ± n · 40) runs from (x0, y0) to (x1, y1); the length must be 80.</summary>
    private static Arrow ArrowFromSegment(double x0, double y0, double x1, double y1)
    {
        var len = Math.Sqrt(((x1 - x0) * (x1 - x0)) + ((y1 - y0) * (y1 - y0)));
        Near(80.0, len, 1e-9);
        return new Arrow
        {
            Active = true,
            CanCollide = true,
            X = 0.5 * (x0 + x1),
            Y = 0.5 * (y0 + y1),
            Nx = (x1 - x0) / len,
            Ny = (y1 - y0) / len,
        };
    }

    [Fact]
    public void UnrotatedCorners_TlTrBrBl()
    {
        var hb = new HitboxManager();
        var i = hb.Create(false, true, 325.0, -167.7, 20.0, 66.0, 0.0, () => { });
        var box = hb.Hitboxes[i];

        Assert.Equal(0, i);
        Assert.Equal((325.0, -167.7, 20.0, 66.0, 0.0), (box.X, box.Y, box.W, box.H, box.Angle));
        (double X, double Y)[] expected = [(315.0, -134.7), (335.0, -134.7), (335.0, -200.7), (315.0, -200.7)];
        for (var c = 0; c < 4; c++)
        {
            Near(expected[c].X, box.Corners[c].X, 1e-9);
            Near(expected[c].Y, box.Corners[c].Y, 1e-9);
        }
    }

    [Fact]
    public void Rotated30_IsTrueRectangle()
    {
        var hb = new HitboxManager();
        const double cx = 10.0, cy = -20.0, w = 40.0, h = 66.0;
        var box = hb.Hitboxes[hb.Create(false, false, cx, cy, w, h, 30.0, () => { })];

        var r = 30.0 * Math.PI / 180.0;
        (double X, double Y)[] local = [(-w / 2, h / 2), (w / 2, h / 2), (w / 2, -h / 2), (-w / 2, -h / 2)];
        for (var c = 0; c < 4; c++)
        {
            var (x, y) = local[c];
            Near(cx + (x * Math.Cos(r)) - (y * Math.Sin(r)), box.Corners[c].X, 1e-9);
            Near(cy + (x * Math.Sin(r)) + (y * Math.Cos(r)), box.Corners[c].Y, 1e-9);
        }

        double[] sides = [w, h, w, h];
        for (var c = 0; c < 4; c++)
        {
            var a = box.Corners[c];
            var b = box.Corners[(c + 1) % 4];
            var n = box.Corners[(c + 2) % 4];
            var ex = b.X - a.X;
            var ey = b.Y - a.Y;
            Near(sides[c], Math.Sqrt((ex * ex) + (ey * ey)), 1e-9);
            // Right angle at b.
            var fx = n.X - b.X;
            var fy = n.Y - b.Y;
            Near(0.0, (ex * fx) + (ey * fy), 1e-9);
        }
    }

    [Fact]
    public void LeftOnlyAndRightOnlyCrossings_Hit()
    {
        var hb = new HitboxManager();
        var box = hb.Hitboxes[hb.Create(true, true, 0.0, 0.0, 20.0, 66.0, 0.0, () => { })];

        // Crosses x = −10 only (ends at x = −5, inside), and x = +10 only.
        Assert.True(HitboxManager.SegmentCrossesBox(-85.0, 3.0, -5.0, 3.0, box));
        Assert.True(HitboxManager.SegmentCrossesBox(5.0, -3.0, 85.0, -3.0, box));
        Assert.True(hb.CheckArrow(ArrowFromSegment(-85.0, 3.0, -5.0, 3.0), box));
        Assert.True(hb.CheckArrow(ArrowFromSegment(85.0, -3.0, 5.0, -3.0), box));
        // A segment fully above misses.
        Assert.False(hb.CheckArrow(ArrowFromSegment(-40.0, 40.0, 40.0, 40.0), box));
    }

    /// <summary>Liang–Barsky: does the segment touch the closed axis-aligned box?</summary>
    private static bool TouchesBox(double x0, double y0, double x1, double y1, double l, double r, double b, double t)
    {
        double lo = 0.0, hi = 1.0;
        var dx = x1 - x0;
        var dy = y1 - y0;
        (double P, double Q)[] planes = [(-dx, x0 - l), (dx, r - x0), (-dy, y0 - b), (dy, t - y0)];
        foreach (var (p, q) in planes)
        {
            if (p == 0.0)
            {
                if (q < 0.0)
                {
                    return false;
                }

                continue;
            }

            var u = q / p;
            if (p < 0.0)
            {
                lo = Math.Max(lo, u);
            }
            else
            {
                hi = Math.Min(hi, u);
            }
        }

        return lo <= hi;
    }

    private static double PointSegmentDistance(double px, double py, double x0, double y0, double x1, double y1)
    {
        var dx = x1 - x0;
        var dy = y1 - y0;
        var t = Math.Clamp((((px - x0) * dx) + ((py - y0) * dy)) / ((dx * dx) + (dy * dy)), 0.0, 1.0);
        var ex = x0 + (t * dx) - px;
        var ey = y0 + (t * dy) - py;
        return Math.Sqrt((ex * ex) + (ey * ey));
    }

    private static double PointBoxDistance(double px, double py, double l, double r, double b, double t)
    {
        var dx = Math.Max(Math.Max(l - px, 0.0), px - r);
        var dy = Math.Max(Math.Max(b - py, 0.0), py - t);
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    /// <summary>Distance from a segment to a box it does not touch: the nearest of endpoints-to-box and corners-to-segment.</summary>
    private static double SegmentBoxDistance(double x0, double y0, double x1, double y1, double l, double r, double b, double t)
    {
        var d = Math.Min(PointBoxDistance(x0, y0, l, r, b, t), PointBoxDistance(x1, y1, l, r, b, t));
        foreach (var (cx, cy) in new[] { (l, b), (l, t), (r, b), (r, t) })
        {
            d = Math.Min(d, PointSegmentDistance(cx, cy, x0, y0, x1, y1));
        }

        return d;
    }

    /// <summary>True if the segment crosses one of the box's sides strictly, at least 0.01 px inside that side's ends.</summary>
    private static bool CrossesASideWellInside(
        double x0, double y0, double x1, double y1, double l, double r, double b, double t)
    {
        const double margin = 0.01;
        foreach (var sx in new[] { l, r })
        {
            if ((x0 - sx) * (x1 - sx) < 0.0)
            {
                var y = y0 + ((sx - x0) / (x1 - x0) * (y1 - y0));
                if (y >= b + margin && y <= t - margin)
                {
                    return true;
                }
            }
        }

        foreach (var sy in new[] { b, t })
        {
            if ((y0 - sy) * (y1 - sy) < 0.0)
            {
                var x = x0 + ((sy - y0) / (y1 - y0) * (x1 - x0));
                if (x >= l + margin && x <= r - margin)
                {
                    return true;
                }
            }
        }

        return false;
    }

    [Fact]
    public void TenThousandSeededSegments_CrossingsHit_ClearancesMiss()
    {
        var hb = new HitboxManager();
        // The tutorial target's hitbox: (325, −167.7), 20 × 66.
        var box = hb.Hitboxes[hb.Create(true, true, 325.0, -167.7, 20.0, 66.0, 0.0, () => { })];
        const double l = 315.0, r = 335.0, b = -200.7, t = -134.7;
        var random = new Random(20261108);

        var crossings = 0;
        var clearances = 0;
        for (var i = 0; i < 10_000; i++)
        {
            // Endpoints within 60 px of the box; every fourth segment axis-aligned to hit the rounding case (Q19).
            var x0 = l - 60.0 + (random.NextDouble() * 140.0);
            var y0 = b - 60.0 + (random.NextDouble() * 186.0);
            var x1 = l - 60.0 + (random.NextDouble() * 140.0);
            var y1 = b - 60.0 + (random.NextDouble() * 186.0);
            if (i % 4 == 1)
            {
                y1 = y0;
            }
            else if (i % 4 == 3)
            {
                x1 = x0;
            }

            if (x0 == x1 && y0 == y1)
            {
                continue;
            }

            var hit = HitboxManager.SegmentCrossesBox(x0, y0, x1, y1, box);
            if (CrossesASideWellInside(x0, y0, x1, y1, l, r, b, t))
            {
                crossings++;
                Assert.True(hit, $"segment {i} ({x0}, {y0}) → ({x1}, {y1}) crosses a side but missed");
            }
            else if (!TouchesBox(x0, y0, x1, y1, l, r, b, t) && SegmentBoxDistance(x0, y0, x1, y1, l, r, b, t) >= 0.01)
            {
                clearances++;
                Assert.False(hit, $"segment {i} ({x0}, {y0}) → ({x1}, {y1}) clears the box but hit");
            }
        }

        // Both classes are well represented (provisional floor; the seed gives thousands of each).
        Assert.True(crossings > 500, $"only {crossings} crossings");
        Assert.True(clearances > 500, $"only {clearances} clearances");
    }

    [Fact]
    public void NonPersistentDeactivatesOnFirstHit_PersistentStays()
    {
        var hb = new HitboxManager();
        var hits = new List<string>();
        var once = hb.Hitboxes[hb.Create(false, true, 0.0, 0.0, 20.0, 66.0, 0.0, () => hits.Add("once"))];
        var keeps = hb.Hitboxes[hb.Create(true, true, 200.0, 0.0, 20.0, 66.0, 0.0, () => hits.Add("keeps"))];

        Assert.True(hb.CheckArrow(ArrowFromSegment(-85.0, 0.0, -5.0, 0.0), once));
        Assert.False(once.Active);
        Assert.True(hb.CheckArrow(ArrowFromSegment(115.0, 0.0, 195.0, 0.0), keeps));
        Assert.True(hb.CheckArrow(ArrowFromSegment(115.0, 0.0, 195.0, 0.0), keeps));
        Assert.True(keeps.Active);
        Assert.Equal(new[] { "once", "keeps", "keeps" }, hits);
    }

    [Fact]
    public void Create_ReturnsSlotIndex_MinusOneWhenFull_InitClears_Deregister()
    {
        var hb = new HitboxManager();
        for (var i = 0; i < HitboxManager.MaxNumHitboxes; i++)
        {
            Assert.Equal(i, hb.Create(false, false, 0.0, 0.0, 1.0, 1.0, 0.0, () => { }));
        }

        Assert.Equal(-1, hb.Create(false, false, 0.0, 0.0, 1.0, 1.0, 0.0, () => { }));

        hb.Deregister(7);
        Assert.False(hb.Hitboxes[7].Active);
        Assert.Equal(7, hb.Create(false, false, 0.0, 0.0, 1.0, 1.0, 0.0, () => { }));

        hb.Init();
        Assert.Equal(50, hb.Hitboxes.Count);
        Assert.All(hb.Hitboxes, h => Assert.False(h.Active));
    }

    [Fact]
    public void Recalculate_MovesBox()
    {
        var hb = new HitboxManager();
        var i = hb.Create(false, false, 0.0, 0.0, 40.0, 40.0, 0.0, () => { });
        hb.Recalculate(i, 100.0, 50.0, 40.0, 40.0, 90.0);
        var box = hb.Hitboxes[i];
        // TL (−20, 20) rotated 90° CCW is (−20, −20).
        Near(80.0, box.Corners[0].X, 1e-9);
        Near(30.0, box.Corners[0].Y, 1e-9);
        Assert.Equal((100.0, 50.0, 90.0), (box.X, box.Y, box.Angle));
    }
}
