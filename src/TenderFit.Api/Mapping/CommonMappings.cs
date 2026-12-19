using TenderFit.Api.Contracts;
using TenderFit.Application.Common;
using TenderFit.Domain.Classification;
using TenderFit.Domain.Entities;
using TenderFit.Domain.Regions;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Api.Mapping;

/// <summary>Maps shared shapes. The only place wire spellings of domain enums are chosen.</summary>
internal static class CommonMappings
{
    public static MetaDto ToMeta(this DataState state) => new(state.DataAsOf, state.Now);

    public static CategoryRefDto ToCategoryRef(string categoryId) => new(categoryId, CategoryCatalog.LabelUz(categoryId));

    public static RegionRefDto ToRegionRef(string regionKey) => new(regionKey, RegionCatalog.NameUz(regionKey));

    public static LotSummaryDto ToSummary(this Tender lot, DateTimeOffset now) => new(
        lot.Id,
        lot.DisplayNo,
        lot.Title,
        new CustomerDto(lot.CustomerName, lot.CustomerTin),
        new MoneyDto(lot.EstimatedCost, lot.Currency),
        lot.RegionKey is { } region ? ToRegionRef(region) : null,
        lot.DistrictRaw,
        [.. lot.Categories.Select(ToCategoryRef)],
        lot.StartAt,
        lot.EndAt,
        ToTimeLeft(lot.EndAt, now),
        lot.SourceUrl);

    /// <summary>Floored days and hours left; zero once closed.</summary>
    public static TimeLeftDto ToTimeLeft(DateTimeOffset endAt, DateTimeOffset now)
    {
        var remaining = endAt - now;
        return remaining > TimeSpan.Zero
            ? new TimeLeftDto(true, (int)remaining.TotalDays, remaining.Hours)
            : new TimeLeftDto(false, 0, 0);
    }

    public static VerdictSummaryDto ToSummary(this Evaluation evaluation)
    {
        var counts = evaluation.Counts;
        return new VerdictSummaryDto(
            evaluation.Verdict.ToDto(),
            new SignalCountsDto(counts.Good, counts.Warn, counts.Block, counts.Unknown));
    }

    public static VerdictDto ToDto(this Verdict verdict) => verdict switch
    {
        Verdict.Kir => VerdictDto.Kir,
        Verdict.EhtiyotBol => VerdictDto.EhtiyotBol,
        Verdict.Kirma => VerdictDto.Kirma,
        _ => throw new ArgumentOutOfRangeException(nameof(verdict), verdict, null),
    };
}
