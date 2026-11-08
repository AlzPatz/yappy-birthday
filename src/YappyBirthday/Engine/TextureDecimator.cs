using YappyBirthday.Graphics;

namespace YappyBirthday.Engine;

/// <summary>
/// The shatter effect, ported from <c>js/engine/textureDecimator.js</c> for the one configuration the game uses
/// (<c>sceneStart.js:25-51</c>): world space, rendered in world, SCALAR_QUAD_OUT, ITERATOR_ROW_FORWARDS,
/// STAGGERING_SPHERICAL_OUT_OVERLAP, OPACITY_CUBE_OUT, ROTATION_LINEAR, MOTION_RANDOM_OUT. The other modes, the NaN
/// constructor fields and <c>generateRandomOrder</c> are dead code and not ported (Q17).
/// </summary>
public sealed class TextureDecimator
{
    /// <summary>One piece of the grid (<c>fragment</c>, <c>textureDecimator.js:364-379</c>).</summary>
    public sealed class Fragment
    {
        public int IndexX { get; init; }
        public int IndexY { get; init; }
        public float InitX { get; init; }
        public float InitY { get; init; }
        public float X { get; set; }
        public float Y { get; set; }
        public float W { get; init; }
        public float H { get; init; }
        public float AngleDeg { get; set; }
        public float U0 { get; init; }
        public float V0 { get; init; }
        public float U1 { get; init; }
        public float V1 { get; init; }
        public float Depth { get; init; }
    }

    private readonly string _texture;
    private readonly float _angleDeg;
    private readonly int _numDivX;
    private readonly int _overlap;
    private readonly int _rotDir;
    private readonly int _numRots;
    private readonly float _moveDistance;
    private readonly Fragment[] _fragments;
    private readonly int[] _row;
    private readonly int[] _col;
    private readonly float[] _dirX;
    private readonly float[] _dirY;

    // textureDecimator.js:82-88 and setNumOverlapPeriods :92-109 (spherical terms only).
    private readonly float _halfNumDivX;
    private readonly float _halfNumDivY;
    private readonly float _diagonalDistanceCentreOverlap;
    private readonly float _halfOneOverDiagDisCenOverlap;
    private readonly float _sphericalOverlapDivisor;

    /// <param name="r">Base colour; kept as the JS kept it, but the JS draw call never uses it (<c>:393-411</c>).</param>
    public TextureDecimator(
        string texture, float centreX, float centreY, float width, float height, float angleDeg, float depth,
        int numDivX, int numDivY, float r, float g, float b, float a,
        int overlapPeriods, int rotDir, int numRots, float moveDistance, Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _texture = texture;
        _angleDeg = angleDeg;
        _numDivX = numDivX;
        _overlap = overlapPeriods;
        _rotDir = rotDir;
        _numRots = numRots;
        _moveDistance = moveDistance;
        R = r;
        G = g;
        B = b;
        A = a;

        var count = numDivX * numDivY;

        // generateFragments (:330-383), world space.
        FragW = width / numDivX;
        FragH = height / numDivY;
        var topLeftRelX = -(0.5f * (numDivX * FragW));
        var topLeftRelY = 0.5f * (numDivY * FragH);
        var tDelX = 1f / numDivX;
        var tDelY = 1f / numDivY;
        _fragments = new Fragment[count];
        var i = 0;
        for (var y = 0; y < numDivY; y++)
        {
            for (var x = 0; x < numDivX; x++)
            {
                var noRotX = topLeftRelX + ((x + 0.5f) * FragW);
                var noRotY = topLeftRelY - ((y + 0.5f) * FragH);
                // :362-363 as written (the JS passes its angle straight to cos/sin; the game's angle is 0).
                var rotX = (noRotX * MathF.Cos(angleDeg)) - (noRotY * MathF.Sin(angleDeg));
                var rotY = (noRotY * MathF.Cos(angleDeg)) + (noRotX * MathF.Sin(angleDeg));
                _fragments[i] = new Fragment
                {
                    IndexX = x,
                    IndexY = y,
                    InitX = rotX + centreX,
                    InitY = rotY + centreY,
                    X = rotX + centreX,
                    Y = rotY + centreY,
                    W = FragW,
                    H = FragH,
                    AngleDeg = angleDeg,
                    U0 = x * tDelX,
                    V0 = y * tDelY,
                    U1 = (x + 1) * tDelX,
                    V1 = (y + 1) * tDelY,
                    Depth = depth + (i * 0.0001f),
                };
                i++;
            }
        }

        // generateRowColLookUps (:470-475).
        _row = new int[count];
        _col = new int[count];
        for (var n = 0; n < count; n++)
        {
            _row[n] = n / numDivX;
            _col[n] = n - (_row[n] * numDivX);
        }

        // :82-88.
        _halfNumDivX = 0.5f * numDivX;
        _halfNumDivY = 0.5f * numDivY;
        var diagonalDistanceCentre = MathF.Sqrt((0.25f * (numDivX * numDivX)) + (0.25f * (numDivY * numDivY)));
        var centreUnitX = 0.5f * numDivX / diagonalDistanceCentre;
        var centreUnitY = 0.5f * numDivY / diagonalDistanceCentre;

        // setNumOverlapPeriods (:102-108).
        var extraX = overlapPeriods * centreUnitX;
        var extraY = overlapPeriods * centreUnitY;
        var distanceExtra = MathF.Sqrt((extraX * extraX) + (extraY * extraY));
        _diagonalDistanceCentreOverlap = diagonalDistanceCentre + distanceExtra;
        var oneOver = 1f / _diagonalDistanceCentreOverlap;
        _halfOneOverDiagDisCenOverlap = 0.5f * oneOver;
        _sphericalOverlapDivisor = oneOver + overlapPeriods;

        // generateRandomDirections (:456-468): square, then normalise (not uniform on the circle; the original look).
        _dirX = new float[count];
        _dirY = new float[count];
        for (var m = 0; m < count; m++)
        {
            float rx, ry, len;
            do
            {
                rx = (float)(-1.0 + (2.0 * random.NextDouble()));
                ry = (float)(-1.0 + (2.0 * random.NextDouble()));
                len = MathF.Sqrt((rx * rx) + (ry * ry));
            }
            while (len == 0f);

            _dirX[m] = rx / len;
            _dirY[m] = ry / len;
        }
    }

