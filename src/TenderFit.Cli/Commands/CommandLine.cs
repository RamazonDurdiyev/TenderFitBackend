using System.Globalization;

namespace TenderFit.Cli.Commands;

/// <summary>Thrown for a malformed command line; the process prints usage and exits with 2.</summary>
internal sealed class UsageException(string message) : Exception(message);

/// <summary>A parsed command line: <c>&lt;command&gt; [--flag] [--option value]</c>.</summary>
internal sealed class CommandLine
{
    private readonly Dictionary<string, string?> _options;

    private CommandLine(string command, Dictionary<string, string?> options)
    {
        Command = command;
        _options = options;
    }

    public string Command { get; }

    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0 || args[0] is "-h" or "--help" or "help")
        {
            return new CommandLine("help", []);
        }

        var options = new Dictionary<string, string?>(StringComparer.Ordinal);
        for (var i = 1; i < args.Count; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal) || arg.Length == 2)
            {
                throw new UsageException($"Unexpected argument '{arg}'.");
            }

            var hasValue = i + 1 < args.Count && !args[i + 1].StartsWith("--", StringComparison.Ordinal);
            options[arg[2..]] = hasValue ? args[++i] : null;
        }

        return new CommandLine(args[0], options);
    }

    /// <summary>Fails on any option the command does not know, so typos never pass silently.</summary>
    public void AllowOnly(params string[] names)
    {
        var unknown = _options.Keys.Except(names, StringComparer.Ordinal).ToArray();
        if (unknown.Length > 0)
        {
            throw new UsageException($"Unknown option(s) for '{Command}': {string.Join(", ", unknown.Select(name => "--" + name))}.");
        }
    }

    public bool Flag(string name) => _options.TryGetValue(name, out var value)
        ? value is null ? true : throw new UsageException($"--{name} takes no value.")
        : false;

    public string? Value(string name) => _options.TryGetValue(name, out var value)
        ? value ?? throw new UsageException($"--{name} needs a value.")
        : null;

    public int PositiveInt(string name, int fallback)
    {
        if (Value(name) is not { } text)
        {
            return fallback;
        }

        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value > 0
            ? value
            : throw new UsageException($"--{name} must be a positive integer.");
    }
}
