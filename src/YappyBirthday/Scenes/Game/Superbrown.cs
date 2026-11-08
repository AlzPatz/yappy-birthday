using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>Super Brown's state (<c>superbrown.js:50-64</c>).</summary>
public enum SuperbrownState
{
    Still,
    Aiming,
    Firing,
}

/// <summary>
/// The original <c>superbrown.js</c>: the body and the aiming rig (shoulder, bow, two arms, two hands, the arrow in the
/// bow). Aims at the mouse while over the window, draws the bow while the left button is held and fires on release.
/// Every position is the JS number or formula cited; the only mouse-to-world conversion is
/// <see cref="StepInputState.MouseWorld"/>.
/// </summary>
public sealed class Superbrown(ArrowManager arrows, SoundManager sound)
{
    // superbrown.js:9-36.
    public const double BodyX = -340.0;
    public const double BodyY = -168.0;
    public const double BodyW = 71.0;
    public const double BodyH = 142.0;
    public const double PivotX = -358.0;
    public const double PivotY = -180.0;
    public const double MinAngle = 67.5;
    public const double MaxAngle = 155.5;
    public const double ArmHeight = 18.0;
    public const double ShoulderLength = 8.0;
    public const double HandLength = ShoulderLength;
    public const double BowW = 30.0;
    public const double BowH = 75.0;
    public const double LengthToBow = 56.0;
    public const double MaxArmLength = LengthToBow - (0.5 * BowW) + (0.5 * HandLength);
    public const double MinArmPointAsFraction = 0.55;
    public const double InnerShoulderX = PivotX + 30.0;
    public const double InnerShoulderY = PivotY + 6.0;

    // mainScreen.js:31-37.
    public const float DepthBody = 0.7f;
    public const float DepthArm = 0.67f;
    public const float DepthBow = 0.69f;
    public const float DepthOutsideHand = 0.68f;
    public const float DepthOutsideMiddleArm = 0.671f;
    public const float DepthInnerHand = 0.72f;
    public const float DepthArrowInBow = 0.685f;

    // total_draw_time, wait_between_arrows (mainScreen.js:139-140).
    public const double TotalDrawTime = 2.0;
    public const double WaitBetweenArrows = 0.25;

    // superbrown.js:7.
    private const double Opacity = 1.0;

    private bool _firstFireFrame;
    private double _waitCount;

    public SuperbrownState State { get; private set; } = SuperbrownState.Still;

    /// <summary>superbrown.js:23.</summary>
    public double Angle { get; private set; } = 90.0;

    public bool IsDrawing { get; private set; }

    public double DrawCount { get; private set; }

    /// <summary>superbrown.js:40.</summary>
    public double DrawPercentage { get; private set; }

    /// <summary>(0,1) rotated by angle + 180° (superbrown.js:206-207), as of the last rig draw.</summary>
    public (double X, double Y) Unit { get; private set; }

    /// <summary>The arrow-in-bow centre (superbrown.js:342-343), as of the last rig draw with the arrow.</summary>
    public (double X, double Y) ArrowMiddlePos { get; private set; }

    /// <summary><c>setState</c> (superbrown.js:50-64).</summary>
    public void SetState(SuperbrownState state) => State = state;

