using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.TestSupport;

/// <summary>In-memory <see cref="ISnapshotRunRepository"/>.</summary>
public sealed class InMemorySnapshotRunRepository(InMemoryDatabase db) : ISnapshotRunRepository
{
    /// <inheritdoc />
    public Task<SnapshotInfo?> GetLatestAsync(CancellationToken cancellationToken)
    {
        db.EnsureUp();
        return Task.FromResult(db.Snapshots.OrderByDescending(run => run.FetchedAt).FirstOrDefault());
    }
}

/// <summary>In-memory <see cref="IDatabaseHealth"/>.</summary>
public sealed class InMemoryDatabaseHealth(InMemoryDatabase db) : IDatabaseHealth
{
    /// <inheritdoc />
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Task.FromResult(db.IsUp);
}

/// <summary>In-memory <see cref="ILotRepository"/> with the same semantics as the PostgreSQL one.</summary>
public sealed class InMemoryLotRepository(InMemoryDatabase db) : ILotRepository
{
    /// <inheritdoc />
    public Task<PagedResult<Tender>> ListAsync(LotListCriteria criteria, CancellationToken cancellationToken)
    {
        db.EnsureUp();
        IEnumerable<Tender> query = db.Tenders;
        if (criteria.Category is { } category)
        {
            query = query.Where(tender => tender.Categories.Contains(category));
        }

        if (criteria.Region is { } region)
        {
            query = query.Where(tender => tender.RegionKey == region);
        }

        if (criteria.Status == LotStatusFilter.Open)
        {
            query = query.Where(tender => tender.EndAt > criteria.Now);
        }

        if (criteria.ClosingBefore is { } closingBefore)
        {
            query = query.Where(tender => tender.EndAt <= closingBefore);
        }

        var matching = query.ToList();
        var ordered = criteria.Sort switch
        {
            LotSort.Budget => matching.OrderByDescending(tender => tender.EstimatedCost).ThenBy(tender => tender.Id),
            LotSort.Newest => matching.OrderByDescending(tender => tender.StartAt).ThenBy(tender => tender.Id),
            _ => matching.OrderBy(tender => tender.EndAt).ThenBy(tender => tender.Id),
        };

        var page = ordered.Skip((criteria.Page - 1) * criteria.PageSize).Take(criteria.PageSize).ToList();
        return Task.FromResult(new PagedResult<Tender>(page, matching.Count));
    }

    /// <inheritdoc />
    public Task<Tender?> FindAsync(LotReference reference, CancellationToken cancellationToken)
    {
        db.EnsureUp();
        return Task.FromResult(reference.Kind == LotReferenceKind.DisplayNo
            ? db.Tenders.FirstOrDefault(tender => tender.DisplayNo == reference.DisplayNo)
            : db.Tenders.FirstOrDefault(tender => tender.Id == reference.Id));
    }

    /// <inheritdoc />
    public Task<TenderOverviewData> GetOverviewAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        db.EnsureUp();
        var open = db.Tenders.Where(tender => tender.EndAt > now).ToList();
        return Task.FromResult(new TenderOverviewData(
            db.Tenders.Count,
            open.Count,
            open.Count(tender => tender.Categories.Length == 0),
            open.Count(tender => tender.RegionKey is null),
            open.SelectMany(tender => tender.Categories)
                .GroupBy(category => category)
                .ToDictionary(group => group.Key, group => group.Count())));
    }
}

/// <summary>In-memory <see cref="IDealRepository"/> with the same semantics as the PostgreSQL one.</summary>
public sealed class InMemoryDealRepository(InMemoryDatabase db) : IDealRepository
{
    /// <summary>How many similar-deal queries ran (to check per-request caching).</summary>
    public int SimilarQueries { get; private set; }

    /// <summary>How many grouped buyer queries ran.</summary>
    public int BuyerQueries { get; private set; }

    /// <inheritdoc />
    public Task<SimilarDealsSample> GetSimilarAsync(string category, TimeWindow window, int recentLimit, CancellationToken cancellationToken)
    {
        db.EnsureUp();
        SimilarQueries++;
        var similar = InWindow(window).Where(deal => deal.Categories.Contains(category)).ToList();
        return Task.FromResult(new SimilarDealsSample(
            similar.Count,
            [.. similar.Select(deal => deal.ParticipantsCount).OfType<int>()],
            [.. Newest(similar).Take(recentLimit).Select(ToSummary)]));
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<BuyerSupplierCount>> GetBuyerSupplierCountsAsync(
        IReadOnlyCollection<string> customerTins,
        TimeWindow window,
        CancellationToken cancellationToken)
    {
        db.EnsureUp();
        BuyerQueries++;
        IReadOnlyList<BuyerSupplierCount> rows =
        [
            .. InWindow(window)
                .Where(deal => customerTins.Contains(deal.CustomerTin) && deal.Outcome != DealOutcome.Rejected)
                .GroupBy(deal => (deal.CustomerTin, deal.SupplierKey))
                .Select(group => new BuyerSupplierCount(
                    group.Key.CustomerTin,
                    group.Key.SupplierKey,
                    group.Max(deal => deal.ProviderName),
                    group.Max(deal => deal.ProviderTin),
                    group.Count())),
        ];
        return Task.FromResult(rows);
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<DealSummary>> GetBuyerSupplierDealsAsync(
        string customerTin,
        string supplierKey,
        TimeWindow window,
        int limit,
        CancellationToken cancellationToken)
    {
        db.EnsureUp();
        IReadOnlyList<DealSummary> deals =
        [
            .. Newest(InWindow(window).Where(deal =>
                    deal.CustomerTin == customerTin && deal.SupplierKey == supplierKey && deal.Outcome != DealOutcome.Rejected))
                .Take(limit)
                .Select(ToSummary),
        ];
        return Task.FromResult(deals);
    }

    /// <inheritdoc />
    public Task<DealOverviewData> GetOverviewAsync(TimeWindow window, CancellationToken cancellationToken)
    {
        db.EnsureUp();
        return Task.FromResult(new DealOverviewData(
            db.Deals.Count,
            [.. InWindow(window).Select(deal => new DealCategorySample(deal.Categories, deal.ParticipantsCount))]));
    }

    private IEnumerable<Deal> InWindow(TimeWindow window) =>
        db.Deals.Where(deal => deal.DealAt > window.From && deal.DealAt <= window.To);

    private static IEnumerable<Deal> Newest(IEnumerable<Deal> deals) =>
        deals.OrderByDescending(deal => deal.DealAt).ThenByDescending(deal => deal.Id);

    private static DealSummary ToSummary(Deal deal) => new(
        deal.Id,
        deal.TradeId,
        deal.Title,
        deal.CustomerName,
        deal.ProviderName,
        deal.StartCost,
        deal.DealCost,
        deal.Currency,
        deal.ParticipantsCount,
        deal.DealAt);
}
