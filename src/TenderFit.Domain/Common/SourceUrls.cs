namespace TenderFit.Domain.Common;

/// <summary>
/// Public pages of the source. URLs are derived, never stored: tenders link to their own
/// id, deals link to the lot (trade) they came from.
/// </summary>
public static class SourceUrls
{
    /// <summary>The public web app every snapshot is taken from.</summary>
    public const string Source = "https://etender.uzex.uz";

    /// <summary>Host name of <see cref="Source"/>.</summary>
    public const string Host = "etender.uzex.uz";

    /// <summary>The public lot page for a tender id or a deal's trade id.</summary>
    public static string Lot(long id) => $"{Source}/lot/{id}";
}
