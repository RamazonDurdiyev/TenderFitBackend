namespace TenderFit.Application.Abstractions;

/// <summary>An imported snapshot, as the read side needs it.</summary>
public sealed record SnapshotInfo(string RunId, string Source, DateTimeOffset FetchedAt);

/// <summary>Reads imported snapshot runs.</summary>
public interface ISnapshotRunRepository
{
    /// <summary>The most recently fetched snapshot, or <see langword="null"/> when none is imported.</summary>
    Task<SnapshotInfo?> GetLatestAsync(CancellationToken cancellationToken);
}
