using System.Text;
using YappyBirthday.Secret;

namespace YappyBirthday.Tests;

/// <summary>
/// tools/EncryptMessage through <c>Program.Run</c> with in-memory streams and a temp folder. The code and message are
/// made up; every output is checked to contain neither.
/// </summary>
public sealed class EncryptMessageToolTests : IDisposable
{
    private const string Code = "4071";
    private const string Message = "LFirst line-CMiddle-RRight edge-L-CThe End";

    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("yappy-encrypt-");

    public void Dispose() => _dir.Delete(true);

    private string PathIn(string name) => Path.Combine(_dir.FullName, name);

    private static (int Exit, string Out, string Err) Run(string stdin, params string[] args)
    {
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exit = global::EncryptMessage.Program.Run(args, new StringReader(stdin), stdout, stderr);
        return (exit, stdout.ToString(), stderr.ToString());
    }

    /// <summary>
    /// Neither output holds the message or the code. The temp folder's name is random, so it is cut out of the text
    /// first (it could hold the digits by chance).
    /// </summary>
    private void AssertQuiet((int Exit, string Out, string Err) r, string message = Message, string code = Code)
    {
        foreach (var text in new[] { r.Out, r.Err })
        {
            var cut = text.Replace(_dir.FullName, "<dir>", StringComparison.Ordinal);
            Assert.DoesNotContain(message, cut);
            Assert.DoesNotContain(code, cut);
        }
    }

    private static string OpenFile(string path, string code = Code) =>
        Assert.IsType<SecretMessageFile.Opened>(SecretMessageFile.Open(File.ReadAllBytes(path), code)).Message;

    private string[] FilesInDir() => Directory.GetFiles(_dir.FullName).Select(f => Path.GetFileName(f)).ToArray();

    [Fact]
    public void UsageText_HoldsNoValues_AndMentionsHistory()
    {
        var usage = global::EncryptMessage.Program.Usage;
        Assert.Contains(
            "dotnet run --project tools/EncryptMessage -- --message-file <path|-> --code-file <path|-> --out <path> [--force]",
            usage);
        Assert.Contains("--message <text>", usage);
        Assert.Contains("--code <digits>", usage);
        Assert.Contains("shell history", usage);
        Assert.DoesNotContain(Message, usage);
        Assert.DoesNotContain(Code, usage);
    }

    [Fact]
    public void MessageAndCodeArgs_WriteOpenableFile()
    {
        var outPath = PathIn("message.enc");
        var r = Run("", "--message", Message, "--code", Code, "--out", outPath);

        Assert.Equal(0, r.Exit);
        Assert.Equal(Message, OpenFile(outPath));
        Assert.Equal(57 + Encoding.UTF8.GetByteCount(Message), new FileInfo(outPath).Length);
        Assert.Equal(
            $"wrote {outPath}: {57 + Encoding.UTF8.GetByteCount(Message)} bytes, 5 scroll pieces, round trip verified" +
            Environment.NewLine,
            r.Out);
        Assert.Equal("", r.Err);
        AssertQuiet(r);

        // No temp file left beside --out.
        Assert.Equal(new[] { "message.enc" }, FilesInDir());
    }

    [Fact]
    public void MessageFile_CodeFromStdin_DropsTrailingNewlineAndBom()
    {
        var messagePath = PathIn("message.txt");
        File.WriteAllText(messagePath, Message + "\n", new UTF8Encoding(true));
        var outPath = PathIn("out.enc");

        var r = Run(Code + "\n", "--message-file", messagePath, "--code-file", "-", "--out", outPath);

        Assert.Equal(0, r.Exit);
        Assert.Equal(Message, OpenFile(outPath));
        AssertQuiet(r);
    }

    [Fact]
    public void MessageFromStdin_CrLfDropped_CodeFileTrimmed()
    {
        var codePath = PathIn("code.txt");
        File.WriteAllText(codePath, "  " + Code + "\r\n", new UTF8Encoding(false));
        var outPath = PathIn("out.enc");

        var r = Run(Message + "\r\n", "--message-file", "-", "--code-file", codePath, "--out", outPath);

        Assert.Equal(0, r.Exit);
        Assert.Equal(Message, OpenFile(outPath));
        AssertQuiet(r);
    }

    [Fact]
    public void Warnings_NoDash_OrFirstCharNotLcr_StillExit0()
    {
        var outPath = PathIn("a.enc");
        var r = Run("", "--message", "Xonly final", "--code", Code, "--out", outPath);
        Assert.Equal(0, r.Exit);
        Assert.Equal("Xonly final", OpenFile(outPath));
        Assert.Contains("no '-'", r.Err);
        Assert.Contains("first character", r.Err);
        Assert.Contains("1 scroll pieces", r.Out);
        AssertQuiet(r, "Xonly final");
    }

