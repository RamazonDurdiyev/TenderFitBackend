using TenderFit.Domain.Regions;

namespace TenderFit.Domain.Tests.Reference;

public sealed class RegionResolverTests
{
    [Theory]
    [InlineData("Самарқанд вилояти ", "samarqand")] // trailing space, as in the source
    [InlineData("Навоий вилояти", "navoiy")]
    [InlineData("Тошкент вилояти", "toshkent-v")]
    [InlineData("Қашқадарё вилояти", "qashqadaryo")]
    [InlineData("Қорақалпоғистон Республикаси", "qoraqalpogiston")]
    [InlineData("Сурхандарё вилояти", "surxondaryo")]
    [InlineData("Сирдарё вилояти", "sirdaryo")]
    [InlineData("Farg‘ona viloyati", "fargona")]
    [InlineData("Ташкентская область", "toshkent-v")]
    [InlineData("Тошкент шаҳри", "toshkent-sh")]
    public void Resolve_MatchesRegionNames(string region, string expected) =>
        Assert.Equal(expected, RegionResolver.Resolve(region, districtName: null));

    [Theory]
    // Every district seen with a null region in the Phase 1 snapshot, plus Latin and Russian forms.
    [InlineData("Шайхонтоҳур тумани")]
    [InlineData("Юнусобод тумани")]
    [InlineData("Бектемир тумани")]
    [InlineData("Олмазор тумани")]
    [InlineData("Мирзо Улуғбек тумани")]
    [InlineData("Чилонзор тумани")]
    [InlineData("Сирғали тумани")]
    [InlineData("Яшнобод тумани")]
    [InlineData("Учтепа тумани")]
    [InlineData("Яккасарой тумани")]
    [InlineData("Миробод тумани")]
    [InlineData("Янги ҳаёт тумани")]
    [InlineData("Yunusobod tumani")]
    [InlineData("Mirzo Ulug'bek tumani")]
    [InlineData("Чиланзарский район")]
    public void Resolve_DerivesTashkentCity_FromDistrict_WhenRegionMissing(string district) =>
        Assert.Equal(RegionCatalog.TashkentCity, RegionResolver.Resolve(null, district));

    [Fact]
    public void Resolve_IsUnknown_WhenRegionMissingAndDistrictElsewhere() =>
        Assert.Null(RegionResolver.Resolve(null, "Бекобод"));

    [Fact]
    public void Resolve_IsUnknown_WhenRegionAndDistrictMissing() =>
        Assert.Null(RegionResolver.Resolve("  ", null));

    [Fact]
    public void Resolve_IsUnknown_ForAnUnrecognisedRegion_EvenWithATashkentDistrict() =>
        Assert.Null(RegionResolver.Resolve("Noma'lum hudud", "Чилонзор тумани"));

    [Fact]
    public void Resolve_KeepsRegion_WhenRegionAndDistrictDisagree() =>
        Assert.Equal("toshkent-v", RegionResolver.Resolve("Тошкент вилояти", "Юнусобод тумани"));

    [Fact]
    public void Catalog_HasFourteenKnownRegions_WithNames()
    {
        Assert.Equal(14, RegionCatalog.Keys.Count);
        Assert.All(RegionCatalog.Keys, key => Assert.False(string.IsNullOrWhiteSpace(RegionCatalog.NameUz(key))));
        Assert.False(RegionCatalog.IsKnown("toshkent"));
    }
}
