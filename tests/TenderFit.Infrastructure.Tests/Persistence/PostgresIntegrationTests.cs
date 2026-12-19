using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Health;
using TenderFit.Application.Ingestion;
using TenderFit.Application.Lots.EvaluateLot;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Application.Stats;
using TenderFit.Domain.Deals;
using TenderFit.Domain.LotReferences;
using TenderFit.Domain.Verdicts;
using TenderFit.Infrastructure.Persistence;
using TenderFit.Infrastructure.Tests.Snapshots;

namespace TenderFit.Infrastructure.Tests.Persistence;

/// <summary>
/// End to end on PostgreSQL: SYNTHETIC snapshot files → import → use cases. Runs in CI
/// (and locally with <c>TEST_DATABASE_URL</c>); skipped otherwise.
/// </summary>
public sealed class PostgresIntegrationTests(PostgresDatabase database) : IClassFixture<PostgresDatabase>, IDisposable
{
    private static readonly ImportOptions Import = new(null, AllowPartial: false, DryRun: false);
    private static readonly Profile FurnitureProfile = new(["furniture"], ["samarqand"], 1_000_000_000m);

    private readonly SyntheticSnapshotFiles _files = new();

    public void Dispose() => _files.Dispose();

    [PostgresFact]
    public async Task Migrate_IsIdempotent()
    {
        await using var services = database.Services();
        await using var scope = services.CreateAsyncScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None));
    }

    [PostgresFact]
    public async Task ImportTwice_LeavesTheSameRowsAndValues()
    {
        await ResetAsync();
        WriteSnapshot("run-idempotent");
        await using var services = database.Services(_files.Root);

        var first = await RunImportAsync(services);
        var before = await DumpAsync(services);
        var second = await RunImportAsync(services);
        var after = await DumpAsync(services);

        Assert.Equal(3, first.Written?.Tenders.Inserted);
        Assert.Equal(0, second.Written?.Tenders.Inserted);
        Assert.Equal(3, second.Written?.Tenders.Updated);
        Assert.Equal(before, after);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TenderFitDbContext>();
        var run = await db.SnapshotRuns.SingleAsync();
        Assert.Equal((3, 5, 0), (run.TenderCount, run.DealCount, run.SkippedCount));
    }

    [PostgresFact]
    public async Task Import_StoresDerivedValues()
    {
        await ResetAsync();
        WriteSnapshot("run-derived");
        await using var services = database.Services(_files.Root);
        await RunImportAsync(services);

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TenderFitDbContext>();
        var tender = await db.Tenders.SingleAsync(t => t.Id == 1);
        Assert.Equal(["furniture"], tender.Categories);
        Assert.Equal("samarqand", tender.RegionKey);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 13, 23, 11, TimeSpan.Zero), tender.EndAt);

        var rejected = await db.Deals.SingleAsync(d => d.Id == 14);
        Assert.Equal(DealOutcome.Rejected, rejected.Outcome);
        Assert.Equal("UZS", rejected.Currency);
        Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM deals WHERE outcome = 'REJECTED'").SingleAsync());
    }

    [PostgresFact]
    public async Task UseCases_ProduceTheSpecStatistics()
    {
        await ResetAsync();
        WriteSnapshot("run-usecases");
        await using var services = database.Services(_files.Root);
        await RunImportAsync(services);
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;

        var list = await provider.GetRequiredService<ListLotsUseCase>().ExecuteAsync(
            new ListLotsQuery("furniture", null, LotStatusFilter.Open, LotSort.EndAt, 1, 20, FurnitureProfile), CancellationToken.None);
        Assert.Equal(2, list.Total); // lot 3 has closed

        var result = await provider.GetRequiredService<EvaluateLotUseCase>().ExecuteAsync(LotReference.ForId(1), FurnitureProfile, CancellationToken.None);
        Assert.Equal(5, result.SimilarDeals.Total);
        Assert.Equal(4, Signal(result.Evaluation, SignalKey.Competition).SampleSize); // one deal has no participant count

        // Buyer: 5 deals in 12 months, one rejected (left out), one without supplier (excluded).
        var buyer = Signal(result.Evaluation, SignalKey.BuyerConcentration);
        Assert.Equal(3, buyer.SampleSize);
        Assert.Equal(SignalStatus.Unknown, buyer.Status);

        var overview = await provider.GetRequiredService<GetOverviewUseCase>().ExecuteAsync(CancellationToken.None);
        Assert.Equal(3, overview.Tenders.Total);
        Assert.Equal(5, overview.Deals.Total);

        Assert.True((await provider.GetRequiredService<GetHealthUseCase>().ExecuteAsync(CancellationToken.None)).IsHealthy);
    }

    private static Signal Signal(Evaluation evaluation, SignalKey key) => evaluation.Signals.Single(signal => signal.Key == key);

    private void WriteSnapshot(string runId) => _files.WriteRun(
        runId,
        [
            SyntheticSnapshotFiles.TenderRow(1),
            SyntheticSnapshotFiles.TenderRow(2, region: null),
            SyntheticSnapshotFiles.TenderRow(3, endDate: "2026-12-01T10:00:00"),
        ],
        [
            SyntheticSnapshotFiles.DealRow(10, participants: 2),
            SyntheticSnapshotFiles.DealRow(11, participants: 3),
            SyntheticSnapshotFiles.DealRow(12, providerInn: null, providerName: null, participants: null),
            SyntheticSnapshotFiles.DealRow(13, participants: 5),
            SyntheticSnapshotFiles.DealRow(14, status: "Шартнома бекор қилинган"),
        ]);

    private static async Task<ImportReport> RunImportAsync(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ImportSnapshotUseCase>().ExecuteAsync(Import, CancellationToken.None);
    }

    private static async Task<string> DumpAsync(ServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TenderFitDbContext>();
        var tenders = await db.Tenders.AsNoTracking().OrderBy(t => t.Id).ToListAsync();
        var deals = await db.Deals.AsNoTracking().OrderBy(d => d.Id).ToListAsync();
        return string.Join('\n', tenders.Select(t => System.Text.Json.JsonSerializer.Serialize(t))
            .Concat(deals.Select(d => System.Text.Json.JsonSerializer.Serialize(d))));
    }

    private async Task ResetAsync()
    {
        await using var services = database.Services();
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TenderFitDbContext>();
        await db.Database.ExecuteSqlRawAsync("TRUNCATE deals, tenders, snapshot_runs RESTART IDENTITY");
    }
}
