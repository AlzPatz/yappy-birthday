using System.Numerics;

namespace YappyBirthday.Engine;

/// <summary>
/// The game's logical camera bounds, mirroring <c>logicObject.js:4,27-35</c> (zoom 1), plus the render camera
/// position (<c>graphics.camera_x/y</c>, set by <c>graphics.setCameraPos</c>).
/// <see cref="Reset"/> runs at the start of every logic step, before the scene updates.
/// </summary>
public sealed class GameCamera
{
    public Vector2 Focus { get; set; } = Vector2.Zero;

    /// <summary>
    /// The render camera position (<c>graphics.camera_x/y</c>). Reset to <see cref="Focus"/> every step; a scene may
    /// set it during its Update (the Game scene's pan). The bounds below ignore it.
    /// </summary>
    public Vector2 Position { get; set; } = Vector2.Zero;

    public float WorldLeft { get; private set; }
    public float WorldRight { get; private set; }
    public float WorldTop { get; private set; }
    public float WorldBottom { get; private set; }

    public GameCamera() => Reset();

    /// <summary>
    /// Puts the render camera back at <see cref="Focus"/> and recomputes the visible world bounds from
    /// <see cref="Focus"/> only (<c>updateCameraBounds</c>).
    /// </summary>
    public void Reset()
    {
        Position = Focus;
        WorldLeft = Focus.X - CoordinateHelper.HalfWidth;
        WorldRight = Focus.X + CoordinateHelper.HalfWidth;
        WorldTop = Focus.Y + CoordinateHelper.HalfHeight;
        WorldBottom = Focus.Y - CoordinateHelper.HalfHeight;
    }
}
