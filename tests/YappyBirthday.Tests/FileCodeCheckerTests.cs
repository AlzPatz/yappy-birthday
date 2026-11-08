using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Secret;

namespace YappyBirthday.Tests;

/// <summary>
/// The real code check (P5b item 3) on temp files. Codes and messages are made up.
/// </summary>
public sealed class FileCodeCheckerTests : IDisposable
{
    private const string Code = "4071";
    private const string Message = "LFirst line-CMiddle-RRight edge-L-CThe End";

    private static readonly Func<Func<CodeCheckResult>, Task<CodeCheckResult>> Inline = work => Task.FromResult(work());

    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("yappy-checker-");

    public void Dispose() => _dir.Delete(true);

    private string PathIn(string name) => Path.Combine(_dir.FullName, name);

    private string GoodFile()
    {
        var path = PathIn("message.enc");
        File.WriteAllBytes(path, SecretMessageFile.Encrypt(Message, Code, SecretMessageFile.MinIterations));
        return path;
    }

    [Fact]
    public void MissingFile_OpensPlaceholderAtOnce_ForAnyCode()
    {
        var checker = new FileCodeChecker(PathIn("message.enc"));
        checker.Load();
        Assert.False(checker.HasFile);
        foreach (var code in new[] { Code, "1234", "" })
        {
            Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), checker.Begin(code).Poll());
        }
    }

    [Fact]
    public void MissingFolder_OpensPlaceholder_WithoutLoadCalled()
    {
        var checker = new FileCodeChecker(Path.Combine(_dir.FullName, "nope", "message.enc"));
        Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), checker.Begin(Code).Poll());
    }

    [Fact]
    public void DamagedFile_OpensPlaceholderAtOnce_ForAnyCode()
    {
        var good = SecretMessageFile.Encrypt(Message, Code, SecretMessageFile.MinIterations);
        var wrongMagic = (byte[])good.Clone();
        wrongMagic[1] ^= 0xFF;
        foreach (var bytes in new[] { good[..56], wrongMagic, Array.Empty<byte>() })
        {
            var path = PathIn("message.enc");
            File.WriteAllBytes(path, bytes);

            // The runner must not be used: the header check alone decides.
            var checker = new FileCodeChecker(path, _ => throw new InvalidOperationException("runner used"));
            checker.Load();
            Assert.False(checker.HasFile);
            foreach (var code in new[] { Code, "1234" })
            {
                Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), checker.Begin(code).Poll());
            }
        }
    }

    [Fact]
    public void GoodFile_RightCodeOpens_WrongCodeIsWrong()
    {
        var checker = new FileCodeChecker(GoodFile(), Inline);
        checker.Load();
        Assert.True(checker.HasFile);
        Assert.Equal(new CodeOpened(Message), checker.Begin(Code).Poll());
        Assert.Equal(new CodeWrong(), checker.Begin("1234").Poll());
        Assert.Equal(new CodeOpened(Message), checker.Begin(Code).Poll());
    }

    [Fact]
    public void GoodFile_ReadOnceOnLoad()
    {
        var path = GoodFile();
        var checker = new FileCodeChecker(path, Inline);
        checker.Load();
        File.Delete(path);
        checker.Load();
        Assert.True(checker.HasFile);
        Assert.Equal(new CodeOpened(Message), checker.Begin(Code).Poll());
    }

    [Fact]
    public void GoodFile_DefaultRunner_CompletesOffThread()
    {
        var check = new FileCodeChecker(GoodFile()).Begin(Code);
        var deadline = DateTime.UtcNow.AddSeconds(30);
        CodeCheckResult? result = null;
        while (result == null && DateTime.UtcNow < deadline)
        {
            result = check.Poll();
            Thread.Sleep(5);
        }

        Assert.Equal(new CodeOpened(Message), result);
    }

    [Fact]
    public void HeldRunner_PendingUntilReleased()
    {
        Func<CodeCheckResult>? held = null;
        var gate = new TaskCompletionSource<CodeCheckResult>();
        var checker = new FileCodeChecker(GoodFile(), work =>
        {
            held = work;
            return gate.Task;
        });
        checker.Load();

        var check = checker.Begin(Code);
        Assert.NotNull(held);
        Assert.Null(check.Poll());
        Assert.Null(check.Poll());

        gate.SetResult(held!());
        Assert.Equal(new CodeOpened(Message), check.Poll());
    }

    [Fact]
    public void GoodFile_WorkThrows_PollGivesPlaceholder()
    {
        // A null code makes SecretMessageFile.Open throw inside the work the runner is given.
        var ran = false;
        var checker = new FileCodeChecker(GoodFile(), work =>
        {
            ran = true;
            return Task.FromResult(work());
        });
        checker.Load();
        Assert.True(checker.HasFile);

        var result = checker.Begin(null!).Poll();
        Assert.True(ran);
        Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), result);
    }

    [Fact]
    public void GoodFile_RunnerReturnsFaultedTask_PollGivesPlaceholder()
    {
        var checker = new FileCodeChecker(GoodFile(),
            _ => Task.FromException<CodeCheckResult>(new InvalidOperationException("faulted")));
        checker.Load();
        Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), checker.Begin(Code).Poll());
    }

    [Fact]
    public void GoodFile_RunnerReturnsCancelledTask_PollGivesPlaceholder()
    {
        var checker = new FileCodeChecker(GoodFile(),
            _ => Task.FromCanceled<CodeCheckResult>(new CancellationToken(true)));
        checker.Load();
        Assert.Equal(new CodeOpened(FileCodeChecker.PlaceholderMessage), checker.Begin(Code).Poll());
    }

    [Fact]
    public void CodeOpened_ToString_HidesTheMessage()
    {
        var text = new CodeOpened("a message").ToString();
        Assert.DoesNotContain("a message", text);
        Assert.Equal(nameof(CodeOpened), text);
    }

    [Fact]
    public void Placeholder_EveryScrollingLine_FitsTheTextBox()
    {
        var sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
        var pieces = FileCodeChecker.PlaceholderMessage.Split('-');
        Assert.True(pieces.Length >= 2);
        Assert.All(pieces, p => Assert.True("LCR".Contains(p[0]), p));
        foreach (var piece in pieces[..^1])
        {
            var line = piece[1..];
            var width = sprites.MeasureString(line, "bubblegum_32", 28f);
            Assert.True(width > 0f, $"'{line}' measured {width}");
            Assert.True(width <= 400f, $"'{line}' measures {width} px, wider than the 400 px text box");
        }
    }
}
