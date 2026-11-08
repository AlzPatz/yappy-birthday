using Yak2D;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;
using YappyBirthday.Scenes;
using YappyBirthday.Tools;

namespace YappyBirthday;

/// <summary>
/// The yak2d application shell: 800×600 virtual resolution, black clear, a fixed 60 Hz logic step
/// in the original update order (<see cref="GameLoop"/>), the last step's draw list redrawn every frame. The scenes are
/// ClickToPlay → Start → Game → Party and the app starts on ClickToPlay. Tab cycling and the debug Smoke scene exist
/// only with <c>YAPPY_DEBUG=1</c> (<see cref="DebugSettings"/>). If the audio device can't start, the game runs
/// silent (<see cref="SoundStartup"/>).
/// The window is resizable and the 800×600 picture is scaled into it "sharp bilinear", keeping 4:3 with black bars
/// (<see cref="WindowLayout"/>). F11 or Alt+Enter toggles borderless fullscreen and Esc leaves it
/// (<see cref="NextDisplayState"/>). At start the window grows to the largest whole multiple of 800×600 that fits the
/// monitor's usable area. In a check run (<see cref="WindowSettings.CheckMode"/>) the window stays 800×600 and the
/// fullscreen keys are off. Nothing is remembered between runs.
/// </summary>
public sealed class YappyApp : IApplication
{
    // graphics.js:110 clears to black; the 0.05 grey CRT variant is unused because the CRT effect is off.
    private static readonly Colour ClearColour = new(0f, 0f, 0f, 1f);

    private readonly GameCamera _gameCamera = new();

    private readonly DebugSettings _debug = DebugSettings.FromEnvironment();
    private readonly WindowSettings _window = WindowSettings.FromEnvironment();

