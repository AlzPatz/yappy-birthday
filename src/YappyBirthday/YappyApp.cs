using Yak2D;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Tools;

namespace YappyBirthday;

/// <summary>
/// The yak2d application shell: 800×600 window and virtual resolution, black clear, a fixed 60 Hz logic step
/// in the original update order, Tab to cycle scenes (Smoke → Start → Game → Party → Smoke).
/// </summary>
public sealed class YappyApp : IApplication
{
    // graphics.js:110 clears to black; the 0.05 grey CRT variant is unused because the CRT effect is off.
    private static readonly Colour ClearColour = new(0f, 0f, 0f, 1f);

    private readonly FixedStepClock _clock = new();
    private readonly GameCamera _gameCamera = new();

    private SoundManager _sound = null!;
    private SceneManager _scenes = null!;
    private IDrawStage _stage = null!;
    private ICamera2D _camera = null!;
    private ITexture _targetTexture = null!;
    private IFont _font = null!;
    private IReadOnlyDictionary<string, BitmapFont> _fonts = null!;
    private SpriteBatch _sprites = null!;
    private Yak2DSpriteRenderer _renderer = null!;
    // The scene is drawn here at 800x600, then copied 1:1 to the window, so frames can be read back for capture.
    private IRenderTarget _offscreen = null!;
    private readonly FrameCapture _capture = new(CaptureSettings.FromEnvironment());
    // Completed fixed steps; tick N is the state after N steps (tick 60 = one second of logic).
    private int _tick;

    // Asset locations, relative to the current directory (Program.cs sets it to AppContext.BaseDirectory).
    // Shared with AssetPathTests, which checks them against the build output.
    public const string TextureFolderRoot = "assets/textures";
    public const string FontFolder = "assets/fonts";
    public const string TargetTextureName = "target";
    // yak2d's font base folder is everything before the last '/' of "<FontFolder>/<name>", and page pngs are
    // loaded from there; the csproj puts the BubbleGum files in assets/fonts/bubblegum/, so the name needs the folder.
    public const string FontName = "bubblegum/bubblegum";

    private static string AudioPath(string relative) =>
        Path.Combine(AppContext.BaseDirectory, "assets", "audio", relative);

    public StartupConfig Configure() => CreateStartupConfig();

    // Static so StartupConfigTests can check it without a window.
    public static StartupConfig CreateStartupConfig() => new()
    {
        // Do not remove the update-period settings below. With UpdatePeriodType and
        // FixedOrSmallestUpdateTimeStepInSeconds left at their C# defaults, yak2d calls Update with
        // timeSinceLastUpdateSeconds = 0 every time (measured 2026-11-08). FixedStepClock.Advance(0) then
        // returns 0 steps, so no scene logic runs and the tick counter (and frame capture) never moves.
        // A fixed 1/60 s period gives dt = 1/60 per Update, which is exactly one FixedStepClock step.
        UpdatePeriodType = UpdatePeriod.Fixed,
        FixedOrSmallestUpdateTimeStepInSeconds = 1f / 60f,
        ProcessFractionalUpdatesBeforeDraw = false,
        RequireAtleastOneUpdatePerDraw = false,
        SyncToVerticalBlank = true,
        FpsCalculationUpdatePeriod = 1f,
        WindowTitle = "Yappy Birthday",
        // StartupConfig.WindowWidth/WindowHeight are int (CS0266 from the first check run).
        WindowWidth = (int)CoordinateHelper.Width,
        WindowHeight = (int)CoordinateHelper.Height,
        // Assets are linked into the output under assets/ by the csproj.
        TextureFolderRootName = TextureFolderRoot,
        FontFolder = YappyApp.FontFolder,
    };

    public void OnStartup()
    {
        MiniAudioBackend.InitializeContext();

        _sound = new SoundManager(new MiniAudioBackend());
        // Volumes and loop flags from game.js:60,75.
        _sound.Load("bbboys", AudioPath(Path.Combine("music", "bbboys.mp3")), loop: true, volume: 0.7f);
        _sound.Load("pop", AudioPath(Path.Combine("fx", "pop.wav")), loop: false, volume: 1.0f);

        _fonts = GameFonts.Load(AppContext.BaseDirectory);
        _sprites = new SpriteBatch(_fonts);

        _scenes = new SceneManager(
        [
            new SmokeScene(_sound, _sprites),
            new StartScene(),
            new GameScene(),
            new PartyScene(),
        ]);
    }

    public bool CreateResources(IServices services)
    {
        _targetTexture = services.Surfaces.LoadTexture(TargetTextureName, AssetSourceEnum.File);
        _font = services.Fonts.LoadFont(FontName, AssetSourceEnum.File);
        _renderer = new Yak2DSpriteRenderer();
        _renderer.LoadTextures(services.Surfaces, TextureFolderRoot);
        _stage = services.Stages.CreateDrawStage();
        // Virtual resolution 800x600, zoom 1: yak2d world/screen then matches the game's world pixels.
        _camera = services.Cameras.CreateCamera2D((uint)CoordinateHelper.Width, (uint)CoordinateHelper.Height, 1f);
        _offscreen = services.Surfaces.CreateRenderTarget(
            (uint)CoordinateHelper.Width, (uint)CoordinateHelper.Height, false, SamplerType.Point, 1);
        _capture.CreateResources(services);

        if (!_scenes.Started)
        {
            _scenes.Start();
        }

        return true;
    }

    public void ProcessMessage(FrameworkMessage msg, IServices services) { }

    public bool Update(IServices services, float timeSinceLastUpdateSeconds)
    {
        // MiniAudioEx requires AudioContext.Update() every frame.
        MiniAudioBackend.UpdateContext();

        var steps = _clock.Advance(timeSinceLastUpdateSeconds);
        for (var i = 0; i < steps; i++)
        {
            // Original order (logicObject.js:22-25): camera bounds first, then scene logic; fades advance after.
            _gameCamera.Reset();
            _scenes.Current.Update();
            _sound.Update(FixedStepClock.StepSeconds);
            _tick++;
            _capture.OnTick(_tick);
        }

        // Debug: cycle scenes.
        if (services.Input.WasKeyReleasedThisFrame(KeyCode.Tab))
        {
            _scenes.Cycle();
        }

        // False ends the yak2d loop: only once the last capture is written and YAPPY_SHOT_EXIT=1.
        return !_capture.ExitRequested;
    }

    public void PreDrawing(IServices services, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds) { }

    public void Drawing(
        IDrawing drawing,
        IFps fps,
        IInput input,
        ICoordinateTransforms transforms,
        float timeSinceLastDrawSeconds,
        float timeSinceLastUpdateSeconds)
    {
        _scenes.Current.Draw(new SceneDrawContext(drawing, input, _stage, _targetTexture, _font, _sound));
        // The scene's sprite and text requests, sorted and given unique depths, go out after it has drawn.
        _renderer.Submit(drawing, _stage, _sprites.Flush());
    }

    public void Rendering(IRenderQueue queue, IRenderTarget windowRenderTarget)
    {
        queue.ClearColour(_offscreen, ClearColour);
        queue.ClearDepth(_offscreen);
        queue.Draw(_stage, _camera, _offscreen);
        _capture.Rendering(queue, _offscreen);
        queue.Copy(_offscreen, windowRenderTarget);
    }

    public void Shutdown()
    {
        MiniAudioBackend.DeinitializeContext();
    }
}
