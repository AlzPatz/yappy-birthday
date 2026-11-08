using YappyBirthday.Audio;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Engine;

/// <summary>
/// The fixed 60 Hz step loop, without yak2d. Per step, in the original order (<c>logicObject.js:22-25</c>): camera
/// bounds, the step's input, a fresh draw list, the scene's Update, the sound fades, then any scene change the step
/// asked for (<c>logicObject.js:37-42</c>: the new scene's first Update is the next step), then the tick.
/// </summary>
public sealed class GameLoop(
    SceneManager scenes, SoundManager sound, GameCamera camera, StepInput input, Action<int>? onTick = null)
{
    private readonly FixedStepClock _clock = new();

    /// <summary>The draw requests of the last step that ran; replayed every frame.</summary>
    public StepDrawList Requests { get; } = new();

    /// <summary>Completed fixed steps; tick N is the state after N steps.</summary>
    public int Tick { get; private set; }

    /// <summary>Feeds one engine frame and runs the whole steps it makes. Returns the number of steps run.</summary>
    public int Frame(float dtSeconds, FrameInput frameInput)
    {
        input.Frame(frameInput);
        var steps = _clock.Advance(dtSeconds);
        for (var i = 0; i < steps; i++)
        {
            camera.Reset();
            // The step is numbered by the tick it completes.
            var state = input.Consume(Tick + 1);
            Requests.Clear();
            scenes.Current.Update(new StepContext(state, Requests, scenes));
            sound.Update(FixedStepClock.StepSeconds);
            scenes.ApplyPendingChange();
            Tick++;
            onTick?.Invoke(Tick);
        }

        return steps;
    }
}
