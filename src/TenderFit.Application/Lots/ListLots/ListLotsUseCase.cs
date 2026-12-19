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
    Profile? Profile,
    int? ClosingInDays = null,
    Verdict? Verdict = null);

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
            query.Category, query.Region, query.Status, query.Sort, query.Page, query.PageSize, state.Now,
            query.ClosingInDays is { } days ? state.Now.AddDays(days) : null);

        if (query.Sort == LotSort.Match || query.Verdict is not null)
        {
            return await ByVerdictAsync(query, criteria, state, cancellationToken);
        }

        var page = await lots.ListAsync(criteria, cancellationToken);
        var items = query.Profile is { } profile
            ? await EvaluateAsync(page.Items, profile, state.Now, cancellationToken)
            : [.. page.Items.Select(lot => new LotListItem(lot, null))];

        return new ListLotsResult(items, query.Page, query.PageSize, page.Total, state);
    }

    /// <summary>
    /// Verdicts are computed, not stored: to filter or order by them, every matching lot is
    /// evaluated first and the page is cut afterwards. Open lots are few (hundreds to low thousands).
    /// </summary>
    private async Task<ListLotsResult> ByVerdictAsync(
        ListLotsQuery query,
        LotListCriteria criteria,
        DataState state,
        CancellationToken cancellationToken)
    {
        var profile = query.Profile
            ?? throw new ArgumentException("Matching and verdict filtering need a profile.", nameof(query));

        var all = await lots.ListAsync(criteria with { Page = 1, PageSize = int.MaxValue }, cancellationToken);
        IEnumerable<LotListItem> matching = await EvaluateAsync(all.Items, profile, state.Now, cancellationToken);

        if (query.Verdict is { } verdict)
        {
            matching = matching.Where(item => item.Evaluation?.Verdict == verdict);
        }

        if (query.Sort == LotSort.Match)
        {
            // Stable sort: equal matches keep the repository's deadline order.
            matching = matching
                .OrderBy(item => Rank(item.Evaluation!.Verdict)) // Not null: every item was evaluated above.
                .ThenByDescending(item => item.Evaluation!.Signals.Count(signal => signal.Status == SignalStatus.Good));
        }

        var ordered = matching.ToArray();
        var skip = (int)Math.Min((long)(query.Page - 1) * query.PageSize, ordered.Length);
        return new ListLotsResult(
            [.. ordered.Skip(skip).Take(query.PageSize)], query.Page, query.PageSize, ordered.Length, state);
    }

    private async Task<IReadOnlyList<LotListItem>> EvaluateAsync(
        IReadOnlyList<Tender> page,
        Profile profile,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        if (page.Count == 0)
        {
            return [];
        }

        var statsByLot = await statistics.ForListAsync(page, profile, now, cancellationToken);
        return
        [
            .. page.Select(lot => new LotListItem(
                lot,
                VerdictEngine.Evaluate(profile, LotFactsMapper.From(lot), statsByLot[lot.Id], now))),
        ];
    }

    private static int Rank(Verdict verdict) => verdict switch
    {
        Verdict.Kir => 0,
        Verdict.EhtiyotBol => 1,
        _ => 2,
    };
}
