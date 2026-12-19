using Microsoft.Extensions.Logging;
using TenderFit.Domain.Classification;

namespace TenderFit.Application.Ingestion;

/// <summary>Import options.</summary>
/// <param name="Snapshot">Run id or path; <see langword="null"/> for the latest snapshot.</param>
/// <param name="AllowPartial">Import a snapshot whose fetch did not complete.</param>
/// <param name="DryRun">Read, validate and report, but write nothing.</param>
public sealed record ImportOptions(string? Snapshot, bool AllowPartial, bool DryRun);

/// <summary>What an import read, skipped and wrote.</summary>
/// <param name="RunId">The imported snapshot.</param>
/// <param name="Status">Its manifest status.</param>
/// <param name="FetchedAt">When its data was fetched.</param>
/// <param name="DryRun">Whether writing was skipped.</param>
/// <param name="Tenders">Tender row counts.</param>
/// <param name="Deals">Deal row counts.</param>
/// <param name="Written">Rows inserted and updated; <see langword="null"/> for a dry run.</param>
/// <param name="UnmappedStatuses">Deal statuses missing from the outcome table, with counts.</param>
/// <param name="UnmappedCurrencies">Currencies that could not be normalised, with counts.</param>
public sealed record ImportReport(
    string RunId,
    string Status,
    DateTimeOffset FetchedAt,
    bool DryRun,
    DatasetSummary Tenders,
    DatasetSummary Deals,
    ImportWriteResult? Written,
    IReadOnlyDictionary<string, int> UnmappedStatuses,
    IReadOnlyDictionary<string, int> UnmappedCurrencies);

/// <summary>
/// Imports a snapshot into the database (spec 6): refuses an incomplete snapshot unless
/// allowed, verifies file hashes, validates and dedupes rows, derives categories, regions,
/// outcomes and currencies, then upserts everything atomically. Importing the same snapshot
/// twice leaves the same rows and values (only the run's import time changes).
/// </summary>
public sealed partial class ImportSnapshotUseCase(
    ISnapshotReader reader,
    IImportStore store,
    TimeProvider timeProvider,
    ILogger<ImportSnapshotUseCase> logger)
{
    private readonly SnapshotConverter _converter = new(TitleClassifier.Default);

    /// <summary>Runs the import. Throws <see cref="SnapshotException"/> when the snapshot is refused.</summary>
    public async Task<ImportReport> ExecuteAsync(ImportOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        var manifest = await reader.OpenAsync(options.Snapshot, cancellationToken);
        if (!manifest.IsComplete && !options.AllowPartial)
        {
            throw new SnapshotException(
                $"Snapshot {manifest.RunId} has status '{manifest.Status}', not '{SnapshotManifest.CompleteStatus}'. " +
                "Pass --allow-partial to import it anyway.");
        }

        LogReading(manifest.RunId, manifest.Status, manifest.FileCount);
        var rows = await reader.ReadRowsAsync(manifest, cancellationToken);
        var converted = _converter.Convert(rows);
        LogUnmapped(converted);

        ImportWriteResult? written = null;
        if (!options.DryRun)
        {
            var import = new SnapshotImport(
                manifest.RunId,
                manifest.Source,
                manifest.FetchedAt,
                timeProvider.GetUtcNow(),
                converted.Tenders,
                converted.Deals,
                converted.TenderSummary.SkippedTotal + converted.DealSummary.SkippedTotal);
            written = await store.WriteAsync(import, cancellationToken);
            LogImported(manifest.RunId, converted.Tenders.Count, converted.Deals.Count);
        }

        return new ImportReport(
            manifest.RunId,
            manifest.Status,
            manifest.FetchedAt,
            options.DryRun,
            converted.TenderSummary,
            converted.DealSummary,
            written,
            converted.UnmappedStatuses,
            converted.UnmappedCurrencies);
    }

    private void LogUnmapped(ConversionResult converted)
    {
        foreach (var (status, count) in converted.UnmappedStatuses)
        {
            LogUnmappedStatus(status, count);
        }

        foreach (var (currency, count) in converted.UnmappedCurrencies)
        {
            LogUnmappedCurrency(currency, count);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Reading snapshot {RunId} (status {Status}, {FileCount} files)")]
    private partial void LogReading(string runId, string status, int fileCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unmapped deal status '{Status}' on {Count} deals; outcome set to UNKNOWN")]
    private partial void LogUnmappedStatus(string status, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Unmapped currency '{Currency}' on {Count} rows; currency set to null")]
    private partial void LogUnmappedCurrency(string currency, int count);

    [LoggerMessage(Level = LogLevel.Information, Message = "Imported snapshot {RunId}: {TenderCount} tenders, {DealCount} deals")]
    private partial void LogImported(string runId, int tenderCount, int dealCount);
}
