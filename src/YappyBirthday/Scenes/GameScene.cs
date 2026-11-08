using System.Numerics;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>The Game scene's stages ported so far (<c>sceneGame.js:135-409</c>).</summary>
public enum GameStage
{
    FirstIntro,
    TutorialIntroduction,
    TutorialTargetPractice,
    PassedTutorials,
    GameStart,
}

/// <summary>
/// The original <c>sceneGame.js</c>, part 1 (P4a): the scenery, the camera pan in, Super Brown's aiming rig, the
/// arrows, the hitboxes, the target and the tutorial up to "Tutorial Passed!". <c>game_start</c> holds (P4b fills it in).
/// Every position passed to the draw list is a JS number or formula cited beside it. <paramref name="sprites"/> is only
/// asked for line widths (<see cref="SpriteBatch.MeasureString"/>).
/// </summary>
public sealed class GameScene(GameCamera camera, SoundManager sound, SpriteBatch sprites, Random random) : IScene
{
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

    /// <summary><c>init</c> (sceneGame.js:15-89). Presents, cannon, pops, particles and fireworks are P4b.</summary>
    public void Enter()
    {
        Score = 0.0;
        Stage = GameStage.FirstIntro;
        SubStage = 0;
        Fraction = 0.0;
        Count = 0.0;

        // sceneGame.js:27-39; sky.js:9-10.
        Arrows = new ArrowManager();
        Hitboxes = new HitboxManager();
        Superbrown = new Superbrown(Arrows, sound);
        SkyX0 = 0.0;
        SkyX1 = 1200.0;
        _bubble = new SpeechBubbleIntro(sprites, sound, random);

        // sceneGame.js:79-87.
        BannerText = new JumbleText(FontBannerText, FontBannerTextSize, "FILLER",
            (float)BannerPosX, (float)(BannerPosY + (0.5 * FontBannerTextSize)),
            BannerTextR, BannerTextG, BannerTextB, BannerTextA, random);

        // sceneGame.js:88.
        sound.Play("toejam_2");
    }

    /// <summary><c>update</c> (sceneGame.js:121-409), the stages up to passed_tutorials plus the game_start hold.</summary>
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
        // :129 popManager.update — P4b.
        // :130 fireworks.update — P4b.
        // :131 explosionManager.update — P4b.
        // :132 particleManager.update — P4b.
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
                // P4a hold: only the common per-step draws above. P4b replaces this case (sceneGame.js:287-297).
                break;
        }
    }

    public void Draw(SceneDrawContext ctx) { }

    /// <summary>Stops nothing: toejam_2 keeps playing (P4b fades it on the way to the Party).</summary>
    public void Exit() { }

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

        // The ground hitbox (sceneGame.js:246-260): platform_y − 38, platform_h − 50.
        Hitboxes.Create(
            true,
            true,
            PlatformX,
            PlatformY - 38.0,
            PlatformW,
            PlatformH - 50.0,
            0.0,
            () => sound.Play("keypad_beep"));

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
