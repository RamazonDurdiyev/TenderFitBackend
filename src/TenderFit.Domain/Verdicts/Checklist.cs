using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts;

/// <summary>
/// The static, ordered checklist shown with every verdict (spec 7.8). Items are general
/// advice, not lot-specific; the deposit item is always first because the deposit amount
/// is not available from the source.
/// </summary>
public static class Checklist
{
    private static readonly string[] Keys =
    [
        "checklist.deposit",
        "checklist.documents",
        "checklist.qualification",
        "checklist.deadline",
        "checklist.delivery",
    ];

    /// <summary>The checklist, in display order.</summary>
    public static IReadOnlyList<ChecklistItem> Items { get; } =
        [.. Keys.Select(key => new ChecklistItem(key, Uz.Text(key), ChecklistScope.General))];
}
