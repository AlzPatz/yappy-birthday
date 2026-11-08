using YappyBirthday.Audio;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>The bubble's side: <c>"LEFT"</c> (Super Brown) or <c>"RIGHT"</c> (CY) in <c>speechBubble.js</c>.</summary>
public enum BubbleSide
{
    Left,
    Right,
}

/// <summary>
/// The original <c>speechBubble.js</c> (<c>speechBubbleIntro</c>): a speech bubble that fades in, types its lines one
/// after another through <see cref="JumbleText"/>, and fades out. Shared by the Start, Game and Party scenes. Line
/// widths come from <see cref="SpriteBatch.MeasureString"/>; every position is the JS number or formula cited.
/// </summary>
public sealed class SpeechBubbleIntro(SpriteBatch sprites, SoundManager sound, Random random)
{
    // speechBubble.js:5-6.
    public const float BubbleW = 610f;
    public const float BubbleH = 300f;

    // speechBubble.js:8: 288 − 0.5 · bubble_h = 138.
    public const float BubbleY = 288f - (0.5f * BubbleH);

    // speechBubble.js:10-11: −400 + 185 + 0.5 · bubble_w = 90; −400 + 20 + 0.5 · bubble_w = −75.
    public const float LeftX = -400f + 185f + (0.5f * BubbleW);
    public const float RightX = -400f + 20f + (0.5f * BubbleW);

    // th_font_name, th_font_size (mainScreen.js:89-90).
    public const string FontName = "bubblegum_32";
    public const float FontSize = 32f;

    // speechBubble.js:13: 300 − 135 + 0.5 · th_font_size = 181.
    public const float TextY = 300f - 135f + (0.5f * FontSize);

    // speechBubble.js:18-19.
    public const double FractionBubbleFade = 0.05;
    public const double FractionLinePersistent = 0.4;

    // depth_th_bubble (mainScreen.js:19).
    public const float DepthBubble = 0.5f;

    // th_font_left_r/g/b and th_font_right_r/g/b (mainScreen.js:92-98).
    private const float LeftR = 0.5f;
    private const float LeftG = 0f;
    private const float LeftB = 0f;
    private const float RightR = 0f;
    private const float RightG = 0.5f;
    private const float RightB = 0f;

    private JumbleText[] _lines = [];

    public BubbleSide Side { get; private set; }

    public IReadOnlyList<JumbleText> Lines => _lines;

    private float SideX => Side == BubbleSide.Left ? LeftX : RightX;

    /// <summary>
    /// <c>setup(side, num, text_array, talk)</c> (speechBubble.js:22-69); <c>num</c> is the list's length. Q13 fix: the
    /// JS played the talking sample once per line in the same frame (<c>:39-47</c>); the port plays it once per setup.
    /// </summary>
    public void Setup(BubbleSide side, IReadOnlyList<string> lines, bool talk)
    {
        Side = side;

        if (talk)
        {
            sound.Play(side == BubbleSide.Left ? "talking_brown" : "talking_cy");
        }

        var (r, g, b) = side == BubbleSide.Left ? (LeftR, LeftG, LeftB) : (RightR, RightG, RightB);
        _lines = new JumbleText[lines.Count];
        for (var i = 0; i < lines.Count; i++)
        {
            // speechBubble.js:50-59.
            var length = sprites.MeasureString(lines[i], FontName, FontSize);
            var x = SideX - (0.5f * length);
            _lines[i] = new JumbleText(FontName, FontSize, lines[i], x, TextY, r, g, b, 1f, random);
        }
    }

    /// <summary><c>draw_jumble_text</c> (speechBubble.js:71-88).</summary>
    public void DrawJumbleText(StepDrawList draw, double fraction)
    {
        var fracPer = 1.0 / _lines.Length;
        var index = (int)Math.Floor(fraction / fracPer);
        if (index == _lines.Length)
        {
            index--; // This just stops the fail and wrap over at 1.0 (speechBubble.js:75).
        }

        var fracSegment = (fraction - (index * fracPer)) / fracPer;
        var endCut = 1.0 - FractionLinePersistent;

        if (fracSegment > endCut)
        {
            _lines[index].Draw(draw, 1.0);
        }
        else
        {
            _lines[index].Draw(draw, fracSegment / (1.0 - FractionLinePersistent));
        }
    }

    /// <summary><c>draw</c> (speechBubble.js:90-102): fade in, type the lines, fade out.</summary>
    public void Draw(StepDrawList draw, double fraction)
    {
        if (fraction <= FractionBubbleFade)
        {
            DrawBubble(draw, fraction / FractionBubbleFade);
        }
        else if (fraction > 1.0 - FractionBubbleFade)
        {
            DrawBubble(draw, 1.0 - ((fraction - (1.0 - FractionBubbleFade)) / FractionBubbleFade));
        }
        else
        {
            DrawBubble(draw, 1.0);
            DrawJumbleText(draw, (fraction - FractionBubbleFade) / (1.0 - (2.0 * FractionBubbleFade)));
        }
    }

    /// <summary><c>drawNoFadeEnd</c> (speechBubble.js:104-113): fade in, then type the lines and hold.</summary>
    public void DrawNoFadeEnd(StepDrawList draw, double fraction)
    {
        if (fraction <= FractionBubbleFade)
        {
            DrawBubble(draw, fraction / FractionBubbleFade);
        }
        else
        {
            DrawBubble(draw, 1.0);
            DrawJumbleText(draw, (fraction - FractionBubbleFade) / (1.0 - FractionBubbleFade));
        }
    }

    /// <summary>
    /// <c>draw_bubble</c> (speechBubble.js:116-157): colour (o, o, o, o) premultiplied as written; LEFT UV (0,0,1,1),
    /// RIGHT mirrored UV (1,0,0,1). An o of 0 or less is recorded and dropped by <see cref="SpriteBatch"/>.
    /// </summary>
    public void DrawBubble(StepDrawList draw, double fraction)
    {
        var o = (float)fraction;
        if (Side == BubbleSide.Left)
        {
            draw.Draw("speechbubble", LeftX, BubbleY, BubbleW, BubbleH, 0f, DepthBubble, o, o, o, o, 0f, 0f, 1f, 1f);
        }
        else
        {
            draw.Draw("speechbubble", RightX, BubbleY, BubbleW, BubbleH, 0f, DepthBubble, o, o, o, o, 1f, 0f, 0f, 1f);
        }
    }
}
