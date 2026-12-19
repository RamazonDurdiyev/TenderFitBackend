namespace TenderFit.Domain.Verdicts;

/// <summary>The facts about one lot that the engine reads.</summary>
/// <param name="Id">Source id; also the lot page id.</param>
/// <param name="Categories">Classifier output; empty means unclassified.</param>
/// <param name="RegionKey">Derived region; <see langword="null"/> means unknown.</param>
/// <param name="EstimatedCost">Lot budget in <paramref name="Currency"/>.</param>
/// <param name="Currency">ISO 4217 code, or <see langword="null"/> when unrecognised.</param>
/// <param name="EndAt">Application deadline.</param>
/// <param name="CustomerTin">Buyer TIN.</param>
public sealed record LotFacts(
    long Id,
    IReadOnlyList<string> Categories,
    string? RegionKey,
    decimal? EstimatedCost,
    string? Currency,
    DateTimeOffset EndAt,
    string CustomerTin);
