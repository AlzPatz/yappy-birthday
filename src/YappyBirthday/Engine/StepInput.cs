using System.Numerics;

namespace YappyBirthday.Engine;

/// <summary>What one engine frame reports for the mouse: this frame's edges, the held state and the window position.</summary>
public readonly record struct FrameInput(
    bool LeftPressed,
    bool LeftReleased,
    bool LeftHeld,
    bool RightPressed,
    bool RightReleased,
    bool RightHeld,
    Vector2 MousePosition);

/// <summary>
/// The input one fixed step sees. In the JS the pressed/released flags live for exactly one update
/// (<c>input.js:12, 139-152, 212</c>); here they live for one step. <see cref="MousePosition"/> is in window pixels;
/// world and GUI positions go through <see cref="CoordinateHelper"/>.
/// </summary>
public readonly record struct StepInputState(
    bool LeftPressed,
    bool LeftReleased,
    bool LeftHeld,
    bool RightPressed,
    bool RightReleased,
    bool RightHeld,
    Vector2 MousePosition)
{
    public Vector2 MouseWorld => CoordinateHelper.MouseToWorld(MousePosition);

    public Vector2 MouseGui => CoordinateHelper.MouseToGui(MousePosition);
}

/// <summary>
/// Per-step input latch. Each frame ORs its pressed/released edges into the latch and overwrites the held flags and
/// the position; the first step that runs consumes the edges. An edge seen in a frame that runs no step is kept for the
/// next step; in a frame that runs two steps only the first sees it. Pure: no yak2d types.
/// </summary>
/// <param name="autoclickTicks">
/// Steps (numbered by the tick they complete, as FrameCapture counts) that report a scripted left release at the window
/// centre (YAPPY_AUTOCLICK_TICKS).
/// </param>
public sealed class StepInput(IReadOnlyCollection<int> autoclickTicks)
{
    /// <summary>Where a scripted click is released: the window centre, in window pixels.</summary>
    public static readonly Vector2 AutoclickPosition = new(400f, 300f);

    private readonly HashSet<int> _autoclick = [.. autoclickTicks];

    private bool _leftPressed;
    private bool _leftReleased;
    private bool _rightPressed;
    private bool _rightReleased;
    private bool _leftHeld;
    private bool _rightHeld;
    private Vector2 _mouse;

    public StepInput()
        : this([])
    {
    }

    /// <summary>Records one engine frame's input.</summary>
    public void Frame(FrameInput f)
    {
        _leftPressed |= f.LeftPressed;
        _leftReleased |= f.LeftReleased;
        _rightPressed |= f.RightPressed;
        _rightReleased |= f.RightReleased;
        _leftHeld = f.LeftHeld;
        _rightHeld = f.RightHeld;
        _mouse = f.MousePosition;
    }

    /// <summary>
    /// The input for the step that completes tick <paramref name="stepTick"/>. Clears the pressed/released latch;
    /// held flags and position persist.
    /// </summary>
    public StepInputState Consume(int stepTick)
    {
        var state = new StepInputState(
            _leftPressed, _leftReleased, _leftHeld, _rightPressed, _rightReleased, _rightHeld, _mouse);
        _leftPressed = false;
        _leftReleased = false;
        _rightPressed = false;
        _rightReleased = false;

        if (_autoclick.Contains(stepTick))
        {
            state = state with { LeftReleased = true, MousePosition = AutoclickPosition };
        }

        return state;
    }
}
