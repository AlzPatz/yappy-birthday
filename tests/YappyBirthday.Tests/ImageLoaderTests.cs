using System.Text.Json;
using StbImageSharp;
using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

/// <summary>
/// Yak2D 1.3.2 loads images with StbImageSharp, and ImageSharp is gone from the tree (ticket e5295fec).
/// The decode tests read real texture bytes from the build output's asset layout; no GPU is needed.
/// </summary>
public class ImageLoaderTests
{
    [Theory]
    [InlineData("target")]
    [InlineData("bubblegum_32_0")]
    [InlineData("bubblegum_96_5")]
    public void Texture_DecodesWithStbImageSharp_ToHeaderSizeAsRgba(string name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, TextureTable.PathUnderRoot(Path.Combine("assets", "textures"), name));
        Assert.True(File.Exists(path), $"missing texture in build output: {path}");
        var (width, height) = PngHeader.ReadSize(path);

        var image = ImageResult.FromMemory(File.ReadAllBytes(path), ColorComponents.RedGreenBlueAlpha);

        Assert.Equal(width, image.Width);
        Assert.Equal(height, image.Height);
        Assert.Equal(ColorComponents.RedGreenBlueAlpha, image.Comp);
        Assert.Equal(width * height * 4, image.Data.Length);
    }

    [Fact]
    public void AppProjectAssets_PinYak2D132_AndHoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot(), "src", "YappyBirthday", "obj", "project.assets.json"));

        AssertYak2DPinned(libraries);
        Assert.Contains(libraries, l => l.StartsWith("StbImageSharp/", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(libraries, IsImageSharp);
    }

    [Fact]
    public void TestProjectAssets_PinYak2D132_AndHoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot(), "tests", "YappyBirthday.Tests", "obj", "project.assets.json"));

        AssertYak2DPinned(libraries);
        Assert.DoesNotContain(libraries, IsImageSharp);
    }

    // The one place the current Yak2D pin is written for the tests; ProjectFilesTests' old-version guard reads it too.
    internal const string Yak2DVersion = "1.3.2";

    private static readonly string[] Yak2DPackages =
    [
        "Yak2D", "Yak2D.Api", "Yak2D.Core", "Yak2D.Font", "Yak2D.Graphics",
        "Yak2D.Input", "Yak2D.Internal", "Yak2D.Surface", "Yak2D.Utility",
    ];

    // Each of the nine packages resolves at exactly 1.3.2, and no Yak2D or Yak2D.* library resolves at any other version.
    private static void AssertYak2DPinned(string[] libraries)
    {
        foreach (var id in Yak2DPackages)
        {
            Assert.Contains($"{id}/{Yak2DVersion}", libraries);
        }

        var drifted = libraries.Where(l =>
        {
            var parts = l.Split('/');
            var isYak2D = parts[0].Equals("Yak2D", StringComparison.OrdinalIgnoreCase)
                || parts[0].StartsWith("Yak2D.", StringComparison.OrdinalIgnoreCase);
            return isYak2D && (parts.Length < 2 || parts[1] != Yak2DVersion);
        }).ToList();
        Assert.Empty(drifted);
    }

    // SixLabors.ImageSharp itself, or any "<x>.ImageSharp" bridge such as NeoVeldrid.ImageSharp.
    // StbImageSharp has no dot before "ImageSharp" and is the expected loader.
    private static bool IsImageSharp(string library)
    {
        var id = library.Split('/')[0];
        return id.StartsWith("SixLabors.ImageSharp", StringComparison.OrdinalIgnoreCase)
            || id.EndsWith(".ImageSharp", StringComparison.OrdinalIgnoreCase);
    }

    private static string[] ReadLibraries(string assetsPath)
    {
        Assert.True(File.Exists(assetsPath), $"missing restore output: {assetsPath}");
        using var doc = JsonDocument.Parse(File.ReadAllText(assetsPath));
        return doc.RootElement.GetProperty("libraries").EnumerateObject().Select(p => p.Name).ToArray();
    }

    private static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "YappyBirthday.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new DirectoryNotFoundException("YappyBirthday.slnx not found above " + AppContext.BaseDirectory);
    }
}
