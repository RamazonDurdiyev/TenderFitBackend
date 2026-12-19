using TenderFit.Api.Contracts;
using TenderFit.Application.Health;
using TenderFit.Application.Stats;
using TenderFit.Domain.Classification;
using TenderFit.Domain.Currencies;
using TenderFit.Domain.Regions;

namespace TenderFit.Api.Mapping;

internal static class StatsMappings
{
    public static StatsOverviewResponse ToResponse(this OverviewResult result) => new(
        new SnapshotDto(result.State.RunId, result.State.DataAsOf, result.State.Source),
        new TenderStatsDto(
            result.Tenders.Total,
            result.Tenders.Open,
            result.Tenders.Unclassified,
            [.. result.Tenders.ByCategory.Select(item =>
                new TenderCategoryStatDto(CommonMappings.ToCategoryRef(item.Category), item.Open))],
            result.Tenders.RegionUnknown),
        new DealStatsDto(
            result.Deals.Total,
            [.. result.Deals.ByCategory.Select(item =>
                new DealCategoryStatDto(CommonMappings.ToCategoryRef(item.Category), item.InWindow, item.MedianParticipants))]),
        result.State.ToMeta());

    public static HealthResponse ToResponse(this HealthReport report) => new(
        report.IsHealthy ? "ok" : "error",
        report.DatabaseUp ? "ok" : "down",
        report.SnapshotRunId);

    public static ReferenceResponse Reference { get; } = new(
        [.. CategoryCatalog.All.Select(category => CommonMappings.ToCategoryRef(category.Id))],
        [.. RegionCatalog.Keys.Select(CommonMappings.ToRegionRef)],
        new ReferenceDefaultsDto(CategoryCatalog.DefaultCategoryId, CurrencyNormalizer.Uzs));
}
