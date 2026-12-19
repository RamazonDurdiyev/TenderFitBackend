namespace TenderFit.Api.Contracts;

/// <summary>The one error envelope every failed request returns.</summary>
public sealed record ErrorResponse(ErrorBody Error);

/// <summary>A machine-readable code, a readable message and field-level details.</summary>
public sealed record ErrorBody(string Code, string Message, IReadOnlyList<ErrorDetail> Details);

/// <summary>One field problem: the field path and a zod-style issue code (e.g. <c>too_small</c>).</summary>
public sealed record ErrorDetail(string Path, string Issue);

/// <summary>Error codes of the API (spec 8.1).</summary>
public static class ErrorCodes
{
    /// <summary>400: bad query or body.</summary>
    public const string ValidationError = "VALIDATION_ERROR";

    /// <summary>400: <c>:ref</c> is neither an id nor a display number.</summary>
    public const string InvalidLotReference = "INVALID_LOT_REFERENCE";

    /// <summary>404: no such lot in the imported data.</summary>
    public const string LotNotFound = "LOT_NOT_FOUND";

    /// <summary>404: no such route.</summary>
    public const string NotFound = "NOT_FOUND";

    /// <summary>405: the route exists, the method does not.</summary>
    public const string MethodNotAllowed = "METHOD_NOT_ALLOWED";

    /// <summary>503: no snapshot imported yet.</summary>
    public const string NoData = "NO_DATA";

    /// <summary>500: anything else. Details are logged, never returned.</summary>
    public const string InternalError = "INTERNAL_ERROR";
}
