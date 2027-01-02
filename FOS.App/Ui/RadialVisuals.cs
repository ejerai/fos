using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using FOS.Core;

namespace FOS.App;

// one ball of the radial menu, drawn in the chosen style
public sealed class BallVisual
{
    private readonly Ellipse _body;
    private readonly System.Windows.Media.Color _accent;
    private readonly System.Windows.Media.Brush? _normalFill;
    private readonly System.Windows.Media.Brush? _hoverFill;

    public Grid Root { get; }
    public TextBlock Text { get; }
    public ScaleTransform Scale { get; }

    internal BallVisual(Grid root, Ellipse body, TextBlock text, ScaleTransform scale,
        System.Windows.Media.Color accent, System.Windows.Media.Brush? normalFill, System.Windows.Media.Brush? hoverFill)
    {
        Root = root;
        _body = body;
        Text = text;
        Scale = scale;
        _accent = accent;
        _normalFill = normalFill;
        _hoverFill = hoverFill;
    }

    public void SetHover(bool on)
    {
        _body.Effect = on ? RadialVisuals.Glow(_accent) : RadialVisuals.NormalShadow();
        if (_hoverFill != null && _normalFill != null) _body.Fill = on ? _hoverFill : _normalFill;
        Animate(on ? 1.12 : 1.0);
    }

    public void SetPressed(bool on) => Animate(on ? 0.95 : 1.12);

    private void Animate(double to)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(110));
        Scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        Scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }
}

public static class RadialVisuals
{
    public static System.Windows.Media.Color Rgb(byte r, byte g, byte b) =>
        System.Windows.Media.Color.FromRgb(r, g, b);

    public static System.Windows.Media.Color Argb(byte a, byte r, byte g, byte b) =>
        System.Windows.Media.Color.FromArgb(a, r, g, b);

    public static System.Windows.Media.Color Mix(System.Windows.Media.Color a, System.Windows.Media.Color b, double t) =>
        System.Windows.Media.Color.FromRgb(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));

    // one color per kind of action, same palette as the logo
    public static System.Windows.Media.Color AccentFor(string label)
    {
        if (label == "Compress") return Rgb(0x1E, 0x9E, 0x5A);
        if (label.StartsWith("To ")) return Rgb(0x2F, 0x6B, 0xE0);
        if (label is "Images to PDF" or "Merge PDF" or "Split Pages" or "Extract Pages") return Rgb(0xE5, 0x48, 0x3B);
        if (label == "Clean Metadata") return Rgb(0x8B, 0x5C, 0xF6);
        if (label == "Watermark") return Rgb(0xF5, 0xA5, 0x24);
        return Rgb(0x6B, 0x6B, 0x7A);
    }

    public static DropShadowEffect NormalShadow() =>
        new() { BlurRadius = 10, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black };

    public static DropShadowEffect Glow(System.Windows.Media.Color accent) =>
        new() { BlurRadius = 20, ShadowDepth = 0, Opacity = 0.85, Color = accent };

    private static bool NeedsDarkText(System.Windows.Media.Color c) =>
        (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255 > 0.6;

    // shrinks the font until the label fits inside the ball; call it once the ball is in a window
    public static void FitText(TextBlock text, double maxWidth, double maxHeight)
    {
        for (double size = 12.5; size >= 9; size -= 0.5)
        {
            text.FontSize = size;
            text.Measure(new System.Windows.Size(maxWidth, double.PositiveInfinity));

            if (text.DesiredSize.Height <= maxHeight && text.DesiredSize.Width <= maxWidth + 0.5) return;
        }
    }

    public static BallVisual Create(string style, string label, System.Windows.Media.Color accent, double size)
    {
        var scale = new ScaleTransform(1, 1);
        var root = new Grid
        {
            Width = size,
            Height = size,
            Cursor = System.Windows.Input.Cursors.Hand,
            RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
            RenderTransform = scale
        };

        System.Windows.Media.Brush? normalFill = null;
        System.Windows.Media.Brush? hoverFill = null;
        bool darkText = false;

        var body = new Ellipse { Effect = NormalShadow() };

        if (style == RadialStyles.Outline)
        {
            var surface = Rgb(0x1C, 0x1C, 0x26);
            normalFill = new SolidColorBrush(Argb(0xEB, 0x1C, 0x1C, 0x26));
            hoverFill = new SolidColorBrush(Mix(surface, accent, 0.40));
            body.Fill = normalFill;
            body.Stroke = new SolidColorBrush(accent);
            body.StrokeThickness = 2.5;
        }
        else if (style == RadialStyles.Glass)
        {
            normalFill = new LinearGradientBrush(Argb(0xC8, 0x24, 0x24, 0x32), Argb(0xA8, 0x12, 0x12, 0x1A), 90);
            hoverFill = new SolidColorBrush(Argb(0xB4, accent.R, accent.G, accent.B));
            body.Fill = normalFill;
            body.Stroke = new LinearGradientBrush(Argb(0xB4, 255, 255, 255), Argb(0x30, 255, 255, 255), 45);
            body.StrokeThickness = 1.5;
        }
        else
        {
            darkText = NeedsDarkText(accent);
            body.Fill = new RadialGradientBrush
            {
                GradientOrigin = new System.Windows.Point(0.35, 0.28),
                Center = new System.Windows.Point(0.5, 0.5),
                RadiusX = 0.75,
                RadiusY = 0.75,
                GradientStops =
                {
                    new GradientStop(Mix(accent, Colors.White, 0.38), 0),
                    new GradientStop(accent, 0.55),
                    new GradientStop(Mix(accent, Colors.Black, 0.22), 1)
                }
            };
            body.Stroke = new SolidColorBrush(Argb(0x55, 255, 255, 255));
            body.StrokeThickness = 1;
        }

        root.Children.Add(body);

        if (style == RadialStyles.Balls)
        {
            root.Children.Add(new Ellipse
            {
                Width = size * 0.58,
                Height = size * 0.34,
                Margin = new Thickness(0, 4, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Top,
                IsHitTestVisible = false,
                Fill = new LinearGradientBrush(Argb(0x90, 255, 255, 255), Argb(0x00, 255, 255, 255), 90)
            });
        }
        else if (style == RadialStyles.Glass)
        {
            // a small dot in the action color
            root.Children.Add(new Ellipse
            {
                Width = 7,
                Height = 7,
                Margin = new Thickness(0, size * 0.1, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Top,
                IsHitTestVisible = false,
                Fill = new SolidColorBrush(accent)
            });
        }

        var text = new TextBlock
        {
            Text = label,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(darkText ? Rgb(0x1C, 0x1C, 0x1E) : Colors.White),
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = size - 16,
            IsHitTestVisible = false,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center,
            Margin = style == RadialStyles.Glass ? new Thickness(0, 8, 0, 0) : new Thickness(0)
        };

        if (!darkText)
            text.Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Opacity = 0.35, Color = Colors.Black };

        root.Children.Add(text);

        return new BallVisual(root, body, text, scale, accent, normalFill, hoverFill);
    }
}
