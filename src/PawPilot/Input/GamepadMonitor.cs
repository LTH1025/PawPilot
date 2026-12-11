using System.Runtime.InteropServices;

namespace PawPilot.Input;

/// <summary>Polls an XInput controller. XInput is present on every Windows 10/11 PC.</summary>
public sealed class GamepadMonitor : IDisposable
{
    private const ushort DPadUp = 0x0001;
    private const ushort DPadDown = 0x0002;
    private const ushort DPadLeft = 0x0004;
    private const ushort DPadRight = 0x0008;
    private const ushort Start = 0x0010;
    private const ushort Back = 0x0020;
    private const ushort LeftThumb = 0x0040;
    private const ushort RightThumb = 0x0080;
    private const ushort LeftShoulder = 0x0100;
    private const ushort RightShoulder = 0x0200;
    private const ushort ButtonA = 0x1000;
    private const ushort ButtonB = 0x2000;
    private const ushort ButtonX = 0x4000;
    private const ushort ButtonY = 0x8000;

    private static readonly (ushort Mask, string Label)[] ButtonLabels =
    {
        (ButtonA, "A"), (ButtonB, "B"), (ButtonX, "X"), (ButtonY, "Y"),
        (DPadUp, "十字键 ↑"), (DPadDown, "十字键 ↓"), (DPadLeft, "十字键 ←"), (DPadRight, "十字键 →"),
        (LeftShoulder, "LB"), (RightShoulder, "RB"),
        (LeftThumb, "左摇杆按下"), (RightThumb, "右摇杆按下"),
        (Start, "Start"), (Back, "Back")
    };

    private readonly InputHub _hub;
    private readonly double _stickThreshold;
    private GamepadSnapshot _last = new();
    private bool _unavailable;
    private bool _wasConnected;
    private DateTime _lastLeftStickRaised = DateTime.MinValue;
    private DateTime _lastRightStickRaised = DateTime.MinValue;
    private string _lastLeftDirection = "";
    private string _lastRightDirection = "";

    public GamepadMonitor(InputHub hub, double deadzone)
    {
        _hub = hub;
        _stickThreshold = Math.Clamp(deadzone, 0.15, 0.6);
    }

    public GamepadSnapshot State => _last;
    public bool IsConnected => _last.Connected;
    public event Action<bool>? ConnectionChanged;

    public void Poll()
    {
        if (_unavailable)
        {
            return;
        }

        try
        {
            var index = -1;
            XInputState state = default;

            if (_last.Connected && XInputGetState(_last.Index, out state) == 0)
            {
                index = _last.Index;
            }
            else
            {
                for (var i = 0; i < 4; i++)
                {
                    if (XInputGetState(i, out state) == 0)
                    {
                        index = i;
                        break;
                    }
                }
            }

            if (index < 0)
            {
                if (_wasConnected)
                {
                    _wasConnected = false;
                    _last = new GamepadSnapshot();
                    _hub.UpdateGamepad(_last, Array.Empty<InputActivity>());
                    ConnectionChanged?.Invoke(false);
                }

                return;
            }

            var next = Read(index, state.Gamepad);
            if (!_wasConnected)
            {
                _wasConnected = true;
                _last = next;
                _hub.MarkGamepadConnected(next);
                ConnectionChanged?.Invoke(true);
                return;
            }

            var activities = BuildActivities(_last, next);
            _last = next;
            _hub.UpdateGamepad(next, activities);
        }
        catch (DllNotFoundException)
        {
            _unavailable = true;
        }
        catch
        {
            // A disconnected pad should never crash the pet.
        }
    }

    private static GamepadSnapshot Read(int index, XInputGamepad pad)
    {
        return new GamepadSnapshot
        {
            Connected = true,
            Index = index,
            Name = "Xbox 手柄",
            Buttons = pad.Buttons,
            LeftX = Normalize(pad.LeftThumbX),
            LeftY = -Normalize(pad.LeftThumbY),
            RightX = Normalize(pad.RightThumbX),
            RightY = -Normalize(pad.RightThumbY),
            LeftTrigger = pad.LeftTrigger / 255.0,
            RightTrigger = pad.RightTrigger / 255.0
        };
    }

    private static double Normalize(short value)
    {
        return value < 0 ? value / 32768.0 : value / 32767.0;
    }

    private List<InputActivity> BuildActivities(GamepadSnapshot previous, GamepadSnapshot current)
    {
        var now = DateTime.UtcNow;
        var list = new List<InputActivity>();

        foreach (var (mask, label) in ButtonLabels)
        {
            if (current.Has(mask) && !previous.Has(mask))
            {
                list.Add(new InputActivity
                {
                    Kind = ActivityKind.Gamepad,
                    Label = label,
                    Strength = 1.0,
                    At = now
                });
            }
        }

        if (current.LeftTrigger > 0.4 && previous.LeftTrigger <= 0.4)
        {
            list.Add(new InputActivity
            {
                Kind = ActivityKind.Gamepad,
                Label = "LT",
                Strength = current.LeftTrigger,
                At = now
            });
        }

        if (current.RightTrigger > 0.4 && previous.RightTrigger <= 0.4)
        {
            list.Add(new InputActivity
            {
                Kind = ActivityKind.Gamepad,
                Label = "RT",
                Strength = current.RightTrigger,
                At = now
            });
        }

        var leftDirection = Direction(current.LeftX, current.LeftY, current.LeftMagnitude);
        if (leftDirection.Length > 0)
        {
            var changed = leftDirection != _lastLeftDirection ||
                          previous.LeftMagnitude <= _stickThreshold;
            if (changed && (now - _lastLeftStickRaised).TotalMilliseconds > 320)
            {
                list.Add(new InputActivity
                {
                    Kind = ActivityKind.Gamepad,
                    Label = "左摇杆 " + leftDirection,
                    Strength = current.LeftMagnitude,
                    At = now
                });
                _lastLeftStickRaised = now;
            }
        }

        _lastLeftDirection = leftDirection;

        var rightDirection = Direction(current.RightX, current.RightY, current.RightMagnitude);
        if (rightDirection.Length > 0)
        {
            var changed = rightDirection != _lastRightDirection ||
                          previous.RightMagnitude <= _stickThreshold;
            if (changed && (now - _lastRightStickRaised).TotalMilliseconds > 320)
            {
                list.Add(new InputActivity
                {
                    Kind = ActivityKind.Gamepad,
                    Label = "右摇杆 " + rightDirection,
                    Strength = current.RightMagnitude,
                    At = now
                });
                _lastRightStickRaised = now;
            }
        }

        _lastRightDirection = rightDirection;

        return list;
    }

    private string Direction(double x, double y, double magnitude)
    {
        if (magnitude < _stickThreshold)
        {
            return "";
        }

        if (Math.Abs(x) > Math.Abs(y) * 1.6)
        {
            return x > 0 ? "→" : "←";
        }

        if (Math.Abs(y) > Math.Abs(x) * 1.6)
        {
            return y > 0 ? "↓" : "↑";
        }

        if (x > 0)
        {
            return y > 0 ? "↘" : "↗";
        }

        return y > 0 ? "↙" : "↖";
    }

    public void Dispose()
    {
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short LeftThumbX;
        public short LeftThumbY;
        public short RightThumbX;
        public short RightThumbY;
    }

    [DllImport("xinput1_4.dll")]
    private static extern int XInputGetState(int dwUserIndex, out XInputState pState);
}
