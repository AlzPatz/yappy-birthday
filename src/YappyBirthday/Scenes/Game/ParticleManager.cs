using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One particle slot (<c>particles.js:18-22, 37-69, 79-99</c>). Position in world pixels.</summary>
public sealed class Particle
{
    public bool Active { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Vx { get; set; }
    public double Vy { get; set; }
    public double Count { get; set; }
    public double Lifetime { get; set; }
    public double R { get; set; }
    public double G { get; set; }
    public double B { get; set; }
}

/// <summary>
/// The original <c>particles.js</c>: a shared pool of 300 sparks (rocket exhaust and explosion dust), used by the Game's
/// background fireworks and by the Party (P5) with its own settings, all passed to <see cref="Init"/>. Units as the
/// module wrote them: position × pixels2metres into metres, × 1/pixels2metres back. Fixed here: Q7 (explosion dust ran
/// zero times and would have thrown), and an exhaust particle whose life comes out 0 is skipped (it would divide 0/0).
/// </summary>
public sealed class ParticleManager(Random random)
{
    // particles.js:7.
    public const int MaxNum = 300;

    // particles.js:8-9, 13, 15-16.
    public const double Lifetime = 0.6;
    public const double Diameter = 2.0;
    public const double ThrustV = 50.0;
    public const double Probability = 1.0;
    public const int NumFrame = 10;

    // particles.js:24.
    public const float DepthPieces = 0.8f;

    // particles.js:26-31.
    private const double R0 = 1.0;
    private const double R1 = 0.6;
    private const double G0 = 1.0;
    private const double G1 = 0.0;
    private const double B0 = 0.0;
    private const double B1 = 0.0;

    private Particle[] _pieces = [];

    public double PixelsToMetres { get; private set; }

    public double MetresToPixels { get; private set; }

    public double Gravity { get; private set; }

    public IReadOnlyList<Particle> Particles => _pieces;

    /// <summary><c>init</c> (particles.js:6-32): settings, and a fresh pool of inactive slots.</summary>
    public void Init(double pixels2Metres, double gravity)
    {
        Gravity = gravity;
        PixelsToMetres = pixels2Metres;
        MetresToPixels = 1.0 / PixelsToMetres;

        _pieces = new Particle[MaxNum];
        for (var p = 0; p < MaxNum; p++)
        {
            _pieces[p] = new Particle();
        }
    }

    /// <summary>
    /// <c>genExhaust(firework)</c> (particles.js:34-75), with the rocket's position and unit direction passed in.
    /// A particle whose life would be 0 (|dir_rep| = 1) is skipped and its slot stays free.
    /// </summary>
    public void GenExhaust(double x, double y, double nx, double ny)
    {
        for (var n = 0; n < NumFrame; n++)
        {
            if (!(random.NextDouble() < Probability))
            {
                continue;
            }

            var piece = FirstFree();
            if (piece is null)
            {
                continue;
            }

            // Unit facing opposite direction of firework; unit at 90 degrees, local horizontal axis (:43-48).
            var vnx = -nx;
            var vny = -ny;
            var hnx = -vny;
            var hny = vnx;

            // particles.js:50-51.
            var dirRep = (random.NextDouble() * 2.0) - 1.0;
            var intensity = Math.Abs(dirRep);

            // particles.js:63: longest life directly behind the rocket.
            var life = (1.0 - intensity) * Lifetime;
            if (life == 0.0)
            {
                continue;
            }

            // particles.js:53-60.
            var dx = (dirRep * hnx) + vnx;
            var dy = (dirRep * hny) + vny;
            var len = Math.Sqrt((dx * dx) + (dy * dy));
            dx /= len;
            dy /= len;

            piece.Active = true;
            piece.X = x;
            piece.Y = y;
            piece.Count = 0.0;
            piece.Vx = dx * ThrustV;
            piece.Vy = dy * ThrustV;
            piece.Lifetime = life;

            // Yellow middle, red edges (particles.js:65-68).
            piece.R = 1.0;
            piece.G = 1.0 - intensity;
            piece.B = 0.0;
        }
    }

    /// <summary>
    /// <c>genExploDust(firework, num, min_v, max_v)</c> (particles.js:77-103), Q7 fixed: loops <paramref name="num"/>
    /// times, every draw is <c>Math.random</c>, no <c>vr</c> (particles do not rotate). The direction is square-then-
    /// normalise, re-drawn while its length is 0 (as <see cref="TextureDecimator"/>).
    /// </summary>
    public void GenExploDust(double x, double y, int num, double minV, double maxV)
    {
        for (var e = 0; e < num; e++)
        {
            var piece = FirstFree();
            if (piece is null)
            {
                continue;
            }

            piece.Active = true;
            piece.X = x;
            piece.Y = y;
            piece.Count = 0.0;

            // particles.js:85-89.
            double nx, ny, len;
            do
            {
                nx = (random.NextDouble() * 2.0) - 1.0;
                ny = (random.NextDouble() * 2.0) - 1.0;
                len = Math.Sqrt((nx * nx) + (ny * ny));
            }
            while (len == 0.0);

            nx /= len;
            ny /= len;

            // particles.js:90-98 (the vr line dropped, Q7).
            var speed = minV + (random.NextDouble() * (maxV - minV));
            piece.Vx = nx * speed;
            piece.Vy = ny * speed;
            piece.R = R0 + (random.NextDouble() * (R1 - R0));
            piece.G = G0 + (random.NextDouble() * (G1 - G0));
            piece.B = B0 + (random.NextDouble() * (B1 - B0));
            piece.Lifetime = Lifetime;
        }
    }

    /// <summary><c>update</c> (particles.js:105-141): still drawn on the step it deactivates.</summary>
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

            // particles.js:115-117.
            if (piece.Y < -100.0)
            {
                piece.Active = false;
            }

            // particles.js:118-122.
            piece.Count += FixedStepClock.StepSeconds;
            if (piece.Count > piece.Lifetime)
            {
                piece.Count = piece.Lifetime;
                piece.Active = false;
            }

            var o = 1.0 - (piece.Count / piece.Lifetime);
            draw.Draw("bg_particle", (float)piece.X, (float)piece.Y, (float)Diameter, (float)Diameter, 0f, DepthPieces,
                (float)(o * piece.R), (float)(o * piece.G), (float)(o * piece.B), (float)o, 0f, 0f, 1f, 1f);
        }
    }

    private Particle? FirstFree()
    {
        foreach (var piece in _pieces)
        {
            if (!piece.Active)
            {
                return piece;
            }
        }

        return null;
    }
}
