using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// The click-to-play screen, <c>game.js:89-121</c>: a pink rect and "Tap to Start" every step; a left release changes
/// to <paramref name="start"/> after the step (<c>mainScreen.initialise</c> only sets zoom 1, <c>mainScreen.js:260-264</c>).
/// </summary>
public sealed class ClickToPlayScene(GameCamera camera, IScene start) : IScene
{
    public string Name => "ClickToPlay";

    public void Enter() { }

    public void Update(StepContext ctx)
    {
        // game.js:92-108: graphics.camera_x/y, c_width × c_height, depth 0.2, start colour (mainScreen.js:74-76).
        ctx.Draw.Draw("whitepixel", camera.Focus.X, camera.Focus.Y, 800f, 600f, 0f, 0.2f,
            255f / 255f, 192f / 255f, 203f / 255f, 1f, 0f, 0f, 1f, 1f);
        // game.js:109-116.
        ctx.Draw.DrawGuiString("Tap to Start", "bubblegum_96", 96f, 0.5f * 800f, 0.5f * 600f - 68f, 0.1f,
            Justify.Centre, 1f, 1f, 0f, 1f);
        // game.js:117-120.
        if (ctx.Input.LeftReleased)
        {
            ctx.Scenes.ChangeTo(start);
        }
    }

    public void Draw(SceneDrawContext ctx) { }

    public void Exit() { }
}