    public IReadOnlyList<Fragment> Fragments => _fragments;

    public float FragW { get; }

    public float FragH { get; }

    public float R { get; }
    public float G { get; }
    public float B { get; }
    public float A { get; }

    /// <summary>Unit move direction x per fragment index (<c>rndx</c>).</summary>
    public IReadOnlyList<float> DirX => _dirX;

    /// <summary>Unit move direction y per fragment index (<c>rndy</c>).</summary>
    public IReadOnlyList<float> DirY => _dirY;

    /// <summary><c>intScale_QuadraticOut</c> (<c>:517-519</c>): f² despite the name.</summary>
    public static float Scale(float f) => f * f;

    /// <summary><c>fragSt_SphericalOut_Overlap</c> (<c>:809-827</c>) for fragment <paramref name="i"/>.</summary>
    public float Stagger(float scaledF, int i)
    {
        var deltaRow = (_row[i] + 0.5f) - _halfNumDivY;
        var deltaCol = (_col[i] + 0.5f) - _halfNumDivX;
        var point = scaledF * _diagonalDistanceCentreOverlap;
        var dis = MathF.Sqrt((deltaRow * deltaRow) + (deltaCol * deltaCol));

        if (point < dis - _halfOneOverDiagDisCenOverlap)
        {
            return 0f;
        }

        if (point >= dis + _halfOneOverDiagDisCenOverlap + _overlap)
        {
            return 1f;
        }

        return (point - (dis - _halfOneOverDiagDisCenOverlap)) / _sphericalOverlapDivisor;
    }

    /// <summary><c>modOp_CubeOut</c> calls <c>modOp_QuadIn</c> (<c>:862-864, 882-884</c>): 1 − t², kept as seen.</summary>
    public static float Opacity(float t) => 1f - (t * t);

    /// <summary><c>drawAnimation</c> (<c>:314-328</c>) into a step's draw list.</summary>
    public void DrawAnimation(float f, StepDrawList draw)
    {
        if (f < 0f)
        {
            f = 0f;
        }

        if (f > 1f)
        {
            f = 1f;
        }

        f = Scale(f);
        for (var m = 0; m < _fragments.Length; m++)
        {
            // fragIt_RowForwards: n = m.
            var frag = _fragments[m];
            var t = Stagger(f, m);
            var opacity = Opacity(t);

            // ModPos_randomOut (:963-968).
            var index = (frag.IndexY * _numDivX) + frag.IndexX;
            frag.X = frag.InitX + (_dirX[index] * t * _moveDistance);
            frag.Y = frag.InitY + (_dirY[index] * t * _moveDistance);

            // modRt_rotate (:911-914).
            frag.AngleDeg = _angleDeg + (_rotDir * t * _numRots * 360f);

            // drawAFragment (:393-411): the colour is the opacity on all four channels.
            draw.Draw(_texture, frag.X, frag.Y, frag.W, frag.H, frag.AngleDeg, frag.Depth,
                opacity, opacity, opacity, opacity, frag.U0, frag.V0, frag.U1, frag.V1);
        }
    }
}
