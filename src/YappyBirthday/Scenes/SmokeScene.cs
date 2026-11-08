using System.Numerics;
using Yak2D;
using YappyBirthday.Audio;
using YappyBirthday.Engine;

namespace YappyBirthday.Scenes;

/// <summary>
/// P1 smoke scene: proves the coordinate helper, text and audio seams. Draws a target at world (0,0), one at each
/// GUI corner, a line of BubbleGum text, a marker following the mouse; plays looping <c>bbboys</c> on enter and
/// <c>pop</c> on left click. Every position goes through <see cref="CoordinateHelper"/>.
/// </summary>
public sealed class SmokeScene(SoundManager sound) : IScene
{
    private const float TargetSize = 64f;
    private const float MarkerSize = 24f;
    private const float TextSize = 32f;

    private static readonly Colour White = new(1f, 1f, 1f, 1f);

    public string Name => "Smoke";

    public void Enter() => sound.Play("bbboys");

    public void Update() { }

    public void Draw(SceneDrawContext ctx)
    {
        DrawTarget(ctx, CoordinateHelper.WorldToScreen(Vector2.Zero), TargetSize, 0.5f);

        DrawTarget(ctx, CoordinateHelper.GuiToScreen(0f, 0f), TargetSize, 0.5f);
        DrawTarget(ctx, CoordinateHelper.GuiToScreen(CoordinateHelper.Width, 0f), TargetSize, 0.5f);
        DrawTarget(ctx, CoordinateHelper.GuiToScreen(0f, CoordinateHelper.Height), TargetSize, 0.5f);
        DrawTarget(ctx, CoordinateHelper.GuiToScreen(CoordinateHelper.Width, CoordinateHelper.Height), TargetSize, 0.5f);

        ctx.Drawing.DrawString(
            ctx.Stage,
            CoordinateSpace.Screen,
            "Yappy Birthday",
            White,
            TextSize,
            CoordinateHelper.GuiToScreen(CoordinateHelper.HalfWidth, 100f),
            TextJustify.Centre,
            0.4f,
            0,
            ctx.Font);

        // Game world == yak2d world/screen at 800x600, so the mouse's world position is drawn via WorldToScreen.
        var mouseWorld = CoordinateHelper.MouseToWorld(ctx.Input.MousePosition);
        DrawTarget(ctx, CoordinateHelper.WorldToScreen(mouseWorld), MarkerSize, 0.3f);

        if (ctx.Input.WasMouseReleasedThisFrame(MouseButton.Left))
        {
            sound.Play("pop");
        }
    }

    public void Exit() => sound.Stop("bbboys");

    private static void DrawTarget(SceneDrawContext ctx, Vector2 screenPosition, float size, float depth) =>
        ctx.Drawing.Helpers.DrawTexturedQuad(
            ctx.Stage,
            CoordinateSpace.Screen,
            ctx.TargetTexture,
            White,
            screenPosition,
            size,
            size,
            depth);
}
