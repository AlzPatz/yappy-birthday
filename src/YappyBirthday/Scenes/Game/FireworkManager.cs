using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// One rocket, the original <c>simpleFirework.js</c>. Position in world pixels, velocity in the manager's metres
/// (× pixels2metres, as the module wrote it).
/// </summary>
public sealed class SimpleFirework(FireworkManager manager, int index)
{
    public bool Active { get; set; }
    public int Index { get; private set; } = index;
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Nx { get; private set; }
    public double Ny { get; private set; }
    public double Acc { get; private set; }
    public double Timer { get; private set; }
    public double Vx { get; private set; }
    public double Vy { get; private set; }
    public double R { get; private set; }
    public double G { get; private set; }
    public double B { get; private set; }

    /// <summary><c>init(x, y, nx, ny, acc, index)</c> (simpleFirework.js:6-22): r, then g, then b from the random.</summary>
    public void Init(double x, double y, double nx, double ny, double acc, int index, Random random)
    {
        Active = true;
        X = x;
        Y = y;
        Nx = nx;
        Ny = ny;
        Acc = acc;
        Index = index;

        Timer = 0.0;
        Vx = 0.0;
        Vy = 0.0;

        R = 0.25 + (0.75 * random.NextDouble());
        G = 0.25 + (0.75 * random.NextDouble());
        B = 0.25 + (0.75 * random.NextDouble());
    }

    /// <summary><c>update</c> (simpleFirework.js:25-72) with <c>draw</c> (:82-98).</summary>
    public void Update(StepDrawList draw)
    {
        Timer += FixedStepClock.StepSeconds;
        var pop = false;
        if (Timer >= manager.TotalTime)
        {
            Timer = manager.TotalTime;
            pop = true;
        }

        // simpleFirework.js:32-35.
        var burn = !(Timer > manager.BurnTime);

        var x = X * manager.PixelsToMetres;
        var y = Y * manager.PixelsToMetres;

        // simpleFirework.js:39-43.
        if (Vx != 0.0 || Vy != 0.0)
        {
            var v = Math.Sqrt((Vx * Vx) + (Vy * Vy));
            Nx = Vx / v;
            Ny = Vy / v;
        }

        // simpleFirework.js:45-51.
        var ax = 0.0;
        var ay = manager.Gravity;
        if (burn)
        {
            ax += Nx * Acc;
            ay += Ny * Acc;
        }

        // simpleFirework.js:53-60.
        Vx += ax * FixedStepClock.StepSeconds;
        Vy += ay * FixedStepClock.StepSeconds;
        x += Vx * FixedStepClock.StepSeconds;
        y += Vy * FixedStepClock.StepSeconds;
        X = x * manager.MetresToPixels;
        Y = y * manager.MetresToPixels;

        // simpleFirework.js:62-63, 74-76.
        if (burn)
        {
            manager.Particles.GenExhaust(X, Y, Nx, Ny);
        }

        // simpleFirework.js:82-98: angle −90 + atan2(ny, nx) in degrees, depth draw_depth + 0.001 · index.
        var angle = -90.0 + (Math.Atan2(Ny, Nx) * (180.0 / Math.PI));
        draw.Draw("firework", (float)X, (float)Y, (float)manager.FwWidth, (float)manager.FwHeight, (float)angle,
            (float)(manager.DrawDepth + (0.001 * Index)), (float)R, (float)G, (float)B, 1f, 0f, 0f, 1f, 1f);

        // simpleFirework.js:68-71, 78-80.
        if (pop)
        {
            manager.Explosions.Trigger(X, Y, FireworkManager.ExploMinV, FireworkManager.ExploMaxV,
                FireworkManager.ExploMaxRot);
            Active = false;
        }
    }
}

/// <summary>
/// The original <c>fireworkManager.js</c>: 50 rockets launched by chance each step from an origin towards a random
/// point of a target box. Shared by the Game's background (P4b) and the Party (P5): every setting goes through
/// <see cref="Init"/>.
/// </summary>
public sealed class FireworkManager(ParticleManager particles, ExplosionManager explosions, SoundManager sound, Random random)
{
    // fireworkManager.js:6.
    public const int MaxNum = 50;

    // fireworkManager.js:8-10.
    public const double ExploMinV = 40.0;
    public const double ExploMaxV = 80.0;
    public const double ExploMaxRot = 10.0;

