namespace YappyBirthday.Scenes;

/// <summary>A game scene: entered once, updated every logic step, drawn every frame, exited on change.</summary>
public interface IScene
{
    string Name { get; }

    void Enter();

    /// <summary>One fixed 60 Hz logic step.</summary>
    void Update();

    void Draw(SceneDrawContext ctx);

    void Exit();
}
