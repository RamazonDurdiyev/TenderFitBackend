namespace TenderFit.Infrastructure.Configuration;

/// <summary>Configuration is missing or invalid; the process must not start.</summary>
public sealed class ConfigurationException(IReadOnlyList<string> errors)
    : Exception("Invalid configuration:" + Environment.NewLine + string.Join(Environment.NewLine, errors.Select(error => "  - " + error)))
{
    /// <summary>Every problem found, one per variable.</summary>
    public IReadOnlyList<string> Errors { get; } = errors;
}
