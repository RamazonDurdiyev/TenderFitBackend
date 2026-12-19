using Microsoft.Extensions.DependencyInjection;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Ingestion;
using TenderFit.Infrastructure.Persistence;
using TenderFit.Infrastructure.Persistence.Repositories;
using TenderFit.Infrastructure.Snapshots;

namespace TenderFit.Infrastructure;

/// <summary>Registers the infrastructure adapters.</summary>
public static class DependencyInjection
{
    /// <summary>PostgreSQL: the context, repositories, health check, import store and migrator.</summary>
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        services.AddDbContext<TenderFitDbContext>(options => PersistenceOptions.Configure(options, connectionString));

        services.AddScoped<ISnapshotRunRepository, SnapshotRunRepository>();
        services.AddScoped<ILotRepository, LotRepository>();
        services.AddScoped<IDealRepository, DealRepository>();
        services.AddScoped<IDatabaseHealth, DatabaseHealth>();
        services.AddScoped<IImportStore, ImportStore>();
        services.AddScoped<DatabaseMigrator>();
        return services;
    }

    /// <summary>Snapshot files under <paramref name="snapshotDirectory"/>. Used by the CLI only.</summary>
    public static IServiceCollection AddSnapshotFiles(this IServiceCollection services, string snapshotDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotDirectory);
        services.AddSingleton<ISnapshotReader>(new SnapshotFileReader(snapshotDirectory));
        return services;
    }
}
