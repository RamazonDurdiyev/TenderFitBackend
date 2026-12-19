using System.Globalization;
using Microsoft.Extensions.Primitives;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Domain.Classification;
using TenderFit.Domain.Regions;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Api.Validation;

/// <summary>
/// Parses and validates the <c>GET /api/lots</c> query string (spec 8.4). Every problem is
/// collected and reported at once. An empty value (<c>?category=</c>) counts as absent for
/// filters; the three profile parameters are all-or-nothing, and <c>profileRegions</c> may be empty.
/// </summary>
internal static class LotListQueryParser
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxClosingInDays = 90;

    private const string ProfileCategories = "profileCategories";
    private const string ProfileRegions = "profileRegions";
    private const string MaxContractValue = "maxContractValue";

    /// <summary>Returns the query or throws <see cref="RequestValidationException"/>.</summary>
    public static ListLotsQuery Parse(IEnumerable<KeyValuePair<string, StringValues>> queryString)
    {
        var query = queryString.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        List<ValidationIssue> issues = [];

        var category = Single(query, "category", issues);
        if (category is not null && !CategoryCatalog.IsKnown(category))
        {
            issues.Add(new("category", IssueCodes.InvalidValue, $"category '{category}' is not a known category id"));
        }

        var region = Single(query, "region", issues);
        if (region is not null && !RegionCatalog.IsKnown(region))
        {
            issues.Add(new("region", IssueCodes.InvalidValue, $"region '{region}' is not a known region key"));
        }

        var status = Single(query, "status", issues) switch
        {
            null or "open" => LotStatusFilter.Open,
            "all" => LotStatusFilter.All,
            var other => Invalid(LotStatusFilter.Open, "status", $"status must be 'open' or 'all', not '{other}'", issues),
        };

        var sort = Single(query, "sort", issues) switch
        {
            null or "endAt" => LotSort.EndAt,
            "budget" => LotSort.Budget,
            "newest" => LotSort.Newest,
            "match" => LotSort.Match,
            var other => Invalid(LotSort.EndAt, "sort", $"sort must be 'endAt', 'budget', 'newest' or 'match', not '{other}'", issues),
        };

        var page = Integer(query, "page", DefaultPage, min: 1, max: int.MaxValue, issues);
        var pageSize = Integer(query, "pageSize", DefaultPageSize, min: 1, max: MaxPageSize, issues);
        var profile = ParseProfile(query, issues);
        var closingInDays = Integer(query, "closingInDays", 0, min: 1, max: MaxClosingInDays, issues);

        var verdict = Single(query, "verdict", issues) switch
        {
            null => (Verdict?)null,
            "KIR" => Verdict.Kir,
            "EHTIYOT_BOL" => Verdict.EhtiyotBol,
            "KIRMA" => Verdict.Kirma,
            var other => Invalid((Verdict?)null, "verdict", $"verdict must be 'KIR', 'EHTIYOT_BOL' or 'KIRMA', not '{other}'", issues),
        };

        if ((sort == LotSort.Match || verdict is not null) && !query.ContainsKey(ProfileCategories))
        {
            issues.Add(new("profile", IssueCodes.Custom, "sort=match and verdict need the three profile parameters"));
        }

        if (issues.Count > 0)
        {
            throw new RequestValidationException(issues);
        }

        return new ListLotsQuery(
            category, region, status, sort, page, pageSize, profile, closingInDays == 0 ? null : closingInDays, verdict);
    }

    private static Profile? ParseProfile(Dictionary<string, StringValues> query, List<ValidationIssue> issues)
    {
        string[] names = [ProfileCategories, ProfileRegions, MaxContractValue];
        var present = names.Where(query.ContainsKey).ToArray();
        if (present.Length == 0)
        {
            return null;
        }

        if (present.Length < names.Length)
        {
            var missing = string.Join(", ", names.Except(present));
            issues.Add(new("profile", IssueCodes.Custom,
                $"{ProfileCategories}, {ProfileRegions} and {MaxContractValue} must be sent together; missing: {missing}"));
            return null;
        }

        var before = issues.Count;
        var categories = CommaSeparated(query, ProfileCategories, issues);
        var regions = CommaSeparated(query, ProfileRegions, issues);
        var maxContractValue = DecimalValue(query, MaxContractValue, issues);
        if (issues.Count > before)
        {
            return null;
        }

        return ProfileRules.Validate(categories, regions, maxContractValue, ProfileFieldNames.Query, issues);
    }

    /// <summary>The single value of a parameter; null when absent or empty. Repeating a parameter is an error.</summary>
    private static string? Single(Dictionary<string, StringValues> query, string name, List<ValidationIssue> issues)
    {
        if (!query.TryGetValue(name, out var values))
        {
            return null;
        }

        if (values.Count > 1)
        {
            issues.Add(new(name, IssueCodes.InvalidType, $"{name} must be given once"));
            return null;
        }

        var value = values.ToString().Trim();
        return value.Length == 0 ? null : value;
    }

    private static int Integer(
        Dictionary<string, StringValues> query,
        string name,
        int fallback,
        int min,
        int max,
        List<ValidationIssue> issues)
    {
        if (Single(query, name, issues) is not { } text)
        {
            return fallback;
        }

        if (!int.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value))
        {
            issues.Add(new(name, IssueCodes.InvalidType, $"{name} must be an integer"));
            return fallback;
        }

        if (value < min)
        {
            issues.Add(new(name, IssueCodes.TooSmall, $"{name} must be >= {min}"));
        }
        else if (value > max)
        {
            issues.Add(new(name, IssueCodes.TooBig, $"{name} must be <= {max}"));
        }

        return value;
    }

    private static string[] CommaSeparated(Dictionary<string, StringValues> query, string name, List<ValidationIssue> issues)
    {
        if (query[name].Count > 1)
        {
            issues.Add(new(name, IssueCodes.InvalidType, $"{name} must be given once, as a comma-separated list"));
            return [];
        }

        return query[name].ToString().Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private static decimal? DecimalValue(Dictionary<string, StringValues> query, string name, List<ValidationIssue> issues)
    {
        if (Single(query, name, issues) is not { } text)
        {
            issues.Add(new(name, IssueCodes.InvalidType, $"{name} is required"));
            return null;
        }

        if (decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return value;
        }

        // Finite but beyond decimal's range (e.g. 1e30) is still a number: report it as too big.
        var isHugeNumber = double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var asDouble)
            && double.IsFinite(asDouble);
        issues.Add(isHugeNumber
            ? new(name, asDouble > 0 ? IssueCodes.TooBig : IssueCodes.TooSmall, $"{name} is out of range")
            : new(name, IssueCodes.InvalidType, $"{name} must be a number"));
        return null;
    }

    private static T Invalid<T>(T fallback, string name, string message, List<ValidationIssue> issues)
    {
        issues.Add(new(name, IssueCodes.InvalidValue, message));
        return fallback;
    }
}
