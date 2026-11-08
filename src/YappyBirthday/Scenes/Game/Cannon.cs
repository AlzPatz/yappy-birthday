using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>The cannon's <c>state</c> (<c>cannon.js:25, 173-258</c>).</summary>
public enum CannonState
{
    Moving,
    Firing,
    Pausing,
}

/// <summary>One ejection cloud slot (<c>cannon.js:39-44, 53-64</c>).</summary>
public sealed class Ejection
{
    public bool Active { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double Count { get; set; }
}

/// <summary>
/// The original <c>cannon.js</c>: rolls along the ground, brakes and fires presents into <see cref="PresentManager"/>.
/// Fixed here: Q2 (the scene passes the round's elapsed fraction to <see cref="Update"/>; the JS passed nothing, so the
/// guaranteed spawn compared against NaN) and Q3 (braking past zero sets <c>xvel</c> to 0; the JS compared instead).
/// </summary>
public sealed class Cannon
{
    // mainScreen.js:247-257.
    public const double TargetHitRatio = 0.6;
    public const double MinPresentSpacingRatio = 0.4;
    public const double MaxMinSpacing = 2.0;
    public const double CannonMaxSpeed = 300.0;
    public const double CannonChangeDirChance = 0.04;
    public const double CannonMinTimeBetweenChangeDir = 1.5;
    public const double CannonAcc = 900.0;
    public const double CannonMinX = -100.0;
    public const double CannonMaxX = 250.0;
    public const double PresentMaxY = 300.0;
    public const double PresentMinY = 0.0;

    // depth_cannon_base, depth_cannon_wheels (mainScreen.js:44-45).
    public const float DepthCannonBase = 0.3f;
    public const float DepthCannonWheels = 0.29f;

    // cannon.js:6-7.
    public const double W = 128.0;
    public const double H = 128.0;

    // cannon.js:9-11: −300 + 60 = −240; −240 + 64 + 10 = −166.
    public const double GroundLevel = -300.0 + 60.0;
    public const double Y = GroundLevel + (0.5 * H) + 10.0;

    // cannon.js:14-19: wheel y −222, size 36.
    public const double WheelBase = 96.0;
    public const double WheelRadius = 18.0;
    public const double WheelY = GroundLevel + WheelRadius;
    public const double WheelDimension = 2.0 * WheelRadius;

    // cannon.js:27-28.
    public const double PauseTime = 0.3;

    // cannon.js:30-32: −166 + 20 = −146.
    public const double PresentLaunchDeltaY = 20.0;
    public const double LaunchY = Y + PresentLaunchDeltaY;

    // cannon.js:40, 45-48.
    public const int MaxNumEjections = 10;
    public const double EjectionW = 70.0;
    public const double EjectionH = 70.0;
    public const double EjectionTime = 1.0;
    public const float EjectionDepth = 0.42f;

    // cannon.js:50.
    public const double RadiansToDegrees = 360.0 / (2.0 * Math.PI);

    private readonly SoundManager _sound;
    private readonly Random _random;
    private readonly PresentManager _presents;
    private readonly Ejection[] _ejections;

    /// <summary><c>new cannon</c> (cannon.js:1-51). The direction is the only random draw.</summary>
    public Cannon(SoundManager sound, Random random, PresentManager presents)
    {
        _sound = sound;
        _random = random;
        _presents = presents;

        X = 0.0;
        XVel = 0.0;
        WheelRotation = 0.0;

        // cannon.js:24-28.
        Dir = _random.NextDouble() > 0.5 ? -1 : 1;
        State = CannonState.Moving;
        PauseCount = 0.0;

        // cannon.js:33-37: the vertical speeds whose apex lands between present_min_y and present_max_y.
        var maxd = (PresentMaxY - LaunchY) * ArrowManager.PixelsToMetres;
        var mind = (PresentMinY - LaunchY) * ArrowManager.PixelsToMetres;
        MaxYSpeed = Math.Sqrt(2.0 * -PresentManager.PresentGravity * maxd);
        MinYSpeed = Math.Sqrt(2.0 * -PresentManager.PresentGravity * mind);

        // cannon.js:39-44.
        _ejections = new Ejection[MaxNumEjections];
        for (var e = 0; e < MaxNumEjections; e++)
        {
            _ejections[e] = new Ejection();
        }
    }

