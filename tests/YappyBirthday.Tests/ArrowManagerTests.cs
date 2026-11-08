using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>arrowManager.js with the mainScreen.js:136-153 constants; expectations from the JS formulas.</summary>
public class ArrowManagerTests
{
    private static readonly double S = FixedStepClock.StepSeconds;

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    [Fact]
    public void Constants_MatchMainScreen()
    {
        Assert.Equal(20, ArrowManager.MaxNumArrows);
        Assert.Equal(17.0, ArrowManager.ArrowHeight);
        // 1 / (10 / 800), which may differ from 80 in the last bit.
        Near(80.0, ArrowManager.MetresToPixels, 1e-12);
        Assert.Equal(10.5, ArrowManager.ArrowDeltaSpeed);
    }

    [Fact]
    public void Fire_SetsSlot_SpeedFromPower()
    {
        var arrows = new ArrowManager();
        arrows.Fire(0.5, -300.0, -160.0, 0.6, 0.8);
        var a = arrows.Arrows[0];

        var v = 1.5 + (0.5 * 10.5);
        Assert.True(a.Active && a.CanCollide && !a.IsFrozen);
        Assert.Equal((1.0, 0.0, 0.5), (a.Opacity, a.Count, a.Power));
        Assert.Equal((-300.0, -160.0, 0.6, 0.8), (a.X, a.Y, a.Nx, a.Ny));
        Assert.Equal((0.6 * v, 0.8 * v), (a.Vx, a.Vy));
        Assert.Equal((-300.0 + (0.6 * 40.0), -160.0 + (0.8 * 40.0)), (a.TipX, a.TipY));
        Assert.All(arrows.Arrows.Skip(1), x => Assert.False(x.Active));
    }

    [Fact]
    public void OneStep_EulerVyBeforePosition_InMetres()
    {
        var arrows = new ArrowManager();
        arrows.Fire(1.0, -300.0, -160.0, 0.6, 0.8);
        var draw = new StepDrawList();
        arrows.Update(draw);
        var a = arrows.Arrows[0];

        var vx = 0.6 * 12.0;
        var vy = (0.8 * 12.0) + (-9.8 * S);
        var x = (-300.0 * (10.0 / 800.0)) + (vx * S);
        var y = (-160.0 * (10.0 / 800.0)) + (vy * S);
        Near(x * 80.0, a.X, 1e-9);
        Near(y * 80.0, a.Y, 1e-9);
        Near(vx, a.Vx, 1e-12);
        Near(vy, a.Vy, 1e-12);
        var vel = Math.Sqrt((vx * vx) + (vy * vy));
        Near(vx / vel, a.Nx, 1e-12);
        Near(vy / vel, a.Ny, 1e-12);
        Near(a.X + (a.Nx * 40.0), a.TipX, 1e-9);

        var q = Assert.IsType<SpriteRequest>(Assert.Single(draw.Requests));
        Assert.Equal(("arrow", false, 80f, 17f, 0.5f), (q.Tex, q.Gui, q.W, q.H, q.Depth));
        Assert.Equal(((float)a.X, (float)a.Y), (q.X, q.Y));
        // Rotation: (−90 + atan2 · 180/π) + 90 = atan2(ny, nx) in degrees.
        Near(Math.Atan2(a.Ny, a.Nx) * (180.0 / Math.PI), q.RotDeg, 1e-4);
        Assert.Equal((1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f), (q.R, q.G, q.B, q.A, q.U0, q.V0, q.U1, q.V1));
    }

    [Fact]
    public void TwentySlots_TwentyFirstFireIgnored_DepthPerSlot()
    {
        var arrows = new ArrowManager();
        for (var i = 0; i < 21; i++)
        {
            arrows.Fire(0.0, i, 0.0, 1.0, 0.0);
        }

        Assert.Equal(20, arrows.Arrows.Count);
        Assert.All(arrows.Arrows, a => Assert.True(a.Active));
        // The 21st (x = 20) found no slot.
        Assert.DoesNotContain(arrows.Arrows, a => a.X == 20.0);

        var draw = new StepDrawList();
        arrows.Update(draw);
        Assert.Equal(20, draw.Requests.Count);
        for (var slot = 0; slot < 20; slot++)
        {
            Assert.Equal((float)(0.5 + (0.001 * slot)), Assert.IsType<SpriteRequest>(draw.Requests[slot]).Depth);
        }
    }

    [Fact]
    public void Lifetime_OpaqueThrough7Point2_ThenLinearFade_InactiveAtCount8()
    {
        var arrows = new ArrowManager();
        arrows.Fire(1.0, 0.0, 0.0, 1.0, 0.0);
        var a = arrows.Arrows[0];
        // Frozen so the long flight stays finite; lifetime and fade run regardless (arrowManager.js:62-72).
        a.IsFrozen = true;

        var count = 0.0;
        var step = 0;
        while (a.Active)
        {
            step++;
            var draw = new StepDrawList();
            arrows.Update(draw);
            count += S;
            if (count > 8.0)
            {
                count = 8.0;
            }

            var f = count / 8.0;
            var expected = f > 0.9 ? 1.0 - ((f - 0.9) / 0.1) : 1.0;
            Near(expected, a.Opacity, 1e-12);
            if (count <= 7.2)
            {
                Assert.Equal(1.0, a.Opacity);
            }

            var q = Assert.IsType<SpriteRequest>(Assert.Single(draw.Requests));
            Near(expected, q.A, 1e-6);
            Assert.Equal(count == 8.0, !a.Active);
        }

        // 480 additions of the widened float step pass 8.0.
        Assert.Equal(480, step);
        Assert.Equal(8.0, a.Count);
        // 1 − ((1 − 0.9) / 0.1) leaves a rounding residue, not exactly 0.
        Near(0.0, a.Opacity, 1e-12);

        var after = new StepDrawList();
        arrows.Update(after);
        Assert.Empty(after.Requests);
    }
}
