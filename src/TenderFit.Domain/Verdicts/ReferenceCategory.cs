namespace TenderFit.Domain.Verdicts;

/// <summary>
/// The category whose past deals measure a lot's competition (spec 7.1): the lot's first
/// category that is also in the profile, else the lot's first category, else none.
/// </summary>
public static class ReferenceCategory
{
    /// <summary>Returns the reference category, or <see langword="null"/> for an unclassified lot.</summary>
    public static string? Select(IReadOnlyList<string> lotCategories, IReadOnlyCollection<string> profileCategories)
    {
        ArgumentNullException.ThrowIfNull(lotCategories);
        ArgumentNullException.ThrowIfNull(profileCategories);
        return lotCategories.FirstOrDefault(profileCategories.Contains) ?? lotCategories.FirstOrDefault();
    }
}
