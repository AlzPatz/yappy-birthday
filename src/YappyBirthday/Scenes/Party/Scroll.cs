using YappyBirthday.Graphics;

namespace YappyBirthday.Scenes;

/// <summary>
/// The original <c>scroll.js</c>: the secret message's lines scroll up through the scroll's text box, then the final
/// line is shown at its centre. Every number is the JS constant or formula; the colours are passed premultiplied as
/// written. Fixed here: Q1 (the JS passed the raw "L"/"C"/"R" code to the draw call, so every line drew left-aligned;
/// each line now uses <see cref="JustifyCode.FromCode"/>). An empty piece, or one starting with another character, is a
/// Left line at <see cref="TextLeft"/> (the JS left its start x undefined). Also fixed: the scrolling lines' fade window
/// (scroll.js:85-117), so lines fade in and out on the paper (<see cref="LineOpacity"/>).
/// </summary>
public sealed class Scroll
{
    // scroll.js:3-6, 28.
    public const double LineSpacing = 1.5;
    public const double PercentageAtFull = 0.9;
    public const double FracFade = 0.1;
    public const float ScrollDepth = 0.3f;
    public const float TextDepth = 0.1f;
    public const double MinBuffer = 5.0;

    // The opacity ramp at the box's bottom and top, as a fraction of its height (scroll.js:61-114).
    public const double Extra = 0.05;

    // The opaque paper under the text, in world y relative to the scroll's centre y. Measured on
    // assets/textures/scroll.png (600×450, drawn 1:1 centred on the scroll): inside the text columns (image x 100..500 =
    // world x −200..200) alpha is ≥ 50% from image row 25 (worst, at x 300) down to row 416 (worst, at x 500), so the
    // paper covers at least world y −191..200.
    public const double PaperTop = 200.0;
    public const double PaperBottom = -191.0;

    /// <summary>One scrolling line.</summary>
    public sealed record ScrollLine(string Text, double StartX, Justify Justify);

    private string _image = "";
    private string _font = "";
    private float _fontSize;
    private double _x, _y, _w, _h;
    private float _r, _g, _b, _a;

    public IReadOnlyList<ScrollLine> Lines { get; private set; } = [];

    public string FinalText { get; private set; } = "";

    public double Distance { get; private set; }

    public IReadOnlyList<double> StartY { get; private set; } = [];

    public double Bottom { get; private set; }

    public double Top { get; private set; }

    public double TextLeft { get; private set; }

    public double TextRight { get; private set; }

    public double TextCentre { get; private set; }

    public int NumLines => Lines.Count;

    private static double ScalingQuadIn(double f) => 1.0 - ((1.0 - f) * (1.0 - f));

    /// <summary><c>setup</c> (scroll.js:8-59).</summary>
    public void Setup(
        string image, double x, double y, double w, double h, double border, string text, string font, float fontSize,
        float r, float g, float b, float a)
    {
        _image = image;
        _x = x;
        _y = y;
        _w = w;
        _h = h;
        _font = font;
        _fontSize = fontSize;
        (_r, _g, _b, _a) = (r, g, b, a);

        Bottom = y - (0.5 * h);
        Top = y + (0.5 * h);
        TextLeft = x - (0.5 * w) + border;
        TextRight = x + (0.5 * w) - border;
        TextCentre = x;

        var pieces = text.Split('-');
        var last = pieces[^1];
        FinalText = last.Length > 0 ? last[1..] : "";

        var lines = new List<ScrollLine>(pieces.Length - 1);
        var startY = new List<double>(pieces.Length - 1);
        var spacing = LineSpacing * fontSize;
        for (var l = 0; l < pieces.Length - 1; l++)
        {
            var piece = pieces[l];
            var body = piece.Length > 0 ? piece[1..] : "";
            if (piece.Length > 0 && piece[0] is 'L' or 'C' or 'R')
            {
                var startX = piece[0] switch
                {
                    'L' => TextLeft,
                    'C' => TextCentre,
                    _ => TextRight,
                };
                lines.Add(new ScrollLine(body, startX, JustifyCode.FromCode(piece[0])));
            }
            else
            {
                lines.Add(new ScrollLine(body, TextLeft, Justify.Left));
            }

            startY.Add(Bottom - (l * spacing));
        }

        Lines = lines;
        StartY = startY;
        Distance = (lines.Count * spacing) + h + fontSize + MinBuffer;
    }

    /// <summary><c>draw_scroll</c>: the scroll image at opacity <paramref name="o"/>.</summary>
    public void DrawScroll(StepDrawList draw, double o)
    {
        var f = (float)o;
        draw.Draw(_image, (float)_x, (float)_y, (float)_w, (float)_h, 0f, ScrollDepth, f, f, f, f, 0f, 0f, 1f, 1f);
    }

    /// <summary>
    /// The opacity of a scrolling line whose glyph top is at world y <paramref name="yl"/>. Fix of scroll.js:85-117: the
    /// JS faded over <c>bottom &lt; y &lt; top</c> with y the glyph top, so lines showed off the paper over black. Here
    /// the glyph box <c>[y − fontSize, y]</c> must lie inside the paper (<see cref="PaperBottom"/>..<see cref="PaperTop"/>),
    /// and the same <see cref="Extra"/> ramp runs over that band; outside it the opacity is 0.
    /// </summary>
    public double LineOpacity(double yl)
    {
        var paperTop = _y + PaperTop;
        var paperBottom = _y + PaperBottom;
        var glyphBottom = yl - _fontSize;
        if (!(glyphBottom > paperBottom && yl < paperTop))
        {
            return 0.0;
        }

        var span = (paperTop - paperBottom) - _fontSize;
        var ft = (glyphBottom - paperBottom) / span;
        if (ft <= Extra)
        {
            return ft / Extra;
        }

        if (ft > 1.0 - Extra)
        {
            return 1.0 - ((ft - (1.0 - Extra)) / Extra);
        }

        return 1.0;
    }

    /// <summary><c>display_scrolling</c> (scroll.js:61-114), Q1 fixed, fade window fixed (<see cref="LineOpacity"/>).</summary>
    public void DisplayScrolling(StepDrawList draw, double frac)
    {
        if (frac < FracFade)
        {
            DrawScroll(draw, ScalingQuadIn(frac / FracFade));
            return;
        }

        DrawScroll(draw, 1.0);
        var f = (frac - FracFade) / PercentageAtFull;
        for (var l = 0; l < Lines.Count; l++)
        {
            var line = Lines[l];
            var yl = StartY[l] + (f * Distance);
            // Fix of scroll.js:85-117: every line is still submitted, at opacity 0 off the paper.
            var o = LineOpacity(yl);
            draw.DrawString(line.Text, _font, _fontSize, (float)line.StartX, (float)yl, TextDepth, line.Justify,
                (float)(_r * o), (float)(_g * o), (float)(_b * o), (float)(_a * o));
        }
    }

    /// <summary><c>display_final</c> (scroll.js:143-158): the scroll, then the final line centred.</summary>
    public void DisplayFinal(StepDrawList draw, double frac)
    {
        DrawScroll(draw, 1.0);
        draw.DrawString(FinalText, _font, _fontSize, (float)_x, (float)_y, TextDepth, Justify.Centre,
            (float)(_r * frac), (float)(_g * frac), (float)(_b * frac), (float)(_a * frac));
    }
}
