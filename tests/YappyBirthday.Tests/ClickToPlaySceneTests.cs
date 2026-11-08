using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

public class ClickToPlaySceneTests
{
    // game.js:92-108 with camera (0,0), colour mainScreen.js:74-76.
    private static readonly SpriteRequest PinkRect = new(
        false, "whitepixel", 0f, 0f, 800f, 600f, 0f, 0.2f,
        255f / 255f, 192f / 255f, 203f / 255f, 1f, 0f, 0f, 1f, 1f);

    // game.js:109-116: 0.5 · 800 = 400, 0.5 · 600 − 68 = 232.
    private static readonly TextRequest TapToStart = new(
        true, "Tap to Start", "bubblegum_96", 96f, 400f, 232f, 0.1f, Justify.Centre, 1f, 1f, 0f, 1f);

    private static SoundManager Sound() => new(new FakeSoundBackend());

    // No font is needed: StartScene measures text only from its talking-heads stage.
    private static StartScene Start(GameCamera camera, SoundManager sound)
    {
        var sprites = new SpriteBatch(new Dictionary<string, BitmapFont>());
        var party = new PartyScene(sound, sprites, new Random(1), new InstantOpenCodeChecker());
        return new(camera, sound, new Random(1), sprites, new GameScene(camera, sound, sprites, new Random(1), party));
    }

    [Fact]
    public void Update_DrawsExactlyTheRectAndText()
    {
        var camera = new GameCamera();
        var start = Start(camera, Sound());
        var click = new ClickToPlayScene(camera, start);
        var scenes = new SceneManager([click, start]);
        scenes.Start();
        var draw = new StepDrawList();

        click.Update(new StepContext(default, draw, scenes));

        Assert.Equal(new SceneRequest[] { PinkRect, TapToStart }, draw.Requests);
        Assert.False(scenes.ApplyPendingChange());
        Assert.Same(click, scenes.Current);
    }

    [Fact]
    public void Rect_FollowsCameraFocus()
    {
        var camera = new GameCamera { Focus = new Vector2(30f, -20f) };
        var start = Start(camera, Sound());
        var click = new ClickToPlayScene(camera, start);
        var scenes = new SceneManager([click, start]);
        var draw = new StepDrawList();

        click.Update(new StepContext(default, draw, scenes));

        Assert.Equal<SceneRequest>(PinkRect with { X = 30f, Y = -20f }, draw.Requests[0]);
    }

    [Fact]
    public void LeftRelease_ChangesToStartOnThatStep_ListStillHoldsClickToPlay()
    {
        var camera = new GameCamera();
        var sound = Sound();
        var start = Start(camera, sound);
        var click = new ClickToPlayScene(camera, start);
        var scenes = new SceneManager([click, start]);
        scenes.Start();
        var loop = new GameLoop(scenes, sound, camera, new StepInput([]));

        Assert.Equal(1, loop.Frame(1f / 60f, new FrameInput(false, true, false, false, false, false, new Vector2(5f, 5f))));

        Assert.Same(start, scenes.Current);
        Assert.Equal(new SceneRequest[] { PinkRect, TapToStart }, loop.Requests.Requests);
        // Start was entered but has not updated yet: its first Update is the next step.
        Assert.Equal(0.0, start.Timer);

        loop.Frame(1f / 60f, new FrameInput(false, false, false, false, false, false, Vector2.Zero));
        Assert.Equal((double)FixedStepClock.StepSeconds, start.Timer);
    }

    [Fact]
    public void Autoclick_ChangesToStartOnItsTick()
    {
        var camera = new GameCamera();
        var sound = Sound();
        var start = Start(camera, sound);
        var click = new ClickToPlayScene(camera, start);
        var scenes = new SceneManager([click, start]);
        scenes.Start();
        var loop = new GameLoop(scenes, sound, camera, new StepInput([3]));
        var none = new FrameInput(false, false, false, false, false, false, Vector2.Zero);

        loop.Frame(2f / 60f, none);
        Assert.Same(click, scenes.Current);

        loop.Frame(1f / 60f, none);
        Assert.Equal(3, loop.Tick);
        Assert.Same(start, scenes.Current);
    }
}
