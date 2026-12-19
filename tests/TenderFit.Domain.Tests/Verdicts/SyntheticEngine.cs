using TenderFit.Domain.Verdicts;

namespace TenderFit.Domain.Tests.Verdicts;

/// <summary>
/// SYNTHETIC engine inputs. Defaults give six GOOD signals, so each test changes exactly
/// the input it is about.
/// </summary>
internal static class SyntheticEngine
{
    public static readonly DateTimeOffset Now = new(2026, 12, 19, 11, 27, 52, TimeSpan.Zero);

    public static Profile Profile(
        string[]? categories = null,
        string[]? regions = null,
        decimal maxContractValue = 1_000_000_000m) =>
        new(categories ?? ["furniture"], regions ?? ["samarqand"], maxContractValue);

    public static LotFacts Lot(
        string[]? categories = null,
        string? regionKey = "samarqand",
        decimal? cost = 500_000_000m,
        string? currency = "UZS",
        TimeSpan? timeLeft = null) =>
        new(529731, categories ?? ["furniture"], regionKey, cost, currency, Now + (timeLeft ?? TimeSpan.FromDays(10)), "900000001");

    public static SimilarDealsStats Similar(string? category = "furniture", int withParticipants = 20, decimal? median = 2m, int? total = null) =>
        new(category, Thresholds.Competition.WindowMonths, total ?? withParticipants, withParticipants, median, []);

    public static BuyerStats Buyer(int dealCount = 10, int top = 2, int excluded = 0) =>
        new(
            Thresholds.BuyerConcentration.WindowMonths,
            dealCount,
            excluded,
            dealCount == 0 ? null : new TopSupplier("SYNTHETIC MCHJ", "900000100", top),
            []);

    public static LotStats Stats(SimilarDealsStats? similar = null, BuyerStats? buyer = null) =>
        new(similar ?? Similar(), buyer ?? Buyer());

    public static Evaluation Evaluate(
        Profile? profile = null,
        LotFacts? lot = null,
        LotStats? stats = null,
        DateTimeOffset? now = null) =>
        VerdictEngine.Evaluate(profile ?? Profile(), lot ?? Lot(), stats ?? Stats(), now ?? Now);

    public static Signal Signal(this Evaluation evaluation, SignalKey key) =>
        evaluation.Signals.Single(signal => signal.Key == key);
}
