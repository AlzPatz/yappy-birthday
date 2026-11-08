using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// The original <c>sceneStart.js</c>, part 1: stage 0 (the colour fade, the face, the shatter) and the scrolling
/// background (<c>sceneStart.js:6-124, 324-412</c>). Stage 1 (talking heads, speech bubble, the change to Game) is a
/// later ticket; in this one stage 1 draws only the background and holds. Not ported:
/// <c>sfxControl.trigger("sceneStart_Init")</c> (no post effects).
/// </summary>
public sealed class StartScene(GameCamera camera, SoundManager sound, Random random) : IScene
{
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

    /// <summary>The talking-heads sub-stage; reset when stage 0 ends (sceneStart.js:108). Used by the next ticket.</summary>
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
                // Talking heads (sceneStart.js:112-119): a later ticket.
                break;
        }

        UpdateBackground(ctx.Draw);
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
