using System.Text.RegularExpressions;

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
