namespace YappyBirthday.Scenes;

/// <summary>The answer to a keypad code check (decision 12824c9b: only the message is secret).</summary>
public abstract record CodeCheckResult;

/// <summary>The code opened the message; <see cref="Message"/> is kept by the Party for P5b.</summary>
public sealed record CodeOpened(string Message) : CodeCheckResult
{
    // Keep the message out of record ToString output.
    public override string ToString() => nameof(CodeOpened);
}

/// <summary>The code did not open the message: the Party plays "boo" and shows "wrong code".</summary>
public sealed record CodeWrong : CodeCheckResult;

/// <summary>
/// One code check in progress. The Party calls <see cref="Poll"/> once per step on the game thread and never blocks
/// on it; an implementation may complete on another thread (P5b's slow key derivation). Implementations must never
/// log or persist the code.
/// </summary>
public interface ICodeCheck
{
    /// <summary>Null while the check is pending; then the result.</summary>
    CodeCheckResult? Poll();
}

/// <summary>
/// The seam between the keypad and the secret message (P5a / P5b): starts a check of the entered code. Implementations
/// must never log or persist the code.
/// </summary>
public interface ICodeChecker
{
    /// <summary>Called once when the Party is entered (P5b's <see cref="FileCodeChecker"/> reads its file here).</summary>
    void Load() { }

    ICodeCheck Begin(string code);
}

/// <summary>
/// The P5a stand-in: every code opens at once, with an empty message. The app uses <see cref="FileCodeChecker"/>
/// since P5b; this remains for tests.
/// </summary>
public sealed class InstantOpenCodeChecker : ICodeChecker
{
    public ICodeCheck Begin(string code) => new Done();

    private sealed class Done : ICodeCheck
    {
        public CodeCheckResult? Poll() => new CodeOpened("");
    }
}
