using TenderFit.Domain.Classification;
using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// Median participants in similar deals: GOOD up to 3, WARN above. UNKNOWN without a
/// reference category or with fewer than 10 deals of known participant count.
/// </summary>
internal static class CompetitionRule
{
    public static Signal Evaluate(SimilarDealsStats stats)
    {
        if (stats.Category is null)
        {
            return SignalFactory.Create(
                SignalKey.Competition,
                SignalStatus.Unknown,
                "signal.competition.noCategory",
                [],
                new Evidence([PeriodFact(stats)], []),
                null);
        }

        var evidence = new Evidence(
            [
                PeriodFact(stats),
                new EvidenceFact(Uz.Text("evidence.category"), CategoryCatalog.LabelUz(stats.Category)),
                new EvidenceFact(Uz.Text("evidence.similarTotal"), UzFormat.Number(stats.Total)),
                new EvidenceFact(Uz.Text("evidence.withParticipants"), UzFormat.Number(stats.WithParticipants)),
            ],
            stats.Sources);

        if (Level(stats) is not { } level || stats.MedianParticipants is not { } median)
        {
            return SignalFactory.Create(
                SignalKey.Competition,
                SignalStatus.Unknown,
                "signal.competition.smallSample",
                new() { ["n"] = stats.WithParticipants, ["min"] = Thresholds.Competition.MinSample },
                evidence,
                stats.WithParticipants);
        }

        var (status, reasonKey) = median <= Thresholds.Competition.GoodMaxMedian
            ? (SignalStatus.Good, "signal.competition.good")
            : (SignalStatus.Warn, "signal.competition.warn");

        return SignalFactory.Create(
            SignalKey.Competition,
            status,
            reasonKey,
            new()
            {
                ["median"] = median,
                ["n"] = stats.WithParticipants,
                ["level"] = Uz.Text(LevelKey(level)),
            },
            evidence,
            stats.WithParticipants);
    }

    /// <summary>The competition level, or <see langword="null"/> whenever the signal is UNKNOWN.</summary>
    public static CompetitionLevel? Level(SimilarDealsStats stats)
    {
        if (stats.Category is null
            || stats.WithParticipants < Thresholds.Competition.MinSample
            || stats.MedianParticipants is not { } median)
        {
            return null;
        }

        return median switch
        {
            <= Thresholds.Competition.LowMaxMedian => CompetitionLevel.Past,
            <= Thresholds.Competition.GoodMaxMedian => CompetitionLevel.Orta,
            _ => CompetitionLevel.Yuqori,
        };
    }

    private static string LevelKey(CompetitionLevel level) => level switch
    {
        CompetitionLevel.Past => "competition.level.past",
        CompetitionLevel.Orta => "competition.level.orta",
        CompetitionLevel.Yuqori => "competition.level.yuqori",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };

    private static EvidenceFact PeriodFact(SimilarDealsStats stats) =>
        new(Uz.Text("evidence.period"), Uz.Render("evidence.periodValue", "months", stats.WindowMonths));
}
