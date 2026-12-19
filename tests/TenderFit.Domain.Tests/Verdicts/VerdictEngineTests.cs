using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class VerdictEngineTests
{
    [Fact]
    public void Evaluate_ReturnsSixSignals_InSignalKeyOrder()
    {
        var keys = Evaluate().Signals.Select(signal => signal.Key);
        Assert.Equal(Enum.GetValues<SignalKey>(), keys);
    }

    [Fact]
    public void Evaluate_IsKir_WhenEverySignalIsGood()
    {
        var evaluation = Evaluate();
        Assert.All(evaluation.Signals, signal => Assert.Equal(SignalStatus.Good, signal.Status));
        Assert.Equal(Verdict.Kir, evaluation.Verdict);
    }

    [Fact]
    public void Evaluate_IsKirma_WithASingleBlock() =>
        Assert.Equal(Verdict.Kirma, Evaluate(lot: Lot(timeLeft: TimeSpan.FromHours(1))).Verdict);

    [Fact]
    public void Evaluate_BlockBeatsThreeUnknowns()
    {
        var evaluation = Evaluate(
            lot: Lot(categories: ["medical"], regionKey: null, currency: "USD"),   // category BLOCK, region + budget UNKNOWN
            stats: Stats(buyer: Buyer(dealCount: 0)));                             // buyer UNKNOWN

        Assert.Equal(3, evaluation.Counts.Unknown);
        Assert.Equal(1, evaluation.Counts.Block);
        Assert.Equal(Verdict.Kirma, evaluation.Verdict);
    }

    [Fact]
    public void Evaluate_IsEhtiyotBol_WithTwoWarnings()
    {
        var evaluation = Evaluate(
            profile: Profile(regions: ["andijon"]),
            lot: Lot(timeLeft: TimeSpan.FromDays(2)));

        Assert.Equal(2, evaluation.Counts.Warn);
        Assert.Equal(Verdict.EhtiyotBol, evaluation.Verdict);
    }

    [Fact]
    public void Evaluate_IsKir_WithOneWarning() =>
        Assert.Equal(Verdict.Kir, Evaluate(profile: Profile(regions: ["andijon"])).Verdict);

    [Fact]
    public void Evaluate_IsEhtiyotBol_WithThreeUnknowns()
    {
        var evaluation = Evaluate(
            lot: Lot(regionKey: null, currency: "USD"),
            stats: Stats(buyer: Buyer(dealCount: 3, top: 1)));

        Assert.Equal(3, evaluation.Counts.Unknown);
        Assert.Equal(Verdict.EhtiyotBol, evaluation.Verdict);
    }

    [Fact]
    public void Evaluate_IsKir_WithTwoUnknowns() =>
        Assert.Equal(Verdict.Kir, Evaluate(lot: Lot(regionKey: null, currency: "USD")).Verdict);

    [Fact]
    public void Evaluate_IsDeterministic()
    {
        var first = Evaluate();
        var second = Evaluate();
        Assert.Equal(first.Verdict, second.Verdict);
        Assert.Equal(first.Signals.Select(signal => signal.ReasonUz), second.Signals.Select(signal => signal.ReasonUz));
    }

    [Fact]
    public void Evaluate_AlwaysIncludesTheGeneralDepositChecklistItemFirst()
    {
        var first = Evaluate().Checklist[0];
        Assert.Equal("checklist.deposit", first.Key);
        Assert.Equal("Zakalat miqdorini lot sahifasida tekshiring.", first.TextUz);
        Assert.All(Evaluate().Checklist, item => Assert.Equal(ChecklistScope.General, item.Scope));
    }

    [Fact]
    public void Evaluate_NeverExpressesAProbabilityOrChance()
    {
        var evaluation = Evaluate(stats: Stats(buyer: Buyer(dealCount: 10, top: 7)));
        foreach (var signal in evaluation.Signals)
        {
            Assert.DoesNotContain("ehtimol", signal.ReasonUz, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("imkoniyat", signal.ReasonUz, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(signal.ReasonParams.Keys, key => key.Contains("probab", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void Evaluate_GivesSampleSizeOnlyToDataClaims()
    {
        var evaluation = Evaluate();
        Assert.Null(evaluation.Signal(SignalKey.Category).SampleSize);
        Assert.Null(evaluation.Signal(SignalKey.TimeLeft).SampleSize);
        Assert.Null(evaluation.Signal(SignalKey.Budget).SampleSize);
        Assert.Null(evaluation.Signal(SignalKey.Region).SampleSize);
        Assert.NotNull(evaluation.Signal(SignalKey.Competition).SampleSize);
        Assert.NotNull(evaluation.Signal(SignalKey.BuyerConcentration).SampleSize);
    }

    [Fact]
    public void Profile_RejectsInvalidInvariants()
    {
        Assert.Throws<ArgumentException>(() => new Profile([], [], 1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Profile(["furniture"], [], 0m));
    }

    [Theory]
    [InlineData(new[] { "computers", "furniture" }, new[] { "furniture" }, "furniture")]
    [InlineData(new[] { "computers", "furniture" }, new[] { "medical" }, "computers")]
    [InlineData(new string[0], new[] { "furniture" }, null)]
    public void ReferenceCategory_PrefersProfileCategory_ThenFirstLotCategory(string[] lot, string[] profile, string? expected) =>
        Assert.Equal(expected, ReferenceCategory.Select(lot, profile));
}
