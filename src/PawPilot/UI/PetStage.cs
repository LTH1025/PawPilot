using System.Windows;
using System.Windows.Media;
using PawPilot.Input;
using PawPilot.Models;

namespace PawPilot.UI;

public enum BubbleKind
{
    Key,
    Mouse,
    Gamepad,
    System
}

public sealed class Bubble
{
    public required string Text { get; init; }
    public BubbleKind Kind { get; init; }
    public DateTime Born { get; init; } = DateTime.UtcNow;
    public int Slot { get; init; }
    public int Side { get; init; }
    public int VirtualKey { get; init; }
    public double Life { get; init; } = 1.4;
}

/// <summary>The animated desk scene. Everything is drawn as vector art, no image assets.</summary>
public sealed class PetStage : FrameworkElement
{
    private const double DesignWidth = 440;
    private const double DesignHeight = 234;
    private static readonly Color GamepadAccent = Color.FromRgb(104, 139, 211);

    public PetProfile Profile { get; set; } = PetCatalog.All[0];
    public InputSnapshot Snapshot { get; set; } = new();
    public IReadOnlyList<Bubble> Bubbles { get; set; } = Array.Empty<Bubble>();
    public double Morph { get; set; }
    public bool ShowBubbles { get; set; } = true;
    public bool ShowMouseFeedback { get; set; } = true;
    public bool IdleSleep { get; set; } = true;
    private double _smoothMouseX = 0.5;
    private double _smoothMouseY = 0.5;
    private double _lastMouseClock = -1;
    public double Clock { get; set; }
    public double IdleSeconds { get; set; }
    public bool Connected { get; set; }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        if (ActualWidth <= 1 || ActualHeight <= 1)
        {
            return;
        }

        var scale = Math.Min(ActualWidth / DesignWidth, ActualHeight / DesignHeight);
        var offsetX = (ActualWidth - DesignWidth * scale) / 2;
        var offsetY = (ActualHeight - DesignHeight * scale) / 2;

        dc.PushClip(new RectangleGeometry(new Rect(0, 0, ActualWidth, ActualHeight)));
        dc.PushTransform(new TranslateTransform(offsetX, offsetY));
        dc.PushTransform(new ScaleTransform(scale, scale));
        DrawScene(dc);
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private void DrawScene(DrawingContext dc)
    {
        var accent = LerpColor(Profile.Accent, GamepadAccent, Morph * 0.8);
        var sleepy = IdleSleep && IdleSeconds > 26;
        UpdateSmoothMouse();

        DrawBackdrop(dc, accent);
        DrawFloorShadow(dc);
        DrawTail(dc, sleepy);
        DrawBody(dc, sleepy);
        DrawDesk(dc, accent);

        var keyboardAlpha = 1 - SmoothStep(0.24, 0.78, Morph);
        if (keyboardAlpha > 0.01)
        {
            dc.PushOpacity(keyboardAlpha);
            DrawKeyboard(dc, accent);
            DrawMouse(dc, accent);
            dc.Pop();
        }

        if (Morph > 0.01)
        {
            DrawControllerTransition(dc, accent);
        }

        var headTilt = HeadTilt(sleepy);
        var blink = sleepy ? 1 : BlinkAmount(Clock);
        var look = LookVector();
        var happy = !sleepy && Morph > 0.62;

        DogArt.DrawHead(
            dc,
            Profile,
            196,
            101 + HeadBob() + (sleepy ? 4 : 0) + Morph * 7,
            94,
            look.X,
            look.Y,
            blink,
            headTilt,
            happy);

        DrawCollar(dc, accent);
        DrawArmsAndPaws(dc, accent);

        if (sleepy)
        {
            DrawSleepMarks(dc);
        }

        if (ShowBubbles)
        {
            DrawBubbles(dc, accent);
        }

        if (ShowMouseFeedback)
        {
            DrawMouseFeedback(dc, accent);
        }
    }

    private void DrawBackdrop(DrawingContext dc, Color accent)
    {
        var glow = new RadialGradientBrush(
            Color.FromArgb(45, accent.R, accent.G, accent.B),
            Color.FromArgb(0, accent.R, accent.G, accent.B))
        {
            Center = new Point(0.46, 0.52),
            GradientOrigin = new Point(0.4, 0.4),
            RadiusX = 0.55,
            RadiusY = 0.62
        };
        dc.DrawEllipse(glow, null, new Point(194, 104), 158, 106);

        if (Morph > 0.02)
        {
            var sparkleAlpha = (byte)(70 * Math.Sin(Math.Min(1, Morph) * Math.PI));
            dc.DrawEllipse(DogArt.B(Color.FromArgb(sparkleAlpha, accent.R, accent.G, accent.B)), null,
                new Point(48, 80), 2, 2);
            dc.DrawEllipse(DogArt.B(Color.FromArgb(sparkleAlpha, accent.R, accent.G, accent.B)), null,
                new Point(356, 166), 2.5, 2.5);
        }
    }

