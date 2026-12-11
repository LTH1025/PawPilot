using System.Windows.Media;

namespace PawPilot.Models;

public enum EarStyle
{
    Pointy,
    Big,
    Floppy
}

/// <summary>A hand-drawn colour/character variant of the desktop pup.</summary>
public sealed class PetProfile
{
    public required string Id { get; init; }
    public required string Name { get; init; }
    public required string Tagline { get; init; }
    public required Color Fur { get; init; }
    public required Color FurDark { get; init; }
    public required Color Cream { get; init; }
    public required Color Accent { get; init; }
    public required Color Eye { get; init; }
    public EarStyle Ears { get; init; }
    public bool Mask { get; init; }
    public bool Blaze { get; init; }
    public bool TanPoints { get; init; }
    public bool Patch { get; init; }
    public bool EyebrowDots { get; init; }
    public bool FluffyTail { get; init; }

    public Brush FurBrush => new SolidColorBrush(Fur);
    public Brush CreamBrush => new SolidColorBrush(Cream);
    public Brush AccentBrush => new SolidColorBrush(Accent);

    public Color Mix(Color other, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromRgb(
            (byte)(Fur.R + (other.R - Fur.R) * amount),
            (byte)(Fur.G + (other.G - Fur.G) * amount),
            (byte)(Fur.B + (other.B - Fur.B) * amount));
    }
}