    public double X { get; private set; }
    public double XVel { get; private set; }
    public double WheelRotation { get; private set; }
    public int Dir { get; private set; }
    public CannonState State { get; private set; }
    public double PauseCount { get; private set; }
    public double MaxYSpeed { get; }
    public double MinYSpeed { get; }
    public int MinTotalNumPresents { get; private set; }
    public double AvSpacing { get; private set; }
    public double MinSpacing { get; private set; }
    public double PresentChance { get; private set; }
    public double CountLastPresent { get; private set; }
    public double ChangeCount { get; private set; }
    public int NumPresentsFired { get; private set; }
    public IReadOnlyList<Ejection> Ejections => _ejections;

    /// <summary>
    /// <c>init</c> (cannon.js:66-78). Nothing else is reset: xvel, dir, state and the ejections carry over to a replay.
    /// </summary>
    public void Init()
    {
        MinTotalNumPresents = (int)Math.Floor(GameScene.TargetNumPresents / TargetHitRatio) + 1;
        AvSpacing = GameScene.TargetTime / MinTotalNumPresents;
        MinSpacing = MinPresentSpacingRatio * AvSpacing;
        if (MinSpacing > MaxMinSpacing)
        {
            MinSpacing = MaxMinSpacing;
        }

        PresentChance = 10.0 * (1.0 / (AvSpacing - MinSpacing));
        CountLastPresent = 0.0;
        ChangeCount = 0.0;
        NumPresentsFired = 0;
        X = 0.0;
    }

    /// <summary><c>triggerEjectionCloud</c> (cannon.js:53-64).</summary>
    private void TriggerEjectionCloud(double x, double y)
    {
        y += 96.0;
        foreach (var ejection in _ejections)
        {
            if (ejection.Active)
            {
                continue;
            }

            ejection.Active = true;
            ejection.Count = 0.0;
            ejection.X = x;
            ejection.Y = y;
            return;
        }
    }

    /// <summary><c>updateEjections</c> (cannon.js:80-108): still drawn (at 0) on the step it deactivates.</summary>
    private void UpdateEjections(StepDrawList draw)
    {
        foreach (var ejection in _ejections)
        {
            if (!ejection.Active)
            {
                continue;
            }

            ejection.Count += FixedStepClock.StepSeconds;
            if (ejection.Count > EjectionTime)
            {
                ejection.Count = EjectionTime;
                ejection.Active = false;
            }

            var o = (float)(1.0 - (ejection.Count / EjectionTime));
            draw.Draw("cannon_eject", (float)ejection.X, (float)ejection.Y, (float)EjectionW, (float)EjectionH, 0f,
                EjectionDepth, o, o, o, o, 0f, 0f, 1f, 1f);
        }
    }

