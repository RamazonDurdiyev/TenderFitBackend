using System.Collections.Frozen;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Deals;

/// <summary>
/// Maps the source's <c>deal_status_name</c> to a <see cref="DealOutcome"/>. The table holds
/// every distinct status seen in the snapshots; an unlisted text maps to
/// <see cref="DealOutcome.Unknown"/> and is reported by the importer, never guessed.
/// </summary>
public static class DealOutcomeMapper
{
    private static readonly FrozenDictionary<string, DealOutcome> Statuses = new Dictionary<string, DealOutcome>
    {
        ["Баённома шакллантирилган"] = DealOutcome.Concluded,                       // protocol formed
        ["Ғолиб томонидан қабул қилинган (Амалга ошган)"] = DealOutcome.Concluded,  // accepted by the winner (executed)
        ["Бажарилган"] = DealOutcome.Concluded,                                     // executed
        ["Иш бажарилганлиги тасдиқлаш ҳолатида"] = DealOutcome.Concluded,           // completion awaiting confirmation
        ["Буюртмачи томонидан рад етилган"] = DealOutcome.Rejected,                 // rejected by the buyer
        ["Етказиб берувчи томонидан рад етилган"] = DealOutcome.Rejected,           // rejected by the supplier (winner)
        ["Шартнома бекор қилинган"] = DealOutcome.Rejected,                         // contract cancelled
        ["Аksept qabul qilish rad etdi"] = DealOutcome.Rejected,                    // acceptance refused (mixed script in source)
    }.ToFrozenDictionary(pair => TextNormalizer.Normalize(pair.Key), pair => pair.Value, StringComparer.Ordinal);

    /// <summary>Returns the outcome for a status text; unlisted or missing text gives <see cref="DealOutcome.Unknown"/>.</summary>
    public static DealOutcome Map(string? statusText) =>
        Statuses.TryGetValue(TextNormalizer.Normalize(statusText), out var outcome) ? outcome : DealOutcome.Unknown;

    /// <summary>Returns whether the status text is in the mapping table.</summary>
    public static bool IsMapped(string? statusText) => Statuses.ContainsKey(TextNormalizer.Normalize(statusText));
}
