using TenderFit.Domain.Classification;
using TenderFit.Domain.Localization;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// GOOD when the lot shares a category with the profile; BLOCK when the lot is classified
/// but shares none; UNKNOWN when the title could not be classified.
/// </summary>
internal static class CategoryRule
{
    public static Signal Evaluate(Profile profile, LotFacts lot)
    {
        var evidence = new Evidence(
            [
                new EvidenceFact(Uz.Text("evidence.lotCategories"), SignalFactory.JoinOrNone(lot.Categories.Select(CategoryCatalog.LabelUz))),
                new EvidenceFact(Uz.Text("evidence.profileCategories"), SignalFactory.JoinOrNone(profile.Categories.Select(CategoryCatalog.LabelUz))),
            ],
            []);

        if (lot.Categories.Count == 0)
        {
            return SignalFactory.Create(SignalKey.Category, SignalStatus.Unknown, "signal.category.unknown", [], evidence, null);
        }

        var shared = lot.Categories.FirstOrDefault(profile.Categories.Contains);
        return shared is not null
            ? SignalFactory.Create(
                SignalKey.Category,
                SignalStatus.Good,
                "signal.category.good",
                new() { ["category"] = CategoryCatalog.LabelUz(shared) },
                evidence,
                null)
            : SignalFactory.Create(
                SignalKey.Category,
                SignalStatus.Block,
                "signal.category.block",
                new() { ["category"] = CategoryCatalog.LabelUz(lot.Categories[0]) },
                evidence,
                null);
    }
}
