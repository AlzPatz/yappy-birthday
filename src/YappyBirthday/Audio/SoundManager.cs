namespace YappyBirthday.Audio;

/// <summary>
/// Named sounds with per-sound and master volume and manual fades, mirroring the original
/// <c>js/engine/sound.js</c> wrapper plus <c>core.js:283 loadSound</c>.
/// </summary>
/// <remarks>
/// Coverage of the original API (everything <c>sound.js</c> exposes and the game calls):
/// <list type="bullet">
/// <item><see cref="Load"/> ← <c>core.js loadSound(name, path, loop, volume)</c>.</item>
/// <item><see cref="Play"/> ← <c>play(name)</c>; always overlapping, like howler's play.</item>
/// <item><see cref="Stop"/> ← <c>stop(name)</c>.</item>
/// <item><see cref="Pause"/> ← <c>pause(name)</c>; MiniAudioEx has no pause, so this stops the sound.
///   The game never calls pause.</item>
/// <item><see cref="Fade"/> ← <c>fade(name, from, to, duration)</c>; the per-instance <c>id</c> overload is not
///   ported. The game calls <c>fade("toejam_1", 0.9, 0.0, 3000.0)</c> (<c>sceneStart.js:278</c>) and
///   <c>fade("toejam_2", 0.9, 0.0, 3000.0)</c> (<c>sceneGame.js:116</c>). Implemented as a
///   <see cref="FadeRamp"/> advanced by <see cref="Update"/> each logic step.</item>
/// <item><see cref="SetSoundVolume"/> ← <c>setvolume(name, volume)</c>; bug fixed: 0 is a valid volume
///   (<c>sound.js:115</c> rejected it).</item>
/// <item><see cref="SetLoop"/> ← <c>setloop(name, loop)</c>; bug fixed: <c>sound.js:122</c> tested an undefined
///   <c>volume</c> and so never worked.</item>
/// <item><see cref="SetVolume"/> ← <c>setVolume(volume)</c> (master), clamped to 0..1 (<c>sound.js:28-36</c>);
///   bug fixed: 0 is accepted.</item>
/// <item><see cref="Mute"/> / <see cref="Unmute"/> ← <c>mute()</c> / <c>unmute()</c>: master to 0, then restore
///   the previous master.</item>
/// <item>Not ported: <c>fadeIn</c> and <c>fadeOut</c>, which are commented-out stubs (<c>sound.js:75-111</c>).</item>
/// </list>
/// Unknown sound names are ignored, as in sound.js.
/// </remarks>
public sealed class SoundManager(ISoundBackend backend)
{
    private readonly ISoundBackend _backend = backend;
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);
    private readonly Dictionary<string, FadeRamp> _fades = new(StringComparer.Ordinal);
    private float _masterBeforeMute = 1f;

    /// <summary>Current master volume (0..1).</summary>
    public float MasterVolume { get; private set; } = 1f;

    public bool IsMuted { get; private set; }

    public bool IsLoaded(string name) => _names.Contains(name);

    public bool IsFading(string name) => _fades.ContainsKey(name);

    public void Load(string name, string path, bool loop, float volume)
    {
        _backend.Load(name, path, loop, volume);
        _names.Add(name);
    }

    public void Play(string name)
    {
        if (_names.Contains(name))
        {
            _backend.Play(name);
        }
    }

    public void Stop(string name)
    {
        if (_names.Contains(name))
        {
            _backend.Stop(name);
        }
    }

    /// <summary>
    /// Hard cut for the debug Tab skip: drops every running fade first (so no later <see cref="Update"/> touches a
    /// sound), then stops every loaded sound. Volumes and loop settings are left as they are; <see cref="Play"/>
    /// works afterwards as before.
    /// </summary>
    public void StopAll()
    {
        _fades.Clear();
        foreach (var name in _names)
        {
            _backend.Stop(name);
        }
    }

    /// <summary>MiniAudioEx has no pause; this stops the sound (documented divergence, unused by the game).</summary>
    public void Pause(string name) => Stop(name);

    /// <summary>Starts a linear volume ramp; a new fade on the same name replaces any active one.</summary>
    public void Fade(string name, float from, float to, float durationMs)
    {
        if (!_names.Contains(name))
        {
            return;
        }

        var ramp = new FadeRamp(from, to, durationMs);
        _fades[name] = ramp;
        _backend.SetVolume(name, ramp.Current);
    }

    public void SetSoundVolume(string name, float volume)
    {
        if (_names.Contains(name))
        {
            _backend.SetVolume(name, volume);
        }
    }

    public void SetLoop(string name, bool loop)
    {
        if (_names.Contains(name))
        {
            _backend.SetLoop(name, loop);
        }
    }

    /// <summary>Sets the master volume, clamped to 0..1. While muted, the value is kept for <see cref="Unmute"/>.</summary>
    public void SetVolume(float volume)
    {
        if (float.IsNaN(volume))
        {
            return;
        }

        volume = Math.Clamp(volume, 0f, 1f);
        if (IsMuted)
        {
            _masterBeforeMute = volume;
            return;
        }

        MasterVolume = volume;
        _backend.SetMasterVolume(volume);
    }

    public void Mute()
    {
        if (IsMuted)
        {
            return;
        }

        _masterBeforeMute = MasterVolume;
        IsMuted = true;
        MasterVolume = 0f;
        _backend.SetMasterVolume(0f);
    }

    public void Unmute()
    {
        if (!IsMuted)
        {
            return;
        }

        IsMuted = false;
        MasterVolume = _masterBeforeMute;
        _backend.SetMasterVolume(MasterVolume);
    }

    /// <summary>Advances every active fade by one logic step and pushes the volumes to the backend.</summary>
    public void Update(float stepSeconds)
    {
        if (_fades.Count == 0)
        {
            return;
        }

        List<string>? finished = null;
        foreach (var (name, ramp) in _fades)
        {
            _backend.SetVolume(name, ramp.Advance(stepSeconds));
            if (ramp.IsComplete)
            {
                (finished ??= new List<string>()).Add(name);
            }
        }

        if (finished is not null)
        {
            foreach (var name in finished)
            {
                _fades.Remove(name);
            }
        }
    }
}
