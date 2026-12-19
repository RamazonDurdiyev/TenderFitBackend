using TenderFit.Domain.Currencies;
using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// Compares the lot's value with the supplier's maximum contract value: GOOD up to 1x,
/// WARN up to 2x, BLOCK above. UNKNOWN when the lot is not in UZS or has no positive cost,
/// because the profile limit is in UZS and no exchange rate is ever guessed.
/// </summary>
internal static class BudgetRule
{
    public static Signal Evaluate(Profile profile, LotFacts lot)
    {
        List<EvidenceFact> facts = [];
        if (lot.EstimatedCost is { } cost)
        {
            facts.Add(new EvidenceFact(Uz.Text("evidence.lotBudget"), UzFormat.Money(cost, lot.Currency)));
        }

        facts.Add(new EvidenceFact(Uz.Text("evidence.maxContractValue"), UzFormat.Money(profile.MaxContractValue, CurrencyNormalizer.Uzs)));
        var evidence = new Evidence(facts, []);

        if (lot.Currency is null)
        {
            return Unknown("signal.budget.noCurrency", [], evidence);
        }

        if (lot.Currency != CurrencyNormalizer.Uzs)
        {
            return Unknown("signal.budget.foreignCurrency", new() { ["currency"] = lot.Currency }, evidence);
        }

        if (lot.EstimatedCost is not { } amount || amount <= 0)
        {
            return Unknown("signal.budget.noCost", [], evidence);
        }

        var ratio = amount / profile.MaxContractValue;
        var (status, reasonKey) = ratio switch
        {
            <= Thresholds.BudgetRatio.GoodMax => (SignalStatus.Good, "signal.budget.good"),
            <= Thresholds.BudgetRatio.WarnMax => (SignalStatus.Warn, "signal.budget.warn"),
            _ => (SignalStatus.Block, "signal.budget.block"),
        };

        return SignalFactory.Create(
            SignalKey.Budget,
            status,
            reasonKey,
            new() { ["ratio"] = DisplayRatio(ratio) },
            evidence,
            null);
    }

    /// <summary>
    /// Two decimals, rounded half away from zero ("1,88"). A ratio just above a threshold is
    /// shown one hundredth above it, never as the threshold itself: "1 baravar katta" on a
    /// WARN would read as a contradiction.
    /// </summary>
    private static decimal DisplayRatio(decimal ratio)
    {
        var rounded = Math.Round(ratio, 2, MidpointRounding.AwayFromZero);
        foreach (var threshold in (ReadOnlySpan<decimal>)[Thresholds.BudgetRatio.GoodMax, Thresholds.BudgetRatio.WarnMax])
        {
            if (ratio > threshold && rounded <= threshold)
            {
                return threshold + 0.01m;
            }
        }

        return rounded;
    }

    private static Signal Unknown(string reasonKey, Dictionary<string, object> parameters, Evidence evidence) =>
        SignalFactory.Create(SignalKey.Budget, SignalStatus.Unknown, reasonKey, parameters, evidence, null);
}
