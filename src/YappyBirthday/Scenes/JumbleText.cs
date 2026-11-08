using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// The original <c>jumbledTextWriter.js</c> (<c>jumbleText</c>): a line typed out left to right with a random
/// "cursor" character after the typed prefix. Shared by the Start, Game and Party scenes through
/// <see cref="SpeechBubbleIntro"/>. (x, y) is the line's top-left in world space, colour premultiplied as the JS wrote it.
/// </summary>
public sealed class JumbleText
{
    /// <summary><c>th_num_letter_rot</c> (mainScreen.js:100).</summary>
    public const int NumLetterRotations = 6;

    /// <summary><c>depth_th_text</c> (mainScreen.js:21).</summary>
    public const float Depth = 0.2f;

    private static readonly int[] NoRandoms = [];

    private readonly string _font;
    private readonly float _size;
    private readonly float _y;
    private readonly float _r;
    private readonly float _g;
    private readonly float _b;
    private readonly float _a;
    private readonly Random _random;
    private int[] _rndChars = NoRandoms;

    /// <summary><c>jumbleText(main, logic, font, font_size, text, x, y, col_txt)</c> (jumbledTextWriter.js:1-16).</summary>
    public JumbleText(string font, float size, string text, float x, float y, float r, float g, float b, float a, Random random)
    {
        _font = font;
        _size = size;
        X = x;
        _y = y;
        _r = r;
        _g = g;
        _b = b;
        _a = a;
        _random = random;
        Text = text;
        SetText(text);
    }

    public string Text { get; private set; }

    /// <summary>The line's left x; settable, as the JS sets <c>banner_text.x</c> (<c>sceneGame.js:263</c>).</summary>
    public float X { get; set; }

    public float Y => _y;

    /// <summary><c>num_randoms</c> = 6 · length (jumbledTextWriter.js:21).</summary>
    public int NumRandoms { get; private set; }

    /// <summary><c>rndchars</c>; empty when the text cannot satisfy the loop (see <see cref="SetText"/>).</summary>
    public IReadOnlyList<int> RndChars => _rndChars;

    /// <summary>
    /// <c>setText</c> (jumbledTextWriter.js:18-49), ported as written. Guard (not in the JS): a text shorter than 2
    /// characters, or made of one character only, can never pass the loop's rules, so it gets no cursor instead of
    /// looping forever. No game text hits the guard.
    /// </summary>
    public void SetText(string text)
    {
        Text = text;
        var numChars = text.Length;
        NumRandoms = NumLetterRotations * numChars;

        if (numChars < 2 || text.All(c => c == text[0]))
        {
            _rndChars = NoRandoms;
            return;
        }

        var rnd = new int[NumRandoms];
        var letCount = 0;
        var letter = 0;
        for (var i = 0; i < NumRandoms; i++)
        {
            letCount++;
            if (i != 0)
            {
                var pass = false;
                while (!pass)
                {
                    rnd[i] = _random.Next(numChars);
                    if (rnd[i] != rnd[i - 1])
                    {
                        if (letCount == NumLetterRotations)
                        {
                            if (text[rnd[i]] != text[letter])
                            {
                                pass = true;
                                letter++;
                                letCount = 0;
                            }
                        }
                        else
                        {
                            pass = true;
                        }
                    }
                }
            }
            else
            {
                rnd[i] = _random.Next(numChars);
            }
        }

        _rndChars = rnd;
    }

    /// <summary>
    /// <c>draw</c> (jumbledTextWriter.js:51-63): the first floor(fraction · length) characters, plus, unless fraction
    /// is 1, the cursor character <c>text[rndchars[floor(fraction · num_randoms)]]</c> (index clamped to the last
    /// entry, which the JS reached only past 1.0).
    /// </summary>
    public void Draw(StepDrawList draw, double fraction)
    {
        var numToDraw = Math.Clamp((int)Math.Floor(fraction * Text.Length), 0, Text.Length);
        var textToDraw = Text[..numToDraw];
        if (fraction != 1.0 && _rndChars.Length > 0)
        {
            var index = Math.Clamp((int)Math.Floor(fraction * NumRandoms), 0, NumRandoms - 1);
            textToDraw += Text[_rndChars[index]];
        }

        // jumbledTextWriter.js:61-62: depth_th_text, "left".
        draw.DrawString(textToDraw, _font, _size, X, _y, Depth, Justify.Left, _r, _g, _b, _a);
    }
}
