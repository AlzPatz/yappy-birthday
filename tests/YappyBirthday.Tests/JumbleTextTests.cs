using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>jumbledTextWriter.js:18-63 with a seeded Random.</summary>
public class JumbleTextTests
{
    private const string Line = "I forgot to buy a present"; // sceneStart.js:196.

    private static JumbleText Make(string text, int seed = 7) =>
        new("bubblegum_32", 32f, text, -12.5f, 181f, 0.5f, 0f, 0f, 1f, new Random(seed));

    [Theory]
    [InlineData(7)]
    [InlineData(99)]
    [InlineData(2024)]
    public void SetText_RandomsFollowTheRules(int seed)
    {
        var j = Make(Line, seed);

        Assert.Equal(6 * Line.Length, j.NumRandoms);
        Assert.Equal(6 * Line.Length, j.RndChars.Count);
        Assert.All(j.RndChars, c => Assert.InRange(c, 0, Line.Length - 1));
        for (var i = 1; i < j.RndChars.Count; i++)
        {
            Assert.NotEqual(j.RndChars[i - 1], j.RndChars[i]);
        }

        // jumbledTextWriter.js:32-37: letcount reaches 6 on i = 5, 11, 17, …, checking letter (i + 1) / 6 − 1.
        for (var i = 5; i < j.RndChars.Count; i += 6)
        {
            Assert.NotEqual(Line[(i + 1) / 6 - 1], Line[j.RndChars[i]]);
        }
    }

    [Fact]
    public void SetText_UsesTheGivenRandom()
    {
        Assert.Equal(Make(Line, 5).RndChars, Make(Line, 5).RndChars);
        Assert.NotEqual(Make(Line, 5).RndChars, Make(Line, 6).RndChars);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.13)]
    [InlineData(0.5)]
    [InlineData(0.77)]
    [InlineData(0.999)]
    public void Draw_PrefixPlusCursor(double f)
    {
        var j = Make(Line);
        var draw = new StepDrawList();

        j.Draw(draw, f);

        var t = Assert.IsType<TextRequest>(Assert.Single(draw.Requests));
        var n = (int)Math.Floor(f * Line.Length);
        var cursor = Line[j.RndChars[(int)Math.Floor(f * 6 * Line.Length)]];
        Assert.Equal(Line[..n] + cursor, t.Text);
        Assert.Equal(
            new TextRequest(false, t.Text, "bubblegum_32", 32f, -12.5f, 181f, 0.2f, Justify.Left, 0.5f, 0f, 0f, 1f), t);
    }

    [Fact]
    public void Draw_AtOne_WholeLineNoCursor()
    {
        var draw = new StepDrawList();

        Make(Line).Draw(draw, 1.0);

        Assert.Equal(Line, Assert.IsType<TextRequest>(Assert.Single(draw.Requests)).Text);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("a", "")]
    [InlineData("aaaa", "aa")]
    public void Guard_TooShortOrOneCharacter_TerminatesWithNoCursor(string text, string atHalf)
    {
        var j = Make(text);
        Assert.Empty(j.RndChars);

        var draw = new StepDrawList();
        j.Draw(draw, 0.5);
        Assert.Equal(atHalf, Assert.IsType<TextRequest>(Assert.Single(draw.Requests)).Text);
    }
}
