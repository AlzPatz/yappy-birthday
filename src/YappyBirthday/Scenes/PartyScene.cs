using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary><c>this.stage</c> in sceneParty.js.</summary>
public enum PartyStage
{
    IntroTalking,
    StartOfFireworks,
    Fireworks,
    Keypad,
    FinalMessage,
}

/// <summary><c>this.keypad_stage</c> in sceneParty.js.</summary>
public enum KeypadStage
{
    In,
    Entry,
    Checking,
    Exit,
}

/// <summary><c>this.final_stage</c> in sceneParty.js (final_message, :127-172).</summary>
public enum FinalStage
{
    Init,
    DisplayMessage,
    LastLast,
}

/// <summary>
/// The original <c>sceneParty.js</c> with <c>keypad.js</c> (<see cref="Keypad"/>), from <c>init</c> to the keypad,
/// on P4b's shared <see cref="ParticleManager"/>, <see cref="ExplosionManager"/> and <see cref="FireworkManager"/> and
/// P3b's <see cref="SpeechBubbleIntro"/>. Every position, size, depth and duration is the JS number or formula cited;
/// the scene does no coordinate maths of its own.
/// Fixed here: Q22 (CHECKING drew nothing, a black step), Q15 / decision 12824c9b (a wrong code clears the entry and
/// shows "wrong code"), Q23 (the castle jumped when the shrink started; the shrink now carries the base down from where
/// the drop left it), Q14 (<c>setCameraPos</c> with an undefined field, sceneParty.js:58, is not ported: the scene is
/// not given the camera, so the render camera stays at its focus). The code check sits behind
/// <see cref="ICodeChecker"/>; <see cref="PartyStage.FinalMessage"/> (P5b) unrolls the opened message on a
/// <see cref="Scroll"/> (Q1 fixed there) and ends on its final line.
/// Reference frames 40–47 of asset a-2d25ee855d87a4d5 (asset-yappy-reference) show the original Party.
/// </summary>
public sealed class PartyScene(SoundManager sound, SpriteBatch sprites, Random random, ICodeChecker checker) : IScene
{
    // sceneParty.js:5-8.
    public const double DurationIntroTalking = 16.0;
    public const double StartOfFireworkTime = 2.0;
    public const double DurationFireworks = 15.0;
    public const double KeypadEntryTime = 1.0;

    // sceneParty.js:10.
    public const float HbdDepth = 0.2f;

    // sceneParty.js:15.
    public const double FractionFireworksHappyBdayMsg = 0.5;

    // sceneParty.js:21-30.
    public const double CastleWidth = 512.0;
    public const double CastleHeight = CastleWidth * (644.0 / 630.0);
    public const float CastleDepth = 0.8f;
    public const double CastleX = 0.0;
    public const double CastleStartY = 600.0;
    public const double CastleEndY = -46.0;
    public const double CastleEndWidth = 256.0;
    public const double CastleEndHeight = CastleEndWidth * (644.0 / 630.0);
    public const double CastleBaseY = CastleEndY - (0.5 * CastleHeight);

    // sceneParty.js:42-49.
    public const double SbWidth = 262.0;
    public const double SbHeight = 312.0;
    public const double SbEdgeGap = 25.0;
    public const double SbX = -400.0 + SbEdgeGap + (0.5 * SbWidth);
    public const double SbFinalY = -300.0 + (0.5 * SbHeight);
    public const double SbStartY = SbFinalY - (1.2 * SbHeight);

    // sceneParty.js:51-56.
    public const double CyWidth = 242.0;
    public const double CyHeight = 336.0;
    public const double CyX = 400.0 - SbEdgeGap - (0.5 * CyWidth);
    public const double CyFinalY = -300.0 + (0.5 * CyHeight);
    public const double CyStartY = CyFinalY - (1.2 * CyHeight);

    // depth_th_heads (mainScreen.js:20) for Brown, depth_game_heads (mainScreen.js:23) for CY: they differ, as written.
    public const float DepthThHeads = 0.6f;
    public const float DepthGameHeads = 0.3f;

    // sceneParty.js:68-73.
    public const double FireworksLength = 25.0;
    public const double FireworksBurntime = 1.2;
    public const double FireworksTotaltime = 1.9;
    public const double FireworksChance = 0.1;
    public const double Gravity = -98.0;

