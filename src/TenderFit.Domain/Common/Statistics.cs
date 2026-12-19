namespace TenderFit.Domain.Common;

/// <summary>Small, exact statistics used by the verdict engine and the overview.</summary>
public static class Statistics
{
    /// <summary>
    /// The median, or <see langword="null"/> for an empty sample. With an even count it is
    /// the mean of the two middle values, so it can be a half (e.g. 2.5).
    /// </summary>
    public static decimal? Median(IReadOnlyCollection<int> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            return null;
        }

        var sorted = values.Order().ToArray();
        var middle = sorted.Length / 2;
        return sorted.Length % 2 == 1
            ? sorted[middle]
            : (sorted[middle - 1] + sorted[middle]) / 2m;
    }
}
