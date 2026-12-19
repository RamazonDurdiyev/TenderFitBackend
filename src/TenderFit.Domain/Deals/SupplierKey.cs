using System.Text.RegularExpressions;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Deals;

/// <summary>
/// Identity of a supplier across deals (spec 7.2): the TIN when present, otherwise the
/// normalised name prefixed with <c>name:</c>. About 2% of deals have no TIN.
/// </summary>
public static partial class SupplierKey
{
    /// <summary>Prefix that marks a key derived from a name rather than a TIN.</summary>
    public const string NamePrefix = "name:";

    /// <summary>Returns the key, or <see langword="null"/> when the deal has neither TIN nor name.</summary>
    public static string? From(string? providerTin, string? providerName)
    {
        if (!string.IsNullOrWhiteSpace(providerTin))
        {
            return providerTin.Trim();
        }

        // Quotes differ between rows for the same company ("\"X\" MCHJ" vs "«X» MCHJ").
        var name = TextNormalizer.Normalize(Quotes().Replace(providerName ?? string.Empty, " "));
        return name.Length == 0 ? null : NamePrefix + name;
    }

    [GeneratedRegex("[\"«»“”„‟]")]
    private static partial Regex Quotes();
}
