using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;

namespace YappyBirthday.Tests;

/// <summary><see cref="YappyApp.SampleInput"/>: yak2d's mouse members to a <see cref="FrameInput"/>, over <see cref="FakeInput"/>.</summary>
public class SampleInputTests
{
    private static bool[] Buttons(FrameInput f) =>
        [f.LeftPressed, f.LeftReleased, f.LeftHeld, f.RightPressed, f.RightReleased, f.RightHeld];

    [Fact]
    public void NothingPressed_AllButtonsFalse_PositionAndOverWindowPassThrough()
    {
        var (input, fake) = FakeInput.Create();
        fake.Position = new Vector2(12f, 34f);
        fake.OverWindow = true;

        var f = YappyApp.SampleInput(input);

        Assert.All(Buttons(f), b => Assert.False(b));
        Assert.Equal(new Vector2(12f, 34f), f.MousePosition);
        Assert.True(f.MouseOverWindow);

        fake.OverWindow = false;
        Assert.False(YappyApp.SampleInput(input).MouseOverWindow);
    }

    [Fact]
    public void LeftPress_Held_Release_MapToLeftFields()
    {
        var (input, fake) = FakeInput.Create();

        fake.ClearButtons();
        fake.LeftPressed = true;
        Assert.Equal(new[] { true, false, false, false, false, false }, Buttons(YappyApp.SampleInput(input)));

        fake.ClearButtons();
        fake.LeftHeld = true;
        Assert.Equal(new[] { false, false, true, false, false, false }, Buttons(YappyApp.SampleInput(input)));

        fake.ClearButtons();
        fake.LeftReleased = true;
        Assert.Equal(new[] { false, true, false, false, false, false }, Buttons(YappyApp.SampleInput(input)));
    }

    [Fact]
    public void RightPress_Held_Release_MapToRightFields()
    {
        var (input, fake) = FakeInput.Create();

        fake.ClearButtons();
        fake.RightPressed = true;
        Assert.Equal(new[] { false, false, false, true, false, false }, Buttons(YappyApp.SampleInput(input)));

        fake.ClearButtons();
        fake.RightHeld = true;
        Assert.Equal(new[] { false, false, false, false, false, true }, Buttons(YappyApp.SampleInput(input)));

        fake.ClearButtons();
        fake.RightReleased = true;
        Assert.Equal(new[] { false, false, false, false, true, false }, Buttons(YappyApp.SampleInput(input)));
    }

    /// <summary>
    /// The real app's path for a bow shot: yak2d flags → <see cref="YappyApp.SampleInput"/> → <see cref="StepInput"/>
    /// → <see cref="GameScene"/>. The scene reaches tutorial_target_practice as in the P4a tests (a left release at
    /// step 730, the stage changes at 790); then the left button is pressed on frame 791, held for the next 59 and
    /// released on the 60th (851) with the mouse over the window at (780, 270).
    /// The previous SampleInput hard-coded LeftPressed: false and LeftHeld: false, so these same frames never set
    /// LeftPressed: Superbrown.IsDrawing stayed false, the release fired nothing and bow_release never played; only
    /// release edges reached the scene.
    /// </summary>
    [Fact]
    public void TutorialTargetPractice_PressHoldRelease_FromSampleInput_FiresOneArrow()
    {
        var backend = new FakeSoundBackend();
        var sound = new SoundManager(backend);
        SoundTable.LoadAll(sound, "/any");
        var sprites = new SpriteBatch(GameFonts.Load(AppContext.BaseDirectory));
        var camera = new GameCamera();
        var party = new PartyScene(sound, sprites, new Random(31337), new InstantOpenCodeChecker());
        var game = new GameScene(camera, sound, sprites, new Random(31337), party);
        var scenes = new SceneManager([game, party]);
        var stepInput = new StepInput();
        var (input, fake) = FakeInput.Create();
        game.Enter();

        for (var n = 1; n <= 852; n++)
        {
            fake.ClearButtons();
            if (n == 730)
            {
                fake.LeftReleased = true;
            }

            if (n >= 791)
            {
                fake.Position = new Vector2(780f, 270f);
                fake.OverWindow = true;
            }

            if (n == 791)
            {
                fake.LeftPressed = true;
                fake.LeftHeld = true;
            }
            else if (n > 791 && n <= 850)
            {
                fake.LeftHeld = true;
            }
            else if (n == 851)
            {
                fake.LeftReleased = true;
            }

            camera.Reset();
            stepInput.Frame(YappyApp.SampleInput(input));
            var state = stepInput.Consume(n);
            game.Update(new StepContext(state, new StepDrawList(), scenes));
            sound.Update(FixedStepClock.StepSeconds);
            scenes.ApplyPendingChange();

            if (n == 790)
            {
                Assert.Equal(GameStage.TutorialTargetPractice, game.Stage);
            }

            if (n == 791)
            {
                Assert.True(game.Superbrown.IsDrawing);
            }

            if (n == 851)
            {
                Assert.Equal(SuperbrownState.Firing, game.Superbrown.State);
                Assert.Equal(0, backend.PlayCount("bow_release"));
                Assert.All(game.Arrows.Arrows, a => Assert.False(a.Active));
            }
        }

        Assert.Equal(1, backend.PlayCount("bow_release"));
        Assert.Single(game.Arrows.Arrows, a => a.Active);
    }
}
