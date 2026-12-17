using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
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
    private const double DiscSize = 270;
    private const double RingRadius = 95;
    private const double ItemSize = 68;
    private const double CenterSize = 70;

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

    private static readonly System.Windows.Media.Color Surface = Rgb(0x26, 0x26, 0x30);
    private static readonly SolidColorBrush White = new(Colors.White);

    private readonly DispatcherTimer _autoClose;
    private readonly List<UIElement> _itemElements = new();
    private TextBlock _centerText = null!;

    // sends the index of the clicked button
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

    private static System.Windows.Media.Color Mix(System.Windows.Media.Color a, System.Windows.Media.Color b, double t) =>
        System.Windows.Media.Color.FromRgb(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));

    // one color per kind of action, same palette as the logo
    private static System.Windows.Media.Color AccentFor(string label)
    {
        if (label == "Compress") return Rgb(0x1E, 0x9E, 0x5A);
        if (label.StartsWith("To ")) return Rgb(0x2F, 0x6B, 0xE0);
        if (label is "Images to PDF" or "Merge PDF" or "Split Pages" or "Extract Pages") return Rgb(0xE5, 0x48, 0x3B);
        if (label == "Clean Metadata") return Rgb(0x8B, 0x5C, 0xF6);
        if (label == "Watermark") return Rgb(0xF5, 0xA5, 0x24);
        return Rgb(0x8A, 0x8A, 0x99);
    }

    // always visible: background disc, orbit ring and center circle
    private void BuildStatic()
    {
        double c = Size / 2;

        var disc = new Ellipse
        {
            Width = DiscSize,
            Height = DiscSize,
            Fill = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0xE0, 0x14, 0x14, 0x1C)),
            Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x33, 0xFF, 0xFF, 0xFF)),
            StrokeThickness = 1,
            Effect = new DropShadowEffect { BlurRadius = 24, ShadowDepth = 0, Opacity = 0.55, Color = Colors.Black }
        };
        Canvas.SetLeft(disc, c - DiscSize / 2);
        Canvas.SetTop(disc, c - DiscSize / 2);
        Ring.Children.Add(disc);

        var orbit = new Ellipse
        {
            Width = RingRadius * 2,
            Height = RingRadius * 2,
            Stroke = new SolidColorBrush(System.Windows.Media.Color.FromArgb(0x26, 0xFF, 0xFF, 0xFF)),
            StrokeThickness = 2
        };
        Canvas.SetLeft(orbit, c - RingRadius);
        Canvas.SetTop(orbit, c - RingRadius);
        Ring.Children.Add(orbit);

        _centerText = new TextBlock
        {
            Text = "FOS",
            Foreground = White,
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = System.Windows.VerticalAlignment.Center
        };
        var center = new Border
        {
            Width = CenterSize,
            Height = CenterSize,
            CornerRadius = new CornerRadius(CenterSize / 2),
            Background = new LinearGradientBrush(Rgb(0xA1, 0x82, 0xFF), Rgb(0x7C, 0x4D, 0xE6), 90),
            Child = _centerText
        };
        Canvas.SetLeft(center, c - CenterSize / 2);
        Canvas.SetTop(center, c - CenterSize / 2);
        Ring.Children.Add(center);
    }

    // replaces the buttons around the center for the available actions
    public void SetItems(IReadOnlyList<string> labels)
    {
        foreach (var element in _itemElements) Ring.Children.Remove(element);
        _itemElements.Clear();

        double c = Size / 2;

        for (int i = 0; i < labels.Count; i++)
        {
            int index = i;
            var accent = AccentFor(labels[i]);
            var normal = new SolidColorBrush(Surface);
            var hover = new SolidColorBrush(Mix(Surface, accent, 0.45));
            var scale = new ScaleTransform(0.6, 0.6);

            double angle = (-90 + i * 360.0 / labels.Count) * Math.PI / 180.0;
            double x = c + RingRadius * Math.Cos(angle) - ItemSize / 2;
            double y = c + RingRadius * Math.Sin(angle) - ItemSize / 2;

            var item = new Border
            {
                Width = ItemSize,
                Height = ItemSize,
                CornerRadius = new CornerRadius(ItemSize / 2),
                Background = normal,
                BorderBrush = new SolidColorBrush(accent),
                BorderThickness = new Thickness(2),
                Cursor = System.Windows.Input.Cursors.Hand,
                Opacity = 0,
                RenderTransformOrigin = new System.Windows.Point(0.5, 0.5),
                RenderTransform = scale,
                Child = new TextBlock
                {
                    Text = labels[i],
                    Foreground = White,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = System.Windows.VerticalAlignment.Center
                }
            };

            item.MouseEnter += (_, _) =>
            {
                item.Background = hover;
                Grow(scale, 1.08);
            };
            item.MouseLeave += (_, _) =>
            {
                item.Background = normal;
                Grow(scale, 1.0);
            };
            item.MouseLeftButtonUp += (_, _) =>
            {
                ItemClicked?.Invoke(index);
                HideOverlay();
            };

            Canvas.SetLeft(item, x);
            Canvas.SetTop(item, y);
            Ring.Children.Add(item);
            _itemElements.Add(item);

            // pop in one by one
            var delay = TimeSpan.FromMilliseconds(25 * i);
            var pop = new DoubleAnimation(0.6, 1.0, TimeSpan.FromMilliseconds(220))
            {
                BeginTime = delay,
                EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.5 }
            };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, pop);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, pop);
            item.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(120)) { BeginTime = delay });
        }
    }

    private static void Grow(ScaleTransform scale, double to)
    {
        var animation = new DoubleAnimation(to, TimeSpan.FromMilliseconds(110));
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    // center text shows the file type or the number of files
    public void SetFile(string? path, int count)
    {
        if (path == null) { _centerText.Text = "FOS"; return; }
        if (count > 1) { _centerText.Text = count + " files"; return; }

        var ext = System.IO.Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
        _centerText.Text = ext.Length > 0 ? ext : "DIR";
    }

    // x, y = cursor position on screen (pixels)
    public void ShowAt(int x, int y)
    {
        SetFile(null, 0);
        SetItems(Array.Empty<string>());

        BeginAnimation(OpacityProperty, null);
        Opacity = 0;

        if (!IsVisible) Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        var dpi = VisualTreeHelper.GetDpi(this);
        int sizePx = (int)Math.Round(Width * dpi.DpiScaleX);

        // keep the ring inside the screen edges
        var area = System.Windows.Forms.Screen
            .FromPoint(new System.Drawing.Point(x, y)).WorkingArea;
        int left = Math.Clamp(x - sizePx / 2, area.Left, Math.Max(area.Left, area.Right - sizePx));
        int top = Math.Clamp(y - sizePx / 2, area.Top, Math.Max(area.Top, area.Bottom - sizePx));
        SetWindowPos(hwnd, HWND_TOPMOST, left, top, 0, 0, SWP_NOSIZE | SWP_NOACTIVATE);

        var scale = new DoubleAnimation(0.6, 1.0, TimeSpan.FromMilliseconds(260))
        {
            EasingFunction = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.4 }
        };
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, scale);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, scale);
        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)));

        _autoClose.Stop();
        _autoClose.Start();
    }

    public void HideOverlay()
    {
        _autoClose.Stop();
        if (IsVisible) Hide();
    }

    public bool ContainsScreenPoint(int x, int y)
    {
        if (!IsVisible) return false;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (!GetWindowRect(hwnd, out var r)) return false;
        return x >= r.Left && x < r.Right && y >= r.Top && y < r.Bottom;
    }
}