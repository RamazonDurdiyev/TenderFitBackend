using System.Collections.Frozen;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Currencies;

/// <summary>
/// Normalises source currencies to ISO 4217 (spec 5.3). Tenders carry an ISO code; deals
/// carry a localised name. Anything not listed gives <see langword="null"/>: never a guess.
/// </summary>
public static class CurrencyNormalizer
{
    /// <summary>The national currency; the only one the budget signal can compare.</summary>
    public const string Uzs = "UZS";

    private static readonly FrozenSet<string> IsoCodes =
        new[] { Uzs, "USD", "EUR", "RUB", "CNY" }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, string> Names = new Dictionary<string, string>
    {
        ["Сум"] = Uzs,
        ["So'm"] = Uzs,
        ["Som"] = Uzs,
        ["Узбекский сум"] = Uzs,
        ["Доллар"] = "USD",
        ["Доллар США"] = "USD",
        ["Евро"] = "EUR",
        ["Рубль"] = "RUB",
        ["Российский рубль"] = "RUB",
        ["Юань"] = "CNY",
    }.ToFrozenDictionary(pair => TextNormalizer.Normalize(pair.Key), pair => pair.Value, StringComparer.Ordinal);

    /// <summary>Returns the ISO code for a source code or name, or <see langword="null"/> if unrecognised.</summary>
    public static string? Normalize(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return null;
        }

        var code = raw.Trim().ToUpperInvariant();
        if (IsoCodes.Contains(code))
        {
            return code;
        }

        return Names.TryGetValue(TextNormalizer.Normalize(raw), out var iso) ? iso : null;
    }
}
