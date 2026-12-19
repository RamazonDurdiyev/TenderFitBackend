namespace TenderFit.Application.Common;

/// <summary>A look-back window <c>(From, To]</c>: exclusive start, inclusive end.</summary>
public sealed record TimeWindow(DateTimeOffset From, DateTimeOffset To)
{
    /// <summary>The window of <paramref name="months"/> calendar months ending at <paramref name="now"/>.</summary>
    public static TimeWindow MonthsBefore(DateTimeOffset now, int months)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(months);
        return new TimeWindow(now.AddMonths(-months), now);
    }

    /// <summary>Returns whether <paramref name="instant"/> falls inside the window.</summary>
    public bool Contains(DateTimeOffset instant) => instant > From && instant <= To;
}
