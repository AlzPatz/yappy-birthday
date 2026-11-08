using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One pop slot (<c>popManager.js:9-13, 16-25</c>).</summary>
public sealed class Pop
{
    public bool Active { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Life { get; set; }
}

/// <summary>
/// The original <c>popManager.js</c>: the burst drawn where a present was shot. Built once (the scene never resets it,
/// <c>sceneGame.js:35-36</c>). Fixed here: Q4 (<c>this.pop_frac_fading</c> was undefined, so the last 40 % of the life
/// drew NaN; the pop now fades out over its last 0.32 s).
/// </summary>
public sealed class PopManager
{
    // mainScreen.js:173-176.
    public const int MaxNumPops = 30;
    public const double PopDimension = 120.0;
    public const double PopLifeTime = 0.8;
    public const double PopFracFading = 0.4;

    // depth_game_pop (mainScreen.js:40).
    public const double DepthGamePop = 0.4;

    private readonly SoundManager _sound;
    private readonly Pop[] _pops;

    /// <summary><c>new popManagerObject</c> + <c>init</c> (popManager.js:1-14).</summary>
    public PopManager(SoundManager sound)
    {
        _sound = sound;
        _pops = new Pop[MaxNumPops];
        for (var p = 0; p < MaxNumPops; p++)
        {
            _pops[p] = new Pop();
        }
    }

    public IReadOnlyList<Pop> Pops => _pops;

    /// <summary><c>createPop</c> (popManager.js:16-27): <c>"pop"</c> plays even when no slot was free.</summary>
    public void Create(double x, double y)
    {
        foreach (var pop in _pops)
        {
            if (pop.Active)
            {
                continue;
            }

            pop.Active = true;
            pop.X = x;
            pop.Y = y;
            pop.Life = PopLifeTime;
            break;
        }

        _sound.Play("pop");
    }

    /// <summary><c>update</c> (popManager.js:29-67).</summary>
    public void Update(StepDrawList draw)
    {
        for (var p = 0; p < MaxNumPops; p++)
        {
            var pop = _pops[p];
            if (!pop.Active)
            {
                continue;
            }

            if (pop.Life == 0.0)
            {
                pop.Active = false;
                continue;
            }

            pop.Life -= FixedStepClock.StepSeconds;
            if (pop.Life < 0.0)
            {
                pop.Life = 0.0;
            }

            // popManager.js:40-46, Q4: divided by main.pop_frac_fading.
            var f = pop.Life / PopLifeTime;
            f = f <= PopFracFading ? f / PopFracFading : 1.0;
            var o = (float)ScalingQuadIn(f);
            draw.Draw("pop", (float)pop.X, (float)pop.Y, (float)PopDimension, (float)PopDimension, 0f,
                (float)(DepthGamePop + (0.001 * p)), o, o, o, o, 0f, 0f, 1f, 1f);
        }
    }

    /// <summary><c>scaling_function_quadin</c> (popManager.js:3-5).</summary>
    private static double ScalingQuadIn(double f) => 1.0 - ((1.0 - f) * (1.0 - f));
}
