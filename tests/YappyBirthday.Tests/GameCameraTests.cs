using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary>The render camera position (graphics.camera_x/y): reset every step, recorded with each step's list.</summary>
public class GameCameraTests
{
    private static readonly FrameInput NoInput = new(false, false, false, false, false, false, Vector2.Zero);

    /// <summary>Sets the render camera on its listed steps only.</summary>
    private sealed class PanScene(GameCamera camera) : IScene
    {
        public Dictionary<int, Vector2> SetOn { get; } = new();

        public List<Vector2> PositionAtStart { get; } = [];

        private int _steps;

        public string Name => "Pan";

        public void Enter() { }

        public void Update(StepContext ctx)
        {
            _steps++;
            PositionAtStart.Add(camera.Position);
            if (SetOn.TryGetValue(_steps, out var p))
            {
                camera.Position = p;
            }
        }

        public void Draw(SceneDrawContext ctx) { }

        public void Exit() { }
    }

    [Fact]
    public void Reset_ReturnsPositionToFocus_BoundsIgnorePosition()
    {
        var camera = new GameCamera();
        camera.Position = new Vector2(12f, 200f);
        Assert.Equal((-400f, 400f, 300f, -300f), (camera.WorldLeft, camera.WorldRight, camera.WorldTop, camera.WorldBottom));

        camera.Reset();
        Assert.Equal(Vector2.Zero, camera.Position);
        Assert.Equal((-400f, 400f, 300f, -300f), (camera.WorldLeft, camera.WorldRight, camera.WorldTop, camera.WorldBottom));

        camera.Focus = new Vector2(10f, -20f);
        camera.Reset();
        Assert.Equal(new Vector2(10f, -20f), camera.Position);
        camera.Position = new Vector2(500f, 500f);
        Assert.Equal((-390f, 410f, 280f, -320f), (camera.WorldLeft, camera.WorldRight, camera.WorldTop, camera.WorldBottom));
    }

    [Fact]
    public void PositionSetDuringStep_RecordedWithThatStepsList_ResetsNextStep()
    {
        var camera = new GameCamera();
        var pan = new PanScene(camera);
        pan.SetOn[2] = new Vector2(0f, 150f);
        var scenes = new SceneManager([pan]);
        scenes.Start();
        var loop = new GameLoop(scenes, new SoundManager(new FakeSoundBackend()), camera, new StepInput([]));

        var recorded = new List<Vector2>();
        for (var i = 0; i < 4; i++)
        {
            Assert.Equal(1, loop.Frame(1f / 60f, NoInput));
            recorded.Add(loop.Requests.CameraPosition);
        }

        Assert.Equal(new[] { Vector2.Zero, new Vector2(0f, 150f), Vector2.Zero, Vector2.Zero }, recorded);
        // Each step starts at Focus, whatever the previous step set.
        Assert.All(pan.PositionAtStart, p => Assert.Equal(Vector2.Zero, p));
    }

    [Fact]
    public void StepDrawListClear_ResetsCameraPosition()
    {
        var list = new StepDrawList { CameraPosition = new Vector2(3f, 4f) };
        list.Clear();
        Assert.Equal(Vector2.Zero, list.CameraPosition);
    }

    [Fact]
    public void ClickToPlayStartAndSmoke_RecordOriginEveryStep()
    {
        var camera = new GameCamera();
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
        var game = new GameScene(camera, sound, sprites, new Random(1),
            new PartyScene(sound, sprites, new Random(1), new InstantOpenCodeChecker()));
        var start = new StartScene(camera, sound, new Random(7), sprites, game);
        var click = new ClickToPlayScene(camera, start);
        var smoke = new SmokeScene(sound, sprites);

        foreach (IScene first in new IScene[] { click, start, smoke })
        {
            var scenes = new SceneManager([first]);
            scenes.Start();
            var loop = new GameLoop(scenes, sound, camera, new StepInput([]));
            // 400 steps: Start reaches its talking heads (stage 1 from step 301).
            for (var i = 0; i < 400; i++)
            {
                loop.Frame(1f / 60f, NoInput);
                Assert.Equal(Vector2.Zero, loop.Requests.CameraPosition);
                Assert.Equal(Vector2.Zero, camera.Position);
            }
        }
    }
}