    /// <summary><c>update</c> (superbrown.js:66-158).</summary>
    public void Update(StepInputState input, StepDrawList draw)
    {
        // superbrown.js:72-88.
        var o = (float)Opacity;
        draw.Draw("sb-body", (float)BodyX, (float)BodyY, (float)BodyW, (float)BodyH, 0f, DepthBody,
            o, o, o, o, 0f, 0f, 1f, 1f);

        switch (State)
        {
            case SuperbrownState.Still:
                // superbrown.js:92.
                DrawArmsAndBow(draw, 100.0, 1.0, true);
                break;
            case SuperbrownState.Aiming:
                // superbrown.js:95-135.
                Aim(input);
                var frac = 0.0;
                DrawPercentage = 1.0;

                if (IsDrawing)
                {
                    DrawCount += FixedStepClock.StepSeconds;
                    if (DrawCount > TotalDrawTime)
                    {
                        DrawCount = TotalDrawTime;
                    }

                    frac = DrawCount / TotalDrawTime;
                }

                if (frac <= 0.5)
                {
                    DrawPercentage = 1.0 - BowScalar(frac * 2.0);
                }
                else
                {
                    DrawPercentage = BowScalar((frac - 0.5) * 2.0);
                }

                DrawArmsAndBow(draw, Angle, DrawPercentage, true);

                // Release is checked before press (superbrown.js:125-135). The MouseOverWindow gate is the port's
                // bar-click rule (6a78f16a: clicks in the letterbox bars are ignored), not in superbrown.js, so a press
                // or release on a black bar neither draws nor fires the bow.
                if (IsDrawing && input.LeftReleased && input.MouseOverWindow)
                {
                    State = SuperbrownState.Firing;
                    _firstFireFrame = true;
                    _waitCount = 0.0;
                }

                if (!IsDrawing && input.LeftPressed && input.MouseOverWindow)
                {
                    IsDrawing = true;
                    DrawCount = 0.0;
                }

                break;
            case SuperbrownState.Firing:
                // superbrown.js:138-155.
                DrawArmsAndBow(draw, Angle, DrawPercentage, false);

                if (_firstFireFrame)
                {
                    _firstFireFrame = false;
                    arrows.Fire(1.0 - DrawPercentage, ArrowMiddlePos.X, ArrowMiddlePos.Y, Unit.X, Unit.Y);
                    sound.Play("bow_release");
                }

                _waitCount += FixedStepClock.StepSeconds;
                if (_waitCount > WaitBetweenArrows)
                {
                    IsDrawing = false;
                    State = SuperbrownState.Aiming;
                }

                break;
        }
    }

    /// <summary>
    /// <c>calculatePointerAngles</c> (superbrown.js:160-181): only while the mouse is over the window; the pointer in
    /// the world comes from <see cref="StepInputState.MouseWorld"/> (the JS's hand conversion, :162-163).
    /// </summary>
    public void Aim(StepInputState input)
    {
        if (!input.MouseOverWindow)
        {
            return;
        }

        var pointer = input.MouseWorld;
        var deltaX = pointer.X - PivotX;
        var deltaY = pointer.Y - PivotY;
        var len = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
        var nx = deltaX / len;
        var ny = deltaY / len;

        var angle = 90.0 + (Math.Atan2(ny, nx) * (180.0 / Math.PI));

        // superbrown.js:174-179: max first, then min.
        if (angle > MaxAngle)
        {
            angle = MaxAngle;
        }

        if (angle < MinAngle)
        {
            angle = MinAngle;
        }

        Angle = angle;
    }

