using Microsoft.Extensions.Logging;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Ingestion;
using TenderFit.Domain.Classification;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.InMemory;

/// <summary>
/// The latest snapshot held in memory, for running without PostgreSQL. Loaded once on first
/// use through the same converter the importer uses, so the data is identical.
/// </summary>
internal sealed partial class InMemoryDataStore(ISnapshotReader reader, ILogger<InMemoryDataStore> logger)
{
    private const int RunId = 1;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private Loaded? _loaded;

    public async Task<Loaded> GetAsync(CancellationToken cancellationToken)
    {
        if (_loaded is { } ready)
        {
            return ready;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            return _loaded ??= await LoadAsync(cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<Loaded> LoadAsync(CancellationToken cancellationToken)
    {
        var manifest = await reader.OpenAsync(null, cancellationToken);
        var rows = await reader.ReadRowsAsync(manifest, cancellationToken);
        var converted = new SnapshotConverter(TitleClassifier.Default).Convert(rows);
        var tenders = converted.Tenders.Select(details => Tender.Create(details, RunId, manifest.FetchedAt)).ToList();
        var deals = converted.Deals.Select(details => Deal.Create(details, RunId)).ToList();
        LogLoaded(manifest.RunId, tenders.Count, deals.Count);
        return new Loaded(new SnapshotInfo(manifest.RunId, manifest.Source, manifest.FetchedAt), tenders, deals);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Loaded snapshot {RunId} into memory: {TenderCount} tenders, {DealCount} deals")]
    private partial void LogLoaded(string runId, int tenderCount, int dealCount);

    internal sealed record Loaded(SnapshotInfo Snapshot, IReadOnlyList<Tender> Tenders, IReadOnlyList<Deal> Deals);
}

internal sealed class InMemorySnapshotRunRepository(InMemoryDataStore store) : ISnapshotRunRepository
{
    public async Task<SnapshotInfo?> GetLatestAsync(CancellationToken cancellationToken) =>
        (await store.GetAsync(cancellationToken)).Snapshot;
}

internal sealed class InMemoryHealth : IDatabaseHealth
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) => Task.FromResult(true);
}
