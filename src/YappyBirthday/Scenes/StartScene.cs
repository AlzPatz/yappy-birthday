using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// The original <c>sceneStart.js</c>: stage 0 (the colour fade, the face, the shatter), the scrolling background
/// (<c>sceneStart.js:6-124, 324-412</c>), and stage 1, the talking heads with the speech bubble, the music fade and
/// the change to <paramref name="game"/> (<c>:112-119, 126-322, 414-480</c>). Not ported:
/// <c>sfxControl.trigger("sceneStart_Init")</c> (no post effects). <paramref name="sprites"/> is only asked for line
/// widths (<see cref="SpriteBatch.MeasureString"/>).
/// </summary>
public sealed class StartScene(GameCamera camera, SoundManager sound, Random random, SpriteBatch sprites, IScene game)
    : IScene
{
    // mainScreen.js:81-87.
    private const double DurationThCharIn = 1.5;
    private const double DurationSpeech0 = 8.0;
    private const double DurationSpeech1 = 6.0;
    private const double DurationSpeech2 = 8.0;
    private const double DurationSpeech3 = 8.0;
    private const double DurationSpeech4 = 8.0;
    private const double DurationThOutro = 1.0;

    // depth_th_heads (mainScreen.js:20).
    private const float DepthThHeads = 0.6f;

    // init_extra (sceneStart.js:414-429).
    private const double SbW = 262.0;
    private const double SbH = 312.0;
    private const double SbEdgeGap = 25.0;
    private const double SbX = -400.0 + SbEdgeGap + (0.5 * SbW);
    private const double SbFinalY = -300.0 + (0.5 * SbH);
    private const double SbStartY = SbFinalY - (1.2 * SbH);
    private const double CyW = 242.0;
    private const double CyH = 336.0;
    private const double CyX = 400.0 - SbEdgeGap - (0.5 * CyW);
    private const double CyFinalY = -300.0 + (0.5 * CyH);
    private const double CyStartY = CyFinalY - (1.2 * CyH);

    // mainScreen.js:73-79, 17, 8, 54.
    private const double StartDuration = 5.0;
    private const double StartR = 255.0;
    private const double StartG = 192.0;
    private const double StartB = 203.0;
    private const double EndR = 0.0;
    private const double EndG = 0.0;
    private const double EndB = 0.0;
    private const float DepthStartColourRect = 0.2f;
    private const float DepthBgSky = 0.99f;
    private const double BgScrollSpeed = 0.4;

    private bool _changeStage;
    private int _talkingHeadsStage;
    private double _fracBgFade;
    private double _fracPicIn;
    private double _fracShatter;
    private bool _hasCheer;
    private bool _musicStarted;
    private TextureDecimator _decimator = null!;

    // Talking heads (sceneStart.js:65, 147).
    private double _count;
    private SpeechBubbleIntro _bubble = null!;

    // Scrolling background (sceneStart.js:56-63).
    private string _texName = "bg_pink_repeat";
    private double _width;
    private double _height;
    private double _hw;
    private double _hh;
    private double _speed;
    private double _percent;
    private double _dir;

    public string Name => "Start";

    /// <summary>0 is the intro, 1 the talking heads (sceneStart.js:8).</summary>
    public int Stage { get; private set; }

    /// <summary>Seconds into stage 0, clamped to 5 (sceneStart.js:16, 104-106).</summary>
    public double Timer { get; private set; }

    /// <summary>The talking-heads sub-stage 0..8; reset when stage 0 ends (sceneStart.js:108, 126-322).</summary>
    public int TalkingHeadsStage => _talkingHeadsStage;

    /// <summary><c>init</c> (sceneStart.js:6-70).</summary>
    public void Enter()
    {
        Stage = 0;
        _changeStage = false;
        _talkingHeadsStage = 0;
        Timer = 0.0;
        _fracBgFade = 0.333;
        _fracPicIn = 0.5;
        _fracShatter = 1.0;

        // sceneStart.js:24-51: numxdiv 30, numydiv floor(30 · c_height / c_width), centre graphics.camera_x/y.
        var numXDiv = 30;
        _decimator = new TextureDecimator(
            "superbrown_startface",
            camera.Focus.X,
            camera.Focus.Y,
            800f,
            600f,
            0f,
            DepthStartColourRect,
            numXDiv,
            (int)Math.Floor(numXDiv * 600f / 800f),
            1f, 1f, 1f, 1f,
            6,
            1,
            1,
            700f,
            random);

        _texName = "bg_pink_repeat";
        _width = 800;
        _height = 600;
        _hw = 0.5 * _width;
        _hh = 0.5 * _height;
        _speed = BgScrollSpeed;
        _percent = 0.0;
        _dir = 1.0;

        _hasCheer = false;
        _musicStarted = false;

        // sceneStart.js:65: this.txt_bubble = new speechBubbleIntro(...).
        _bubble = new SpeechBubbleIntro(sprites, sound, random);
        _count = 0.0;
    }

    /// <summary><c>update</c> (sceneStart.js:72-124).</summary>
    public void Update(StepContext ctx)
    {
        switch (Stage)
        {
            case 0:
                var fracAll = Timer / StartDuration;
                if (fracAll < _fracBgFade)
                {
                    var fracSection = fracAll / _fracBgFade;
                    UpdateBgFade(ctx.Draw, fracSection);
                }
                else
                {
                    if (fracAll < _fracPicIn)
                    {
                        if (!_hasCheer)
                        {
                            sound.Play("fanfare");
                            _hasCheer = true;
                        }

                        UpdatePicIn(ctx.Draw);
                    }
                    else
                    {
                        var fracSection = (fracAll - _fracPicIn) / (_fracShatter - _fracPicIn);
                        _decimator.DrawAnimation((float)fracSection, ctx.Draw);
                    }
                }

                if (_changeStage)
                {
                    Stage = 1;
                }

                Timer += FixedStepClock.StepSeconds;
                if (Timer > StartDuration)
                {
                    Timer = StartDuration;
                    _changeStage = true;
                    _talkingHeadsStage = 0;
                    // Q18 fix: the JS played toejam_1 here on two consecutive steps; the port plays it once.
                    if (!_musicStarted)
                    {
                        sound.Play("toejam_1");
                        _musicStarted = true;
                    }
                }

                break;
            case 1:
                // The talking heads (sceneStart.js:112-119). toejam_1 is not stopped (:117 is commented out): its
                // fade is still running when the Game starts.
                if (UpdateTalkingHeads(ctx.Draw))
                {
                    ctx.Scenes.ChangeTo(game);
                }

                break;
        }

        UpdateBackground(ctx.Draw);
    }

    /// <summary>
    /// <c>update_talking_heads</c> (sceneStart.js:126-322). Each timed sub-state adds the step to a double count, clamps
    /// it to its duration with &gt;=, and moves on when the count is exactly the duration, as the JS does.
    /// </summary>
    private bool UpdateTalkingHeads(StepDrawList draw)
    {
        double frac;
        switch (_talkingHeadsStage)
        {
            case 0:
                // Set up (sceneStart.js:144-150).
                _talkingHeadsStage = 1;
                _count = 0.0;
                return false;
            case 1:
                // CY in (sceneStart.js:151-167).
                frac = Advance(DurationThCharIn);
                DrawCyIn(draw, frac);
                if (_count == DurationThCharIn)
                {
                    _talkingHeadsStage = 2;
                    _count = 0.0;
                    // sceneStart.js:163.
                    _bubble.Setup(BubbleSide.Right,
                        ["Hey Super Brown!", "Coming to Yaping's Party?", "It's at the Castle", "Everyone is going.."],
                        true);
                }

                return false;
            case 2:
                // CY speech (sceneStart.js:168-182).
                DrawCyIn(draw, 1.0);
                frac = Advance(DurationSpeech0);
                _bubble.Draw(draw, frac);
                if (_count == DurationSpeech0)
                {
                    _talkingHeadsStage = 3;
                    _count = 0.0;
                }

                return false;
            case 3:
                // BR in (sceneStart.js:183-199). The bubble at 1.0 has alpha 0 and is dropped by the batch; kept.
                DrawCyIn(draw, 1.0);
                _bubble.Draw(draw, 1.0);
                frac = Advance(DurationThCharIn);
                DrawBrIn(draw, frac);
                if (_count == DurationThCharIn)
                {
                    _talkingHeadsStage = 4;
                    _count = 0.0;
                    // sceneStart.js:196.
                    _bubble.Setup(BubbleSide.Left,
                        ["GRUMP!", "I forgot to buy a present", "and now I am too scared to go"],
                        true);
                }

                return false;
            case 4:
                // BR speech (sceneStart.js:200-220).
                DrawCyIn(draw, 1.0);
                DrawBrIn(draw, 1.0);
                frac = Advance(DurationSpeech1);
                _bubble.Draw(draw, frac);
                if (_count == DurationSpeech1)
                {
                    _talkingHeadsStage = 5;
                    _count = 0.0;
                    // sceneStart.js:217.
                    _bubble.Setup(BubbleSide.Right,
                        ["Don't worry brown!", "She would love to see you", "But, you could always try", "and win some presents?"],
                        true);
                }

                return false;
            case 5:
                // CY speech (sceneStart.js:221-241).
                DrawCyIn(draw, 1.0);
                DrawBrIn(draw, 1.0);
                frac = Advance(DurationSpeech2);
                _bubble.Draw(draw, frac);
                if (_count == DurationSpeech2)
                {
                    _talkingHeadsStage = 6;
                    _count = 0.0;
                    // sceneStart.js:238.
                    _bubble.Setup(BubbleSide.Left,
                        ["Win Presents?", "Seems quite convenient", "is this a set up?", "Oh, I suppose I could try..."],
                        true);
                }

                return false;
            case 6:
                // BR speech (sceneStart.js:242-261).
                DrawCyIn(draw, 1.0);
                DrawBrIn(draw, 1.0);
                frac = Advance(DurationSpeech3);
                _bubble.Draw(draw, frac);
                if (_count == DurationSpeech3)
                {
                    _talkingHeadsStage = 7;
                    _count = 0.0;
                    // sceneStart.js:258.
                    _bubble.Setup(BubbleSide.Right,
                        ["Sure, you can win presents", "at the archery club", "Good luck Brown", "You Grumpy Idiot!"],
                        true);
                }

                return false;
            case 7:
                // CY speech (sceneStart.js:262-281).
                DrawCyIn(draw, 1.0);
                DrawBrIn(draw, 1.0);
                frac = Advance(DurationSpeech4);
                _bubble.Draw(draw, frac);
                if (_count == DurationSpeech4)
                {
                    _talkingHeadsStage = 8;
                    _count = 0.0;
                    // sceneStart.js:278: starts at 0.9, above toejam_1's 0.8 load volume, as howler's fade did.
                    sound.Fade("toejam_1", 0.9f, 0.0f, 3000f);
                }

                return false;
            case 8:
                // Outro (sceneStart.js:282-319).
                frac = Advance(DurationThOutro);
                if (frac <= 0.5)
                {
                    var fracSub = 1.0 - (frac / 0.5);
                    DrawCyIn(draw, fracSub);
                    DrawBrIn(draw, fracSub);
                }
                else
                {
                    // Fade to black: graphics.camera_x/y, c_width × c_height, depth_start_colourrect (not
                    // depth_th_outroblack), black premultiplied at alpha (frac − 0.5) / 0.5 (sceneStart.js:298-315).
                    draw.Draw("whitepixel", camera.Focus.X, camera.Focus.Y, 800f, 600f, 0f, DepthStartColourRect,
                        0f, 0f, 0f, (float)((frac - 0.5) / 0.5), 0f, 0f, 1f, 1f);
                }

                return _count == DurationThOutro;
            default:
                return false;
        }
    }

    /// <summary>count += step; clamp to the duration with &gt;=; returns count / duration (e.g. sceneStart.js:153-157).</summary>
    private double Advance(double duration)
    {
        _count += FixedStepClock.StepSeconds;
        if (_count >= duration)
        {
            _count = duration;
        }

        return _count / duration;
    }

    /// <summary>scaling_function (sceneStart.js:431-433). The comment says "QUAD IN" but this is the ease-out curve; kept.</summary>
    private static double Scaling(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary><c>draw_cy_in</c> (sceneStart.js:436-457): "cy-introface" sliding up from cy_start_y to cy_final_y.</summary>
    public static void DrawCyIn(StepDrawList draw, double fraction)
    {
        var frac = Scaling(fraction);
        var y = CyStartY + (frac * (CyFinalY - CyStartY));
        draw.Draw("cy-introface", (float)CyX, (float)y, (float)CyW, (float)CyH, 0f, DepthThHeads,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary><c>draw_br_in</c> (sceneStart.js:459-480): "sb-introface" sliding up from sb_start_y to sb_final_y.</summary>
    public static void DrawBrIn(StepDrawList draw, double fraction)
    {
        var frac = Scaling(fraction);
        var y = SbStartY + (frac * (SbFinalY - SbStartY));
        draw.Draw("sb-introface", (float)SbX, (float)y, (float)SbW, (float)SbH, 0f, DepthThHeads,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    public void Draw(SceneDrawContext ctx) { }

    public void Exit() { }

    // sceneStart.js:324-342.
    private void UpdateBgFade(StepDrawList draw, double fracSection) =>
        draw.Draw("whitepixel", camera.Focus.X, camera.Focus.Y, 800f, 600f, 0f, DepthStartColourRect,
            (float)((StartR + (fracSection * (EndR - StartR))) / 255.0),
            (float)((StartG + (fracSection * (EndG - StartG))) / 255.0),
            (float)((StartB + (fracSection * (EndB - StartB))) / 255.0),
            1f, 0f, 0f, 1f, 1f);

    // sceneStart.js:344-363: currently instant in and hold.
    private void UpdatePicIn(StepDrawList draw) =>
        draw.Draw("superbrown_startface", camera.Focus.X, camera.Focus.Y, 800f, 600f, 0f, DepthStartColourRect,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

    // sceneStart.js:369-412.
    private void UpdateBackground(StepDrawList draw)
    {
        _percent += FixedStepClock.StepSeconds * _speed;
        if (_percent > 100.0)
        {
            _percent -= 100.0;
        }

        double worldLeft = camera.WorldLeft;
        double worldRight = camera.WorldRight;
        double worldTop = camera.WorldTop;
        double worldBottom = camera.WorldBottom;

        var numX = Math.Floor(worldLeft / _width);
        var deltaX = worldLeft - (numX * _width);
        var sx = worldLeft - deltaX + (_dir * _percent * _width);
        while (sx > worldLeft)
        {
            sx -= _width;
        }

        var numY = Math.Floor(camera.Focus.Y / _height);
        var deltaY = worldBottom - (numY * _height);
        var sy = worldBottom - deltaY;
        // No adjust for wrap, so this should drop in here (sceneStart.js:385).
        while (sy > worldBottom)
        {
            sy -= _height;
        }

        var y = sy;
        while (y <= worldTop)
        {
            var x = sx;
            while (x <= worldRight)
            {
                draw.Draw(_texName, (float)(x + _hw), (float)(y + _hh), (float)_width, (float)_height, 0f, DepthBgSky,
                    1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
                x += _width;
            }

            y += _height;
        }
    }
}
