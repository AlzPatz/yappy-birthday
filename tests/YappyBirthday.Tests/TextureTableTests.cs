using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

/// <summary>The texture table (game.js:17-55, graphics.js:509-537, font pages) and the single sampler rule.</summary>
public class TextureTableTests
{
    // The 39 loader names of game.js:17-55, in file order.
    private static readonly string[] GameJsNames =
    [
        "bg_pink_repeat", "bg_particle", "superbrown_startface", "sb-introface", "cy-introface", "speechbubble",
        "landscape", "landscape-front", "platform", "castle", "sky", "target", "sb-body", "sb-shoulder", "sb-arm",
        "sb-hand-blank", "sb-hand-fingers", "bow", "arrow", "pop", "present_0", "present_1", "present_2", "banner",
        "thumb_up", "thumb_down", "button_restart", "button_heart", "keypad", "keypad_light", "code", "hbyap",
        "scroll", "cannon_base", "cannon_wheel", "cannon_eject", "firework", "star-small", "star-large",
    ];

    private static readonly string[] PageNames =
    [
        "bubblegum_16_0", "bubblegum_32_0", "bubblegum_64_0", "bubblegum_64_1", "bubblegum_64_2",
        "bubblegum_96_0", "bubblegum_96_1", "bubblegum_96_2", "bubblegum_96_3", "bubblegum_96_4", "bubblegum_96_5",
    ];

    [Fact]
    public void Files_HoldsGameNamesBuiltInsAndFontPages()
    {
        Assert.Equal(39, GameJsNames.Length);
        var expected = GameJsNames.Concat(new[] { "whitepixel", "blackpixel" }).Concat(PageNames).Order().ToArray();

        Assert.Equal(52, TextureTable.Files.Count);
        Assert.Equal(expected, TextureTable.Files.Keys.Order().ToArray());
    }

    [Fact]
    public void Files_MapsRenamedLoaderNames()
    {
        Assert.Equal("thrust_particle", TextureTable.Files["bg_particle"]);
        Assert.Equal("speech-bubble", TextureTable.Files["speechbubble"]);
        Assert.Equal("sb-arm-middle", TextureTable.Files["sb-arm"]);
        Assert.Equal("present-blue", TextureTable.Files["present_0"]);
        Assert.Equal("happybirthdayyap", TextureTable.Files["hbyap"]);
        Assert.Equal("star-face", TextureTable.Files["star-large"]);
        Assert.Equal("system/white_1x1", TextureTable.Files["whitepixel"]);
        Assert.Equal("system/black_1x1", TextureTable.Files["blackpixel"]);
        Assert.Equal("fonts/bubblegum_96_5", TextureTable.Files["bubblegum_96_5"]);
        Assert.Equal("assets/textures/speech-bubble.png", TextureTable.PathUnderRoot("assets/textures", "speechbubble"));
    }

    [Fact]
    public void FontPageNames_MatchTheFntPageLines()
    {
        var fonts = GameFonts.Load(AppContext.BaseDirectory);
        Assert.Equal(PageNames.Order().ToArray(), GameFonts.PageTextureNames(fonts).Order().ToArray());
    }

    [Fact]
    public void ForSize_PowerOfTwo_IsLinearMipmappedWrapped()
    {
        Assert.Equal(new TextureSampling(true, true, true), TextureSampling.ForSize(256, 256));
        Assert.Equal(new TextureSampling(true, true, true), TextureSampling.ForSize(2, 8192));
    }

    [Theory]
    [InlineData(300, 200)]
    [InlineData(1, 1)]
    [InlineData(256, 300)]
    [InlineData(16384, 16384)]
    public void ForSize_Other_IsPointUnmippedClamped(int width, int height)
    {
        // The legacy isPowerOfTwo (graphics.js:560-607) has no 1 and stops at 8192.
        Assert.Equal(new TextureSampling(false, false, false), TextureSampling.ForSize(width, height));
    }

    [Fact]
    public void PngHeader_ReadsFontPageSize()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "assets", "textures", "fonts", "bubblegum_32_0.png");
        Assert.Equal((256, 256), PngHeader.ReadSize(path));
    }
}
