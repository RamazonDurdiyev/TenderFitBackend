using TenderFit.Application.Abstractions;

namespace TenderFit.Application.Common;

/// <summary>
/// Reads the latest snapshot and applies the configured clock. "Now" is always UTC, which
/// is also what PostgreSQL <c>timestamptz</c> parameters require.
/// </summary>
internal sealed class DataStateProvider(
    ISnapshotRunRepository snapshotRuns,
    ClockSettings clock,
    TimeProvider timeProvider) : IDataStateProvider
{
    public async Task<DataState> GetAsync(CancellationToken cancellationToken)
    {
        var snapshot = await snapshotRuns.GetLatestAsync(cancellationToken) ?? throw new NoDataException();
        var now = clock.Mode switch
        {
            ClockMode.Snapshot => snapshot.FetchedAt,
            ClockMode.System => timeProvider.GetUtcNow(),
            ClockMode.Fixed => clock.FixedAt ?? throw new InvalidOperationException("A fixed clock needs an instant."),
            _ => throw new InvalidOperationException($"Unsupported clock mode {clock.Mode}."),
        };

        return new DataState(snapshot.RunId, snapshot.Source, snapshot.FetchedAt, now.ToUniversalTime());
    }
}
