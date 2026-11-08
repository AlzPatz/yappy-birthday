using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Tools;

namespace YappyBirthday.Tests;

public class GameLoopTests
{
    private const float OneStep = 1f / 60f;

    /// <summary>Logs its calls, checks each step starts with an empty list, and draws one request tagged with its step.</summary>
    private sealed class StepScene(string name, List<string> log) : IScene
    {
        public string Name { get; } = name;

        public int Steps { get; private set; }

        public List<bool> Releases { get; } = [];

        public IScene? ChangeOnStep { get; set; }

        public int ChangeStep { get; set; }

        public bool ListWasEmptyEveryStep { get; private set; } = true;

        public void Enter() => log.Add($"Enter:{Name}");

        public void Update(StepContext ctx)
        {
            if (ctx.Draw.Requests.Count != 0)
            {
                ListWasEmptyEveryStep = false;
            }

            Steps++;
            Releases.Add(ctx.Input.LeftReleased);
            log.Add($"Update:{Name}");
            ctx.Draw.Draw(Name, Steps, 0f, 1f, 1f, 0f, 0.5f, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
            if (ChangeOnStep is not null && Steps == ChangeStep)
            {
                ctx.Scenes.ChangeTo(ChangeOnStep);
            }
        }

        public void Draw(SceneDrawContext ctx) { }

        public void Exit() => log.Add($"Exit:{Name}");
    }

    private static readonly FrameInput NoInput = new(false, false, false, false, false, false, Vector2.Zero);
    private static readonly FrameInput LeftRelease = new(false, true, false, false, false, false, Vector2.Zero);

    private static (GameLoop Loop, SceneManager Scenes, List<int> Ticks) Build(params IScene[] scenes)
    {
        var manager = new SceneManager(scenes);
        manager.Start();
        var ticks = new List<int>();
        var loop = new GameLoop(
            manager, new SoundManager(new FakeSoundBackend()), new GameCamera(), new StepInput([]), ticks.Add);
        return (loop, manager, ticks);
    }

    /// <summary>A loop wired to a capture schedule the way YappyApp wires FrameCapture (OnTick + hold).</summary>
    private static GameLoop BuildCapturing(CaptureSchedule schedule)
    {
        var manager = new SceneManager([new StepScene("A", [])]);
        manager.Start();
        return new GameLoop(
            manager, new SoundManager(new FakeSoundBackend()), new GameCamera(), new StepInput([]),
            schedule.OnTick, () => schedule.AwaitingRender);
    }

    /// <summary>What FrameCapture.Rendering does: if a listed tick is pending, take it with this frame's draw list.</summary>
    private static void Render(GameLoop loop, CaptureSchedule schedule, List<(int[] Ticks, float[] Draw)> captured)
    {
        if (schedule.AwaitingRender)
        {
            captured.Add((schedule.TakePending(), loop.Requests.Requests.Select(StepTag).ToArray()));
        }
    }

    private static float StepTag(SceneRequest r) => Assert.IsType<SpriteRequest>(r).X;

    [Fact]
    public void ZeroStepFrame_KeepsLastStepsList_TwoStepFrame_KeepsOnlySecond()
    {
        var a = new StepScene("A", []);
        var (loop, _, ticks) = Build(a);

        Assert.Equal(1, loop.Frame(OneStep, NoInput));
        Assert.Equal(new[] { 1f }, loop.Requests.Requests.Select(StepTag));

        Assert.Equal(0, loop.Frame(0.001f, NoInput));
        Assert.Equal(new[] { 1f }, loop.Requests.Requests.Select(StepTag));

        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(new[] { 3f }, loop.Requests.Requests.Select(StepTag));

        Assert.True(a.ListWasEmptyEveryStep);
        Assert.Equal(3, loop.Tick);
        Assert.Equal(new[] { 1, 2, 3 }, ticks);
    }

    [Fact]
    public void ReleaseInZeroStepFrame_SeenOnceByNextStep()
    {
        var a = new StepScene("A", []);
        var (loop, _, _) = Build(a);

        Assert.Equal(0, loop.Frame(0f, LeftRelease));
        Assert.Equal(1, loop.Frame(OneStep, NoInput));
        Assert.Equal(1, loop.Frame(OneStep, NoInput));

        Assert.Equal(new[] { true, false }, a.Releases);
    }

    [Fact]
    public void ReleaseInTwoStepFrame_OnlyFirstStepSeesIt()
    {
        var a = new StepScene("A", []);
        var (loop, _, _) = Build(a);

        Assert.Equal(2, loop.Frame(2f / 60f, LeftRelease));

        Assert.Equal(new[] { true, false }, a.Releases);
    }

