using TenderFit.Domain.LotReferences;

namespace TenderFit.Api.Validation;

/// <summary>Parses the <c>:ref</c> route value.</summary>
internal static class LotReferenceParser
{
    /// <summary>Returns the reference or throws <see cref="InvalidLotReferenceException"/>.</summary>
    public static LotReference Parse(string? value) =>
        LotReference.TryParse(value, out var reference) ? reference : throw new InvalidLotReferenceException(value);
}
