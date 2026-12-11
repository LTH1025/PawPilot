using Stopwatch = System.Diagnostics.Stopwatch;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using PawPilot.Input;
using PawPilot.Models;

namespace PawPilot.UI;

public enum PetMode
{
    Keyboard,
    Gamepad
}

public partial class MainWindow : Window
{
    private readonly InputHub _hub;
    private readonly GamepadMonitor _gamepad;
    private readonly AppSettings _settings;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly List<Bubble> _bubbles = new();
    private readonly bool _demo;
    private readonly bool _preview;

    private PetProfile _profile;
    private PetMode _mode = PetMode.Keyboard;
    private double _morph;
    private double _lastFrame;
    private double _demoCycle;
    private double _previewCycle;
    private bool _previewPadOn;
    private int _demoStep = -1;
    private int _demoPhase = -1;
    private DateTime _demoMouseUpAt = DateTime.MinValue;
    private int _bubbleSlot;
    private bool _allowClose;
    private bool _positionReady;
    private HwndSource? _source;
    private const int WmNcHitTest = 0x0084;

    public MainWindow(InputHub hub, GamepadMonitor gamepad, AppSettings settings, bool demo, bool preview)
    {
        InitializeComponent();
        _hub = hub;
        _gamepad = gamepad;
        _settings = settings;
        _demo = demo;
        _preview = preview;
        _profile = PetCatalog.Find(settings.PetId);

        _hub.Activity += HubOnActivity;
        _gamepad.ConnectionChanged += GamepadOnConnectionChanged;

        ApplySettings(keepCorner: false);
        RestorePosition();
        if (_demo)
        {
            HoverControls.Visibility = Visibility.Collapsed;
        }

        Loaded += OnLoaded;
        Closing += OnClosing;
        SourceInitialized += OnSourceInitialized;
        LocationChanged += (_, _) =>
        {
            if (_positionReady)
            {
                SavePosition();
            }
        };

        CompositionTarget.Rendering += OnRendering;

        Stage.Profile = _profile;
        UpdateModeChrome();
    }

    public AppSettings Settings => _settings;
    public PetMode Mode => _mode;
    public bool AllowClose
    {
        get => _allowClose;
        set => _allowClose = value;
    }

    public bool HooksAvailable { get; set; } = true;

    public void ApplySettings(bool keepCorner = true)
    {
        var oldWidth = ActualWidth > 0 ? ActualWidth : Width;
        var oldHeight = ActualHeight > 0 ? ActualHeight : Height;
        var oldRight = Left + oldWidth;
        var oldBottom = Top + oldHeight;

        var scale = Math.Clamp(_settings.Scale, 0.8, 1.35);
        Width = 440 * scale;
        Height = 234 * scale;
        Topmost = _settings.Topmost;

        if (keepCorner && _positionReady)
        {
            Left = oldRight - Width;
            Top = oldBottom - Height;
            ClampToScreen();
        }

        _profile = PetCatalog.Find(_settings.PetId);
        Stage.Profile = _profile;
        Stage.ShowBubbles = _settings.ShowBubbles;
        Stage.ShowMouseFeedback = _settings.ShowRadar;
        Stage.IdleSleep = _settings.IdleSleep;
        UpdateModeChrome();
        Stage.InvalidateVisual();
    }

    public void SetPet(PetProfile profile)
    {
        _profile = profile;
        _settings.PetId = profile.Id;
        Stage.Profile = profile;
        UpdateModeChrome();
        Stage.InvalidateVisual();
    }

    public void ToggleManualMode()
    {
        SwitchTo(_mode == PetMode.Keyboard ? PetMode.Gamepad : PetMode.Keyboard);
    }

    public void ShowToast(string text)
    {
        AddBubble(new InputActivity { Kind = ActivityKind.System, Label = text });
    }

    public void ResetPosition()
    {
        _positionReady = false;
        var area = SystemParameters.WorkArea;
        Left = Math.Max(area.Left + 16, area.Right - Width - 26);
        Top = Math.Max(area.Top + 16, area.Bottom - Height - 22);
        _positionReady = true;
        SavePosition();
        ShowToast("回到右下角啦");
    }

