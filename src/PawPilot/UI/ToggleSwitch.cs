using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PawPilot.UI;

public sealed class ToggleSwitch : FrameworkElement
{
    public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
        nameof(IsOn),
        typeof(bool),
        typeof(ToggleSwitch),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender, OnIsOnChanged));

    public static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        nameof(Progress),
        typeof(double),
        typeof(ToggleSwitch),
        new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public event EventHandler? Toggled;

    public ToggleSwitch()
    {
        Width = 44;
        Height = 26;
        Cursor = Cursors.Hand;
        Focusable = true;
        SnapsToDevicePixels = true;
    }

    public bool IsOn
    {
        get => (bool)GetValue(IsOnProperty);
        set => SetValue(IsOnProperty, value);
    }

    public double Progress
    {
        get => (double)GetValue(ProgressProperty);
        set => SetValue(ProgressProperty, value);
    }

    private static void OnIsOnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ToggleSwitch toggle)
        {
            return;
        }

        var target = (bool)e.NewValue ? 1.0 : 0.0;
        var animation = new DoubleAnimation(target, TimeSpan.FromMilliseconds(160))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        toggle.BeginAnimation(ProgressProperty, animation);
        toggle.Toggled?.Invoke(toggle, EventArgs.Empty);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        IsOn = !IsOn;
        e.Handled = true;
        Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key is Key.Space or Key.Enter)
        {
            IsOn = !IsOn;
            e.Handled = true;
        }
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var p = Math.Clamp(Progress, 0, 1);
        var track = new Rect(0, 2, 44, 22);
        var from = Color.FromRgb(232, 223, 211);
        var to = Color.FromRgb(230, 145, 85);
        var color = Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * p),
            (byte)(from.G + (to.G - from.G) * p),
            (byte)(from.B + (to.B - from.B) * p));

        DogArt.RoundRect(dc, DogArt.B(color), null, track, 11);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(18, 60, 40, 30)), null,
            new Point(13 + p * 18, 15), 9, 9);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(255, 253, 248)), null,
            new Point(13 + p * 18, 13), 9, 9);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(120, 255, 255, 255)), null,
            new Point(11 + p * 18, 10.5), 3.2, 2.3);

        if (IsFocused)
        {
            var pen = new Pen(DogArt.B(Color.FromArgb(80, 201, 111, 58)), 1.4)
            {
                DashStyle = DashStyles.Dot
            };
            pen.Freeze();
            DogArt.RoundRect(dc, null, pen, new Rect(0.7, 0.7, 42.6, 24.6), 12);
        }
    }
}