    private void DrawFloorShadow(DrawingContext dc)
    {
        dc.DrawEllipse(DogArt.B(Color.FromArgb(22, 76, 55, 40)), null, new Point(206, 214), 156, 20);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(16, 76, 55, 40)), null, new Point(118, 219), 62, 11);
    }

    private void DrawTail(DrawingContext dc, bool sleepy)
    {
        var speed = sleepy ? 1.0 : 4.6 + Math.Min(4, Snapshot.MouseSpeed / 240.0);
        var wag = Math.Sin(Clock * speed) * (sleepy ? 3 : 9);

        dc.PushTransform(new TranslateTransform(246, 166));
        dc.PushTransform(new RotateTransform(wag));
        dc.DrawEllipse(DogArt.B(Color.FromArgb(18, 60, 40, 30)), null, new Point(18, 5), 31, 24);

        var tail = new StreamGeometry();
        using (var ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(-2, 3), false, false);
            ctx.BezierTo(new Point(18, -4), new Point(43, -28), new Point(51, -8), true, false);
            ctx.BezierTo(new Point(58, 9), new Point(38, 22), new Point(27, 10), true, false);
            ctx.BezierTo(new Point(19, 2), new Point(29, -5), new Point(35, 1), true, false);
        }

        tail.Freeze();

        var width = Profile.FluffyTail ? 25.0 : 19.0;
        dc.DrawGeometry(null, DogArt.P(Profile.Fur, width), tail);
        dc.DrawGeometry(null, DogArt.P(Profile.Cream, width * 0.24), tail);
        if (Profile.TanPoints)
        {
            dc.DrawEllipse(DogArt.B(Profile.Accent, 130), null, new Point(45, -8), 8, 5);
        }

        dc.Pop();
        dc.Pop();
    }

    private void DrawBody(DrawingContext dc, bool sleepy)
    {
        var breathe = sleepy ? Math.Sin(Clock * 1.0) * 0.9 : Math.Sin(Clock * 1.9) * 1.3;
        var cx = 196.0;
        var cy = 164 + breathe;

        dc.DrawEllipse(DogArt.B(Color.FromArgb(24, 68, 47, 33)), null, new Point(cx + 2, cy + 24), 65, 50);
        dc.DrawEllipse(DogArt.B(Profile.Fur), null, new Point(cx, cy), 64, 60);

        // Cream chest and belly.
        dc.DrawEllipse(DogArt.B(Profile.Cream), null, new Point(cx, cy + 12), 38, 44);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(120, Profile.FurDark.R, Profile.FurDark.G, Profile.FurDark.B)), null,
            new Point(cx - 47, cy + 4), 13, 28);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(120, Profile.FurDark.R, Profile.FurDark.G, Profile.FurDark.B)), null,
            new Point(cx + 47, cy + 4), 13, 28);

        if (Profile.Patch)
        {
            dc.DrawEllipse(DogArt.B(Profile.FurDark, 210), null, new Point(cx - 31, cy - 14), 21, 25);
        }

        if (Profile.Blaze)
        {
            dc.DrawEllipse(DogArt.B(Profile.Cream, 170), null, new Point(cx, cy - 18), 17, 28);
        }

        dc.DrawEllipse(DogArt.B(Profile.Cream, 120), null, new Point(cx - 29, cy + 52), 17, 9);
        dc.DrawEllipse(DogArt.B(Profile.Cream, 120), null, new Point(cx + 29, cy + 52), 17, 9);
    }

    private void DrawDesk(DrawingContext dc, Color accent)
    {
        var top = new LinearGradientBrush(
            Color.FromRgb(246, 225, 205),
            Color.FromRgb(232, 201, 171), 90);
        var front = new LinearGradientBrush(
            Color.FromRgb(226, 193, 161),
            Color.FromRgb(206, 166, 132), 90);

        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(30, 70, 48, 32)), null,
            new Rect(14, 202, 412, 34), 13);
        DogArt.RoundRect(dc, top, null, new Rect(18, 195, 404, 16), 8);
        DogArt.RoundRect(dc, front, null, new Rect(18, 202, 404, 30), 12);

        dc.DrawLine(new Pen(DogArt.B(Color.FromArgb(110, 255, 245, 232)), 1.2),
            new Point(31, 198), new Point(409, 198));

        // Wood grain.
        var grain = DogArt.P(Color.FromArgb(22, 120, 80, 52), 1);
        for (var i = 0; i < 4; i++)
        {
            var y = 207 + i * 6;
            dc.DrawLine(grain, new Point(54 + i * 23, y), new Point(392 - i * 17, y));
        }

        // A tiny coaster and paw mark at the left edge.
        dc.DrawEllipse(DogArt.B(Color.FromArgb(50, accent.R, accent.G, accent.B)), null, new Point(48, 211), 13, 6);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(90, accent.R, accent.G, accent.B)), null, new Point(45, 211), 2.3, 2.8);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(90, accent.R, accent.G, accent.B)), null, new Point(51, 210), 1.7, 2.2);
    }

    private void DrawKeyboard(DrawingContext dc, Color accent)
    {
        const double x0 = 76;
        const double y0 = 156;
        const double width = 212;
        const double height = 44;

        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(32, 40, 28, 20)), null,
            new Rect(x0 + 3, y0 + 5, width, height), 10);
        DogArt.RoundRect(dc, DogArt.B(Color.FromRgb(62, 57, 54)), null,
            new Rect(x0, y0, width, height), 9);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(80, 116, 105, 94)), null,
            new Rect(x0 + 1.2, y0 + 1.2, width - 2.4, 5), 4);

        var unit = (width - 12) / 11.0;
        var keyH = (height - 11) / 4.4;

        foreach (var cap in KeyboardLayout.Caps)
        {
            var keyX = x0 + 6 + cap.Column * unit;
            var keyY = y0 + 5 + cap.Row * (keyH + 1.1);
            var keyW = unit * cap.Width - 1.1;
            if (cap.Vk == 0x20)
            {
                keyW = unit * 3.5 - 1.1;
                keyX = x0 + 6 + 7.5 * unit;
            }

            var pressed = Snapshot.Keys.Contains(cap.Vk) && Morph < 0.6;
            DogArt.RoundRect(dc, DogArt.B(pressed ? accent : Color.FromRgb(92, 84, 79)), null,
                new Rect(keyX, keyY, keyW, keyH), 2.2);
            if (!pressed)
            {
                dc.DrawLine(DogArt.P(Color.FromArgb(90, 140, 128, 118), 0.8),
                    new Point(keyX + 1.5, keyY + 0.9), new Point(keyX + keyW - 1.5, keyY + 0.9));
            }

            if (keyW > 12)
            {
                var text = DogArt.MeasureText(cap.Label, 5.7);
                DogArt.Text(dc, cap.Label, 5.7,
                    pressed ? Color.FromRgb(61, 43, 31) : Color.FromArgb(220, 238, 227, 214),
                    new Point(keyX + (keyW - text.Width) / 2, keyY + (keyH - text.Height) / 2 - 0.5));
            }
        }

        // Faint glow above recently used keys.
        if (RecentTyping(0.18))
        {
            var glow = DogArt.B(Color.FromArgb(42, accent.R, accent.G, accent.B));
            dc.DrawEllipse(glow, null, new Point(164, 148), 58, 9);
            dc.DrawEllipse(glow, null, new Point(224, 148), 42, 7);
        }
    }

    private void DrawMouse(DrawingContext dc, Color accent)
    {
        var sx = (_smoothMouseX - 0.5) * 26;
        var sy = (_smoothMouseY - 0.5) * 10 - Math.Clamp(Snapshot.MouseSpeed / 1600.0, 0, 1) * 2;

        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(38, accent.R, accent.G, accent.B)), null,
            new Rect(292, 166, 56, 32), 12);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(20, 50, 38, 28)), null,
            new Rect(295, 173, 54, 28), 12);

        var mx = 320 + sx;
        var my = 184 + sy;
        dc.DrawEllipse(DogArt.B(Color.FromArgb(32, 50, 35, 25)), null, new Point(mx + 2, my + 5), 22, 15);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(73, 78, 90)), null, new Point(mx, my), 20, 13);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(88, 94, 108)), null, new Point(mx, my - 1), 18, 10);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(55, 45, 50, 60)), null, new Point(mx, my + 3), 15, 7);
        dc.DrawLine(DogArt.P(Color.FromArgb(150, 55, 60, 70), 1), new Point(mx, my - 11), new Point(mx, my - 2));
        DogArt.RoundRect(dc, DogArt.B(accent), null, new Rect(mx - 2.4, my - 9, 4.8, 7), 2.4);
        dc.DrawLine(DogArt.P(Color.FromArgb(100, 150, 158, 172), 1), new Point(mx + 8, my - 8), new Point(mx + 8, my + 1));
        dc.DrawLine(DogArt.P(Color.FromArgb(90, 45, 50, 60), 2), new Point(mx + 14, my + 11),
            new Point(mx + 18, my + 15));

        if (Snapshot.LeftDown)
        {
            dc.DrawEllipse(DogArt.B(accent, 110), null, new Point(mx - 8, my - 5), 7, 4.5);
        }

        if (Snapshot.RightDown)
        {
            dc.DrawEllipse(DogArt.B(accent, 110), null, new Point(mx + 8, my - 5), 7, 4.5);
        }

        var wheelAge = (DateTime.UtcNow - Snapshot.LastWheelAt).TotalMilliseconds;
        if (wheelAge < 650)
        {
            var up = Snapshot.WheelDirection > 0;
            DogArt.Text(dc, up ? "↑" : "↓", 9, accent, new Point(mx + 22, my - 16), FontWeights.Bold);
        }
    }

    private void DrawControllerTransition(DrawingContext dc, Color accent)
    {
        var t = SmoothStep(0, 1, Morph);
        var cx = Lerp(303, 196, t);
        var cy = Lerp(126, 176, t);
        var scale = Lerp(0.36, 1, t);
        var rotation = Lerp(24, 0, t);
        var alpha = SmoothStep(0.06, 0.9, Morph);

        if (Morph < 0.97)
        {
            var puff = (byte)(80 * Math.Sin(Math.Min(1, Morph) * Math.PI));
            dc.DrawEllipse(DogArt.B(Color.FromArgb(puff, 255, 245, 230)), null, new Point(298, 148), 20, 12);
            dc.DrawLine(DogArt.P(Color.FromArgb(puff, 180, 155, 120), 2),
                new Point(276, 130), new Point(264, 121));
            dc.DrawLine(DogArt.P(Color.FromArgb(puff, 180, 155, 120), 2),
                new Point(292, 119), new Point(290, 106));
        }

        dc.PushOpacity(Math.Clamp(alpha, 0, 1));
        dc.PushTransform(new TranslateTransform(cx, cy));
        dc.PushTransform(new RotateTransform(rotation));
        dc.PushTransform(new ScaleTransform(scale, scale));
        DrawController(dc, accent);
        dc.Pop();
        dc.Pop();
        dc.Pop();
        dc.Pop();
    }

    private void DrawController(DrawingContext dc, Color accent)
    {
        var pad = Snapshot.Gamepad;
        var connected = pad.Connected || Connected;

        DrawTrigger(dc, -58, -47, pad.LeftTrigger > 0.4, accent, true);
        DrawTrigger(dc, 58, -47, pad.RightTrigger > 0.4, accent, false);

        // Two grips first, so the front view has the classic controller
        // silhouette: broad top shell, two handles falling down/outward.
        var leftGrip = new StreamGeometry();
        using (var ctx = leftGrip.Open())
        {
            ctx.BeginFigure(new Point(-68, -6), true, true);
            ctx.BezierTo(new Point(-88, 4), new Point(-91, 34), new Point(-79, 49), true, false);
            ctx.BezierTo(new Point(-71, 59), new Point(-54, 57), new Point(-50, 43), true, false);
            ctx.LineTo(new Point(-45, 16), true, false);
            ctx.BezierTo(new Point(-56, 12), new Point(-63, 3), new Point(-68, -6), true, false);
        }

        leftGrip.Freeze();
        var rightGrip = new StreamGeometry();
        using (var ctx = rightGrip.Open())
        {
            ctx.BeginFigure(new Point(68, -6), true, true);
            ctx.BezierTo(new Point(88, 4), new Point(91, 34), new Point(79, 49), true, false);
            ctx.BezierTo(new Point(71, 59), new Point(54, 57), new Point(50, 43), true, false);
            ctx.LineTo(new Point(45, 16), true, false);
            ctx.BezierTo(new Point(56, 12), new Point(63, 3), new Point(68, -6), true, false);
        }

        rightGrip.Freeze();
        var gripBrush = new LinearGradientBrush(
            Color.FromRgb(82, 91, 111), Color.FromRgb(54, 60, 74), 90);
        var gripPen = new Pen(DogArt.B(Color.FromRgb(36, 41, 51)), 1.4);
        dc.DrawGeometry(DogArt.B(Color.FromArgb(35, 30, 22, 16)), null, leftGrip);
        dc.DrawGeometry(gripBrush, gripPen, leftGrip);
        dc.DrawGeometry(gripBrush, gripPen, rightGrip);
        dc.DrawGeometry(null,
            DogArt.P(Color.FromArgb(140, accent.R, accent.G, accent.B), 1.1), leftGrip);
        dc.DrawGeometry(null,
            DogArt.P(Color.FromArgb(140, accent.R, accent.G, accent.B), 1.1), rightGrip);

        var body = new StreamGeometry();
        using (var ctx = body.Open())
        {
            ctx.BeginFigure(new Point(-58, -38), true, true);
            ctx.BezierTo(new Point(-24, -50), new Point(24, -50), new Point(58, -38), true, false);
            ctx.BezierTo(new Point(74, -31), new Point(80, -12), new Point(74, 3), true, false);
            ctx.BezierTo(new Point(62, 19), new Point(28, 26), new Point(0, 23), true, false);
            ctx.BezierTo(new Point(-28, 26), new Point(-62, 19), new Point(-74, 3), true, false);
            ctx.BezierTo(new Point(-80, -12), new Point(-74, -31), new Point(-58, -38), true, false);
        }

        body.Freeze();

        // A darker lower shell peeking out by a few pixels gives the front view
        // some physical thickness instead of looking like a flat top-down slab.
        dc.PushTransform(new TranslateTransform(0, 5));
        dc.DrawGeometry(DogArt.B(Color.FromRgb(43, 49, 61)), null, body);
        dc.Pop();

        dc.DrawGeometry(DogArt.B(Color.FromArgb(40, 30, 22, 16)), null, body);
        dc.PushTransform(new TranslateTransform(0, 2));
        var shell = new LinearGradientBrush(
            Color.FromRgb(112, 123, 146), Color.FromRgb(65, 73, 90), 90);
        dc.DrawGeometry(shell, new Pen(DogArt.B(Color.FromRgb(38, 43, 54)), 1.6), body);
        dc.Pop();
        dc.DrawGeometry(null, new Pen(DogArt.B(Color.FromArgb(145, accent.R, accent.G, accent.B)), 1.2), body);

        // Inset face plate gives the shell a front-facing, slightly beveled look.
        var face = new StreamGeometry();
        using (var ctx = face.Open())
        {
            ctx.BeginFigure(new Point(-52, -32), true, true);
            ctx.BezierTo(new Point(-24, -43), new Point(24, -43), new Point(52, -32), true, false);
            ctx.BezierTo(new Point(65, -26), new Point(70, -11), new Point(65, 0), true, false);
            ctx.BezierTo(new Point(55, 14), new Point(28, 19), new Point(0, 16), true, false);
            ctx.BezierTo(new Point(-28, 19), new Point(-55, 14), new Point(-65, 0), true, false);
            ctx.BezierTo(new Point(-70, -11), new Point(-65, -26), new Point(-52, -32), true, false);
        }

        face.Freeze();
        dc.DrawGeometry(DogArt.B(Color.FromRgb(84, 94, 114)), null, face);

        var top = new StreamGeometry();
        using (var ctx = top.Open())
        {
            ctx.BeginFigure(new Point(-50, -33), false, false);
            ctx.BezierTo(new Point(-22, -42), new Point(22, -42), new Point(50, -33), true, false);
        }

        top.Freeze();
        dc.DrawGeometry(null, DogArt.P(Color.FromArgb(175, 174, 185, 207), 2.6), top);

        // Bumpers and triggers sit on the top edge, like a front view.
        DrawBumper(dc, -64, -35, pad.Has(0x0100), accent);
        DrawBumper(dc, 64, -35, pad.Has(0x0200), accent);

        // Face controls.
        DrawStick(dc, -34, 3, pad.LeftX, pad.LeftY, pad.Has(0x0040), accent, 15);
        DrawStick(dc, 36, 22, pad.RightX, pad.RightY, pad.Has(0x0080), accent, 12);

        var dp = new Point(-36, 23);
        var dpColor = Color.FromRgb(94, 101, 114);
        var dpOn = Color.FromRgb(225, 232, 243);
        DrawDpadArm(dc, dp, 0, -6, pad.Has(0x0001), dpColor, dpOn);
        DrawDpadArm(dc, dp, 0, 6, pad.Has(0x0002), dpColor, dpOn);
        DrawDpadArm(dc, dp, -6, 0, pad.Has(0x0004), dpColor, dpOn);
        DrawDpadArm(dc, dp, 6, 0, pad.Has(0x0008), dpColor, dpOn);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(74, 80, 92)), null, dp, 5, 5);

        DrawFaceButton(dc, 30, -12, "Y", Color.FromRgb(232, 181, 71), pad.Has(0x8000));
        DrawFaceButton(dc, 18, 0, "X", Color.FromRgb(84, 137, 210), pad.Has(0x4000));
        DrawFaceButton(dc, 42, 0, "B", Color.FromRgb(224, 101, 91), pad.Has(0x2000));
        DrawFaceButton(dc, 30, 12, "A", Color.FromRgb(97, 181, 101), pad.Has(0x1000));

        // Center paw logo.
        dc.DrawEllipse(DogArt.B(Color.FromArgb(185, accent.R, accent.G, accent.B)), null, new Point(0, 2), 9, 7);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(247, 241, 232)), null, new Point(0, 4), 3.8, 2.9);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(247, 241, 232)), null, new Point(-3.0, 1), 1.5, 1.8);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(247, 241, 232)), null, new Point(3.0, 1), 1.5, 1.8);

        if (!connected)
        {
            var label = DogArt.MeasureText("未连接", 7.5);
            DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(200, 44, 46, 52)), null,
                new Rect(-label.Width / 2 - 7, -58, label.Width + 14, 17), 8);
            DogArt.Text(dc, "未连接", 7.5, Color.FromArgb(235, 255, 244, 230),
                new Point(-label.Width / 2, -55.5));
        }
    }

    private static void DrawTrigger(DrawingContext dc, double x, double y, bool on, Color accent, bool left)
    {
        var r = new Rect(x - 15, y - 5, 30, 12);
        DogArt.RoundRect(dc, DogArt.B(on ? accent : Color.FromRgb(72, 80, 96)),
            new Pen(DogArt.B(Color.FromArgb(150, 36, 41, 51)), 0.8), r, 6);
        if (on)
        {
            DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(100, 255, 245, 220)), null,
                new Rect(r.X + 4, r.Y + 2, r.Width - 8, 2), 1);
        }

        _ = left;
    }

    private static void DrawBumper(DrawingContext dc, double x, double y, bool on, Color accent)
    {
        var brush = on ? DogArt.B(accent) : DogArt.B(Color.FromRgb(82, 91, 108));
        DogArt.RoundRect(dc, brush, new Pen(DogArt.B(Color.FromArgb(120, 36, 41, 51)), 0.8),
            new Rect(x - 15, y - 3.5, 30, 8), 4);
    }

    private static void DrawStick(DrawingContext dc, double x, double y, double sx, double sy,
        bool pressed, Color accent, double radius)
    {
        var center = new Point(x, y);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(45, 49, 58)), null, center, radius, radius);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(70, 160, 170, 188)), null, center,
            radius - 2.5, radius - 2.5);
        var cap = new Point(x + Math.Clamp(sx, -1, 1) * 5, y - Math.Clamp(sy, -1, 1) * 5);
        dc.DrawEllipse(DogArt.B(pressed ? accent : Color.FromRgb(89, 96, 110)), null, cap,
            radius - 5, radius - 5);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(70, 255, 255, 255)), null,
            new Point(cap.X - 3, cap.Y - 3.5), 3.8, 2.8);
    }

    private static void DrawDpadArm(DrawingContext dc, Point center, double dx, double dy,
        bool on, Color normal, Color onColor)
    {
        var p = new Point(center.X + dx, center.Y + dy);
        DogArt.RoundRect(dc, DogArt.B(on ? onColor : normal), null,
            new Rect(p.X - 4.5, p.Y - 3.2, 9, 6.4), 2.4);
    }

    private static void DrawFaceButton(DrawingContext dc, double x, double y, string label, Color color, bool pressed)
    {
        var c = pressed ? Color.FromRgb(255, 255, 255) : color;
        dc.DrawEllipse(DogArt.B(Color.FromArgb(35, 20, 20, 20)), null, new Point(x + 1, y + 2), 8, 8);
        dc.DrawEllipse(DogArt.B(c), null, new Point(x, y), 7.5, 7.5);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(80, 255, 255, 255)), null, new Point(x - 2, y - 2.2), 2.6, 1.9);
        var size = DogArt.MeasureText(label, 6.6);
        DogArt.Text(dc, label, 6.6, pressed ? Color.FromRgb(55, 45, 34) : Color.FromArgb(240, 255, 252, 244),
            new Point(x - size.Width / 2, y - size.Height / 2 - 0.6), FontWeights.Bold);
    }

    private void DrawArmsAndPaws(DrawingContext dc, Color accent)
    {
        var leftShoulder = new Point(158, 151);
        var rightShoulder = new Point(234, 151);
        var typing = RecentTyping(0.2);
        var padT = SmoothStep(0.22, 0.8, Morph);
        var armAlpha = 1 - SmoothStep(0.32, 0.9, padT);
        if (armAlpha <= 0.01)
        {
            // In gamepad mode the pup is lying on the controller, not holding
            // it. Hide the arms so the face mapping stays readable.
            return;
        }

        dc.PushOpacity(armAlpha);
        var leftKeyboard = new Point(142, 184 + (typing ? 3 : 0));
        var rightMouse = new Point(300 + (_smoothMouseX - 0.5) * 26,
            177 + (_smoothMouseY - 0.5) * 10 - Math.Clamp(Snapshot.MouseSpeed / 1600.0, 0, 1) * 2);
        var leftPad = new Point(130, 166);
        var rightPad = new Point(262, 166);

        var leftPaw = LerpPoint(leftKeyboard, leftPad, padT);
        var rightPaw = LerpPoint(rightMouse, rightPad, padT);
        var leftElbow = LerpPoint(new Point(150, 170), new Point(146, 168), padT);
        var rightElbow = LerpPoint(new Point(268, 174), new Point(248, 168), padT);

        dc.DrawEllipse(DogArt.B(Profile.Fur), null, leftShoulder, 17, 15);
        dc.DrawEllipse(DogArt.B(Profile.Fur), null, rightShoulder, 17, 15);
        DrawArm(dc, Profile, leftShoulder, leftElbow, leftPaw);
        DrawArm(dc, Profile, rightShoulder, rightElbow, rightPaw);

        DogArt.DrawPaw(dc, Profile, leftPaw, padT > 0.5 ? -20 : -12, padT > 0.5 ? 1.12 : 1.06,
            typing && padT < 0.4);
        DogArt.DrawPaw(dc, Profile, rightPaw, padT > 0.5 ? 20 : 10, padT > 0.5 ? 1.12 : 1.06,
            Snapshot.LeftDown && padT < 0.4);

        if (typing && padT < 0.4)
        {
            var lineColor = Color.FromArgb(130, accent.R, accent.G, accent.B);
            dc.DrawLine(DogArt.P(lineColor, 1.6), new Point(125, 171), new Point(119, 166));
            dc.DrawLine(DogArt.P(lineColor, 1.6), new Point(132, 167), new Point(129, 160));
        }

        dc.Pop();
    }

    private static void DrawArm(DrawingContext dc, PetProfile profile, Point shoulder, Point elbow, Point paw)
    {
        var arm = new StreamGeometry();
        using (var ctx = arm.Open())
        {
            ctx.BeginFigure(shoulder, false, false);
            ctx.QuadraticBezierTo(elbow, paw, true, false);
        }

        arm.Freeze();
        dc.DrawGeometry(null, DogArt.P(profile.Fur, 18), arm);
        dc.DrawGeometry(null, DogArt.P(Color.FromArgb(90, profile.Cream.R, profile.Cream.G, profile.Cream.B), 3), arm);
        dc.DrawEllipse(DogArt.B(profile.Fur), null, paw, 9, 8);
    }

    private void DrawCollar(DrawingContext dc, Color accent)
    {
        DogArt.RoundRect(dc, DogArt.B(accent), null, new Rect(168, 138, 56, 9), 4.5);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(90, 255, 245, 230)), null, new Rect(171, 139, 50, 2), 1);
        dc.DrawEllipse(DogArt.B(Color.FromRgb(242, 186, 80)), null, new Point(196, 149), 6, 6);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(150, 255, 238, 180)), null, new Point(194, 147.5), 2, 2);
    }

    private void DrawBubbles(DrawingContext dc, Color accent)
    {
        var now = DateTime.UtcNow;
        var visible = new HashSet<Bubble>();
        visible.UnionWith(Bubbles.Where(b => b.Kind == BubbleKind.Key).OrderByDescending(b => b.Born).Take(3));
        visible.UnionWith(Bubbles.Where(b => b.Kind == BubbleKind.Gamepad).OrderByDescending(b => b.Born).Take(2));
        visible.UnionWith(Bubbles.Where(b => b.Kind == BubbleKind.Mouse).OrderByDescending(b => b.Born).Take(2));
        visible.UnionWith(Bubbles.Where(b => b.Kind == BubbleKind.System).OrderByDescending(b => b.Born).Take(1));

        foreach (var bubble in Bubbles.OrderBy(b => b.Born))
        {
            if (!visible.Contains(bubble))
            {
                continue;
            }

            var age = (now - bubble.Born).TotalSeconds;
            if (age < 0 || age > bubble.Life)
            {
                continue;
            }

            var t = age / bubble.Life;
            var opacity = 1 - SmoothStep(0.62, 1, t);
            var rise = EaseOutCubic(Math.Min(1, age / 0.22)) * 15;
            var pop = 0.82 + 0.18 * EaseOutCubic(Math.Min(1, age / 0.16));
            var color = bubble.Kind switch
            {
                BubbleKind.Mouse => Color.FromRgb(83, 158, 148),
                BubbleKind.Gamepad => GamepadAccent,
                BubbleKind.System => Color.FromRgb(125, 115, 105),
                _ => accent
            };

            var text = bubble.Text.Length > 6 ? bubble.Text[..6] : bubble.Text;
            var measured = DogArt.MeasureText(text, 9.2, FontWeights.SemiBold);
            var isKey = bubble.Kind == BubbleKind.Key;
            var bubbleW = isKey ? Math.Max(28, measured.Width + 14) : Math.Max(30, measured.Width + 16);
            const double bubbleH = 24.0;
            var (bx, by, angle) = BubblePlacement(bubble, bubbleW, bubbleH, rise);
            bx = Math.Clamp(bx, 4, 436 - bubbleW);
            by = Math.Clamp(by, 4, 230 - bubbleH);

            dc.PushOpacity(Math.Clamp(opacity, 0, 1));
            dc.PushTransform(new TranslateTransform(bx + bubbleW / 2, by + bubbleH / 2));
            dc.PushTransform(new RotateTransform(angle));
            dc.PushTransform(new ScaleTransform(pop, pop));
            dc.PushTransform(new TranslateTransform(-bubbleW / 2, -bubbleH / 2));

            if (isKey)
            {
                DrawKeyBubble(dc, bubbleW, bubbleH, text, measured, color);
            }
            else
            {
                DrawPillBubble(dc, bubbleW, bubbleH, text, measured, color);
            }

            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
            dc.Pop();
        }
    }

    private static (double X, double Y, double Angle) BubblePlacement(
        Bubble bubble, double width, double height, double rise)
    {
        var slot = bubble.Slot % 5;
        double ax;
        double ay;

        switch (bubble.Kind)
        {
            case BubbleKind.Key:
            {
                var cap = KeyboardLayout.Caps.FirstOrDefault(c => c.Vk == bubble.VirtualKey);
                if (cap is not null)
                {
                    const double x0 = 76;
                    const double keyboardWidth = 212;
                    var unit = (keyboardWidth - 12) / 11.0;
                    ax = x0 + 6 + (cap.Column + cap.Width / 2) * unit;
                }
                else
                {
                    ax = 182;
                }

                ax += (slot * 13 % 9) - 4;
                ay = 145 - (slot % 2) * 24;
                break;
            }
            case BubbleKind.Gamepad:
                ax = slot % 2 == 0 ? 105 : 302;
                ay = 158 - (slot / 2) * 26;
                break;
            case BubbleKind.Mouse:
                ax = 318 + (slot % 2 - 0.5) * 26;
                ay = 158 - (slot % 2) * 22;
                break;
            default:
                ax = 292;
                ay = 72;
                break;
        }

        var angle = (slot * 7 % 5 - 2) * 1.4;
        return (ax - width / 2, ay - height / 2 - rise, angle);
    }

    private static void DrawKeyBubble(DrawingContext dc, double w, double h, string text,
        Size measured, Color color)
    {
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(45, 55, 40, 28)), null,
            new Rect(1.5, 3, w, h), 7);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(250, 255, 252, 246)),
            new Pen(DogArt.B(Color.FromArgb(155, color.R, color.G, color.B)), 1.2),
            new Rect(0, 0, w, h), 7);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(46, color.R, color.G, color.B)), null,
            new Rect(2, 2, w - 4, 7), 4);

        DogArt.Text(dc, text, 9.4, Color.FromRgb(64, 51, 42),
            new Point((w - measured.Width) / 2, (h - measured.Height) / 2 - 0.6),
            FontWeights.SemiBold);

        var tail = new StreamGeometry();
        using (var ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(w / 2 - 3.5, h - 1), true, true);
            ctx.LineTo(new Point(w / 2 + 3.5, h - 1), true, true);
            ctx.LineTo(new Point(w / 2, h + 5), true, true);
        }

        tail.Freeze();
        dc.DrawGeometry(DogArt.B(Color.FromArgb(235, 255, 252, 246)), null, tail);
        dc.DrawLine(DogArt.P(Color.FromArgb(60, color.R, color.G, color.B), 1),
            new Point(w / 2, h + 4), new Point(w / 2, h + 8));
    }

    private static void DrawPillBubble(DrawingContext dc, double w, double h, string text,
        Size measured, Color color)
    {
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(35, 60, 45, 30)), null,
            new Rect(1.5, 3, w, h), 9);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(246, 255, 252, 246)),
            new Pen(DogArt.B(Color.FromArgb(110, color.R, color.G, color.B)), 1.1),
            new Rect(0, 0, w, h), 9);
        DogArt.RoundRect(dc, DogArt.B(Color.FromArgb(38, color.R, color.G, color.B)), null,
            new Rect(3, 2.5, w - 6, 6), 4);

        DogArt.Text(dc, text, 9.2, Color.FromRgb(66, 55, 46),
            new Point((w - measured.Width) / 2, (h - measured.Height) / 2 - 0.7),
            FontWeights.SemiBold);

        var tail = new StreamGeometry();
        using (var ctx = tail.Open())
        {
            ctx.BeginFigure(new Point(w / 2 - 4, h - 1), true, true);
            ctx.LineTo(new Point(w / 2 + 4, h - 1), true, true);
            ctx.LineTo(new Point(w / 2, h + 5), true, true);
        }

        tail.Freeze();
        dc.DrawGeometry(DogArt.B(Color.FromArgb(230, 255, 252, 246)), null, tail);
    }

    private void DrawMouseFeedback(DrawingContext dc, Color accent)
    {
        const double x0 = 304;
        const double x1 = 424;
        const double y0 = 56;
        const double y1 = 156;
        var mx = x0 + _smoothMouseX * (x1 - x0);
        var my = y0 + _smoothMouseY * (y1 - y0);
        var now = DateTime.UtcNow;

        // Soft aura instead of a panel: the pointer feels like a little spirit
        // floating next to the desk.
        var aura = new RadialGradientBrush(
            Color.FromArgb(46, accent.R, accent.G, accent.B),
            Color.FromArgb(0, accent.R, accent.G, accent.B))
        {
            Center = new Point(0.5, 0.5),
            GradientOrigin = new Point(0.45, 0.45),
            RadiusX = 0.5,
            RadiusY = 0.5
        };
        dc.DrawEllipse(aura, null, new Point(mx, my), 27, 27);

        var trail = Snapshot.Trail;
        if (trail.Count > 1)
        {
            var line = new StreamGeometry();
            using (var ctx = line.Open())
            {
                ctx.BeginFigure(new Point(
                    x0 + trail[0].X * (x1 - x0),
                    y0 + trail[0].Y * (y1 - y0)), false, false);
                for (var i = 1; i < trail.Count; i++)
                {
                    ctx.LineTo(new Point(
                        x0 + trail[i].X * (x1 - x0),
                        y0 + trail[i].Y * (y1 - y0)), true, false);
                }
            }

            line.Freeze();
            dc.DrawGeometry(null, DogArt.P(Color.FromArgb(34, accent.R, accent.G, accent.B), 3.2), line);
        }

        foreach (var point in trail)
        {
            var age = (now - point.At).TotalMilliseconds;
            var a = Math.Clamp(1 - age / 900.0, 0, 1);
            if (a <= 0)
            {
                continue;
            }

            var px = x0 + point.X * (x1 - x0);
            var py = y0 + point.Y * (y1 - y0);
            dc.DrawEllipse(DogArt.B(Color.FromArgb((byte)(72 * a), accent.R, accent.G, accent.B)), null,
                new Point(px, py), 1.2 + a * 2.6, 1.2 + a * 2.6);
        }

        var clickAge = (now - Snapshot.LastMouseButtonAt).TotalMilliseconds;
        if (clickAge >= 0 && clickAge < 440)
        {
            var p = clickAge / 440.0;
            var ringColor = Snapshot.LastMouseButtonRight
                ? Color.FromRgb(220, 124, 111)
                : accent;
            dc.DrawEllipse(null,
                DogArt.P(Color.FromArgb((byte)(190 * (1 - p)), ringColor.R, ringColor.G, ringColor.B), 2),
                new Point(mx, my), 9 + p * 15, 9 + p * 15);
        }

        // A little paw follows the pointer instead of a second system cursor.
        dc.PushTransform(new TranslateTransform(mx, my));
        dc.PushTransform(new RotateTransform(-12));
        dc.DrawEllipse(DogArt.B(Color.FromArgb(55, 40, 28, 18)), null, new Point(1.5, 2.5), 8.5, 7.5);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(235, accent.R, accent.G, accent.B)), null,
            new Point(0, 1.5), 6.6, 5.3);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(210, 255, 250, 240)), null,
            new Point(-4.4, -4.2), 2.2, 2.7);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(210, 255, 250, 240)), null,
            new Point(-0.3, -6.0), 2.2, 2.8);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(210, 255, 250, 240)), null,
            new Point(4.1, -4.4), 2.2, 2.7);
        dc.DrawEllipse(DogArt.B(Color.FromArgb(220, 255, 250, 240)), null,
            new Point(0.0, 0.8), 2.2, 1.9);
        dc.Pop();
        dc.Pop();

        var wheelAge = (now - Snapshot.LastWheelAt).TotalMilliseconds;
        if (wheelAge >= 0 && wheelAge < 500)
        {
            var fade = 1 - wheelAge / 500.0;
            var up = Snapshot.WheelDirection > 0;
            var arrowPen = DogArt.P(Color.FromArgb((byte)(170 * fade), accent.R, accent.G, accent.B), 1.8);
            var cy = my + (up ? 23 : 28);
            dc.DrawLine(arrowPen, new Point(mx - 4, cy), new Point(mx, cy - 4));
            dc.DrawLine(arrowPen, new Point(mx, cy - 4), new Point(mx + 4, cy));
        }
    }

    private void DrawSleepMarks(DrawingContext dc)
    {
        var phase = (Clock * 0.7) % 1.0;
        for (var i = 0; i < 3; i++)
        {
            var p = (phase + i * 0.28) % 1.0;
            var alpha = (byte)(Math.Sin(p * Math.PI) * 140);
            DogArt.Text(dc, "z", 8 + i * 2.6, Color.FromArgb(alpha, 109, 139, 170),
                new Point(246 + p * 15, 55 - p * 24), FontWeights.Bold);
        }
    }

    private void UpdateSmoothMouse()
    {
        var tx = Math.Clamp(Snapshot.NormX, 0, 1);
        var ty = Math.Clamp(Snapshot.NormY, 0, 1);
        if (_lastMouseClock < 0)
        {
            _smoothMouseX = tx;
            _smoothMouseY = ty;
            _lastMouseClock = Clock;
            return;
        }

        var dt = Math.Clamp(Clock - _lastMouseClock, 0, 0.1);
        _lastMouseClock = Clock;
        var k = 1 - Math.Exp(-dt * 24.0);
        _smoothMouseX += (tx - _smoothMouseX) * k;
        _smoothMouseY += (ty - _smoothMouseY) * k;
    }

    private Point LookVector()
    {
        var lx = Math.Clamp((Snapshot.NormX - 0.5) * 2.2, -1, 1);
        var ly = Math.Clamp((Snapshot.NormY - 0.5) * 2.2, -1, 1);
        lx = Lerp(lx, 0, SmoothStep(0.3, 0.9, Morph));
        ly = Lerp(ly, 1, SmoothStep(0.3, 0.9, Morph));
        return new Point(lx, ly);
    }

    private double HeadBob()
    {
        var typing = RecentTyping(0.2);
        return Math.Sin(Clock * 1.7) * 1.1 + (typing ? Math.Sin(Clock * 12) * 1.8 : 0);
    }

    private double HeadTilt(bool sleepy)
    {
        if (sleepy)
        {
            return 4.5;
        }

        return Math.Sin(Clock * 1.1) * 1.6 + Math.Sin(Clock * 2.3) * 0.5;
    }

    private bool RecentTyping(double seconds)
    {
        var now = DateTime.UtcNow;
        return Bubbles.Any(b => b.Kind == BubbleKind.Key && (now - b.Born).TotalSeconds < seconds);
    }

    private static double BlinkAmount(double clock)
    {
        var phase = clock % 5.2;
        if (phase < 0.13)
        {
            return Math.Sin(phase / 0.13 * Math.PI);
        }

        var second = phase - 5.0;
        if (second > 0 && second < 0.1)
        {
            return Math.Sin(second / 0.1 * Math.PI);
        }

        return 0;
    }

    private static double SmoothStep(double a, double b, double x)
    {
        if (a == b)
        {
            return x >= b ? 1 : 0;
        }

        var t = Math.Clamp((x - a) / (b - a), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static double EaseOutCubic(double t)
    {
        var p = 1 - Math.Clamp(t, 0, 1);
        return 1 - p * p * p;
    }

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;

    private static Point LerpPoint(Point a, Point b, double t) =>
        new(Lerp(a.X, b.X, t), Lerp(a.Y, b.Y, t));

    private static Color LerpColor(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromRgb(
            (byte)(a.R + (b.R - a.R) * t),
            (byte)(a.G + (b.G - a.G) * t),
            (byte)(a.B + (b.B - a.B) * t));
    }
}
