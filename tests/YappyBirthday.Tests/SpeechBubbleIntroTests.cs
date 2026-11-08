using YappyBirthday.Audio;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>speechBubble.js:5-157 with the real fonts, a fake sound backend and a seeded Random.</summary>
public class SpeechBubbleIntroTests
{
    private static readonly IReadOnlyDictionary<string, BitmapFont> Fonts = GameFonts.Load(AppContext.BaseDirectory);

    // sceneStart.js:163 and :196.
    private static readonly string[] RightLines =
        ["Hey Super Brown!", "Coming to Yaping's Party?", "It's at the Castle", "Everyone is going.."];

    private static readonly string[] LeftLines =
        ["GRUMP!", "I forgot to buy a present", "and now I am too scared to go"];

    private static (SpeechBubbleIntro Bubble, FakeSoundBackend Backend, SpriteBatch Sprites) Make(
        BubbleSide side, string[] lines, bool talk)
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var sprites = new SpriteBatch(Fonts);
        var bubble = new SpeechBubbleIntro(sprites, sound, new Random(31));
        bubble.Setup(side, lines, talk);
        return (bubble, backend, sprites);
    }

    private static void Near(double expected, double actual, double tol) =>
        Assert.True(Math.Abs(expected - actual) <= tol, $"expected {expected}, got {actual}");

    private static SpriteRequest Bubble(StepDrawList d) =>
        Assert.Single(d.Requests.OfType<SpriteRequest>(), q => q.Tex == "speechbubble");

    /// <summary>What JumbleText.Draw shows for <paramref name="line"/> at typing fraction <paramref name="t"/> (jumbledTextWriter.js:51-63).</summary>
    private static string Typed(JumbleText line, double t)
    {
        var text = line.Text;
        if (t == 1.0)
        {
            return text;
        }

        var n = (int)Math.Floor(t * text.Length);
        return text[..n] + text[line.RndChars[Math.Min((int)Math.Floor(t * 6 * text.Length), 6 * text.Length - 1)]];
    }

    [Fact]
    public void Bubble_Left_PositionSizeDepthUv()
    {
        var (bubble, _, _) = Make(BubbleSide.Left, LeftLines, false);
        var d = new StepDrawList();

        bubble.DrawBubble(d, 0.7);

        // speechBubble.js:8, 10: (−400 + 185 + 305, 288 − 150), 610 × 300, depth_th_bubble 0.5, colour (o,o,o,o).
        Assert.Equal(
            new SpriteRequest(false, "speechbubble", 90f, 138f, 610f, 300f, 0f, 0.5f, 0.7f, 0.7f, 0.7f, 0.7f, 0f, 0f, 1f, 1f),
            Assert.Single(d.Requests));
    }

    [Fact]
    public void Bubble_Right_IsMirrored()
    {
        var (bubble, _, _) = Make(BubbleSide.Right, RightLines, false);
        var d = new StepDrawList();

        bubble.DrawBubble(d, 0.7);

        // speechBubble.js:11, 151-154: x −400 + 20 + 305 = −75, UV (1,0,0,1).
        Assert.Equal(
            new SpriteRequest(false, "speechbubble", -75f, 138f, 610f, 300f, 0f, 0.5f, 0.7f, 0.7f, 0.7f, 0.7f, 1f, 0f, 0f, 1f),
            Assert.Single(d.Requests));
    }

    [Theory]
    [InlineData(BubbleSide.Left)]
    [InlineData(BubbleSide.Right)]
    public void Setup_LinesCentredOnSideByMeasureString(BubbleSide side)
    {
        var lines = side == BubbleSide.Left ? LeftLines : RightLines;
        var (bubble, _, sprites) = Make(side, lines, false);
        var sideX = side == BubbleSide.Left ? 90.0 : -75.0;
        var (r, g) = side == BubbleSide.Left ? (0.5f, 0f) : (0f, 0.5f);

        Assert.Equal(side, bubble.Side);
        Assert.Equal(lines, bubble.Lines.Select(l => l.Text));
        for (var i = 0; i < lines.Length; i++)
        {
            var expectedX = sideX - 0.5 * sprites.MeasureString(lines[i], "bubblegum_32", 32f);
            var d = new StepDrawList();
            bubble.Lines[i].Draw(d, 1.0);
            var t = Assert.IsType<TextRequest>(Assert.Single(d.Requests));
            Near(expectedX, t.X, 1e-3);
            Near(expectedX, bubble.Lines[i].X, 1e-3);
            Assert.Equal(181f, t.Y);
            Assert.Equal((lines[i], "bubblegum_32", 32f, 0.2f, Justify.Left), (t.Text, t.Font, t.Size, t.Depth, t.Justify));
            Assert.Equal((r, g, 0f, 1f), (t.R, t.G, t.B, t.A));
        }
    }

    [Fact]
    public void Draw_FadeInBodyFadeOutBoundaries()
    {
        var (bubble, _, _) = Make(BubbleSide.Right, RightLines, false);

        // Fade in: frac / 0.05.
        var d = new StepDrawList();
        bubble.Draw(d, 0.02);
        Near(0.4, Bubble(d).A, 1e-6);
        Assert.Empty(d.Requests.OfType<TextRequest>());

        d = new StepDrawList();
        bubble.Draw(d, 0.05);
        Assert.Equal(1f, Bubble(d).A);
        Assert.Empty(d.Requests.OfType<TextRequest>());

        // Body: bubble at 1 and the text at (frac − 0.05) / 0.9.
        foreach (var f in new[] { 0.3, 0.5, 0.9 })
        {
            d = new StepDrawList();
            bubble.Draw(d, f);
            Assert.Equal(1f, Bubble(d).A);
            var expected = new StepDrawList();
            bubble.DrawJumbleText(expected, (f - 0.05) / (1.0 - 2.0 * 0.05));
            Assert.Equal(
                Assert.IsType<TextRequest>(Assert.Single(expected.Requests)),
                Assert.Single(d.Requests.OfType<TextRequest>()));
        }

        // Fade out: 1 − (frac − 0.95) / 0.05, no text.
        d = new StepDrawList();
        bubble.Draw(d, 0.96);
        Near(1.0 - (0.96 - 0.95) / 0.05, Bubble(d).A, 1e-6);
        Assert.Empty(d.Requests.OfType<TextRequest>());

        d = new StepDrawList();
        bubble.Draw(d, 1.0);
        Assert.True(Bubble(d).A <= 1e-6f);
        Assert.Empty(d.Requests.OfType<TextRequest>());
    }

    [Fact]
    public void DrawNoFadeEnd_FadeInThenTypesAndHolds()
    {
        var (bubble, _, _) = Make(BubbleSide.Left, LeftLines, false);

        var d = new StepDrawList();
        bubble.DrawNoFadeEnd(d, 0.02);
        Near(0.4, Bubble(d).A, 1e-6);
        Assert.Empty(d.Requests.OfType<TextRequest>());

        d = new StepDrawList();
        bubble.DrawNoFadeEnd(d, 0.5);
        Assert.Equal(1f, Bubble(d).A);
        var expected = new StepDrawList();
        bubble.DrawJumbleText(expected, (0.5 - 0.05) / (1.0 - 0.05));
        Assert.Equal(
            Assert.IsType<TextRequest>(Assert.Single(expected.Requests)),
            Assert.Single(d.Requests.OfType<TextRequest>()));

        // No fade-out: at 1.0 the bubble is still 1 and the last line is whole.
        d = new StepDrawList();
        bubble.DrawNoFadeEnd(d, 1.0);
        Assert.Equal(1f, Bubble(d).A);
        Assert.Equal(LeftLines[^1], Assert.Single(d.Requests.OfType<TextRequest>()).Text);
    }

    [Theory]
    // 4 lines, 0.25 each. (fraction, expected line index); the typing fraction is computed below.
    [InlineData(0.1, 0)] // seg 0.4 → typing 0.4 / 0.6
    [InlineData(0.2, 0)] // seg 0.8 > 0.6 → whole line
    [InlineData(0.3, 1)] // seg 0.2
    [InlineData(0.55, 2)] // seg 0.2
    [InlineData(0.8, 3)] // seg 0.2
    [InlineData(0.95, 3)] // seg 0.8 → whole line
    [InlineData(1.0, 3)] // index 4 clamped to 3, seg 1 → whole last line
    public void DrawJumbleText_LineIndexAndTypingFraction(double f, int index)
    {
        var (bubble, _, _) = Make(BubbleSide.Right, RightLines, false);
        var d = new StepDrawList();

        bubble.DrawJumbleText(d, f);

        var per = 1.0 / RightLines.Length;
        var seg = (f - index * per) / per;
        var typing = seg > 1.0 - 0.4 ? 1.0 : seg / (1.0 - 0.4);
        var t = Assert.IsType<TextRequest>(Assert.Single(d.Requests));
        Assert.Equal(Typed(bubble.Lines[index], typing), t.Text);
        Assert.Equal(bubble.Lines[index].X, t.X);
        if (typing == 1.0)
        {
            Assert.Equal(RightLines[index], t.Text);
        }
        else
        {
            Assert.Equal((int)Math.Floor(typing * RightLines[index].Length) + 1, t.Text.Length);
        }
    }

    [Fact]
    public void Setup_OneTalkingSamplePerSetup()
    {
        var (_, right, _) = Make(BubbleSide.Right, RightLines, true);
        Assert.Equal(1, right.PlayCount("talking_cy"));
        Assert.Equal(0, right.PlayCount("talking_brown"));

        var (_, left, _) = Make(BubbleSide.Left, LeftLines, true);
        Assert.Equal(1, left.PlayCount("talking_brown"));
        Assert.Equal(0, left.PlayCount("talking_cy"));

        var (_, quiet, _) = Make(BubbleSide.Right, RightLines, false);
        Assert.DoesNotContain(quiet.Calls, c => c.StartsWith("Play:", StringComparison.Ordinal));
    }
}
