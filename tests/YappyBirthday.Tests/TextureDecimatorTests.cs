using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

public class TextureDecimatorTests
{
    private const float Tol = 1e-4f;

    // sceneStart.js:25-51 with the camera at (0,0).
    private static TextureDecimator Make(int seed) => new(
        "superbrown_startface", 0f, 0f, 800f, 600f, 0f, 0.2f, 30, 22,
        1f, 1f, 1f, 1f, 6, 1, 1, 700f, new Random(seed));

    private static void Near(float expected, float actual, float tol = Tol) =>
        Assert.True(MathF.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    [Fact]
    public void Grid_Has660Fragments_OfTheRightSize()
    {
        var d = Make(1);

        Assert.Equal(660, d.Fragments.Count);
        Assert.Equal(800f / 30, d.FragW);
        Assert.Equal(600f / 22, d.FragH);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(29)]
    [InlineData(630)]
    [InlineData(659)]
    [InlineData(11 * 30 + 15)]
    public void Fragment_MatchesGenerateFragments(int i)
    {
        var d = Make(1);
        var x = i % 30;
        var y = i / 30;
        var fw = 800f / 30;
        var fh = 600f / 22;
        var f = d.Fragments[i];

        Assert.Equal(x, f.IndexX);
        Assert.Equal(y, f.IndexY);
        Near(-400f + (x + 0.5f) * fw, f.InitX);
        Near(300f - (y + 0.5f) * fh, f.InitY);
        Near(fw, f.W);
        Near(fh, f.H);
        Near(x / 30f, f.U0);
        Near(y / 22f, f.V0);
        Near((x + 1) / 30f, f.U1);
        Near((y + 1) / 22f, f.V1);
        Near(0.2f + i * 0.0001f, f.Depth);
        Assert.Equal(0f, f.AngleDeg);
    }

    [Fact]
    public void Grid_CornersAndLastDepth()
    {
        var d = Make(1);

        Near(0.2659f, d.Fragments[659].Depth);
        // Fragment 345 (col 15, row 11) sits just right of and below the centre.
        Near(0.5f * (800f / 30f), d.Fragments[345].InitX);
        Near(-0.5f * (600f / 22f), d.Fragments[345].InitY);
    }

    [Fact]
    public void Depths_StrictlyIncrease()
    {
        var d = Make(1);
        for (var i = 1; i < d.Fragments.Count; i++)
        {
            Assert.True(d.Fragments[i].Depth > d.Fragments[i - 1].Depth, $"depth {i}");
        }
    }

    [Fact]
    public void Directions_AreUnit_AndSeedDeterministic()
    {
        var a = Make(7);
        var b = Make(7);
        var c = Make(8);

        Assert.Equal(660, a.DirX.Count);
        for (var i = 0; i < 660; i++)
        {
            var len = MathF.Sqrt(a.DirX[i] * a.DirX[i] + a.DirY[i] * a.DirY[i]);
            Near(1f, len, 1e-5f);
        }

        Assert.Equal(a.DirX, b.DirX);
        Assert.Equal(a.DirY, b.DirY);
        Assert.NotEqual(a.DirX, c.DirX);
    }

    [Fact]
    public void Directions_AreSquareThenNormalise()
    {
        // generateRandomDirections (:461-467): rx, ry = −1 + 2·random, then divided by their length.
        var d = Make(3);
        var r = new Random(3);
        for (var i = 0; i < 660; i++)
        {
            var rx = (float)(-1.0 + 2.0 * r.NextDouble());
            var ry = (float)(-1.0 + 2.0 * r.NextDouble());
            var len = MathF.Sqrt(rx * rx + ry * ry);
            Assert.Equal(rx / len, d.DirX[i]);
            Assert.Equal(ry / len, d.DirY[i]);
        }
    }

    [Fact]
    public void DrawAnimation_AtZero_EverythingAtStart()
    {
        var d = Make(1);
        var draw = new StepDrawList();

        d.DrawAnimation(0f, draw);

        Assert.Equal(660, draw.Requests.Count);
        for (var i = 0; i < 660; i++)
        {
            var r = Assert.IsType<SpriteRequest>(draw.Requests[i]);
            var f = d.Fragments[i];
            Assert.False(r.Gui);
            Assert.Equal("superbrown_startface", r.Tex);
            Assert.Equal(f.InitX, r.X);
            Assert.Equal(f.InitY, r.Y);
            Assert.Equal(1f, r.A);
            Assert.Equal(1f, r.R);
            Assert.Equal(0f, r.RotDeg);
            Assert.Equal(f.Depth, r.Depth);
            Assert.Equal((f.U0, f.V0, f.U1, f.V1), (r.U0, r.V0, r.U1, r.V1));
        }
    }

    [Fact]
    public void DrawAnimation_AtOne_AllGoneAndMoved()
    {
        var d = Make(1);
        var draw = new StepDrawList();

        d.DrawAnimation(1f, draw);

        Assert.Equal(660, draw.Requests.Count);
        for (var i = 0; i < 660; i++)
        {
            var r = Assert.IsType<SpriteRequest>(draw.Requests[i]);
            var f = d.Fragments[i];
            Assert.Equal(0f, r.A);
            Near(f.InitX + d.DirX[i] * 700f, r.X, 1e-3f);
            Near(f.InitY + d.DirY[i] * 700f, r.Y, 1e-3f);
            Assert.Equal(360f, r.RotDeg);
        }

        // P2 drops a = 0: the replay produces no quads.
        var batch = new SpriteBatch(new Dictionary<string, BitmapFont>());
        draw.ReplayInto(batch);
        Assert.Empty(batch.Flush());
    }

    [Fact]
    public void DrawAnimation_ClampsOutOfRange()
    {
        var d = Make(1);
        var low = new StepDrawList();
        var high = new StepDrawList();

        d.DrawAnimation(-0.5f, low);
        Assert.All(low.Requests, r => Assert.Equal(1f, ((SpriteRequest)r).A));
        d.DrawAnimation(2f, high);
        Assert.All(high.Requests, r => Assert.Equal(0f, ((SpriteRequest)r).A));
    }

    [Fact]
    public void Stagger_InBetween_MatchesSphericalOutOverlap_CentreAhead()
    {
        // Start step 210: frac_section 0.3933, f² ≈ 0.1547.
        const float f = 0.3933f;
        var d = Make(1);
        var scaled = TextureDecimator.Scale(f);
        Near(f * f, scaled, 1e-7f);

        var dC = MathF.Sqrt(0.25f * 30 * 30 + 0.25f * 22 * 22);
        Near(MathF.Sqrt(346f), dC, 1e-5f);
        var eX = 6 * (15f / dC);
        var eY = 6 * (11f / dC);
        var dCO = dC + MathF.Sqrt(eX * eX + eY * eY);
        var half = 0.5f / dCO;
        var divisor = 1f / dCO + 6;

        float Expected(int row, int col)
        {
            var dr = row + 0.5f - 11f;
            var dc = col + 0.5f - 15f;
            var dis = MathF.Sqrt(dr * dr + dc * dc);
            var point = scaled * dCO;
            if (point < dis - half) return 0f;
            if (point >= dis + half + 6) return 1f;
            return (point - (dis - half)) / divisor;
        }

        var centre = d.Stagger(scaled, 345);
        var corner = d.Stagger(scaled, 0);
        Near(Expected(11, 15), centre, 1e-5f);
        Near(Expected(0, 0), corner, 1e-5f);
        Assert.True(centre > corner, $"centre {centre} corner {corner}");
        Assert.True(centre > 0f && centre < 1f, $"centre {centre} should be mid-flight");

        // Opacity is quadratic: 1 − t².
        Near(1f - centre * centre, TextureDecimator.Opacity(centre), 1e-7f);
    }
}
