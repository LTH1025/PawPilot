using System.Runtime.InteropServices;

namespace PawPilot.Input;

public enum ActivityKind
{
    Keyboard,
    Mouse,
    Gamepad,
    System
}

public sealed class InputActivity
{
    public required ActivityKind Kind { get; init; }
    public required string Label { get; init; }
    public int VirtualKey { get; init; }
    public bool IsDown { get; init; } = true;
    public double Strength { get; init; } = 1.0;
    public DateTime At { get; init; } = DateTime.UtcNow;
}

public sealed class TrailPoint
{
    public double X { get; init; }
    public double Y { get; init; }
    public DateTime At { get; init; }
}

public sealed class GamepadSnapshot
{
    public bool Connected { get; init; }
    public int Index { get; init; }
    public string Name { get; init; } = "Xbox 手柄";
    public ushort Buttons { get; init; }
    public double LeftX { get; init; }
    public double LeftY { get; init; }
    public double RightX { get; init; }
    public double RightY { get; init; }
    public double LeftTrigger { get; init; }
    public double RightTrigger { get; init; }

    public bool Has(ushort mask) => (Buttons & mask) != 0;
    public double LeftMagnitude => Math.Sqrt(LeftX * LeftX + LeftY * LeftY);
    public double RightMagnitude => Math.Sqrt(RightX * RightX + RightY * RightY);
}

public sealed class InputSnapshot
{
    public HashSet<int> Keys { get; init; } = new();
    public bool LeftDown { get; init; }
    public bool RightDown { get; init; }
    public bool MiddleDown { get; init; }
    public int MouseX { get; init; }
    public int MouseY { get; init; }
    public double NormX { get; init; }
    public double NormY { get; init; }
    public double MouseSpeed { get; init; }
    public IReadOnlyList<TrailPoint> Trail { get; init; } = Array.Empty<TrailPoint>();
    public double WheelDirection { get; init; }
    public DateTime LastWheelAt { get; init; }
    public DateTime LastMouseButtonAt { get; init; }
    public bool LastMouseButtonRight { get; init; }
    public GamepadSnapshot Gamepad { get; init; } = new();
    public int KeyPresses { get; init; }
    public int MouseClicks { get; init; }
    public int GamepadPresses { get; init; }
    public DateTime LastActivity { get; init; }
    public DateTime LastKeyboardActivity { get; init; }
    public DateTime LastMouseActivity { get; init; }
    public DateTime LastGamepadActivity { get; init; }
}

public sealed class InputHub : IDisposable
{
    private static readonly int[] PollKeys = BuildPollKeys();
    private readonly object _gate = new();
    private readonly HashSet<int> _keys = new();
    private readonly HashSet<int> _polledKeys = new();
    private readonly List<TrailPoint> _trail = new();
    private bool _pollLeft, _pollRight, _pollMiddle;
    private GamepadSnapshot _gamepad = new();
    private bool _left, _right, _middle;
    private int _mouseX, _mouseY;
    private double _normX, _normY;
    private double _speed;
    private int _keyPresses, _mouseClicks, _gamepadPresses;
    private DateTime _lastActivity = DateTime.UtcNow;
    private DateTime _lastKeyboard = DateTime.MinValue;
    private DateTime _lastMouse = DateTime.MinValue;
    private DateTime _lastGamepad = DateTime.MinValue;
    private DateTime _lastMouseMove = DateTime.MinValue;
    private DateTime _lastMoveRaised = DateTime.MinValue;
    private DateTime _lastWheelAt = DateTime.MinValue;
    private DateTime _lastMouseButtonAt = DateTime.MinValue;
    private bool _lastMouseButtonRight;
    private double _wheelDirection;
    private DateTime _lastSample = DateTime.UtcNow;
    private int _virtualLeft, _virtualTop, _virtualWidth = 1, _virtualHeight = 1;
    private DateTime _lastScreenProbe = DateTime.MinValue;

    public event Action<InputActivity>? Activity;

    public InputHub()
    {
        ProbeScreen();
        SampleMouse();
    }

