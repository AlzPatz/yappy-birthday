namespace YappyBirthday.Graphics;

/// <summary>
/// Every texture the draw layer can name, keyed by the JS loader name so scene code ports with the same strings.
/// Values are file names relative to the texture root (<see cref="YappyApp.TextureFolderRoot"/>), without ".png".
/// </summary>
public static class TextureTable
{
    public static readonly IReadOnlyDictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // game.js:17-55
        ["bg_pink_repeat"] = "bg_pink_repeat",
        ["bg_particle"] = "thrust_particle",
        ["superbrown_startface"] = "superbrown_startface",
        ["sb-introface"] = "sb-intro-faceandneck",
        ["cy-introface"] = "cy-intro-faceandneck",
        ["speechbubble"] = "speech-bubble",
        ["landscape"] = "landscape",
        ["landscape-front"] = "landscape_front",
        ["platform"] = "platform-grass",
        ["castle"] = "castle-large",
        ["sky"] = "sky",
        ["target"] = "target",
        ["sb-body"] = "sb-game-body",
        ["sb-shoulder"] = "sb-shoulder",
        ["sb-arm"] = "sb-arm-middle",
        ["sb-hand-blank"] = "sb-game-hand-right-none",
        ["sb-hand-fingers"] = "sb-game-hand-right-fingers",
        ["bow"] = "sb-game-bow",
        ["arrow"] = "game-arrow",
        ["pop"] = "pop",
        ["present_0"] = "present-blue",
        ["present_1"] = "present-green",
        ["present_2"] = "present-purple",
        ["banner"] = "banner512_333",
        ["thumb_up"] = "thumb_up",
        ["thumb_down"] = "thumb_down",
        ["button_restart"] = "button_restart",
        ["button_heart"] = "button_heart",
        ["keypad"] = "keypad",
        ["keypad_light"] = "keypad_light",
        ["code"] = "code_entry",
        ["hbyap"] = "happybirthdayyap",
        ["scroll"] = "scroll",
        ["cannon_base"] = "cannon_base",
        ["cannon_wheel"] = "cannon_wheel",
        ["cannon_eject"] = "cannon_eject",
        ["firework"] = "firework-new",
        ["star-small"] = "star-smallblank",
        ["star-large"] = "star-face",

        // Built-in 1×1 pixels (graphics.js:509-537), loaded from the legacy system pngs.
        ["whitepixel"] = "system/white_1x1",
        ["blackpixel"] = "system/black_1x1",

        // Font pages "<font>_<page>" (graphics.js:2659, 2764), linked under the texture root by the csproj.
        ["bubblegum_16_0"] = "fonts/bubblegum_16_0",
        ["bubblegum_32_0"] = "fonts/bubblegum_32_0",
        ["bubblegum_64_0"] = "fonts/bubblegum_64_0",
        ["bubblegum_64_1"] = "fonts/bubblegum_64_1",
        ["bubblegum_64_2"] = "fonts/bubblegum_64_2",
        ["bubblegum_96_0"] = "fonts/bubblegum_96_0",
        ["bubblegum_96_1"] = "fonts/bubblegum_96_1",
        ["bubblegum_96_2"] = "fonts/bubblegum_96_2",
        ["bubblegum_96_3"] = "fonts/bubblegum_96_3",
        ["bubblegum_96_4"] = "fonts/bubblegum_96_4",
        ["bubblegum_96_5"] = "fonts/bubblegum_96_5",
    };

    /// <summary>The png path of a texture relative to the output folder: "&lt;root&gt;/&lt;file&gt;.png".</summary>
    public static string PathUnderRoot(string textureRoot, string name) => textureRoot + "/" + Files[name] + ".png";
}

/// <summary>How a texture is sampled: filter, mipmaps and wrap, chosen per image by <see cref="ForSize"/>.</summary>
public readonly record struct TextureSampling(bool Linear, bool MipMaps, bool Wrap)
{
    // The legacy isPowerOfTwo string switch (graphics.js:560-607); 1 is not in it.
    private static readonly HashSet<int> LegacyPowersOfTwo = [2, 4, 8, 16, 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192];

    /// <summary>
    /// The single sampler rule, from <c>graphics.js:490-504</c> (<c>initTextures</c>) with <c>isPowerOfTwo</c>
    /// (<c>:560-607</c>): both dimensions a power of two (2..8192) → Linear + mipmaps + Wrap (repeat); otherwise
    /// Point (nearest), no mipmaps, no wrap (clamp).
    /// </summary>
    public static TextureSampling ForSize(int width, int height) =>
        LegacyPowersOfTwo.Contains(width) && LegacyPowersOfTwo.Contains(height)
            ? new TextureSampling(Linear: true, MipMaps: true, Wrap: true)
            : new TextureSampling(Linear: false, MipMaps: false, Wrap: false);
}
