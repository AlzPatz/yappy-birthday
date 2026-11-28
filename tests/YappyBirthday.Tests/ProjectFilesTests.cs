using System.Text.RegularExpressions;

namespace YappyBirthday.Tests;

/// <summary>Repo-level rules (P6b): no RuntimeIdentifier, exact package versions, README contents, ignored dist/.</summary>
public class ProjectFilesTests
{
    private static readonly Regex PackageVersion =
        new("<PackageReference\\b[^>]*\\bVersion=\"([^\"]*)\"", RegexOptions.Compiled);

    private static readonly Regex PlainVersion = new("^[0-9]+\\.[0-9]+\\.[0-9]+$", RegexOptions.Compiled);

    private static readonly Regex YappyConstant = new("\"(YAPPY_[A-Z0-9_]+)\"", RegexOptions.Compiled);

    /// <summary>Files under <paramref name="folder"/> matching <paramref name="pattern"/>, skipping bin/ and obj/.</summary>
    private static IEnumerable<string> SourceFiles(string folder, string pattern) =>
        Directory.GetFiles(folder, pattern, SearchOption.AllDirectories)
            .Where(f =>
            {
                var parts = Path.GetRelativePath(folder, f).Split(Path.DirectorySeparatorChar);
                return !parts.Contains("bin") && !parts.Contains("obj");
            });

    private static List<string> AllProjects()
    {
        var root = RepoRoot.Find();
        return new[] { "src", "tools", "tests" }
            .SelectMany(d => SourceFiles(Path.Combine(root, d), "*.csproj"))
            .ToList();
    }

    [Fact]
    public void Projects_SetNoRuntimeIdentifier_AndPinExactVersions()
    {
        var projects = AllProjects();
        Assert.NotEmpty(projects);

        var versions = 0;
        foreach (var project in projects)
        {
            var text = File.ReadAllText(project);
            foreach (var forbidden in new[] { "<RuntimeIdentifier", "<RuntimeIdentifiers", "<SelfContained" })
            {
                Assert.False(text.Contains(forbidden, StringComparison.Ordinal), $"{project} contains {forbidden}");
            }

            foreach (Match m in PackageVersion.Matches(text))
            {
                versions++;
                Assert.True(PlainVersion.IsMatch(m.Groups[1].Value), $"{project}: version '{m.Groups[1].Value}'");
            }
        }

        Assert.True(versions > 0, "no PackageReference versions found");
    }

    [Fact]
    public void AppProject_PinsYak2D132()
    {
        // 1.2.2 (yak2d d581520) puts SwapBuffers, WaitForIdle and ResizeMainWindow under one lock, so a drag-resize
        // no longer recreates the swapchain on two threads at once (7b00c4ce).
        // 1.2.4 fixes a hang on about 30% of window closes: SDL_QUIT on its own now shuts the app down (d773a426).
        // 1.2.5 runs post-render work on the main thread, so a drag-resize can't leave the draw gate closed.
        // 1.3.0 is the current line; its GL row-mirror change doesn't touch yappy (Vulkan, no raw-pixel textures).
        // 1.3.1: no API change; a surface created and destroyed in one Update can't be freed before its clear runs.
        // 1.3.2: no API change; the per-frame GPU wait 1.3.1 added now runs only on frames that destroyed something.
        var text = File.ReadAllText(Path.Combine(RepoRoot.Find(), "src", "YappyBirthday", "YappyBirthday.csproj"));
        Assert.Contains("<PackageReference Include=\"Yak2D\" Version=\"1.3.2\" />", text);
    }

    [Fact]
    public void SourcesTestsAndReadme_NameNoOlderYak2D()
    {
        // Any Yak2D version other than the current pin (ImageLoaderTests.Yak2DVersion), named in prose, as an assets
        // key or as a PackageReference Version. The history comments above name the old version before "yak2d" in
        // lower case, or with no upper-case name on the line, so they do not match.
        var current = ImageLoaderTests.Yak2DVersion;
        var named = new Regex("Yak2D[^\\r\\n]{0,40}?\\b(\\d+\\.\\d+\\.\\d+)\\b");
        bool NamesOther(string text) => named.Matches(text).Any(m => m.Groups[1].Value != current);

        // The guard itself catches the previous pin as a PackageReference line and as an assets key, and passes the
        // current pin and a history comment; the old version is built at run time so this source does not spell it out.
        var lastOld = string.Join('.', 1, 3, 1);
        Assert.True(NamesOther($"<PackageReference Include=\"Yak2D\" Version=\"{lastOld}\" />"));
        Assert.True(NamesOther($"Yak2D.Api/{lastOld}"));
        Assert.False(NamesOther($"<PackageReference Include=\"Yak2D\" Version=\"{current}\" />"));
        Assert.False(NamesOther($"Yak2D.Api/{current}"));
        Assert.False(NamesOther($"// {lastOld} (yak2d d581520) fixes a hang."));

        var root = RepoRoot.Find();
        var files = new[] { "src", "tests" }
            .SelectMany(d => SourceFiles(Path.Combine(root, d), "*"))
            .Append(Path.Combine(root, "README.md"))
            .ToList();

        var hits = files.Where(f => NamesOther(File.ReadAllText(f))).ToList();
        Assert.Empty(hits);
    }

    [Fact]
    public void Readme_HoldsRunCommand()
    {
        var readme = File.ReadAllText(Path.Combine(RepoRoot.Find(), "README.md"));
        Assert.Contains("dotnet run --project src/YappyBirthday", readme);
    }

    [Fact]
    public void DevelopingDoc_HoldsCommandsAndEveryYappySwitch()
    {
        var root = RepoRoot.Find();
        var readme = File.ReadAllText(Path.Combine(root, "docs", "DEVELOPING.md"));

        foreach (var required in new[]
                 {
                     "dotnet test YappyBirthday.slnx -p:NuGetAudit=false",
                     "dotnet run --project src/YappyBirthday",
                     "bash packaging/publish.sh",
                     "install-desktop.sh",
                     "dotnet-sdk-10.0",
                     "dotnet-runtime-10.0",
                 })
        {
            Assert.True(readme.Contains(required, StringComparison.Ordinal), $"docs/DEVELOPING.md lacks '{required}'");
        }

        var switches = SourceFiles(Path.Combine(root, "src"), "*.cs")
            .SelectMany(f => YappyConstant.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
            .Distinct()
            .ToList();
        Assert.NotEmpty(switches);

        var missing = switches.Where(s => !readme.Contains(s, StringComparison.Ordinal)).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void Gitignore_HoldsDist()
    {
        var lines = File.ReadAllLines(Path.Combine(RepoRoot.Find(), ".gitignore")).Select(l => l.Trim());
        Assert.Contains("dist/", lines);
    }
}
