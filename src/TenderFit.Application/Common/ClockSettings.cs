namespace TenderFit.Application.Common;

/// <summary>Which clock answers "now" (spec 9).</summary>
public enum ClockMode
{
    /// <summary>Frozen at the latest snapshot's fetch time: the offline demo shows what was open then.</summary>
    Snapshot,

    /// <summary>Real time.</summary>
    System,

    /// <summary>A fixed instant from configuration.</summary>
    Fixed,
}

/// <summary>The configured clock.</summary>
public sealed record ClockSettings
{
    private ClockSettings(ClockMode mode, DateTimeOffset? fixedAt)
    {
        Mode = mode;
        FixedAt = fixedAt;
    }

    /// <summary>The clock mode.</summary>
    public ClockMode Mode { get; }

    /// <summary>The instant, when <see cref="Mode"/> is <see cref="ClockMode.Fixed"/>.</summary>
    public DateTimeOffset? FixedAt { get; }

    /// <summary>Frozen at the snapshot's fetch time.</summary>
    public static ClockSettings Snapshot { get; } = new(ClockMode.Snapshot, null);

    /// <summary>Real time.</summary>
    public static ClockSettings System { get; } = new(ClockMode.System, null);

    /// <summary>A fixed instant.</summary>
    public static ClockSettings Fixed(DateTimeOffset at) => new(ClockMode.Fixed, at.ToUniversalTime());
}