    public static TheoryData<string, string, string[]> Failures => new()
    {
        { "non-digit code", "", ["--message", Message, "--code", "40a1"] },
        { "code with inner space", "", ["--message", Message, "--code", "40 71"] },
        { "empty code", "", ["--message", Message, "--code", "  "] },
        { "empty message", "", ["--message", "", "--code", Code] },
        { "only a newline", "", ["--message", "\n", "--code", Code] },
        { "two-line message", "", ["--message", "LFirst line\nCThe End", "--code", Code] },
        { "carriage return inside", "", ["--message", "LFirst line\rCThe End", "--code", Code] },
        { "two-line stdin message", "LFirst line\nCThe End\n", ["--message-file", "-", "--code", Code] },
        { "missing code", "", ["--message", Message] },
        { "missing message", "", ["--code", Code] },
        { "two message sources", "", ["--message", Message, "--message-file", "x.txt", "--code", Code] },
        { "duplicate code", "", ["--message", Message, "--code", Code, "--code", Code] },
        { "both from stdin", Message, ["--message-file", "-", "--code-file", "-"] },
        { "missing value", "", ["--message", Message, "--code"] },
        { "unknown option", "", ["--message", Message, "--code", Code, Message] },
        { "missing message file", "", ["--message-file", "does-not-exist.txt", "--code", Code] },
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void Failures_Exit2_NoFile_Quiet(string why, string stdin, string[] args)
    {
        var outPath = PathIn("message.enc");
        // --out first, so "missing value" really ends on an option with no value.
        var withOut = new[] { "--out", outPath }.Concat(args).ToArray();
        for (var i = 0; i < withOut.Length; i++)
        {
            if (withOut[i] == "x.txt" || withOut[i] == "does-not-exist.txt")
            {
                withOut[i] = PathIn(withOut[i]);
            }
        }

        var r = Run(stdin, withOut);

        Assert.True(r.Exit == 2, $"{why}: exit {r.Exit}");
        Assert.Empty(FilesInDir());
        Assert.Equal("", r.Out);
        Assert.NotEqual("", r.Err);
        AssertQuiet(r);
        Assert.DoesNotContain("40a1", r.Err);
        Assert.DoesNotContain("LFirst line", r.Err);
        Assert.DoesNotContain("CThe End", r.Err);
    }

    [Fact]
    public void MissingOut_Exit2_Quiet()
    {
        var r = Run("", "--message", Message, "--code", Code);
        Assert.Equal(2, r.Exit);
        Assert.Empty(FilesInDir());
        AssertQuiet(r);

        r = Run("");
        Assert.Equal(2, r.Exit);
        Assert.Contains("--message-file <path|->", r.Err);
        AssertQuiet(r);
    }

    [Fact]
    public void ExistingOut_WithoutForce_Exit1_Untouched_ForceOverwrites()
    {
        var outPath = PathIn("message.enc");
        var old = new byte[] { 1, 2, 3, 4, 5 };
        File.WriteAllBytes(outPath, old);

        var r = Run("", "--message", Message, "--code", Code, "--out", outPath);
        Assert.Equal(1, r.Exit);
        Assert.Equal(old, File.ReadAllBytes(outPath));
        Assert.Equal(new[] { "message.enc" }, FilesInDir());
        AssertQuiet(r);

        r = Run("", "--message", Message, "--code", Code, "--out", outPath, "--force");
        Assert.Equal(0, r.Exit);
        Assert.Equal(Message, OpenFile(outPath));
        Assert.Equal(new[] { "message.enc" }, FilesInDir());
        AssertQuiet(r);
    }

    [Fact]
    public void RoundTripFails_WithForce_ExistingOutUntouched_NoTmpLeft()
    {
        var outPath = PathIn("message.enc");
        var old = new byte[] { 1, 2, 3, 4, 5 };
        File.WriteAllBytes(outPath, old);

        string? readPath = null;
        var stdout = new StringWriter();
        var stderr = new StringWriter();
        var exit = global::EncryptMessage.Program.Run(
            ["--message", Message, "--code", Code, "--out", outPath, "--force"],
            new StringReader(""), stdout, stderr,
            path =>
            {
                // Corrupt the read-back so the round trip check fails.
                readPath = path;
                var bytes = File.ReadAllBytes(path);
                bytes[^1] ^= 0xFF;
                return bytes;
            });
        var r = (Exit: exit, Out: stdout.ToString(), Err: stderr.ToString());

        Assert.Equal(2, r.Exit);
        Assert.Contains("round trip check failed", r.Err);
        Assert.Equal("", r.Out);
        // The check read the tmp file beside --out, not --out.
        Assert.NotNull(readPath);
        Assert.NotEqual(outPath, readPath);
        Assert.Equal(Path.GetDirectoryName(outPath), Path.GetDirectoryName(readPath));
        Assert.Equal(old, File.ReadAllBytes(outPath));
        Assert.Equal(new[] { "message.enc" }, FilesInDir());
        AssertQuiet(r);
    }
}