    // depth_fireworks = castle_depth + 0.1 (sceneParty.js:73), in double: the float CastleDepth would widen to
    // 0.80000001 and the rocket depths would round to the float above 0.9.
    public const double DepthFireworks = 0.8 + 0.1;

    // sceneParty.js:75.
    public const double Pixels2Metres = 800.0 / 200.0;

    // sceneParty.js:79: explosions.init(true, …, 10, 25.0).
    public const int ExplosionNumDust = 10;
    public const double ExplosionDimension = 25.0;

    // sceneParty.js:83-87: fireworks origin y offset and target box.
    public const double FireworksOriginYOffset = -100.0;
    public const double FireworksTargetLeft = -100.0;
    public const double FireworksTargetTop = 100.0;
    public const double FireworksTargetRight = 300.0;
    public const double FireworksTargetBottom = 200.0;

    // sceneParty.js:98-99.
    public const double PartyExploMinV = 300.0;
    public const double PartyExploMaxV = 800.0;

    // sceneParty.js:127-172: display_message lasts 80 s, lastlast fades the final line in over 1 s.
    public const double DurationDisplayMessage = 80.0;
    public const double DurationLastLast = 1.0;

    // sceneParty.js:137-149: the scroll's setup.
    public const string ScrollImage = "scroll";
    public const string ScrollFont = "bubblegum_32";
    public const float ScrollFontSize = 28f;

    // sceneParty.js:61-62.
    private static readonly string[] FirstBubble = ["Hurray! Party Time!", "Happy Birthday Yaping!"];

    // sceneParty.js:354-358.
    private static readonly string[] SecondBubble =
    [
        "Happy Birthday Yaping!",
        "Hope you like your presents!",
        "Let's watch the fireworks!",
        "And maybe you know the code",
        "for the special message??",
    ];

    public string Name => "Party";

    public PartyStage Stage { get; private set; }

    public KeypadStage KeypadStage { get; private set; }

    public FinalStage FinalStage { get; private set; }

    public Scroll Scroll { get; private set; } = null!;

    public double Count { get; private set; }

    public double Fraction { get; private set; }

    /// <summary><c>this.done</c>: the second bubble has been set up.</summary>
    public bool Done { get; private set; }

    /// <summary><c>this.final_first_start</c> (sceneParty.js:222); read by P5b's final message.</summary>
    public bool FinalFirstStart { get; private set; }

    /// <summary>Q23: the castle's y on the last <c>intro_talking</c> step, where the shrink starts from.</summary>
    public double CastleDropEndY { get; private set; }

    /// <summary>The message of an opened code, kept for P5b; null until a code opens.</summary>
    public string? OpenedMessage { get; private set; }

    /// <summary>The code check in progress during <see cref="KeypadStage.Checking"/>; null otherwise.</summary>
    public ICodeCheck? PendingCheck { get; private set; }

    public Keypad Keypad { get; private set; } = null!;

    public SpeechBubbleIntro Bubble { get; private set; } = null!;

    public ParticleManager Particles { get; private set; } = null!;

    public ExplosionManager Explosions { get; private set; } = null!;

    public FireworkManager Fireworks { get; private set; } = null!;

