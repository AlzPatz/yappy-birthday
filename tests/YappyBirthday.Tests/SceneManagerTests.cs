using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

public class SceneManagerTests
{
    private sealed class RecordingScene(string name, List<string> log) : IScene
    {
        public string Name { get; } = name;

        public void Enter() => log.Add($"Enter:{Name}");

        public void Update(StepContext ctx) => log.Add($"Update:{Name}");

        public void Draw(SceneDrawContext ctx) { }

        public void Exit() => log.Add($"Exit:{Name}");
    }

    [Fact]
    public void Start_EntersFirstScene()
    {
        var log = new List<string>();
        var scenes = new SceneManager([new RecordingScene("A", log), new RecordingScene("B", log), new RecordingScene("C", log)]);

        scenes.Start();

        Assert.Equal("A", scenes.Current.Name);
        Assert.Equal(new[] { "Enter:A" }, log);
    }

    [Fact]
    public void ThreeCycles_WrapToFirst_ExitBeforeEnter()
    {
        var log = new List<string>();
        var scenes = new SceneManager([new RecordingScene("A", log), new RecordingScene("B", log), new RecordingScene("C", log)]);
        scenes.Start();

        Assert.Equal("B", scenes.Cycle().Name);
        Assert.Equal("C", scenes.Cycle().Name);
        Assert.Equal("A", scenes.Cycle().Name);

        Assert.Equal("A", scenes.Current.Name);
        Assert.Equal(
            new[] { "Enter:A", "Exit:A", "Enter:B", "Exit:B", "Enter:C", "Exit:C", "Enter:A" },
            log);
    }

    [Fact]
    public void AppScenes_StubsExist()
    {
        var sound = new SoundManager(new FakeSoundBackend());
        var sprites = new SpriteBatch(new Dictionary<string, BitmapFont>());
        var camera = new GameCamera();
        var party = new PartyScene(sound, sprites, new Random(1), new InstantOpenCodeChecker());
        var game = new GameScene(camera, sound, sprites, new Random(1), party);
        IScene[] stubs = [new StartScene(camera, sound, new Random(1), sprites, game), game, party];

        Assert.Equal(new[] { "Start", "Game", "Party" }, stubs.Select(s => s.Name));
    }

    [Fact]
    public void ChangeTo_IsDeferredUntilApplied()
    {
        var log = new List<string>();
        var a = new RecordingScene("A", log);
        var b = new RecordingScene("B", log);
        var c = new RecordingScene("C", log);
        var scenes = new SceneManager([a, b, c]);
        scenes.Start();
        log.Clear();

        Assert.False(scenes.ApplyPendingChange());

        scenes.ChangeTo(b);
        scenes.ChangeTo(c); // replaces the pending B
        Assert.Same(a, scenes.Current);
        Assert.Empty(log);

        Assert.True(scenes.ApplyPendingChange());
        Assert.Same(c, scenes.Current);
        Assert.Equal(new[] { "Exit:A", "Enter:C" }, log);

        Assert.False(scenes.ApplyPendingChange());
        Assert.Throws<ArgumentException>(() => scenes.ChangeTo(new RecordingScene("X", log)));
    }

    [Fact]
    public void AppScenes_StartOnClickToPlay_InOrder()
    {
        var sound = new SoundManager(new FakeSoundBackend());
        var sprites = new SpriteBatch(new Dictionary<string, BitmapFont>());
        var list = YappyApp.CreateScenes(sound, sprites, new GameCamera(), new Random(1), includeDebugScenes: false);

        Assert.Equal(new[] { "ClickToPlay", "Start", "Game", "Party" }, list.Select(s => s.Name));
        Assert.DoesNotContain(list, s => s is SmokeScene);

        // The Game changes to the very PartyScene listed here (sceneGame.js:117).
        Assert.Same(list[3], Assert.IsType<GameScene>(list[2]).Party);

        var scenes = new SceneManager(list);
        scenes.Start();
        Assert.Equal("ClickToPlay", scenes.Current.Name);
    }

    [Fact]
    public void AppScenes_WithDebug_SmokeIsLast()
    {
        var sound = new SoundManager(new FakeSoundBackend());
        var sprites = new SpriteBatch(new Dictionary<string, BitmapFont>());
        var list = YappyApp.CreateScenes(sound, sprites, new GameCamera(), new Random(1), includeDebugScenes: true);

        Assert.Equal(new[] { "ClickToPlay", "Start", "Game", "Party", "Smoke" }, list.Select(s => s.Name));
        Assert.IsType<SmokeScene>(list[^1]);

        var scenes = new SceneManager(list);
        scenes.Start();
        Assert.Equal("ClickToPlay", scenes.Current.Name);
    }

    [Fact]
    public void HandleDebugKeys_CyclesOnlyWithDebugOn()
    {
        var log = new List<string>();
        var scenes = new SceneManager([new RecordingScene("A", log), new RecordingScene("B", log), new RecordingScene("C", log)]);
        scenes.Start();

        YappyApp.HandleDebugKeys(debugEnabled: false, tabReleased: true, scenes);
        Assert.Equal("A", scenes.Current.Name);

        YappyApp.HandleDebugKeys(debugEnabled: true, tabReleased: false, scenes);
        Assert.Equal("A", scenes.Current.Name);

        YappyApp.HandleDebugKeys(debugEnabled: true, tabReleased: true, scenes);
        Assert.Equal("B", scenes.Current.Name);
    }
}
