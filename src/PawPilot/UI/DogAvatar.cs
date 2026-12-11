using System.Windows;
using System.Windows.Media;
using PawPilot.Models;

namespace PawPilot.UI;

public sealed class DogAvatar : FrameworkElement
{
    public static readonly DependencyProperty ProfileProperty = DependencyProperty.Register(
        nameof(Profile),
        typeof(PetProfile),
        typeof(DogAvatar),
        new FrameworkPropertyMetadata(PetCatalog.All[0], FrameworkPropertyMetadataOptions.AffectsRender));

    public PetProfile Profile
    {
        get => (PetProfile)GetValue(ProfileProperty);
        set => SetValue(ProfileProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var w = ActualWidth;
        var h = ActualHeight;
        if (w <= 1 || h <= 1)
        {
            return;
        }

        var accent = Profile.Accent;
        dc.DrawEllipse(DogArt.B(Color.FromArgb(28, accent.R, accent.G, accent.B)), null,
            new Point(w / 2, h / 2), w * 0.47, h * 0.47);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(18, accent.R, accent.G, accent.B)), null,
            new Point(w / 2, h * 0.53), w * 0.37, h * 0.37);

        var size = Math.Min(w, h) * 0.71;
        DogArt.DrawHead(dc, Profile, w / 2, h * 0.66, size, 0, 0, 0, 0, false);

        dc.DrawEllipse(DogArt.B(Color.FromArgb(30, 50, 35, 25)), null,
            new Point(w / 2, h * 0.96), w * 0.23, h * 0.035);
    }
}
