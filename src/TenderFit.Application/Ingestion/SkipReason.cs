namespace TenderFit.Application.Ingestion;

/// <summary>Why a raw row was not imported. Values are never guessed: an invalid row is skipped.</summary>
public enum SkipReason
{
    /// <summary>The row is not a JSON object.</summary>
    Malformed,

    /// <summary>No positive source id.</summary>
    MissingId,

    /// <summary>No display number (tenders).</summary>
    MissingDisplayNo,

    /// <summary>No title.</summary>
    MissingTitle,

    /// <summary>A required date is missing or unparseable.</summary>
    MissingDates,

    /// <summary>No buyer name or TIN.</summary>
    MissingCustomer,

    /// <summary>No lot budget (tenders).</summary>
    MissingCost,

    /// <summary>A negative participant count (deals).</summary>
    InvalidParticipants,

    /// <summary>The display number belongs to another tender id already imported.</summary>
    DuplicateDisplayNo,
}
