using TenderFit.Application.Ingestion;
using TenderFit.Infrastructure.Snapshots;

namespace TenderFit.Infrastructure.Tests.Snapshots;

public sealed class SnapshotFileReaderTests : IDisposable
{
    private readonly SyntheticSnapshotFiles _files = new();

    public void Dispose() => _files.Dispose();

    [Fact]
    public async Task Open_PicksTheLatestRun_ByDefault()
    {
        _files.WriteRun("2026-12-18T10-00-00-000Z", [SyntheticSnapshotFiles.TenderRow(1)], []);
        _files.WriteRun("2026-12-19T11-27-19-883Z", [SyntheticSnapshotFiles.TenderRow(1)], []);

        var manifest = await Reader().OpenAsync(null, CancellationToken.None);

        Assert.Equal("2026-12-19T11-27-19-883Z", manifest.RunId);
        Assert.True(manifest.IsComplete);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 11, 27, 52, 35, TimeSpan.Zero), manifest.FetchedAt);
        Assert.Equal(2, manifest.FileCount);
    }

    [Fact]
    public async Task Open_FindsARunByIdOrPath()
    {
        var directory = _files.WriteRun("run-a", [], []);
        Assert.Equal("run-a", (await Reader().OpenAsync("run-a", CancellationToken.None)).RunId);
        Assert.Equal("run-a", (await Reader().OpenAsync(directory, CancellationToken.None)).RunId);
    }

    [Fact]
    public async Task Open_Throws_ForAnUnknownRun() =>
        await Assert.ThrowsAsync<SnapshotException>(() => Reader().OpenAsync("missing-run", CancellationToken.None));

    [Fact]
    public async Task Open_Throws_WhenTheRootHasNoSnapshots() =>
        await Assert.ThrowsAsync<SnapshotException>(() => Reader().OpenAsync(null, CancellationToken.None));

    [Fact]
    public async Task Open_FallsBackToTheLastPageTime_ForAnUnfinishedRun()
    {
        _files.WriteRun("run-partial", [], [], status: "stopped");
        var manifest = await Reader().OpenAsync("run-partial", CancellationToken.None);

        Assert.False(manifest.IsComplete);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 11, 27, 40, TimeSpan.Zero), manifest.FetchedAt);
    }

    [Fact]
    public async Task ReadRows_MapsEveryRow_InManifestOrder()
    {
        _files.WriteRun(
            "run",
            [SyntheticSnapshotFiles.TenderRow(1), SyntheticSnapshotFiles.TenderRow(2)],
            [SyntheticSnapshotFiles.DealRow(10)]);
        var reader = Reader();

        var rows = await reader.ReadRowsAsync(await reader.OpenAsync("run", CancellationToken.None), CancellationToken.None);

        Assert.Equal([1L, 2L], rows.Tenders.Select(row => row.Record?.Id ?? 0));
        Assert.Equal(10, Assert.Single(rows.Deals).Record?.Id);
        Assert.Equal("raw/tenders/open/0001.json", rows.Tenders[0].File);
    }

    [Fact]
    public async Task ReadRows_AbortsOnAShaMismatch()
    {
        _files.WriteRun("run", [SyntheticSnapshotFiles.TenderRow(1)], [], corruptSha: sha => new string('0', sha.Length));
        var reader = Reader();
        var manifest = await reader.OpenAsync("run", CancellationToken.None);

        var exception = await Assert.ThrowsAsync<SnapshotException>(() => reader.ReadRowsAsync(manifest, CancellationToken.None));
        Assert.Contains("SHA-256 mismatch", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ReadRows_AbortsWhenAListedFileIsMissing()
    {
        var directory = _files.WriteRun("run", [SyntheticSnapshotFiles.TenderRow(1)], []);
        File.Delete(Path.Combine(directory, "raw", "tenders", "open", "0001.json"));
        var reader = Reader();

        await Assert.ThrowsAsync<SnapshotException>(async () =>
            await reader.ReadRowsAsync(await reader.OpenAsync("run", CancellationToken.None), CancellationToken.None));
    }

    [Fact]
    public async Task ReadRows_RefusesPathsOutsideTheSnapshot()
    {
        var directory = _files.WriteRun("run", [], []);
        var manifestPath = Path.Combine(directory, "manifest.json");
        await File.WriteAllTextAsync(manifestPath, (await File.ReadAllTextAsync(manifestPath)).Replace("raw/tenders/open/0001.json", "../../outside.json", StringComparison.Ordinal));
        var reader = Reader();

        var exception = await Assert.ThrowsAsync<SnapshotException>(async () =>
            await reader.ReadRowsAsync(await reader.OpenAsync("run", CancellationToken.None), CancellationToken.None));
        Assert.Contains("outside", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Open_RefusesAnUnknownDataset()
    {
        var directory = _files.WriteRun("run", [], []);
        var manifestPath = Path.Combine(directory, "manifest.json");
        await File.WriteAllTextAsync(manifestPath, (await File.ReadAllTextAsync(manifestPath)).Replace("\"deals-keyword\"", "\"deals-new\"", StringComparison.Ordinal));

        await Assert.ThrowsAsync<SnapshotException>(() => Reader().OpenAsync("run", CancellationToken.None));
    }

    private SnapshotFileReader Reader() => new(_files.Root);
}
