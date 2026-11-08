using Yak2D;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// P2 demo scene for the sprite and text layer. Card 1 is the click-to-play screen exactly as <c>game.js:89-116</c>
/// builds it; Space toggles card 2 (mirrored right speech bubble with one line, the HUD, "PLAY!", a sprite rotating
/// counter-clockwise and one fading with a premultiplied (o,o,o,o) colour). P1's target markers stay, drawn through
/// the batch. Plays looping <c>bbboys</c> on enter and <c>pop</c> on left click.
/// </summary>
public sealed class SmokeScene(SoundManager sound, SpriteBatch sprites) : IScene
{
    private const float TargetSize = 64f;
    private const float MarkerSize = 24f;
    private const float MarkerDepth = 0.9f;

    // Fade period in fixed 60 Hz steps (2 s): _fade runs 0 → 1 → 0.
    private const int FadePeriodSteps = 120;

    private float _angleDeg;
    private int _fadeStep;
    private float _fade;
    private bool _secondCard;

    public string Name => "Smoke";

    public void Enter() => sound.Play("bbboys");

    // Debug scene: keeps drawing per frame in Draw(ctx); the step's draw list stays empty.
    public void Update(StepContext ctx)
    {
        // 90°/s at the fixed 60 Hz step.
        _angleDeg += 1.5f;
        _fadeStep = (_fadeStep + 1) % FadePeriodSteps;
        var half = FadePeriodSteps / 2f;
        _fade = _fadeStep <= half ? _fadeStep / half : (FadePeriodSteps - _fadeStep) / half;
    }

    public void Draw(SceneDrawContext ctx)
    {
        if (ctx.Input.WasKeyReleasedThisFrame(KeyCode.Space))
        {
            _secondCard = !_secondCard;
        }

        DrawMarkers(ctx);

        if (_secondCard)
        {
            DrawSecondCard();
        }
        else
        {
            DrawClickToPlay();
        }

        if (ctx.Input.WasMouseReleasedThisFrame(MouseButton.Left))
        {
            sound.Play("pop");
        }
    }

    public void Exit() => sound.Stop("bbboys");

    private void DrawMarkers(SceneDrawContext ctx)
    {
        DrawTargetWorld(0f, 0f, TargetSize);

        sprites.DrawGui("target", 0f, 0f, TargetSize, TargetSize, 0f, MarkerDepth, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        sprites.DrawGui("target", CoordinateHelper.Width, 0f, TargetSize, TargetSize, 0f, MarkerDepth,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        sprites.DrawGui("target", 0f, CoordinateHelper.Height, TargetSize, TargetSize, 0f, MarkerDepth,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        sprites.DrawGui("target", CoordinateHelper.Width, CoordinateHelper.Height, TargetSize, TargetSize, 0f,
            MarkerDepth, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        var mouseWorld = CoordinateHelper.MouseToWorld(ctx.Input.MousePosition);
        DrawTargetWorld(mouseWorld.X, mouseWorld.Y, MarkerSize);
    }

    private void DrawTargetWorld(float x, float y, float size) =>
        sprites.Draw("target", x, y, size, size, 0f, MarkerDepth, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

    // game.js:89-116 (camera_x/camera_y are 0; start colour 255/192/203, mainScreen.js:74-76).
    private void DrawClickToPlay()
    {
        sprites.Draw("whitepixel", 0f, 0f, CoordinateHelper.Width, CoordinateHelper.Height, 0f, 0.2f,
            255f / 255f, 192f / 255f, 203f / 255f, 1f, 0f, 0f, 1f, 1f);
        sprites.DrawGuiString("Tap to Start", "bubblegum_96", 96f,
            0.5f * CoordinateHelper.Width, 0.5f * CoordinateHelper.Height - 68f, 0.1f, Justify.Centre,
            1f, 1f, 0f, 1f);
    }

    private void DrawSecondCard()
    {
        // Right-hand bubble, mirrored (speechBubble.js:5-11, 137-154): x = -400 + 20 + 305, y = 288 - 150.
        sprites.Draw("speechbubble", -75f, 138f, 610f, 300f, 0f, 0.5f, 1f, 1f, 1f, 1f, 1f, 0f, 0f, 1f);
        // One centred line at text_y = 300 - 135 + 16 (speechBubble.js:13), right-side colour (mainScreen.js:96-98).
        sprites.DrawString("Hello Yappy!", "bubblegum_32", 32f, -75f, 181f, 0.45f, Justify.Centre, 0f, 0.5f, 0f, 1f);

        // HUD (sceneGame.js:442-474; positions mainScreen.js:179-182, colours :125-128).
        sprites.DrawGuiString("Time : 05.0", "bubblegum_64", 64f, 450f, 20f, 0.2f, Justify.Left, 0f, 1f, 0f, 1f);
        sprites.DrawGuiString("Score : 3/12", "bubblegum_64", 64f, 20f, 20f, 0.2f, Justify.Left, 1f, 0f, 0f, 1f);

        // Countdown text (sceneGame.js:906-937; bubblegum_64 at 128, (0,64), colour mainScreen.js:184-187).
        sprites.DrawString("PLAY!", "bubblegum_64", 128f, 0f, 64f, 0.3f, Justify.Centre, 0.8f, 0f, 0.4f, 1f);

        // Rotating with increasing degrees: counter-clockwise in world space. Arrow 80×17 (mainScreen.js:136-138).
        sprites.Draw("arrow", 250f, -200f, 80f, 17f, _angleDeg, 0.4f, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        // Fading with the game's premultiplied (o,o,o,o) colour.
        sprites.Draw("present_0", -250f, -200f, 40f, 40f, 0f, 0.4f, _fade, _fade, _fade, _fade, 0f, 0f, 1f, 1f);
    }
}
