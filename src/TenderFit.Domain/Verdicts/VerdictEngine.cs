using TenderFit.Domain.Verdicts.Rules;

namespace TenderFit.Domain.Verdicts;

/// <summary>
/// The verdict engine (spec 7.3): pure and deterministic. It does no I/O and reads no
/// clock: <paramref name="now"/> is passed in, so the same inputs always give the same output.
/// </summary>
public static class VerdictEngine
{
    /// <summary>Evaluates one lot for one profile.</summary>
    public static Evaluation Evaluate(Profile profile, LotFacts lot, LotStats stats, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentNullException.ThrowIfNull(lot);
        ArgumentNullException.ThrowIfNull(stats);

        Signal[] signals =
        [
            CategoryRule.Evaluate(profile, lot),
            TimeLeftRule.Evaluate(lot, now),
            BudgetRule.Evaluate(profile, lot),
            RegionRule.Evaluate(profile, lot),
            CompetitionRule.Evaluate(stats.SimilarDeals),
            BuyerConcentrationRule.Evaluate(stats.Buyer),
        ];

        return new Evaluation(
            DecisionRule.Decide(signals),
            signals,
            Checklist.Items,
            CompetitionRule.Level(stats.SimilarDeals));
    }
}
