using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class CompetitionRuleTests
{
    [Fact]
    public void Competition_IsGood_AtMedianExactlyThree_LevelOrta()
    {
        var evaluation = Evaluate(stats: Stats(similar: Similar(median: 3m, withParticipants: 217)));
        var signal = evaluation.Signal(SignalKey.Competition);

        Assert.Equal(SignalStatus.Good, signal.Status);
        Assert.Equal(CompetitionLevel.Orta, evaluation.CompetitionLevel);
        Assert.Equal("O'xshash 217 ta bitimda ishtirokchilar soni medianasi: 3 (o'rta raqobat).", signal.ReasonUz);
        Assert.Equal(217, signal.SampleSize);
    }

    [Fact]
    public void Competition_IsWarn_JustAboveMedianThree_LevelYuqori()
    {
        var evaluation = Evaluate(stats: Stats(similar: Similar(median: 3.5m)));
        Assert.Equal(SignalStatus.Warn, evaluation.Signal(SignalKey.Competition).Status);
        Assert.Equal(CompetitionLevel.Yuqori, evaluation.CompetitionLevel);
    }

    [Fact]
    public void Competition_LevelIsPast_AtMedianExactlyTwo() =>
        Assert.Equal(CompetitionLevel.Past, Evaluate(stats: Stats(similar: Similar(median: 2m))).CompetitionLevel);

    [Fact]
    public void Competition_LevelIsOrta_JustAboveMedianTwo() =>
        Assert.Equal(CompetitionLevel.Orta, Evaluate(stats: Stats(similar: Similar(median: 2.5m))).CompetitionLevel);

    [Fact]
    public void Competition_IsKnown_WithExactlyTenSamples() =>
        Assert.Equal(SignalStatus.Good, SignalFor(Similar(withParticipants: 10)).Status);

    [Fact]
    public void Competition_IsUnknown_WithNineSamples()
    {
        var evaluation = Evaluate(stats: Stats(similar: Similar(withParticipants: 9, total: 30)));
        var signal = evaluation.Signal(SignalKey.Competition);

        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.competition.smallSample", signal.ReasonKey);
        Assert.Equal(9, signal.SampleSize);
        Assert.Null(evaluation.CompetitionLevel);
    }

    [Fact]
    public void Competition_IsUnknown_WithoutReferenceCategory()
    {
        var evaluation = Evaluate(stats: Stats(similar: Similar(category: null, withParticipants: 0, median: null)));
        var signal = evaluation.Signal(SignalKey.Competition);

        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.competition.noCategory", signal.ReasonKey);
        Assert.Null(signal.SampleSize);
        Assert.Null(evaluation.CompetitionLevel);
    }

    [Fact]
    public void Competition_PassesSourcesThroughAsEvidence()
    {
        var similar = Similar() with { Sources = [new SourceLink("Bitim #1", "https://etender.uzex.uz/lot/2")] };
        Assert.Single(SignalFor(similar).Evidence.Sources);
    }

    private static Signal SignalFor(SimilarDealsStats similar) =>
        Evaluate(stats: Stats(similar: similar)).Signal(SignalKey.Competition);
}
