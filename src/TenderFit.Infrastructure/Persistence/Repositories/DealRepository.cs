using Microsoft.EntityFrameworkCore;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence.Repositories;

internal sealed class DealRepository(TenderFitDbContext db) : IDealRepository
{
    public async Task<SimilarDealsSample> GetSimilarAsync(
        string category,
        TimeWindow window,
        int recentLimit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        var similar = InWindow(window).Where(deal => deal.Categories.Contains(category));

        var participantCounts = await similar
            .Select(deal => deal.ParticipantsCount)
            .ToListAsync(cancellationToken);

        IReadOnlyList<DealSummary> recent = recentLimit > 0
            ? await ToSummaries(Newest(similar).Take(recentLimit)).ToListAsync(cancellationToken)
            : [];

        return new SimilarDealsSample(
            participantCounts.Count,
            [.. participantCounts.OfType<int>()],
            recent);
    }

    public async Task<IReadOnlyList<BuyerSupplierCount>> GetBuyerSupplierCountsAsync(
        IReadOnlyCollection<string> customerTins,
        TimeWindow window,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(customerTins);
        ArgumentNullException.ThrowIfNull(window);
        if (customerTins.Count == 0)
        {
            return [];
        }

        var tins = customerTins.ToArray();
        var rows = await InWindow(window)
            .Where(deal => tins.Contains(deal.CustomerTin) && deal.Outcome != DealOutcome.Rejected)
            .GroupBy(deal => new { deal.CustomerTin, deal.SupplierKey })
            .Select(group => new
            {
                group.Key.CustomerTin,
                group.Key.SupplierKey,
                SupplierName = group.Max(deal => deal.ProviderName),
                SupplierTin = group.Max(deal => deal.ProviderTin),
                DealCount = group.Count(),
            })
            .ToListAsync(cancellationToken);

        return
        [
            .. rows.Select(row => new BuyerSupplierCount(
                row.CustomerTin, row.SupplierKey, row.SupplierName, row.SupplierTin, row.DealCount)),
        ];
    }

    public async Task<IReadOnlyList<DealSummary>> GetBuyerSupplierDealsAsync(
        string customerTin,
        string supplierKey,
        TimeWindow window,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        var deals = InWindow(window).Where(deal =>
            deal.CustomerTin == customerTin
            && deal.SupplierKey == supplierKey
            && deal.Outcome != DealOutcome.Rejected);

        return await ToSummaries(Newest(deals).Take(limit)).ToListAsync(cancellationToken);
    }

    public async Task<DealOverviewData> GetOverviewAsync(TimeWindow window, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        var total = await db.Deals.CountAsync(cancellationToken);
        var inWindow = await InWindow(window)
            .Select(deal => new { deal.Categories, deal.ParticipantsCount })
            .ToListAsync(cancellationToken);

        return new DealOverviewData(
            total,
            [.. inWindow.Select(deal => new DealCategorySample(deal.Categories, deal.ParticipantsCount))]);
    }

    /// <summary>Deals inside <c>(From, To]</c>.</summary>
    private IQueryable<Deal> InWindow(TimeWindow window) =>
        db.Deals.AsNoTracking().Where(deal => deal.DealAt > window.From && deal.DealAt <= window.To);

    private static IQueryable<Deal> Newest(IQueryable<Deal> deals) =>
        deals.OrderByDescending(deal => deal.DealAt).ThenByDescending(deal => deal.Id);

    private static IQueryable<DealSummary> ToSummaries(IQueryable<Deal> deals) =>
        deals.Select(deal => new DealSummary(
            deal.Id,
            deal.TradeId,
            deal.Title,
            deal.CustomerName,
            deal.ProviderName,
            deal.StartCost,
            deal.DealCost,
            deal.Currency,
            deal.ParticipantsCount,
            deal.DealAt));
}
