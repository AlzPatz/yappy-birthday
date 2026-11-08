using System.Globalization;
using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>The Game scene's stages (<c>sceneGame.js:135-409</c>).</summary>
public enum GameStage
{
    FirstIntro,
    TutorialIntroduction,
    TutorialTargetPractice,
    PassedTutorials,
    GameStart,
    GameStartCy,
    GameCountDown,
    GameRunning,
    EndGame,
    ResetGame,
    HeadingToParty,
}

/// <summary>
/// The original <c>sceneGame.js</c>: the scenery, the camera pan in, Super Brown's aiming rig, the arrows, the hitboxes,
/// the target and the tutorial (P4a), then the round (P4b): CY's intro, the countdown, the cannon and its presents,
/// pops, the HUD, the background fireworks, the end game with its buttons, the replay and the pan out to
/// <paramref name="party"/>. Every position passed to the draw list is a JS number or formula cited beside it.
/// <paramref name="sprites"/> is only asked for line widths (<see cref="SpriteBatch.MeasureString"/>). Fixed here,
/// knowingly differing from the JS: Q2 (the cannon gets count / target_time) and Q21 (the last-five-seconds beep).
/// </summary>
public sealed class GameScene(GameCamera camera, SoundManager sound, SpriteBatch sprites, Random random, IScene party)
    : IScene
{
    // mainScreen.js:5-6.
    public const int TargetNumPresents = 12;
    public const double TargetTime = 99.0;

    // mainScreen.js:104-105, 179-182, 47.
    private const string ScoreFontName = "bubblegum_64";
    private const float ScoreFontSize = 64f;
    private const float TimeLeftX = 450f;
    private const float TimeLeftY = 20f;
    private const float ScoreX = 20f;
    private const float ScoreY = 20f;
    private const float DepthGuiScore = 0.2f;

    // gui_time_*, gui_score_low_*, gui_score_high_* (mainScreen.js:115-128).
    private const float GuiTimeR = 0f;
    private const float GuiTimeG = 1f;
    private const float GuiTimeB = 0f;
    private const float GuiTimeA = 1f;
    private const float GuiScoreLowR = 1f;
    private const float GuiScoreLowG = 0f;
    private const float GuiScoreLowB = 0f;
    private const float GuiScoreLowA = 1f;
    private const float GuiScoreHighR = 1f;
    private const float GuiScoreHighG = 1f;
    private const float GuiScoreHighB = 0f;
    private const float GuiScoreHighA = 1f;

    // mainScreen.js:107-110, 48, 184-187.
    private const string FontCountdown = "bubblegum_64";
    private const float FontSizeCountdown = 128f;
    private const float CountdownX = 0f;
    private const float CountdownY = 64f;
    private const float DepthGameCountdown = 0.3f;
    private const float CountdownR = 0.8f;
    private const float CountdownG = 0f;
    private const float CountdownB = 0.4f;
    private const float CountdownA = 1f;

    // mainScreen.js:162, 164.
    private const double DurationGameStartCyIntro = 12.0;
    private const double DurationGameStartCountdown = 4.0;

    // mainScreen.js:215-219.
    private const double EndGameTimeTotal = 12.0;
    private const double EndGameFracBanner = 0.3;
    private const double EndGameFracCyIn = 0.4;
    private const double EndGameFracTalking = 0.8;
    private const double EndGameFracButtons = 1.0;

    // mainScreen.js:223-244, 50.
    private const double ButtonRestartWinX = -200.0;
    private const double ButtonHeartX = 0.0;
    private const double ButtonRestartLoseX = 0.0;
    private const double ButtonY = -150.0;
    private const double ButtonWidth = 138.0;
    private const double ButtonHeight = 138.0;
    private const float DepthButtons = 0.1f;
    private const float ButtonRestartR = 0f;
    private const float ButtonRestartG = 1f;
    private const float ButtonRestartB = 0f;
    private const float ButtonRestartA = 1f;
    private const float ButtonHeartR = 1f;
    private const float ButtonHeartG = 0.08f;
    private const float ButtonHeartB = 0.6f;
    private const float ButtonHeartA = 1f;

    // mainScreen.js:231-233.
    private const double DurationFinalRestart = 1.0;
    private const double DurationHeadingToParty = 4.0;
    private const double HeadingFracCyout = 0.3;

    // thumb_down_* (mainScreen.js:210-213).
    private const float ThumbDownR = 1f;
    private const float ThumbDownG = 0f;
    private const float ThumbDownB = 0f;
    private const float ThumbDownA = 1f;

    // mainScreen.js:11, 55-56, 66-69.
    private const double BgGravity = -9.8;
    private const double BgFireworkChance = 0.01;
    private const double FireworksBgLength = 10.0;
    private const double FireworksBgBurntime = 1.8;
    private const double FireworksBgTotaltime = 3.0;
    private const double FireworksBgPixels2Metres = 180.0 / 60.0;
    private const double DepthBgFireworks = 0.78;

    // explosionManager.init(false, …, 10, 10.0) (sceneGame.js:43, 344).
    private const int BgNumDust = 10;
    private const double BgExplosionDimension = 10.0;

    // last_per, last_remain (sceneGame.js:11-12): set when the scene is built; only restartGame resets them.
    private int _lastPer;
    private int _lastRemain = 5;

    private bool _playedVoice;
    private string _thumbTex = "thumb_down";
    private float _thumbR = ThumbDownR;
    private float _thumbG = ThumbDownG;
    private float _thumbB = ThumbDownB;
    private float _thumbA = ThumbDownA;
    private float _guiScoreR = GuiScoreLowR;
    private float _guiScoreG = GuiScoreLowG;
    private float _guiScoreB = GuiScoreLowB;
    private float _guiScoreA = GuiScoreLowA;

    // mainScreen.js:130-134, 161.
    private const double DurationSgFadeIn = 5.0;
    private const double SkyScrollSpeed = 50.0;
    private const double DurationTutorialCyIn = 1.0;
    private const double DurationTutorialExplain = 6.0;
    private const double DurationTutorialCyOut = 1.0;
    private const double DurationEndOfTutorial = 3.0;

    // mainScreen.js:17, 23, 25-30, 41-42.
    private const float DepthStartColourRect = 0.2f;
    private const float DepthGameHeads = 0.3f;
    private const float DepthLandscape = 0.8f;
    private const float DepthLandscapeFront = 0.78f;
    private const float DepthCastle = 0.77f;
    private const float DepthPlatform = 0.75f;
    private const float DepthSky = 0.95f;
    private const float DepthTarget = 0.74f;
    private const float DepthBanner = 0.3f;
    private const float DepthThumb = 0.28f;

    // sceneGame.js:7-9.
    private const double CamX = 0.0;
    private const double CamYStart = 200.0;
    private const double CamYEnd = 0.0;

    // sceneGame.js:66-72.
    private const double SbEdgeGap = 25.0;
    private const double CyWidth = 242.0;
    private const double CyHeight = 336.0;
    private const double CyX = 400.0 - SbEdgeGap - (0.5 * CyWidth);
    private const double CyFinalY = -400.0 + (0.5 * CyHeight);
    private const double CyStartY = CyFinalY - (1.2 * CyHeight);

    // mainScreen.js:112-113, 189-208.
    public const string FontBannerText = "bubblegum_64";
    public const float FontBannerTextSize = 52f;
    private const double TutCongratsFracBannerIn = 0.3;
    private const double TutCongratsFracTextIn = 0.5;
    public const double BannerWidth = 600.0;
    public const double BannerHeight = BannerWidth * (333.0 / 512.0);
    private const double BannerPosX = 0.0;
    private const double BannerPosY = 0.0;
    private const float BannerTextR = 0f;
    private const float BannerTextG = 0f;
    private const float BannerTextB = 1f;
    private const float BannerTextA = 1f;
    public const double ThumbWidth = 128.0;
    public const double ThumbHeight = ThumbWidth * (231.0 / 196.0);
    private const float ThumbUpR = 0f;
    private const float ThumbUpG = 1f;
    private const float ThumbUpB = 0f;
    private const float ThumbUpA = 1f;

    // sky.js:4-10.
    private const double SkyYPos = 200.0;
    private const double SkyW = 1200.0;
    private const double SkyH = 600.0;

    // landscape.js:3-6.
    private const double LandscapeX = 0.0;
    private const double LandscapeY = 0.0;
    private const double LandscapeW = 800.0;
    private const double LandscapeH = 600.0;

    // castle.js:3-6.
    private const double CastleX = 155.0;
    private const double CastleY = -70.0;
    private const double CastleW = 180.0;
    private const double CastleH = 165.0;

    // level.js:3-6.
    private const double PlatformX = 0.0;
    private const double PlatformY = -236.0;
    private const double PlatformW = 800.0;
    private const double PlatformH = 128.0;

    // target.js:5-8.
    private const double TargetX = 320.0;
    private const double TargetY = -180.0;
    private const double TargetW = 122.0;
    private const double TargetH = 123.0;

    // target_hitbox_width / _height (mainScreen.js:155-156).
    private const double TargetHitboxWidth = 20.0;
    private const double TargetHitboxHeight = 66.0;

    private SpeechBubbleIntro _bubble = null!;

    public string Name => "Game";

    public GameStage Stage { get; private set; }

    public int SubStage { get; private set; }

    public double Count { get; private set; }

    public double Fraction { get; private set; }

    public double Score { get; private set; }

    public double SkyX0 { get; private set; }

    public double SkyX1 { get; private set; }

    public Superbrown Superbrown { get; private set; } = null!;

    public ArrowManager Arrows { get; private set; } = null!;

    public HitboxManager Hitboxes { get; private set; } = null!;

    public JumbleText BannerText { get; private set; } = null!;

    /// <summary><c>txt_bubble</c> (sceneGame.js:39).</summary>
    public SpeechBubbleIntro Bubble => _bubble;

    /// <summary>The scene heading_to_party changes to (<c>logic.scene_party</c>, sceneGame.js:117).</summary>
    public IScene Party => party;

    public PresentManager Presents { get; private set; } = null!;

    public PopManager Pops { get; private set; } = null!;

    public Cannon Cannon { get; private set; } = null!;

    public ParticleManager Particles { get; private set; } = null!;

    public ExplosionManager Explosions { get; private set; } = null!;

    public FireworkManager Fireworks { get; private set; } = null!;

    /// <summary><c>timeRemaining</c> (sceneGame.js:432).</summary>
    public double TimeRemaining { get; private set; }

    /// <summary><c>game_won</c> (sceneGame.js:487).</summary>
    public bool GameWon { get; private set; }

    /// <summary>The current score colour (<c>gui_score_r/g/b/a</c>).</summary>
    public (float R, float G, float B, float A) ScoreColour => (_guiScoreR, _guiScoreG, _guiScoreB, _guiScoreA);

    /// <summary><c>init</c> (sceneGame.js:15-89).</summary>
    public void Enter()
    {
        Score = 0.0;
        Stage = GameStage.FirstIntro;
        SubStage = 0;
        Fraction = 0.0;
        Count = 0.0;

        // sceneGame.js:27-39; sky.js:9-10. The cannon's direction is drawn before the bubble's jumble randoms.
        Arrows = new ArrowManager();
        Hitboxes = new HitboxManager();
        Superbrown = new Superbrown(Arrows, sound);
        SkyX0 = 0.0;
        SkyX1 = 1200.0;
        Presents = new PresentManager(Hitboxes, camera, ProcessPresentHit);
        Pops = new PopManager(sound);
        Cannon = new Cannon(sound, random, Presents);
        _bubble = new SpeechBubbleIntro(sprites, sound, random);

        // sceneGame.js:40-60: particles and explosions at 50 / castle_w, the fireworks from the castle.
        Particles = new ParticleManager(random);
        Particles.Init(50.0 / CastleW, BgGravity);
        Explosions = new ExplosionManager(Particles, sound, random);
        Explosions.Init(false, 50.0 / CastleW, BgGravity, BgNumDust, BgExplosionDimension);
        Fireworks = new FireworkManager(Particles, Explosions, sound, random);
        Fireworks.Init(
            CastleX,
            CastleY,
            CastleX - CastleW,
            290.0,
            CastleX + CastleW,
            CastleY + 80.0,
            FireworksBgPixels2Metres,
            true,
            FireworksBgLength,
            FireworksBgBurntime,
            FireworksBgTotaltime,
            BgFireworkChance,
            BgGravity,
            DepthBgFireworks);

        // sceneGame.js:74-77.
        SetScoreColourLow();

        // sceneGame.js:79-87.
        BannerText = new JumbleText(FontBannerText, FontBannerTextSize, "FILLER",
            (float)BannerPosX, (float)(BannerPosY + (0.5 * FontBannerTextSize)),
            BannerTextR, BannerTextG, BannerTextB, BannerTextA, random);

        // sceneGame.js:88.
        sound.Play("toejam_2");
    }

    /// <summary><c>update</c> (sceneGame.js:121-409).</summary>
    public void Update(StepContext ctx)
    {
        var draw = ctx.Draw;

        // sceneGame.js:123-133, in this order.
        Superbrown.Update(ctx.Input, draw);
        UpdateSky(draw);
        UpdateLandscape(draw);
        UpdateCastle(draw);
        UpdateLevel(draw);
        Arrows.Update(draw);
        Pops.Update(draw);
        Fireworks.Update(draw);
        Explosions.Update(draw);
        Particles.Update(draw);
        // :133 hitboxManager.update draws only with debug_show_hitboxes (false, mainScreen.js:2); not ported.

        switch (Stage)
        {
            case GameStage.FirstIntro:
                UpdateFirstIntro(draw);
                break;
            case GameStage.TutorialIntroduction:
                UpdateTutorialIntroduction(ctx);
                break;
            case GameStage.TutorialTargetPractice:
                // sceneGame.js:268-272.
                DrawTarget(draw, 1.0);
                CheckForAllCollisions();
                break;
            case GameStage.PassedTutorials:
                // sceneGame.js:273-286.
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationEndOfTutorial)
                {
                    Count = DurationEndOfTutorial;
                }

                Fraction = Count / DurationEndOfTutorial;
                DrawTarget(draw, 1.0 - Fraction);
                DrawBannerSequence(draw, Fraction, "thumb_up", ThumbUpR, ThumbUpG, ThumbUpB, ThumbUpA);
                if (Count == DurationEndOfTutorial)
                {
                    Count = 0.0;
                    Stage = GameStage.GameStart;
                }

                break;
            case GameStage.GameStart:
                // sceneGame.js:287-297: fired once. Lines 4 and 5 from the constants, as integers.
                Stage = GameStage.GameStartCy;
                Count = 0.0;
                _bubble.Setup(BubbleSide.Right,
                    [
                        "OK, you got the skills",
                        "Let's put you to the test",
                        "You need to shoot the presents",
                        "Hit " + TargetNumPresents.ToString(CultureInfo.InvariantCulture) + " presents",
                        "In " + ((int)TargetTime).ToString(CultureInfo.InvariantCulture) + " seconds",
                        "Tap to Begin!",
                    ],
                    true);
                break;
            case GameStage.GameStartCy:
                UpdateGameStartCy(ctx);
                break;
            case GameStage.GameCountDown:
                UpdateGameCountDown(draw);
                break;
            case GameStage.GameRunning:
                // sceneGame.js:368-373; all four run even on the step RunGameLogic ends the round, as the JS.
                RunGameLogic(draw);
                Cannon.Update(Count / TargetTime, draw);
                Presents.Update(draw);
                CheckForAllCollisions();
                break;
            case GameStage.EndGame:
                RunEndGameLogic(ctx);
                break;
            case GameStage.ResetGame:
                // sceneGame.js:377-390.
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationFinalRestart)
                {
                    Count = DurationFinalRestart;
                }

                Fraction = Count / DurationFinalRestart;
                DrawCyIn(draw, 1.0);
                DrawEndGameButtons(draw, 1.0 - ScalingQuadIn(Fraction));
                if (Count == DurationFinalRestart)
                {
                    Count = 0.0;
                    Stage = GameStage.GameCountDown;
                }

                break;
            case GameStage.HeadingToParty:
                // sceneGame.js:391-408.
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationHeadingToParty)
                {
                    Count = DurationHeadingToParty;
                }

                Fraction = Count / DurationHeadingToParty;
                if (Fraction <= HeadingFracCyout)
                {
                    var fracCyn = 1.0 - ScalingQuadIn(Fraction / HeadingFracCyout);
                    DrawCyIn(draw, fracCyn);
                    DrawEndGameButtons(draw, fracCyn);
                }
                else
                {
                    var fracH = (Fraction - HeadingFracCyout) / (1.0 - HeadingFracCyout);
                    FinallyLeaveForParty(ctx, fracH, Count == DurationHeadingToParty);
                }

                break;
        }
    }

    public void Draw(SceneDrawContext ctx) { }

    /// <summary>Stops nothing: toejam_2 keeps playing into the Party, fading (sceneGame.js:116).</summary>
    public void Exit() { }

    /// <summary>game_start_cy (sceneGame.js:298-322). The release is not gated on over-window (the JS listened on document).</summary>
    private void UpdateGameStartCy(StepContext ctx)
    {
        var draw = ctx.Draw;
        Count += FixedStepClock.StepSeconds;
        if (Count > DurationGameStartCyIntro)
        {
            Count = DurationGameStartCyIntro;
        }

        Fraction = Count / DurationGameStartCyIntro;
        if (Fraction <= 0.2)
        {
            DrawCyIn(draw, Fraction / 0.2);
        }
        else
        {
            DrawCyIn(draw, 1.0);
            _bubble.DrawNoFadeEnd(draw, (Fraction - 0.2) / 0.8);
        }

        if (Count == DurationGameStartCyIntro && ctx.Input.LeftReleased)
        {
            sound.Play("select");
            Count = 0.0;
            Stage = GameStage.GameCountDown;
        }
    }

    /// <summary>game_count_down (sceneGame.js:323-367).</summary>
    private void UpdateGameCountDown(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > DurationGameStartCountdown)
        {
            Count = DurationGameStartCountdown;
        }

        Fraction = Count / DurationGameStartCountdown;

        // sceneGame.js:329-336.
        var fcny = Fraction;
        if (fcny > 0.5)
        {
            fcny = 0.5;
        }

        fcny /= 0.5;
        fcny = 1.0 - fcny;
        DrawCyIn(draw, fcny);
        DrawGameCountDown(draw, Fraction);

        if (Count == DurationGameStartCountdown)
        {
            // GAME START! (sceneGame.js:338-365).
            Stage = GameStage.GameRunning;
            Superbrown.SetState(SuperbrownState.Aiming);
            Hitboxes.Init();
            Presents.Reset();
            Cannon.Init();
            Explosions.Init(false, 50.0 / CastleW, BgGravity, BgNumDust, BgExplosionDimension);
            Particles.Init(50.0 / CastleW, BgGravity);
            CreateGroundHitbox();
            Count = 0.0;
            Score = 0;
            SetScoreColourLow();
        }
    }

    /// <summary>
    /// <c>drawGameCountDown</c> (sceneGame.js:879-940): "3", "2", "1" fading out over the last third of each quarter,
    /// then "PLAY!" flashing 4 times; a keypad beep as each quarter starts.
    /// </summary>
    public void DrawGameCountDown(StepDrawList draw, double fraction)
    {
        const double del = 0.25;
        var per = (int)Math.Floor(fraction / del);
        if (per == 4)
        {
            per = 3;
        }

        if (_lastPer == per)
        {
            _lastPer++;
            sound.Play("keypad_beep");
        }

        var frac = (fraction - (per * del)) / del;
        string text;
        if (per < 3)
        {
            // sceneGame.js:895-918: first two thirds full, then fade.
            frac = 1.0 - frac;
            frac *= 3.0;
            frac = frac > 1.0 ? 1.0 : ScalingQuadIn(frac);
            text = (3 - per).ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            // sceneGame.js:920-937: num_flashes 4.
            const double angleTotal = 4.0 * Math.PI * 2.0;
            frac = Math.Sin(angleTotal * frac);
            frac = (frac + 1.0) * 0.5;
            text = "PLAY!";
        }

        var f = (float)frac;
        draw.DrawString(text, FontCountdown, FontSizeCountdown, CountdownX, CountdownY, DepthGameCountdown,
            Justify.Centre, CountdownR * f, CountdownG * f, CountdownB * f, CountdownA * f);
    }

    /// <summary>
    /// <c>runGameLogic</c> (sceneGame.js:426-479): the round timer, the HUD and the end of the round. Q21: the JS
    /// tested <c>last_remain == floor(timeRemaining)</c>, which never matched; the port beeps as each whole second is
    /// crossed under 5 s.
    /// </summary>
    private void RunGameLogic(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > TargetTime)
        {
            Count = TargetTime;
        }

        TimeRemaining = TargetTime - Count;

        if (TimeRemaining < 5)
        {
            var whole = (int)Math.Floor(TimeRemaining);
            if (whole < _lastRemain)
            {
                _lastRemain = whole;
                sound.Play("keypad_beep");
            }
        }

        // sceneGame.js:442-461: toFixed(1) → invariant "F1", a "0" in front when 3 characters long.
        var t = TimeRemaining.ToString("F1", CultureInfo.InvariantCulture);
        var text = "Time : " + (t.Length == 3 ? "0" + t : t);
        draw.DrawGuiString(text, ScoreFontName, ScoreFontSize, TimeLeftX, TimeLeftY, DepthGuiScore, Justify.Left,
            GuiTimeR, GuiTimeG, GuiTimeB, GuiTimeA);

        // sceneGame.js:463-474.
        var textScore = "Score : " + Score.ToString("F0", CultureInfo.InvariantCulture) + "/"
            + TargetNumPresents.ToString(CultureInfo.InvariantCulture);
        draw.DrawGuiString(textScore, ScoreFontName, ScoreFontSize, ScoreX, ScoreY, DepthGuiScore, Justify.Left,
            _guiScoreR, _guiScoreG, _guiScoreB, _guiScoreA);

        if (TimeRemaining == 0.0)
        {
            SetUpEndGame();
        }
    }

    /// <summary><c>processPresentHit</c> (sceneGame.js:688-699): the hitbox callback of every present.</summary>
    public void ProcessPresentHit(Present present, double x, double y)
    {
        Pops.Create(x, y);
        if (present.HitboxIndex != -1)
        {
            Hitboxes.Deregister(present.HitboxIndex);
            present.HitboxIndex = -1;
        }

        Presents.Destroy(present);
        Score += 1;
        if (Score == TargetNumPresents)
        {
            _guiScoreR = GuiScoreHighR;
            _guiScoreG = GuiScoreHighG;
            _guiScoreB = GuiScoreHighB;
            _guiScoreA = GuiScoreHighA;
        }
    }

    /// <summary><c>setUpEndGame</c> (sceneGame.js:481-529).</summary>
    private void SetUpEndGame()
    {
        _playedVoice = false;
        Stage = GameStage.EndGame;
        Count = 0.0;
        Superbrown.SetState(SuperbrownState.Still);

        GameWon = Score >= TargetNumPresents;
        if (GameWon)
        {
            sound.Play("cheer");
            BannerText.SetText("Game Won!!!");
        }
        else
        {
            BannerText.SetText("You lose :(");
            sound.Play("boo");
        }

        // sceneGame.js:498-499.
        var size = sprites.MeasureString(BannerText.Text, FontBannerText, FontBannerTextSize);
        BannerText.X = (float)(BannerPosX - (0.5 * size));

        if (GameWon)
        {
            _bubble.Setup(BubbleSide.Right,
                [
                    "Hey, Great Work Brown!",
                    "You won enough presents",
                    "Will you...",
                    "Play again?",
                    "or Party? (Heart)",
                    "Tap below...",
                ],
                false);
        }
        else
        {
            _bubble.Setup(BubbleSide.Right,
                [
                    "Oh no, unlucky brown...",
                    "You need to win more presents",
                    "I know you can do it!",
                    "Please try again",
                    "Tap below...",
                ],
                false);
        }

        // sceneGame.js:517-528.
        (_thumbTex, _thumbR, _thumbG, _thumbB, _thumbA) = GameWon
            ? ("thumb_up", ThumbUpR, ThumbUpG, ThumbUpB, ThumbUpA)
            : ("thumb_down", ThumbDownR, ThumbDownG, ThumbDownB, ThumbDownA);
    }

    /// <summary><c>runEndGameLogic</c> (sceneGame.js:531-569): clamped at 12 s, then waits for a button.</summary>
    private void RunEndGameLogic(StepContext ctx)
    {
        var draw = ctx.Draw;
        Count += FixedStepClock.StepSeconds;
        if (Count > EndGameTimeTotal)
        {
            Count = EndGameTimeTotal;
        }

        double frac;
        Fraction = Count / EndGameTimeTotal;
        if (Fraction <= EndGameFracBanner)
        {
            frac = Fraction / EndGameFracBanner;
            DrawBannerSequence(draw, frac, _thumbTex, _thumbR, _thumbG, _thumbB, _thumbA);
        }
        else if (Fraction <= EndGameFracCyIn)
        {
            if (!_playedVoice)
            {
                sound.Play("talking_cy");
                _playedVoice = true;
            }

            // Double eased, as written (draw_cy_in eases again).
            frac = (Fraction - EndGameFracBanner) / (EndGameFracCyIn - EndGameFracBanner);
            frac = ScalingQuadIn(frac);
            DrawCyIn(draw, frac);
        }
        else if (Fraction <= EndGameFracTalking)
        {
            frac = (Fraction - EndGameFracCyIn) / (EndGameFracTalking - EndGameFracCyIn);
            DrawCyIn(draw, 1.0);
            _bubble.DrawNoFadeEnd(draw, frac);
        }
        else if (Fraction <= EndGameFracButtons)
        {
            frac = (Fraction - EndGameFracTalking) / (EndGameFracButtons - EndGameFracTalking);
            DrawCyIn(draw, 1.0);
            _bubble.DrawNoFadeEnd(draw, 1.0);
            DrawEndGameButtons(draw, ScalingQuadIn(frac));
        }

        if (Count == EndGameTimeTotal)
        {
            CheckEndGameButtons(ctx.Input);
        }
    }

    /// <summary><c>drawEndGameButtons</c> (sceneGame.js:571-628): colour fraction · the button's colour.</summary>
    private void DrawEndGameButtons(StepDrawList draw, double fraction)
    {
        var f = (float)fraction;
        if (GameWon)
        {
            draw.Draw("button_restart", (float)ButtonRestartWinX, (float)ButtonY, (float)ButtonWidth,
                (float)ButtonHeight, 0f, DepthButtons, f * ButtonRestartR, f * ButtonRestartG, f * ButtonRestartB,
                f * ButtonRestartA, 0f, 0f, 1f, 1f);
            draw.Draw("button_heart", (float)ButtonHeartX, (float)ButtonY, (float)ButtonWidth,
                (float)ButtonHeight, 0f, DepthButtons, f * ButtonHeartR, f * ButtonHeartG, f * ButtonHeartB,
                f * ButtonHeartA, 0f, 0f, 1f, 1f);
        }
        else
        {
            draw.Draw("button_restart", (float)ButtonRestartLoseX, (float)ButtonY, (float)ButtonWidth,
                (float)ButtonHeight, 0f, DepthButtons, f * ButtonRestartR, f * ButtonRestartG, f * ButtonRestartB,
                f * ButtonRestartA, 0f, 0f, 1f, 1f);
        }
    }

    /// <summary>
    /// <c>checkEndGameButtons</c> (sceneGame.js:630-666): a left release over the window, the world point from
    /// <see cref="StepInputState.MouseWorld"/>, strict tests against each button's box.
    /// </summary>
    private void CheckEndGameButtons(StepInputState input)
    {
        if (!(input.LeftReleased && input.MouseOverWindow))
        {
            return;
        }

        var mouse = input.MouseWorld;
        double x = mouse.X;
        double y = mouse.Y;
        if (GameWon)
        {
            if (InsideButton(x, y, ButtonRestartWinX))
            {
                RestartGame();
                sound.Play("select");
            }

            if (InsideButton(x, y, ButtonHeartX))
            {
                GotoCastle();
                sound.Play("select");
            }
        }
        else if (InsideButton(x, y, ButtonRestartLoseX))
        {
            RestartGame();
            sound.Play("select");
        }
    }

    /// <summary>sceneGame.js:637-640 (and :645-648, :655-658).</summary>
    private static bool InsideButton(double x, double y, double cx) =>
        x > cx - (0.5 * ButtonWidth) &&
        x < cx + (0.5 * ButtonWidth) &&
        y > ButtonY - (0.5 * ButtonHeight) &&
        y < ButtonY + (0.5 * ButtonHeight);

    /// <summary><c>restartGame</c> (sceneGame.js:413-419); <c>win_last_time</c> is never read and not ported.</summary>
    private void RestartGame()
    {
        Stage = GameStage.ResetGame;
        Count = 0.0;
        _lastPer = 0;
        _lastRemain = 5;
    }

    /// <summary><c>gotoCastle</c> (sceneGame.js:421-424).</summary>
    private void GotoCastle()
    {
        Stage = GameStage.HeadingToParty;
        Count = 0.0;
    }

    /// <summary>
    /// <c>finallyLeaveForParty</c> (sceneGame.js:92-119): pan the render camera back up while fading to black, then
    /// fade toejam_2 and change to the Party. Nothing is stopped: the fade carries into the Party.
    /// </summary>
    private void FinallyLeaveForParty(StepContext ctx, double fraction, bool final)
    {
        var f = ScalingQuadIn(fraction);
        f = 1.0 - f;
        camera.Position = new Vector2((float)CamX, (float)(CamYStart + (f * (CamYEnd - CamYStart))));

        // sceneGame.js:98-114: black at graphics.camera_x/y, c_width × c_height, alpha fraction.
        ctx.Draw.Draw("whitepixel", camera.Position.X, camera.Position.Y, CoordinateHelper.Width,
            CoordinateHelper.Height, 0f, DepthStartColourRect, 0f, 0f, 0f, (float)fraction, 0f, 0f, 1f, 1f);
        if (final)
        {
            sound.Fade("toejam_2", 0.9f, 0f, 3000f);
            ctx.Scenes.ChangeTo(party);
        }
    }

    private void SetScoreColourLow()
    {
        _guiScoreR = GuiScoreLowR;
        _guiScoreG = GuiScoreLowG;
        _guiScoreB = GuiScoreLowB;
        _guiScoreA = GuiScoreLowA;
    }

    /// <summary>The ground hitbox (sceneGame.js:246-260, 346-359): platform_y − 38, platform_h − 50.</summary>
    private void CreateGroundHitbox() =>
        Hitboxes.Create(
            true,
            true,
            PlatformX,
            PlatformY - 38.0,
            PlatformW,
            PlatformH - 50.0,
            0.0,
            () => sound.Play("keypad_beep"));

    /// <summary>first_intro (sceneGame.js:136-172): fade back in while the camera pans down.</summary>
    private void UpdateFirstIntro(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > DurationSgFadeIn)
        {
            Count = DurationSgFadeIn;
        }

        Fraction = Count / DurationSgFadeIn;

        // sceneGame.js:144: graphics.setCameraPos.
        camera.Position = new Vector2(
            (float)CamX, (float)(CamYStart + (ScalingQuadIn(Fraction) * (CamYEnd - CamYStart))));

        // sceneGame.js:147-164: black at graphics.camera_x/y, c_width × c_height, alpha 1 − fraction.
        var f = (float)(1.0 - Fraction);
        draw.Draw("whitepixel", camera.Position.X, camera.Position.Y, CoordinateHelper.Width, CoordinateHelper.Height,
            0f, DepthStartColourRect, 0f, 0f, 0f, f, 0f, 0f, 1f, 1f);

        if (Count == DurationSgFadeIn)
        {
            // sceneGame.js:166-171.
            Stage = GameStage.TutorialIntroduction;
            camera.Position = new Vector2((float)CamX, (float)CamYEnd);
            SubStage = 0;
            Count = 0.0;
        }
    }

    /// <summary>tutorial_introduction (sceneGame.js:173-267).</summary>
    private void UpdateTutorialIntroduction(StepContext ctx)
    {
        var draw = ctx.Draw;
        switch (SubStage)
        {
            case 0:
                // CY in (sceneGame.js:175-195).
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationTutorialCyIn)
                {
                    Count = DurationTutorialCyIn;
                }

                Fraction = Count / DurationTutorialCyIn;
                DrawCyIn(draw, Fraction);

                if (Count == DurationTutorialCyIn)
                {
                    SubStage = 1;
                    Count = 0.0;
                    _bubble.Setup(BubbleSide.Right,
                        [
                            "Welcome to Archery!",
                            "Let's first check your skills",
                            "Try and Hit the target",
                            "Press to aim",
                            "Hold for power",
                            "Release to Fire!",
                            "Tap to Try it...",
                        ],
                        true);
                }

                break;
            case 1:
                // sceneGame.js:196-211. The release is not gated on over-window (the JS listened on document).
                DrawCyIn(draw, 1.0);
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationTutorialExplain)
                {
                    Count = DurationTutorialExplain;
                }

                Fraction = Count / DurationTutorialExplain;
                _bubble.DrawNoFadeEnd(draw, Fraction);
                if (Fraction == 1.0 && ctx.Input.LeftReleased)
                {
                    sound.Play("select");
                    SubStage = 2;
                    Count = 0.0;
                }

                break;
            case 2:
                // CY out, target in (sceneGame.js:212-265).
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationTutorialCyOut)
                {
                    Count = DurationTutorialCyOut;
                }

                Fraction = Count / DurationTutorialCyOut;
                DrawCyIn(draw, 1.0 - Fraction);
                DrawTarget(draw, Fraction);
                if (Count == DurationTutorialCyOut)
                {
                    StartTargetPractice();
                }

                break;
        }
    }

    /// <summary>sceneGame.js:221-263.</summary>
    private void StartTargetPractice()
    {
        Stage = GameStage.TutorialTargetPractice;
        Superbrown.SetState(SuperbrownState.Aiming);
        Hitboxes.Init();

        // The target hitbox (sceneGame.js:226-243): target.x + 0.25 · width, target.y + 0.1 · target.h.
        Hitboxes.Create(
            false,
            true,
            TargetX + (0.25 * TargetHitboxWidth),
            TargetY + (0.1 * TargetH),
            TargetHitboxWidth,
            TargetHitboxHeight,
            0.0,
            () =>
            {
                Superbrown.SetState(SuperbrownState.Still);
                Stage = GameStage.PassedTutorials;
                Count = 0.0;
                sound.Play("keypad_beep");
                sound.Play("cheer");
            });

        // The ground hitbox (sceneGame.js:246-260).
        CreateGroundHitbox();

        // sceneGame.js:261-263.
        BannerText.SetText("Tutorial Passed!");
        var size = sprites.MeasureString("Tutorial Passed!", FontBannerText, FontBannerTextSize);
        BannerText.X = (float)(BannerPosX - (0.5 * size));
    }

    /// <summary>
    /// <c>checkForAllCollisions</c> (sceneGame.js:668-686). Q10: the JS tested the undefined <c>arr.frozen</c>; this
    /// tests <see cref="Arrow.IsFrozen"/>. The inner loop carries on over the remaining boxes after a hit, as in the JS.
    /// </summary>
    private void CheckForAllCollisions()
    {
        foreach (var arrow in Arrows.Arrows)
        {
            if (!(arrow.Active && !arrow.IsFrozen && arrow.CanCollide))
            {
                continue;
            }

            foreach (var box in Hitboxes.Hitboxes)
            {
                if (box.Active && Hitboxes.CheckArrow(arrow, box) && box.Sticky)
                {
                    arrow.IsFrozen = true;
                    arrow.CanCollide = false;
                }
            }
        }
    }

    /// <summary><c>scaling_function_quadin</c> (sceneGame.js:62-64). Says "QUAD IN"; it is the ease-out curve; kept.</summary>
    private static double ScalingQuadIn(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary>
    /// <c>draw_cy_in</c> (sceneGame.js:701-722): from the fixed camera bounds (<c>logic.cameraWorldBottom</c>), not
    /// the panned render camera, as in the JS.
    /// </summary>
    private void DrawCyIn(StepDrawList draw, double fraction)
    {
        var frac = ScalingQuadIn(fraction);
        var y = camera.WorldBottom + 400.0 + CyStartY + (frac * (CyFinalY - CyStartY));
        draw.Draw("cy-introface", (float)CyX, (float)y, (float)CyWidth, (float)CyHeight, 0f, DepthGameHeads,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary><c>target.draw</c> (target.js:11-29): colour (f, f, f, f).</summary>
    private static void DrawTarget(StepDrawList draw, double fraction)
    {
        var f = (float)fraction;
        draw.Draw("target", (float)TargetX, (float)TargetY, (float)TargetW, (float)TargetH, 0f, DepthTarget,
            f, f, f, f, 0f, 0f, 1f, 1f);
    }

    /// <summary><c>drawBanner</c> (sceneGame.js:724-742).</summary>
    private static void DrawBanner(StepDrawList draw, double opacity)
    {
        var o = (float)opacity;
        draw.Draw("banner", (float)BannerPosX, (float)BannerPosY, (float)BannerWidth, (float)BannerHeight, 0f,
            DepthBanner, o, o, o, o, 0f, 0f, 1f, 1f);
    }

    /// <summary>
    /// <c>drawCongratsForPassingTutorials</c> (sceneGame.js:744-810), shared with P4b's <c>drawEndGameBanner</c>
    /// (:812-876), which differs only in the thumb texture and colour passed here.
    /// </summary>
    public void DrawBannerSequence(
        StepDrawList draw, double fraction, string thumbTex, float r, float g, float b, float a)
    {
        double frac;
        if (fraction <= TutCongratsFracBannerIn)
        {
            frac = ScalingQuadIn(fraction / TutCongratsFracBannerIn);
            DrawBanner(draw, frac);
        }
        else if (fraction > 1.0 - TutCongratsFracBannerIn)
        {
            frac = fraction - (1.0 - TutCongratsFracBannerIn);
            frac /= TutCongratsFracBannerIn;
            frac = 1.0 - frac;
            DrawBanner(draw, ScalingQuadIn(frac));
        }
        else
        {
            frac = (fraction - TutCongratsFracBannerIn) / (1.0 - (2.0 * TutCongratsFracBannerIn));
            if (frac <= TutCongratsFracTextIn)
            {
                BannerText.Draw(draw, frac / TutCongratsFracTextIn);
            }
            else
            {
                BannerText.Draw(draw, 1.0);
            }

            // sceneGame.js:773-789.
            draw.Draw("banner", (float)BannerPosX, (float)BannerPosY, (float)BannerWidth, (float)BannerHeight, 0f,
                DepthBanner, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

            // sceneGame.js:792-808.
            draw.Draw(thumbTex, (float)BannerPosX, (float)BannerPosY, (float)ThumbWidth, (float)ThumbHeight, 0f,
                DepthThumb, r, g, b, a, 0f, 0f, 1f, 1f);
        }
    }

    /// <summary>sky.js:13-67: two scrolling tiles kept 1200 apart.</summary>
    private void UpdateSky(StepDrawList draw)
    {
        SkyX0 -= FixedStepClock.StepSeconds * SkyScrollSpeed;
        SkyX1 -= FixedStepClock.StepSeconds * SkyScrollSpeed;
        if (SkyX0 < -400 - (0.5 * SkyW))
        {
            SkyX0 += 2.0 * SkyW;
        }

        if (SkyX1 < -400.0 - (0.5 * SkyW))
        {
            SkyX1 += 2.0 * SkyW;
        }

        // Keep em locked (sky.js:25-28).
        if (SkyX0 < SkyX1)
        {
            SkyX1 = SkyX0 + SkyW;
        }

        draw.Draw("sky", (float)SkyX0, (float)SkyYPos, (float)SkyW, (float)SkyH, 0f, DepthSky,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        draw.Draw("sky", (float)SkyX1, (float)SkyYPos, (float)SkyW, (float)SkyH, 0f, DepthSky,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary>landscape.js:9-46.</summary>
    private static void UpdateLandscape(StepDrawList draw)
    {
        draw.Draw("landscape", (float)LandscapeX, (float)LandscapeY, (float)LandscapeW, (float)LandscapeH, 0f,
            DepthLandscape, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
        draw.Draw("landscape-front", (float)LandscapeX, (float)LandscapeY, (float)LandscapeW, (float)LandscapeH, 0f,
            DepthLandscapeFront, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary>castle.js:9-28.</summary>
    private static void UpdateCastle(StepDrawList draw) =>
        draw.Draw("castle", (float)CastleX, (float)CastleY, (float)CastleW, (float)CastleH, 0f, DepthCastle,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

    /// <summary>level.js:9-28.</summary>
    private static void UpdateLevel(StepDrawList draw) =>
        draw.Draw("platform", (float)PlatformX, (float)PlatformY, (float)PlatformW, (float)PlatformH, 0f,
            DepthPlatform, 1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
}
