using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using TenderFit.Domain.Common;

namespace TenderFit.Domain.LotReferences;

/// <summary>How a lot is referred to: by its numeric source id or by its 14-digit display number.</summary>
public enum LotReferenceKind
{
    /// <summary>The source id, e.g. <c>529731</c>.</summary>
    Id,

    /// <summary>The 14-digit display number, e.g. <c>26110012529731</c>.</summary>
    DisplayNo,
}

/// <summary>
/// A validated reference to a lot. <see cref="TryParse"/> accepts exactly an id or a display
/// number (the API's <c>:ref</c>); <see cref="TryParseInput"/> also accepts a pasted lot URL.
/// </summary>
public readonly record struct LotReference
{
    /// <summary>Length of a display number.</summary>
    public const int DisplayNoLength = 14;

    // Ids are positive and shorter than a display number; 12 digits leaves ample headroom.
    private const int MaxIdLength = 12;

    private LotReference(LotReferenceKind kind, long id, string? displayNo)
    {
        Kind = kind;
        Id = id;
        DisplayNo = displayNo;
    }

    /// <summary>Which form the reference takes.</summary>
    public LotReferenceKind Kind { get; }

    /// <summary>The id when <see cref="Kind"/> is <see cref="LotReferenceKind.Id"/>; otherwise 0.</summary>
    public long Id { get; }

    /// <summary>The display number when <see cref="Kind"/> is <see cref="LotReferenceKind.DisplayNo"/>.</summary>
    public string? DisplayNo { get; }

    /// <summary>A reference by id.</summary>
    public static LotReference ForId(long id) =>
        id > 0 ? new(LotReferenceKind.Id, id, null) : throw new ArgumentOutOfRangeException(nameof(id), id, "A lot id is positive.");

    /// <summary>
    /// Parses an id (1 to 12 digits, positive) or a display number (exactly 14 digits).
    /// Anything else, including signs, spaces and URLs, is rejected.
    /// </summary>
    public static bool TryParse(string? value, out LotReference reference)
    {
        reference = default;
        if (string.IsNullOrEmpty(value) || !value.All(char.IsAsciiDigit))
        {
            return false;
        }

        if (value.Length == DisplayNoLength)
        {
            reference = new LotReference(LotReferenceKind.DisplayNo, 0, value);
            return true;
        }

        if (value.Length <= MaxIdLength
            && long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var id)
            && id > 0)
        {
            reference = new LotReference(LotReferenceKind.Id, id, null);
            return true;
        }

        return false;
    }

    /// <summary>
    /// Parses what a user pastes: an id, a display number, or a lot page URL such as
    /// <c>https://etender.uzex.uz/lot/529731</c> (surrounding spaces and a trailing slash,
    /// query or fragment are tolerated).
    /// </summary>
    public static bool TryParseInput(string? input, out LotReference reference)
    {
        var text = input?.Trim();
        if (TryParse(text, out reference))
        {
            return true;
        }

        return TryGetLotSegment(text, out var segment) && TryParse(segment, out reference);
    }

    /// <inheritdoc />
    public override string ToString() => DisplayNo ?? Id.ToString(CultureInfo.InvariantCulture);

    private static bool TryGetLotSegment(string? text, [NotNullWhen(true)] out string? segment)
    {
        segment = null;
        if (string.IsNullOrEmpty(text))
        {
            return false;
        }

        var withScheme = text.Contains("://", StringComparison.Ordinal) ? text : "https://" + text;
        if (!Uri.TryCreate(withScheme, UriKind.Absolute, out var uri)
            || uri.Scheme is not ("http" or "https")
            || !uri.Host.Equals(SourceUrls.Host, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var parts = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts is not ["lot", var id])
        {
            return false;
        }

        segment = id;
        return true;
    }
}
