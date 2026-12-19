using Microsoft.EntityFrameworkCore;
using TenderFit.Application.Abstractions;

namespace TenderFit.Infrastructure.Persistence;

internal sealed class DatabaseHealth(TenderFitDbContext db) : IDatabaseHealth
{
    public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
        db.Database.CanConnectAsync(cancellationToken);
}
