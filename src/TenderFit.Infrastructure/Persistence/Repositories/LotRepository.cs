using Microsoft.EntityFrameworkCore;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.Infrastructure.Persistence.Repositories;

internal sealed class LotRepository(TenderFitDbContext db) : ILotRepository
{
    public async Task<PagedResult<Tender>> ListAsync(LotListCriteria criteria, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        var query = db.Tenders.AsNoTracking();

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

        var total = await query.CountAsync(cancellationToken);

        // Ties are broken by id so pages never overlap or skip rows.
        var ordered = criteria.Sort switch
        {
            LotSort.Budget => query.OrderByDescending(tender => tender.EstimatedCost).ThenBy(tender => tender.Id),
            LotSort.Newest => query.OrderByDescending(tender => tender.StartAt).ThenBy(tender => tender.Id),
            _ => query.OrderBy(tender => tender.EndAt).ThenBy(tender => tender.Id),
        };

        var items = await ordered
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Tender>(items, total);
    }

    public Task<Tender?> FindAsync(LotReference reference, CancellationToken cancellationToken)
    {
        var query = db.Tenders.AsNoTracking();
        return reference.Kind == LotReferenceKind.DisplayNo
            ? query.FirstOrDefaultAsync(tender => tender.DisplayNo == reference.DisplayNo, cancellationToken)
            : query.FirstOrDefaultAsync(tender => tender.Id == reference.Id, cancellationToken);
    }

    public async Task<TenderOverviewData> GetOverviewAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var total = await db.Tenders.CountAsync(cancellationToken);

        // Open lots are few (hundreds to low thousands): their categories are counted in memory.
        var open = await db.Tenders
            .AsNoTracking()
            .Where(tender => tender.EndAt > now)
            .Select(tender => new { tender.Categories, tender.RegionKey })
            .ToListAsync(cancellationToken);

        var byCategory = open
            .SelectMany(tender => tender.Categories)
            .GroupBy(category => category, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);

        return new TenderOverviewData(
            total,
            open.Count,
            open.Count(tender => tender.Categories.Length == 0),
            open.Count(tender => tender.RegionKey is null),
            byCategory);
    }
}
