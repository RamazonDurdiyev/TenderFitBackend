using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.Application.Abstractions;

/// <summary>Which lots to list.</summary>
public enum LotStatusFilter
{
    /// <summary>Lots whose deadline is after "now".</summary>
    Open,

    /// <summary>Every imported lot.</summary>
    All,
}

/// <summary>How to order listed lots. Ties are broken by id, so paging is stable.</summary>
public enum LotSort
{
    /// <summary>Deadline, soonest first.</summary>
    EndAt,

    /// <summary>Budget, largest first.</summary>
    Budget,

    /// <summary>Publication start, latest first.</summary>
    Newest,

    /// <summary>
    /// Best fit for a profile: verdict, then number of good signals, then deadline. Needs verdicts,
    /// so the use case orders these; repositories return them by deadline.
    /// </summary>
    Match,
}

/// <summary>Filter, order and page of a lot listing.</summary>
/// <param name="Category">Only lots with this category.</param>
/// <param name="Region">Only lots in this region.</param>
/// <param name="Status">Open lots only, or all.</param>
/// <param name="Sort">Ordering.</param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Lots per page.</param>
/// <param name="Now">The instant that decides "open".</param>
/// <param name="ClosingBefore">Only lots whose deadline is at or before this instant.</param>
public sealed record LotListCriteria(
    string? Category,
    string? Region,
    LotStatusFilter Status,
    LotSort Sort,
    int Page,
    int PageSize,
    DateTimeOffset Now,
    DateTimeOffset? ClosingBefore = null);

/// <summary>Tender counts for the overview. Everything but <see cref="Total"/> counts open lots.</summary>
/// <param name="Total">All imported lots.</param>
/// <param name="Open">Lots whose deadline is after "now".</param>
/// <param name="OpenUnclassified">Open lots without a category.</param>
/// <param name="OpenRegionUnknown">Open lots without a derived region.</param>
/// <param name="OpenByCategory">Open lots per category id.</param>
public sealed record TenderOverviewData(
    int Total,
    int Open,
    int OpenUnclassified,
    int OpenRegionUnknown,
    IReadOnlyDictionary<string, int> OpenByCategory);

/// <summary>Reads tenders (lots).</summary>
public interface ILotRepository
{
    /// <summary>One page of lots matching <paramref name="criteria"/>, and the total that match.</summary>
    Task<PagedResult<Tender>> ListAsync(LotListCriteria criteria, CancellationToken cancellationToken);

    /// <summary>The lot with this id or display number, or <see langword="null"/>.</summary>
    Task<Tender?> FindAsync(LotReference reference, CancellationToken cancellationToken);

    /// <summary>Counts for the statistics overview.</summary>
    Task<TenderOverviewData> GetOverviewAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
