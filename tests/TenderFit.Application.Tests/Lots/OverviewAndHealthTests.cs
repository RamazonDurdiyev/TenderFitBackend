using TenderFit.TestSupport;

namespace TenderFit.Application.Tests.Lots;

public sealed class OverviewAndHealthTests
{
    [Fact]
    public async Task Overview_CountsOpenLotsAndCategoryDeals()
    {
        var services = new TestServices();
        services.Database.Tenders.AddRange(
        [
            Synthetic.Tender(1),
            Synthetic.Tender(2, categories: [], regionKey: null),
            Synthetic.Tender(3, endAt: Synthetic.FetchedAt.AddDays(-1)), // closed
        ]);
        services.Database.Deals.AddRange(
        [
            Synthetic.Deal(1, participants: 2),
            Synthetic.Deal(2, participants: 4),
            Synthetic.Deal(3, participants: null),
            Synthetic.Deal(4, dealAt: Synthetic.FetchedAt.AddMonths(-25)), // outside 24 months
        ]);

        var overview = await services.Overview.ExecuteAsync(CancellationToken.None);

        Assert.Equal(3, overview.Tenders.Total);
        Assert.Equal(2, overview.Tenders.Open);
        Assert.Equal(1, overview.Tenders.Unclassified);
        Assert.Equal(1, overview.Tenders.RegionUnknown);
        Assert.Equal(1, overview.Tenders.ByCategory.Single(item => item.Category == "furniture").Open);
        Assert.Equal(0, overview.Tenders.ByCategory.Single(item => item.Category == "medical").Open);

        var furnitureDeals = overview.Deals.ByCategory.Single(item => item.Category == "furniture");
        Assert.Equal(4, overview.Deals.Total);
        Assert.Equal(3, furnitureDeals.InWindow);
        Assert.Equal(3m, furnitureDeals.MedianParticipants);
        Assert.Null(overview.Deals.ByCategory.Single(item => item.Category == "medical").MedianParticipants);
    }

    [Fact]
    public async Task Health_IsHealthy_WithDatabaseAndSnapshot()
    {
        var report = await new TestServices().Health.ExecuteAsync(CancellationToken.None);
        Assert.True(report.IsHealthy);
        Assert.Equal(Synthetic.RunId, report.SnapshotRunId);
    }

    [Fact]
    public async Task Health_IsUnhealthy_WithoutSnapshot()
    {
        var report = await new TestServices(new InMemoryDatabase()).Health.ExecuteAsync(CancellationToken.None);
        Assert.True(report.DatabaseUp);
        Assert.False(report.IsHealthy);
    }

    [Fact]
    public async Task Health_IsUnhealthy_WhenDatabaseDown()
    {
        var services = new TestServices();
        services.Database.IsUp = false;

        var report = await services.Health.ExecuteAsync(CancellationToken.None);

        Assert.False(report.DatabaseUp);
        Assert.False(report.IsHealthy);
    }
}
