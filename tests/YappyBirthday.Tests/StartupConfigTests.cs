using Yak2D;
using YappyBirthday.Engine;

namespace YappyBirthday.Tests;

public class StartupConfigTests
{
    [Fact]
    public void UpdatePeriod_IsFixedSixtyHertz_AndTicksTheClockOncePerUpdate()
    {
        var config = YappyApp.CreateStartupConfig();

        Assert.Equal(UpdatePeriod.Fixed, config.UpdatePeriodType);
        Assert.True(
            Math.Abs(config.FixedOrSmallestUpdateTimeStepInSeconds - 1.0 / 60.0) <= 1e-6,
            $"FixedOrSmallestUpdateTimeStepInSeconds = {config.FixedOrSmallestUpdateTimeStepInSeconds}");
        Assert.False(config.ProcessFractionalUpdatesBeforeDraw);
        Assert.False(config.RequireAtleastOneUpdatePerDraw);
        Assert.True(config.SyncToVerticalBlank);
        Assert.Equal(1f, (float)config.FpsCalculationUpdatePeriod);

        // The dt yak2d passes to Update is this step; each one must be exactly one logic tick.
        var dt = (float)config.FixedOrSmallestUpdateTimeStepInSeconds;
        var clock = new FixedStepClock();
        var total = 0;
        for (var i = 0; i < 600; i++)
        {
            var steps = clock.Advance(dt);
            Assert.Equal(1, steps);
            total += steps;
        }

        Assert.Equal(600, total);
    }

    [Fact]
    public void ExistingWindowAndAssetSettings_AreKept()
    {
        var config = YappyApp.CreateStartupConfig();

        // The original page title (index.html:3).
        Assert.Equal("Yap-py Birthday!", config.WindowTitle);
        Assert.Equal("Yap-py Birthday!", YappyApp.WindowTitle);
        Assert.Equal(800, (int)config.WindowWidth);
        Assert.Equal(600, (int)config.WindowHeight);
        // Resizable (6a78f16a); the start size stays 800x600 and the default size is applied after start.
        Assert.True(config.WindowIsResizable);
        Assert.Equal(YappyApp.TextureFolderRoot, config.TextureFolderRootName);
        Assert.Equal(YappyApp.FontFolder, config.FontFolder);
    }
}
