using TenderFit.Domain.Common;
using TenderFit.Domain.Currencies;
using TenderFit.Domain.Deals;

namespace TenderFit.Domain.Tests.Reference;

public sealed class NormalisationTests
{
    [Theory]
    [InlineData("UZS", "UZS")]
    [InlineData(" usd ", "USD")]
    [InlineData("EUR", "EUR")]
    [InlineData("RUB", "RUB")]
    [InlineData("CNY", "CNY")]
    [InlineData("Сум", "UZS")]
    [InlineData("So‘m", "UZS")]
    [InlineData("Узбекский сум", "UZS")]
    [InlineData("Доллар", "USD")]
    [InlineData("Евро", "EUR")]
    [InlineData("Рубль", "RUB")]
    public void Currency_NormalisesCodesAndNames(string raw, string expected) =>
        Assert.Equal(expected, CurrencyNormalizer.Normalize(raw));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("KZT")]
    [InlineData("Тенге")]
    public void Currency_IsNull_WhenUnrecognised(string? raw) => Assert.Null(CurrencyNormalizer.Normalize(raw));

    [Theory]
    // Every distinct status in the Phase 1 snapshot.
    [InlineData("Баённома шакллантирилган", DealOutcome.Concluded)]
    [InlineData("Ғолиб томонидан қабул қилинган (Амалга ошган)", DealOutcome.Concluded)]
    [InlineData("Бажарилган", DealOutcome.Concluded)]
    [InlineData("Иш бажарилганлиги тасдиқлаш ҳолатида", DealOutcome.Concluded)]
    [InlineData("Буюртмачи томонидан рад етилган", DealOutcome.Rejected)]
    [InlineData("Етказиб берувчи томонидан рад етилган", DealOutcome.Rejected)]
    [InlineData("Шартнома бекор қилинган", DealOutcome.Rejected)]
    [InlineData("Аksept qabul qilish rad etdi", DealOutcome.Rejected)]
    [InlineData(" Буюртмачи томонидан рад етилган ", DealOutcome.Rejected)]
    public void Outcome_MapsEveryKnownStatus(string status, DealOutcome expected)
    {
        Assert.Equal(expected, DealOutcomeMapper.Map(status));
        Assert.True(DealOutcomeMapper.IsMapped(status));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Янги ҳолат")]
    public void Outcome_IsUnknown_ForUnmappedStatus(string? status)
    {
        Assert.Equal(DealOutcome.Unknown, DealOutcomeMapper.Map(status));
        Assert.False(DealOutcomeMapper.IsMapped(status));
    }

    [Fact]
    public void SupplierKey_PrefersTin() => Assert.Equal("306591037", SupplierKey.From(" 306591037 ", "X"));

    [Fact]
    public void SupplierKey_FallsBackToNormalisedName_IgnoringQuotes() =>
        Assert.Equal(
            SupplierKey.From(null, "\"TA’MINOT VA LOGISTIKA XIZMATI\" MCHJ"),
            SupplierKey.From("", "«Ta'minot  va logistika xizmati» MCHJ"));

    [Fact]
    public void SupplierKey_IsPrefixedName_WithoutTin() =>
        Assert.StartsWith(SupplierKey.NamePrefix, SupplierKey.From(null, "VM BUSINESS OOO"));

    [Fact]
    public void SupplierKey_IsNull_WithoutTinOrName() => Assert.Null(SupplierKey.From(null, "  "));

    [Fact]
    public void TextNormalizer_UnifiesScriptQuirks() =>
        Assert.Equal("o'quv ta'mir еlka", TextNormalizer.Normalize("  O‘quv   TAʼMIR Ёlka "));

    [Theory]
    [InlineData(new[] { 3 }, 3)]
    [InlineData(new[] { 5, 1, 3 }, 3)]
    [InlineData(new[] { 4, 1, 3, 2 }, 2.5)]
    public void Median_IsTheMiddleValue(int[] values, double expected) =>
        Assert.Equal((decimal)expected, Statistics.Median(values));

    [Fact]
    public void Median_IsNull_ForAnEmptySample() => Assert.Null(Statistics.Median([]));
}
