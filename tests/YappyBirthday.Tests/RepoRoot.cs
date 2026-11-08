namespace YappyBirthday.Tests;

/// <summary>The repo root: the folder holding YappyBirthday.slnx above the test binaries (as AssetPathTests finds it).</summary>
internal static class RepoRoot
{
    public static string Find()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "YappyBirthday.slnx")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        return root!.FullName;
    }
}
