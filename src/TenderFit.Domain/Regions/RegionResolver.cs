using System.Collections.Frozen;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.Regions;

/// <summary>
/// Derives a region key from the source's region and district texts (spec 5.4).
/// <list type="number">
/// <item>The trimmed region name is matched against Cyrillic, Latin and Russian names.</item>
/// <item>If the region is missing (30% of lots) or is Tashkent city, and the district is one of
/// the 12 Tashkent-city districts, the key is <see cref="RegionCatalog.TashkentCity"/>.</item>
/// <item>Otherwise the region is unknown (<see langword="null"/>); it is never guessed.</item>
/// </list>
/// </summary>
public static class RegionResolver
{
    private static readonly FrozenDictionary<string, string> RegionNames = BuildRegionNames();
    private static readonly FrozenSet<string> TashkentCityDistricts = BuildTashkentCityDistricts();

    // Words that only say "district"; they are removed before a district name is compared.
    private static readonly string[] DistrictWords = ["тумани", "туман", "tumani", "tuman", "район", "р-н", "т."];

    /// <summary>Returns the region key, or <see langword="null"/> when it cannot be derived.</summary>
    public static string? Resolve(string? regionName, string? districtName)
    {
        var region = TextNormalizer.Normalize(regionName);
        if (region.Length > 0)
        {
            // A recognised name gives its key (Tashkent city included, whatever the district);
            // a named but unrecognised region stays unknown.
            return RegionNames.GetValueOrDefault(region);
        }

        // No region at all: a Tashkent-city district gives Tashkent city, anything else is unknown.
        return IsTashkentCityDistrict(districtName) ? RegionCatalog.TashkentCity : null;
    }

    /// <summary>Returns whether the district text names one of the 12 Tashkent-city districts.</summary>
    public static bool IsTashkentCityDistrict(string? districtName) =>
        TashkentCityDistricts.Contains(DistrictBase(districtName));

    private static string DistrictBase(string? districtName)
    {
        var words = TextNormalizer.Normalize(districtName)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Where(word => !DistrictWords.Contains(word));
        return string.Concat(words).Replace("-", string.Empty, StringComparison.Ordinal);
    }

    private static FrozenDictionary<string, string> BuildRegionNames()
    {
        var names = new Dictionary<string, string[]>
        {
            [RegionCatalog.TashkentCity] = ["Тошкент шаҳри", "Тошкент шахри", "Toshkent shahri", "г. Ташкент", "город Ташкент", "Ташкент"],
            ["toshkent-v"] = ["Тошкент вилояти", "Toshkent viloyati", "Ташкентская область"],
            ["andijon"] = ["Андижон вилояти", "Andijon viloyati", "Андижанская область"],
            ["buxoro"] = ["Бухоро вилояти", "Buxoro viloyati", "Бухарская область"],
            ["fargona"] = ["Фарғона вилояти", "Фаргона вилояти", "Farg'ona viloyati", "Fargona viloyati", "Ферганская область"],
            ["jizzax"] = ["Жиззах вилояти", "Jizzax viloyati", "Джизакская область"],
            ["xorazm"] = ["Хоразм вилояти", "Xorazm viloyati", "Хорезмская область"],
            ["namangan"] = ["Наманган вилояти", "Namangan viloyati", "Наманганская область"],
            ["navoiy"] = ["Навоий вилояти", "Navoiy viloyati", "Навоийская область"],
            ["qashqadaryo"] = ["Қашқадарё вилояти", "Кашкадарё вилояти", "Qashqadaryo viloyati", "Кашкадарьинская область"],
            ["qoraqalpogiston"] = ["Қорақалпоғистон Республикаси", "Коракалпогистон Республикаси", "Qoraqalpog'iston Respublikasi", "Республика Каракалпакстан"],
            ["samarqand"] = ["Самарқанд вилояти", "Самарканд вилояти", "Samarqand viloyati", "Самаркандская область"],
            ["sirdaryo"] = ["Сирдарё вилояти", "Sirdaryo viloyati", "Сырдарьинская область"],
            ["surxondaryo"] = ["Сурхондарё вилояти", "Сурхандарё вилояти", "Surxondaryo viloyati", "Сурхандарьинская область"],
        };

        return names
            .SelectMany(entry => entry.Value.Select(name => (Name: TextNormalizer.Normalize(name), Key: entry.Key)))
            .ToFrozenDictionary(pair => pair.Name, pair => pair.Key, StringComparer.Ordinal);
    }

    private static FrozenSet<string> BuildTashkentCityDistricts()
    {
        string[] spellings =
        [
            "Бектемир", "Bektemir", "Бектемирский",
            "Чилонзор", "Chilonzor", "Чиланзарский",
            "Миробод", "Mirobod", "Мирабадский",
            "Мирзо Улуғбек", "Мирзо Улугбек", "Mirzo Ulug'bek", "Mirzo Ulugbek", "Мирзо-Улугбекский",
            "Олмазор", "Olmazor", "Алмазарский",
            "Сергели", "Сирғали", "Сиргали", "Sergeli", "Sirg'ali", "Сергелийский",
            "Шайхонтоҳур", "Шайхонтохур", "Shayxontohur", "Шайхантахурский",
            "Учтепа", "Uchtepa", "Учтепинский",
            "Яккасарой", "Yakkasaroy", "Яккасарайский",
            "Яшнобод", "Yashnobod", "Яшнабадский",
            "Юнусобод", "Yunusobod", "Юнусабадский",
            "Янгиҳаёт", "Янги ҳаёт", "Yangihayot", "Yangi hayot", "Янгихаётский",
        ];

        return spellings.Select(DistrictBase).ToFrozenSet(StringComparer.Ordinal);
    }
}