    /// <summary>
    /// <c>drawArmsAndBow</c> (superbrown.js:183-363), in the JS's draw order: shoulder, bow, outer hand, outer arm,
    /// inner hand, inner arm, and the arrow when <paramref name="isArrow"/>.
    /// </summary>
    public void DrawArmsAndBow(StepDrawList draw, double angle, double fraction, bool isArrow)
    {
        var o = (float)Opacity;
        var rot = (float)(angle - 90.0);

        // Shoulder (superbrown.js:185-202).
        draw.Draw("sb-shoulder", (float)PivotX, (float)PivotY, (float)ShoulderLength, (float)ArmHeight, rot, DepthArm,
            o, o, o, o, 0f, 0f, 1f, 1f);

        // Bow (superbrown.js:206-228).
        var unit = Rotate(0.0, 1.0, (angle + 180.0) * (Math.PI / 180.0));
        Unit = unit;
        var bowX = PivotX + (unit.X * LengthToBow);
        var bowY = PivotY + (unit.Y * LengthToBow);
        draw.Draw("bow", (float)bowX, (float)bowY, (float)BowW, (float)BowH, rot, DepthBow,
            o, o, o, o, 0f, 0f, 1f, 1f);

        // superbrown.js:231-236.
        var armMinLen = MinArmPointAsFraction * MaxArmLength;
        var additional = MaxArmLength - armMinLen;
        var armCurrentLength = armMinLen + (fraction * additional);
        var armMiddleLength = armCurrentLength - (0.5 * ShoulderLength) - HandLength;
        var disToMiddleHand = (0.5 * ShoulderLength) + armMiddleLength + (0.5 * HandLength);

        // Outer hand (superbrown.js:239-258).
        var outerHandX = PivotX + (unit.X * disToMiddleHand);
        var outerHandY = PivotY + (unit.Y * disToMiddleHand);
        draw.Draw("sb-hand-fingers", (float)outerHandX, (float)outerHandY, (float)HandLength, (float)ArmHeight, rot,
            DepthOutsideHand, o, o, o, o, 0f, 0f, 1f, 1f);

        // Outer middle of arm (superbrown.js:261-281).
        var disMiddleMiddle = (0.5 * ShoulderLength) + (0.5 * armMiddleLength);
        var outerArmX = PivotX + (unit.X * disMiddleMiddle);
        var outerArmY = PivotY + (unit.Y * disMiddleMiddle);
        draw.Draw("sb-arm", (float)outerArmX, (float)outerArmY, (float)armMiddleLength, (float)ArmHeight, rot,
            DepthOutsideMiddleArm, o, o, o, o, 0f, 0f, 1f, 1f);

        // Inner arm set up (superbrown.js:284-295).
        var targetX = bowX + (unit.X * (0.5 * BowW));
        var targetY = bowY + (unit.Y * (0.5 * BowW));
        var deltaX = targetX - InnerShoulderX;
        var deltaY = targetY - InnerShoulderY;
        var len = Math.Sqrt((deltaX * deltaX) + (deltaY * deltaY));
        var nx = deltaX / len;
        var ny = deltaY / len;
        var innerAngle = 90.0 + (Math.Atan2(ny, nx) * (180.0 / Math.PI));
        var innerUnit = Rotate(0.0, 1.0, (innerAngle + 180.0) * (Math.PI / 180.0));
        var innerRot = (float)(innerAngle - 90.0);

        // Inner hand (superbrown.js:298-315).
        draw.Draw("sb-hand-fingers", (float)targetX, (float)targetY, (float)HandLength, (float)ArmHeight, innerRot,
            DepthInnerHand, o, o, o, o, 0f, 0f, 1f, 1f);

        // Inner arm (superbrown.js:317-338).
        var lenInnerArm = len - (0.5 * HandLength);
        var innerArmX = InnerShoulderX + (innerUnit.X * (0.5 * lenInnerArm));
        var innerArmY = InnerShoulderY + (innerUnit.Y * (0.5 * lenInnerArm));
        draw.Draw("sb-arm", (float)innerArmX, (float)innerArmY, (float)lenInnerArm, (float)ArmHeight, innerRot,
            DepthInnerHand, o, o, o, o, 0f, 0f, 1f, 1f);

        if (isArrow)
        {
            // superbrown.js:340-362.
            var arrowX = outerHandX + (unit.X * 0.5 * ArrowManager.ArrowLength);
            var arrowY = outerHandY + (unit.Y * 0.5 * ArrowManager.ArrowLength);
            ArrowMiddlePos = (arrowX, arrowY);
            draw.Draw("arrow", (float)arrowX, (float)arrowY, (float)ArrowManager.ArrowLength,
                (float)ArrowManager.ArrowHeight, rot, DepthArrowInBow, o, o, o, o, 0f, 0f, 1f, 1f);
        }
    }

    /// <summary><c>bow_scalar</c> (superbrown.js:42-44). The comment says "QUAD IN" but this is the ease-out curve; kept.</summary>
    private static double BowScalar(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary><c>vec2.rotateSelf</c> (useful.js:40-44): counter-clockwise by <paramref name="r"/> radians.</summary>
    private static (double X, double Y) Rotate(double x, double y, double r) =>
        ((x * Math.Cos(r)) - (y * Math.Sin(r)), (x * Math.Sin(r)) + (y * Math.Cos(r)));
}
