using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Classification;
using TenderFit.Domain.Common;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Application.Stats;

/// <summary>Open lots of one category.</summary>
public sealed record TenderCategoryCount(string Category, int Open);

/// <summary>Similar-deal statistics of one category.</summary>
public sealed record DealCategoryStats(string Category, int InWindow, decimal? MedianParticipants);

/// <summary>Tender counts; everything but <see cref="Total"/> is about open lots.</summary>
public sealed record TenderOverview(int Total, int Open, int Unclassified, IReadOnlyList<TenderCategoryCount> ByCategory, int RegionUnknown);

/// <summary>Deal counts, per category within the competition window.</summary>
public sealed record DealOverview(int Total, int WindowMonths, IReadOnlyList<DealCategoryStats> ByCategory);

/// <summary>The data overview, for the header and for data-quality checks.</summary>
public sealed record OverviewResult(TenderOverview Tenders, DealOverview Deals, DataState State);

/// <summary>Summarises the imported data. Every configured category is listed, zero counts included.</summary>
public sealed class GetOverviewUseCase(
    ILotRepository lots,
    IDealRepository deals,
    IDataStateProvider dataState)
{
    /// <summary>Builds the overview.</summary>
    public async Task<OverviewResult> ExecuteAsync(CancellationToken cancellationToken)
    {
        var state = await dataState.GetAsync(cancellationToken);
        var tenderData = await lots.GetOverviewAsync(state.Now, cancellationToken);
        var window = TimeWindow.MonthsBefore(state.Now, Thresholds.Competition.WindowMonths);
        var dealData = await deals.GetOverviewAsync(window, cancellationToken);

        var tenders = new TenderOverview(
            tenderData.Total,
            tenderData.Open,
            tenderData.OpenUnclassified,
            [.. CategoryCatalog.All.Select(category =>
                new TenderCategoryCount(category.Id, tenderData.OpenByCategory.GetValueOrDefault(category.Id)))],
            tenderData.OpenRegionUnknown);

        var dealCategories = CategoryCatalog.All.Select(category =>
        {
            var inCategory = dealData.InWindow.Where(deal => deal.Categories.Contains(category.Id)).ToArray();
            int[] participants = [.. inCategory.Select(deal => deal.ParticipantsCount).OfType<int>()];
            return new DealCategoryStats(category.Id, inCategory.Length, Statistics.Median(participants));
        });

        return new OverviewResult(
            tenders,
            new DealOverview(dealData.Total, Thresholds.Competition.WindowMonths, [.. dealCategories]),
            state);
    }
}
