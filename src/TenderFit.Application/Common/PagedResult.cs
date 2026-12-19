namespace TenderFit.Application.Common;

/// <summary>One page of results and the total across all pages.</summary>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total);
