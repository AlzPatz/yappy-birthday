using System.Numerics;

namespace YappyBirthday.Engine;

/// <summary>
/// The game's logical camera bounds, mirroring <c>logicObject.js:4,27-35</c> (zoom 1).
/// <see cref="Reset"/> runs at the start of every logic step, before the scene updates.
/// </summary>
public sealed class GameCamera
{
    public Vector2 Focus { get; set; } = Vector2.Zero;

    public float WorldLeft { get; private set; }
    public float WorldRight { get; private set; }
    public float WorldTop { get; private set; }
    public float WorldBottom { get; private set; }

    public GameCamera() => Reset();

    /// <summary>Recomputes the visible world bounds from <see cref="Focus"/> (<c>updateCameraBounds</c>).</summary>
    public void Reset()
    {
        WorldLeft = Focus.X - CoordinateHelper.HalfWidth;
        WorldRight = Focus.X + CoordinateHelper.HalfWidth;
        WorldTop = Focus.Y + CoordinateHelper.HalfHeight;
        WorldBottom = Focus.Y - CoordinateHelper.HalfHeight;
    }
}
