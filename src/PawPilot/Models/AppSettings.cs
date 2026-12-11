namespace PawPilot.Models;

public sealed class AppSettings
{
    public string PetId { get; set; } = "shiba";
    public double Scale { get; set; } = 1.0;
    public bool Topmost { get; set; } = true;
    public bool ShowBubbles { get; set; } = true;
    public bool ShowRadar { get; set; } = true;
    public bool AutoSwitch { get; set; } = true;
    public bool IdleSleep { get; set; } = true;
    public bool StartWithWindows { get; set; }
    public double? WindowLeft { get; set; }
    public double? WindowTop { get; set; }
    public double GamepadDeadzone { get; set; } = 0.28;
    public bool HasSeenTrayHint { get; set; }

    public AppSettings Clone()
    {
        return (AppSettings)MemberwiseClone();
    }
}
