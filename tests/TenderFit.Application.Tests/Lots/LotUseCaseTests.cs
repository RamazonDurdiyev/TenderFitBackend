using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Domain.LotReferences;
using TenderFit.Domain.Verdicts;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Lots;

public sealed class LotUseCaseTests
{
    private static readonly Profile FurnitureProfile = new(["furniture"], ["samarqand"], 1_000_000_000m);

    private static ListLotsQuery Query(Profile? profile = null, LotStatusFilter status = LotStatusFilter.Open, LotSort sort = LotSort.EndAt, int page = 1, int pageSize = 20) =>
        new(null, null, status, sort, page, pageSize, profile);

    [Fact]
    public async Task ListLots_ReturnsNoVerdicts_WithoutProfile()
    {
        var services = new TestServices();
        services.Database.Tenders.Add(Synthetic.Tender());

        var result = await services.ListLots.ExecuteAsync(Query(), CancellationToken.None);

        Assert.Null(Assert.Single(result.Items).Evaluation);
        Assert.Equal(0, services.Deals.BuyerQueries);
    }

    [Fact]
    public async Task ListLots_EvaluatesEveryLot_WithProfile()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange([Synthetic.Tender(1), Synthetic.Tender(2, categories: ["medical"])]);

        var result = await services.ListLots.ExecuteAsync(Query(FurnitureProfile), CancellationToken.None);

        Assert.All(result.Items, item => Assert.NotNull(item.Evaluation));
        Assert.Equal(Verdict.Kirma, result.Items.Single(item => item.Lot.Id == 2).Evaluation?.Verdict);
    }

    [Fact]
    public async Task ListLots_ShowsOnlyOpenLots_ByDefault_AgainstTheSnapshotClock()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange(
        [
            Synthetic.Tender(1, endAt: Synthetic.FetchedAt),               // closes exactly now: not open
            Synthetic.Tender(2, endAt: Synthetic.FetchedAt.AddSeconds(1)),
        ]);

        var open = await services.ListLots.ExecuteAsync(Query(), CancellationToken.None);
        var all = await services.ListLots.ExecuteAsync(Query(status: LotStatusFilter.All), CancellationToken.None);

        Assert.Equal([2L], open.Items.Select(item => item.Lot.Id));
        Assert.Equal(2, all.Total);
    }

    [Fact]
    public async Task ListLots_PagesWithStableOrder()
    {
        var services = new TestServices();
        for (var id = 1; id <= 5; id++)
        {
            services.Database.Tenders.Add(Synthetic.Tender(id, estimatedCost: 100m * (id % 3)));
        }

        var page2 = await services.ListLots.ExecuteAsync(Query(sort: LotSort.Budget, page: 2, pageSize: 2), CancellationToken.None);

        Assert.Equal(5, page2.Total);
        // Budgets 100,200,0,100,200 for ids 1..5 → order 2,5 | 1,4 | 3 (ties by id): page 2 is 1,4.
        Assert.Equal([1L, 4L], page2.Items.Select(item => item.Lot.Id));
    }

    [Fact]
    public async Task ListLots_FiltersByClosingDays_IncludingTheBoundary()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange(
        [
            Synthetic.Tender(1, endAt: Synthetic.FetchedAt.AddDays(3)),
            Synthetic.Tender(2, endAt: Synthetic.FetchedAt.AddDays(3).AddSeconds(1)),
        ]);

        var result = await services.ListLots.ExecuteAsync(Query() with { ClosingInDays = 3 }, CancellationToken.None);

        Assert.Equal([1L], result.Items.Select(item => item.Lot.Id));
        Assert.Equal(1, result.Total);
    }

    [Fact]
    public async Task ListLots_OrdersByMatch_BeforePaging()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange(
        [
            Synthetic.Tender(1, categories: ["medical"], endAt: Synthetic.FetchedAt.AddDays(5)),
            Synthetic.Tender(2, endAt: Synthetic.FetchedAt.AddDays(6)),
        ]);

        var first = await services.ListLots.ExecuteAsync(
            Query(FurnitureProfile, sort: LotSort.Match, pageSize: 1), CancellationToken.None);

        Assert.Equal(2, first.Total);
        Assert.Equal(2L, Assert.Single(first.Items).Lot.Id);
    }

    [Fact]
    public async Task ListLots_FiltersByVerdict_AndCountsOnlyMatches()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange([Synthetic.Tender(1), Synthetic.Tender(2, categories: ["medical"])]);

        var result = await services.ListLots.ExecuteAsync(
            Query(FurnitureProfile) with { Verdict = Verdict.Kirma }, CancellationToken.None);

        Assert.Equal(1, result.Total);
        Assert.Equal(2L, Assert.Single(result.Items).Lot.Id);
    }

    [Fact]
    public async Task ListLots_Throws_WhenNothingImported() =>
        await Assert.ThrowsAsync<NoDataException>(() =>
            new TestServices(new InMemoryDatabase()).ListLots.ExecuteAsync(Query(), CancellationToken.None));

    [Fact]
    public async Task GetLot_FindsByIdAndByDisplayNo()
    {
        var services = new TestServices();
        services.Database.Tenders.Add(Synthetic.Tender(529731, displayNo: "26110012529731"));

        var byId = await services.GetLot.ExecuteAsync(LotReference.ForId(529731), CancellationToken.None);
        LotReference.TryParse("26110012529731", out var displayNo);
        var byDisplayNo = await services.GetLot.ExecuteAsync(displayNo, CancellationToken.None);

        Assert.Same(byId.Lot, byDisplayNo.Lot);
    }

    [Fact]
    public async Task GetLot_Throws_WhenMissing() =>
        await Assert.ThrowsAsync<LotNotFoundException>(() =>
            new TestServices().GetLot.ExecuteAsync(LotReference.ForId(1), CancellationToken.None));

    [Fact]
    public async Task EvaluateLot_ReturnsVerdictAndSimilarDeals()
    {
        var services = new TestServices();
        services.Database.Tenders.Add(Synthetic.Tender(529731));
        for (var id = 1; id <= 12; id++)
        {
            services.Database.Deals.Add(Synthetic.Deal(id, participants: 2));
        }

        var result = await services.EvaluateLot.ExecuteAsync(LotReference.ForId(529731), FurnitureProfile, CancellationToken.None);

        Assert.Equal(6, result.Evaluation.Signals.Count);
        Assert.Equal(CompetitionLevel.Past, result.Evaluation.CompetitionLevel);
        Assert.Equal(12, result.SimilarDeals.Total);
        Assert.Equal(10, result.SimilarDeals.Items.Count);
        Assert.Equal(Synthetic.FetchedAt, result.State.Now);
    }

    [Fact]
    public async Task EvaluateLot_Throws_WhenMissing() =>
        await Assert.ThrowsAsync<LotNotFoundException>(() =>
            new TestServices().EvaluateLot.ExecuteAsync(LotReference.ForId(1), FurnitureProfile, CancellationToken.None));
}
