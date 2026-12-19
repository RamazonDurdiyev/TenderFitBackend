using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TenderFit.Application.Common;
using TenderFit.Application.Health;
using TenderFit.Application.Ingestion;
using TenderFit.Application.Lots;
using TenderFit.Application.Lots.EvaluateLot;
using TenderFit.Application.Lots.GetLot;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Application.Stats;

namespace TenderFit.Application;

/// <summary>Registers the application layer.</summary>
public static class DependencyInjection
{
    /// <summary>
    /// Adds the read use cases and services. The host provides <see cref="ClockSettings"/> and the
    /// infrastructure the ports.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<IDataStateProvider, DataStateProvider>();
        services.AddScoped<LotStatisticsService>();

        services.AddScoped<ListLotsUseCase>();
        services.AddScoped<GetLotUseCase>();
        services.AddScoped<EvaluateLotUseCase>();
        services.AddScoped<GetOverviewUseCase>();
        services.AddScoped<GetHealthUseCase>();
        return services;
    }

    /// <summary>
    /// Adds the snapshot use cases (import, classification review). Only the CLI reads
    /// snapshots: the API never registers these, so it needs no snapshot reader.
    /// </summary>
    public static IServiceCollection AddIngestion(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<ImportSnapshotUseCase>();
        services.AddScoped<ReviewClassificationUseCase>();
        return services;
    }
}
