using System.Globalization;
using YappyBirthday.Audio;
using YappyBirthday.Engine;
using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>One keypad button (keypad.js:41-56). Rectangle in world pixels; UVs are the JS fractions as given.</summary>
public sealed class KeypadButton
{
    public double Px0 { get; init; }
    public double Px1 { get; init; }
    public double Py0 { get; init; }
    public double Py1 { get; init; }
    public double X { get; init; }
    public double Y { get; init; }
    public double W { get; init; }
    public double H { get; init; }
    public double Tx0 { get; init; }
    public double Ty0 { get; init; }
    public double Tx1 { get; init; }
    public double Ty1 { get; init; }

    /// <summary>The digit, or <see cref="Keypad.Backspace"/> (−2) / <see cref="Keypad.Submit"/> (−1) (keypad.js:33).</summary>
    public int Val { get; init; }

    public double Opacity { get; set; }
}

/// <summary>
/// The original <c>keypad.js</c>, line for line: 12 buttons, the light flash on digits, the entered code. Fixed here
/// (decision 12824c9b, Q15): after a wrong code the entry is cleared and "wrong code" is shown in red until the next
/// key. The mouse reaches world space only through <see cref="StepInputState.MouseWorld"/>.
/// </summary>
public sealed class Keypad
{
    // keypad.js:33.
    public const int Backspace = -2;
    public const int Submit = -1;

    // keypad.js:4-5.
    public const string TexBase = "keypad";
    public const string TexOverlay = "keypad_light";

    // The entry panel's texture (keypad.js:145).
    public const string TexCodeEntry = "code";

    // keypad.js:7-10.
    public const double CodeEntryX = 0.0;
    public const double CodeEntryY = 174.0;
    public const double CodeEntryW = 398.0;
    public const double CodeEntryH = 135.0;

    // keypad.js:12-14.
    public const float DepthEntry = 0.2f;
    public const float DepthCodeText = 0.1f;
    public const float DepthCodeLight = 0.1f;

    // keypad.js:16.
    public const double DecaySpeed = 1.0;

    // keypad.js:18-19.
    public const string FontName = "bubblegum_32";
    public const float FontSize = 32f;

    // keypad.js:21-24.
    public const double X = 0.0;
    public const double Y = -50.0;
    public const double W = 258.0;
    public const double H = 289.0;

    // keypad.js:25-26.
    public const int NumRows = 4;
    public const int NumCols = 3;

    /// <summary>The text shown after a wrong code (decision 12824c9b; not in the JS).</summary>
    public const string WrongCodeText = "wrong code";

    // keypad.js:28-31.
    public static readonly double[] X0 = [0.1, 0.4, 0.64];
    public static readonly double[] X1 = [0.36, 0.61, 0.9];
    public static readonly double[] Y0 = [0.1, 0.3, 0.52, 0.73];
    public static readonly double[] Y1 = [0.27, 0.49, 0.71, 1.0];

    // keypad.js:33.
    private static readonly int[][] Vals = [[1, 2, 3], [4, 5, 6], [7, 8, 9], [Backspace, 0, Submit]];

    // keypad.js:35-36: −129, 94.5.
    public const double TlX = X - (0.5 * W);
    public const double TlY = Y + (0.5 * H);

    private readonly SoundManager _sound;
    private readonly KeypadButton[] _buttons;

    public Keypad(SoundManager sound)
    {
        _sound = sound;

        // keypad.js:38-58, row-major.
        _buttons = new KeypadButton[NumRows * NumCols];
        for (var y = 0; y < NumRows; y++)
        {
            for (var x = 0; x < NumCols; x++)
            {
                var b = (y * NumCols) + x;
                var px0 = TlX + (X0[x] * W);
                var px1 = TlX + (X1[x] * W);
                var py0 = TlY - (Y0[y] * H);
                var py1 = TlY - (Y1[y] * H);
                _buttons[b] = new KeypadButton
                {
                    Opacity = 0.0,
                    Px0 = px0,
                    Px1 = px1,
                    Py0 = py0,
                    Py1 = py1,
                    Val = Vals[y][x],
                    Tx0 = X0[x],
                    Tx1 = X1[x],
                    Ty0 = Y0[y],
                    Ty1 = Y1[y],
                    X = 0.5 * (px0 + px1),
                    Y = 0.5 * (py0 + py1),
                    W = px1 - px0,
                    H = py0 - py1,
                };
            }
        }
    }

    public IReadOnlyList<KeypadButton> Buttons => _buttons;

