using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>
/// scroll.js with the made-up message and the Party's setup (sceneParty.js:137-149): x 0, y 0, 600×450, border 100,
/// bubblegum_32 at 28, colour (0, 0.5, 1, 1). Expectations come from the JS formulas.
/// </summary>
public class ScrollTests
{
    private const string Message = "LFirst line-CMiddle-RRight edge-L-CThe End";

    private static double Quadin(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    private static Scroll Made(string text = Message)
    {
        var s = new Scroll();
        s.Setup("scroll", 0.0, 0.0, 600.0, 450.0, 100.0, text, "bubblegum_32", 28f, 0f, 0.5f, 1f, 1f);
        return s;
    }

    /// <summary>The frac at which line <paramref name="l"/> sits at <paramref name="y"/>.</summary>
    private static double FracFor(Scroll s, int l, double y) => 0.1 + (0.9 * ((y - s.StartY[l]) / s.Distance));

    private static List<TextRequest> Texts(StepDrawList d) => d.Requests.OfType<TextRequest>().ToList();

    [Fact]
    public void Setup_LinesBoxDistanceAndStartY()
    {
        var s = Made();
        Assert.Equal((-225.0, 225.0, -200.0, 200.0, 0.0), (s.Bottom, s.Top, s.TextLeft, s.TextRight, s.TextCentre));
        Assert.Equal(4, s.NumLines);
        Assert.Equal("The End", s.FinalText);

        // 4 · 1.5 · 28 + 450 + 28 + 5.
        Assert.Equal(651.0, s.Distance);
        Assert.Equal(new[] { -225.0, -267.0, -309.0, -351.0 }, s.StartY);

        // Q1: each line's justify comes from its code; the empty piece is a Left line at text_left.
        Assert.Equal(
            new[]
            {
                new Scroll.ScrollLine("First line", -200.0, Justify.Left),
                new Scroll.ScrollLine("Middle", 0.0, Justify.Centre),
                new Scroll.ScrollLine("Right edge", 200.0, Justify.Right),
                new Scroll.ScrollLine("", -200.0, Justify.Left),
            },
            s.Lines);
    }

    [Fact]
    public void Setup_OtherCodeOrEmptyPiece_IsLeftAtTextLeft()
    {
        var s = Made("XOdd-Lok--Zfin");
        Assert.Equal(
            new[]
            {
                new Scroll.ScrollLine("Odd", -200.0, Justify.Left),
                new Scroll.ScrollLine("ok", -200.0, Justify.Left),
                new Scroll.ScrollLine("", -200.0, Justify.Left),
            },
            s.Lines);
        Assert.Equal("fin", s.FinalText);

        var none = Made("CThe End");
        Assert.Empty(none.Lines);
        Assert.Equal("The End", none.FinalText);
        Assert.Equal(450.0 + 28.0 + 5.0, none.Distance);

        Assert.Equal("", Made("LA-").FinalText);
    }

    [Fact]
    public void FadeIn_ScrollAlone_AtQuadin()
    {
        var s = Made();
        var d = new StepDrawList();
        s.DisplayScrolling(d, 0.05);
        var a = (float)Quadin(0.5);
        Assert.Equal(
            new SceneRequest[] { new SpriteRequest(false, "scroll", 0f, 0f, 600f, 450f, 0f, 0.3f, a, a, a, a, 0f, 0f, 1f, 1f) },
            d.Requests);
    }

    [Fact]
    public void Scrolling_LineZeroMidBox_FullColour_AndQ1Justify()
    {
        var s = Made();
        var frac = FracFor(s, 0, 0.0);
        Assert.Equal(0.1 + (0.9 * (225.0 / 651.0)), frac, 12);

        var d = new StepDrawList();
        s.DisplayScrolling(d, frac);

        Assert.Equal(new SpriteRequest(false, "scroll", 0f, 0f, 600f, 450f, 0f, 0.3f, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f),
            d.Requests[0]);
        var texts = Texts(d);
        Assert.Equal(4, texts.Count);

        var f = (frac - 0.1) / 0.9;
        var line0 = texts[0];
        Assert.Equal(("First line", "bubblegum_32", 28f, -200f, 0.1f, Justify.Left),
            (line0.Text, line0.Font, line0.Size, line0.X, line0.Depth, line0.Justify));
        Assert.Equal((float)(-225.0 + (f * 651.0)), line0.Y);
        Assert.True(Math.Abs(line0.Y) < 1e-3f);
        Assert.Equal((0f, 0.5f, 1f, 1f), (line0.R, line0.G, line0.B, line0.A));

        // Q1: the C line is centred at text_centre, the R line right-aligned at text_right.
        Assert.Equal(("Middle", 0f, Justify.Centre), (texts[1].Text, texts[1].X, texts[1].Justify));
        Assert.Equal(("Right edge", 200f, Justify.Right), (texts[2].Text, texts[2].X, texts[2].Justify));

        // The empty line is submitted too.
        Assert.Equal(("", -200f, Justify.Left), (texts[3].Text, texts[3].X, texts[3].Justify));
        for (var l = 1; l < 4; l++)
        {
            Assert.Equal((float)(s.StartY[l] + (f * 651.0)), texts[l].Y);
            Assert.Equal((0f, 0.5f, 1f, 1f), (texts[l].R, texts[l].G, texts[l].B, texts[l].A));
        }
    }

    [Fact]
    public void LineOpacity_GlyphBoxOnThePaper_SpotValuesAndBand()
    {
        var s = Made();
        Assert.Equal((200.0, -191.0), (Scroll.PaperTop, Scroll.PaperBottom));

        // Spot values: the glyph box [y − 28, y] must sit inside −191..200; span 363, ramp 0.05 · 363 = 18.15 px.
        Assert.Equal(0.0, s.LineOpacity(-163.0));
        Assert.True(Math.Abs(s.LineOpacity(-162.0) - ((1.0 / 363.0) / 0.05)) < 1e-9, $"{s.LineOpacity(-162.0)}");
        Assert.Equal(1.0, s.LineOpacity(0.0));
        Assert.Equal(0.0, s.LineOpacity(200.0));

        // Visible only inside the band; ramps over its bottom and top 18.15 px; full in between.
        for (var y = -300.0; y <= 300.0; y += 0.25)
        {
            var o = s.LineOpacity(y);
            Assert.InRange(o, 0.0, 1.0);
            if (o > 0.0)
            {
                Assert.True(y - 28.0 > -191.0 && y < 200.0, $"y {y}: o {o}");
            }

            if (y <= -163.0 || y >= 200.0)
            {
                Assert.Equal(0.0, o);
            }
            else if (y >= -144.75 && y <= 181.75)
            {
                Assert.Equal(1.0, o);
            }
            else
            {
                Assert.True(o > 0.0 && o < 1.0, $"y {y}: o {o}");
            }
        }
    }

    [Fact]
    public void DisplayMessage_EveryStep_VisibleLinesStayOnThePaper()
    {
        // Walk display_message as the Party does: a double count adding the widened step, clamped (>) to 80.
        var s = Made();
        var count = 0.0;
        var visible = new int[s.NumLines];
        for (var n = 1; n <= 4800; n++)
        {
            count += FixedStepClock.StepSeconds;
            if (count > 80.0)
            {
                count = 80.0;
            }

            var d = new StepDrawList();
            s.DisplayScrolling(d, count / 80.0);
            var texts = Texts(d);
            if (count / 80.0 >= 0.1)
            {
                Assert.Equal(s.NumLines, texts.Count);
            }

            for (var l = 0; l < texts.Count; l++)
            {
                var t = texts[l];
                if (t.A > 0f)
                {
                    visible[l]++;
                    Assert.True((double)t.Y - t.Size >= -191.0 && t.Y <= 200.0, $"step {n}: line {l} at y {t.Y}, a {t.A}");
                }
            }
        }

        // Every line was shown on some steps, so the check above was not vacuous.
        Assert.All(visible, v => Assert.True(v > 0));
    }

    [Fact]
    public void Scrolling_OpacityRamps_AndZeroOutsideBox()
    {
        var s = Made();
        foreach (var (y, o) in new[]
                 {
                     (-163.0 + 9.075, 0.5),
                     (200.0 - 9.075, 0.5),
                     (-163.0 + 3.63, 0.2),
                     (200.0 - 3.63, 0.2),
                     (-163.0 + 18.5, 1.0),
                     (200.0 - 18.5, 1.0),
                 })
        {
            var d = new StepDrawList();
            s.DisplayScrolling(d, FracFor(s, 1, y));
            var line = Texts(d)[1];
            Assert.True(Math.Abs(line.Y - y) < 1e-3, $"y {line.Y} vs {y}");
            Assert.True(Math.Abs(line.A - o) < 1e-6, $"y {y}: a {line.A}, expected {o}");
            Assert.True(Math.Abs(line.B - o) < 1e-6);
            Assert.True(Math.Abs(line.G - (0.5 * o)) < 1e-6);
            Assert.Equal(0f, line.R);
        }

        // Off the paper (below, above, on the band's edges, and the old JS window's edges): submitted with opacity 0.
        foreach (var y in new[] { -300.0, -225.0, -163.0, 200.0, 225.0, 300.0 })
        {
            var d = new StepDrawList();
            var frac = FracFor(s, 2, y);
            s.DisplayScrolling(d, frac);
            var line = Texts(d)[2];
            var exact = s.StartY[2] + (((frac - 0.1) / 0.9) * s.Distance);
            if (exact - 28.0 > -191.0 && exact < 200.0)
            {
                // Rounding put it a hair inside: the ramp gives (almost) 0.
                Assert.True(line.A < 1e-6f);
            }
            else
            {
                Assert.Equal((0f, 0f, 0f, 0f), (line.R, line.G, line.B, line.A));
            }
        }

        // At the start of the scrolling every line is still below the box.
        var start = new StepDrawList();
        s.DisplayScrolling(start, 0.1);
        Assert.Equal(4, Texts(start).Count);
        Assert.All(Texts(start), t => Assert.Equal(0f, t.A));
    }

    [Fact]
    public void Final_ScrollAndCentredLine_ColourTimesFrac()
    {
        var s = Made();
        foreach (var frac in new[] { 0.25, 1.0 })
        {
            var d = new StepDrawList();
            s.DisplayFinal(d, frac);
            Assert.Equal(
                new SceneRequest[]
                {
                    new SpriteRequest(false, "scroll", 0f, 0f, 600f, 450f, 0f, 0.3f, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f),
                    new TextRequest(false, "The End", "bubblegum_32", 28f, 0f, 0f, 0.1f, Justify.Centre,
                        0f, (float)(0.5 * frac), (float)frac, (float)frac),
                },
                d.Requests);
        }
    }
}
