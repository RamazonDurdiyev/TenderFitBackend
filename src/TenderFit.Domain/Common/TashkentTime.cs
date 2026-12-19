namespace TenderFit.Domain.Common;

/// <summary>
/// Uzbekistan time: a fixed UTC+05:00 offset with no daylight saving. A fixed offset is
/// used instead of a time-zone id so results never depend on the host's tz database.
/// </summary>
public static class TashkentTime
{
    /// <summary>The offset of Tashkent local time from UTC.</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(5);

    /// <summary>Converts any instant to Tashkent local time.</summary>
    public static DateTimeOffset ToLocal(DateTimeOffset instant) => instant.ToOffset(Offset);

    /// <summary>Interprets a wall-clock time without an offset as Tashkent local time.</summary>
    public static DateTimeOffset FromLocal(DateTime wallClock) =>
        new(DateTime.SpecifyKind(wallClock, DateTimeKind.Unspecified), Offset);
}
