namespace TenderFit.Domain.Verdicts;

/// <summary>Statistics about a lot's market, computed from past deals before evaluation.</summary>
public sealed record LotStats(SimilarDealsStats SimilarDeals, BuyerStats Buyer);

/// <summary>Similar past deals (same reference category, last 24 months).</summary>
/// <param name="Category">Reference category; <see langword="null"/> when the lot is unclassified.</param>
/// <param name="WindowMonths">Length of the look-back window.</param>
/// <param name="Total">Similar deals in the window, whatever their participant count.</param>
/// <param name="WithParticipants">Those with a known participant count: the sample size.</param>
/// <param name="MedianParticipants">Median participant count of the sample; <see langword="null"/> when empty.</param>
/// <param name="Sources">Up to 5 links to concrete deal lot pages.</param>
public sealed record SimilarDealsStats(
    string? Category,
    int WindowMonths,
    int Total,
    int WithParticipants,
    decimal? MedianParticipants,
    IReadOnlyList<SourceLink> Sources);

/// <summary>The buyer's past deals (last 12 months, rejected deals left out).</summary>
/// <param name="WindowMonths">Length of the look-back window.</param>
/// <param name="DealCount">Deals counted, i.e. with a known supplier: the sample size.</param>
/// <param name="ExcludedCount">Deals left out because they have neither supplier TIN nor name.</param>
/// <param name="TopSupplier">The supplier with the most deals; <see langword="null"/> when none counted.</param>
/// <param name="Sources">Up to 5 links to concrete deal lot pages.</param>
public sealed record BuyerStats(
    int WindowMonths,
    int DealCount,
    int ExcludedCount,
    TopSupplier? TopSupplier,
    IReadOnlyList<SourceLink> Sources);

/// <summary>The buyer's most frequent supplier in the window.</summary>
public sealed record TopSupplier(string Name, string? Tin, int DealCount);