    /// <summary><c>input_code</c> (keypad.js:59). No length limit, as the JS.</summary>
    public string InputCode { get; private set; } = "";

    /// <summary>Set after a wrong code; cleared by any button press (decision 12824c9b).</summary>
    public bool ShowWrongCode { get; private set; }

    /// <summary>
    /// <c>check_input</c> (keypad.js:62-92). Returns true when submit was hit; the JS set the scene's
    /// <c>keypad_stage</c> to <c>CHECKING</c> here (:80), the port's scene does it on this flag in the same step.
    /// </summary>
    public bool CheckInput(StepInputState input)
    {
        // keypad.js:63-64.
        if (!(input.LeftReleased && input.MouseOverWindow))
        {
            return false;
        }

        // keypad.js:65-66, through CoordinateHelper.
        var mouse = input.MouseWorld;
        double x = mouse.X, y = mouse.Y;

        var submitted = false;
        foreach (var button in _buttons)
        {
            // keypad.js:68.
            if (!(x > button.Px0 && x < button.Px1 && y < button.Py0 && y > button.Py1))
            {
                continue;
            }

            // Any button press clears "wrong code" (12824c9b).
            ShowWrongCode = false;

            if (button.Val == Backspace)
            {
                // keypad.js:70-76.
                if (InputCode.Length > 0)
                {
                    InputCode = InputCode[..^1];
                }

                _sound.Play("keypad_beep");
            }
            else if (button.Val == Submit)
            {
                // keypad.js:78-82.
                submitted = true;
                _sound.Play("select");
            }
            else
            {
                // keypad.js:83-87.
                InputCode += button.Val.ToString(CultureInfo.InvariantCulture);
                button.Opacity = 1.0;
                _sound.Play("keypad_beep");
            }
        }

        return submitted;
    }

    /// <summary><c>update_animation</c> (keypad.js:94-122): decay, then every light (a = 0 is dropped by P2).</summary>
    public void UpdateAnimation(StepDrawList draw)
    {
        foreach (var button in _buttons)
        {
            if (button.Opacity > 0.0)
            {
                button.Opacity -= FixedStepClock.StepSeconds * DecaySpeed;
                if (button.Opacity < 0.0)
                {
                    button.Opacity = 0.0;
                }
            }

            var o = (float)button.Opacity;
            draw.Draw(TexOverlay, (float)button.X, (float)button.Y, (float)button.W, (float)button.H, 0f,
                DepthCodeLight, o, o, o, o, (float)button.Tx0, (float)button.Ty0, (float)button.Tx1, (float)button.Ty1);
        }
    }

    /// <summary>
    /// <c>display_code</c> (keypad.js:124-140), plus "wrong code" in red when the entry is empty after a wrong code
    /// (decision 12824c9b).
    /// </summary>
    public void DisplayCode(StepDrawList draw)
    {
        if (InputCode != "")
        {
            draw.DrawString(InputCode, FontName, FontSize, (float)CodeEntryX, (float)CodeEntryY, DepthCodeText,
                Justify.Centre, 1f, 1f, 1f, 1f);
        }
        else if (ShowWrongCode)
        {
            draw.DrawString(WrongCodeText, FontName, FontSize, (float)CodeEntryX, (float)CodeEntryY, DepthCodeText,
                Justify.Centre, 1f, 0f, 0f, 1f);
        }
    }

    /// <summary><c>draw_codeentry_background</c> (keypad.js:142-160).</summary>
    public void DrawCodeEntryBackground(StepDrawList draw, double opacity)
    {
        var o = (float)opacity;
        draw.Draw(TexCodeEntry, (float)CodeEntryX, (float)CodeEntryY, (float)CodeEntryW, (float)CodeEntryH, 0f,
            DepthEntry, o, o, o, o, 0f, 0f, 1f, 1f);
    }

    /// <summary><c>draw_keypad_background</c> (keypad.js:162-180).</summary>
    public void DrawKeypadBackground(StepDrawList draw, double opacity)
    {
        var o = (float)opacity;
        draw.Draw(TexBase, (float)X, (float)Y, (float)W, (float)H, 0f, DepthEntry, o, o, o, o, 0f, 0f, 1f, 1f);
    }

    /// <summary>Q15 / 12824c9b: a wrong code clears the entry and shows "wrong code" until the next key.</summary>
    public void ClearCodeAndShowWrong()
    {
        InputCode = "";
        ShowWrongCode = true;
    }
}
