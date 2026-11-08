using System.Globalization;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One present slot (<c>presentManager.js:6-35</c>). Position in world pixels, velocity in m/s.</summary>
public sealed class Present
{
    public bool Active { get; set; }
    public bool IsFrozen { get; set; }
    public double Life { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Vx { get; set; }
    public double Vy { get; set; }

    /// <summary>Degrees per second.</summary>
    public double Vr { get; set; }

    public int Type { get; set; }
    public double Angle { get; set; }
    public double Opacity { get; set; }

    /// <summary>The hitbox slot it holds, or −1 once it has given it back (Q20).</summary>
    public int HitboxIndex { get; set; } = -1;
}

/// <summary>
/// The original <c>presentManager.js</c>: the presents the cannon fires, flown with an Euler step in metres, each with a
/// rotated hitbox that follows it, frozen when it reaches the ground and faded out. Fixed here: Q20 (the JS deregistered
/// the box on landing and again at the end of the fade, when the slot may belong to a newer present; the index is
/// forgotten after the first). <paramref name="onHit"/> is the scene's <c>processPresentHit(present, x, y)</c>.
/// </summary>
public sealed class PresentManager
{
    // mainScreen.js:166-169.
    public const int GameMaxNumberPresents = 20;
    public const double PresentWidth = 40.0;
    public const double PresentHeight = 40.0;
    public const double PresentFadeSpeed = 0.5;

    // present_gravity (mainScreen.js:148): half the arrows'.
    public const double PresentGravity = 0.5 * ArrowManager.ArrowGravity;

    // pixels_to_metres, metres_to_pixels (mainScreen.js:152-153).
    public const double PixelsToMetres = ArrowManager.PixelsToMetres;
    public const double MetresToPixels = ArrowManager.MetresToPixels;

    // depth_game_present_in_flight (mainScreen.js:39).
    public const double DepthPresentInFlight = 0.49;

    // level.platform_h (level.js:6).
    public const double PlatformH = 128.0;

    private readonly HitboxManager _hitboxes;
    private readonly GameCamera _camera;
    private readonly Action<Present, double, double> _onHit;
    private Present[] _presents = [];

    public PresentManager(HitboxManager hitboxes, GameCamera camera, Action<Present, double, double> onHit)
    {
        _hitboxes = hitboxes;
        _camera = camera;
        _onHit = onHit;
        Reset();
    }

    public IReadOnlyList<Present> Presents => _presents;

    /// <summary><c>reset</c> (presentManager.js:6-12).</summary>
    public void Reset()
    {
        _presents = new Present[GameMaxNumberPresents];
        for (var p = 0; p < GameMaxNumberPresents; p++)
        {
            _presents[p] = new Present();
        }
    }

    /// <summary><c>destroyPresent</c> (presentManager.js:37-39).</summary>
    public void Destroy(Present present) => present.Active = false;

    /// <summary>
    /// <c>createPresent</c> (presentManager.js:14-35): the first free slot, its fields set before its hitbox is
    /// registered (<c>hitboxManager.js:57-74</c>); active only if a box was free. Null when no slot is free.
    /// </summary>
    public Present? Create(double x, double y, double vx, double vy, double vr, int type)
    {
        foreach (var p in _presents)
        {
            if (p.Active)
            {
                continue;
            }

            p.X = x;
            p.Y = y;
            p.IsFrozen = false;
            p.Life = 1.0;
            p.Vx = vx;
            p.Vy = vy;
            p.Vr = vr;
            p.Type = type;
            p.Angle = 0.0;
            p.Opacity = 1.0;

            // The hit point is the present's position as last refreshed by Update (hitboxManager.js:144-149).
            p.HitboxIndex = _hitboxes.Create(false, false, p.X, p.Y, PresentWidth, PresentHeight, p.Angle,
                () => _onHit(p, p.X, p.Y));
            p.Active = p.HitboxIndex != -1;
            return p;
        }

        return null;
    }

    /// <summary><c>update</c> (presentManager.js:41-105).</summary>
    public void Update(StepDrawList draw)
    {
        for (var i = 0; i < GameMaxNumberPresents; i++)
        {
            var p = _presents[i];
            if (!p.Active)
            {
                continue;
            }

            if (!p.IsFrozen)
            {
                // presentManager.js:45-59: metres, velocity already in m/s, vy before the position.
                var x = p.X * PixelsToMetres;
                var y = p.Y * PixelsToMetres;
                var vx = p.Vx;
                var vy = p.Vy;
                vy += PresentGravity * FixedStepClock.StepSeconds;
                x += vx * FixedStepClock.StepSeconds;
                y += vy * FixedStepClock.StepSeconds;
                p.Angle += p.Vr * FixedStepClock.StepSeconds;
                if (p.Angle > 360.0)
                {
                    p.Angle -= 360.0;
                }

                p.X = x * MetresToPixels;
                p.Y = y * MetresToPixels;
                p.Vx = vx;
                p.Vy = vy;

                // updateBestHitboxForPresent (hitboxManager.js:137-152), "naughty" re-activation kept.
                _hitboxes.Recalculate(p.HitboxIndex, p.X, p.Y, PresentWidth, PresentHeight, p.Angle);
                _hitboxes.Hitboxes[p.HitboxIndex].Active = true;

                // presentManager.js:65-69: cameraWorldBottom + (platform_h − 50) = −222. Q20: forget the index.
                if (_hitboxes.Hitboxes[p.HitboxIndex].Y < _camera.WorldBottom + (PlatformH - 50.0))
                {
                    p.IsFrozen = true;
                    p.Life = 1.0;
                    _hitboxes.Deregister(p.HitboxIndex);
                    p.HitboxIndex = -1;
                }
            }
            else
            {
                // presentManager.js:72-75.
                p.Life -= PresentFadeSpeed * FixedStepClock.StepSeconds;
                if (p.Life < 0.0)
                {
                    p.Life = 0.0;
                }
            }

            p.Opacity = p.Life;

            // presentManager.js:80-96.
            var o = (float)p.Opacity;
            draw.Draw("present_" + p.Type.ToString(CultureInfo.InvariantCulture), (float)p.X, (float)p.Y,
                (float)PresentWidth, (float)PresentHeight, (float)p.Angle, (float)(DepthPresentInFlight + (0.001 * i)),
                o, o, o, o, 0f, 0f, 1f, 1f);

            // presentManager.js:99-102, Q20: deregister only a box it still holds.
            if (p.IsFrozen && p.Life == 0.0)
            {
                p.Active = false;
                if (p.HitboxIndex != -1)
                {
                    _hitboxes.Deregister(p.HitboxIndex);
                    p.HitboxIndex = -1;
                }
            }
        }
    }
}
