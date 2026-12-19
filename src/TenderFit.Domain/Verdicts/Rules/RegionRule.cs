using TenderFit.Domain.Localization;
using TenderFit.Domain.Regions;

namespace TenderFit.Domain.Verdicts.Rules;

/// <summary>
/// GOOD when the lot's region is in the profile, WARN when it is not (a supplier can still
/// deliver elsewhere), UNKNOWN when the lot's region could not be derived.
/// </summary>
internal static class RegionRule
{
    public static Signal Evaluate(Profile profile, LotFacts lot)
    {
        var lotRegion = lot.RegionKey is { } key ? RegionCatalog.NameUz(key) : Uz.Text("evidence.unknown");
        var evidence = new Evidence(
            [
                new EvidenceFact(Uz.Text("evidence.lotRegion"), lotRegion),
                new EvidenceFact(Uz.Text("evidence.profileRegions"), SignalFactory.JoinOrNone(profile.Regions.Select(RegionCatalog.NameUz))),
            ],
            []);

        if (lot.RegionKey is null)
        {
            return SignalFactory.Create(SignalKey.Region, SignalStatus.Unknown, "signal.region.unknown", [], evidence, null);
        }

        var (status, reasonKey) = profile.Regions.Contains(lot.RegionKey)
            ? (SignalStatus.Good, "signal.region.good")
            : (SignalStatus.Warn, "signal.region.warn");

        return SignalFactory.Create(
            SignalKey.Region,
            status,
            reasonKey,
            new() { ["region"] = lotRegion },
            evidence,
            null);
    }
}
