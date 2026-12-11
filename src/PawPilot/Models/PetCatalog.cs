using System.Windows.Media;

namespace PawPilot.Models;

public static class PetCatalog
{
    public static readonly IReadOnlyList<PetProfile> All = new List<PetProfile>
    {
        new()
        {
            Id = "shiba",
            Name = "柴柴",
            Tagline = "认真敲键盘的橙色小柴",
            Fur = C("#E9A15A"),
            FurDark = C("#CB7837"),
            Cream = C("#FFF4E3"),
            Accent = C("#E67E4D"),
            Eye = C("#4A2D1D"),
            Ears = EarStyle.Pointy,
            EyebrowDots = true
        },
        new()
        {
            Id = "corgi",
            Name = "奶盖",
            Tagline = "大耳朵、短腿、满格电量",
            Fur = C("#E8B467"),
            FurDark = C("#C3873E"),
            Cream = C("#FFFAF0"),
            Accent = C("#5AA39B"),
            Eye = C("#5A3B22"),
            Ears = EarStyle.Big,
            Blaze = true
        },
        new()
        {
            Id = "husky",
            Name = "二哈",
            Tagline = "冰蓝眼睛，偶尔认真一下",
            Fur = C("#8E9AA6"),
            FurDark = C("#65717D"),
            Cream = C("#F5FAFD"),
            Accent = C("#6D8FD9"),
            Eye = C("#55ACD0"),
            Ears = EarStyle.Pointy,
            Mask = true,
            FluffyTail = true
        },
        new()
        {
            Id = "sesame",
            Name = "芝麻",
            Tagline = "黑芝麻团子，眉毛很神气",
            Fur = C("#4B403C"),
            FurDark = C("#2E2825"),
            Cream = C("#F7E8D5"),
            Accent = C("#DDA05F"),
            Eye = C("#D8A449"),
            Ears = EarStyle.Pointy,
            TanPoints = true,
            EyebrowDots = true
        },
        new()
        {
            Id = "cookie",
            Name = "花卷",
            Tagline = "一只耳朵耷拉着的好奇宝宝",
            Fur = C("#F7EFE2"),
            FurDark = C("#B7794A"),
            Cream = C("#FFFFFF"),
            Accent = C("#D98B79"),
            Eye = C("#5D4430"),
            Ears = EarStyle.Floppy,
            Patch = true
        }
    };

    public static PetProfile Find(string? id)
    {
        return All.FirstOrDefault(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)) ?? All[0];
    }

    private static Color C(string hex)
    {
        return (Color)ColorConverter.ConvertFromString(hex);
    }
}
