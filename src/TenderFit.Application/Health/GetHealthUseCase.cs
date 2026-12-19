using Microsoft.Extensions.Logging;
using TenderFit.Application.Abstractions;

namespace TenderFit.Application.Health;

/// <summary>Database and data state.</summary>
/// <param name="DatabaseUp">The database answers.</param>
/// <param name="SnapshotRunId">Latest imported snapshot; <see langword="null"/> when none or the database is down.</param>
public sealed record HealthReport(bool DatabaseUp, string? SnapshotRunId)
{
    /// <summary>Healthy means the database answers and data is imported.</summary>
    public bool IsHealthy => DatabaseUp && SnapshotRunId is not null;
}

/// <summary>Reports whether the API can answer: database reachable and a snapshot imported.</summary>
public sealed partial class GetHealthUseCase(
    IDatabaseHealth database,
    ISnapshotRunRepository snapshotRuns,
    ILogger<GetHealthUseCase> logger)
{
    /// <summary>Checks health. Never throws for an unavailable database: that is a result, not an error.</summary>
    public async Task<HealthReport> ExecuteAsync(CancellationToken cancellationToken)
    {
        if (!await database.CanConnectAsync(cancellationToken))
        {
            return new HealthReport(DatabaseUp: false, SnapshotRunId: null);
        }

        try
        {
            var snapshot = await snapshotRuns.GetLatestAsync(cancellationToken);
            return new HealthReport(DatabaseUp: true, snapshot?.RunId);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Connected but unusable (e.g. migrations not applied): report the database as down.
            LogSnapshotQueryFailed(exception);
            return new HealthReport(DatabaseUp: false, SnapshotRunId: null);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Health check could not read snapshot runs")]
    private partial void LogSnapshotQueryFailed(Exception exception);
}
