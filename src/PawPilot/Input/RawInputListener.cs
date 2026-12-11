using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace PawPilot.Input;

/// <summary>
/// Window-level raw input with RIDEV_INPUTSINK. Unlike focus-scoped key polling,
/// this keeps seeing the keyboard and mouse while another app is in front.
/// </summary>
public sealed class RawInputListener : IDisposable
{
    private const int WmInput = 0x00FF;
    private const uint RidInput = 0x10000003;
    private const uint RidevInputSink = 0x00000100;
    private const ushort RiKeyBreak = 0x0001;
    private const ushort RiMouseLeftDown = 0x0001;
    private const ushort RiMouseLeftUp = 0x0002;
    private const ushort RiMouseRightDown = 0x0004;
    private const ushort RiMouseRightUp = 0x0008;
    private const ushort RiMouseMiddleDown = 0x0010;
    private const ushort RiMouseMiddleUp = 0x0020;
    private const ushort RiMouseButton4Down = 0x0040;
    private const ushort RiMouseButton4Up = 0x0080;
    private const ushort RiMouseButton5Down = 0x0100;
    private const ushort RiMouseButton5Up = 0x0200;
    private const ushort RiMouseWheel = 0x0400;
    private const ushort RiMouseHWheel = 0x0800;

    private readonly InputHub _hub;
    private readonly HwndSource _source;
    private readonly IntPtr _hwnd;

    public bool IsRegistered { get; }

    public RawInputListener(InputHub hub, Window window)
    {
        _hub = hub;
        _hwnd = new WindowInteropHelper(window).Handle;
        _source = HwndSource.FromHwnd(_hwnd) ?? throw new InvalidOperationException("窗口句柄尚未就绪。");
        _source.AddHook(WndProc);

        var devices = new[]
        {
            new RawInputDevice
            {
                UsagePage = 0x01,
                Usage = 0x06,
                Flags = RidevInputSink,
                Target = _hwnd
            },
            new RawInputDevice
            {
                UsagePage = 0x01,
                Usage = 0x02,
                Flags = RidevInputSink,
                Target = _hwnd
            }
        };

        IsRegistered = RegisterRawInputDevices(devices, (uint)devices.Length,
            (uint)Marshal.SizeOf<RawInputDevice>());
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg != WmInput)
        {
            return IntPtr.Zero;
        }

        try
        {
            uint size = 0;
            var headerSize = (uint)Marshal.SizeOf<RawInputHeader>();
            if (GetRawInputData(lParam, RidInput, IntPtr.Zero, ref size, headerSize) != 0 || size == 0)
            {
                return IntPtr.Zero;
            }

            var bufferSize = Math.Max((int)size, Marshal.SizeOf<RawInput>());
            var buffer = Marshal.AllocHGlobal(bufferSize);
            try
            {
                if (GetRawInputData(lParam, RidInput, buffer, ref size, headerSize) != size)
                {
                    return IntPtr.Zero;
                }

                var input = Marshal.PtrToStructure<RawInput>(buffer);
                if (input.Header.Type == 1)
                {
                    var key = input.Keyboard;
                    if (key.VKey == 0)
                    {
                        return IntPtr.Zero;
                    }

                    if ((key.Flags & RiKeyBreak) != 0)
                    {
                        _hub.KeyUp(key.VKey);
                    }
                    else
                    {
                        _hub.KeyDown(key.VKey);
                    }
                }
                else if (input.Header.Type == 0)
                {
                    HandleMouse(input.Mouse);
                }
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }
        catch
        {
            // Raw input must never break the UI thread.
        }

        return IntPtr.Zero;
    }

    private void HandleMouse(RawMouse mouse)
    {
        var flags = mouse.ButtonFlags;
        if ((flags & RiMouseLeftDown) != 0) _hub.MouseDown("左键");
        if ((flags & RiMouseLeftUp) != 0) _hub.MouseUp("左键");
        if ((flags & RiMouseRightDown) != 0) _hub.MouseDown("右键");
        if ((flags & RiMouseRightUp) != 0) _hub.MouseUp("右键");
        if ((flags & RiMouseMiddleDown) != 0) _hub.MouseDown("中键");
        if ((flags & RiMouseMiddleUp) != 0) _hub.MouseUp("中键");
        if ((flags & RiMouseButton4Down) != 0) _hub.MouseDown("侧键");
        if ((flags & RiMouseButton4Up) != 0) _hub.MouseUp("侧键");
        if ((flags & RiMouseButton5Down) != 0) _hub.MouseDown("侧键");
        if ((flags & RiMouseButton5Up) != 0) _hub.MouseUp("侧键");

        if ((flags & RiMouseWheel) != 0)
        {
            _hub.MouseWheel((short)mouse.ButtonData);
        }
        else if ((flags & RiMouseHWheel) != 0)
        {
            _hub.MouseWheel((short)mouse.ButtonData);
        }
    }

    public void Dispose()
    {
        try
        {
            _source.RemoveHook(WndProc);
        }
        catch
        {
            // Ignore.
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputDevice
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawInputHeader
    {
        public uint Type;
        public uint Size;
        public IntPtr Device;
        public IntPtr WParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RawKeyboard
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct RawMouse
    {
        [FieldOffset(0)] public ushort Flags;
        [FieldOffset(4)] public ushort ButtonFlags;
        [FieldOffset(6)] public ushort ButtonData;
        [FieldOffset(8)] public uint RawButtons;
        [FieldOffset(12)] public int LastX;
        [FieldOffset(16)] public int LastY;
        [FieldOffset(20)] public uint ExtraInformation;
    }

    [StructLayout(LayoutKind.Explicit, Size = 48)]
    private struct RawInput
    {
        [FieldOffset(0)] public RawInputHeader Header;
        [FieldOffset(24)] public RawKeyboard Keyboard;
        [FieldOffset(24)] public RawMouse Mouse;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RawInputDevice[] devices, uint count, uint size);

    [DllImport("user32.dll")]
    private static extern uint GetRawInputData(IntPtr hRawInput, uint command, IntPtr data,
        ref uint size, uint headerSize);
}