    public void KeyDown(int vk)
    {
        var added = false;
        lock (_gate)
        {
            if (_keys.Add(vk))
            {
                added = true;
                _keyPresses++;
                _lastActivity = DateTime.UtcNow;
                _lastKeyboard = _lastActivity;
            }
        }

        if (added)
        {
            Raise(new InputActivity
            {
                Kind = ActivityKind.Keyboard,
                Label = KeyNames.Of(vk),
                VirtualKey = vk,
                IsDown = true
            });
        }
    }

    public void KeyUp(int vk)
    {
        lock (_gate)
        {
            _keys.Remove(vk);
        }
    }

    /// <summary>
    /// Polls physical key state as a safety net. Low-level hooks are the first
    /// choice, but some remote-desktop / game-overlay setups silently drop
    /// them. Polling also makes synthetic test input visible.
    /// </summary>
    public void PollKeyboardAndMouse()
    {
        foreach (var vk in PollKeys)
        {
            var down = (GetAsyncKeyState(vk) & 0x8000) != 0;
            if (down)
            {
                if (_polledKeys.Add(vk))
                {
                    KeyDown(vk);
                }
            }
            else if (_polledKeys.Remove(vk))
            {
                KeyUp(vk);
            }
        }

        PollMouseButton("左键", 0x01, ref _pollLeft);
        PollMouseButton("右键", 0x02, ref _pollRight);
        PollMouseButton("中键", 0x04, ref _pollMiddle);
    }

    private void PollMouseButton(string name, int vk, ref bool polled)
    {
        var down = (GetAsyncKeyState(vk) & 0x8000) != 0;
        if (down && !polled)
        {
            polled = true;
            MouseDown(name);
        }
        else if (!down && polled)
        {
            polled = false;
            MouseUp(name);
        }
    }

    public void MouseDown(string button)
    {
        var changed = false;
        lock (_gate)
        {
            switch (button)
            {
                case "left":
                case "左键":
                    if (_left) return;
                    _left = true;
                    break;
                case "right":
                case "右键":
                    if (_right) return;
                    _right = true;
                    break;
                case "middle":
                case "中键":
                    if (_middle) return;
                    _middle = true;
                    break;
                default:
                    break;
            }

            changed = true;
            _mouseClicks++;
            _lastActivity = DateTime.UtcNow;
            _lastMouse = _lastActivity;
            _lastMouseButtonAt = _lastActivity;
            _lastMouseButtonRight = button is "右键" or "right";
        }

        if (changed)
        {
            Raise(new InputActivity { Kind = ActivityKind.Mouse, Label = button, IsDown = true });
        }
    }

    public void MouseUp(string button)
    {
        lock (_gate)
        {
            switch (button)
            {
                case "left":
                case "左键": _left = false; break;
                case "right":
                case "右键": _right = false; break;
                case "middle":
                case "中键": _middle = false; break;
            }
        }
    }

    public void MouseWheel(int delta)
    {
        lock (_gate)
        {
            _wheelDirection = delta > 0 ? 1 : -1;
            _lastWheelAt = DateTime.UtcNow;
            _lastActivity = _lastWheelAt;
            _lastMouse = _lastWheelAt;
        }

        Raise(new InputActivity
        {
            Kind = ActivityKind.Mouse,
            Label = delta > 0 ? "滚轮 ↑" : "滚轮 ↓"
        });
    }

    public void UpdateGamepad(GamepadSnapshot state, IReadOnlyList<InputActivity> activities)
    {
        var now = DateTime.UtcNow;
        lock (_gate)
        {
            _gamepad = state;
            if (state.Connected)
            {
                foreach (var activity in activities)
                {
                    _gamepadPresses++;
                    _lastActivity = now;
                    _lastGamepad = now;
                }
            }
        }

        foreach (var activity in activities)
        {
            Raise(activity);
        }
    }

    public void MarkGamepadConnected(GamepadSnapshot state)
    {
        lock (_gate)
        {
            _gamepad = state;
        }
    }

    public void PulseKey(int vk, int milliseconds = 170)
    {
        KeyDown(vk);
        _ = new System.Threading.Timer(_ => KeyUp(vk), null, milliseconds, Timeout.Infinite);
    }

