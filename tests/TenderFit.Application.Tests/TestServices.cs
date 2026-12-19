using Microsoft.Extensions.Logging.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Application.Health;
using TenderFit.Application.Lots;
using TenderFit.Application.Lots.EvaluateLot;
using TenderFit.Application.Lots.GetLot;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Application.Stats;
using TenderFit.TestSupport;

namespace TenderFit.Application.Tests;

/// <summary>Use cases wired to the in-memory repositories over one SYNTHETIC database.</summary>
internal sealed class TestServices
{
    public TestServices(InMemoryDatabase? database = null, ClockSettings? clock = null, TimeProvider? time = null)
    {
        Database = database ?? new InMemoryDatabase().WithSnapshot();
        Lots = new InMemoryLotRepository(Database);
        Deals = new InMemoryDealRepository(Database);
        DataState = new DataStateProvider(new InMemorySnapshotRunRepository(Database), clock ?? ClockSettings.Snapshot, time ?? TimeProvider.System);
        Statistics = new LotStatisticsService(Deals);
    }

    public InMemoryDatabase Database { get; }

    public InMemoryLotRepository Lots { get; }

    public InMemoryDealRepository Deals { get; }

    public IDataStateProvider DataState { get; }

    public LotStatisticsService Statistics { get; }

    public ListLotsUseCase ListLots => new(Lots, Statistics, DataState);

    public GetLotUseCase GetLot => new(Lots, DataState);

    public EvaluateLotUseCase EvaluateLot => new(Lots, Statistics, DataState);

    public GetOverviewUseCase Overview => new(Lots, Deals, DataState);

    public GetHealthUseCase Health =>
        new(new InMemoryDatabaseHealth(Database), new InMemorySnapshotRunRepository(Database), NullLogger<GetHealthUseCase>.Instance);
}

/// <summary>A clock that reads a fixed instant.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
