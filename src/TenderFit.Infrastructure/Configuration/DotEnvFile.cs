using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;

namespace TenderFit.Infrastructure.Configuration;

/// <summary>
/// Minimal <c>.env</c> support: <c>KEY=value</c> lines, <c>#</c> comments, optional quotes and
/// <c>export</c> prefix. No interpolation. The file has the LOWEST priority, so real
/// environment variables always win.
/// </summary>
public static class DotEnvFile
{
    /// <summary>File name searched for.</summary>
    public const string FileName = ".env";

    /// <summary>Adds the nearest <c>.env</c> (current directory, then its parents) as the lowest-priority source.</summary>
    public static IConfigurationBuilder AddDotEnvFile(this IConfigurationBuilder builder, string? startDirectory = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        if (Find(startDirectory ?? Directory.GetCurrentDirectory()) is { } path)
        {
            builder.Sources.Insert(0, new MemoryConfigurationSource { InitialData = Parse(File.ReadAllLines(path)) });
        }

        return builder;
    }

    /// <summary>The nearest <c>.env</c> at or above <paramref name="startDirectory"/>, or <see langword="null"/>.</summary>
    public static string? Find(string startDirectory)
    {
        for (var directory = new DirectoryInfo(startDirectory); directory is not null; directory = directory.Parent)
        {
            var candidate = Path.Combine(directory.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>Parses <c>.env</c> lines. Malformed lines (no <c>=</c>) are ignored.</summary>
    public static IReadOnlyDictionary<string, string?> Parse(IEnumerable<string> lines)
    {
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.Ordinal))
            {
                line = line["export ".Length..].TrimStart();
            }

            var separator = line.IndexOf('=', StringComparison.Ordinal);
            if (separator <= 0)
            {
                continue;
            }

            values[line[..separator].Trim()] = Unquote(line[(separator + 1)..].Trim());
        }

        return values;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && (value[0] is '"' or '\'') && value[^1] == value[0] ? value[1..^1] : value;
}
