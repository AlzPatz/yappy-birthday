using System.Text.Json;
using StbImageSharp;
using YappyBirthday.Graphics;

namespace YappyBirthday.Tests;

/// <summary>
/// Yak2D 1.2.0 loads images with StbImageSharp, and ImageSharp is gone from the tree (ticket e5295fec).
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
    public void AppProjectAssets_PinYak2D120_AndHoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot(), "src", "YappyBirthday", "obj", "project.assets.json"));

        Assert.Contains("Yak2D/1.2.0", libraries);
        Assert.DoesNotContain(libraries, l => l.StartsWith("Yak2D/", StringComparison.OrdinalIgnoreCase) && l != "Yak2D/1.2.0");
        Assert.Contains(libraries, l => l.StartsWith("StbImageSharp/", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(libraries, IsImageSharp);
    }

    [Fact]
    public void TestProjectAssets_HoldNoImageSharp()
    {
        var libraries = ReadLibraries(Path.Combine(RepoRoot(), "tests", "YappyBirthday.Tests", "obj", "project.assets.json"));

        Assert.Contains("Yak2D/1.2.0", libraries);
        Assert.DoesNotContain(libraries, IsImageSharp);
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
