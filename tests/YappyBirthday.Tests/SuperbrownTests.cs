using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>superbrown.js: aiming, draw power and the rig geometry, expectations from the JS formulas.</summary>
public class SuperbrownTests
{
    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private static (Superbrown Sb, ArrowManager Arrows, FakeSoundBackend Backend) Make()
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var arrows = new ArrowManager();
        return (new Superbrown(arrows, sound), arrows, backend);
    }

    private static StepInputState Over(float mx, float my) =>
        new(false, false, false, false, false, false, new Vector2(mx, my), MouseOverWindow: true);

    [Theory]
    [InlineData(20f, 20f, 155.5)]
    [InlineData(325f, 197f, 135.0)]
    [InlineData(393f, 335f, 112.45)]
    [InlineData(422f, 480f, 90.0)]
    [InlineData(700f, 595f, 80.09)]
    [InlineData(400f, 300f, 116.69)]
    [InlineData(100f, 590f, 67.5)]
    public void Aim_WindowMouse_GivesClampedAngle(float mx, float my, double expected)
    {
        var (sb, _, _) = Make();
        sb.Aim(Over(mx, my));
        Near(expected, sb.Angle, 0.01);
    }

    [Fact]
    public void Aim_UnclampedValues_FromTheFormula()
    {
        // (20,20) is world (−380, 280): 90 + atan2(460, −22) = 182.74 before the clamp.
        Near(182.74, 90.0 + (Math.Atan2(460.0, -22.0) * 180.0 / Math.PI), 0.01);
        // (100,590) is world (−300, −290): under 67.5 before the clamp.
        Assert.True(90.0 + (Math.Atan2(-110.0, 58.0) * 180.0 / Math.PI) < 67.5);
    }

    [Fact]
    public void Aim_NotOverWindow_LeavesAngle()
    {
        var (sb, _, _) = Make();
        sb.Aim(Over(325f, 197f));
        Near(135.0, sb.Angle, 0.01);
        var before = sb.Angle;
        sb.Aim(new StepInputState(false, false, false, false, false, false, new Vector2(20f, 20f)));
        Assert.Equal(before, sb.Angle);
    }

    /// <summary>superbrown.js:96-120 for a draw count after <paramref name="n"/> additions.</summary>
    private static double ExpectedPercentage(int n)
    {
        var count = 0.0;
        for (var i = 0; i < n; i++)
        {
            count += FixedStepClock.StepSeconds;
            if (count > 2.0)
            {
                count = 2.0;
            }
        }

        var frac = count / 2.0;
        static double Q(double f) => 1.0 - ((1.0 - f) * (1.0 - f));
        return frac <= 0.5 ? 1.0 - Q(2.0 * frac) : Q(2.0 * (frac - 0.5));
    }

    [Theory]
    [InlineData(30, 0.25)]
    [InlineData(60, 0.0)]
    [InlineData(120, 1.0)]
    [InlineData(200, 1.0)]
    public void DrawPower_HeldSteps(int held, double approx)
    {
        var (sb, _, _) = Make();
        sb.SetState(SuperbrownState.Aiming);
        var press = Over(400f, 300f) with { LeftPressed = true };
        var hold = Over(400f, 300f) with { LeftHeld = true };

        // The press step: not drawing yet at the top, so 1.
        sb.Update(press, new StepDrawList());
        Assert.True(sb.IsDrawing);
        Assert.Equal(1.0, sb.DrawPercentage);

        for (var i = 1; i <= held; i++)
        {
            sb.Update(hold, new StepDrawList());
            Near(ExpectedPercentage(i), sb.DrawPercentage, 1e-12);
        }

        Near(approx, sb.DrawPercentage, 1e-6);
        if (held >= 120)
        {
            Assert.Equal(1.0, sb.DrawPercentage);
        }

        Assert.Equal(SuperbrownState.Aiming, sb.State);
    }

    [Fact]
    public void NotDrawing_PercentageIsOne()
    {
        var (sb, _, _) = Make();
        sb.SetState(SuperbrownState.Aiming);
        for (var i = 0; i < 10; i++)
        {
            sb.Update(Over(400f, 300f), new StepDrawList());
            Assert.Equal(1.0, sb.DrawPercentage);
            Assert.False(sb.IsDrawing);
        }
    }

    [Fact]
    public void PressAndReleaseSameStep_StartsDrawing_DoesNotFire()
    {
        var (sb, arrows, backend) = Make();
        sb.SetState(SuperbrownState.Aiming);
        sb.Update(Over(400f, 300f) with { LeftPressed = true, LeftReleased = true }, new StepDrawList());

        Assert.True(sb.IsDrawing);
        Assert.Equal(SuperbrownState.Aiming, sb.State);
        sb.Update(Over(400f, 300f), new StepDrawList());
        Assert.Equal(SuperbrownState.Aiming, sb.State);
        Assert.All(arrows.Arrows, a => Assert.False(a.Active));
        Assert.Equal(0, backend.PlayCount("bow_release"));
    }

    [Fact]
    public void Release_FiresNextStep_WaitsThenAimsAgain()
    {
        var (sb, arrows, backend) = Make();
        sb.SetState(SuperbrownState.Aiming);
        sb.Update(Over(400f, 300f) with { LeftPressed = true }, new StepDrawList());
        for (var i = 0; i < 30; i++)
        {
            sb.Update(Over(400f, 300f), new StepDrawList());
        }

        sb.Update(Over(400f, 300f) with { LeftReleased = true }, new StepDrawList());
        Assert.Equal(SuperbrownState.Firing, sb.State);
        var dp = sb.DrawPercentage;
        var mid = sb.ArrowMiddlePos;
        var unit = sb.Unit;
        Assert.Equal(0, backend.PlayCount("bow_release"));

        var draw = new StepDrawList();
        sb.Update(Over(400f, 300f), draw);
        Assert.Equal(1, backend.PlayCount("bow_release"));
        var a = arrows.Arrows[0];
        Assert.True(a.Active);
        Assert.Equal((1.0 - dp, mid.X, mid.Y, unit.X, unit.Y), (a.Power, a.X, a.Y, a.Nx, a.Ny));
        // Firing draws no arrow in the bow: body + 6 rig sprites.
        Assert.Equal(7, draw.Requests.Count);
        Assert.DoesNotContain(draw.Requests.OfType<SpriteRequest>(), q => q.Tex == "arrow");

        // wait_count > 0.25 (superbrown.js:151-155): 15 additions of the widened step give 0.25000001.
        var waited = 0.0;
        var steps = 1;
        waited += FixedStepClock.StepSeconds;
        while (waited <= 0.25)
        {
            Assert.Equal(SuperbrownState.Firing, sb.State);
            sb.Update(Over(400f, 300f), new StepDrawList());
            waited += FixedStepClock.StepSeconds;
            steps++;
        }

        Assert.Equal(SuperbrownState.Aiming, sb.State);
        Assert.False(sb.IsDrawing);
        Assert.Equal(1, backend.PlayCount("bow_release"));
        Assert.Single(arrows.Arrows, x => x.Active);
        Assert.True(steps >= 15);
    }

    private sealed record Sprite(string Tex, double X, double Y, double W, double H, double Rot, float Depth);

    /// <summary>The item 11 formulas (superbrown.js:183-363), recomputed here.</summary>
    private static List<Sprite> ExpectedRig(double angle, double fraction, bool isArrow)
    {
        static (double X, double Y) Rot(double x, double y, double r) =>
            ((x * Math.Cos(r)) - (y * Math.Sin(r)), (x * Math.Sin(r)) + (y * Math.Cos(r)));

        const double px = -358.0, py = -180.0, isx = -328.0, isy = -174.0;
        var list = new List<Sprite> { new("sb-shoulder", px, py, 8, 18, angle - 90, 0.67f) };
        var unit = Rot(0, 1, (angle + 180) * Math.PI / 180);
        // (sin angle, −cos angle).
        Near(Math.Sin(angle * Math.PI / 180), unit.X, 1e-12);
        Near(-Math.Cos(angle * Math.PI / 180), unit.Y, 1e-12);
        var bow = (X: px + (unit.X * 56), Y: py + (unit.Y * 56));
        list.Add(new("bow", bow.X, bow.Y, 30, 75, angle - 90, 0.69f));
        var armLen = (0.55 * 45) + (fraction * (45 - (0.55 * 45)));
        var mid = armLen - 4 - 8;
        var hand = (X: px + (unit.X * (4 + mid + 4)), Y: py + (unit.Y * (4 + mid + 4)));
        list.Add(new("sb-hand-fingers", hand.X, hand.Y, 8, 18, angle - 90, 0.68f));
        list.Add(new("sb-arm", px + (unit.X * (4 + (0.5 * mid))), py + (unit.Y * (4 + (0.5 * mid))), mid, 18, angle - 90, 0.671f));
        var target = (X: bow.X + (unit.X * 15), Y: bow.Y + (unit.Y * 15));
        var dx = target.X - isx;
        var dy = target.Y - isy;
        var len = Math.Sqrt((dx * dx) + (dy * dy));
        var innerAngle = 90 + (Math.Atan2(dy / len, dx / len) * 180 / Math.PI);
        var innerUnit = Rot(0, 1, (innerAngle + 180) * Math.PI / 180);
        list.Add(new("sb-hand-fingers", target.X, target.Y, 8, 18, innerAngle - 90, 0.72f));
        list.Add(new("sb-arm", isx + (innerUnit.X * 0.5 * (len - 4)), isy + (innerUnit.Y * 0.5 * (len - 4)), len - 4, 18, innerAngle - 90, 0.72f));
        if (isArrow)
        {
            list.Add(new("arrow", hand.X + (unit.X * 40), hand.Y + (unit.Y * 40), 80, 17, angle - 90, 0.685f));
        }

        return list;
    }

    private static void AssertRig(IReadOnlyList<SceneRequest> requests, double angle, double fraction, bool isArrow)
    {
        var expected = ExpectedRig(angle, fraction, isArrow);
        Assert.Equal(expected.Count, requests.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            var e = expected[i];
            var q = Assert.IsType<SpriteRequest>(requests[i]);
            Assert.Equal(e.Tex, q.Tex);
            Assert.False(q.Gui);
            Near(e.X, q.X, 1e-3);
            Near(e.Y, q.Y, 1e-3);
            Near(e.W, q.W, 1e-3);
            Near(e.H, q.H, 1e-3);
            Near(e.Rot, q.RotDeg, 1e-3);
            Assert.Equal(e.Depth, q.Depth);
            Assert.Equal((1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f), (q.R, q.G, q.B, q.A, q.U0, q.V0, q.U1, q.V1));
        }
    }

    [Theory]
    [InlineData(90.0, 1.0)]
    [InlineData(90.0, 0.0)]
    [InlineData(135.0, 1.0)]
    public void Rig_AllSevenSprites(double angle, double fraction)
    {
        var (sb, _, _) = Make();
        var draw = new StepDrawList();
        sb.DrawArmsAndBow(draw, angle, fraction, true);
        AssertRig(draw.Requests, angle, fraction, true);
    }

    [Fact]
    public void Rig_SpotValues()
    {
        var (sb, _, _) = Make();
        var draw = new StepDrawList();
        sb.DrawArmsAndBow(draw, 90.0, 1.0, true);
        var q = draw.Requests.Cast<SpriteRequest>().ToList();

        Near(-302, q[1].X, 1e-3);
        Near(-180, q[1].Y, 1e-3);
        Near(-317, q[2].X, 1e-3);
        Near(-180, q[2].Y, 1e-3);
        Near(-337.5, q[3].X, 1e-3);
        Near(-180, q[3].Y, 1e-3);
        Assert.Equal((33f, 18f), (q[3].W, q[3].H));
        Near(-277, q[6].X, 1e-3);
        Near(-180, q[6].Y, 1e-3);
        Assert.Equal((80f, 17f), (q[6].W, q[6].H));
        Near(-277, sb.ArrowMiddlePos.X, 1e-9);

        var zero = new StepDrawList();
        sb.DrawArmsAndBow(zero, 90.0, 0.0, true);
        var arrow = Assert.IsType<SpriteRequest>(zero.Requests[6]);
        Near(-297.25, arrow.X, 1e-3);
        Near(-180, arrow.Y, 1e-3);
    }

    [Fact]
    public void Still_DrawsBodyThenRigAtAngle100Fraction1WithArrow()
    {
        var (sb, _, _) = Make();
        Assert.Equal(SuperbrownState.Still, sb.State);
        var draw = new StepDrawList();
        sb.Update(Over(20f, 20f), draw);

        var body = Assert.IsType<SpriteRequest>(draw.Requests[0]);
        Assert.Equal(new SpriteRequest(false, "sb-body", -340f, -168f, 71f, 142f, 0f, 0.7f, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f), body);
        AssertRig(draw.Requests.Skip(1).ToList(), 100.0, 1.0, true);
        // Still does not aim.
        Assert.Equal(90.0, sb.Angle);
    }
}