    // fireworkManager.js:40.
    public const double Len2Width = 50.0 / 110.0;

    private SimpleFirework[] _rockets = [];

    public ParticleManager Particles => particles;

    public ExplosionManager Explosions => explosions;

    public IReadOnlyList<SimpleFirework> Rockets => _rockets;

    public double OriginX { get; private set; }
    public double OriginY { get; private set; }
    public double TargetLeft { get; private set; }
    public double TargetTop { get; private set; }
    public double TargetRight { get; private set; }
    public double TargetBottom { get; private set; }
    public double PixelsToMetres { get; private set; }
    public double MetresToPixels { get; private set; }
    public bool IsBackground { get; private set; }
    public double FwLen { get; private set; }
    public double BurnTime { get; private set; }
    public double TotalTime { get; private set; }
    public double Gravity { get; private set; }
    public double DrawDepth { get; private set; }
    public double TargetWidth { get; private set; }
    public double TargetHeight { get; private set; }
    public double Chance { get; private set; }
    public double FwWidth { get; private set; }
    public double FwHeight { get; private set; }

    /// <summary><c>init(...)</c> (fireworkManager.js:13-43): the settings and 50 inactive rockets.</summary>
    public void Init(
        double originX, double originY, double targetLeft, double targetTop, double targetRight, double targetBottom,
        double pixelsToMetres, bool isBackground, double fwLen, double burnTime, double totalTime, double chance,
        double gravity, double drawDepth)
    {
        OriginX = originX;
        OriginY = originY;
        TargetLeft = targetLeft;
        TargetRight = targetRight;
        TargetTop = targetTop;
        TargetBottom = targetBottom;
        PixelsToMetres = pixelsToMetres;
        MetresToPixels = 1.0 / PixelsToMetres;
        IsBackground = isBackground;
        FwLen = fwLen;
        BurnTime = burnTime;
        TotalTime = totalTime;
        Gravity = gravity;
        DrawDepth = drawDepth;

        // fireworkManager.js:29-32.
        TargetWidth = TargetRight - TargetLeft;
        TargetHeight = TargetTop - TargetBottom;

        // fireworkManager.js:34-38.
        _rockets = new SimpleFirework[MaxNum];
        for (var f = 0; f < MaxNum; f++)
        {
            _rockets[f] = new SimpleFirework(this, f);
        }

        // fireworkManager.js:39-42.
        Chance = chance;
        FwWidth = Len2Width * FwLen;
        FwHeight = (1.0 / Len2Width) * FwLen;
    }

    /// <summary><c>generateFirework</c> (fireworkManager.js:45-84). False when all 50 rockets are in flight.</summary>
    public bool Generate()
    {
        var index = -1;
        for (var f = 0; f < MaxNum; f++)
        {
            if (!_rockets[f].Active)
            {
                index = f;
                break;
            }
        }

        if (index == -1)
        {
            return false;
        }

        // fireworkManager.js:56-68.
        var targetX = TargetLeft + (random.NextDouble() * TargetWidth);
        var targetY = TargetBottom + (random.NextDouble() * TargetHeight);
        var dx = targetX - OriginX;
        var dy = targetY - OriginY;
        dx *= PixelsToMetres;
        dy *= PixelsToMetres;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        var nx = dx / len;
        var ny = dy / len;

        // Net vertical burn that reaches the height in the burn time (fireworkManager.js:70-75; the 0.5 "hack" kept).
        var vertAcc = (2.0 * dy) / (BurnTime * BurnTime);
        var vertComp = vertAcc - Gravity;
        var acc = vertComp / ny;
        acc *= 0.5;

        _rockets[index].Init(OriginX, OriginY, nx, ny, acc, index, random);

        // fireworkManager.js:78-83.
        sound.Play(explosions.IsFace ? "firework_launch" : "firework_launch_quiet");
        return true;
    }

    /// <summary><c>update</c> (fireworkManager.js:86-94): the chance is per step.</summary>
    public void Update(StepDrawList draw)
    {
        if (random.NextDouble() < Chance)
        {
            Generate();
        }

        foreach (var rocket in _rockets)
        {
            if (rocket.Active)
            {
                rocket.Update(draw);
            }
        }
    }
}
