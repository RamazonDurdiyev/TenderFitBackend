using TenderFit.Domain.Deals;
using TenderFit.Domain.Verdicts;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Lots;

public sealed class LotStatisticsServiceTests
{
    private static readonly Profile FurnitureProfile = new(["furniture"], ["samarqand"], 1_000_000_000m);

    [Fact]
    public async Task ForLot_CountsSimilarDealsInsideTheWindowOnly()
    {
        var services = new TestServices();
        var now = Synthetic.FetchedAt;
        services.Database.Deals.AddRange(
        [
            Synthetic.Deal(1, dealAt: now),                                  // inclusive end
            Synthetic.Deal(2, dealAt: now.AddMonths(-24).AddSeconds(1)),     // just inside
            Synthetic.Deal(3, dealAt: now.AddMonths(-24)),                   // exclusive start: out
            Synthetic.Deal(4, dealAt: now.AddSeconds(1)),                    // future: out
            Synthetic.Deal(5, participants: null),                           // counted in total, not in sample
            Synthetic.Deal(6, categories: ["medical"]),                      // other category: out
            Synthetic.Deal(7, outcome: DealOutcome.Rejected, participants: 9), // any outcome counts
        ]);

        var detail = await services.Statistics.ForLotAsync(Synthetic.Tender(), FurnitureProfile, now, CancellationToken.None);

        var similar = detail.Stats.SimilarDeals;
        Assert.Equal("furniture", similar.Category);
        Assert.Equal(4, similar.Total);
        Assert.Equal(3, similar.WithParticipants);
        Assert.Equal(3m, similar.MedianParticipants);
        // Newest first; equal times are ordered by id, descending.
        Assert.Equal([1L, 7L, 5L, 2L], detail.SimilarDeals.Items.Select(deal => deal.Id));
    }

    [Fact]
    public async Task ForLot_ListsAtMostTenRecentDeals_NewestFirst_AndFiveSources()
    {
        var services = new TestServices();
        for (var id = 1; id <= 12; id++)
        {
            services.Database.Deals.Add(Synthetic.Deal(id, dealAt: Synthetic.FetchedAt.AddDays(-id)));
        }

        var detail = await services.Statistics.ForLotAsync(Synthetic.Tender(), FurnitureProfile, Synthetic.FetchedAt, CancellationToken.None);

        Assert.Equal(12, detail.SimilarDeals.Total);
        Assert.Equal(Enumerable.Range(1, 10).Select(id => (long)id), detail.SimilarDeals.Items.Select(deal => deal.Id));
        Assert.Equal(5, detail.Stats.SimilarDeals.Sources.Count);
        Assert.Equal("Bitim #1", detail.Stats.SimilarDeals.Sources[0].LabelUz);
        Assert.Equal("https://etender.uzex.uz/lot/500001", detail.Stats.SimilarDeals.Sources[0].Url);
    }

    [Fact]
    public async Task ForLot_UsesTheProfileCategory_AsReferenceCategory()
    {
        var services = new TestServices();
        services.Database.Deals.Add(Synthetic.Deal(1, categories: ["construction"]));
        var lot = Synthetic.Tender(categories: ["furniture", "construction"]);

        var detail = await services.Statistics.ForLotAsync(lot, new Profile(["construction"], [], 1m), Synthetic.FetchedAt, CancellationToken.None);

        Assert.Equal("construction", detail.Stats.SimilarDeals.Category);
        Assert.Equal(1, detail.Stats.SimilarDeals.Total);
    }

    [Fact]
    public async Task ForLot_HasNoReferenceCategory_ForAnUnclassifiedLot()
    {
        var services = new TestServices();
        var detail = await services.Statistics.ForLotAsync(Synthetic.Tender(categories: []), FurnitureProfile, Synthetic.FetchedAt, CancellationToken.None);

        Assert.Null(detail.Stats.SimilarDeals.Category);
        Assert.Null(detail.SimilarDeals.Category);
        Assert.Equal(0, services.Deals.SimilarQueries);
    }

    [Fact]
    public async Task ForLot_BuyerStats_LeaveOutRejectedDealsAndDealsWithoutSupplier()
    {
        var services = new TestServices();
        var now = Synthetic.FetchedAt;
        services.Database.Deals.AddRange(
        [
            Synthetic.Deal(1, providerTin: "A"),
            Synthetic.Deal(2, providerTin: "A"),
            Synthetic.Deal(3, providerTin: "A", outcome: DealOutcome.Rejected),
            Synthetic.Deal(4, providerTin: "B", outcome: DealOutcome.Unknown),
            Synthetic.Deal(5, providerTin: null, providerName: null),
            Synthetic.Deal(6, providerTin: "A", dealAt: now.AddMonths(-12)),   // window start is exclusive
            Synthetic.Deal(7, providerTin: "A", customerTin: "900000999"),     // another buyer
        ]);

        var buyer = (await services.Statistics.ForLotAsync(Synthetic.Tender(), FurnitureProfile, now, CancellationToken.None)).Stats.Buyer;

        Assert.Equal(3, buyer.DealCount);
        Assert.Equal(1, buyer.ExcludedCount);
        Assert.Equal("A", buyer.TopSupplier?.Tin);
        Assert.Equal(2, buyer.TopSupplier?.DealCount);
        Assert.Equal(2, buyer.Sources.Count);
    }

    [Fact]
    public async Task ForLot_BuyerTopSupplier_TieGoesToSmallestKey()
    {
        var services = new TestServices();
        services.Database.Deals.AddRange([Synthetic.Deal(1, providerTin: "B"), Synthetic.Deal(2, providerTin: "A")]);

        var buyer = (await services.Statistics.ForLotAsync(Synthetic.Tender(), FurnitureProfile, Synthetic.FetchedAt, CancellationToken.None)).Stats.Buyer;

        Assert.Equal("A", buyer.TopSupplier?.Tin);
    }

    [Fact]
    public async Task ForList_QueriesEachReferenceCategoryOnce_AndBuyersInOneQuery()
    {
        var services = new TestServices();
        services.Database.Deals.Add(Synthetic.Deal(1));
        var lots = new[]
        {
            Synthetic.Tender(1, customerTin: "900000001"),
            Synthetic.Tender(2, customerTin: "900000002"),
            Synthetic.Tender(3, categories: ["construction"]),
            Synthetic.Tender(4, categories: []),
        };

        var stats = await services.Statistics.ForListAsync(lots, FurnitureProfile, Synthetic.FetchedAt, CancellationToken.None);

        Assert.Equal(2, services.Deals.SimilarQueries);
        Assert.Equal(1, services.Deals.BuyerQueries);
        Assert.Equal(4, stats.Count);
        Assert.Equal(1, stats[1].SimilarDeals.Total);
        Assert.Null(stats[4].SimilarDeals.Category);
        Assert.Empty(stats[1].SimilarDeals.Sources);
        Assert.Equal(0, stats[2].Buyer.DealCount);
    }
}
