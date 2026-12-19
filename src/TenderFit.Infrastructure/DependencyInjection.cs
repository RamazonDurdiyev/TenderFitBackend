using Microsoft.Extensions.DependencyInjection;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Ingestion;
using TenderFit.Infrastructure.InMemory;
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

    /// <summary>
    /// No database: the latest snapshot under <paramref name="snapshotDirectory"/> is read and
    /// converted once, on first use, and the repositories answer from memory.
    /// </summary>
    public static IServiceCollection AddInMemoryData(this IServiceCollection services, string snapshotDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotDirectory);
        services.AddSingleton(provider => new InMemoryDataStore(
            new SnapshotFileReader(snapshotDirectory),
            provider.GetRequiredService<Microsoft.Extensions.Logging.ILogger<InMemoryDataStore>>()));
        services.AddScoped<ISnapshotRunRepository, InMemorySnapshotRunRepository>();
        services.AddScoped<ILotRepository, InMemoryLotRepository>();
        services.AddScoped<IDealRepository, InMemoryDealRepository>();
        services.AddScoped<IDatabaseHealth, InMemoryHealth>();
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
