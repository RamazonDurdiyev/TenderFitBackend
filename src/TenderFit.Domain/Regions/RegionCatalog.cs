using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Regions;

/// <summary>
/// The 14 stable region keys used by the API and the profile, in display order.
/// Keys never change; display names come from <see cref="Uz"/>.
/// </summary>
public static class RegionCatalog
{
    /// <summary>Tashkent city.</summary>
    public const string TashkentCity = "toshkent-sh";

    /// <summary>Every region key, in display order.</summary>
    public static IReadOnlyList<string> Keys { get; } =
    [
        TashkentCity, "toshkent-v", "andijon", "buxoro", "fargona", "jizzax", "xorazm",
        "namangan", "navoiy", "qashqadaryo", "qoraqalpogiston", "samarqand", "sirdaryo", "surxondaryo",
    ];

    private static readonly HashSet<string> KeySet = Keys.ToHashSet(StringComparer.Ordinal);

    /// <summary>Returns whether <paramref name="key"/> is one of the 14 region keys.</summary>
    public static bool IsKnown(string? key) => key is not null && KeySet.Contains(key);

    /// <summary>The Uzbek name of a region.</summary>
    public static string NameUz(string key) => Uz.RegionName(key);
}
