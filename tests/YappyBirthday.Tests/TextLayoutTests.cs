using System.Numerics;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

/// <summary>
/// Text measure and glyph placement against the JS formulas (graphics.js:205-214, 2589-2796), with expected values
/// computed here from the real .fnt numbers.
/// </summary>
public class TextLayoutTests
{
    // Centres are rebuilt from corner averages, which can differ from the direct formula by a few float ulps on
    // values up to ~400; 1e-3 is far below a pixel and far above that rounding.
    private const float Tolerance = 1e-3f;

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    private static SpriteBatch NewBatch() => new(Fonts);

    private static Glyph G(string font, char c) => Fonts[font].Glyphs[c];

    private static Vector2 Centre(SpriteQuad q) => (q.Positions[0] + q.Positions[3]) / 2f;

    private static Vector2 Size(SpriteQuad q) =>
        new(q.Positions[1].X - q.Positions[0].X, q.Positions[0].Y - q.Positions[2].Y);

    private static void Near(float expected, float actual) =>
        Assert.InRange(actual, expected - Tolerance, expected + Tolerance);

    private static void Near(Vector2 expected, Vector2 actual)
    {
        Near(expected.X, actual.X);
        Near(expected.Y, actual.Y);
    }

    // World glyph centre, graphics.js:2660-2661.
    private static Vector2 WorldCentre(Glyph g, float s, float xCur, float y) =>
        new(xCur + s * g.XOffset + 0.5f * s * g.Width, y - s * g.YOffset - 0.5f * s * g.Height);

    // GUI glyph centre, graphics.js:2765-2766, then to yak2d screen space.
    private static Vector2 GuiCentre(Glyph g, float s, float xCur, float y) =>
        CoordinateHelper.GuiToScreen(xCur + s * g.XOffset + 0.5f * s * g.Width, y + s * g.YOffset + 0.5f * s * g.Height);

    [Fact]
    public void MeasureString_IsScaledSumOfXAdvance()
    {
        var expected = (float)(G("bubblegum_96", 'T').XAdvance + G("bubblegum_96", 'a').XAdvance + G("bubblegum_96", 'p').XAdvance);

        Assert.Equal(expected, NewBatch().MeasureString("Tap", "bubblegum_96", 96f));
        Near(expected * 0.5f, NewBatch().MeasureString("Tap", "bubblegum_96", 48f));
    }

    [Fact]
    public void WorldString_GlyphCentresSizesTexturesAndUvs()
    {
        var batch = NewBatch();
        batch.DrawString("Ab", "bubblegum_32", 32f, 10f, 50f, 0.3f, Justify.Left, 1f, 1f, 1f, 1f);
        var quads = batch.Flush();

        Assert.Equal(2, quads.Count);
        var a = G("bubblegum_32", 'A');
        var b = G("bubblegum_32", 'b');

        Assert.All(quads, q => Assert.Equal(SpriteSpace.World, q.Space));
        Assert.All(quads, q => Assert.Equal("bubblegum_32_0", q.Texture));
        Near(WorldCentre(a, 1f, 10f, 50f), Centre(quads[0]));
        Near(WorldCentre(b, 1f, 10f + a.XAdvance, 50f), Centre(quads[1]));
        Near(new Vector2(a.Width, a.Height), Size(quads[0]));
        Near(new Vector2(b.Width, b.Height), Size(quads[1]));
        Assert.Equal(new Vector2(a.U0, a.V0), quads[0].TexCoords[0]);
        Assert.Equal(new Vector2(a.U1, a.V1), quads[0].TexCoords[3]);
        // Same JS depth: submission order kept, later on top (smaller yak2d depth).
        Assert.True(quads[1].Depth < quads[0].Depth);
    }

    [Fact]
    public void GuiString_GlyphCentresGoDown()
    {
        var batch = NewBatch();
        batch.DrawGuiString("Ab", "bubblegum_32", 32f, 10f, 50f, 0.3f, Justify.Left, 1f, 1f, 1f, 1f);
        var quads = batch.Flush();

        var a = G("bubblegum_32", 'A');
        var b = G("bubblegum_32", 'b');
        Assert.All(quads, q => Assert.Equal(SpriteSpace.Gui, q.Space));
        Near(GuiCentre(a, 1f, 10f, 50f), Centre(quads[0]));
        Near(GuiCentre(b, 1f, 10f + a.XAdvance, 50f), Centre(quads[1]));
        Near(new Vector2(b.Width, b.Height), Size(quads[1]));
    }

