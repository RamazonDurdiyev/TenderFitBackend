namespace TenderFit.Api.Contracts;

/// <summary>The imported snapshot.</summary>
public sealed record SnapshotDto(string RunId, DateTimeOffset FetchedAt, string Source);

/// <summary>Open lots of one category.</summary>
public sealed record TenderCategoryStatDto(CategoryRefDto Category, int Open);

/// <summary>Tender counts. All but <see cref="Total"/> are about open lots.</summary>
public sealed record TenderStatsDto(int Total, int Open, int Unclassified, IReadOnlyList<TenderCategoryStatDto> ByCategory, int RegionUnknown);

/// <summary>Deals of one category in the last 24 months.</summary>
public sealed record DealCategoryStatDto(CategoryRefDto Category, int Last24Months, decimal? MedianParticipants);

/// <summary>Deal counts.</summary>
public sealed record DealStatsDto(int Total, IReadOnlyList<DealCategoryStatDto> ByCategory);

/// <summary><c>GET /api/stats/overview</c>.</summary>
public sealed record StatsOverviewResponse(SnapshotDto Snapshot, TenderStatsDto Tenders, DealStatsDto Deals, MetaDto Meta);

/// <summary><c>GET /api/health</c>: <c>ok</c>/<c>error</c>, <c>ok</c>/<c>down</c>, and the latest snapshot.</summary>
public sealed record HealthResponse(string Status, string Db, string? Snapshot);
