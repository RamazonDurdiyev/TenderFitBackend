using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Application.Lots.ListLots;

/// <summary>A lot listing request. With a profile, every listed lot gets a verdict.</summary>
public sealed record ListLotsQuery(
    string? Category,
    string? Region,
    LotStatusFilter Status,
    LotSort Sort,
    int Page,
    int PageSize,
    Profile? Profile);

/// <summary>A listed lot and, when a profile was given, its evaluation.</summary>
public sealed record LotListItem(Tender Lot, Evaluation? Evaluation);

/// <summary>One page of lots.</summary>
public sealed record ListLotsResult(IReadOnlyList<LotListItem> Items, int Page, int PageSize, int Total, DataState State);

/// <summary>Lists lots, with verdict badges when a profile is given.</summary>
public sealed class ListLotsUseCase(
    ILotRepository lots,
    LotStatisticsService statistics,
    IDataStateProvider dataState)
{
    /// <summary>Runs the listing.</summary>
    public async Task<ListLotsResult> ExecuteAsync(ListLotsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var state = await dataState.GetAsync(cancellationToken);

        var criteria = new LotListCriteria(
            query.Category, query.Region, query.Status, query.Sort, query.Page, query.PageSize, state.Now);
        var page = await lots.ListAsync(criteria, cancellationToken);

        if (query.Profile is not { } profile || page.Items.Count == 0)
        {
            return new ListLotsResult(
                [.. page.Items.Select(lot => new LotListItem(lot, null))], query.Page, query.PageSize, page.Total, state);
        }

        var statsByLot = await statistics.ForListAsync(page.Items, profile, state.Now, cancellationToken);
        var items = page.Items
            .Select(lot => new LotListItem(
                lot,
                VerdictEngine.Evaluate(profile, LotFactsMapper.From(lot), statsByLot[lot.Id], state.Now)))
            .ToArray();

        return new ListLotsResult(items, query.Page, query.PageSize, page.Total, state);
    }
}
