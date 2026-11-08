using System.Text.RegularExpressions;
using YappyBirthday.Audio;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// Reproduces yak2d 1.1.0's file-asset path rules on the real build output (no window or GPU), using the folder
/// and asset names YappyApp passes to yak2d. Paths are resolved under AppContext.BaseDirectory, which Program.cs
/// makes the current directory before yak2d starts.
/// </summary>
public class AssetPathTests
{
    private static readonly Regex PageFile = new("^page\\b.*\\bfile=\"([^\"]+)\"", RegexOptions.Compiled);

    private static string UnderBase(string relative) =>
        Path.Combine(AppContext.BaseDirectory, relative.Replace('/', Path.DirectorySeparatorChar));

    [Fact]
    public void TargetTexture_ExistsUnderTextureRoot()
    {
        // GpuSurfaceManager: Path.Combine(TextureFolderRootName, name + ".png").
        var path = UnderBase(Path.Combine(YappyApp.TextureFolderRoot, YappyApp.TargetTextureName + ".png"));

        Assert.True(File.Exists(path), $"missing texture {path}");
    }

    [Fact]
    public void EveryTableTexture_ExistsUnderTextureRoot()
    {
        // Yak2DSpriteRenderer loads each entry as Path.Combine(TextureFolderRootName, file + ".png"); font pages come
        // from the csproj's extra assets/textures/fonts/ link, white/black pixels from assets/textures/system/.
        var missing = TextureTable.Files.Keys
            .Select(name => UnderBase(TextureTable.PathUnderRoot(YappyApp.TextureFolderRoot, name)))
            .Where(path => !File.Exists(path))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void EverySoundFile_ExistsUnderOutput()
    {
        // SoundTable.LoadAll loads Path.Combine(AppContext.BaseDirectory, "assets/audio/<file>").
        var missing = SoundTable.Entries
            .Select(e => UnderBase(SoundTable.PathUnderOutput(e.File)))
            .Where(path => !File.Exists(path))
            .ToList();

        Assert.Empty(missing);
    }

    [Fact]
    public void EveryGameFont_FntExistsUnderOutput()
    {
        foreach (var (name, _) in GameFonts.All)
        {
            var path = UnderBase(GameFonts.FntRelativePath(name));
            Assert.True(File.Exists(path), $"missing font {path}");
        }
    }

    [Fact]
    public void SecretMessage_PathAndCsprojLink()
    {
        // The single path definition: <AppContext.BaseDirectory>/assets/message/message.enc.
        Assert.Equal(
            Path.Combine(AppContext.BaseDirectory, "assets", "message", "message.enc"),
            FileCodeChecker.DefaultPath);
        Assert.Equal(UnderBase("assets/message/message.enc"), FileCodeChecker.DefaultPath);

        // The repo root is the folder holding YappyBirthday.slnx above the test binaries.
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "YappyBirthday.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var csproj = File.ReadAllText(Path.Combine(root!.FullName, "src", "YappyBirthday", "YappyBirthday.csproj"));
        Assert.Contains("Include=\"Secret\\*.enc\"", csproj);
        Assert.Contains("Link=\"assets\\message\\%(Filename)%(Extension)\"", csproj);

        // When the operator has added the file, the build copies it to the game's path.
        if (File.Exists(Path.Combine(root.FullName, "src", "YappyBirthday", "Secret", "message.enc")))
        {
            Assert.True(File.Exists(FileCodeChecker.DefaultPath), $"missing {FileCodeChecker.DefaultPath}");
        }
    }

    [Fact]
    public void FontPages_ExistUnderYak2dBaseFolder()
    {
        // FontManager.cs:83-92 for File fonts: "<FontFolder>/<name>", dots turned into '/', base folder is
        // everything before the last '/'.
        var fontPath = (YappyApp.FontFolder + "/" + YappyApp.FontName).Replace(".", "/");
        var baseFolder = fontPath.Substring(0, fontPath.LastIndexOf('/'));

        // FontLoader: .fnt files under FontFolder whose path contains the font path.
        var fontRoot = UnderBase(YappyApp.FontFolder);
        Assert.True(Directory.Exists(fontRoot), $"missing font folder {fontRoot}");
        var fntFiles = Directory
            .GetFiles(fontRoot, "*.fnt", SearchOption.AllDirectories)
            .Where(f => (YappyApp.FontFolder + "/" + Path.GetRelativePath(fontRoot, f).Replace('\\', '/'))
                .Contains(fontPath))
            .ToList();
        Assert.NotEmpty(fntFiles);

        foreach (var fnt in fntFiles)
        {
            var pages = File.ReadLines(fnt)
                .Select(line => PageFile.Match(line.Trim()))
                .Where(m => m.Success)
                .Select(m => m.Groups[1].Value)
                .ToList();
            Assert.NotEmpty(pages);

            foreach (var page in pages)
            {
                // TryToLoadSubFontDescription: each page is loaded as "<base folder>/<file>".
                var pagePath = UnderBase(baseFolder + "/" + page);
                Assert.True(File.Exists(pagePath), $"{Path.GetFileName(fnt)}: missing page {pagePath}");
            }
        }
    }
}
