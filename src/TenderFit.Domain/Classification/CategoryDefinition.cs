namespace TenderFit.Domain.Classification;

/// <summary>
/// One category of the title dictionary. Terms are written naturally (any case, any
/// apostrophe, <c>ё</c> or <c>е</c>): the classifier normalises them the same way as titles.
/// </summary>
/// <param name="Id">Stable id used in the API and the profile.</param>
/// <param name="Strong">Unambiguous stems, matched at word starts. They ignore exclusions.</param>
/// <param name="Weak">Ambiguous stems, matched at word starts, dropped when an exclusion matches.</param>
/// <param name="Exclusions">Substrings that veto a weak match (canteens, electrical cabinets, ...).</param>
/// <param name="ExclusionPatterns">Regular expressions that veto a weak match, for forms a substring cannot express.</param>
public sealed record CategoryDefinition(
    string Id,
    IReadOnlyList<string> Strong,
    IReadOnlyList<string> Weak,
    IReadOnlyList<string> Exclusions,
    IReadOnlyList<string> ExclusionPatterns);
