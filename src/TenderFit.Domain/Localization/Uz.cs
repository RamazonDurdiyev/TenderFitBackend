using System.Collections.Frozen;
using System.Text.RegularExpressions;

namespace TenderFit.Domain.Localization;

/// <summary>
/// THE single source of Uzbek UI text. Every sentence, label and name shown to a user is
/// here, addressed by a stable key; nothing else in the solution contains Uzbek prose.
/// Templates use <c>{name}</c> placeholders filled by <see cref="Render"/>.
/// </summary>
/// <remarks>
/// Wording rules: buyer concentration is neutral and factual, every data claim states its
/// sample size, and nothing is ever phrased as a probability or a chance of winning.
/// </remarks>
public static partial class Uz
{
    private static readonly FrozenDictionary<string, string> Texts = new Dictionary<string, string>
    {
        // Categories (ids from CategoryCatalog).
        ["category.furniture"] = "Mebel",
        ["category.computers"] = "Kompyuter texnikasi",
        ["category.stationery"] = "Kanselyariya",
        ["category.construction"] = "Qurilish va ta'mirlash",
        ["category.food"] = "Oziq-ovqat",
        ["category.medical"] = "Tibbiy buyumlar",

        // Regions (keys from RegionCatalog).
        ["region.toshkent-sh"] = "Toshkent shahri",
        ["region.toshkent-v"] = "Toshkent viloyati",
        ["region.andijon"] = "Andijon viloyati",
        ["region.buxoro"] = "Buxoro viloyati",
        ["region.fargona"] = "Farg'ona viloyati",
        ["region.jizzax"] = "Jizzax viloyati",
        ["region.xorazm"] = "Xorazm viloyati",
        ["region.namangan"] = "Namangan viloyati",
        ["region.navoiy"] = "Navoiy viloyati",
        ["region.qashqadaryo"] = "Qashqadaryo viloyati",
        ["region.qoraqalpogiston"] = "Qoraqalpog'iston Respublikasi",
        ["region.samarqand"] = "Samarqand viloyati",
        ["region.sirdaryo"] = "Sirdaryo viloyati",
        ["region.surxondaryo"] = "Surxondaryo viloyati",

        // Signal: category.
        ["signal.category.good"] = "Lot sizning toifangizga mos: {category}.",
        ["signal.category.block"] = "Lot toifasi ({category}) sizning profilingizdagi toifalarga kirmaydi.",
        ["signal.category.unknown"] = "Lot toifasini nomidan aniqlab bo'lmadi.",

        // Signal: time left.
        ["signal.timeLeft.good"] = "Ariza topshirishga {days} kun qoldi.",
        ["signal.timeLeft.warn"] = "Ariza topshirishga {days} kun qoldi.",
        ["signal.timeLeft.block"] = "Ariza topshirishga 1 kundan kam vaqt qoldi ({hours} soat).",
        ["signal.timeLeft.closed"] = "Ariza qabul qilish muddati tugagan.",

        // Signal: budget.
        ["signal.budget.good"] = "Lot qiymati sizning maksimal shartnoma qiymatingiz doirasida.",
        ["signal.budget.warn"] = "Lot qiymati sizning maksimal shartnoma qiymatingizdan {ratio} baravar katta.",
        ["signal.budget.block"] = "Lot qiymati sizning maksimal shartnoma qiymatingizdan {ratio} baravar katta (2 baravardan ortiq).",
        ["signal.budget.foreignCurrency"] = "Lot qiymati {currency} valyutasida, shuning uchun so'mdagi chegarangiz bilan solishtirilmadi.",
        ["signal.budget.noCurrency"] = "Lot valyutasi aniqlanmadi, shuning uchun qiymatni solishtirib bo'lmadi.",
        ["signal.budget.noCost"] = "Lot qiymati ko'rsatilmagan.",

        // Signal: region.
        ["signal.region.good"] = "Lot hududi sizning hududlaringizdan biri: {region}.",
        ["signal.region.warn"] = "Lot hududi ({region}) sizning profilingizda yo'q.",
        ["signal.region.unknown"] = "Lot hududi aniqlanmadi.",

        // Signal: competition.
        ["signal.competition.good"] = "O'xshash {n} ta bitimda ishtirokchilar soni medianasi: {median} ({level}).",
        ["signal.competition.warn"] = "O'xshash {n} ta bitimda ishtirokchilar soni medianasi: {median} ({level}).",
        ["signal.competition.noCategory"] = "Lot toifasi aniqlanmagani uchun o'xshash bitimlarni tanlab bo'lmadi.",
        ["signal.competition.smallSample"] = "Ishtirokchilar soni ma'lum o'xshash bitimlar kam: {n} ta (kamida {min} ta kerak).",

        // Signal: buyer concentration. Neutral and factual on purpose.
        ["signal.buyer.good"] = "So'nggi {months} oyda bu buyurtmachining {n} ta bitimidan {top} tasi ({share}%) bitta yetkazib beruvchiga to'g'ri kelgan.",
        ["signal.buyer.warn"] = "So'nggi {months} oyda bu buyurtmachining {n} ta bitimidan {top} tasi ({share}%) bitta yetkazib beruvchiga to'g'ri kelgan.",
        ["signal.buyer.smallSample"] = "So'nggi {months} oyda bu buyurtmachining bitimlari kam: {n} ta (kamida {min} ta kerak).",

        // Competition levels.
        ["competition.level.past"] = "past raqobat",
        ["competition.level.orta"] = "o'rta raqobat",
        ["competition.level.yuqori"] = "yuqori raqobat",

        // Evidence labels and values.
        ["evidence.deadline"] = "Tugash vaqti",
        ["evidence.lotPage"] = "Lot sahifasi",
        ["evidence.lotBudget"] = "Lot qiymati",
        ["evidence.maxContractValue"] = "Maksimal shartnoma qiymatingiz",
        ["evidence.lotCategories"] = "Lot toifalari",
        ["evidence.profileCategories"] = "Profilingizdagi toifalar",
        ["evidence.lotRegion"] = "Lot hududi",
        ["evidence.lotDistrict"] = "Tuman",
        ["evidence.profileRegions"] = "Profilingizdagi hududlar",
        ["evidence.period"] = "Davr",
        ["evidence.periodValue"] = "so'nggi {months} oy",
        ["evidence.category"] = "Toifa",
        ["evidence.similarTotal"] = "O'xshash bitimlar",
        ["evidence.withParticipants"] = "Ishtirokchilar soni ma'lum",
        ["evidence.buyerDeals"] = "Hisobga olingan bitimlar",
        ["evidence.topSupplier"] = "Eng ko'p bitim tuzgan yetkazib beruvchi",
        ["evidence.excludedDeals"] = "Yetkazib beruvchisi ko'rsatilmagan bitimlar",
        ["evidence.dealLink"] = "Bitim #{id}",
        ["evidence.tin"] = "STIR {tin}",
        ["evidence.none"] = "yo'q",
        ["evidence.unknown"] = "noma'lum",

        // Checklist: GENERAL, not lot-specific. The deposit item is mandatory (spec 7.8).
        ["checklist.deposit"] = "Zakalat miqdorini lot sahifasida tekshiring.",
        ["checklist.documents"] = "Lot hujjatlari va texnik topshiriqni to'liq o'qib chiqing.",
        ["checklist.qualification"] = "Malaka talablariga javob berishingizni tekshiring.",
        ["checklist.deadline"] = "Ariza topshirish muddatini lot sahifasida tasdiqlang.",
        ["checklist.delivery"] = "Yetkazib berish muddati va shartlarini oldindan baholang.",

        // Procedure types (source type_id).
        ["procedure.type.1"] = "Eng yaxshi takliflarni tanlash",
        ["procedure.type.2"] = "Tender",
        ["procedure.type.unknown"] = "Noma'lum",

        // Lot page facts and fixed messages.
        ["deposit.checkOnLotPage"] = "Lot sahifasida tekshiring",
        ["disclaimer"] = "Bu tavsiya. Yakuniy qaror sizniki.",
        ["currency.uzs"] = "so'm",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Every key, for completeness tests.</summary>
    public static IEnumerable<string> Keys => Texts.Keys;

    /// <summary>Returns the text for <paramref name="key"/>; an unknown key is a programming error.</summary>
    public static string Text(string key) =>
        Texts.TryGetValue(key, out var text)
            ? text
            : throw new KeyNotFoundException($"No Uzbek text for key '{key}'.");

    /// <summary>Returns whether a text exists for <paramref name="key"/>.</summary>
    public static bool Has(string key) => Texts.ContainsKey(key);

    /// <summary>
    /// Fills the template for <paramref name="key"/>. Numbers are formatted the Uzbek way
    /// (<c>1 882 100 000</c>, <c>1,88</c>). A placeholder without a value is a programming error.
    /// </summary>
    public static string Render(string key, IReadOnlyDictionary<string, object> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return Placeholder().Replace(Text(key), match =>
        {
            var name = match.Groups[1].Value;
            return parameters.TryGetValue(name, out var value)
                ? UzFormat.Value(value)
                : throw new KeyNotFoundException($"Text '{key}' needs parameter '{name}'.");
        });
    }

    /// <summary>Renders a template that needs a single parameter.</summary>
    public static string Render(string key, string name, object value) =>
        Render(key, new Dictionary<string, object> { [name] = value });

    /// <summary>The Uzbek label of a category id.</summary>
    public static string CategoryLabel(string categoryId) => Text($"category.{categoryId}");

    /// <summary>The Uzbek name of a region key.</summary>
    public static string RegionName(string regionKey) => Text($"region.{regionKey}");

    /// <summary>The Uzbek name of a procedure type (source <c>type_id</c>).</summary>
    public static string ProcedureType(int? typeId) =>
        typeId is { } id && Has($"procedure.type.{id}")
            ? Text($"procedure.type.{id}")
            : Text("procedure.type.unknown");

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex Placeholder();
}
