using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// A test <see cref="ICodeChecker"/>: opens with a made-up message for one made-up code, answers wrong for anything
/// else, and can stay pending for a number of polls first. Never logs the code.
/// </summary>
internal sealed class FakeCodeChecker(string acceptedCode, int pendingPolls = 0) : ICodeChecker
{
    public const string Message = "test message";

    public int BeginCount { get; private set; }

    public string? LastCode { get; private set; }

    public ICodeCheck Begin(string code)
    {
        BeginCount++;
        LastCode = code;
        return new Check(code == acceptedCode, pendingPolls);
    }

    private sealed class Check(bool opens, int pending) : ICodeCheck
    {
        private int _polls;

        public CodeCheckResult? Poll()
        {
            _polls++;
            if (_polls <= pending)
            {
                return null;
            }

            return opens ? new CodeOpened(Message) : new CodeWrong();
        }
    }
}
