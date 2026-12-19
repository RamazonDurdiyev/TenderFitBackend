using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;

namespace TenderFit.TestSupport;

/// <summary>
/// SYNTHETIC fixtures. Nothing here is real data: titles carry the SYNTHETIC marker and
/// TINs use the 9xx range so they can never be mistaken for real organisations.
/// </summary>
public static class Synthetic
{
    /// <summary>Snapshot fetch time used by every fixture.</summary>
    public static readonly DateTimeOffset FetchedAt = new(2026, 12, 19, 11, 27, 52, 35, TimeSpan.Zero);

    /// <summary>Synthetic snapshot run id.</summary>
    public const string RunId = "SYNTHETIC-2026-12-19T11-27-19-883Z";

    /// <summary>Synthetic source.</summary>
    public const string Source = "https://etender.uzex.uz";

    /// <summary>A synthetic buyer TIN.</summary>
    public const string BuyerTin = "900000001";

    /// <summary>A synthetic tender, open for 2 days and 2 hours after <see cref="FetchedAt"/> by default.</summary>
    public static Tender Tender(
        long id = 529731,
        string? displayNo = null,
        string title = "SYNTHETIC maktab uchun mebel",
        string[]? categories = null,
        string? regionKey = "samarqand",
        decimal estimatedCost = 1_000_000_000m,
        string? currency = "UZS",
        DateTimeOffset? endAt = null,
        string customerTin = BuyerTin,
        int? typeId = 1,
        string? district = "SYNTHETIC tumani")
    {
        var details = new TenderDetails(
            id,
            displayNo ?? $"2611001{id:D7}",
            title,
            "SYNTHETIC buyurtmachi",
            customerTin,
            estimatedCost,
            currency,
            FetchedAt.AddDays(-5),
            endAt ?? FetchedAt.AddDays(2).AddHours(2),
            regionKey,
            regionKey is null ? null : "SYNTHETIC viloyati",
            district,
            typeId,
            categories ?? ["furniture"]);
        return Domain.Entities.Tender.Create(details, snapshotRunId: 1, FetchedAt);
    }

    /// <summary>A synthetic concluded furniture deal made 30 days before <see cref="FetchedAt"/> by default.</summary>
    public static Deal Deal(
        long id,
        string[]? categories = null,
        DateTimeOffset? dealAt = null,
        int? participants = 3,
        string customerTin = BuyerTin,
        string? providerTin = "900000100",
        string? providerName = "SYNTHETIC YETKAZIB BERUVCHI MCHJ",
        DealOutcome outcome = DealOutcome.Concluded,
        long? tradeId = null,
        decimal? startCost = 100_000_000m,
        decimal? dealCost = 95_000_000m)
    {
        var details = new DealDetails(
            id,
            tradeId ?? id + 500_000,
            null,
            $"SYNTHETIC deal {id}",
            "SYNTHETIC buyurtmachi",
            customerTin,
            providerName,
            providerTin,
            startCost,
            dealCost,
            "UZS",
            participants,
            dealAt ?? FetchedAt.AddDays(-30),
            "Баённома шакллантирилган",
            outcome,
            categories ?? ["furniture"]);
        return Domain.Entities.Deal.Create(details, snapshotRunId: 1);
    }
}
