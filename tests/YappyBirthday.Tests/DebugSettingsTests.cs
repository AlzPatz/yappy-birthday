using System.Collections;
using YappyBirthday.Tools;

namespace YappyBirthday.Tests;

/// <summary>YAPPY_DEBUG parsing, given a non-generic IDictionary as Environment.GetEnvironmentVariables() returns.</summary>
public class DebugSettingsTests
{
    private static DebugSettings Parse(string? value)
    {
        var env = new Hashtable();
        if (value != null) env["YAPPY_DEBUG"] = value;
        return DebugSettings.Parse(env);
    }

    [Fact]
    public void Key_IsYappyDebug() => Assert.Equal("YAPPY_DEBUG", DebugSettings.Key);

    [Fact]
    public void One_IsOn() => Assert.True(Parse("1").Enabled);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("true")]
    [InlineData("yes")]
    public void AnythingElse_IsOff(string? value) => Assert.False(Parse(value).Enabled);
}
