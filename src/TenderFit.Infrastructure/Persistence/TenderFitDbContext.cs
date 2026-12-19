using Microsoft.EntityFrameworkCore;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence;

/// <summary>The PostgreSQL database. Entity mapping lives in <c>Configurations/</c>, never on the entities.</summary>
public sealed class TenderFitDbContext(DbContextOptions<TenderFitDbContext> options) : DbContext(options)
{
    /// <summary>Imported snapshot runs.</summary>
    public DbSet<SnapshotRun> SnapshotRuns => Set<SnapshotRun>();

    /// <summary>Lots.</summary>
    public DbSet<Tender> Tenders => Set<Tender>();

    /// <summary>Completed deals.</summary>
    public DbSet<Deal> Deals => Set<Deal>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TenderFitDbContext).Assembly);
        SnakeCaseNaming.Apply(modelBuilder);
    }
}
