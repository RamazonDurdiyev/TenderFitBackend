using System.Globalization;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.Localization;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Application.Lots;

/// <summary>Similar deals of a single evaluated lot, for the verdict screen.</summary>
/// <param name="Category">Reference category; <see langword="null"/> for an unclassified lot.</param>
/// <param name="WindowMonths">Look-back window.</param>
/// <param name="Total">Similar deals in the window.</param>
/// <param name="Items">Up to 10 most recent, newest first.</param>
public sealed record SimilarDealsDetail(string? Category, int WindowMonths, int Total, IReadOnlyList<DealSummary> Items);

/// <summary>Engine input for one lot plus the deals shown beside its verdict.</summary>
public sealed record LotStatisticsDetail(LotStats Stats, SimilarDealsDetail SimilarDeals);

/// <summary>
/// Builds the verdict engine's <see cref="LotStats"/> from past deals. For a page of lots,
/// category statistics are computed once per distinct reference category and buyer
/// statistics in one grouped query, so the cost does not grow per lot.
/// </summary>
public sealed class LotStatisticsService(IDealRepository deals)
{
    /// <summary>Most recent similar deals listed beside a verdict.</summary>
    public const int SimilarDealsListed = 10;

    /// <summary>Source links attached to a data claim.</summary>
    public const int SourcesPerClaim = 5;

    private static readonly SimilarDealsStats NoReferenceCategory =
        new(null, Thresholds.Competition.WindowMonths, 0, 0, null, []);

    /// <summary>Statistics for every lot of a listing, keyed by lot id. Evidence links are left out.</summary>
    public async Task<IReadOnlyDictionary<long, LotStats>> ForListAsync(
        IReadOnlyList<Tender> lots,
        Profile profile,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lots);
        ArgumentNullException.ThrowIfNull(profile);

        var referenceCategories = lots.ToDictionary(
            lot => lot.Id,
            lot => ReferenceCategory.Select(lot.Categories, profile.Categories));

        var similarWindow = TimeWindow.MonthsBefore(now, Thresholds.Competition.WindowMonths);
        var similarByCategory = new Dictionary<string, SimilarDealsStats>(StringComparer.Ordinal);

        // Sequential on purpose: the repositories share one unit of work, which is not thread-safe.
        foreach (var category in referenceCategories.Values.OfType<string>().Distinct(StringComparer.Ordinal))
        {
            var sample = await deals.GetSimilarAsync(category, similarWindow, recentLimit: 0, cancellationToken);
            similarByCategory[category] = ToSimilarStats(category, sample, sources: []);
        }

        var buyerWindow = TimeWindow.MonthsBefore(now, Thresholds.BuyerConcentration.WindowMonths);
        var customerTins = lots.Select(lot => lot.CustomerTin).Distinct(StringComparer.Ordinal).ToArray();
        var buyerCounts = await deals.GetBuyerSupplierCountsAsync(customerTins, buyerWindow, cancellationToken);
        var buyerStats = buyerCounts
            .GroupBy(row => row.CustomerTin, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => ToBuyerStats(group, sources: []), StringComparer.Ordinal);

        return lots.ToDictionary(
            lot => lot.Id,
            lot => new LotStats(
                referenceCategories[lot.Id] is { } category ? similarByCategory[category] : NoReferenceCategory,
                buyerStats.GetValueOrDefault(lot.CustomerTin) ?? ToBuyerStats([], sources: [])));
    }

    /// <summary>Statistics for one lot, with evidence links and the similar deals to list.</summary>
    public async Task<LotStatisticsDetail> ForLotAsync(
        Tender lot,
        Profile profile,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lot);
        ArgumentNullException.ThrowIfNull(profile);

        var similarStats = NoReferenceCategory;
        var similarDetail = new SimilarDealsDetail(null, Thresholds.Competition.WindowMonths, 0, []);
        if (ReferenceCategory.Select(lot.Categories, profile.Categories) is { } category)
        {
            var window = TimeWindow.MonthsBefore(now, Thresholds.Competition.WindowMonths);
            var sample = await deals.GetSimilarAsync(category, window, SimilarDealsListed, cancellationToken);
            similarStats = ToSimilarStats(category, sample, ToSources(sample.Recent));
            similarDetail = new SimilarDealsDetail(category, Thresholds.Competition.WindowMonths, sample.Total, sample.Recent);
        }

        var buyerWindow = TimeWindow.MonthsBefore(now, Thresholds.BuyerConcentration.WindowMonths);
        var buyerCounts = await deals.GetBuyerSupplierCountsAsync([lot.CustomerTin], buyerWindow, cancellationToken);
        IReadOnlyList<SourceLink> buyerSources = [];
        if (TopSupplierRow(buyerCounts) is { SupplierKey: { } supplierKey })
        {
            var supplierDeals = await deals.GetBuyerSupplierDealsAsync(
                lot.CustomerTin, supplierKey, buyerWindow, SourcesPerClaim, cancellationToken);
            buyerSources = ToSources(supplierDeals);
        }

        return new LotStatisticsDetail(
            new LotStats(similarStats, ToBuyerStats(buyerCounts, buyerSources)),
            similarDetail);
    }

    private static SimilarDealsStats ToSimilarStats(string category, SimilarDealsSample sample, IReadOnlyList<SourceLink> sources) => new(
        category,
        Thresholds.Competition.WindowMonths,
        sample.Total,
        sample.ParticipantCounts.Count,
        Statistics.Median([.. sample.ParticipantCounts]),
        sources);

    private static BuyerStats ToBuyerStats(IEnumerable<BuyerSupplierCount> rows, IReadOnlyList<SourceLink> sources)
    {
        var all = rows.ToArray();
        var counted = all.Where(row => row.SupplierKey is not null).ToArray();
        var top = TopSupplierRow(counted);

        return new BuyerStats(
            Thresholds.BuyerConcentration.WindowMonths,
            DealCount: counted.Sum(row => row.DealCount),
            ExcludedCount: all.Where(row => row.SupplierKey is null).Sum(row => row.DealCount),
            TopSupplier: top is null
                ? null
                : new TopSupplier(top.SupplierName ?? top.SupplierTin ?? top.SupplierKey ?? string.Empty, top.SupplierTin, top.DealCount),
            sources);
    }

    /// <summary>The supplier with the most deals; ties go to the smallest key, so the choice is deterministic.</summary>
    private static BuyerSupplierCount? TopSupplierRow(IEnumerable<BuyerSupplierCount> rows) => rows
        .Where(row => row.SupplierKey is not null)
        .OrderByDescending(row => row.DealCount)
        .ThenBy(row => row.SupplierKey, StringComparer.Ordinal)
        .FirstOrDefault();

    private static IReadOnlyList<SourceLink> ToSources(IEnumerable<DealSummary> recentDeals) =>
    [
        .. recentDeals
            .Where(deal => deal.SourceUrl is not null)
            .Take(SourcesPerClaim)
            .Select(deal => new SourceLink(
                Uz.Render("evidence.dealLink", "id", deal.Id.ToString(CultureInfo.InvariantCulture)),
                deal.SourceUrl!)), // Not null: filtered by the Where above.
    ];
}
