using System.Numerics;
using YappyBirthday.Engine;

namespace YappyBirthday.Tests;

/// <summary><see cref="WindowLayout"/>: the 4:3 fit, the window→game mouse mapping and the default whole-number size.</summary>
public class WindowLayoutTests
{
    // Every expected value below is a whole number reached through exact float products; 1e-3 only absorbs
    // division rounding (none of these cases has any).
    private const float Tolerance = 1e-3f;

    private static void AssertNear(Vector2 expected, Vector2 actual)
    {
        Assert.True(
            Math.Abs(expected.X - actual.X) <= Tolerance && Math.Abs(expected.Y - actual.Y) <= Tolerance,
            $"expected {expected}, got {actual}");
    }

    [Theory]
    [InlineData(800, 600, 0, 0, 800, 600, 1)]
    [InlineData(1600, 1200, 0, 0, 1600, 1200, 2)]
    [InlineData(1920, 1080, 240, 0, 1440, 1080, 1)]
    [InlineData(2560, 1440, 320, 0, 1920, 1440, 2)]
    [InlineData(1000, 1000, 0, 125, 1000, 750, 1)]
    [InlineData(3840, 2160, 480, 0, 2880, 2160, 3)]
    public void Fit_GivesCentredFourThreeViewport_AndWholePrescale(
        int windowW, int windowH, int x, int y, int w, int h, int n)
    {
        var layout = WindowLayout.Fit(windowW, windowH);

        Assert.Equal((x, y, w, h, n), (layout.X, layout.Y, layout.W, layout.H, layout.N));
        Assert.Equal((windowW, windowH), (layout.WindowWidth, layout.WindowHeight));
        Assert.Equal(800 * n, layout.IntermediateWidth);
        Assert.Equal(600 * n, layout.IntermediateHeight);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(500, 300)]
    public void Fit_TinyOrZeroWindow_KeepsViewportAtLeastOnePixel_AndPrescaleOne(int windowW, int windowH)
    {
        var layout = WindowLayout.Fit(windowW, windowH);

        Assert.True(layout.W >= 1, $"W = {layout.W}");
        Assert.True(layout.H >= 1, $"H = {layout.H}");
        Assert.Equal(1, layout.N);
    }

    [Theory]
    [InlineData(800, 600)]
    [InlineData(1600, 1200)]
    [InlineData(1920, 1080)]
    [InlineData(2560, 1440)]
    [InlineData(1000, 1000)]
    [InlineData(3840, 2160)]
    public void WindowToGame_CornersAndCentre(int windowW, int windowH)
    {
        var l = WindowLayout.Fit(windowW, windowH);

        var (topLeft, topLeftInside) = l.WindowToGame(new Vector2(l.X, l.Y));
        AssertNear(Vector2.Zero, topLeft);
        Assert.True(topLeftInside);

        var (centre, centreInside) = l.WindowToGame(new Vector2(l.X + (l.W / 2f), l.Y + (l.H / 2f)));
        AssertNear(new Vector2(400f, 300f), centre);
        Assert.True(centreInside);

        Assert.False(l.WindowToGame(new Vector2(l.X + l.W, l.Y)).Inside);
        Assert.False(l.WindowToGame(new Vector2(l.X, l.Y + l.H)).Inside);
    }

    [Theory]
    [InlineData(1920, 1080, 100f, 540f)]
    [InlineData(1000, 1000, 500f, 50f)]
    public void WindowToGame_PointInABar_IsNotInside(int windowW, int windowH, float px, float py)
    {
        Assert.False(WindowLayout.Fit(windowW, windowH).WindowToGame(new Vector2(px, py)).Inside);
    }

    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(12f, 34f)]
    [InlineData(400f, 300f)]
    [InlineData(780f, 270f)]
    [InlineData(799f, 599f)]
    public void WindowToGame_At800x600_IsIdentity(float px, float py)
    {
        var (game, inside) = WindowLayout.Fit(800, 600).WindowToGame(new Vector2(px, py));

        Assert.Equal(new Vector2(px, py), game);
        Assert.True(inside);
    }

    [Theory]
    [InlineData(3072, 1690, 2)]
    [InlineData(2560, 1392, 2)]
    [InlineData(3440, 1392, 2)]
    [InlineData(3840, 2112, 3)]
    [InlineData(1366, 728, 1)]
    [InlineData(0, 0, 1)]
    public void DefaultScale_LargestWholeMultipleThatFits(int usableW, int usableH, int expected)
    {
        Assert.Equal(expected, WindowLayout.DefaultScale(usableW, usableH));
    }

    [Fact]
    public void TitleBarAllowance_Is64()
    {
        Assert.Equal(64, WindowLayout.TitleBarAllowance);
    }
}