    [Theory]
    [InlineData(Justify.Centre, 0.5f)]
    [InlineData(Justify.Right, 1f)]
    public void Justify_ShiftsByFractionOfWidth(Justify justify, float fraction)
    {
        var width = NewBatch().MeasureString("Ab", "bubblegum_32", 32f);
        var a = G("bubblegum_32", 'A');

        var world = NewBatch();
        world.DrawString("Ab", "bubblegum_32", 32f, 100f, 50f, 0.3f, justify, 1f, 1f, 1f, 1f);
        Near(WorldCentre(a, 1f, 100f - fraction * width, 50f), Centre(world.Flush()[0]));

        var gui = NewBatch();
        gui.DrawGuiString("Ab", "bubblegum_32", 32f, 400f, 50f, 0.3f, justify, 1f, 1f, 1f, 1f);
        Near(GuiCentre(a, 1f, 400f - fraction * width, 50f), Centre(gui.Flush()[0]));
    }

    [Fact]
    public void Scaled_Bubblegum64At128()
    {
        const float s = 128f / 64f;
        var batch = NewBatch();
        batch.DrawString("PL", "bubblegum_64", 128f, 0f, 64f, 0.3f, Justify.Centre, 1f, 1f, 1f, 1f);
        var quads = batch.Flush();

        var p = G("bubblegum_64", 'P');
        var l = G("bubblegum_64", 'L');
        var width = s * (p.XAdvance + l.XAdvance);
        Near(width, NewBatch().MeasureString("PL", "bubblegum_64", 128f));

        var x0 = -0.5f * width;
        Near(WorldCentre(p, s, x0, 64f), Centre(quads[0]));
        Near(WorldCentre(l, s, x0 + s * p.XAdvance, 64f), Centre(quads[1]));
        Near(new Vector2(s * p.Width, s * p.Height), Size(quads[0]));
        Assert.Equal($"bubblegum_64_{p.Page}", quads[0].Texture);
    }

    [Fact]
    public void Scaled_Bubblegum32At28()
    {
        const float s = 28f / 32f;
        var batch = NewBatch();
        batch.DrawGuiString("Ab", "bubblegum_32", 28f, 20f, 30f, 0.3f, Justify.Left, 1f, 1f, 1f, 1f);
        var quads = batch.Flush();

        var a = G("bubblegum_32", 'A');
        var b = G("bubblegum_32", 'b');
        Near(GuiCentre(a, s, 20f, 30f), Centre(quads[0]));
        Near(GuiCentre(b, s, 20f + s * a.XAdvance, 30f), Centre(quads[1]));
        Near(new Vector2(s * b.Width, s * b.Height), Size(quads[1]));
        Near(s * (a.XAdvance + b.XAdvance), NewBatch().MeasureString("Ab", "bubblegum_32", 28f));
    }

    [Fact]
    public void MissingGlyph_DrawsHashFromItsOwnPage_AndCountsItsAdvance()
    {
        var font = Fonts["bubblegum_96"];
        Assert.False(font.TryGetGlyph('~', out _));

        var a = G("bubblegum_96", 'A');
        var hash = G("bubblegum_96", '#');
        var b = G("bubblegum_96", 'b');

        Assert.Equal(
            (float)(a.XAdvance + hash.XAdvance + b.XAdvance),
            NewBatch().MeasureString("A~b", "bubblegum_96", 96f));

        var batch = NewBatch();
        batch.DrawGuiString("A~b", "bubblegum_96", 96f, 50f, 60f, 0.3f, Justify.Left, 1f, 1f, 1f, 1f);
        var quads = batch.Flush();

        Assert.Equal(3, quads.Count);
        Assert.Equal("bubblegum_96_5", quads[1].Texture);
        Near(GuiCentre(hash, 1f, 50f + a.XAdvance, 60f), Centre(quads[1]));
        Near(new Vector2(hash.Width, hash.Height), Size(quads[1]));
        Assert.Equal(new Vector2(hash.U0, hash.V0), quads[1].TexCoords[0]);
        Assert.Equal(new Vector2(hash.U1, hash.V1), quads[1].TexCoords[3]);
        Near(GuiCentre(b, 1f, 50f + a.XAdvance + hash.XAdvance, 60f), Centre(quads[2]));

        // Centre justify uses the same measure, so the fallback counts there too.
        var centred = NewBatch();
        centred.DrawString("~", "bubblegum_96", 96f, 0f, 0f, 0.3f, Justify.Centre, 1f, 1f, 1f, 1f);
        Near(WorldCentre(hash, 1f, -0.5f * hash.XAdvance, 0f), Centre(centred.Flush()[0]));
    }

    [Fact]
    public void UnknownFont_Throws()
    {
        Assert.Throws<ArgumentException>(() => NewBatch().MeasureString("A", "nope", 10f));
    }

    [Fact]
    public void JustifyCode_MapsScrollCodes()
    {
        Assert.Equal(Justify.Centre, JustifyCode.FromCode('C'));
        Assert.Equal(Justify.Left, JustifyCode.FromCode('L'));
        Assert.Equal(Justify.Right, JustifyCode.FromCode('R'));
        Assert.Throws<ArgumentOutOfRangeException>(() => JustifyCode.FromCode('X'));
        Assert.Equal(new[] { "Left", "Centre", "Right" }, Enum.GetNames<Justify>());
    }
}
