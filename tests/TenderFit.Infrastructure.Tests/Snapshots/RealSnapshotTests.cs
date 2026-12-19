using Microsoft.Extensions.Logging.Abstractions;
using TenderFit.Application.Ingestion;
using TenderFit.Domain.Classification;
using TenderFit.Infrastructure.Snapshots;

namespace TenderFit.Infrastructure.Tests.Snapshots;

/// <summary>Runs only when <c>TENDERFIT_SNAPSHOT_DIR</c> names a folder of real snapshots.</summary>
public sealed class RealSnapshotFactAttribute : FactAttribute
{
    public const string Variable = "TENDERFIT_SNAPSHOT_DIR";

    public RealSnapshotFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to check the importer against real snapshots.";
        }
    }
}

/// <summary>
/// The importer against the latest real snapshot, without a database (dry run): every
/// file verifies, every row maps, every status and currency is known.
/// </summary>
public sealed class RealSnapshotTests
{
    [RealSnapshotFact]
    public async Task DryRunImport_OfTheLatestSnapshot_IsClean()
    {
        var reader = new SnapshotFileReader(Environment.GetEnvironmentVariable(RealSnapshotFactAttribute.Variable)!);
        var useCase = new ImportSnapshotUseCase(reader, new UnusedStore(), TimeProvider.System, NullLogger<ImportSnapshotUseCase>.Instance);

        var report = await useCase.ExecuteAsync(new ImportOptions(null, AllowPartial: true, DryRun: true), CancellationToken.None);

        Assert.True(report.Tenders.Valid > 0);
        Assert.True(report.Deals.Valid > 0);
        Assert.Empty(report.UnmappedStatuses);
        Assert.Empty(report.UnmappedCurrencies);
        Assert.Equal(0, report.Tenders.Skipped.Values.Sum());
    }

    [RealSnapshotFact]
    public async Task Classifier_FindsFurniture_InTheLatestSnapshot()
    {
        var reader = new SnapshotFileReader(Environment.GetEnvironmentVariable(RealSnapshotFactAttribute.Variable)!);
        var rows = await reader.ReadRowsAsync(await reader.OpenAsync(null, CancellationToken.None), CancellationToken.None);

        var furniture = rows.Deals.Count(row => TitleClassifier.Default.Classify(row.Record?.Title).Contains(CategoryCatalog.DefaultCategoryId));
        Assert.True(furniture >= 30, $"Only {furniture} furniture deals: the dictionary or the source changed.");
    }

    private sealed class UnusedStore : IImportStore
    {
        public Task<ImportWriteResult> WriteAsync(SnapshotImport import, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("A dry run must not write.");
    }
}
