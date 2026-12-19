using TenderFit.Domain.LotReferences;

namespace TenderFit.Application.Common;

/// <summary>No snapshot has been imported yet, so there is nothing to answer from.</summary>
public sealed class NoDataException()
    : Exception("No snapshot has been imported yet. Run the import command first.");

/// <summary>The referenced lot is not in the imported data.</summary>
public sealed class LotNotFoundException(LotReference reference)
    : Exception($"Lot '{reference}' is not in the imported data.")
{
    /// <summary>The reference that was looked up.</summary>
    public LotReference Reference { get; } = reference;
}
