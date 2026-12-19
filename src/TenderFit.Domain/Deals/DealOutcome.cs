namespace TenderFit.Domain.Deals;

/// <summary>What became of a deal, derived from the source's status text (spec 5.5).</summary>
public enum DealOutcome
{
    /// <summary>The status text is not in the mapping table; the importer reports it.</summary>
    Unknown = 0,

    /// <summary>Protocol formed, accepted by the winner, or executed.</summary>
    Concluded = 1,

    /// <summary>Rejected by the buyer or the winner, or cancelled.</summary>
    Rejected = 2,
}
