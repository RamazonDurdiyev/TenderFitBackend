using TenderFit.Domain.Entities;

namespace TenderFit.Application.Ingestion;

/// <summary>A snapshot's manifest, as the importer needs it.</summary>
/// <param name="RunId">Directory name of the run.</param>
/// <param name="Source">The site the data was fetched from.</param>
/// <param name="Status"><c>complete</c>, <c>stopped</c> or <c>running</c>.</param>
/// <param name="FetchedAt">When the fetch finished (or, for an unfinished run, its last page).</param>
/// <param name="Directory">Where the snapshot lives.</param>
/// <param name="FileCount">Number of raw files the manifest lists.</param>
public sealed record SnapshotManifest(
    string RunId,
    string Source,
    string Status,
    DateTimeOffset FetchedAt,
    string Directory,
    int FileCount)
{
    /// <summary>Status of a snapshot whose fetch ran to the end.</summary>
    public const string CompleteStatus = "complete";

    /// <summary>Whether the fetch ran to the end.</summary>
    public bool IsComplete => Status == CompleteStatus;
}

/// <summary>A tender row mapped to domain names, before validation. Strings are trimmed; blanks are null.</summary>
public sealed record TenderRecord(
    long? Id,
    string? DisplayNo,
    string? Title,
    string? CustomerName,
    string? CustomerTin,
    decimal? EstimatedCost,
    string? CurrencyCode,
    DateTimeOffset? StartAt,
    DateTimeOffset? EndAt,
    string? RegionName,
    string? DistrictName,
    int? TypeId);

/// <summary>A deal row mapped to domain names, before validation. Strings are trimmed; blanks are null.</summary>
public sealed record DealRecord(
    long? Id,
    long? TradeId,
    string? DisplayNo,
    string? Title,
    string? CustomerName,
    string? CustomerTin,
    string? ProviderName,
    string? ProviderTin,
    decimal? StartCost,
    decimal? DealCost,
    string? CurrencyName,
    int? ParticipantsCount,
    DateTimeOffset? DealAt,
    string? StatusName);

/// <summary>One raw row: its mapped record, or <see langword="null"/> when the row is not a JSON object.</summary>
public sealed record MappedRow<T>(string File, int Index, T? Record)
    where T : class;

/// <summary>Every row of a snapshot, in manifest order.</summary>
public sealed record SnapshotRows(IReadOnlyList<MappedRow<TenderRecord>> Tenders, IReadOnlyList<MappedRow<DealRecord>> Deals);

/// <summary>Reads snapshots from storage. The only port that touches raw source data.</summary>
public interface ISnapshotReader
{
    /// <summary>
    /// Opens a snapshot: <see langword="null"/> for the latest, a run id, or a path to a
    /// snapshot directory. Throws <see cref="SnapshotException"/> when it cannot be opened.
    /// </summary>
    Task<SnapshotManifest> OpenAsync(string? snapshot, CancellationToken cancellationToken);

    /// <summary>
    /// Reads and maps every row. The SHA-256 of every listed file is verified first; any
    /// mismatch or missing file aborts with a <see cref="SnapshotException"/>.
    /// </summary>
    Task<SnapshotRows> ReadRowsAsync(SnapshotManifest manifest, CancellationToken cancellationToken);
}

/// <summary>Everything one import writes.</summary>
public sealed record SnapshotImport(
    string RunId,
    string Source,
    DateTimeOffset FetchedAt,
    DateTimeOffset ImportedAt,
    IReadOnlyList<TenderDetails> Tenders,
    IReadOnlyList<DealDetails> Deals,
    int SkippedCount);

/// <summary>Rows inserted and rows updated.</summary>
public sealed record UpsertCounts(int Inserted, int Updated);

/// <summary>What an import wrote.</summary>
public sealed record ImportWriteResult(UpsertCounts Tenders, UpsertCounts Deals);

/// <summary>Writes an import atomically: snapshot run, tenders and deals, upserted by source id.</summary>
public interface IImportStore
{
    /// <summary>Writes everything or nothing.</summary>
    Task<ImportWriteResult> WriteAsync(SnapshotImport import, CancellationToken cancellationToken);
}

/// <summary>A snapshot cannot be opened, is incomplete, or fails its integrity check.</summary>
public sealed class SnapshotException(string message) : Exception(message);
