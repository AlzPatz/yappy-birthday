using System.Collections;
using YappyBirthday.Tools;

namespace YappyBirthday.Tests;

/// <summary>Check mode from the environment, given a non-generic IDictionary as Environment.GetEnvironmentVariables() returns.</summary>
public class WindowSettingsTests
{
    private static readonly string[] Keys =
    [
        "YAPPY_SHOT_DIR",
        "YAPPY_SHOT_TICKS",
        "YAPPY_SHOT_EXIT",
        "YAPPY_INPUT_SCRIPT",
        "YAPPY_AUTOCLICK_TICKS",
    ];

    [Fact]
    public void EmptyEnvironment_IsNotCheckMode()
    {
        Assert.False(WindowSettings.Parse(new Hashtable()).CheckMode);
    }

    [Fact]
    public void OtherVariables_AreNotCheckMode()
    {
        var env = new Hashtable { ["YAPPY_DEBUG"] = "1", ["HOME"] = "/home/someone" };

        Assert.False(WindowSettings.Parse(env).CheckMode);
    }

    [Theory]
    [InlineData("YAPPY_SHOT_DIR")]
    [InlineData("YAPPY_SHOT_TICKS")]
    [InlineData("YAPPY_SHOT_EXIT")]
    [InlineData("YAPPY_INPUT_SCRIPT")]
    [InlineData("YAPPY_AUTOCLICK_TICKS")]
    public void EmptyValue_IsNotCheckMode(string key)
    {
        Assert.False(WindowSettings.Parse(new Hashtable { [key] = "" }).CheckMode);
    }

    [Fact]
    public void AllFiveEmpty_IsNotCheckMode()
    {
        var env = new Hashtable();
        foreach (var key in Keys)
        {
            env[key] = "";
        }

        Assert.False(WindowSettings.Parse(env).CheckMode);
    }

    [Theory]
    [InlineData("YAPPY_SHOT_DIR")]
    [InlineData("YAPPY_SHOT_TICKS")]
    [InlineData("YAPPY_SHOT_EXIT")]
    [InlineData("YAPPY_INPUT_SCRIPT")]
    [InlineData("YAPPY_AUTOCLICK_TICKS")]
    public void EachVariableAlone_IsCheckMode(string key)
    {
        Assert.True(WindowSettings.Parse(new Hashtable { [key] = "1" }).CheckMode);
    }
}
