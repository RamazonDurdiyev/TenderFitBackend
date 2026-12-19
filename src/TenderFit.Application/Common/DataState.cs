namespace TenderFit.Application.Common;

/// <summary>
/// The data every time-dependent answer is computed against: which snapshot, when its data
/// was fetched, and the clock reading used for "now". Returned to clients as <c>meta</c>
/// so a frozen clock is never hidden.
/// </summary>
/// <param name="RunId">Latest imported snapshot.</param>
/// <param name="Source">The site its data comes from.</param>
/// <param name="DataAsOf">When that snapshot was fetched.</param>
/// <param name="Now">The clock used for computations.</param>
public sealed record DataState(string RunId, string Source, DateTimeOffset DataAsOf, DateTimeOffset Now);

/// <summary>Resolves the current <see cref="DataState"/>.</summary>
public interface IDataStateProvider
{
    /// <summary>Returns the current state; throws <see cref="NoDataException"/> when nothing is imported.</summary>
    Task<DataState> GetAsync(CancellationToken cancellationToken);
}
