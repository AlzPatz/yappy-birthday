using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One explosion star (<c>explosions.js:10-14, 56-76</c>). Position in world pixels; angle in radians.</summary>
public sealed class ExplosionPiece
{
    public bool Active { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Vx { get; set; }
    public double Vy { get; set; }
    public double Vr { get; set; }
    public double Angle { get; set; }
    public double Count { get; set; }
    public double R { get; set; }
    public double G { get; set; }
    public double B { get; set; }
}

/// <summary>
/// The original <c>explosions.js</c>: a shared pool of 300 stars, 30 per burst, plus the particle dust of each burst.
/// Shared by the Game's background fireworks and the Party (P5); every setting goes through <see cref="Init"/>. Units as
/// the module wrote them: × pixels2metres into metres, × 1/pixels2metres back. Fixed here: Q5 (the angle, advanced in
/// radians, is drawn in degrees) with the spin scaled by <see cref="StarSpinScale"/> (decision 12097222), and the
/// per-slot depth kept below the landscape front (manager comment 2; the JS's 0.79 + 0.0001 · slot fell behind it).
/// </summary>
public sealed class ExplosionManager
{
    // explosions.js:6-8.
    public const int NumPerExplo = 30;
    public const int MaxNum = 300;
    public const double Lifetime = 0.8;

    // explosions.js:25-26.
    public const string TexFace = "star-large";
    public const string TexNone = "star-small";

    /// <summary>Decision 12097222: stars spin at a quarter of the radians reading of Q5 (up to ≈143°/s, not ≈573°/s).</summary>
    public const double StarSpinScale = 0.25;

    /// <summary>depth_landscape_front (mainScreen.js:26): every piece is drawn in front of it (smaller depth).</summary>
    public const float DepthPiecesMax = 0.78f;

    /// <summary>The per-slot depth step, derived from the pool size so slot 299 stays below <see cref="DepthPiecesMax"/>.</summary>
    public const double DepthPieceStep = 0.00001;

    // explosions.js:18-23.
    private const double R0 = 1.0;
    private const double R1 = 0.6;
    private const double G0 = 1.0;
    private const double G1 = 0.0;
    private const double B0 = 0.0;
    private const double B1 = 0.0;

    private readonly ParticleManager _particles;
    private readonly SoundManager _sound;
    private readonly Random _random;
    private readonly ExplosionPiece[] _pieces;

    public ExplosionManager(ParticleManager particles, SoundManager sound, Random random)
    {
        _particles = particles;
        _sound = sound;
        _random = random;

        // explosions.js:10-14: built once here; init does not clear it.
        _pieces = new ExplosionPiece[MaxNum];
        for (var p = 0; p < MaxNum; p++)
        {
            _pieces[p] = new ExplosionPiece();
        }
    }

    public IReadOnlyList<ExplosionPiece> Pieces => _pieces;

    public bool IsFace { get; private set; }

    public double Dimension { get; private set; }

    public double PixelsToMetres { get; private set; }

    public double MetresToPixels { get; private set; }

    public double Gravity { get; private set; }

    public int NumDust { get; private set; }

    /// <summary>
    /// The piece depth for pool slot <paramref name="slot"/>: 0.78 − (300 − slot) · 0.00001, so 0.777 for slot 0 up to
    /// 0.77999 for slot 299. Higher slots are deeper, as the JS's order.
    /// </summary>
    public static float DepthOf(int slot) => (float)(DepthPiecesMax - ((MaxNum - slot) * DepthPieceStep));

    /// <summary><c>init(isFace, pixels2metres, grav, num_dust_explo, dimension)</c> (explosions.js:29-36).</summary>
    public void Init(bool isFace, double pixels2Metres, double gravity, int numDust, double dimension)
    {
        Dimension = dimension;
        IsFace = isFace;
        PixelsToMetres = pixels2Metres;
        MetresToPixels = 1.0 / PixelsToMetres;
        Gravity = gravity;
        NumDust = numDust;
    }

    /// <summary><c>trigger(firework, min_v, max_v, max_rot)</c> (explosions.js:38-80), at the rocket's position.</summary>
    public void Trigger(double x, double y, double minV, double maxV, double maxRot)
    {
        // explosions.js:39-54.
        var name = _random.NextDouble() > 0.5 ? "firework_pop_1" : "firework_pop_2";
        _sound.Play(IsFace ? name : name + "_quiet");

        for (var e = 0; e < NumPerExplo; e++)
        {
            ExplosionPiece? piece = null;
            foreach (var candidate in _pieces)
            {
                if (!candidate.Active)
                {
                    piece = candidate;
                    break;
                }
            }

            if (piece is null)
            {
                continue;
            }

            piece.Active = true;
            piece.X = x;
            piece.Y = y;
            piece.Count = 0.0;

            // explosions.js:62-66: square-then-normalise, re-drawn while the length is 0 (as TextureDecimator).
            double nx, ny, len;
            do
            {
                nx = (_random.NextDouble() * 2.0) - 1.0;
                ny = (_random.NextDouble() * 2.0) - 1.0;
                len = Math.Sqrt((nx * nx) + (ny * ny));
            }
            while (len == 0.0);

            nx /= len;
            ny /= len;

            // explosions.js:67-74; StarSpinScale on the angular velocity keeps the 2π wrap seamless.
            var speed = minV + (_random.NextDouble() * (maxV - minV));
            piece.Vx = nx * speed;
            piece.Vy = ny * speed;
            piece.Vr = ((2.0 * _random.NextDouble()) - 1.0) * maxRot * StarSpinScale;
            piece.R = R0 + (_random.NextDouble() * (R1 - R0));
            piece.G = G0 + (_random.NextDouble() * (G1 - G0));
            piece.B = B0 + (_random.NextDouble() * (B1 - B0));
            piece.Angle = 0.0;
        }

        // explosions.js:79.
        _particles.GenExploDust(x, y, NumDust, 2.0 * minV, 2.0 * maxV);
    }

    /// <summary><c>update</c> (explosions.js:82-118): still drawn on the step it deactivates.</summary>
    public void Update(StepDrawList draw)
    {
        for (var p = 0; p < MaxNum; p++)
        {
            var piece = _pieces[p];
            if (!piece.Active)
            {
                continue;
            }

            var x = piece.X * PixelsToMetres;
            var y = piece.Y * PixelsToMetres;
            piece.Vy += FixedStepClock.StepSeconds * Gravity;
            x += piece.Vx * FixedStepClock.StepSeconds;
            y += piece.Vy * FixedStepClock.StepSeconds;
            piece.X = x * MetresToPixels;
            piece.Y = y * MetresToPixels;

            // explosions.js:92-98.
            piece.Count += FixedStepClock.StepSeconds;
            if (piece.Count > Lifetime)
            {
                piece.Count = Lifetime;
                piece.Active = false;
            }

            var o = 1.0 - (piece.Count / Lifetime);

            // explosions.js:99-102.
            piece.Angle += FixedStepClock.StepSeconds * piece.Vr;
            if (piece.Angle > 2.0 * Math.PI)
            {
                piece.Angle -= 2.0 * Math.PI;
            }

            // explosions.js:103-116; Q5: radians to degrees.
            draw.Draw(IsFace ? TexFace : TexNone, (float)piece.X, (float)piece.Y, (float)Dimension, (float)Dimension,
                (float)(piece.Angle * 180.0 / Math.PI), DepthOf(p),
                (float)(o * piece.R), (float)(o * piece.G), (float)(o * piece.B), (float)o, 0f, 0f, 1f, 1f);
        }
    }
}
