using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.Infrastructure.InMemory;

internal sealed class InMemoryLotRepository(InMemoryDataStore store) : ILotRepository
{
    public async Task<PagedResult<Tender>> ListAsync(LotListCriteria criteria, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var query = (await store.GetAsync(cancellationToken)).Tenders.AsEnumerable();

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

        var items = ordered.Skip((criteria.Page - 1) * criteria.PageSize).Take(criteria.PageSize).ToList();
        return new PagedResult<Tender>(items, matching.Count);
    }

    public async Task<Tender?> FindAsync(LotReference reference, CancellationToken cancellationToken)
    {
        var tenders = (await store.GetAsync(cancellationToken)).Tenders;
        return reference.Kind == LotReferenceKind.DisplayNo
            ? tenders.FirstOrDefault(tender => tender.DisplayNo == reference.DisplayNo)
            : tenders.FirstOrDefault(tender => tender.Id == reference.Id);
    }

    public async Task<TenderOverviewData> GetOverviewAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var tenders = (await store.GetAsync(cancellationToken)).Tenders;
        var open = tenders.Where(tender => tender.EndAt > now).ToList();
        var byCategory = open
            .SelectMany(tender => tender.Categories)
            .GroupBy(category => category, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        return new TenderOverviewData(
            tenders.Count,
            open.Count,
            open.Count(tender => tender.Categories.Length == 0),
            open.Count(tender => tender.RegionKey is null),
            byCategory);
    }
}