    private SoundStartup _audio = null!;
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
    // The scene is drawn here at 800x600 (Point sampler) and capture reads it back from here. It is then copied
    // nearest-pixel into _prescaled (800N x 600N, Linear sampler), and _prescaled is copied bilinear into the centred
    // 4:3 _letterbox viewport of the window: "sharp bilinear". The sampler used by a Copy is the source's.
    private IRenderTarget _offscreen = null!;
    private IRenderTarget _prescaled = null!;
    private IViewport _letterbox = null!;
    private WindowLayout _layout = WindowLayout.Fit((int)CoordinateHelper.Width, (int)CoordinateHelper.Height);
    // Set when the swapchain is re-created (or resources are made), so PreDrawing rebuilds the viewport.
    private bool _layoutStale;
    // The default size is applied once; a repeated CreateResources must not undo a size the user has chosen since.
    private bool _defaultSizeApplied;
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
    // The original page title (index.html:3).
    public const string WindowTitle = "Yap-py Birthday!";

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
        WindowTitle = YappyApp.WindowTitle,
        // StartupConfig.WindowWidth/WindowHeight are int (CS0266 from the first check run).
        WindowWidth = (int)CoordinateHelper.Width,
        WindowHeight = (int)CoordinateHelper.Height,
        // The start size stays 800x600; CreateResources grows it to the default size outside check runs.
        WindowIsResizable = true,
        // Assets are linked into the output under assets/ by the csproj.
        TextureFolderRootName = TextureFolderRoot,
        FontFolder = YappyApp.FontFolder,
    };

    public void OnStartup()
    {
        // No audio device: one line on stderr and a silent backend for the session.
        _audio = SoundStartup.Create(MiniAudioBackend.InitializeContext, () => new MiniAudioBackend(), Console.Error);

        _sound = new SoundManager(_audio.Backend);
        // Every sound in game.js:58-79, with its loop flag and volume; a file that fails is logged and skipped.
        SoundTable.LoadAll(_sound, AppContext.BaseDirectory, Console.Error);

        _fonts = GameFonts.Load(AppContext.BaseDirectory);
        _sprites = new SpriteBatch(_fonts);

        // Unseeded, as Math.random was.
        _random = new Random();
        _scenes = new SceneManager(CreateScenes(_sound, _sprites, _gameCamera, _random, _debug.Enabled));
        var input = new StepInput(AutoclickSettings.FromEnvironment().Ticks, InputScriptSettings.FromEnvironment().Events);
        // While a listed tick awaits its read-back no step runs, so tick_N.png is step N's draw list.
        _loop = new GameLoop(
            _scenes, _sound, _gameCamera, input, _capture.OnTick, () => _capture.AwaitingRender);
    }

    /// <summary>
    /// The scenes in Tab order: ClickToPlay (first, so the app starts there), Start, Game, Party, and, only when
    /// <paramref name="includeDebugScenes"/> (<c>YAPPY_DEBUG=1</c>), the P1/P2 debug scene Smoke last. The Party gets
    /// the real <see cref="FileCodeChecker"/> (P5b), which opens the encrypted message at
    /// <see cref="FileCodeChecker.DefaultPath"/> or, without that file, a placeholder message.
    /// </summary>
    public static IReadOnlyList<IScene> CreateScenes(
        SoundManager sound, SpriteBatch sprites, GameCamera camera, Random random, bool includeDebugScenes)
    {
        var party = new PartyScene(sound, sprites, random, new FileCodeChecker(FileCodeChecker.DefaultPath));
        var game = new GameScene(camera, sound, sprites, random, party);
        var start = new StartScene(camera, sound, random, sprites, game);
        var scenes = new List<IScene>
        {
            new ClickToPlayScene(camera, start),
            start,
            game,
            party,
        };

        if (includeDebugScenes)
        {
            scenes.Add(new SmokeScene(sound, sprites));
        }

        return scenes;
    }

    /// <summary>
    /// One update's mouse input: every button field comes from yak2d's per-update flags; <see cref="StepInput"/>
    /// latches the edges between steps. The real mouse is mapped from window pixels to game pixels through the
    /// letterbox (<see cref="WindowLayout.WindowToGame"/>); a pointer in a black bar is "not over the window" (not
    /// clamped, 6a78f16a), so a click there is ignored like a click outside the window.
    /// </summary>
    public static FrameInput SampleInput(IInput input, WindowLayout layout)
    {
        var (game, inside) = layout.WindowToGame(input.MousePosition);
        return new FrameInput(
            LeftPressed: input.WasMousePressedThisFrame(MouseButton.Left),
            LeftReleased: input.WasMouseReleasedThisFrame(MouseButton.Left),
            LeftHeld: input.IsMouseCurrentlyPressed(MouseButton.Left),
            RightPressed: input.WasMousePressedThisFrame(MouseButton.Right),
            RightReleased: input.WasMouseReleasedThisFrame(MouseButton.Right),
            RightHeld: input.IsMouseCurrentlyPressed(MouseButton.Right),
            MousePosition: game,
            MouseOverWindow: input.IsMouseOverWindow && inside);
    }

    /// <summary>
    /// The fullscreen keys (6a78f16a): F11 released, or Enter released while either Alt is held, toggles between
    /// borderless fullscreen and <see cref="DisplayState.Normal"/>; Esc released in borderless fullscreen goes back to
    /// Normal. Anything else, or a check run, gives null (no change). Exclusive fullscreen is never chosen.
    /// </summary>
    public static DisplayState? NextDisplayState(
        DisplayState current, bool f11Released, bool enterReleased, bool altHeld, bool escReleased, bool checkMode)
    {
        if (checkMode)
        {
            return null;
        }

        if (f11Released || (enterReleased && altHeld))
        {
            return current == DisplayState.BorderlessFullScreen ? DisplayState.Normal : DisplayState.BorderlessFullScreen;
        }

        if (escReleased && current == DisplayState.BorderlessFullScreen)
        {
            return DisplayState.Normal;
        }

        return null;
    }

    /// <summary>
    /// Debug keys: a Tab release cycles the scenes, only with <c>YAPPY_DEBUG=1</c>. The skip is a hard audio cut:
    /// every sound and fade is stopped before the next scene's <c>Enter</c> can start its own sounds.
    /// </summary>
    public static void HandleDebugKeys(bool debugEnabled, bool tabReleased, SceneManager scenes, SoundManager sound)
    {
        if (debugEnabled && tabReleased)
        {
            sound.StopAll();
            scenes.Cycle();
        }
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
        _prescaled = services.Surfaces.CreateRenderTarget(
            (uint)_layout.IntermediateWidth, (uint)_layout.IntermediateHeight, false, SamplerType.Linear, 1);
        _letterbox = services.Stages.CreateViewport((uint)_layout.X, (uint)_layout.Y, (uint)_layout.W, (uint)_layout.H);
        _layoutStale = true;
        _capture.CreateResources(services);

        // Default size: the largest whole multiple of 800x600 that fits the monitor's usable area, once, never in a
        // check run. If the monitor can't be queried the window stays 800x600. Nothing is written to disk.
        if (!_window.CheckMode && !_defaultSizeApplied)
        {
            _defaultSizeApplied = true;
            SetMinimumWindowSize();
            var display = services.Display;
            var bounds = UsableBoundsForWindow(
                display.WindowPositionX,
                display.WindowPositionY,
                (int)display.WindowResolutionWidth,
                (int)display.WindowResolutionHeight);
            if (bounds is { } b)
            {
                var n = WindowLayout.DefaultScale(b.W, b.H);
                var w = (int)CoordinateHelper.Width * n;
                var h = (int)CoordinateHelper.Height * n;
                display.SetWindowResolution((uint)w, (uint)h);
                // Under Wayland the compositor may ignore the position.
                display.WindowPositionX = b.X + ((b.W - w) / 2);
                display.WindowPositionY = b.Y + ((b.H - h) / 2);
            }
        }

        if (!_scenes.Started)
        {
            _scenes.Start();
        }

        return true;
    }

    /// <summary>
    /// Sets the SDL window's minimum size to <see cref="WindowLayout.MinWindowWidth"/>×<see cref="WindowLayout.MinWindowHeight"/>
    /// in SDL window units (yak2d has no window-size API), so a corner drag can't shrink the window to nothing.
    /// SDL numbers windows from 1 and this app has one, so the first non-null window for ids 1..8 is used. Called only
    /// from <see cref="CreateResources"/>, after the window exists. Any failure (no window, exception) is silent: the
    /// game then runs without a minimum. The default size is never below the minimum (DefaultScale is at least 1, so
    /// at least 800×600), so it needs no clamp.
    /// </summary>
    private static unsafe void SetMinimumWindowSize()
    {
        try
        {
            var sdl = global::Silk.NET.SDL.SdlProvider.SDL.Value;
            for (uint id = 1; id <= 8; id++)
            {
                var window = sdl.GetWindowFromID(id);
                if (window != null)
                {
                    sdl.SetWindowMinimumSize(window, WindowLayout.MinWindowWidth, WindowLayout.MinWindowHeight);
                    return;
                }
            }
        }
        catch
        {
            // Silent by design: no minimum size.
        }
    }

    /// <summary>
    /// The usable area of the monitor holding the window's centre, else display 0, from SDL (yak2d has no
    /// monitor API), in the SDL/X11 window's own pixel units (under Wayland via Xwayland that is Xwayland's scaled
    /// space, not the panel's pixels), clamped to that monitor's bounds by <see cref="WindowLayout.ClampToDisplay"/>. Called only from <see cref="CreateResources"/>, after the
    /// window exists. Any failure or exception gives null.
    /// </summary>
    private static (int X, int Y, int W, int H)? UsableBoundsForWindow(int windowX, int windowY, int windowW, int windowH)
    {
        try
        {
            var sdl = global::Silk.NET.SDL.SdlProvider.SDL.Value;
            var count = sdl.GetNumVideoDisplays();
            if (count < 1)
            {
                return null;
            }

            var cx = windowX + (windowW / 2);
            var cy = windowY + (windowH / 2);
            var chosen = 0;
            for (var i = 0; i < count; i++)
            {
                var rect = default(global::Silk.NET.Maths.Rectangle<int>);
                if (sdl.GetDisplayBounds(i, ref rect) == 0
                    && cx >= rect.Origin.X && cx < rect.Origin.X + rect.Size.X
                    && cy >= rect.Origin.Y && cy < rect.Origin.Y + rect.Size.Y)
                {
                    chosen = i;
                    break;
                }
            }

            var usable = default(global::Silk.NET.Maths.Rectangle<int>);
            if (sdl.GetDisplayUsableBounds(chosen, ref usable) != 0)
            {
                return null;
            }

            var bounds = default(global::Silk.NET.Maths.Rectangle<int>);
            if (sdl.GetDisplayBounds(chosen, ref bounds) != 0)
            {
                return null;
            }

            // Under X11 the usable area can span every monitor; keep only the chosen display's part of it.
            return WindowLayout.ClampToDisplay(
                (usable.Origin.X, usable.Origin.Y, usable.Size.X, usable.Size.Y),
                (bounds.Origin.X, bounds.Origin.Y, bounds.Size.X, bounds.Size.Y));
        }
        catch
        {
            return null;
        }
    }

    public void ProcessMessage(FrameworkMessage msg, IServices services)
    {
        // yak2d resizes the swapchain itself after a resize or display-state change; rebuild the letterbox for it.
        if (msg == FrameworkMessage.SwapChainFramebufferReCreated)
        {
            _layoutStale = true;
        }
    }

    public bool Update(IServices services, float timeSinceLastUpdateSeconds)
    {
        // MiniAudioEx requires AudioContext.Update() every frame (skipped when the device didn't start).
        _audio.Update(MiniAudioBackend.UpdateContext);

        // Whole fixed steps in the original order (logicObject.js:22-25); see GameLoop.
        _loop.Frame(timeSinceLastUpdateSeconds, SampleInput(services.Input, _layout));

        // Debug: cycle scenes (YAPPY_DEBUG=1 only).
        HandleDebugKeys(_debug.Enabled, services.Input.WasKeyReleasedThisFrame(KeyCode.Tab), _scenes, _sound);

        // F11 / Alt+Enter / Esc: borderless fullscreen (off in check runs).
        var input = services.Input;
        var next = NextDisplayState(
            services.Display.DisplayState,
            input.WasKeyReleasedThisFrame(KeyCode.F11),
            input.WasKeyReleasedThisFrame(KeyCode.Enter),
            input.IsKeyCurrentlyPressed(KeyCode.AltLeft) || input.IsKeyCurrentlyPressed(KeyCode.AltRight),
            input.WasKeyReleasedThisFrame(KeyCode.Escape),
            _window.CheckMode);
        if (next is { } state)
        {
            services.Display.SetDisplayState(state);
        }

        // False ends the yak2d loop: only once the last capture is written and YAPPY_SHOT_EXIT=1.
        return !_capture.ExitRequested;
    }

    public void PreDrawing(IServices services, float timeSinceLastDrawSeconds, float timeSinceLastUpdateSeconds)
    {
        // Refit the letterbox when the window size changed or the swapchain was re-created; the prescale target is
        // rebuilt only when its whole-number multiple N changes. The camera and _offscreen stay 800x600.
        var w = (int)services.Display.WindowResolutionWidth;
        var h = (int)services.Display.WindowResolutionHeight;
        if (_layoutStale || w != _layout.WindowWidth || h != _layout.WindowHeight)
        {
            var next = WindowLayout.Fit(w, h);
            services.Stages.DestroyViewport(_letterbox);
            _letterbox = services.Stages.CreateViewport((uint)next.X, (uint)next.Y, (uint)next.W, (uint)next.H);
            if (next.N != _layout.N)
            {
                services.Surfaces.DestroySurface(_prescaled);
                _prescaled = services.Surfaces.CreateRenderTarget(
                    (uint)next.IntermediateWidth, (uint)next.IntermediateHeight, false, SamplerType.Linear, 1);
            }

            _layout = next;
            _layoutStale = false;
        }

        // The render camera (graphics.camera_x/y) as the drawn list's step left it; GUI (screen-space) quads ignore it.
        services.Cameras.SetCamera2DFocusAndZoom(_camera, _loop.Requests.CameraPosition, 1f);
    }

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
        // Capture reads the 800x600 _offscreen, before the window copies, so shots stay 800x600.
        _capture.Rendering(queue, _offscreen);
        // The window isn't auto-cleared: clear it so the bars are black.
        queue.ClearColour(windowRenderTarget, ClearColour);
        // Point sampler: nearest-pixel whole-number upscale to 800N x 600N.
        queue.Copy(_offscreen, _prescaled);
        // Linear sampler: bilinear into the centred 4:3 viewport.
        queue.SetViewport(_letterbox);
        queue.Copy(_prescaled, windowRenderTarget);
        queue.RemoveViewport();
    }

    public void Shutdown()
    {
        _audio.Shutdown(MiniAudioBackend.DeinitializeContext);
    }
}
