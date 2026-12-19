namespace TenderFit.Domain.Entities;

/// <summary>Invariant checks shared by the entities.</summary>
internal static class Guard
{
    public static string Required(string? value, string name) =>
        string.IsNullOrWhiteSpace(value) ? throw new ArgumentException($"{name} is required.", name) : value;

    public static long PositiveId(long id, string name) =>
        id > 0 ? id : throw new ArgumentOutOfRangeException(name, id, $"{name} must be positive.");

    /// <summary>PostgreSQL <c>timestamptz</c> stores instants; they are always kept in UTC.</summary>
    public static DateTimeOffset Utc(DateTimeOffset value) => value.ToUniversalTime();
}