    /// <summary><c>scaling_function_quadin</c> (sceneParty.js:17-19).</summary>
    private static double ScalingQuadIn(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary>The castle's y during <c>intro_talking</c> at <paramref name="fraction"/> (sceneParty.js:383-384).</summary>
    public static double CastleDropY(double fraction)
    {
        var fc = ScalingQuadIn(fraction);
        return CastleStartY + (fc * (CastleEndY - CastleStartY));
    }

    /// <summary>
    /// The castle during <c>start_of_fireworks</c> at the un-eased <paramref name="fraction"/> (sceneParty.js:306-312).
    /// Q23 fixed: the base eases from where the drop left it (<paramref name="dropEndY"/>) to <see cref="CastleBaseY"/>
    /// with the same ease as the size; the JS used <see cref="CastleBaseY"/> from the first step, a 16.7 px jump.
    /// </summary>
    public static (double Width, double Height, double Base, double Y) CastleShrink(double fraction, double dropEndY)
    {
        var f = ScalingQuadIn(fraction);
        var width = CastleWidth + (f * (CastleEndWidth - CastleWidth));
        var height = CastleHeight + (f * (CastleEndHeight - CastleHeight));
        var base0 = dropEndY - (0.5 * CastleHeight);
        var castleBase = base0 + (f * (CastleBaseY - base0));
        var y = castleBase + (0.5 * height);
        return (width, height, castleBase, y);
    }

    /// <summary><c>init</c> (sceneParty.js:33-102).</summary>
    public void Enter()
    {
        // sceneParty.js:37-40.
        Keypad = new Keypad(sound);

        // P5b: the code checker reads its message file once, here.
        checker.Load();
        Scroll = new Scroll();
        FinalStage = FinalStage.Init;

        Stage = PartyStage.IntroTalking;
        KeypadStage = KeypadStage.In;
        Count = 0.0;
        Fraction = 0.0;

        // sceneParty.js:58 (graphics.setCameraPos with an undefined field) is not ported (Q14): the camera stays at
        // its focus, and the scene is not given it.

        // sceneParty.js:60-63: one talking_cy (Q13).
        Bubble = new SpeechBubbleIntro(sprites, sound, random);
        Bubble.Setup(BubbleSide.Right, FirstBubble, true);
        Done = false;

        FinalFirstStart = false;
        CastleDropEndY = 0.0;
        OpenedMessage = null;
        PendingCheck = null;

        // sceneParty.js:75-77.
        Particles = new ParticleManager(random);
        Particles.Init(Pixels2Metres, Gravity);

        // sceneParty.js:78-79.
        Explosions = new ExplosionManager(Particles, sound, random);
        Explosions.Init(true, Pixels2Metres, Gravity, ExplosionNumDust, ExplosionDimension);

        // sceneParty.js:80-96.
        Fireworks = new FireworkManager(Particles, Explosions, sound, random);
        Fireworks.Init(
            CastleX,
            CastleEndY + FireworksOriginYOffset,
            FireworksTargetLeft,
            FireworksTargetTop,
            FireworksTargetRight,
            FireworksTargetBottom,
            Pixels2Metres,
            false,
            FireworksLength,
            FireworksBurntime,
            FireworksTotaltime,
            FireworksChance,
            Gravity,
            DepthFireworks);

        // sceneParty.js:98-99.
        Fireworks.SetExplosionSpeeds(PartyExploMinV, PartyExploMaxV);

        // sceneParty.js:101.
        sound.Play("bbboys");
    }

    /// <summary><c>update</c> (sceneParty.js:104-125).</summary>
    public void Update(StepContext ctx)
    {
        var draw = ctx.Draw;
        switch (Stage)
        {
            case PartyStage.IntroTalking:
                IntroTalking(draw);
                break;
            case PartyStage.StartOfFireworks:
                StartOfFireworks(draw);
                break;
            case PartyStage.Fireworks:
                FireworksDisplay(draw);
                Fireworks.Update(draw);
                break;
            case PartyStage.Keypad:
                KeypadSection(ctx);
                break;
            case PartyStage.FinalMessage:
                FinalMessage(draw);
                break;
        }

        Explosions.Update(draw);
        Particles.Update(draw);
    }

    public void Draw(SceneDrawContext ctx) { }

    /// <summary>Stops nothing: bbboys and the Game's fading toejam_2 run on.</summary>
    public void Exit() { }

    /// <summary>
    /// <c>final_message</c> (sceneParty.js:127-172): <c>init</c> sets the scroll up with the opened message (nothing
    /// draws that step), <c>display_message</c> scrolls it for 80 s, <c>lastlast</c> shows the final line forever.
    /// </summary>
    private void FinalMessage(StepDrawList draw)
    {
        if (FinalFirstStart)
        {
            Count = 0.0;
            FinalStage = FinalStage.Init;
            FinalFirstStart = false;
        }

        switch (FinalStage)
        {
            case FinalStage.Init:
                Scroll.Setup(ScrollImage, 0.0, 0.0, 600.0, 450.0, 100.0, OpenedMessage ?? "", ScrollFont, ScrollFontSize,
                    0f, 0.5f, 1f, 1f);
                FinalStage = FinalStage.DisplayMessage;
                break;

            case FinalStage.DisplayMessage:
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationDisplayMessage)
                {
                    Count = DurationDisplayMessage;
                }

                Scroll.DisplayScrolling(draw, Count / DurationDisplayMessage);
                if (Count == DurationDisplayMessage)
                {
                    Count = 0.0;
                    FinalStage = FinalStage.LastLast;
                }

                break;

            case FinalStage.LastLast:
                Count += FixedStepClock.StepSeconds;
                if (Count > DurationLastLast)
                {
                    Count = DurationLastLast;
                }

                Scroll.DisplayFinal(draw, Count / DurationLastLast);
                break;
        }
    }

