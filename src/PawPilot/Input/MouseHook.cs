using System.Runtime.InteropServices;

namespace PawPilot.Input;

public sealed class MouseHook : IDisposable
{
    private const int WhMouseLl = 14;
    private const int WmLButtonDown = 0x0201;
    private const int WmLButtonUp = 0x0202;
    private const int WmRButtonDown = 0x0204;
    private const int WmRButtonUp = 0x0205;
    private const int WmMButtonDown = 0x0207;
    private const int WmMButtonUp = 0x0208;
    private const int WmXButtonDown = 0x020B;
    private const int WmXButtonUp = 0x020C;

    private readonly InputHub _hub;
    private readonly HookProc _proc;
    private IntPtr _hook;

    public MouseHook(InputHub hub)
    {
        _hub = hub;
        _proc = Callback;
        _hook = SetWindowsHookEx(WhMouseLl, _proc, GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
        {
            throw new InvalidOperationException("无法安装鼠标钩子。");
        }
    }

    public bool IsInstalled => _hook != IntPtr.Zero;

    private IntPtr Callback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var message = wParam.ToInt32();
            switch (message)
            {
                case WmLButtonDown:
                    _hub.MouseDown("左键");
                    break;
                case WmLButtonUp:
                    _hub.MouseUp("左键");
                    break;
                case WmRButtonDown:
                    _hub.MouseDown("右键");
                    break;
                case WmRButtonUp:
                    _hub.MouseUp("右键");
                    break;
                case WmMButtonDown:
                    _hub.MouseDown("中键");
                    break;
                case WmMButtonUp:
                    _hub.MouseUp("中键");
                    break;
                case WmXButtonDown:
                    _hub.MouseDown("侧键");
                    break;
                case WmXButtonUp:
                    _hub.MouseUp("侧键");
                    break;
            }
        }

        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }

    private delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int idHook, HookProc lpfn, IntPtr hMod, uint dwThreadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hhk);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? lpModuleName);
}
