using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.InMemory;

internal sealed class InMemoryDealRepository(InMemoryDataStore store) : IDealRepository
{
    public async Task<SimilarDealsSample> GetSimilarAsync(
        string category,
        TimeWindow window,
        int recentLimit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        var similar = (await InWindowAsync(window, cancellationToken))
            .Where(deal => deal.Categories.Contains(category))
            .ToList();

        IReadOnlyList<DealSummary> recent = recentLimit > 0
            ? [.. Newest(similar).Take(recentLimit).Select(ToSummary)]
            : [];

        return new SimilarDealsSample(
            similar.Count,
            [.. similar.Select(deal => deal.ParticipantsCount).OfType<int>()],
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

        var tins = customerTins.ToHashSet(StringComparer.Ordinal);
        return
        [
            .. (await InWindowAsync(window, cancellationToken))
                .Where(deal => tins.Contains(deal.CustomerTin) && deal.Outcome != DealOutcome.Rejected)
                .GroupBy(deal => (deal.CustomerTin, deal.SupplierKey))
                .Select(group => new BuyerSupplierCount(
                    group.Key.CustomerTin,
                    group.Key.SupplierKey,
                    group.Max(deal => deal.ProviderName),
                    group.Max(deal => deal.ProviderTin),
                    group.Count())),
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
        var deals = (await InWindowAsync(window, cancellationToken)).Where(deal =>
            deal.CustomerTin == customerTin
            && deal.SupplierKey == supplierKey
            && deal.Outcome != DealOutcome.Rejected);
        return [.. Newest(deals).Take(limit).Select(ToSummary)];
    }

    public async Task<DealOverviewData> GetOverviewAsync(TimeWindow window, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(window);
        var all = (await store.GetAsync(cancellationToken)).Deals;
        return new DealOverviewData(
            all.Count,
            [.. all.Where(deal => window.Contains(deal.DealAt)).Select(deal => new DealCategorySample(deal.Categories, deal.ParticipantsCount))]);
    }

    private async Task<IEnumerable<Deal>> InWindowAsync(TimeWindow window, CancellationToken cancellationToken) =>
        (await store.GetAsync(cancellationToken)).Deals.Where(deal => window.Contains(deal.DealAt));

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
