using System.Globalization;
using System.Windows;
using System.Windows.Media;
using PawPilot.Models;

namespace PawPilot.UI;

/// <summary>Shared vector artwork for the desktop pup and its thumbnails.</summary>
public static class DogArt
{
    private static readonly Dictionary<Color, SolidColorBrush> BrushCache = new();
    private static readonly Dictionary<(Color Color, double Width, PenLineCap Cap), Pen> PenCache = new();
    private static readonly Dictionary<(FontWeight Weight, double Size), Typeface> TypefaceCache = new();

    public static SolidColorBrush B(Color color)
    {
        if (!BrushCache.TryGetValue(color, out var brush))
        {
            brush = new SolidColorBrush(color);
            brush.Freeze();
            BrushCache[color] = brush;
        }

        return brush;
    }

    public static SolidColorBrush B(Color color, byte alpha)
    {
        return B(Color.FromArgb(alpha, color.R, color.G, color.B));
    }

    public static Pen P(Color color, double width, PenLineCap cap = PenLineCap.Round)
    {
        var key = (color, width, cap);
        if (!PenCache.TryGetValue(key, out var pen))
        {
            pen = new Pen(B(color), width)
            {
                StartLineCap = cap,
                EndLineCap = cap,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            PenCache[key] = pen;
        }

        return pen;
    }

    public static void Text(DrawingContext dc, string text, double size, Color color, Point origin,
        FontWeight weight = default, TextAlignment align = TextAlignment.Left, double maxWidth = 999)
    {
        if (weight == default)
        {
            weight = FontWeights.Normal;
        }

        var key = (weight, size);
        if (!TypefaceCache.TryGetValue(key, out var typeface))
        {
            typeface = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, weight, FontStretches.Normal);
            TypefaceCache[key] = typeface;
        }

        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            B(color),
            1.0)
        {
            MaxTextWidth = maxWidth,
            TextAlignment = align,
            Trimming = TextTrimming.CharacterEllipsis
        };