    /// <summary><c>keypad_section</c> (sceneParty.js:174-226).</summary>
    private void KeypadSection(StepContext ctx)
    {
        var draw = ctx.Draw;
        switch (KeypadStage)
        {
            case KeypadStage.In:
            {
                // sceneParty.js:176-190.
                Count += FixedStepClock.StepSeconds;
                if (Count > KeypadEntryTime)
                {
                    Count = KeypadEntryTime;
                }

                var fraction = Count / KeypadEntryTime;
                var ff = ScalingQuadIn(fraction);
                Keypad.DrawKeypadBackground(draw, ff);
                Keypad.DrawCodeEntryBackground(draw, ff);
                if (Count == KeypadEntryTime)
                {
                    KeypadStage = KeypadStage.Entry;
                    Count = 0.0;
                }

                break;
            }

            case KeypadStage.Entry:
                // sceneParty.js:191-197; keypad.js:80 set CHECKING inside check_input, here on its flag (same step).
                Keypad.DrawKeypadBackground(draw, 1.0);
                Keypad.DrawCodeEntryBackground(draw, 1.0);
                if (Keypad.CheckInput(ctx.Input))
                {
                    KeypadStage = KeypadStage.Checking;
                    PendingCheck = checker.Begin(Keypad.InputCode);
                }

                Keypad.UpdateAnimation(draw);
                Keypad.DisplayCode(draw);
                break;

            case KeypadStage.Checking:
            {
                // sceneParty.js:198-207, fixed (Q22, Q15): poll without blocking, act on a result before this step's
                // draws, read no input, and keep drawing the keypad (the JS drew nothing here: a black step).
                var result = PendingCheck!.Poll();
                if (result is CodeOpened opened)
                {
                    sound.Play("cheer");
                    Count = 0.0;
                    KeypadStage = KeypadStage.Exit;
                    OpenedMessage = opened.Message;
                    PendingCheck = null;
                }
                else if (result is CodeWrong)
                {
                    sound.Play("boo");
                    Keypad.ClearCodeAndShowWrong();
                    KeypadStage = KeypadStage.Entry;
                    PendingCheck = null;
                }

                Keypad.DrawKeypadBackground(draw, 1.0);
                Keypad.DrawCodeEntryBackground(draw, 1.0);
                Keypad.UpdateAnimation(draw);
                Keypad.DisplayCode(draw);
                break;
            }

            case KeypadStage.Exit:
            {
                // sceneParty.js:208-224.
                Count += FixedStepClock.StepSeconds;
                if (Count > KeypadEntryTime)
                {
                    Count = KeypadEntryTime;
                }

                var fraction = Count / KeypadEntryTime;
                var ff = 1.0 - ScalingQuadIn(fraction);
                Keypad.DrawKeypadBackground(draw, ff);
                Keypad.DrawCodeEntryBackground(draw, ff);
                if (Count == KeypadEntryTime)
                {
                    Stage = PartyStage.FinalMessage;
                    Count = 0.0;
                    FinalFirstStart = true;
                }

                break;
            }
        }
    }

    /// <summary><c>fireworks_display</c> (sceneParty.js:228-299).</summary>
    private void FireworksDisplay(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > DurationFireworks)
        {
            Count = DurationFireworks;
        }

        Fraction = Count / DurationFireworks;

        // sceneParty.js:236-269: the "Happy Birthday Yaping!" image over the second half.
        if (Fraction > 1.0 - FractionFireworksHappyBdayMsg)
        {
            var fr = (Fraction - (1.0 - FractionFireworksHappyBdayMsg)) / FractionFireworksHappyBdayMsg;
            double ff;
            if (fr <= 0.2)
            {
                ff = ScalingQuadIn(fr / 0.2);
            }
            else if (fr > 0.8)
            {
                ff = ScalingQuadIn((1.0 - fr) / 0.2);
            }
            else
            {
                ff = 1.0;
            }

            var o = (float)ff;
            draw.Draw("hbyap", 0f, 100f, 600f, 380f, 0f, HbdDepth, o, o, o, o, 0f, 0f, 1f, 1f);
        }

