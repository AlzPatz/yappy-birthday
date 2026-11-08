namespace YappyBirthday.Graphics;

/// <summary>
/// Text justification for <see cref="SpriteBatch.DrawString"/> and <see cref="SpriteBatch.DrawGuiString"/>.
/// The JS passed the strings "left"/"centre"/"right" (<c>graphics.js:2593-2618</c>); an enum makes the Q1 bug
/// (a raw "L"/"C"/"R" code reaching the draw call, <c>scroll.js:113</c>) impossible to port.
/// </summary>
public enum Justify
{
    Left,
    Centre,
    Right,
}

/// <summary>Maps the scroll's one-letter justify codes to <see cref="Justify"/>.</summary>
public static class JustifyCode
{
    /// <summary>
    /// 'L' → Left, 'C' → Centre, 'R' → Right, as <c>scroll.js:79-90</c> builds them (the JS then passed the raw
    /// code at <c>scroll.js:113</c>, the Q1 bug). Any other code throws <see cref="ArgumentOutOfRangeException"/>.
    /// </summary>
    public static Justify FromCode(char code) => code switch
    {
        'L' => Justify.Left,
        'C' => Justify.Centre,
        'R' => Justify.Right,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "justify code must be 'L', 'C' or 'R'"),
    };
}
