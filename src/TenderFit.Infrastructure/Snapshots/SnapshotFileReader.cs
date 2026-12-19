using System.Security.Cryptography;
using System.Text.Json;
using TenderFit.Application.Ingestion;

namespace TenderFit.Infrastructure.Snapshots;

/// <summary>
/// Reads snapshots written by the fetcher:
/// <c>&lt;root&gt;/&lt;runId&gt;/manifest.json</c> plus <c>raw/&lt;dataset&gt;/&lt;query&gt;/&lt;page&gt;.json</c>,
/// each raw file a JSON array of source rows. Every listed file's SHA-256 is verified
/// before any row is used.
/// </summary>
internal sealed class SnapshotFileReader(string rootDirectory) : ISnapshotReader
{
    internal const string ManifestFileName = "manifest.json";
    internal const string TendersDataset = "tenders";

    // Deal datasets differ only in the query that produced them; their rows share one format.
    private static readonly HashSet<string> DealDatasets =
        new(["deals-recent", "deals-keyword", "deals-buyer"], StringComparer.Ordinal);

    private static readonly JsonSerializerOptions ManifestJson = new(JsonSerializerDefaults.Web);

    public async Task<SnapshotManifest> OpenAsync(string? snapshot, CancellationToken cancellationToken)
    {
        var directory = ResolveDirectory(snapshot);
        var manifest = await LoadManifestAsync(directory, cancellationToken);

        var fetchedAt = manifest.FinishedAt
            ?? manifest.Entries.Select(entry => entry.FetchedAt).Max()
            ?? manifest.StartedAt
            ?? throw new SnapshotException($"Manifest of {manifest.RunId} has no fetch time.");

        return new SnapshotManifest(
            manifest.RunId,
            manifest.Source,
            manifest.Status,
            fetchedAt.ToUniversalTime(),
            directory,
            manifest.Entries.Count);
    }

    public async Task<SnapshotRows> ReadRowsAsync(SnapshotManifest manifest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(manifest);
        var file = await LoadManifestAsync(manifest.Directory, cancellationToken);

        // Verify every file before parsing any: a mismatch aborts the import with nothing read.
        List<(ManifestEntry Entry, byte[] Content)> verified = [];
        foreach (var entry in file.Entries)
        {
            var content = await ReadVerifiedAsync(manifest.Directory, entry, cancellationToken);
            verified.Add((entry, content));
        }

        List<MappedRow<TenderRecord>> tenders = [];
        List<MappedRow<DealRecord>> deals = [];
        foreach (var (entry, content) in verified)
        {
            using var document = ParseArray(entry, content);
            var index = 0;
            foreach (var row in document.RootElement.EnumerateArray())
            {
                if (entry.Dataset == TendersDataset)
                {
                    tenders.Add(new MappedRow<TenderRecord>(entry.File, index, RawRowMapper.MapTender(row)));
                }
                else
                {
                    deals.Add(new MappedRow<DealRecord>(entry.File, index, RawRowMapper.MapDeal(row)));
                }

                index++;
            }
        }

        return new SnapshotRows(tenders, deals);
    }

    private string ResolveDirectory(string? snapshot)
    {
        if (string.IsNullOrWhiteSpace(snapshot))
        {
            return LatestDirectory();
        }

        // A run id names a folder under the root; anything else is treated as a path.
        var underRoot = Path.Combine(rootDirectory, snapshot);
        var directory = Directory.Exists(underRoot) ? underRoot : Path.GetFullPath(snapshot);
        if (!File.Exists(Path.Combine(directory, ManifestFileName)))
        {
            throw new SnapshotException($"No snapshot '{snapshot}': {Path.Combine(directory, ManifestFileName)} does not exist.");
        }

        return directory;
    }

    private string LatestDirectory()
    {
        if (!Directory.Exists(rootDirectory))
        {
            throw new SnapshotException($"Snapshot directory {rootDirectory} does not exist. Set SNAPSHOT_DIR.");
        }

        // Run ids are UTC timestamps, so the ordinal maximum is the most recent run.
        return Directory.EnumerateDirectories(rootDirectory)
            .Where(directory => File.Exists(Path.Combine(directory, ManifestFileName)))
            .Order(StringComparer.Ordinal)
            .LastOrDefault()
            ?? throw new SnapshotException($"No snapshots in {rootDirectory}.");
    }

    private static async Task<ManifestFile> LoadManifestAsync(string directory, CancellationToken cancellationToken)
    {
        var path = Path.Combine(directory, ManifestFileName);
        ManifestFile? manifest;
        try
        {
            await using var stream = File.OpenRead(path);
            manifest = await JsonSerializer.DeserializeAsync<ManifestFile>(stream, ManifestJson, cancellationToken);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            throw new SnapshotException($"Cannot read {path}: {exception.Message}");
        }

        if (manifest is null
            || string.IsNullOrWhiteSpace(manifest.RunId)
            || string.IsNullOrWhiteSpace(manifest.Source)
            || string.IsNullOrWhiteSpace(manifest.Status))
        {
            throw new SnapshotException($"{path} lacks runId, source or status.");
        }

        foreach (var entry in manifest.Entries)
        {
            if (entry.Dataset != TendersDataset && !DealDatasets.Contains(entry.Dataset))
            {
                throw new SnapshotException($"{path} lists unknown dataset '{entry.Dataset}' ({entry.File}).");
            }
        }

        return manifest;
    }

    private static async Task<byte[]> ReadVerifiedAsync(string directory, ManifestEntry entry, CancellationToken cancellationToken)
    {
        var root = Path.GetFullPath(directory) + Path.DirectorySeparatorChar;
        var path = Path.GetFullPath(Path.Combine(directory, entry.File));
        if (!path.StartsWith(root, StringComparison.OrdinalIgnoreCase))
        {
            throw new SnapshotException($"Manifest entry '{entry.File}' points outside the snapshot directory.");
        }

        if (!File.Exists(path))
        {
            throw new SnapshotException($"Listed file {entry.File} is missing.");
        }

        var content = await File.ReadAllBytesAsync(path, cancellationToken);
        var actual = Convert.ToHexStringLower(SHA256.HashData(content));
        if (!string.Equals(actual, entry.Sha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new SnapshotException($"SHA-256 mismatch for {entry.File}: manifest {entry.Sha256}, file {actual}. Import aborted.");
        }

        return content;
    }

    private static JsonDocument ParseArray(ManifestEntry entry, byte[] content)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(content);
        }
        catch (JsonException exception)
        {
            throw new SnapshotException($"{entry.File} is not valid JSON: {exception.Message}");
        }

        if (document.RootElement.ValueKind != JsonValueKind.Array)
        {
            document.Dispose();
            throw new SnapshotException($"{entry.File} is not a JSON array of rows.");
        }

        return document;
    }

    /// <summary>The manifest as the fetcher writes it (only the fields the importer uses).</summary>
    private sealed record ManifestFile(
        string RunId,
        string Source,
        string Status,
        DateTimeOffset? StartedAt,
        DateTimeOffset? FinishedAt,
        IReadOnlyList<ManifestEntry> Entries);

    private sealed record ManifestEntry(string Dataset, string File, string Sha256, DateTimeOffset? FetchedAt);
}
