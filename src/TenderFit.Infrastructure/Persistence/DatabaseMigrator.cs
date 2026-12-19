using Microsoft.EntityFrameworkCore;

namespace TenderFit.Infrastructure.Persistence;

/// <summary>Applies pending migrations. Run by the CLI's <c>migrate</c> command, never by the API.</summary>
public sealed class DatabaseMigrator(TenderFitDbContext db)
{
    /// <summary>Applies every pending migration and returns their names.</summary>
    public async Task<IReadOnlyList<string>> MigrateAsync(CancellationToken cancellationToken)
    {
        var pending = (await db.Database.GetPendingMigrationsAsync(cancellationToken)).ToArray();
        await db.Database.MigrateAsync(cancellationToken);
        return pending;
    }
}
