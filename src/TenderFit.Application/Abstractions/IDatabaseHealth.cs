namespace TenderFit.Application.Abstractions;

/// <summary>Checks that the database answers.</summary>
public interface IDatabaseHealth
{
    /// <summary>Returns whether a connection can be opened and a query run.</summary>
    Task<bool> CanConnectAsync(CancellationToken cancellationToken);
}