    public void SavePosition()
    {
        if (!_positionReady || WindowState != WindowState.Normal)
        {
            return;
        }

        _settings.WindowLeft = Left;
        _settings.WindowTop = Top;
        SettingsStore.Save(_settings);
    }

    public void ShowFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Topmost = _settings.Topmost;
        Activate();
        _lastFrame = _clock.Elapsed.TotalSeconds;
        CompositionTarget.Rendering -= OnRendering;
        CompositionTarget.Rendering += OnRendering;
    }

    public void HideToTray()
    {
        SavePosition();
        CompositionTarget.Rendering -= OnRendering;
        Hide();
        App.CurrentApp?.NotifyHidden();
    }

    private double _lastRenderTick = -1;

    private void OnRendering(object? sender, EventArgs e)
    {
        if (e is RenderingEventArgs args)
        {
            var tick = args.RenderingTime.TotalSeconds;
            if (Math.Abs(tick - _lastRenderTick) < 0.0005)
            {
                return;
            }

            _lastRenderTick = tick;
        }

        OnFrame(null, EventArgs.Empty);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _positionReady = true;
        _lastFrame = _clock.Elapsed.TotalSeconds;
        ClampToScreen();
        if (!_demo && !_settings.HasSeenTrayHint)
        {
            _settings.HasSeenTrayHint = true;
            SettingsStore.Save(_settings);
            ShowToast("右键打开设置");
        }
        else if (_preview)
        {
            _previewCycle = _clock.Elapsed.TotalSeconds;
        }
        else if (_demo)
        {
            _demoCycle = _clock.Elapsed.TotalSeconds;
        }
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        if (now - _lastFrame < 1.0 / 70.0)
        {
            return;
        }

        var dt = Math.Clamp(now - _lastFrame, 0, 0.08);
        _lastFrame = now;

        _hub.PollKeyboardAndMouse();
        _hub.SampleMouse();
        if (_preview)
        {
            UpdatePreview(now);
        }
        else if (_demo)
        {
            UpdateDemo(now);
        }
        else
        {
            _gamepad.Poll();
        }

        if (_demoMouseUpAt != DateTime.MinValue && DateTime.UtcNow >= _demoMouseUpAt)
        {
            _hub.MouseUp("左键");
            _demoMouseUpAt = DateTime.MinValue;
        }

        var snapshot = _hub.Snapshot();

        var target = _mode == PetMode.Gamepad ? 1.0 : 0.0;
        if (Math.Abs(_morph - target) > 0.0005)
        {
            var step = dt / 0.72;
            _morph = _morph < target ? Math.Min(target, _morph + step) : Math.Max(target, _morph - step);
        }
        else
        {
            _morph = target;
        }

        var idle = Math.Max(0, (DateTime.UtcNow - snapshot.LastActivity).TotalSeconds);

        Stage.Snapshot = snapshot;
        Stage.Bubbles = _bubbles.ToArray();
        Stage.Morph = _morph;
        Stage.Clock = now;
        Stage.IdleSeconds = idle;
        Stage.Connected = snapshot.Gamepad.Connected;
        Stage.InvalidateVisual();

        _bubbles.RemoveAll(b => (DateTime.UtcNow - b.Born).TotalSeconds > b.Life + 0.3);
    }

    private void HubOnActivity(InputActivity activity)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => HubOnActivity(activity));
            return;
        }

        if (_preview)
        {
            return;
        }

        // Mouse movement is eye candy and cursor feedback only. It never
        // changes modes.
        if (activity.Label == "鼠标移动")
        {
            return;
        }

        AddBubble(activity);

        if (!_settings.AutoSwitch)
        {
            return;
        }

        switch (activity.Kind)
        {
            case ActivityKind.Gamepad when _mode == PetMode.Keyboard:
                // Any real gamepad action takes over; ignore only tiny
                // analog drift so a resting controller cannot steal the mode.
                if (activity.Strength >= 0.35)
                {
                    SwitchTo(PetMode.Gamepad);
                }

                break;
            case ActivityKind.Keyboard when _mode == PetMode.Gamepad:
                // Exactly the requested rule: any keyboard key returns to
                // keyboard mode. Mouse clicks and movement do not.
                SwitchTo(PetMode.Keyboard);
                break;
        }
    }

    private void AddBubble(InputActivity activity)
    {
        var kind = activity.Kind switch
        {
            ActivityKind.Keyboard => BubbleKind.Key,
            ActivityKind.Mouse => BubbleKind.Mouse,
            ActivityKind.Gamepad => BubbleKind.Gamepad,
            _ => BubbleKind.System
        };

        var side = activity.Kind == ActivityKind.Keyboard ? SideOfKey(activity.VirtualKey) : 0;
        _bubbles.Add(new Bubble
        {
            Text = activity.Label,
            Kind = kind,
            Born = DateTime.UtcNow,
            Slot = _bubbleSlot,
            Side = side,
            VirtualKey = activity.VirtualKey,
            Life = kind == BubbleKind.System ? 1.65 : 1.4
        });

        _bubbleSlot = (_bubbleSlot + 1) % 5;
        while (_bubbles.Count > 6)
        {
            _bubbles.RemoveAt(0);
        }
    }

    private void SwitchTo(PetMode target)
    {
        if (_mode == target)
        {
            return;
        }

        _mode = target;
        UpdateModeChrome();
        if (!_preview)
        {
            AddBubble(new InputActivity
            {
                Kind = ActivityKind.System,
                Label = target == PetMode.Gamepad ? "拿出手柄" : "收起手柄"
            });
        }
    }

    private void UpdateModeChrome()
    {
        if (ModeText is null || ModeDot is null || ModePill is null)
        {
            return;
        }

        if (_mode == PetMode.Gamepad)
        {
            ModeText.Text = "手柄";
            ModeText.Foreground = new SolidColorBrush(Color.FromRgb(62, 89, 148));
            ModePill.Background = Brushes.Transparent;
            ModeDot.Fill = new SolidColorBrush(Color.FromRgb(104, 139, 211));
        }
        else
        {
            ModeText.Text = "键鼠";
            ModeText.Foreground = new SolidColorBrush(Color.FromRgb(126, 78, 45));
            ModePill.Background = Brushes.Transparent;
            ModeDot.Fill = DogArt.B(_profile.Accent);
        }
    }

    private void GamepadOnConnectionChanged(bool connected)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.BeginInvoke(() => GamepadOnConnectionChanged(connected));
            return;
        }

        AddBubble(new InputActivity
        {
            Kind = ActivityKind.System,
            Label = connected ? "手柄已连接" : "手柄已断开"
        });

        // A disconnect is not a keyboard input. Keep the pup in gamepad mode
        // (showing "未连接") until the user actually presses a key, so an
        // unstable Bluetooth link cannot flip the mode by itself.
    }

    private void UpdatePreview(double now)
    {
        var elapsed = now - _previewCycle;
        if (elapsed > 6.6)
        {
            _previewCycle = now;
            elapsed = 0;
            SwitchTo(PetMode.Keyboard);
            _hub.UpdateGamepad(new GamepadSnapshot(), Array.Empty<InputActivity>());
            _previewPadOn = false;
        }

        if (elapsed < 1.35)
        {
            if (_mode == PetMode.Gamepad)
            {
                SwitchTo(PetMode.Keyboard);
            }

            if (_previewPadOn)
            {
                _hub.UpdateGamepad(new GamepadSnapshot(), Array.Empty<InputActivity>());
                _previewPadOn = false;
            }
        }
        else if (elapsed < 4.55)
        {
            if (_mode == PetMode.Keyboard)
            {
                SwitchTo(PetMode.Gamepad);
            }

            var pressed = elapsed is > 2.1 and < 2.55 || elapsed is > 3.2 and < 3.55;
            var pad = new GamepadSnapshot
            {
                Connected = true,
                Index = 0,
                Name = "Xbox 手柄",
                Buttons = pressed ? (ushort)0x1000 : (ushort)0,
                LeftX = Math.Sin(now * 1.2) * 0.35,
                LeftY = Math.Cos(now * 1.1) * 0.3,
                RightX = Math.Sin(now * 0.8) * 0.22,
                RightY = Math.Cos(now * 0.9) * 0.2
            };
            _hub.UpdateGamepad(pad, Array.Empty<InputActivity>());
            _previewPadOn = true;
        }
        else
        {
            if (_mode == PetMode.Gamepad)
            {
                SwitchTo(PetMode.Keyboard);
            }

            if (_previewPadOn)
            {
                _hub.UpdateGamepad(new GamepadSnapshot(), Array.Empty<InputActivity>());
                _previewPadOn = false;
            }
        }
    }

    private void UpdateDemo(double now)
    {
        if (now - _demoCycle > 12)
        {
            _demoCycle = now;
            _demoStep = -1;
            _demoPhase = -1;
            _hub.UpdateGamepad(new GamepadSnapshot(), Array.Empty<InputActivity>());
            if (_mode == PetMode.Gamepad)
            {
                SwitchTo(PetMode.Keyboard);
            }
        }

        var elapsed = now - _demoCycle;
        var phase = elapsed < 3.7 ? 0 : elapsed < 9.4 ? 1 : 2;
        var step = (int)(elapsed / 0.58);

        if (phase != _demoPhase)
        {
            _demoPhase = phase;
            _demoStep = -1;
            if (phase == 1)
            {
                SwitchTo(PetMode.Gamepad);
            }
            else if (phase == 2)
            {
                _hub.UpdateGamepad(new GamepadSnapshot(), Array.Empty<InputActivity>());
                SwitchTo(PetMode.Keyboard);
            }
        }

        if (step == _demoStep)
        {
            return;
        }

        _demoStep = step;

        if (phase == 0 || phase == 2)
        {
            var keys = new[] { 0x57, 0x41, 0x53, 0x44, 0x51, 0x45, 0x20, 0x52 };
            _hub.PulseKey(keys[Math.Abs(step) % keys.Length], 150);
            if (step % 4 == 1)
            {
                _hub.MouseDown("左键");
                _demoMouseUpAt = DateTime.UtcNow.AddMilliseconds(180);
            }
        }
        else
        {
            var buttons = new ushort[] { 0x1000, 0x2000, 0x4000, 0x8000, 0x0100, 0x0001, 0x0008, 0x0200 };
            var labels = new[] { "A", "B", "X", "Y", "LB", "十字键 ↑", "十字键 →", "RB" };
            var index = Math.Abs(step) % buttons.Length;
            var pad = new GamepadSnapshot
            {
                Connected = true,
                Index = 0,
                Name = "Xbox 手柄",
                Buttons = buttons[index],
                LeftX = Math.Sin(now * 2.2) * 0.65,
                LeftY = Math.Cos(now * 1.9) * 0.55,
                RightX = Math.Sin(now * 1.4) * 0.5,
                RightY = Math.Cos(now * 2.4) * 0.45,
                LeftTrigger = (step % 5 == 0) ? 0.8 : 0.0,
                RightTrigger = (step % 7 == 0) ? 0.9 : 0.0
            };
            _hub.UpdateGamepad(pad, new[]
            {
                new InputActivity
                {
                    Kind = ActivityKind.Gamepad,
                    Label = labels[index],
                    At = DateTime.UtcNow
                }
            });
        }
    }

    private void RestorePosition()
    {
        var area = SystemParameters.WorkArea;
        var virtualLeft = SystemParameters.VirtualScreenLeft;
        var virtualTop = SystemParameters.VirtualScreenTop;
        var virtualRight = virtualLeft + SystemParameters.VirtualScreenWidth;
        var virtualBottom = virtualTop + SystemParameters.VirtualScreenHeight;

        var left = _settings.WindowLeft;
        var top = _settings.WindowTop;
        if (left is null || top is null ||
            left < virtualLeft - 40 || top < virtualTop - 40 ||
            left > virtualRight - 120 || top > virtualBottom - 100)
        {
            left = Math.Max(area.Left + 16, area.Right - Width - 26);
            top = Math.Max(area.Top + 16, area.Bottom - Height - 22);
        }

        Left = left.Value;
        Top = top.Value;
    }

    private void ClampToScreen()
    {
        var left = SystemParameters.VirtualScreenLeft;
        var top = SystemParameters.VirtualScreenTop;
        var right = left + SystemParameters.VirtualScreenWidth;
        var bottom = top + SystemParameters.VirtualScreenHeight;
        Left = Math.Clamp(Left, left - 20, right - 100);
        Top = Math.Clamp(Top, top - 10, bottom - 80);
    }

    private static int SideOfKey(int vk)
    {
        return vk switch
        {
            0x51 or 0x57 or 0x45 or 0x52 or 0x54 => 0,
            0x41 or 0x53 or 0x44 or 0x46 or 0x47 => 0,
            0x5A or 0x58 or 0x43 or 0x56 or 0x42 => 0,
            0x31 or 0x32 or 0x33 or 0x34 or 0x35 => 0,
            0xA0 or 0xA2 or 0xA4 or 0x09 or 0x1B => 0,
            _ => 1
        };
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _source = HwndSource.FromHwnd(new WindowInteropHelper(this).Handle);
        _source?.AddHook(WndProc);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmNcHitTest)
        {
            return IntPtr.Zero;
        }

        try
        {
            var packed = lParam.ToInt32();
            var screen = new Point((short)(packed & 0xFFFF), (short)((packed >> 16) & 0xFFFF));
            var client = PointFromScreen(screen);
            var designX = client.X / Math.Max(0.001, ActualWidth / 440.0);
            var designY = client.Y / Math.Max(0.001, ActualHeight / 234.0);

            if (!IsInteractivePoint(designX, designY))
            {
                handled = true;
                return new IntPtr(-1); // HTTRANSPARENT
            }
        }
        catch
        {
            // Fall back to a normal hit-test.
        }

        return IntPtr.Zero;
    }

    private static bool IsInteractivePoint(double x, double y)
    {
        // The invisible top-right strip reveals the tiny control capsule.
        if (x >= 292 && x <= 438 && y >= 0 && y <= 48)
        {
            return true;
        }

        // Head and ears.
        if (x >= 126 && x <= 272 && y >= 0 && y <= 148)
        {
            return true;
        }

        // Body, desk, keyboard and controller.
        if (x >= 44 && x <= 412 && y >= 108)
        {
            return true;
        }

        // The mouse and the dog's right paw.
        if (x >= 270 && x <= 384 && y >= 118)
        {
            return true;
        }

        return false;
    }

    private void SceneRoot_MouseEnter(object sender, MouseEventArgs e)
    {
        HoverControls.BeginAnimation(OpacityProperty, new DoubleAnimation(1, TimeSpan.FromMilliseconds(150))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        });
    }

    private void SceneRoot_MouseLeave(object sender, MouseEventArgs e)
    {
        HoverControls.BeginAnimation(OpacityProperty, new DoubleAnimation(0.18, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseIn }
        });
    }

    private void Scene_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton != MouseButton.Left)
        {
            return;
        }

        if (e.OriginalSource is DependencyObject source && FindAncestor<System.Windows.Controls.Button>(source) is not null)
        {
            return;
        }

        try
        {
            DragMove();
            SavePosition();
        }
        catch (InvalidOperationException)
        {
            // DragMove can throw if the button was released very quickly.
        }
    }

    private static T? FindAncestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match)
            {
                return match;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }

    private void ModePill_Click(object sender, RoutedEventArgs e)
    {
        ToggleManualMode();
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentApp?.OpenSettings();
    }

    private void HideButton_Click(object sender, RoutedEventArgs e)
    {
        HideToTray();
    }

    private void SettingsMenu_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentApp?.OpenSettings();
    }

    private void SwitchMenu_Click(object sender, RoutedEventArgs e)
    {
        ToggleManualMode();
    }

    private void HideMenu_Click(object sender, RoutedEventArgs e)
    {
        HideToTray();
    }

    private void ExitMenu_Click(object sender, RoutedEventArgs e)
    {
        App.CurrentApp?.ExitApp();
    }

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }

        CompositionTarget.Rendering -= OnRendering;
        _source?.RemoveHook(WndProc);
        _hub.Activity -= HubOnActivity;
        _gamepad.ConnectionChanged -= GamepadOnConnectionChanged;
        SavePosition();
    }
}
