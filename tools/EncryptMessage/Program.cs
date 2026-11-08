using System.Text;
using YappyBirthday.Secret;

namespace EncryptMessage;

/// <summary>
/// Writes the game's encrypted secret message file (<see cref="SecretMessageFile"/>) from a message and the keypad
/// code. It never prints, logs or echoes the message or the code, in output, errors or the usage text.
/// </summary>
public static class Program
{
    public const string Usage =
        "usage: dotnet run --project tools/EncryptMessage -- --message-file <path|-> --code-file <path|-> --out <path> [--force]\n" +
        "  --message-file <path|->  the message markup, one line, UTF-8 ('-' reads stdin)\n" +
        "  --code-file <path|->     the keypad code, digits only ('-' reads stdin; at most one source reads stdin)\n" +
        "  --out <path>             the file to write (an existing file needs --force)\n" +
        "  --force                  overwrite an existing --out\n" +
        "  --message <text> and --code <digits> also work, but they land in your shell history.";

    public static int Main(string[] args) => Run(args, Console.In, Console.Out, Console.Error);

    public static int Run(string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr) =>
        Run(args, stdin, stdout, stderr, path => File.ReadAllBytes(path));

    /// <summary>
    /// <paramref name="readBack"/> reads the written tmp file back for the round trip check (tests pass a corrupting
    /// one).
    /// </summary>
    internal static int Run(
        string[] args, TextReader stdin, TextWriter stdout, TextWriter stderr, Func<string, byte[]> readBack)
    {
        string? messageFile = null, codeFile = null, messageText = null, codeText = null, outPath = null;
        var force = false;

        for (var i = 0; i < args.Length; i++)
        {
            var option = args[i];
            if (option == "--force")
            {
                if (force)
                {
                    return Fail(stderr, "--force given twice");
                }

                force = true;
                continue;
            }

            if (option is not ("--message-file" or "--code-file" or "--message" or "--code" or "--out"))
            {
                return Fail(stderr, "unknown argument");
            }

            if (i + 1 >= args.Length)
            {
                return Fail(stderr, $"{option} needs a value");
            }

            var value = args[++i];
            ref var slot = ref messageFile;
            switch (option)
            {
                case "--message-file":
                    slot = ref messageFile;
                    break;
                case "--code-file":
                    slot = ref codeFile;
                    break;
                case "--message":
                    slot = ref messageText;
                    break;
                case "--code":
                    slot = ref codeText;
                    break;
                default:
                    slot = ref outPath;
                    break;
            }

            if (slot != null)
            {
                return Fail(stderr, $"{option} given twice");
            }

            slot = value;
        }

        if ((messageFile == null) == (messageText == null))
        {
            return Fail(stderr, "give exactly one of --message-file and --message");
        }

        if ((codeFile == null) == (codeText == null))
        {
            return Fail(stderr, "give exactly one of --code-file and --code");
        }

        if (string.IsNullOrEmpty(outPath))
        {
            return Fail(stderr, "--out is required");
        }

        if (messageFile == "-" && codeFile == "-")
        {
            return Fail(stderr, "only one of --message-file and --code-file can read stdin");
        }

        string message, code;
        try
        {
            message = messageText ?? ReadSource(messageFile!, stdin);
            code = codeText ?? ReadSource(codeFile!, stdin);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            stderr.WriteLine("error: could not read the message or code source");
            return 2;
        }

        message = DropBom(message);
        if (message.EndsWith("\r\n", StringComparison.Ordinal))
        {
            message = message[..^2];
        }
        else if (message.EndsWith('\n'))
        {
            message = message[..^1];
        }

        code = DropBom(code).Trim();

        if (message.Length == 0)
        {
            stderr.WriteLine("error: the message is empty");
            return 2;
        }

        if (message.Contains('\r') || message.Contains('\n'))
        {
            stderr.WriteLine("error: the message must be one line");
            return 2;
        }

        if (code.Length == 0 || !code.All(char.IsAsciiDigit))
        {
            stderr.WriteLine("error: the code must be digits 0-9 only");
            return 2;
        }

        if (File.Exists(outPath) && !force)
        {
            stderr.WriteLine("error: --out exists; use --force to overwrite it");
            return 1;
        }

        var fullOut = Path.GetFullPath(outPath);
        var dir = Path.GetDirectoryName(fullOut) ?? ".";
        var tmp = Path.Combine(dir, Path.GetRandomFileName());
        // Write and check the tmp file; only a verified file replaces --out. Any failure deletes only the tmp file.
        try
        {
            File.WriteAllBytes(tmp, SecretMessageFile.Encrypt(message, code, SecretMessageFile.DefaultIterations));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            TryDelete(tmp);
            stderr.WriteLine("error: could not write --out");
            return 2;
        }

        byte[] written;
        try
        {
            written = readBack(tmp);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            TryDelete(tmp);
            stderr.WriteLine("error: could not read --out back");
            return 2;
        }

        var utf8 = new UTF8Encoding(false);
        if (SecretMessageFile.Open(written, code) is not SecretMessageFile.Opened opened ||
            !utf8.GetBytes(opened.Message).AsSpan().SequenceEqual(utf8.GetBytes(message)))
        {
            TryDelete(tmp);
            stderr.WriteLine("error: the round trip check failed; nothing was kept");
            return 2;
        }

        try
        {
            File.Move(tmp, fullOut, overwrite: force);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            TryDelete(tmp);
            stderr.WriteLine("error: could not write --out");
            return 2;
        }

        if (!message.Contains('-'))
        {
            stderr.WriteLine("warning: the message has no '-', so the scroll holds only the final line");
        }

        if (message[0] is not ('L' or 'C' or 'R'))
        {
            stderr.WriteLine("warning: the message's first character is not L, C or R");
        }

        stdout.WriteLine(
            $"wrote {outPath}: {written.Length} bytes, {message.Split('-').Length} scroll pieces, round trip verified");
        return 0;
    }

    private static string ReadSource(string source, TextReader stdin) =>
        source == "-" ? stdin.ReadToEnd() : File.ReadAllText(source, new UTF8Encoding(false));

    private static string DropBom(string s) => s.Length > 0 && s[0] == '﻿' ? s[1..] : s;

    private static int Fail(TextWriter stderr, string error)
    {
        stderr.WriteLine("error: " + error);
        stderr.WriteLine(Usage);
        return 2;
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Best effort.
        }
    }
}
