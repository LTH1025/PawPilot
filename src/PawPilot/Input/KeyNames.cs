using System.Runtime.InteropServices;
using System.Text;

namespace PawPilot.Input;

public static class KeyNames
{
    private static readonly Dictionary<int, string> Names = new()
    {
        [0x08] = "退格", [0x09] = "Tab", [0x0D] = "回车", [0x13] = "Pause", [0x14] = "Caps",
        [0x1B] = "Esc", [0x20] = "空格", [0x21] = "PgUp", [0x22] = "PgDn", [0x23] = "End",
        [0x24] = "Home", [0x25] = "←", [0x26] = "↑", [0x27] = "→", [0x28] = "↓",
        [0x2C] = "PrtSc", [0x2D] = "Insert", [0x2E] = "Delete",
        [0x5B] = "Win", [0x5C] = "Win", [0x5D] = "Menu",
        [0x60] = "Num0", [0x61] = "Num1", [0x62] = "Num2", [0x63] = "Num3", [0x64] = "Num4",
        [0x65] = "Num5", [0x66] = "Num6", [0x67] = "Num7", [0x68] = "Num8", [0x69] = "Num9",
        [0x6A] = "Num*", [0x6B] = "Num+", [0x6D] = "Num-", [0x6E] = "Num.", [0x6F] = "Num/",
        [0x90] = "NumLock", [0x91] = "Scroll",
        [0xA0] = "LShift", [0xA1] = "RShift", [0xA2] = "LCtrl", [0xA3] = "RCtrl",
        [0xA4] = "LAlt", [0xA5] = "RAlt",
        [0xBA] = ";", [0xBB] = "=", [0xBC] = ",", [0xBD] = "-", [0xBE] = ".", [0xBF] = "/",
        [0xC0] = "`", [0xDB] = "[", [0xDC] = "\\", [0xDD] = "]", [0xDE] = "'",
        [0xB0] = "下一首", [0xB1] = "上一首", [0xB2] = "停止", [0xB3] = "播放",
        [0xAD] = "静音", [0xAE] = "音量-", [0xAF] = "音量+"
    };

    static KeyNames()
    {
        for (var vk = 0x30; vk <= 0x39; vk++)
        {
            Names[vk] = ((char)vk).ToString();
        }

        for (var vk = 0x41; vk <= 0x5A; vk++)
        {
            Names[vk] = ((char)vk).ToString();
        }

        for (var vk = 0x70; vk <= 0x87; vk++)
        {
            Names[vk] = "F" + (vk - 0x6F);
        }
    }

    public static string Of(int vk)
    {
        if (Names.TryGetValue(vk, out var name))
        {
            return name;
        }

        var scan = MapVirtualKey((uint)vk, 0);
        if (scan != 0)
        {
            var sb = new StringBuilder(32);
            if (GetKeyNameText((int)(scan << 16), sb, sb.Capacity) > 0)
            {
                return sb.ToString();
            }
        }

        return "按键";
    }

    public static bool IsModifier(int vk)
    {
        return vk is 0x10 or 0x11 or 0x12 or 0x5B or 0x5C
            or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5;
    }

    [DllImport("user32.dll")]
    private static extern uint MapVirtualKey(uint uCode, uint uMapType);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetKeyNameText(int lParam, StringBuilder lpString, int nSize);
}
