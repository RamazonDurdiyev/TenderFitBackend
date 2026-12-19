using System.Text;
using System.Text.RegularExpressions;

namespace TenderFit.Domain.Common;

/// <summary>
/// Canonical form for free text from the source, so that dictionary terms and source
/// values compare equal regardless of script quirks: NFKC, lower case, one apostrophe,
/// <c>ё</c> folded to <c>е</c>, and collapsed whitespace.
/// </summary>
public static partial class TextNormalizer
{
    // Uzbek Latin writes o‘/g‘ and the tutuq belgisi with several look-alike characters.
    private static readonly char[] Apostrophes = ['\u02BB', '\u02BC', '\u2018', '\u2019', '\u0060', '\u00B4'];

    /// <summary>Returns the canonical form, or an empty string for null or blank input.</summary>
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Normalize(NormalizationForm.FormKC).ToLowerInvariant());
        foreach (var apostrophe in Apostrophes)
        {
            builder.Replace(apostrophe, '\'');
        }

        builder.Replace('ё', 'е');
        return Whitespace().Replace(builder.ToString(), " ").Trim();
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
