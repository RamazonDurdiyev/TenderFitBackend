using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// Share of the buyer's counted deals won by its most frequent supplier: GOOD below 60%,
/// WARN from 60%. UNKNOWN with fewer than 5 counted deals. The wording is factual and
/// neutral: a concentrated buyer is a fact to weigh, not an accusation.
/// </summary>
internal static class BuyerConcentrationRule
{
    public static Signal Evaluate(BuyerStats stats)
    {
        List<EvidenceFact> facts =
        [
            new(Uz.Text("evidence.period"), Uz.Render("evidence.periodValue", "months", stats.WindowMonths)),
            new(Uz.Text("evidence.buyerDeals"), UzFormat.Number(stats.DealCount)),
        ];

        if (stats.TopSupplier is { } supplier)
        {
            facts.Add(new EvidenceFact(Uz.Text("evidence.topSupplier"), SupplierText(supplier)));
        }

        facts.Add(new EvidenceFact(Uz.Text("evidence.excludedDeals"), UzFormat.Number(stats.ExcludedCount)));
        var evidence = new Evidence(facts, stats.Sources);

        if (stats.DealCount < Thresholds.BuyerConcentration.MinDeals || stats.TopSupplier is not { } top)
        {
            return SignalFactory.Create(
                SignalKey.BuyerConcentration,
                SignalStatus.Unknown,
                "signal.buyer.smallSample",
                new()
                {
                    ["months"] = stats.WindowMonths,
                    ["n"] = stats.DealCount,
                    ["min"] = Thresholds.BuyerConcentration.MinDeals,
                },
                evidence,
                stats.DealCount);
        }

        var share = (decimal)top.DealCount / stats.DealCount;
        var (status, reasonKey) = share >= Thresholds.BuyerConcentration.WarnMinShare
            ? (SignalStatus.Warn, "signal.buyer.warn")
            : (SignalStatus.Good, "signal.buyer.good");

        return SignalFactory.Create(
            SignalKey.BuyerConcentration,
            status,
            reasonKey,
            new()
            {
                ["months"] = stats.WindowMonths,
                ["n"] = stats.DealCount,
                ["top"] = top.DealCount,
                // Floored, so a GOOD share never displays as the 60% threshold.
                ["share"] = (int)Math.Floor(share * 100),
            },
            evidence,
            stats.DealCount);
    }

    private static string SupplierText(TopSupplier supplier) =>
        supplier.Tin is { } tin
            ? $"{supplier.Name} ({Uz.Render("evidence.tin", "tin", tin)}), {UzFormat.Number(supplier.DealCount)}"
            : $"{supplier.Name}, {UzFormat.Number(supplier.DealCount)}";
}