    [Fact]
    public void ChangeTo_AppliesAfterTheStep_NewSceneUpdatesNextStep()
    {
        var log = new List<string>();
        var a = new StepScene("A", log);
        var b = new StepScene("B", log);
        a.ChangeOnStep = b;
        a.ChangeStep = 1;
        var (loop, scenes, _) = Build(a, b);
        log.Clear();

        Assert.Equal(1, loop.Frame(OneStep, NoInput));
        Assert.Same(b, scenes.Current);
        Assert.Equal(new[] { "Update:A", "Exit:A", "Enter:B" }, log);
        // The change step's list is A's.
        Assert.Equal("A", Assert.IsType<SpriteRequest>(Assert.Single(loop.Requests.Requests)).Tex);

        Assert.Equal(1, loop.Frame(OneStep, NoInput));
        Assert.Equal(new[] { "Update:A", "Exit:A", "Enter:B", "Update:B" }, log);
        Assert.Equal(1, b.Steps);
        Assert.Equal(2, loop.Tick);
    }

    [Fact]
    public void ChangeInFirstOfTwoSteps_SecondStepRunsNewScene()
    {
        var log = new List<string>();
        var a = new StepScene("A", log);
        var b = new StepScene("B", log);
        a.ChangeOnStep = b;
        a.ChangeStep = 1;
        var (loop, _, _) = Build(a, b);
        log.Clear();

        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));

        Assert.Equal(new[] { "Update:A", "Exit:A", "Enter:B", "Update:B" }, log);
    }

    [Fact]
    public void Tick_AdvancesByStepCount()
    {
        var (loop, _, ticks) = Build(new StepScene("A", []));

        var total = 0;
        foreach (var dt in new[] { 0f, OneStep, 0.1f, 0.005f, 0.03f })
        {
            total += loop.Frame(dt, NoInput);
            Assert.Equal(total, loop.Tick);
        }

        Assert.Equal(Enumerable.Range(1, total), ticks);
    }

    [Fact]
    public void CaptureOn_HoldsAtListedTickUntilRendered_CapturesThatTicksDrawList()
    {
        var schedule = new CaptureSchedule([3, 5]);
        var loop = BuildCapturing(schedule);
        var captured = new List<(int[] Ticks, float[] Draw)>();

        // Every frame would run 2 steps.
        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(2, loop.Tick);
        Render(loop, schedule, captured);
        Assert.Empty(captured);

        // Step 3 is listed: the second step of this frame is held back.
        Assert.Equal(1, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(3, loop.Tick);
        Assert.True(schedule.AwaitingRender);

        // No render yet (e.g. a slow or hidden window): no step runs.
        Assert.Equal(0, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(3, loop.Tick);

        Render(loop, schedule, captured);
        Assert.False(schedule.AwaitingRender);

        // Steps 4 and 5; 5 is listed and is the frame's last step.
        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(5, loop.Tick);
        Assert.Equal(0, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(5, loop.Tick);
        Render(loop, schedule, captured);

        Assert.Equal(2, loop.Frame(2f / 60f, NoInput));
        Assert.Equal(7, loop.Tick);
        Render(loop, schedule, captured);

        Assert.Equal(2, captured.Count);
        Assert.Equal(new[] { 3 }, captured[0].Ticks);
        Assert.Equal(new[] { 3f }, captured[0].Draw);
        Assert.Equal(new[] { 5 }, captured[1].Ticks);
        Assert.Equal(new[] { 5f }, captured[1].Draw);
    }

    [Fact]
    public void CaptureOff_SameFramesRunExactlyAsWithoutHold()
    {
        var dts = new[] { 2f / 60f, 2f / 60f, 0f, 2f / 60f, 0.1f, 0.005f, 0.03f, 2f / 60f };

        var (plain, _, plainTicks) = Build(new StepScene("A", []));
        var off = new CaptureSchedule([]);
        var offTicks = new List<int>();
        var manager = new SceneManager([new StepScene("A", [])]);
        manager.Start();
        var held = new GameLoop(
            manager, new SoundManager(new FakeSoundBackend()), new GameCamera(), new StepInput([]),
            t => { off.OnTick(t); offTicks.Add(t); }, () => off.AwaitingRender);

        var plainSteps = dts.Select(dt => plain.Frame(dt, NoInput)).ToArray();
        var heldSteps = dts.Select(dt => held.Frame(dt, NoInput)).ToArray();

        Assert.Equal(new[] { 2, 2, 0, 2, 6, 0, 2, 2 }, plainSteps);
        Assert.Equal(plainSteps, heldSteps);
        Assert.Equal(plain.Tick, held.Tick);
        Assert.Equal(plainTicks, offTicks);
        Assert.False(off.AwaitingRender);
    }
}
