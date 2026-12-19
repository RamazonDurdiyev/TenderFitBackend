namespace TenderFit.Domain.Entities;

/// <summary>One imported snapshot: where and when its data was fetched, and what was imported.</summary>
public sealed class SnapshotRun
{
    private SnapshotRun()
    {
    }

    /// <summary>Database id.</summary>
    public int Id { get; private set; }

    /// <summary>Directory name of the snapshot, e.g. <c>2026-12-19T11-27-19-883Z</c>. Unique.</summary>
    public string RunId { get; private set; } = string.Empty;

    /// <summary>The site the data comes from.</summary>
    public string Source { get; private set; } = string.Empty;

    /// <summary>When the fetch finished: the "data as of" time and the snapshot clock.</summary>
    public DateTimeOffset FetchedAt { get; private set; }

    /// <summary>When the snapshot was last imported.</summary>
    public DateTimeOffset ImportedAt { get; private set; }

    /// <summary>Tenders imported (valid and unique).</summary>
    public int TenderCount { get; private set; }

    /// <summary>Deals imported (valid and unique).</summary>
    public int DealCount { get; private set; }

    /// <summary>Rows skipped as invalid.</summary>
    public int SkippedCount { get; private set; }

    /// <summary>Starts a run; counts are recorded once the import has written its rows.</summary>
    public static SnapshotRun Start(string runId, string source, DateTimeOffset fetchedAt, DateTimeOffset importedAt) => new()
    {
        RunId = Guard.Required(runId, nameof(runId)),
        Source = Guard.Required(source, nameof(source)),
        FetchedAt = Guard.Utc(fetchedAt),
        ImportedAt = Guard.Utc(importedAt),
    };

    /// <summary>Marks a re-import of the same snapshot. Only <see cref="ImportedAt"/> may change.</summary>
    public void Reimport(DateTimeOffset importedAt) => ImportedAt = Guard.Utc(importedAt);

    /// <summary>Records what the import wrote.</summary>
    public void RecordCounts(int tenderCount, int dealCount, int skippedCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tenderCount);
        ArgumentOutOfRangeException.ThrowIfNegative(dealCount);
        ArgumentOutOfRangeException.ThrowIfNegative(skippedCount);
        TenderCount = tenderCount;
        DealCount = dealCount;
        SkippedCount = skippedCount;
    }
}
