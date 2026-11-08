namespace YappyBirthday.Audio;

/// <summary>One sound as <c>loadSound(name, [file], loop, volume)</c> declares it.</summary>
public readonly record struct SoundEntry(string Name, string File, bool Loop, float Volume);

/// <summary>
/// Every sound the game loads, keyed by the JS names with the JS file, loop flag and volume (<c>game.js:58-79</c>).
/// Files are relative to <see cref="AudioFolder"/>, which the csproj links into the build output.
/// </summary>
public static class SoundTable
{
    public const string AudioFolder = "assets/audio";

    public static readonly IReadOnlyList<SoundEntry> Entries =
    [
        // Music (game.js:58-60).
        new("toejam_1", "music/toejam_1.mp3", true, 0.8f),
        new("toejam_2", "music/toejam_2.mp3", true, 0.8f),
        new("bbboys", "music/bbboys.mp3", true, 0.7f),

        // SFX (game.js:63-79).
        new("bow_release", "fx/bow_release.wav", false, 1.0f),
        new("cannon", "fx/cannon.wav", false, 0.9f),
        new("cheer", "fx/cheer.wav", false, 0.9f),
        new("boo", "fx/boo.wav", false, 0.9f),
        new("fanfare", "fx/fanfare.wav", false, 0.9f),
        new("firework_launch", "fx/firework_launch.wav", false, 0.6f),
        new("firework_pop_1", "fx/firework_pop_1.wav", false, 0.6f),
        new("firework_pop_2", "fx/firework_pop_2.wav", false, 0.6f),
        new("firework_launch_quiet", "fx/firework_launch.wav", false, 0.2f),
        new("firework_pop_1_quiet", "fx/firework_pop_1.wav", false, 0.2f),
        new("firework_pop_2_quiet", "fx/firework_pop_2.wav", false, 0.2f),
        new("keypad_beep", "fx/keypad_beep.mp3", false, 1.0f),
        new("pop", "fx/pop.wav", false, 1.0f),
        new("select", "fx/select.wav", false, 0.9f),
        new("talking_brown", "fx/talking_brown.wav", false, 0.8f),
        new("talking_cy", "fx/talking_cy.wav", false, 0.8f),
        new("wood_hit", "fx/wood_hit.wav", false, 0.9f),
    ];

    /// <summary>The file's path relative to the output folder, '/'-separated.</summary>
    public static string PathUnderOutput(string file) => AudioFolder + "/" + file;

    /// <summary>Loads every entry from under <paramref name="baseDirectory"/>.</summary>
    public static void LoadAll(SoundManager sound, string baseDirectory)
    {
        foreach (var e in Entries)
        {
            var path = Path.Combine(baseDirectory, PathUnderOutput(e.File).Replace('/', Path.DirectorySeparatorChar));
            sound.Load(e.Name, path, e.Loop, e.Volume);
        }
    }

    /// <summary>
    /// Loads every entry from under <paramref name="baseDirectory"/>; a sound whose load throws (missing or
    /// undecodable file) gets one line in <paramref name="log"/> and is skipped, so later calls on it do nothing.
    /// </summary>
    public static void LoadAll(SoundManager sound, string baseDirectory, TextWriter log)
    {
        foreach (var e in Entries)
        {
            var path = Path.Combine(baseDirectory, PathUnderOutput(e.File).Replace('/', Path.DirectorySeparatorChar));
            try
            {
                sound.Load(e.Name, path, e.Loop, e.Volume);
            }
            catch (Exception ex)
            {
                log.WriteLine("audio load failed: " + e.Name + " (" + path + "): " + ex.GetType().Name + ": " + ex.Message);
            }
        }
    }
}
