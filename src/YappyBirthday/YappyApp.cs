using Yak2D;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Tools;

namespace YappyBirthday;

/// <summary>
/// The yak2d application shell: 800×600 window and virtual resolution, black clear, a fixed 60 Hz logic step
/// in the original update order (<see cref="GameLoop"/>), the last step's draw list redrawn every frame, Tab to
/// cycle scenes (ClickToPlay → Start → Game → Party → Smoke → ClickToPlay). The app starts on ClickToPlay.
/// </summary>
public sealed class YappyApp : IApplication
{
    // graphics.js:110 clears to black; the 0.05 grey CRT variant is unused because the CRT effect is off.
    private static readonly Colour ClearColour = new(0f, 0f, 0f, 1f);

    private readonly GameCamera _gameCamera = new();

    private SoundManager _sound = null!;
    private SceneManager _scenes = null!;
    private GameLoop _loop = null!;
    private Random _random = null!;
    private IDrawStage _stage = null!;
    private ICamera2D _camera = null!;
    private ITexture _targetTexture = null!;
    private IFont _font = null!;
    private IReadOnlyDictionary<string, BitmapFont> _fonts = null!;
    private SpriteBatch _sprites = null!;
    private Yak2DSpriteRenderer _renderer = null!;
    // The scene is drawn here at 800x600, then copied 1:1 to the window, so frames can be read back for capture.
    private IRenderTarget _offscreen = null!;
    // GameLoop.Tick counts completed fixed steps; tick N is the state after N steps (tick 60 = one second of logic).
    private readonly FrameCapture _capture = new(CaptureSettings.FromEnvironment());

    // Asset locations, relative to the current directory (Program.cs sets it to AppContext.BaseDirectory).
    // Shared with AssetPathTests, which checks them against the build output.
    public const string TextureFolderRoot = "assets/textures";
    public const string FontFolder = "assets/fonts";
    public const string TargetTextureName = "target";
    // yak2d's font base folder is everything before the last '/' of "<FontFolder>/<name>", and page pngs are
    // loaded from there; the csproj puts the BubbleGum files in assets/fonts/bubblegum/, so the name needs the folder.
    public const string FontName = "bubblegum/bubblegum";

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
        // Every sound in game.js:58-79, with its loop flag and volume.
        SoundTable.LoadAll(_sound, AppContext.BaseDirectory);

        _fonts = GameFonts.Load(AppContext.BaseDirectory);
        _sprites = new SpriteBatch(_fonts);

        // Unseeded, as Math.random was.
        _random = new Random();
        _scenes = new SceneManager(CreateScenes(_sound, _sprites, _gameCamera, _random));
        var input = new StepInput(AutoclickSettings.FromEnvironment().Ticks, InputScriptSettings.FromEnvironment().Events);
        // While a listed tick awaits its read-back no step runs, so tick_N.png is step N's draw list.
        _loop = new GameLoop(
            _scenes, _sound, _gameCamera, input, _capture.OnTick, () => _capture.AwaitingRender);
    }

    /// <summary>
    /// The scenes in Tab order: ClickToPlay (first, so the app starts there), Start, Game, Party, then the P1/P2
    /// debug scene Smoke (Tab only). The Party gets the real <see cref="FileCodeChecker"/> (P5b), which opens the
    /// encrypted message at <see cref="FileCodeChecker.DefaultPath"/> or, without that file, a placeholder message.
    /// </summary>
    public static IReadOnlyList<IScene> CreateScenes(
        SoundManager sound, SpriteBatch sprites, GameCamera camera, Random random)
    {
        var party = new PartyScene(sound, sprites, random, new FileCodeChecker(FileCodeChecker.DefaultPath));
        var game = new GameScene(camera, sound, sprites, random, party);
        var start = new StartScene(camera, sound, random, sprites, game);
        return
        [
            new ClickToPlayScene(camera, start),
            start,
            game,
            party,
            new SmokeScene(sound, sprites),
        ];
    }

    // Pressed/held are wired once yak2d's member names for them are confirmed; only the release edges, the position
    // and the over-window flag are fed today (YAPPY_INPUT_SCRIPT can script presses).
    private static FrameInput SampleInput(IInput input) => new(
        LeftPressed: false,
        LeftReleased: input.WasMouseReleasedThisFrame(MouseButton.Left),
        LeftHeld: false,
        RightPressed: false,
        RightReleased: input.WasMouseReleasedThisFrame(MouseButton.Right),
        RightHeld: false,
        MousePosition: input.MousePosition,
        MouseOverWindow: input.IsMouseOverWindow);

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

        // Whole fixed steps in the original order (logicObject.js:22-25); see GameLoop.
        _loop.Frame(timeSinceLastUpdateSeconds, SampleInput(services.Input));

        // Debug: cycle scenes.
        if (services.Input.WasKeyReleasedThisFrame(KeyCode.Tab))
        {
            _scenes.Cycle();
        }

        // False ends the yak2d loop: only once the last capture is written and YAPPY_SHOT_EXIT=1.
        return !_capture.ExitRequested;
    }

    // The render camera (graphics.camera_x/y) as the drawn list's step left it; GUI (screen-space) quads ignore it.
    public void PreDrawing(IServices services, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds) =>
        services.Cameras.SetCamera2DFocusAndZoom(_camera, _loop.Requests.CameraPosition, 1f);

    public void Drawing(
        IDrawing drawing,
        IFps fps,
        IInput input,
        ICoordinateTransforms transforms,
        float timeSinceLastDrawSeconds,
        float timeSinceLastUpdateSeconds)
    {
        // The last step's requests, redrawn every frame (a frame with no step draws the same list again).
        _loop.Requests.ReplayInto(_sprites);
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
