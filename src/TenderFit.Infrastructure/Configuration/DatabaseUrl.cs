using Npgsql;

namespace TenderFit.Infrastructure.Configuration;

/// <summary>
/// Turns <c>DATABASE_URL</c> into an Npgsql connection string. Accepts the URL form
/// (<c>postgresql://user:password@host:5432/db?sslmode=require</c>) and Npgsql's own
/// <c>Key=Value;</c> form.
/// </summary>
public static class DatabaseUrl
{
    private const int DefaultPort = 5432;

    /// <summary>Returns the connection string, or an error message.</summary>
    public static (string? ConnectionString, string? Error) Parse(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, "DATABASE_URL is required, e.g. postgresql://tenderfit:tenderfit@localhost:5432/tenderfit");
        }

        try
        {
            var builder = value.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase)
                || value.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase)
                    ? FromUrl(value)
                    : new NpgsqlConnectionStringBuilder(value);

            if (string.IsNullOrEmpty(builder.Host) || string.IsNullOrEmpty(builder.Database))
            {
                return (null, "DATABASE_URL must name a host and a database.");
            }

            return (builder.ConnectionString, null);
        }
        catch (Exception exception) when (exception is ArgumentException or FormatException or UriFormatException)
        {
            // The message never echoes the value: it may contain a password.
            return (null, $"DATABASE_URL is not a valid PostgreSQL URL or connection string ({exception.GetType().Name}).");
        }
    }

    private static NpgsqlConnectionStringBuilder FromUrl(string value)
    {
        var uri = new Uri(value);
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.IsDefaultPort || uri.Port <= 0 ? DefaultPort : uri.Port,
            Database = Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')),
        };

        if (uri.UserInfo.Length > 0)
        {
            var separator = uri.UserInfo.IndexOf(':', StringComparison.Ordinal);
            builder.Username = Uri.UnescapeDataString(separator < 0 ? uri.UserInfo : uri.UserInfo[..separator]);
            if (separator >= 0)
            {
                builder.Password = Uri.UnescapeDataString(uri.UserInfo[(separator + 1)..]);
            }
        }

        foreach (var pair in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            builder[Uri.UnescapeDataString(parts[0])] = parts.Length == 2 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return builder;
    }
}
