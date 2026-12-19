namespace TenderFit.Api.Validation;

/// <summary>zod-compatible issue codes, so the web client sees the same vocabulary as its own schemas.</summary>
public static class IssueCodes
{
    /// <summary>Missing, or the wrong type.</summary>
    public const string InvalidType = "invalid_type";

    /// <summary>Below the minimum (number or item count).</summary>
    public const string TooSmall = "too_small";

    /// <summary>Above the maximum (number or item count).</summary>
    public const string TooBig = "too_big";

    /// <summary>Not one of the allowed values.</summary>
    public const string InvalidValue = "invalid_value";

    /// <summary>A value repeated in a list that must not repeat.</summary>
    public const string NotUnique = "not_unique";

    /// <summary>A rule across several fields.</summary>
    public const string Custom = "custom";
}

/// <summary>One invalid input: where, which rule, and a readable message.</summary>
public sealed record ValidationIssue(string Path, string Issue, string Message);

/// <summary>The request failed validation; mapped to 400 <c>VALIDATION_ERROR</c>.</summary>
public sealed class RequestValidationException(IReadOnlyList<ValidationIssue> issues)
    : Exception(issues.Count > 0 ? issues[0].Message : "The request is invalid.")
{
    /// <summary>Every issue found.</summary>
    public IReadOnlyList<ValidationIssue> Issues { get; } = issues;
}

/// <summary><c>:ref</c> is neither an id nor a display number; mapped to 400 <c>INVALID_LOT_REFERENCE</c>.</summary>
public sealed class InvalidLotReferenceException(string? reference)
    : Exception($"'{Truncate(reference)}' is neither a lot id nor a 14-digit display number.")
{
    private static string Truncate(string? value) =>
        value is null ? string.Empty : value.Length <= 40 ? value : value[..40] + "…";
}
