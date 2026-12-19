namespace TenderFit.Domain.Verdicts;

/// <summary>
/// What a supplier does: categories, regions and the largest contract it can take (UZS).
/// Input validation with field-level messages happens at the API edge; these guards only
/// protect the engine's invariants.
/// </summary>
public sealed record Profile
{
    /// <summary>Creates a profile; throws when an invariant does not hold.</summary>
    public Profile(IReadOnlyList<string> categories, IReadOnlyList<string> regions, decimal maxContractValue)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(regions);
        if (categories.Count == 0)
        {
            throw new ArgumentException("A profile has at least one category.", nameof(categories));
        }

        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxContractValue);

        Categories = categories;
        Regions = regions;
        MaxContractValue = maxContractValue;
    }

    /// <summary>Category ids, in the supplier's order of preference.</summary>
    public IReadOnlyList<string> Categories { get; }

    /// <summary>Region keys; may be empty.</summary>
    public IReadOnlyList<string> Regions { get; }

    /// <summary>Largest contract value the supplier can take, in UZS.</summary>
    public decimal MaxContractValue { get; }
}
