using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

/// <summary>The BMFont parser on the real bubblegum .fnt files in the build output (graphics.js:357-445, font.js).</summary>
public class BitmapFontTests
{
    private static string FntPath(string name) =>
        Path.Combine(AppContext.BaseDirectory, GameFonts.FntRelativePath(name).Replace('/', Path.DirectorySeparatorChar));

    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    [Theory]
    [InlineData("bubblegum_16", 98)]
    [InlineData("bubblegum_32", 98)]
    [InlineData("bubblegum_64", 98)]
    [InlineData("bubblegum_96", 99)]
    public void GlyphCounts_MatchCharsCount(string name, int count)
    {
        Assert.Equal(count, Fonts[name].Glyphs.Count);
    }

    [Theory]
    [InlineData("bubblegum_16", 1)]
    [InlineData("bubblegum_32", 1)]
    [InlineData("bubblegum_64", 3)]
    [InlineData("bubblegum_96", 6)]
    public void PageCounts_MatchGameJs(string name, int pages)
    {
        // game.js:11-14 passes 1, 1, 3, 6 pages.
        Assert.Equal(pages, Fonts[name].PageCount);
    }

    [Fact]
    public void Hash_InBubblegum96_IsOnPage5()
    {
        var hash = Fonts["bubblegum_96"].Glyphs['#'];
        Assert.Equal(35, hash.Id);
        Assert.Equal(5, hash.Page);
        Assert.Same(hash, Fonts["bubblegum_96"].Fallback);
        Assert.Equal("bubblegum_96_5", Fonts["bubblegum_96"].PageTextureName(hash.Page));
    }

    [Fact]
    public void Crlf_IsPresent_AndParses()
    {
        var text = File.ReadAllText(FntPath("bubblegum_32"));
        Assert.Contains("\r\n", text);

        var font = BitmapFont.Parse("bubblegum_32", 32f, text);
        Assert.Equal(98, font.Glyphs.Count);
        // The last token of every line ends at CR; it must not leak into the parsed values.
        Assert.Equal(0, font.Glyphs['#'].Page);
    }

    [Fact]
    public void Bubblegum32Hash_UvIsPixelsOver256()
    {
        // bubblegum_32.fnt: char id=35 x=178 y=136 width=13 height=14 xoffset=1 yoffset=2 xadvance=15 page=0
        var g = Fonts["bubblegum_32"].Glyphs[35];
        Assert.Equal(new Glyph(35, 178, 136, 13, 14, 1, 2, 15, 0), g);
        Assert.Equal(178f / 256f, g.U0);
        Assert.Equal(136f / 256f, g.V0);
        Assert.Equal(191f / 256f, g.U1);
        Assert.Equal(150f / 256f, g.V1);
    }

    [Fact]
    public void Parse_IgnoresHeaderAndKerning_AndRunsOfSpaces()
    {
        const string text =
            "info face=\"X\" size=8\r\n" +
            "common lineHeight=8 base=7 scaleW=256 scaleH=256 pages=1\r\n" +
            "page id=0 file=\"x_0.png\"\r\n" +
            "char id=99 x=1 y=1 width=1 height=1 xoffset=0 yoffset=0 xadvance=1 page=0\r\n" +
            "chars count=2\r\n" +
            "char id=35   x=2     y=3   width=4  height=5  xoffset=6  yoffset=7  xadvance=8  page=0  chnl=15\r\n" +
            "char id=65 x=10 y=11 width=12 height=13 xoffset=-1 yoffset=2 xadvance=14 page=0 chnl=15\r\n" +
            "kernings count=1\r\n" +
            "kerning first=65 second=35 amount=-3\r\n";

        var font = BitmapFont.Parse("x", 8f, text);

        // The char line before "chars count=" is ignored, as in graphics.js:438-441.
        Assert.Equal(new[] { 35, 65 }, font.Glyphs.Keys.Order());
        Assert.Equal(new Glyph(35, 2, 3, 4, 5, 6, 7, 8, 0), font.Glyphs[35]);
        Assert.Equal(new Glyph(65, 10, 11, 12, 13, -1, 2, 14, 0), font.Glyphs[65]);
        Assert.Equal(1, font.PageCount);
    }
}
