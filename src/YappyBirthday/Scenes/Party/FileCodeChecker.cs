using YappyBirthday.Secret;

namespace YappyBirthday.Scenes;

/// <summary>
/// The real code check (P5b, decision 12824c9b): opens the encrypted message file with the typed code. The file is
/// read once, when the Party is entered (<see cref="Load"/>). A missing or header-damaged file opens
/// <see cref="PlaceholderMessage"/> at once for any code; otherwise <see cref="SecretMessageFile.Open"/> runs off the
/// game loop through <paramref name="runner"/> (default <c>Task.Run</c>) and the Party polls it.
/// Never logs, prints or persists the code or the message; the opened message stays in memory.
/// </summary>
public sealed class FileCodeChecker(string path, Func<Func<CodeCheckResult>, Task<CodeCheckResult>>? runner = null)
    : ICodeChecker
{
    /// <summary>Where the game reads the file: the csproj links <c>Secret\*.enc</c> to <c>assets\message\</c>.</summary>
    public static readonly string DefaultPath =
        Path.Combine(AppContext.BaseDirectory, "assets", "message", "message.enc");

    /// <summary>Shown for any code when the file is missing or damaged (scroll markup; each line ≤ 400 px).</summary>
    public const string PlaceholderMessage =
        "LThe secret message-Lisn't in this build:-Lits file, message.enc,-Lis missing or damaged.-CLove Alex (and Brown) x";

    private readonly Func<Func<CodeCheckResult>, Task<CodeCheckResult>> _runner = runner ?? (work => Task.Run(work));
    private byte[]? _bytes;
    private bool _loaded;

    /// <summary>True when a file with a good header was read.</summary>
    public bool HasFile => _bytes != null;

    public void Load()
    {
        if (_loaded)
        {
            return;
        }

        _loaded = true;
        _bytes = null;
        try
        {
            if (!File.Exists(path))
            {
                return;
            }

            var bytes = File.ReadAllBytes(path);
            if (SecretMessageFile.HasValidHeader(bytes))
            {
                _bytes = bytes;
            }
        }
        catch (IOException)
        {
            // Unreadable: treated as missing.
        }
        catch (UnauthorizedAccessException)
        {
            // Unreadable: treated as missing.
        }
    }

    public ICodeCheck Begin(string code)
    {
        Load();
        var bytes = _bytes;
        if (bytes == null)
        {
            return new Done(new CodeOpened(PlaceholderMessage));
        }

        return new Pending(_runner(() => OpenOrPlaceholder(bytes, code)));
    }

    /// <summary>Any exception while opening gives the placeholder, as a damaged file does. Nothing is logged.</summary>
    private static CodeCheckResult OpenOrPlaceholder(byte[] bytes, string code)
    {
        try
        {
            return Map(SecretMessageFile.Open(bytes, code));
        }
        catch (Exception)
        {
            return new CodeOpened(PlaceholderMessage);
        }
    }

    private static CodeCheckResult Map(SecretMessageFile.OpenResult result) => result switch
    {
        SecretMessageFile.Opened opened => new CodeOpened(opened.Message),
        SecretMessageFile.WrongCode => new CodeWrong(),
        _ => new CodeOpened(PlaceholderMessage),
    };

    private sealed class Done(CodeCheckResult result) : ICodeCheck
    {
        public CodeCheckResult? Poll() => result;
    }

    /// <summary>A faulted or cancelled task gives the placeholder instead of rethrowing on the game thread.</summary>
    private sealed class Pending(Task<CodeCheckResult> task) : ICodeCheck
    {
        public CodeCheckResult? Poll()
        {
            if (!task.IsCompleted)
            {
                return null;
            }

            if (task.IsCompletedSuccessfully)
            {
                return task.Result;
            }

            // Observe the fault so it is not rethrown as unobserved; its text is never read or logged.
            _ = task.Exception;
            return new CodeOpened(PlaceholderMessage);
        }
    }
}
