using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class BudgetRuleTests
{
    private const decimal Max = 1_000_000_000m;

    [Fact]
    public void Budget_IsGood_AtRatioExactlyOne() =>
        Assert.Equal(SignalStatus.Good, SignalFor(cost: Max).Status);

    [Fact]
    public void Budget_IsWarn_JustAboveRatioOne() =>
        Assert.Equal(SignalStatus.Warn, SignalFor(cost: Max + 0.01m).Status);

    [Fact]
    public void Budget_IsWarn_AtRatioExactlyTwo() =>
        Assert.Equal(SignalStatus.Warn, SignalFor(cost: 2 * Max).Status);

    [Fact]
    public void Budget_IsBlock_JustAboveRatioTwo() =>
        Assert.Equal(SignalStatus.Block, SignalFor(cost: (2 * Max) + 0.01m).Status);

    [Fact]
    public void Budget_RendersRatioWithUzbekDecimalComma()
    {
        // SYNTHETIC values from the spec example: 1 882 100 000 against 1 000 000 000.
        var signal = SignalFor(cost: 1_882_100_000m);
        Assert.Equal(1.88m, signal.ReasonParams["ratio"]);
        Assert.Equal("Lot qiymati sizning maksimal shartnoma qiymatingizdan 1,88 baravar katta.", signal.ReasonUz);
        Assert.Equal("1 882 100 000 so'm", signal.Evidence.Facts[0].Value);
    }

    [Fact]
    public void Budget_NeverDisplaysAWarnRatioAsOne() =>
        Assert.Equal(1.01m, SignalFor(cost: Max + 1m).ReasonParams["ratio"]);

    [Fact]
    public void Budget_NeverDisplaysABlockRatioAsTwo() =>
        Assert.Equal(2.01m, SignalFor(cost: (2 * Max) + 1m).ReasonParams["ratio"]);

    [Fact]
    public void Budget_IsUnknown_ForForeignCurrency()
    {
        var signal = SignalFor(cost: 100m, currency: "USD");
        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.budget.foreignCurrency", signal.ReasonKey);
        Assert.Equal("USD", signal.ReasonParams["currency"]);
    }

    [Fact]
    public void Budget_IsUnknown_ForUnrecognisedCurrency() =>
        Assert.Equal("signal.budget.noCurrency", SignalFor(cost: 100m, currency: null).ReasonKey);

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Budget_IsUnknown_ForNonPositiveCost(int cost)
    {
        var signal = SignalFor(cost: cost);
        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.budget.noCost", signal.ReasonKey);
    }

    [Fact]
    public void Budget_IsUnknown_ForMissingCost() =>
        Assert.Equal("signal.budget.noCost", SignalFor(cost: null).ReasonKey);

    [Fact]
    public void Budget_IsNotADataClaim() => Assert.Null(SignalFor(cost: Max).SampleSize);

    private static Signal SignalFor(decimal? cost, string? currency = "UZS") =>
        Evaluate(profile: Profile(maxContractValue: Max), lot: Lot(cost: cost, currency: currency)).Signal(SignalKey.Budget);
}
