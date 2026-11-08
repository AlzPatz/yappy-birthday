using YappyBirthday.Audio;

namespace YappyBirthday.Tests;

public class SoundTableTests
{
    // game.js:58-79, in order.
    private static readonly (string Name, string File, bool Loop, float Volume)[] Expected =
    [
        ("toejam_1", "music/toejam_1.mp3", true, 0.8f),
        ("toejam_2", "music/toejam_2.mp3", true, 0.8f),
        ("bbboys", "music/bbboys.mp3", true, 0.7f),
        ("bow_release", "fx/bow_release.wav", false, 1.0f),
        ("cannon", "fx/cannon.wav", false, 0.9f),
        ("cheer", "fx/cheer.wav", false, 0.9f),
        ("boo", "fx/boo.wav", false, 0.9f),
        ("fanfare", "fx/fanfare.wav", false, 0.9f),
        ("firework_launch", "fx/firework_launch.wav", false, 0.6f),
        ("firework_pop_1", "fx/firework_pop_1.wav", false, 0.6f),
        ("firework_pop_2", "fx/firework_pop_2.wav", false, 0.6f),
        ("firework_launch_quiet", "fx/firework_launch.wav", false, 0.2f),
        ("firework_pop_1_quiet", "fx/firework_pop_1.wav", false, 0.2f),
        ("firework_pop_2_quiet", "fx/firework_pop_2.wav", false, 0.2f),
        ("keypad_beep", "fx/keypad_beep.mp3", false, 1.0f),
        ("pop", "fx/pop.wav", false, 1.0f),
        ("select", "fx/select.wav", false, 0.9f),
        ("talking_brown", "fx/talking_brown.wav", false, 0.8f),
        ("talking_cy", "fx/talking_cy.wav", false, 0.8f),
        ("wood_hit", "fx/wood_hit.wav", false, 0.9f),
    ];

    [Fact]
    public void Entries_MatchGameJs()
    {
        Assert.Equal(Expected, SoundTable.Entries.Select(e => (e.Name, e.File, e.Loop, e.Volume)));
    }

    [Fact]
    public void Names_AreUnique()
    {
        Assert.Equal(SoundTable.Entries.Count, SoundTable.Entries.Select(e => e.Name).Distinct().Count());
    }

    [Fact]
    public void LoadAll_LoadsEveryNameWithLoopAndVolume()
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);

        SoundTable.LoadAll(sound, "/base");

        Assert.Equal(20, backend.Calls.Count(c => c.StartsWith("Load:", StringComparison.Ordinal)));
        foreach (var (name, _, loop, volume) in Expected)
        {
            Assert.True(sound.IsLoaded(name), name);
            Assert.Equal(loop, backend.Loops[name]);
            Assert.Equal(volume, backend.Volumes[name]);
        }
    }

    [Fact]
    public void PathUnderOutput_IsUnderAssetsAudio()
    {
        Assert.Equal("assets/audio/fx/pop.wav", SoundTable.PathUnderOutput("fx/pop.wav"));
    }
}