    public void SampleMouse()
    {
        var now = DateTime.UtcNow;
        if ((now - _lastScreenProbe).TotalSeconds > 1.5)
        {
            ProbeScreen();
        }

        if (!GetCursorPos(out var point))
        {
            return;
        }

        var dt = Math.Max(0.001, (now - _lastSample).TotalSeconds);
        _lastSample = now;

        lock (_gate)
        {
            var dx = point.X - _mouseX;
            var dy = point.Y - _mouseY;
            var distance = Math.Sqrt(dx * dx + dy * dy);

            if (_mouseX == 0 && _mouseY == 0)
            {
                distance = 0;
            }

            _mouseX = point.X;
            _mouseY = point.Y;
            _normX = Math.Clamp((point.X - _virtualLeft) / (double)Math.Max(1, _virtualWidth), 0, 1);
            _normY = Math.Clamp((point.Y - _virtualTop) / (double)Math.Max(1, _virtualHeight), 0, 1);

            var instant = distance / dt;
            _speed = _speed * 0.72 + instant * 0.28;

            if (distance > 1.2)
            {
                _lastMouseMove = now;
                _lastActivity = now;
                _lastMouse = now;
                _trail.Add(new TrailPoint { X = _normX, Y = _normY, At = now });
                if (_trail.Count > 24)
                {
                    _trail.RemoveRange(0, _trail.Count - 24);
                }
            }

            if (_trail.Count > 0)
            {
                _trail.RemoveAll(p => (now - p.At).TotalMilliseconds > 900);
            }
        }

        if (_lastMouseMove != DateTime.MinValue &&
            (now - _lastMoveRaised).TotalMilliseconds > 650 &&
            (now - _lastMouseMove).TotalMilliseconds < 120)
        {
            _lastMoveRaised = now;
            Raise(new InputActivity { Kind = ActivityKind.Mouse, Label = "鼠标移动" });
        }
    }

    public InputSnapshot Snapshot()
    {
        lock (_gate)
        {
            return new InputSnapshot
            {
                Keys = new HashSet<int>(_keys),
                LeftDown = _left,
                RightDown = _right,
                MiddleDown = _middle,
                MouseX = _mouseX,
                MouseY = _mouseY,
                NormX = _normX,
                NormY = _normY,
                MouseSpeed = _speed,
                Trail = _trail.ToArray(),
                WheelDirection = _wheelDirection,
                LastWheelAt = _lastWheelAt,
                LastMouseButtonAt = _lastMouseButtonAt,
                LastMouseButtonRight = _lastMouseButtonRight,
                Gamepad = _gamepad,
                KeyPresses = _keyPresses,
                MouseClicks = _mouseClicks,
                GamepadPresses = _gamepadPresses,
                LastActivity = _lastActivity,
                LastKeyboardActivity = _lastKeyboard,
                LastMouseActivity = _lastMouse,
                LastGamepadActivity = _lastGamepad
            };
        }
    }

    private void ProbeScreen()
    {
        _lastScreenProbe = DateTime.UtcNow;
        _virtualLeft = GetSystemMetrics(76);
        _virtualTop = GetSystemMetrics(77);
        _virtualWidth = Math.Max(1, GetSystemMetrics(78));
        _virtualHeight = Math.Max(1, GetSystemMetrics(79));
    }

    private void Raise(InputActivity activity)
    {
        try
        {
            Activity?.Invoke(activity);
        }
        catch
        {
            // Input hooks must never be disturbed by UI exceptions.
        }
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _keys.Clear();
            _trail.Clear();
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    private static int[] BuildPollKeys()
    {
        var keys = new List<int>
        {
            0x08, 0x09, 0x0D, 0x1B, 0x20,
            0x21, 0x22, 0x23, 0x24, 0x25, 0x26, 0x27, 0x28,
            0x2D, 0x2E, 0x5B, 0x5C,
            0x90, 0x91, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5,
            0xBA, 0xBB, 0xBC, 0xBD, 0xBE, 0xBF, 0xC0, 0xDB, 0xDC, 0xDD, 0xDE
        };

        for (var vk = 0x30; vk <= 0x39; vk++) keys.Add(vk);
        for (var vk = 0x41; vk <= 0x5A; vk++) keys.Add(vk);
        for (var vk = 0x60; vk <= 0x6F; vk++) keys.Add(vk);
        for (var vk = 0x70; vk <= 0x87; vk++) keys.Add(vk);
        return keys.ToArray();
    }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll")]
    private static extern int GetSystemMetrics(int nIndex);
}
