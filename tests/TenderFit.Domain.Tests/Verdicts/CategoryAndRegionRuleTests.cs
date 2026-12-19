using TenderFit.Domain.Verdicts;
using static TenderFit.Domain.Tests.Verdicts.SyntheticEngine;

namespace TenderFit.Domain.Tests.Verdicts;

public sealed class CategoryAndRegionRuleTests
{
    [Fact]
    public void Category_IsGood_WhenLotSharesACategory_NamingTheFirstShared()
    {
        var signal = Evaluate(
            profile: Profile(categories: ["construction", "furniture"]),
            lot: Lot(categories: ["computers", "furniture", "construction"])).Signal(SignalKey.Category);

        Assert.Equal(SignalStatus.Good, signal.Status);
        Assert.Equal("Mebel", signal.ReasonParams["category"]);
        Assert.Equal("Lot sizning toifangizga mos: Mebel.", signal.ReasonUz);
    }

    [Fact]
    public void Category_IsBlock_WhenClassifiedWithoutOverlap()
    {
        var signal = Evaluate(lot: Lot(categories: ["medical"])).Signal(SignalKey.Category);
        Assert.Equal(SignalStatus.Block, signal.Status);
        Assert.Equal("Tibbiy buyumlar", signal.ReasonParams["category"]);
    }

    [Fact]
    public void Category_IsUnknown_WhenLotUnclassified() =>
        Assert.Equal(SignalStatus.Unknown, Evaluate(lot: Lot(categories: [])).Signal(SignalKey.Category).Status);

    [Fact]
    public void Region_IsGood_WhenLotRegionInProfile()
    {
        var signal = Evaluate(profile: Profile(regions: ["toshkent-sh", "samarqand"])).Signal(SignalKey.Region);
        Assert.Equal(SignalStatus.Good, signal.Status);
        Assert.Equal("Samarqand viloyati", signal.ReasonParams["region"]);
    }

    [Fact]
    public void Region_IsWarn_WhenLotRegionNotInProfile() =>
        Assert.Equal(SignalStatus.Warn, Evaluate(profile: Profile(regions: ["andijon"])).Signal(SignalKey.Region).Status);

    [Fact]
    public void Region_IsWarn_WhenProfileHasNoRegions() =>
        Assert.Equal(SignalStatus.Warn, Evaluate(profile: Profile(regions: [])).Signal(SignalKey.Region).Status);

    [Fact]
    public void Region_IsUnknown_WhenLotRegionUnknown()
    {
        var signal = Evaluate(lot: Lot(regionKey: null)).Signal(SignalKey.Region);
        Assert.Equal(SignalStatus.Unknown, signal.Status);
        Assert.Equal("signal.region.unknown", signal.ReasonKey);
    }
}
