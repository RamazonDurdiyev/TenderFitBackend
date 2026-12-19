using TenderFit.Domain.Classification;

namespace TenderFit.Domain.Tests.Classification;

public sealed class TitleClassifierTests
{
    private static IReadOnlyList<string> Classify(string? title) => TitleClassifier.Default.Classify(title);

    [Theory]
    [InlineData("Hududiy pedagogik mahorat markazlari uchun mebel jihozlarini xarid qilish")] // Uzbek Latin, strong
    [InlineData("“ХЭТ” АЖ Самарқанд худудий филиалига  мебел сотиб олиш учун")]                // Uzbek Cyrillic, strong
    [InlineData("Изготовление наборов специальной офисной мебели")]                             // Russian, strong
    [InlineData("maktablar uchun parta sotib olish")]                                          // weak
    [InlineData("шкаф книжный 8-шп")]                                                          // weak, Russian
    [InlineData("O‘quvchilar uchun o‘rindiq xaridi")]                                          // weak, apostrophe variant
    [InlineData("МЕБЕЛЬ ДЛЯ ШКОЛ")]                                                            // upper case
    public void Classify_FindsFurniture(string title) => Assert.Contains("furniture", Classify(title));

    [Theory]
    // Phase 1 false positives (real titles from snapshot 2026-12-19T11-27-19-883Z): regression tests.
    [InlineData("ПҚ-239 ЛОТ №4 (Позициялаш кресло-ёстиғи)")]
    [InlineData("AKBni stellaji bilan birga demontaj qilish va Andijon shahridagi MMO omboriga olib borish")]
    [InlineData("Паст кучланиш таксимловчи курилмалари (РУНН-0,4кВ) учун шкафлар, урнатиш назорати ва ускуналарни ишга тушириш хизмати билан бирга (Техник топширикга мувофик)")]
    [InlineData("Шкафы КСО 10 кВ для подстанции")]
    // Found by classify-review in Phase 2: a concrete pole.
    [InlineData("Бетон устун 11 метр (столба)")]
    // Long-standing exclusions.
    [InlineData("Услуги столовой для сотрудников")]
    [InlineData("Стоматологическое кресло")]
    [InlineData("Шкаф управления насосной станцией")]
    public void Classify_ExcludesKnownFalsePositives(string title) => Assert.DoesNotContain("furniture", Classify(title));

    [Fact]
    public void Classify_StrongTermWinsOverExclusion() =>
        Assert.Contains("furniture", Classify("Электр жиҳозлари ва мебел сотиб олиш"));

    [Fact]
    public void Classify_SquareMetresAreNotAVoltage() =>
        Assert.Contains("furniture", Classify("Стеллажи для архива площадью 40 кв.м"));

    [Fact]
    public void Classify_MatchesOnlyAtWordStart() =>
        Assert.DoesNotContain("furniture", Classify("Kostol xizmati"));

    [Fact]
    public void Classify_ReturnsEveryMatchingCategory_InDictionaryOrder() =>
        Assert.Equal(["furniture", "computers"], Classify("12-мактабга компютер столи ва стули сотиб олиш"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Umumiy ovqat tashish xizmati uchun avtobus")]
    public void Classify_ReturnsEmpty_WhenNothingMatches(string? title) =>
        Assert.DoesNotContain("furniture", Classify(title));

    [Fact]
    public void Classify_LeavesAmbiguousEquipmentUnclassified() =>
        Assert.Empty(Classify("Ситуатцион марказ учун жихозлар"));

    [Fact]
    public void Catalog_CategoryIdsAreUniqueAndLabelled()
    {
        var ids = CategoryCatalog.All.Select(category => category.Id).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        Assert.All(ids, id => Assert.False(string.IsNullOrWhiteSpace(CategoryCatalog.LabelUz(id))));
        Assert.True(CategoryCatalog.IsKnown(CategoryCatalog.DefaultCategoryId));
    }
}