    /// <summary><c>draw</c> (cannon.js:110-169).</summary>
    private void Draw(StepDrawList draw)
    {
        draw.Draw("cannon_base", (float)X, (float)Y, (float)W, (float)H, 0f, DepthCannonBase,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        // cannon.js:129-132.
        WheelRotation -= ((XVel * FixedStepClock.StepSeconds) / WheelRadius) * RadiansToDegrees;
        var wheelLx = X - (0.5 * WheelBase);
        var wheelRx = X + (0.5 * WheelBase);

        // cannon.js:134-168.
        draw.Draw("cannon_wheel", (float)wheelLx, (float)WheelY, (float)WheelDimension, (float)WheelDimension,
            (float)WheelRotation, DepthCannonWheels, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        draw.Draw("cannon_wheel", (float)wheelRx, (float)WheelY, (float)WheelDimension, (float)WheelDimension,
            (float)(WheelRotation + 30.0), DepthCannonWheels, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary>
    /// <c>update(fraction)</c> (cannon.js:171-261). <paramref name="fraction"/> is the round's elapsed fraction,
    /// count / target_time (Q2). The <c>&amp;&amp;</c> short-circuits decide which random draws happen, as in the JS.
    /// </summary>
    public void Update(double fraction, StepDrawList draw)
    {
        var s = FixedStepClock.StepSeconds;
        CountLastPresent += s;
        switch (State)
        {
            case CannonState.Moving:
                if (Dir == 1)
                {
                    // cannon.js:176-201.
                    if (XVel < CannonMaxSpeed)
                    {
                        XVel += CannonAcc * s;
                        if (XVel > CannonMaxSpeed)
                        {
                            XVel = CannonMaxSpeed;
                        }
                    }

                    X += XVel * s;
                    ChangeCount += s;
                    if (X >= CannonMaxX)
                    {
                        Dir = -1;
                        ChangeCount = 0.0;
                    }

                    if (ChangeCount > CannonMinTimeBetweenChangeDir && _random.NextDouble() < CannonChangeDirChance)
                    {
                        Dir = -1;
                        ChangeCount = 0.0;
                    }
                }
                else
                {
                    // cannon.js:202-227.
                    if (XVel > -CannonMaxSpeed)
                    {
                        XVel -= CannonAcc * s;
                        if (XVel < -CannonMaxSpeed)
                        {
                            XVel = -CannonMaxSpeed;
                        }
                    }

                    X += XVel * s;
                    ChangeCount += s;
                    if (X <= CannonMinX)
                    {
                        Dir = 1;
                        ChangeCount = 0.0;
                    }

                    if (ChangeCount > CannonMinTimeBetweenChangeDir && _random.NextDouble() < CannonChangeDirChance)
                    {
                        Dir = 1;
                        ChangeCount = 0.0;
                    }
                }

                // cannon.js:193-200 / 219-226 (identical in both directions).
                if (CountLastPresent > MinSpacing && _random.NextDouble() < PresentChance * s)
                {
                    State = CannonState.Firing;
                }
                else if (NumPresentsFired < Math.Floor(fraction * MinTotalNumPresents) + 1)
                {
                    State = CannonState.Firing;
                }

                break;
            case CannonState.Firing:
                // cannon.js:230-251, Q3: xvel set to 0 when the brake crosses zero.
                if (XVel != 0.0)
                {
                    if (XVel > 0.0)
                    {
                        XVel -= CannonAcc * s;
                        if (XVel < 0.0)
                        {
                            XVel = 0.0;
                            Fire();
                        }
                    }
                    else
                    {
                        XVel += CannonAcc * s;
                        if (XVel > 0.0)
                        {
                            XVel = 0.0;
                            Fire();
                        }
                    }
                }
                else
                {
                    Fire();
                }

                X += XVel * s;
                break;
            case CannonState.Pausing:
                // cannon.js:252-257.
                PauseCount += s;
                if (PauseCount > PauseTime)
                {
                    State = CannonState.Moving;
                }

                break;
        }

        Draw(draw);
        UpdateEjections(draw);
    }

    /// <summary><c>fire</c> (cannon.js:263-282).</summary>
    private void Fire()
    {
        PauseCount = 0.0;
        CountLastPresent = 0.0;
        NumPresentsFired++;

        var x = X;
        var y = LaunchY;
        var type = (int)Math.Floor(_random.NextDouble() * 3.0);
        var vr = -360 + (_random.NextDouble() * 720.0);
        var vx = 0.0;
        var vy = MinYSpeed + (_random.NextDouble() * (MaxYSpeed - MinYSpeed));

        _presents.Create(x, y, vx, vy, vr, type);

        TriggerEjectionCloud(X, Y);
        PauseCount = 0.0;
        State = CannonState.Pausing;
        _sound.Play("cannon");
    }
}
