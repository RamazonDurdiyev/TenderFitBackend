using Microsoft.EntityFrameworkCore;
using TenderFit.Application.Abstractions;

namespace TenderFit.Infrastructure.Persistence.Repositories;

internal sealed class SnapshotRunRepository(TenderFitDbContext db) : ISnapshotRunRepository
{
    public Task<SnapshotInfo?> GetLatestAsync(CancellationToken cancellationToken) =>
        db.SnapshotRuns
            .AsNoTracking()
            .OrderByDescending(run => run.FetchedAt)
            .ThenByDescending(run => run.Id)
            .Select(run => new SnapshotInfo(run.RunId, run.Source, run.FetchedAt))
            .FirstOrDefaultAsync(cancellationToken);
}
