namespace PawPilot.Input;

public sealed record KeyCap(string Label, int Vk, int Row, double Column, double Width = 1.0);

public static class KeyboardLayout
{
    /// <summary>A deliberately compact QWERTY board used by the desk illustration.</summary>
    public static readonly IReadOnlyList<KeyCap> Caps = Build();

    private static IReadOnlyList<KeyCap> Build()
    {
        var caps = new List<KeyCap>();
        var rows = new[]
        {
            new[] { 0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30 },
            new[] { 0x51, 0x57, 0x45, 0x52, 0x54, 0x59, 0x55, 0x49, 0x4F, 0x50 },
            new[] { 0x41, 0x53, 0x44, 0x46, 0x47, 0x48, 0x4A, 0x4B, 0x4C },
            new[] { 0x5A, 0x58, 0x43, 0x56, 0x42, 0x4E, 0x4D }
        };

        for (var row = 0; row < rows.Length; row++)
        {
            for (var col = 0; col < rows[row].Length; col++)
            {
                var vk = rows[row][col];
                caps.Add(new KeyCap(KeyNames.Of(vk), vk, row, col));
            }
        }

        caps.Add(new KeyCap("空格", 0x20, 3, 7.5, 3.5));
        return caps;
    }
}
