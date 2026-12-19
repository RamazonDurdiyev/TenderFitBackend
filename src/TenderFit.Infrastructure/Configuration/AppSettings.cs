using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using TenderFit.Application.Common;

namespace TenderFit.Infrastructure.Configuration;

/// <summary>
/// Every setting, read from environment variables (spec 4) and validated once at startup:
/// a process with an invalid configuration refuses to start. Business thresholds are not
/// here; they are code (<c>Thresholds</c>).
/// </summary>
/// <param name="ConnectionString">PostgreSQL connection string from <c>DATABASE_URL</c>.</param>
/// <param name="ApiPort">HTTP port (<c>API_PORT</c>).</param>
/// <param name="WebOrigin">The only CORS origin (<c>WEB_ORIGIN</c>).</param>
/// <param name="SnapshotDirectory">Import source root (<c>SNAPSHOT_DIR</c>), absolute.</param>
/// <param name="Clock">The clock (<c>APP_CLOCK</c>).</param>
/// <param name="LogLevel">Minimum log level (<c>LOG_LEVEL</c>).</param>
public sealed record AppSettings(
    string? ConnectionString,
    int ApiPort,
    string WebOrigin,
    string SnapshotDirectory,
    ClockSettings Clock,
    LogLevel LogLevel)
{
    /// <summary>Default <c>API_PORT</c>.</summary>
    public const int DefaultApiPort = 4000;

    /// <summary>Default <c>WEB_ORIGIN</c>.</summary>
    public const string DefaultWebOrigin = "http://localhost:3000";

    /// <summary>Default <c>SNAPSHOT_DIR</c>, relative to the working directory.</summary>
    public const string DefaultSnapshotDirectory = "data/snapshots";

    /// <summary>
    /// Reads and validates every setting. Throws <see cref="ConfigurationException"/> listing
    /// all problems at once.
    /// </summary>
    public static AppSettings Load(IConfiguration configuration, bool requireDatabase = true)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        List<string> errors = [];

        // Without a database the API serves the snapshot files from memory (see AddInMemoryData).
        var skipDatabase = !requireDatabase && string.IsNullOrWhiteSpace(configuration["DATABASE_URL"]);
        var (connectionString, databaseError) = skipDatabase ? (null, null) : DatabaseUrl.Parse(configuration["DATABASE_URL"]);
        AddError(errors, databaseError);

        var apiPort = ParsePort(configuration["API_PORT"], errors);
        var webOrigin = ParseOrigin(configuration["WEB_ORIGIN"], errors);
        var snapshotDirectory = Path.GetFullPath(Value(configuration["SNAPSHOT_DIR"]) ?? DefaultSnapshotDirectory);
        var clock = ParseClock(configuration["APP_CLOCK"], errors);
        var logLevel = ParseLogLevel(configuration["LOG_LEVEL"], errors);

        if (errors.Count > 0 || (connectionString is null && !skipDatabase))
        {
            throw new ConfigurationException(errors);
        }

        return new AppSettings(connectionString, apiPort, webOrigin, snapshotDirectory, clock, logLevel);
    }

    /// <summary>Reads <c>SNAPSHOT_DIR</c> alone, for commands that need no database.</summary>
    public static string LoadSnapshotDirectory(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return Path.GetFullPath(Value(configuration["SNAPSHOT_DIR"]) ?? DefaultSnapshotDirectory);
    }

    /// <summary>Reads <c>LOG_LEVEL</c> alone, so logging can be set up before full validation.</summary>
    public static LogLevel LoadLogLevel(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        List<string> ignored = [];
        return ParseLogLevel(configuration["LOG_LEVEL"], ignored);
    }

    internal static ClockSettings ParseClock(string? value, List<string> errors)
    {
        switch (Value(value)?.ToLowerInvariant())
        {
            case null or "snapshot":
                return ClockSettings.Snapshot;
            case "system":
                return ClockSettings.System;
        }

        if (DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var instant))
        {
            return ClockSettings.Fixed(instant);
        }

        errors.Add("APP_CLOCK must be 'snapshot', 'system' or an ISO 8601 timestamp.");
        return ClockSettings.Snapshot;
    }

    private static int ParsePort(string? value, List<string> errors)
    {
        if (Value(value) is not { } text)
        {
            return DefaultApiPort;
        }

        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is >= 1 and <= 65535)
        {
            return port;
        }

        errors.Add("API_PORT must be an integer from 1 to 65535.");
        return DefaultApiPort;
    }

    private static string ParseOrigin(string? value, List<string> errors)
    {
        var text = Value(value) ?? DefaultWebOrigin;
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri)
            && uri.Scheme is "http" or "https"
            && uri.AbsolutePath == "/"
            && uri.Query.Length == 0)
        {
            // CORS compares origins exactly: scheme://host[:port], no trailing slash.
            return uri.GetLeftPart(UriPartial.Authority);
        }

        errors.Add("WEB_ORIGIN must be an http(s) origin such as http://localhost:3000 (no path).");
        return DefaultWebOrigin;
    }

    private static LogLevel ParseLogLevel(string? value, List<string> errors)
    {
        switch (Value(value)?.ToLowerInvariant())
        {
            case null or "info":
                return LogLevel.Information;
            case "debug":
                return LogLevel.Debug;
            case "warn":
                return LogLevel.Warning;
            case "error":
                return LogLevel.Error;
            default:
                errors.Add("LOG_LEVEL must be one of debug, info, warn, error.");
                return LogLevel.Information;
        }
    }

    private static string? Value(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static void AddError(List<string> errors, string? error)
    {
        if (error is not null)
        {
            errors.Add(error);
        }
    }
}