        // sceneParty.js:272-292: the castle at its end size.
        var y = CastleBaseY + (0.5 * CastleEndHeight);
        draw.Draw("castle", (float)CastleX, (float)y, (float)CastleEndWidth, (float)CastleEndHeight, 0f, CastleDepth,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        // sceneParty.js:294-298.
        if (Count == DurationFireworks)
        {
            Count = 0.0;
            Stage = PartyStage.Keypad;
            KeypadStage = KeypadStage.In;
        }
    }

    /// <summary><c>start_of_fireworks</c> (sceneParty.js:301-337), Q23 fixed (<see cref="CastleShrink"/>).</summary>
    private void StartOfFireworks(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > StartOfFireworkTime)
        {
            Count = StartOfFireworkTime;
        }

        var fraction = Count / StartOfFireworkTime;
        var (width, height, _, y) = CastleShrink(fraction, CastleDropEndY);
        draw.Draw("castle", (float)CastleX, (float)y, (float)width, (float)height, 0f, CastleDepth,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        if (Count == StartOfFireworkTime)
        {
            Stage = PartyStage.Fireworks;
            Count = 0.0;
        }
    }

    /// <summary><c>intro_talking</c> (sceneParty.js:339-402).</summary>
    private void IntroTalking(StepDrawList draw)
    {
        Count += FixedStepClock.StepSeconds;
        if (Count > DurationIntroTalking)
        {
            Count = DurationIntroTalking;
        }

        Fraction = Count / DurationIntroTalking;
        var leaving = false;
        if (Fraction <= 0.1)
        {
            DrawCyIn(draw, ScalingQuadIn(Fraction / 0.1));
        }
        else if (Fraction <= 0.2)
        {
            Bubble.Draw(draw, (Fraction - 0.1) / 0.1);
            DrawCyIn(draw, 1.0);
        }
        else if (Fraction <= 0.3)
        {
            if (!Done)
            {
                Bubble.Setup(BubbleSide.Left, SecondBubble, true);
                Done = true;
            }

            DrawCyIn(draw, 1.0);
            DrawBrIn(draw, ScalingQuadIn((Fraction - 0.2) / 0.1));
        }
        else if (Fraction < 0.7)
        {
            DrawCyIn(draw, 1.0);
            DrawBrIn(draw, 1.0);
            Bubble.Draw(draw, (Fraction - 0.3) / 0.4);
        }
        else if (Fraction < 0.85)
        {
            var f = Fraction - 0.7;
            f /= 0.15;
            f = 1.0 - f;
            f = ScalingQuadIn(f);
            DrawCyIn(draw, f);
            DrawBrIn(draw, f);
        }
        else
        {
            Count = 0.0;
            Stage = PartyStage.StartOfFireworks;
            leaving = true;
        }

        // sceneParty.js:382-401: the castle drops every step of the stage.
        var y = CastleDropY(Fraction);
        draw.Draw("castle", (float)CastleX, (float)y, (float)CastleWidth, (float)CastleHeight, 0f, CastleDepth,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);

        // Q23: the shrink starts from where this last drop step left the castle.
        if (leaving)
        {
            CastleDropEndY = y;
        }
    }

    /// <summary><c>draw_cy_in</c> (sceneParty.js:404-425); eases again inside, as written.</summary>
    private static void DrawCyIn(StepDrawList draw, double fraction)
    {
        var frac = ScalingQuadIn(fraction);
        var y = CyStartY + (frac * (CyFinalY - CyStartY));
        draw.Draw("cy-introface", (float)CyX, (float)y, (float)CyWidth, (float)CyHeight, 0f, DepthGameHeads,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }

    /// <summary><c>draw_br_in</c> (sceneParty.js:427-448); eases again inside, as written.</summary>
    private static void DrawBrIn(StepDrawList draw, double fraction)
    {
        var frac = ScalingQuadIn(fraction);
        var y = SbStartY + (frac * (SbFinalY - SbStartY));
        draw.Draw("sb-introface", (float)SbX, (float)y, (float)SbWidth, (float)SbHeight, 0f, DepthThHeads,
            1f, 1f, 1f, 1f, 0f, 0f, 1f, 1f);
    }
}
