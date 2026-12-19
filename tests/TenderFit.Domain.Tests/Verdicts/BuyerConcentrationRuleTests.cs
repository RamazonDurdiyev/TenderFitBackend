using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class BuyerConcentrationRuleTests
{
    [Fact]
    public void Buyer_IsWarn_AtShareExactlySixtyPercent()
    {
        var signal = SignalFor(Buyer(dealCount: 5, top: 3));
        Assert.Equal(SignalStatus.Warn, signal.Status);
        Assert.Equal(60, signal.ReasonParams["share"]);
    }

    [Fact]
    public void Buyer_IsGood_JustBelowSixtyPercent()
    {
        var signal = SignalFor(Buyer(dealCount: 1000, top: 599));
        Assert.Equal(SignalStatus.Good, signal.Status);
        Assert.Equal(59, signal.ReasonParams["share"]);
    }

    [Fact]
    public void Buyer_IsKnown_WithExactlyFiveDeals() =>
        Assert.NotEqual(SignalStatus.Unknown, SignalFor(Buyer(dealCount: 5, top: 1)).Status);

    [Fact]
    public void Buyer_IsUnknown_WithFourDeals()
    {
        var signal = SignalFor(Buyer(dealCount: 4, top: 1));
        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.buyer.smallSample", signal.ReasonKey);
        Assert.Equal(4, signal.SampleSize);
    }

    [Fact]
    public void Buyer_IsUnknown_WithNoDeals() =>
        Assert.Equal(SignalStatus.Unknown, SignalFor(Buyer(dealCount: 0)).Status);

    [Fact]
    public void Buyer_ReasonIsFactualAndNeutral()
    {
        var signal = SignalFor(Buyer(dealCount: 20, top: 4));
        Assert.Equal(
            "So'nggi 12 oyda bu buyurtmachining 20 ta bitimidan 4 tasi (20%) bitta yetkazib beruvchiga to'g'ri kelgan.",
            signal.ReasonUz);
        Assert.Equal(20, signal.SampleSize);
    }

    [Fact]
    public void Buyer_EvidenceNamesTopSupplierAndExcludedDeals()
    {
        var facts = SignalFor(Buyer(dealCount: 20, top: 4, excluded: 2)).Evidence.Facts;
        Assert.Contains(facts, fact => fact.Value.Contains("SYNTHETIC MCHJ", StringComparison.Ordinal));
        Assert.Contains(facts, fact => fact.LabelUz == "Yetkazib beruvchisi ko'rsatilmagan bitimlar" && fact.Value == "2");
    }

    private static Signal SignalFor(BuyerStats buyer) =>
        Evaluate(stats: Stats(buyer: buyer)).Signal(SignalKey.BuyerConcentration);
}
