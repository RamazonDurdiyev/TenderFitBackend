using TenderFit.Application.Common;
using TenderFit.Domain.Common;

namespace TenderFit.Application.Abstractions;

/// <summary>A past deal as shown in lists and evidence.</summary>
public sealed record DealSummary(
    long Id,
    long? TradeId,
    string Title,
    string CustomerName,
    string? ProviderName,
    decimal? StartCost,
    decimal? DealCost,
    string? Currency,
    int? ParticipantsCount,
    DateTimeOffset DealAt)
{
    /// <summary>The public page of the deal's lot, when the trade id is known.</summary>
    public string? SourceUrl => TradeId is { } tradeId ? SourceUrls.Lot(tradeId) : null;
}

/// <summary>Deals of one category inside a window.</summary>
/// <param name="Total">Every deal in the window, whatever its participant count or outcome.</param>
/// <param name="ParticipantCounts">Participant counts of the deals that have one.</param>
/// <param name="Recent">The most recent deals, newest first (as many as asked for).</param>
public sealed record SimilarDealsSample(int Total, IReadOnlyList<int> ParticipantCounts, IReadOnlyList<DealSummary> Recent);

/// <summary>How many non-rejected deals a buyer made with one supplier inside a window.</summary>
/// <param name="CustomerTin">The buyer.</param>
/// <param name="SupplierKey">The supplier; <see langword="null"/> groups the deals with neither TIN nor name.</param>
/// <param name="SupplierName">A name the supplier used.</param>
/// <param name="SupplierTin">The supplier's TIN, when known.</param>
/// <param name="DealCount">Number of deals.</param>
public sealed record BuyerSupplierCount(
    string CustomerTin,
    string? SupplierKey,
    string? SupplierName,
    string? SupplierTin,
    int DealCount);

/// <summary>The categories and participant count of one deal, for overview aggregation.</summary>
public sealed record DealCategorySample(IReadOnlyList<string> Categories, int? ParticipantsCount);

/// <summary>Deal data for the statistics overview.</summary>
/// <param name="Total">All imported deals.</param>
/// <param name="InWindow">Deals inside the overview window.</param>
public sealed record DealOverviewData(int Total, IReadOnlyList<DealCategorySample> InWindow);

/// <summary>Reads completed deals.</summary>
public interface IDealRepository
{
    /// <summary>Deals with <paramref name="category"/> made inside <paramref name="window"/>, any outcome.</summary>
    Task<SimilarDealsSample> GetSimilarAsync(string category, TimeWindow window, int recentLimit, CancellationToken cancellationToken);

    /// <summary>
    /// Non-rejected deals of each buyer inside <paramref name="window"/>, grouped by supplier:
    /// one grouped query for every buyer at once.
    /// </summary>
    Task<IReadOnlyList<BuyerSupplierCount>> GetBuyerSupplierCountsAsync(
        IReadOnlyCollection<string> customerTins,
        TimeWindow window,
        CancellationToken cancellationToken);

    /// <summary>The most recent non-rejected deals between a buyer and a supplier, newest first.</summary>
    Task<IReadOnlyList<DealSummary>> GetBuyerSupplierDealsAsync(
        string customerTin,
        string supplierKey,
        TimeWindow window,
        int limit,
        CancellationToken cancellationToken);

    /// <summary>Data for the statistics overview.</summary>
    Task<DealOverviewData> GetOverviewAsync(TimeWindow window, CancellationToken cancellationToken);
}
