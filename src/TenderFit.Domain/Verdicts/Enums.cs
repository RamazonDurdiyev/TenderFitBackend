namespace TenderFit.Domain.Verdicts;

/// <summary>The six signals, declared in the order the engine always returns them.</summary>
public enum SignalKey
{
    /// <summary>Does the lot's category match the profile?</summary>
    Category,

    /// <summary>How long until applications close?</summary>
    TimeLeft,

    /// <summary>Is the lot's value within the supplier's maximum contract value?</summary>
    Budget,

    /// <summary>Is the lot in one of the supplier's regions?</summary>
    Region,

    /// <summary>How many participants did similar past deals have?</summary>
    Competition,

    /// <summary>How concentrated are the buyer's past deals on one supplier?</summary>
    BuyerConcentration,
}

/// <summary>The status of one signal.</summary>
public enum SignalStatus
{
    /// <summary>Favourable.</summary>
    Good,

    /// <summary>Worth a closer look.</summary>
    Warn,

    /// <summary>Rules the lot out.</summary>
    Block,

    /// <summary>Not enough data to say; never padded or guessed.</summary>
    Unknown,
}

/// <summary>The overall answer to "should I enter this tender?". Display labels live in i18n.</summary>
public enum Verdict
{
    /// <summary>Enter ("KIR").</summary>
    Kir,

    /// <summary>Be careful ("EHTIYOT BO'L").</summary>
    EhtiyotBol,

    /// <summary>Do not enter ("KIRMA").</summary>
    Kirma,
}

/// <summary>Competition level from the median participant count. Never a probability.</summary>
public enum CompetitionLevel
{
    /// <summary>Low: median of 2 or fewer.</summary>
    Past,

    /// <summary>Medium: median above 2, up to 3.</summary>
    Orta,

    /// <summary>High: median above 3.</summary>
    Yuqori,
}

/// <summary>Scope of a checklist item. Every item today is general advice, not lot-specific.</summary>
public enum ChecklistScope
{
    /// <summary>Applies to any lot.</summary>
    General,
}
