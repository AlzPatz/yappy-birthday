using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

public class SceneManagerTests
{
    private sealed class RecordingScene(string name, List<string> log) : IScene
    {
        public string Name { get; } = name;

        public void Enter() => log.Add($"Enter:{Name}");

        public void Update() => log.Add($"Update:{Name}");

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
        IScene[] stubs = [new StartScene(), new GameScene(), new PartyScene()];

        Assert.Equal(new[] { "Start", "Game", "Party" }, stubs.Select(s => s.Name));
    }
}
