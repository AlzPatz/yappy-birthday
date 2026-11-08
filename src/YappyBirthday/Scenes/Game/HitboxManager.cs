namespace YappyBirthday.Scenes;

/// <summary>One hitbox slot (<c>hitboxManager.js:15-21, 76-92, 98-135</c>).</summary>
public sealed class Hitbox
{
    public bool Active { get; set; }
    public bool Persists { get; set; }
    public bool Sticky { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    public double Angle { get; set; }

    /// <summary>The corners in walking order TL, TR, BR, BL (Q9), rotated and translated.</summary>
    public (double X, double Y)[] Corners { get; } = new (double X, double Y)[4];

    /// <summary>The JS's <c>func(params)</c>, as a delegate.</summary>
    public Action? OnHit { get; set; }
}

/// <summary>
/// The original <c>hitboxManager.js</c>: 50 rectangle slots tested against arrow segments. Fixed here, knowingly
/// differing from the JS: Q9 (corners walked TL, TR, BR, BL, so the edges are the rectangle's four sides, not a
/// bow-tie), Q8 (the rotation uses the unrotated x and y for both outputs), Q19 (a parametric segment test replaces
/// <c>lineIntersect</c>'s bounding-box check, which rejected real crossings of axis-aligned edges through rounding).
/// The debug draw (<c>debug_show_hitboxes</c> false, <c>mainScreen.js:2</c>) is not ported.
/// </summary>
public sealed class HitboxManager
{
    // max_num_hitboxes (mainScreen.js:158).
    public const int MaxNumHitboxes = 50;

    private Hitbox[] _hitboxes = [];

    public HitboxManager() => Init();

    public IReadOnlyList<Hitbox> Hitboxes => _hitboxes;

    /// <summary><c>init</c> (hitboxManager.js:15-21): 50 inactive slots.</summary>
    public void Init()
    {
        _hitboxes = new Hitbox[MaxNumHitboxes];
        for (var h = 0; h < MaxNumHitboxes; h++)
        {
            _hitboxes[h] = new Hitbox();
        }
    }

    /// <summary>
    /// <c>createHitBox_PositionDimensionAngle</c> (hitboxManager.js:76-92): the first inactive slot; returns its index,
    /// or −1 when all are in use.
    /// </summary>
    public int Create(bool persist, bool sticky, double cx, double cy, double w, double h, double angleDeg, Action onHit)
    {
        for (var b = 0; b < MaxNumHitboxes; b++)
        {
            var box = _hitboxes[b];
            if (box.Active)
            {
                continue;
            }

            box.Active = true;
            box.Persists = persist;
            box.Sticky = sticky;
            box.OnHit = onHit;
            Recalculate(b, cx, cy, w, h, angleDeg);
            return b;
        }

        return -1;
    }

    /// <summary>
    /// <c>calculateHitBoxCollisionData</c> (hitboxManager.js:98-135) with Q9 (order TL, TR, BR, BL) and Q8 (rotation
    /// from the unrotated corner, counter-clockwise for a positive angle, as <c>useful.js:40-44</c>).
    /// </summary>
    public void Recalculate(int index, double cx, double cy, double w, double h, double angleDeg)
    {
        var box = _hitboxes[index];
        var halfW = 0.5 * w;
        var halfH = 0.5 * h;
        box.X = cx;
        box.Y = cy;
        box.W = w;
        box.H = h;
        box.Angle = angleDeg;

        (double X, double Y)[] local = [(-halfW, halfH), (halfW, halfH), (halfW, -halfH), (-halfW, -halfH)];
        var rads = angleDeg * (Math.PI / 180.0);
        var cos = Math.Cos(rads);
        var sin = Math.Sin(rads);
        for (var c = 0; c < 4; c++)
        {
            var (x, y) = local[c];
            box.Corners[c] = ((x * cos) - (y * sin) + cx, (x * sin) + (y * cos) + cy);
        }
    }

    /// <summary><c>deregisterHitBox</c> (hitboxManager.js:154-156).</summary>
    public void Deregister(int index) => _hitboxes[index].Active = false;

    /// <summary>
    /// <c>checkArrowHitBoxCollision</c> (hitboxManager.js:211-226): the arrow segment pos ± n · half_arrow_length
    /// against the four sides. On a hit calls <see cref="Hitbox.OnHit"/>, deactivates a non-persistent box, and
    /// returns true.
    /// </summary>
    public bool CheckArrow(Arrow arrow, Hitbox box)
    {
        var x0 = arrow.X - (arrow.Nx * ArrowManager.HalfArrowLength);
        var y0 = arrow.Y - (arrow.Ny * ArrowManager.HalfArrowLength);
        var x1 = arrow.X + (arrow.Nx * ArrowManager.HalfArrowLength);
        var y1 = arrow.Y + (arrow.Ny * ArrowManager.HalfArrowLength);
        if (!SegmentCrossesBox(x0, y0, x1, y1, box))
        {
            return false;
        }

        box.OnHit?.Invoke();
        if (!box.Persists)
        {
            box.Active = false;
        }

        return true;
    }

    /// <summary><c>lineRectIntersect</c> (hitboxManager.js:158-175): edges c → c + 1, wrapping 3 → 0.</summary>
    public static bool SegmentCrossesBox(double x0, double y0, double x1, double y1, Hitbox box)
    {
        for (var c = 0; c < 4; c++)
        {
            var n = (c + 1) % 4;
            var (x2, y2) = box.Corners[c];
            var (x3, y3) = box.Corners[n];
            if (SegmentsIntersect(x0, y0, x1, y1, x2, y2, x3, y3))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Q19: replaces <c>lineIntersect</c> (hitboxManager.js:177-195). Parametric test: p0 + t·(p1 − p0) meets
    /// p2 + u·(p3 − p2) with t and u both in [0, 1]; parallel (d = 0) is no hit, as in the JS.
    /// </summary>
    public static bool SegmentsIntersect(
        double x0, double y0, double x1, double y1, double x2, double y2, double x3, double y3)
    {
        var d = ((x1 - x0) * (y3 - y2)) - ((y1 - y0) * (x3 - x2));
        if (d == 0.0)
        {
            return false;
        }

        var t = (((x2 - x0) * (y3 - y2)) - ((y2 - y0) * (x3 - x2))) / d;
        var u = (((x2 - x0) * (y1 - y0)) - ((y2 - y0) * (x1 - x0))) / d;
        return t >= 0.0 && t <= 1.0 && u >= 0.0 && u <= 1.0;
    }
}
