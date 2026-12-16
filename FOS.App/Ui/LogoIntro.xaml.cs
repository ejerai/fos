using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace FOS.App;

public partial class LogoIntro : System.Windows.Controls.UserControl
{
    public LogoIntro()
    {
        InitializeComponent();
        Loaded += (_, _) => Play();
    }

    // ring draws in, then the folder and dots pop in one by one
    private void Play()
    {
        var ring = new DoubleAnimation(98, 0, TimeSpan.FromSeconds(0.85))
        {
            BeginTime = TimeSpan.FromSeconds(0.25),
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };
        Ring.BeginAnimation(Shape.StrokeDashOffsetProperty, ring);

        var pop = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.6 };
        Pop(Folder, 0.37, 0.85, 0.55, pop);

        Canvas[] dots = { Dot0, Dot1, Dot2, Dot3, Dot4 };
        for (int i = 0; i < dots.Length; i++)
            Pop(dots[i], 0.85 + i * 0.11, 0.8, 0.2, pop);
    }

    private static void Pop(Canvas target, double delay, double seconds, double from, IEasingFunction ease)
    {
        var start = TimeSpan.FromSeconds(delay);
        var scale = (ScaleTransform)target.RenderTransform;

        var grow = new DoubleAnimation(from, 1.0, TimeSpan.FromSeconds(seconds))
        {
            BeginTime = start,
            EasingFunction = ease
        };
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);

        target.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, TimeSpan.FromSeconds(seconds * 0.4)) { BeginTime = start });
    }
}