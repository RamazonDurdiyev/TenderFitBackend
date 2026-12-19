using TenderFit.Domain.Classification;
using TenderFit.Domain.Regions;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Api.Validation;

/// <summary>Field names to report issues under; the body and the query string name the fields differently.</summary>
internal sealed record ProfileFieldNames(string Categories, string Regions, string MaxContractValue)
{
    public static ProfileFieldNames Body { get; } = new("categories", "regions", "maxContractValue");

    public static ProfileFieldNames Query { get; } = new("profileCategories", "profileRegions", "maxContractValue");
}

/// <summary>
/// Profile rules (spec 8.6): 1–10 known category ids and 0–14 known region keys, neither
/// with duplicates; a finite <c>maxContractValue</c> above 0 and at most 1e13.
/// </summary>
internal static class ProfileRules
{
    public const int MinCategories = 1;
    public const int MaxCategories = 10;
    public const decimal MaxContractValueLimit = 10_000_000_000_000m;

    public static readonly int MaxRegions = RegionCatalog.Keys.Count;

    /// <summary>Returns the profile, or adds issues and returns <see langword="null"/>.</summary>
    public static Profile? Validate(
        IReadOnlyList<string>? categories,
        IReadOnlyList<string>? regions,
        decimal? maxContractValue,
        ProfileFieldNames names,
        List<ValidationIssue> issues)
    {
        var before = issues.Count;

        ValidateList(categories, names.Categories, MinCategories, MaxCategories, CategoryCatalog.IsKnown, "category id", issues);
        ValidateList(regions, names.Regions, 0, MaxRegions, RegionCatalog.IsKnown, "region key", issues);

        switch (maxContractValue)
        {
            case null:
                issues.Add(new(names.MaxContractValue, IssueCodes.InvalidType, $"{names.MaxContractValue} is required"));
                break;
            case <= 0:
                issues.Add(new(names.MaxContractValue, IssueCodes.TooSmall, $"{names.MaxContractValue} must be > 0"));
                break;
            case > MaxContractValueLimit:
                issues.Add(new(names.MaxContractValue, IssueCodes.TooBig, $"{names.MaxContractValue} must be <= {MaxContractValueLimit:0}"));
                break;
        }

        if (issues.Count > before || categories is null || regions is null || maxContractValue is not { } value)
        {
            return null;
        }

        return new Profile(categories, regions, value);
    }

    private static void ValidateList(
        IReadOnlyList<string>? values,
        string path,
        int min,
        int max,
        Func<string?, bool> isKnown,
        string what,
        List<ValidationIssue> issues)
    {
        if (values is null)
        {
            issues.Add(new(path, IssueCodes.InvalidType, $"{path} is required"));
            return;
        }

        if (values.Count < min)
        {
            issues.Add(new(path, IssueCodes.TooSmall, $"{path} must contain at least {min} item(s)"));
        }

        if (values.Count > max)
        {
            issues.Add(new(path, IssueCodes.TooBig, $"{path} must contain at most {max} items"));
        }

        var seen = new HashSet<string>(StringComparer.Ordinal);
        for (var index = 0; index < values.Count; index++)
        {
            var value = values[index];
            var itemPath = $"{path}.{index}";
            if (!isKnown(value))
            {
                issues.Add(new(itemPath, IssueCodes.InvalidValue, $"{path} contains an unknown {what}: '{value}'"));
            }
            else if (!seen.Add(value))
            {
                issues.Add(new(itemPath, IssueCodes.NotUnique, $"{path} contains '{value}' more than once"));
            }
        }
    }
}