        dc.DrawText(formatted, origin);
    }

    public static Size MeasureText(string text, double size, FontWeight weight = default)
    {
        if (weight == default)
        {
            weight = FontWeights.Normal;
        }

        var key = (weight, size);
        if (!TypefaceCache.TryGetValue(key, out var typeface))
        {
            typeface = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, weight, FontStretches.Normal);
            TypefaceCache[key] = typeface;
        }

        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentUICulture,
            FlowDirection.LeftToRight,
            typeface,
            size,
            Brushes.Black,
            1.0);
        return new Size(formatted.Width, formatted.Height);
    }

    public static void RoundRect(DrawingContext dc, Brush? fill, Pen? pen, Rect rect, double radius)
    {
        radius = Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
        dc.DrawRoundedRectangle(fill, pen, rect, radius, radius);
    }

    /// <summary>Draws a head in local coordinates with (0,0) at its centre.</summary>
    public static void DrawHead(DrawingContext dc, PetProfile profile, double centerX, double centerY,
        double size, double lookX, double lookY, double blink, double tilt, bool happy)
    {
        var scale = size / 110.0;
        dc.PushTransform(new TranslateTransform(centerX, centerY));
        dc.PushTransform(new RotateTransform(tilt));
        dc.PushTransform(new ScaleTransform(scale, scale));

        DrawEars(dc, profile);

        var fur = profile.Fur;
        var cream = profile.Cream;
        var dark = profile.FurDark;

        // Soft head shadow.
        dc.DrawEllipse(B(Colors.Black, 16), null, new Point(0, 4), 58, 53);
        dc.DrawEllipse(B(fur), null, new Point(0, -2), 55, 51);

        // Head markings, kept inside the head silhouette.
        dc.PushClip(new EllipseGeometry(new Point(0, -2), 55, 51));

        if (profile.Mask)
        {
            dc.DrawEllipse(B(fur, 190), null, new Point(-27, -7), 27, 25);
            dc.DrawEllipse(B(fur, 190), null, new Point(27, -7), 27, 25);
        }

        dc.DrawEllipse(B(cream), null, new Point(0, 18), 34, 30);

        if (profile.Blaze)
        {
            dc.DrawEllipse(B(cream), null, new Point(0, -34), 11, 30);
        }

        if (profile.Patch)
        {
            dc.DrawEllipse(B(dark, 230), null, new Point(-27, -8), 26, 22);
            dc.DrawEllipse(B(dark, 130), null, new Point(34, 3), 15, 14);
        }

        if (profile.TanPoints)
        {
            dc.DrawEllipse(B(profile.Accent, 205), null, new Point(-23, -30), 12, 7);
            dc.DrawEllipse(B(profile.Accent, 205), null, new Point(23, -30), 12, 7);
            dc.DrawEllipse(B(profile.Accent, 95), null, new Point(-39, 18), 12, 9);
            dc.DrawEllipse(B(profile.Accent, 95), null, new Point(39, 18), 12, 9);
        }

        // Warm top shading.
        var shade = new LinearGradientBrush(
            Color.FromArgb(50, dark.R, dark.G, dark.B),
            Color.FromArgb(0, dark.R, dark.G, dark.B), 90);
        dc.DrawEllipse(shade, null, new Point(0, -38), 55, 36);

        dc.Pop();

        // Muzzle highlight.
        dc.DrawEllipse(B(cream, 175), null, new Point(-9, 22), 21, 15);

        DrawEye(dc, profile, -21, -8, lookX, lookY, blink, happy);
        DrawEye(dc, profile, 21, -8, lookX, lookY, blink, happy);

        if (profile.EyebrowDots)
        {
            DrawBrow(dc, profile, -25, -31, 190);
            DrawBrow(dc, profile, 25, -31, 190);
        }
        else
        {
            DrawBrow(dc, profile, -27, -31, 70);
            DrawBrow(dc, profile, 27, -31, 70);
        }

        // Blush.
        dc.DrawEllipse(B(Color.FromArgb(72, 242, 142, 128)), null, new Point(-37, 18), 11, 6);
        dc.DrawEllipse(B(Color.FromArgb(72, 242, 142, 128)), null, new Point(37, 18), 11, 6);

        DrawNoseAndMouth(dc, profile, happy);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private static void DrawEars(DrawingContext dc, PetProfile profile)
    {
        switch (profile.Ears)
        {
            case EarStyle.Big:
                DrawEarPair(dc, profile, 1.18);
                break;
            case EarStyle.Floppy:
                DrawFloppyEar(dc, profile);
                break;
            default:
                DrawEarPair(dc, profile, 1.0);
                break;
        }
    }

    private static void DrawEarPair(DrawingContext dc, PetProfile profile, double spread)
    {
        var outer = new StreamGeometry();
        using (var ctx = outer.Open())
        {
            ctx.BeginFigure(new Point(-42 * spread, -28), true, true);
            ctx.BezierTo(new Point(-54 * spread, -62), new Point(-60 * spread, -90), new Point(-53 * spread, -104),
                true, false);
            ctx.BezierTo(new Point(-46 * spread, -118), new Point(-26 * spread, -94), new Point(-8 * spread, -58),
                true, false);
            ctx.LineTo(new Point(-4 * spread, -48), true, false);
        }

        outer.Freeze();

        var inner = new StreamGeometry();
        using (var ctx = inner.Open())
        {
            ctx.BeginFigure(new Point(-39 * spread, -42), true, true);
            ctx.BezierTo(new Point(-47 * spread, -68), new Point(-50 * spread, -89), new Point(-46 * spread, -96),
                true, false);
            ctx.BezierTo(new Point(-40 * spread, -101), new Point(-27 * spread, -81), new Point(-16 * spread, -63),
                true, false);
            ctx.LineTo(new Point(-13 * spread, -57), true, false);
        }

        inner.Freeze();

        var shade = B(profile.FurDark);
        var innerBrush = B(profile.TanPoints ? Color.FromArgb(255, 242, 178, 141) : Color.FromArgb(255, 246, 185, 157));

        dc.DrawGeometry(shade, null, outer);
        dc.DrawGeometry(innerBrush, null, inner);

        dc.PushTransform(new ScaleTransform(-1, 1));
        dc.DrawGeometry(shade, null, outer);
        if (profile.Patch)
        {
            dc.DrawGeometry(B(profile.FurDark), null, outer);
            dc.DrawGeometry(B(Color.FromArgb(160, 247, 239, 226)), null, inner);
        }
        else
        {
            dc.DrawGeometry(shade, null, outer);
            dc.DrawGeometry(innerBrush, null, inner);
        }

        dc.Pop();
    }

    private static void DrawFloppyEar(DrawingContext dc, PetProfile profile)
    {
        // One ear still stands up.
        var upright = new StreamGeometry();
        using (var ctx = upright.Open())
        {
            ctx.BeginFigure(new Point(36, -30), true, true);
            ctx.BezierTo(new Point(46, -62), new Point(54, -90), new Point(48, -102), true, false);
            ctx.BezierTo(new Point(41, -114), new Point(23, -90), new Point(4, -56), true, false);
            ctx.LineTo(new Point(2, -48), true, false);
        }

        upright.Freeze();
        dc.DrawGeometry(B(profile.FurDark), null, upright);

        // The other ear flops down beside the cheek.
        dc.PushTransform(new TranslateTransform(-43, -14));
        dc.PushTransform(new RotateTransform(-24));
        dc.DrawEllipse(B(profile.FurDark), null, new Point(0, 20), 22, 43);
        dc.DrawEllipse(B(Color.FromArgb(255, 247, 199, 176)), null, new Point(0, 25), 12, 29);
        dc.Pop();
        dc.Pop();
    }

    private static void DrawEye(DrawingContext dc, PetProfile profile, double x, double y,
        double lookX, double lookY, double blink, bool happy)
    {
        if (blink > 0.66)
        {
            var closed = new StreamGeometry();
            using (var ctx = closed.Open())
            {
                ctx.BeginFigure(new Point(x - 8, y), false, false);
                ctx.QuadraticBezierTo(new Point(x, y + 5), new Point(x + 8, y), true, false);
            }

            closed.Freeze();
            dc.DrawGeometry(null, P(Color.FromArgb(230, 55, 38, 28), 2.4), closed);
            return;
        }

        if (happy)
        {
            var arc = new StreamGeometry();
            using (var ctx = arc.Open())
            {
                ctx.BeginFigure(new Point(x - 8, y + 2), false, false);
                ctx.QuadraticBezierTo(new Point(x, y - 7), new Point(x + 8, y + 2), true, false);
            }

            arc.Freeze();
            dc.DrawGeometry(null, P(Color.FromArgb(240, 55, 38, 28), 2.6), arc);
            return;
        }

        var height = 14 * (1 - blink);
        if (height < 2)
        {
            height = 2;
        }

        var eyeColor = profile.Eye;
        dc.DrawEllipse(B(Color.FromArgb(25, 40, 25, 18)), null, new Point(x + 0.5, y + 1), 8.5, height / 2 + 1.5);
        dc.DrawEllipse(B(eyeColor), null, new Point(x, y), 7.4, height / 2);
        dc.DrawEllipse(B(Color.FromArgb(245, 35, 24, 18)), null,
            new Point(x + Math.Clamp(lookX, -1, 1) * 2.2, y + Math.Clamp(lookY, -1, 1) * 1.6), 3.8, 5.2);
        dc.DrawEllipse(B(Colors.White, 235), null,
            new Point(x - 2.6 + Math.Clamp(lookX, -1, 1) * 1.2, y - 3.2 + Math.Clamp(lookY, -1, 1) * 0.8), 2.3, 2.3);
        dc.DrawEllipse(B(Colors.White, 110), null, new Point(x + 3.9, y + 2.7), 1.2, 1.2);
    }

    private static void DrawBrow(DrawingContext dc, PetProfile profile, double x, double y, byte alpha)
    {
        var color = profile.TanPoints ? profile.Accent : profile.FurDark;
        dc.DrawEllipse(B(Color.FromArgb(alpha, color.R, color.G, color.B)), null, new Point(x, y), 5.5, 2.6);
    }

    private static void DrawNoseAndMouth(DrawingContext dc, PetProfile profile, bool happy)
    {
        var nose = new StreamGeometry();
        using (var ctx = nose.Open())
        {
            ctx.BeginFigure(new Point(-8.5, 11), true, true);
            ctx.QuadraticBezierTo(new Point(0, 8), new Point(8.5, 11), true, false);
            ctx.QuadraticBezierTo(new Point(10, 20), new Point(0, 25), true, false);
            ctx.QuadraticBezierTo(new Point(-10, 20), new Point(-8.5, 11), true, false);
        }

        nose.Freeze();
        dc.DrawGeometry(B(Color.FromArgb(255, 62, 43, 33)), null, nose);
        dc.DrawEllipse(B(Colors.White, 80), null, new Point(-3, 14), 3.2, 1.8);

        var mouth = new StreamGeometry();
        using (var ctx = mouth.Open())
        {
            ctx.BeginFigure(new Point(0, 24), false, false);
            ctx.LineTo(new Point(0, 29), true, false);
            ctx.BeginFigure(new Point(0, 29), false, false);
            ctx.BezierTo(new Point(-3, 35), new Point(-10, 35), new Point(-11, 30), true, false);
            ctx.BeginFigure(new Point(0, 29), false, false);
            ctx.BezierTo(new Point(3, 35), new Point(10, 35), new Point(11, 30), true, false);
        }

        mouth.Freeze();
        dc.DrawGeometry(null, P(Color.FromArgb(235, 75, 49, 35), 1.9), mouth);

        if (happy)
        {
            dc.DrawRoundedRectangle(
                B(Color.FromArgb(255, 238, 132, 132)), null,
                new Rect(-6.5, 31, 13, 11), 5.5, 5.5);
            dc.DrawLine(P(Color.FromArgb(170, 190, 78, 82), 1.2),
                new Point(0, 33), new Point(0, 40));
        }
    }

    public static void DrawPaw(DrawingContext dc, PetProfile profile, Point center, double angle, double size,
        bool press)
    {
        dc.PushTransform(new TranslateTransform(center.X, center.Y));
        dc.PushTransform(new RotateTransform(angle));
        dc.PushTransform(new ScaleTransform(size, size));
        dc.DrawEllipse(B(Color.FromArgb(22, 60, 40, 30)), null, new Point(2, 3), 15, 11);
        dc.DrawEllipse(B(profile.Cream), null, new Point(0, 0), 14, 10);
        dc.DrawEllipse(B(Color.FromArgb(45, profile.FurDark.R, profile.FurDark.G, profile.FurDark.B)), null,
            new Point(0, 3), 10, 5);
        if (press)
        {
            dc.DrawLine(P(Color.FromArgb(110, 100, 65, 45), 1.2), new Point(-6, -1), new Point(-6, 3));
            dc.DrawLine(P(Color.FromArgb(110, 100, 65, 45), 1.2), new Point(0, -2), new Point(0, 3));
            dc.DrawLine(P(Color.FromArgb(110, 100, 65, 45), 1.2), new Point(6, -1), new Point(6, 3));
        }

        dc.Pop();
        dc.Pop();
        dc.Pop();
    }
}
