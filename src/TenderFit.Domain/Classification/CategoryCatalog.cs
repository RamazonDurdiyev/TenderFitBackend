using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Classification;

/// <summary>
/// The category set and its keyword dictionary (Uzbek Latin, Uzbek Cyrillic, Russian).
/// The source has no category field, so this dictionary is the only classification signal.
/// The set is configuration: the code is category-agnostic.
/// </summary>
public static class CategoryCatalog
{
    /// <summary>
    /// Default category of the UI (spec section 13: the demo category is still an open
    /// decision; furniture is the current default).
    /// </summary>
    public const string DefaultCategoryId = "furniture";

    /// <summary>Every category, in display order.</summary>
    public static IReadOnlyList<CategoryDefinition> All { get; } =
    [
        new(
            Id: "furniture",
            Strong: ["mebel", "мебел", "мебл"],
            Weak:
            [
                // Uzbek Latin
                "stol", "stul", "shkaf", "kreslo", "divan", "parta", "javon", "karavot", "krovat", "tumba",
                "stellaj", "stelaj", "o'rindiq", "garderob", "taburet", "skameyka",
                // Uzbek Cyrillic
                "жавон", "каравот", "ўриндиқ", "уриндик",
                // Russian
                "стол", "стул", "шкаф", "кресл", "диван", "парта", "парты", "кроват", "тумб", "стеллаж",
                "гардероб", "табурет", "скамь", "скамей", "банкетк",
            ],
            Exclusions:
            [
                // canteens, cutlery, carpentry services
                "столов", "stolov", "столяр", "oshxona xizmat",
                // poles ("столб", "stolba") are not tables
                "столб", "stolb",
                // electrical, server and lab cabinets; appliances
                "электр", "elektr", "щит", "коммутац", "серверн", "server", "телекоммуникац", "сушильн",
                "холодильн", "вытяжн", "boshqaruv shkaf", "шкаф управлен", "шкафа управлен",
                "кучланиш", "kuchlanish", "напряжен",
                // medical tables and chairs, sport
                "операцион", "стоматолог", "stomatolog", "гинеколог", "коляск", "tennis", "теннис",
                // Phase 1 false positives: positioning cushion ("кресло-ёстиғи"), battery rack ("AKBni stellaji")
                "ёстиғ", "ёстиқ", "yostiq", "подушк", "akb", "акб", "akkumulyator", "аккумулятор",
            ],
            ExclusionPatterns:
            [
                // Phase 1 false positive: switchgear cabinets ("шкафлар ... 0,4кВ"). A voltage or power
                // rating (kV, kVA, kW, kvar) right after a number; "кв.м" (square metres) is not one.
                @"\d\s*(?:кв|kv)(?:а|a|т|t|ар|ar)?(?![\p{L}.])",
            ]),

        new(
            Id: "computers",
            Strong: ["kompyuter", "компьютер", "компютер", "ноутбук", "noutbuk", "оргтехник", "printer", "принтер", "моноблок", "monoblok"],
            Weak: ["монитор", "monitor", "сервер"],
            Exclusions: ["мониторинг", "monitoring"],
            ExclusionPatterns: []),

        new(
            Id: "stationery",
            Strong: ["kanselyar", "kantselyar", "канцеляр", "канцтовар"],
            Weak: ["qog'oz", "qogoz", "бумаг", "қоғоз"],
            Exclusions: [],
            ExclusionPatterns: []),

        new(
            Id: "construction",
            Strong: ["ta'mir", "tamir", "таъмир", "ремонт", "qurilish", "қурилиш", "строител", "реконструкц", "rekonstruk"],
            Weak: [],
            Exclusions: [],
            ExclusionPatterns: []),

        new(
            Id: "food",
            Strong: ["oziq-ovqat", "озиқ-овқат", "продукты питания", "продуктов питания", "ovqatlanish", "овқатланиш", "питани"],
            Weak: ["go'sht", "мясо", "гўшт", "non ", "хлеб", "сут ", "сутли", "молок", "молочн"],
            Exclusions: [],
            ExclusionPatterns: []),

        new(
            Id: "medical",
            Strong: ["tibbiy", "тиббий", "медицин", "лекарств", "препарат", "dori-darmon", "дори-дармон"],
            Weak: ["dori", "дори", "реагент", "reagent"],
            Exclusions: [],
            ExclusionPatterns: []),
    ];

    private static readonly HashSet<string> Ids = All.Select(category => category.Id).ToHashSet(StringComparer.Ordinal);

    /// <summary>Returns whether <paramref name="categoryId"/> is a configured category.</summary>
    public static bool IsKnown(string? categoryId) => categoryId is not null && Ids.Contains(categoryId);

    /// <summary>The Uzbek label of a category.</summary>
    public static string LabelUz(string categoryId) => Uz.CategoryLabel(categoryId);
}
