using Microsoft.EntityFrameworkCore;
using TenderFit.Application.Ingestion;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence;

/// <summary>
/// Writes an import in ONE transaction: the snapshot run, then tenders and deals upserted
/// by source id in batches of 500. All or nothing, so a failed import never leaves a run
/// pointing at half its data. Existing rows are refreshed through the entities, which keep
/// <c>FirstSeenAt</c>; EF only issues an UPDATE for columns whose value changed, so a
/// re-import of the same snapshot changes nothing but the run's import time.
/// </summary>
internal sealed class ImportStore(TenderFitDbContext db) : IImportStore
{
    internal const int BatchSize = 500;

    public async Task<ImportWriteResult> WriteAsync(SnapshotImport import, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(import);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var run = await db.SnapshotRuns.SingleOrDefaultAsync(existing => existing.RunId == import.RunId, cancellationToken);
        if (run is null)
        {
            run = SnapshotRun.Start(import.RunId, import.Source, import.FetchedAt, import.ImportedAt);
            db.SnapshotRuns.Add(run);
        }
        else
        {
            run.Reimport(import.ImportedAt);
        }

        await db.SaveChangesAsync(cancellationToken);
        var runId = run.Id;
        var seenAt = run.FetchedAt;

        var tenders = await UpsertInBatchesAsync(
            import.Tenders,
            details => details.Id,
            (ids, token) => db.Tenders.Where(tender => ids.Contains(tender.Id)).ToDictionaryAsync(tender => tender.Id, token),
            details => Tender.Create(details, runId, seenAt),
            (tender, details) => tender.Refresh(details, runId, seenAt),
            cancellationToken);

        var deals = await UpsertInBatchesAsync(
            import.Deals,
            details => details.Id,
            (ids, token) => db.Deals.Where(deal => ids.Contains(deal.Id)).ToDictionaryAsync(deal => deal.Id, token),
            details => Deal.Create(details, runId),
            (deal, details) => deal.Refresh(details, runId),
            cancellationToken);

        // The batches cleared the change tracker; attach the run again to record its counts.
        db.SnapshotRuns.Attach(run);
        run.RecordCounts(import.Tenders.Count, import.Deals.Count, import.SkippedCount);
        await db.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return new ImportWriteResult(tenders, deals);
    }

    private async Task<UpsertCounts> UpsertInBatchesAsync<TDetails, TEntity>(
        IReadOnlyList<TDetails> items,
        Func<TDetails, long> idOf,
        Func<long[], CancellationToken, Task<Dictionary<long, TEntity>>> loadExisting,
        Func<TDetails, TEntity> create,
        Action<TEntity, TDetails> refresh,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        var inserted = 0;
        var updated = 0;

        foreach (var batch in items.Chunk(BatchSize))
        {
            var existing = await loadExisting([.. batch.Select(idOf)], cancellationToken);
            foreach (var details in batch)
            {
                if (existing.TryGetValue(idOf(details), out var entity))
                {
                    refresh(entity, details);
                    updated++;
                }
                else
                {
                    db.Add(create(details));
                    inserted++;
                }
            }

            await db.SaveChangesAsync(cancellationToken);

            // Keeps change detection cost per batch constant instead of growing with every row.
            db.ChangeTracker.Clear();
        }

        return new UpsertCounts(inserted, updated);
    }
}
