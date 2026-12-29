using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace FOS.App;

public partial class OverlayWindow : Window
{
    private const int GWL_EXSTYLE = -20;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const uint SWP_NOSIZE = 0x0001;
    private const uint SWP_NOACTIVATE = 0x0010;
    private static readonly IntPtr HWND_TOPMOST = new(-1);

    private const double Size = 300;
    private const double RingRadius = 98;
    private const double CenterSize = 84;
    private const double BlurMargin = 24;

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);

    private readonly DispatcherTimer _autoClose;
    private readonly List<UIElement> _balls = new();

    private Ellipse _orbit = null!;
    private Ellipse _tint = null!;
    private System.Windows.Controls.Image _backdrop = null!;
    private TextBlock _centerText = null!;
    private string _formatText = "FOS";
    private double _reach = RingRadius + 48;

    // sends the index of the clicked ball
    public event Action<int>? ItemClicked;

    public OverlayWindow()
    {
        InitializeComponent();
        BuildStatic();

        _autoClose = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
        _autoClose.Tick += (_, _) => HideOverlay();

        // keep the overlay from stealing focus from Explorer
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        int style = GetWindowLong(hwnd, GWL_EXSTYLE);
        SetWindowLong(hwnd, GWL_EXSTYLE, style | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
    }

    private static System.Windows.Media.Color Rgb(byte r, byte g, byte b) =>
        System.Windows.Media.Color.FromRgb(r, g, b);

    private static System.Windows.Media.Color Argb(byte a, byte r, byte g, byte b) =>
        System.Windows.Media.Color.FromArgb(a, r, g, b);

    private static System.Windows.Media.Color Mix(System.Windows.Media.Color a, System.Windows.Media.Color b, double t) =>
        System.Windows.Media.Color.FromRgb(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));

    private static void Place(UIElement element, double left, double top)
    {
        Canvas.SetLeft(element, left);
        Canvas.SetTop(element, top);
    }

    // one color per kind of action, same palette as the logo
    private static System.Windows.Media.Color AccentFor(string label)
    {
        if (label == "Compress") return Rgb(0x1E, 0x9E, 0x5A);
        if (label.StartsWith("To ")) return Rgb(0x2F, 0x6B, 0xE0);
        if (label is "Images to PDF" or "Merge PDF" or "Split Pages" or "Extract Pages") return Rgb(0xE5, 0x48, 0x3B);
        if (label == "Clean Metadata") return Rgb(0x8B, 0x5C, 0xF6);
        if (label == "Watermark") return Rgb(0xF5, 0xA5, 0x24);
        return Rgb(0x6B, 0x6B, 0x7A);
    }

    // always visible: orbit ring and the glass circle in the middle
    private void BuildStatic()
    {
        double c = Size / 2;
        double r = CenterSize / 2;

        _orbit = new Ellipse
        {
            Width = RingRadius * 2,
            Height = RingRadius * 2,
            StrokeThickness = 2,
            Stroke = new SolidColorBrush(Argb(0x66, 255, 255, 255))
        };
        Place(_orbit, c - RingRadius, c - RingRadius);
        Ring.Children.Add(_orbit);

        // shadow under the glass (hidden by the glass itself)
        var shadow = new Ellipse
        {
            Width = CenterSize - 2,
            Height = CenterSize - 2,
            Fill = new SolidColorBrush(Colors.Black),
            Effect = new DropShadowEffect { BlurRadius = 22, ShadowDepth = 5, Opacity = 0.35, Color = Colors.Black }
        };
        Place(shadow, c - r + 1, c - r + 1);
        Ring.Children.Add(shadow);

        // blurred copy of the screen behind the circle
        _backdrop = new System.Windows.Controls.Image
        {
            Width = CenterSize + BlurMargin * 2,
            Height = CenterSize + BlurMargin * 2,
            Stretch = Stretch.Fill,
            Effect = new BlurEffect { Radius = 18, KernelType = KernelType.Gaussian, RenderingBias = RenderingBias.Quality }
        };
        RenderOptions.SetBitmapScalingMode(_backdrop, BitmapScalingMode.HighQuality);
        Place(_backdrop, -BlurMargin, -BlurMargin);

        _tint = new Ellipse { Width = CenterSize, Height = CenterSize };

        var gloss = new Ellipse
        {
            Width = CenterSize - 16,
            Height = CenterSize * 0.5,
            Fill = new LinearGradientBrush(Argb(0x70, 255, 255, 255), Argb(0x00, 255, 255, 255), 90)
        };
        Place(gloss, 8, 4);

        var glass = new Canvas
        {
            Width = CenterSize,
            Height = CenterSize,
            Clip = new EllipseGeometry(new System.Windows.Point(r, r), r, r)
        };
        glass.Children.Add(_backdrop);
        glass.Children.Add(_tint);
        glass.Children.Add(gloss);
        Place(glass, c - r, c - r);
        Ring.Children.Add(glass);

        // light edge, brighter at the top left
        var rim = new Ellipse
        {
            Width = CenterSize,
            Height = CenterSize,
            StrokeThickness = 1.6,
            Stroke = new LinearGradientBrush(Argb(0xD8, 255, 255, 255), Argb(0x30, 255, 255, 255), 45)
        };
        Place(rim, c - r, c - r);
        Ring.Children.Add(rim);

        _centerText = new TextBlock
        {
            Text = "FOS",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            MaxWidth = CenterSize - 12,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        };
        var textHost = new Border { Width = CenterSize, Height = CenterSize, Child = _centerText, IsHitTestVisible = false };
        Place(textHost, c - r, c - r);
        Ring.Children.Add(textHost);

        ApplyTheme(false);
    }

    // dark text on a bright background, white text on a dark one
    private void ApplyTheme(bool bright)
    {
        _orbit.Stroke = new SolidColorBrush(bright ? Argb(0x50, 0, 0, 0) : Argb(0x66, 255, 255, 255));
        _centerText.Foreground = new SolidColorBrush(bright ? Rgb(0x1C, 0x1C, 0x1E) : Colors.White);
        _tint.Fill = bright
            ? new LinearGradientBrush(Argb(0x70, 255, 255, 255), Argb(0x30, 255, 255, 255), 55)
            : new LinearGradientBrush(Argb(0x3A, 255, 255, 255), Argb(0x10, 255, 255, 255), 55);
    }

    private void SetCenter(string text)
    {
        _centerText.Text = text;
        _centerText.FontSize = text.Length <= 4 ? 20 : 15;
    }

    // bigger balls when there are few actions, never overlapping
    private static (double Ring, double Ball) Layout(int count)
    {
        double ball = count <= 3 ? 80 : count == 4 ? 76 : 72;
        if (count > 1) ball = Math.Min(ball, 2 * RingRadius * Math.Sin(Math.PI / count) - 8);
        return (RingRadius, ball);
    }

    private static bool NeedsDarkText(System.Windows.Media.Color c) =>
        (0.2126 * c.R + 0.7152 * c.G + 0.0722 * c.B) / 255 > 0.6;

    // shrinks the font until the label fits inside the ball
    private static void FitText(TextBlock text, double maxWidth, double maxHeight)
    {
        for (double size = 12.5; size >= 9; size -= 0.5)
        {
            text.FontSize = size;
            text.Measure(new System.Windows.Size(maxWidth, double.PositiveInfinity));

            if (text.DesiredSize.Height <= maxHeight && text.DesiredSize.Width <= maxWidth + 0.5) return;
        }
    }

    // replaces the balls around the center for the available actions
    public void SetItems(IReadOnlyList<string> labels)
    {
        foreach (var element in _balls) Ring.Children.Remove(element);
        _balls.Clear();

        SetCenter(_formatText);

        var (ringRadius, ballSize) = Layout(labels.Count);
        _reach = ringRadius + ballSize / 2 + 8;
        double c = Size / 2;

        for (int i = 0; i < labels.Count; i++)
        {
            string label = labels[i];
            var accent = AccentFor(label);
            bool darkText = NeedsDarkText(accent);
            var scale = new ScaleTransform(0.5, 0.5);

            var body = new Ellipse
            {
                Fill = new RadialGradientBrush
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
                },
                Stroke = new SolidColorBrush(Argb(0x55, 255, 255, 255)),
                StrokeThickness = 1,
                Effect = NormalShadow()
            };

            var shine = new Ellipse
            {
                Width = ballSize * 0.58,
                Height = ballSize * 0.34,
                Margin = new Thickness(0, 4, 0, 0),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Top,
                IsHitTestVisible = false,
                Fill = new LinearGradientBrush(Argb(0x90, 255, 255, 255), Argb(0x00, 255, 255, 255), 90)
            };

            var text = new TextBlock
            {
                Text = label,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(darkText ? Rgb(0x1C, 0x1C, 0x1E) : Colors.White),
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = ballSize - 16,
                IsHitTestVisible = false,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = System.Windows.VerticalAlignment.Center
            };
            if (!darkText)
                text.Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 1, Opacity = 0.35, Color = Colors.Black };

            var ball = new Grid
            {
                Width = ballSize,
                Height = ballSize,
                Opacity = 0,
                Cursor = System.Windows.Input.Cursors.Hand,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = scale
            };
            ball.Children.Add(body);
            ball.Children.Add(shine);
            ball.Children.Add(text);

            int index = i;
            bool pressed = false;

            ball.MouseEnter += (_, _) =>
            {
                body.Effect = Glow(accent);
                Grow(scale, 1.12);
            };
            ball.MouseLeave += (_, _) =>
            {
                pressed = false;
                body.Effect = NormalShadow();
                Grow(scale, 1.0);
            };
            ball.MouseLeftButtonDown += (_, _) =>
            {
                pressed = true;
                Grow(scale, 0.95);
            };
            ball.MouseLeftButtonUp += (_, _) =>
            {
                if (!pressed) return;
                pressed = false;
                ItemClicked?.Invoke(index);
                HideOverlay();
            };

            double angle = (-90 + i * 360.0 / labels.Count) * Math.PI / 180.0;
            Place(ball,
                c + ringRadius * Math.Cos(angle) - ballSize / 2,
                c + ringRadius * Math.Sin(angle) - ballSize / 2);
            Ring.Children.Add(ball);
            _balls.Add(ball);

            // measured once the ball is in the window, so the Inter font is used
            FitText(text, ballSize - 16, ballSize * 0.62);

            // pop in one by one
            var delay = TimeSpan.FromMilliseconds(30 * i);
            var pop = new DoubleAnimation(0.5, 1.0, TimeSpan.FromMilliseconds(240))
            {
                BeginTime = delay,
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 }
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            ball.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)) { BeginTime = delay });
        }
    }

    private static DropShadowEffect NormalShadow() =>
        new() { BlurRadius = 10, ShadowDepth = 3, Opacity = 0.35, Color = Colors.Black };

    private static DropShadowEffect Glow(System.Windows.Media.Color accent) =>
        new() { BlurRadius = 20, ShadowDepth = 0, Opacity = 0.85, Color = accent };

    private static void Grow(ScaleTransform scale, double to)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(110));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    // the center shows the file type or the number of files
    public void SetFile(string? path, int count)
    {
        if (path == null)
        {
            _formatText = "FOS";
        }
        else if (count > 1)
        {
            _formatText = count + " files";
        }
        else
        {
            var ext = System.IO.Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
            _formatText = ext.Length == 0 ? "DIR" : ext.Length > 5 ? ext[..5] : ext;
        }

        SetCenter(_formatText);
    }

    // x, y = cursor position on screen (pixels)
    public void ShowAt(int x, int y)
    {
        // hidden first, so the screen copy below is clean
        if (IsVisible) Hide();

        SetFile(null, 0);
        SetItems(Array.Empty<string>());

        var dpi = VisualTreeHelper.GetDpi(this);
        int sizePx = (int)Math.Round(Width * dpi.DpiScaleX);

        // keep the ring inside the screen edges
        var area = System.Windows.Forms.Screen
            .FromPoint(new System.Drawing.Point(x, y)).WorkingArea;
        int left = Math.Clamp(x - sizePx / 2, area.Left, Math.Max(area.Left, area.Right - sizePx));
        int top = Math.Clamp(y - sizePx / 2, area.Top, Math.Max(area.Top, area.Bottom - sizePx));

        CaptureBackdrop(left + sizePx / 2, top + sizePx / 2, dpi.DpiScaleX);

        BeginAnimation(OpacityProperty, null);
        Opacity = 0;
        Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        SetWindowPos(hwnd, HWND_TOPMOST, left, top, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);

        var scale = new DoubleAnimation(0.7, 1.0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 }
        };
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));

        _autoClose.Stop();
        _autoClose.Start();
    }

    // copies the screen behind the center circle, blurred later by the image effect
    private void CaptureBackdrop(int centerX, int centerY, double dpiScale)
    {
        int px = (int)Math.Round((CenterSize + BlurMargin * 2) * dpiScale);

        try
        {
            using var bitmap = new System.Drawing.Bitmap(px, px);
            using (var g = System.Drawing.Graphics.FromImage(bitmap))
            {
                g.CopyFromScreen(centerX - px / 2, centerY - px / 2, 0, 0, bitmap.Size);
            }

            ApplyTheme(Brightness(bitmap) > 0.6);

            var handle = bitmap.GetHbitmap();
            try
            {
                var source = System.Windows.Interop.Imaging.CreateBitmapSourceFromHBitmap(
                    handle, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                source.Freeze();
                _backdrop.Source = source;
            }
            finally
            {
                DeleteObject(handle);
            }
        }
        catch
        {
            // no copy of the screen: plain dark glass
            _backdrop.Source = null;
            ApplyTheme(false);
        }
    }

    private static double Brightness(System.Drawing.Bitmap bitmap)
    {
        using var small = new System.Drawing.Bitmap(bitmap, 6, 6);
        double sum = 0;

        for (int y = 0; y < 6; y++)
        {
            for (int x = 0; x < 6; x++)
            {
                var p = small.GetPixel(x, y);
                sum += 0.2126 * p.R + 0.7152 * p.G + 0.0722 * p.B;
            }
        }

        return sum / 36 / 255;
    }

    public void HideOverlay()
    {
        _autoClose.Stop();
        if (IsVisible) Hide();
    }

    // only the ring area counts, the empty corners let clicks through
    public bool ContainsScreenPoint(int x, int y)
    {
        if (!IsVisible) return false;

        var hwnd = new WindowInteropHelper(this).Handle;
        if (!GetWindowRect(hwnd, out var r)) return false;

        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        double reach = _reach * scale;
        double dx = x - (r.Left + r.Right) / 2.0;
        double dy = y - (r.Top + r.Bottom) / 2.0;

        return dx * dx + dy * dy <= reach * reach;
    }
}