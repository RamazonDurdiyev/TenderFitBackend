using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.LotReferences;
using TenderFit.Infrastructure.Persistence.Repositories;
using TenderFit.TestSupport;

namespace TenderFit.Infrastructure.Tests.Persistence;

/// <summary>
/// Every repository query translates to SQL on the Npgsql provider, and the filters that
/// carry the spec's rules (windows, rejected deals, open lots, page order) reach the server.
/// No database needed; <see cref="PostgresIntegrationTests"/> runs them for real.
/// </summary>
public sealed class QueryTranslationTests
{
    private static readonly TimeWindow Window = TimeWindow.MonthsBefore(Synthetic.FetchedAt, 24);

    [Fact]
    public async Task ListLots_FiltersOpenCategoryRegion_AndPagesInStableOrder()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            var criteria = new LotListCriteria("furniture", "samarqand", LotStatusFilter.Open, LotSort.Budget, 2, 20, Synthetic.FetchedAt);
            var page = await new LotRepository(db).ListAsync(criteria, CancellationToken.None);

            Assert.Empty(page.Items);
            Assert.Equal(2, capture.Commands.Count);
            var list = capture.Commands[1];
            Assert.Contains("t.categories @> ARRAY[@category]", list, StringComparison.Ordinal);
            Assert.Contains("t.region_key = ", list, StringComparison.Ordinal);
            Assert.Contains("t.end_at > ", list, StringComparison.Ordinal);
            Assert.Contains("ORDER BY t.estimated_cost DESC, t.id", list, StringComparison.Ordinal);
            Assert.Contains("LIMIT", list, StringComparison.Ordinal);
            Assert.Contains("OFFSET", list, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task FindLot_ByDisplayNoAndById()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            var repository = new LotRepository(db);
            LotReference.TryParse("26110012529731", out var displayNo);
            await repository.FindAsync(displayNo, CancellationToken.None);
            await repository.FindAsync(LotReference.ForId(529731), CancellationToken.None);

            Assert.Contains("t.display_no = ", capture.Commands[0], StringComparison.Ordinal);
            Assert.Contains("t.id = ", capture.Commands[1], StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task TenderOverview_Translates()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            var overview = await new LotRepository(db).GetOverviewAsync(Synthetic.FetchedAt, CancellationToken.None);
            Assert.Equal(0, overview.Total);
            Assert.Equal(2, capture.Commands.Count);
        }
    }

    [Fact]
    public async Task SimilarDeals_UseTheWindowAndCategory_NewestFirst()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            var sample = await new DealRepository(db).GetSimilarAsync("furniture", Window, 10, CancellationToken.None);

            Assert.Equal(0, sample.Total);
            Assert.All(capture.Commands, sql =>
            {
                Assert.Contains("d.deal_at > ", sql, StringComparison.Ordinal);
                Assert.Contains("d.deal_at <= ", sql, StringComparison.Ordinal);
                Assert.Contains("d.categories @> ARRAY[@category]", sql, StringComparison.Ordinal);
            });
            Assert.Contains("ORDER BY d.deal_at DESC, d.id DESC", capture.Commands[1], StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task BuyerSupplierCounts_GroupOnTheServer_AndLeaveOutRejected()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            await new DealRepository(db).GetBuyerSupplierCountsAsync(["900000001", "900000002"], Window, CancellationToken.None);

            var sql = Assert.Single(capture.Commands);
            Assert.Contains("GROUP BY d.customer_tin, d.supplier_key", sql, StringComparison.Ordinal);
            Assert.Contains("d.outcome <> 'REJECTED'", sql, StringComparison.Ordinal);
            Assert.Contains("d.customer_tin = ANY (", sql, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task BuyerSupplierCounts_SkipTheDatabase_ForNoBuyers()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            Assert.Empty(await new DealRepository(db).GetBuyerSupplierCountsAsync([], Window, CancellationToken.None));
            Assert.Empty(capture.Commands);
        }
    }

    [Fact]
    public async Task BuyerSupplierDeals_AndDealOverview_Translate()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            var repository = new DealRepository(db);
            await repository.GetBuyerSupplierDealsAsync("900000001", "900000100", Window, 5, CancellationToken.None);
            await repository.GetOverviewAsync(Window, CancellationToken.None);

            Assert.Contains("d.supplier_key = ", capture.Commands[0], StringComparison.Ordinal);
            Assert.Contains("d.outcome <> 'REJECTED'", capture.Commands[0], StringComparison.Ordinal);
            Assert.Equal(3, capture.Commands.Count);
        }
    }

    [Fact]
    public async Task LatestSnapshot_IsTheMostRecentlyFetched()
    {
        var (db, capture) = SqlCapture.CreateContext();
        await using (db)
        {
            Assert.Null(await new SnapshotRunRepository(db).GetLatestAsync(CancellationToken.None));
            Assert.Contains("ORDER BY s.fetched_at DESC", Assert.Single(capture.Commands), StringComparison.Ordinal);
        }
    }
}
