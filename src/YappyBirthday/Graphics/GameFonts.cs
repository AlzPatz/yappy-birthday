namespace YappyBirthday.Graphics;

/// <summary>The game's four BMFont sizes (<c>game.js:11-14</c>) and where their .fnt files are in the build output.</summary>
public static class GameFonts
{
    /// <summary>Font name and generated size, as <c>game.js:11-14</c> loads them.</summary>
    public static readonly IReadOnlyList<(string Name, float Size)> All =
    [
        ("bubblegum_16", 16f),
        ("bubblegum_32", 32f),
        ("bubblegum_64", 64f),
        ("bubblegum_96", 96f),
    ];

    /// <summary>The .fnt path under the output folder (the csproj links assets/fonts/** to assets/fonts/bubblegum/).</summary>
    public static string FntRelativePath(string name) => "assets/fonts/bubblegum/" + name + ".fnt";

    /// <summary>Loads every font in <see cref="All"/> from <paramref name="baseDirectory"/>, keyed by name.</summary>
    public static IReadOnlyDictionary<string, BitmapFont> Load(string baseDirectory)
    {
        var fonts = new Dictionary<string, BitmapFont>(StringComparer.Ordinal);
        foreach (var (name, size) in All)
        {
            var path = Path.Combine(baseDirectory, FntRelativePath(name).Replace('/', Path.DirectorySeparatorChar));
            fonts[name] = BitmapFont.Load(name, size, path);
        }

        return fonts;
    }

    /// <summary>Every page texture name, "&lt;font&gt;_0" .. "&lt;font&gt;_(pages-1)" (<c>graphics.js:2659, 2764</c>).</summary>
    public static IEnumerable<string> PageTextureNames(IReadOnlyDictionary<string, BitmapFont> fonts) =>
        fonts.Values.SelectMany(f => Enumerable.Range(0, f.PageCount).Select(f.PageTextureName));
}
