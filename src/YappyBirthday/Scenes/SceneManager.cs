namespace YappyBirthday.Scenes;

/// <summary>Holds the ordered scenes and switches between them (debug cycling wraps to the first).</summary>
public sealed class SceneManager
{
    private int _index;

    public SceneManager(IReadOnlyList<IScene> scenes)
    {
        ArgumentNullException.ThrowIfNull(scenes);
        if (scenes.Count == 0)
        {
            throw new ArgumentException("At least one scene is required.", nameof(scenes));
        }

        Scenes = scenes;
    }

    public IReadOnlyList<IScene> Scenes { get; }

    public IScene Current => Scenes[_index];

    public bool Started { get; private set; }

    /// <summary>Enters the first scene.</summary>
    public void Start()
    {
        _index = 0;
        Started = true;
        Current.Enter();
    }

    /// <summary>Exits the current scene and enters the next, wrapping after the last.</summary>
    public IScene Cycle()
    {
        if (!Started)
        {
            Start();
            return Current;
        }

        Current.Exit();
        _index = (_index + 1) % Scenes.Count;
        Current.Enter();
        return Current;
    }
}
