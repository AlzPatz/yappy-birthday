using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One arrow slot (<c>arrowManager.js:5-9, 12-34</c>). Position in world pixels, velocity in m/s.</summary>
public sealed class Arrow
{
    public bool Active { get; set; }
    public bool CanCollide { get; set; }
    public bool IsFrozen { get; set; }
    public double Power { get; set; }
    public double Count { get; set; }
    public double Opacity { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Nx { get; set; }
    public double Ny { get; set; }
    public double Vx { get; set; }
    public double Vy { get; set; }
    public double Angle { get; set; }
    public double TipX { get; set; }
    public double TipY { get; set; }
}

/// <summary>
/// The original <c>arrowManager.js</c>: 20 arrow slots, fired by Super Brown, flown with an Euler step in metres,
/// faded over the last 10 % of their 8 s life. Constants from <c>mainScreen.js:136-153</c>.
/// </summary>
public sealed class ArrowManager
{
    // mainScreen.js:136-153.
    public const int MaxNumArrows = 20;
    public const double ArrowLength = 80.0;
    public const double HalfArrowLength = 0.5 * ArrowLength;
    public static readonly double ArrowHeight = Math.Floor(ArrowLength * (56.0 / 268.0)) + 1.0;
    public const double ArrowMinSpeed = 1.5;
    public const double ArrowMaxSpeed = 12.0;
    public const double ArrowDeltaSpeed = ArrowMaxSpeed - ArrowMinSpeed;
    public const double ArrowGravity = -9.8;
    public const double ArrowLifetime = 8.0;
    public const double ArrowFadeLifePercentage = 0.1;
    public const double PixelsToMetres = 10.0 / 800.0;
    public const double MetresToPixels = 1.0 / PixelsToMetres;

    // depth_game_arrow_in_flight (mainScreen.js:38).
    public const double DepthArrowInFlight = 0.5;

    private readonly Arrow[] _arrows;

    public ArrowManager()
    {
        // arrowManager.js:5-9.
        _arrows = new Arrow[MaxNumArrows];
        for (var a = 0; a < MaxNumArrows; a++)
        {
            _arrows[a] = new Arrow();
        }
    }

    public IReadOnlyList<Arrow> Arrows => _arrows;

    /// <summary><c>fireArrow</c> (arrowManager.js:12-34): the first inactive slot; none free does nothing.</summary>
    public void Fire(double power, double x, double y, double nx, double ny)
    {
        foreach (var arrow in _arrows)
        {
            if (arrow.Active)
            {
                continue;
            }

            arrow.Opacity = 1.0;
            arrow.Active = true;
            arrow.CanCollide = true;
            arrow.IsFrozen = false;
            arrow.Power = power;
            arrow.Count = 0.0;
            arrow.X = x;
            arrow.Y = y;
            arrow.Nx = nx;
            arrow.Ny = ny;
            var v = ArrowMinSpeed + (power * ArrowDeltaSpeed);
            arrow.Vx = arrow.Nx * v;
            arrow.Vy = arrow.Ny * v;
            arrow.Angle = 0.0;
            arrow.TipX = arrow.X + (arrow.Nx * HalfArrowLength);
            arrow.TipY = arrow.Y + (arrow.Ny * HalfArrowLength);
            return;
        }
    }

    /// <summary><c>update</c> (arrowManager.js:36-105), per active slot.</summary>
    public void Update(StepDrawList draw)
    {
        for (var a = 0; a < MaxNumArrows; a++)
        {
            var arrow = _arrows[a];
            if (!arrow.Active)
            {
                continue;
            }

            // arrowManager.js:40-60: physics in metres, velocity already in m/s; vy before the position.
            var x = arrow.X * PixelsToMetres;
            var y = arrow.Y * PixelsToMetres;
            var vx = arrow.Vx;
            var vy = arrow.Vy;
            if (!arrow.IsFrozen)
            {
                vy += ArrowGravity * FixedStepClock.StepSeconds;

                x += vx * FixedStepClock.StepSeconds;
                y += vy * FixedStepClock.StepSeconds;

                arrow.X = x * MetresToPixels;
                arrow.Y = y * MetresToPixels;

                arrow.Vx = vx;
                arrow.Vy = vy;

                var vel = Math.Sqrt((vx * vx) + (vy * vy));
                arrow.Nx = vx / vel;
                arrow.Ny = vy / vel;
            }

            // arrowManager.js:62-72.
            arrow.Count += FixedStepClock.StepSeconds;
            if (arrow.Count > ArrowLifetime)
            {
                arrow.Count = ArrowLifetime;
            }

            var f = arrow.Count / ArrowLifetime;
            if (f > 1.0 - ArrowFadeLifePercentage)
            {
                arrow.Opacity = 1.0 - ((f - (1.0 - ArrowFadeLifePercentage)) / ArrowFadeLifePercentage);
            }
            else
            {
                arrow.Opacity = 1.0;
            }

            // arrowManager.js:75-79.
            arrow.Angle = -90.0 + (Math.Atan2(arrow.Ny, arrow.Nx) * (180.0 / Math.PI));
            arrow.TipX = arrow.X + (arrow.Nx * HalfArrowLength);
            arrow.TipY = arrow.Y + (arrow.Ny * HalfArrowLength);

            // arrowManager.js:82-98: rotation angle + 90, depth depth_game_arrow_in_flight + 0.001 · slot.
            var o = (float)arrow.Opacity;
            draw.Draw("arrow", (float)arrow.X, (float)arrow.Y, (float)ArrowLength, (float)ArrowHeight,
                (float)(arrow.Angle + 90.0), (float)(DepthArrowInFlight + (0.001 * a)),
                o, o, o, o, 0f, 0f, 1f, 1f);

            // arrowManager.js:100-102.
            if (arrow.Count == ArrowLifetime)
            {
                arrow.Active = false;
            }
        }
    }
}
