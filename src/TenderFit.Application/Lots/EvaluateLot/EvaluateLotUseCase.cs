using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Application.Lots.EvaluateLot;

/// <summary>A lot, its evaluation for a profile, and the similar deals behind it.</summary>
public sealed record EvaluateLotResult(Tender Lot, Evaluation Evaluation, SimilarDealsDetail SimilarDeals, DataState State);

/// <summary>Computes the verdict for one lot and one profile. Stateless: nothing is stored.</summary>
public sealed class EvaluateLotUseCase(
    ILotRepository lots,
    LotStatisticsService statistics,
    IDataStateProvider dataState)
{
    /// <summary>Evaluates the lot; throws <see cref="LotNotFoundException"/> when it is not imported.</summary>
    public async Task<EvaluateLotResult> ExecuteAsync(LotReference reference, Profile profile, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(profile);
        var state = await dataState.GetAsync(cancellationToken);
        var lot = await lots.FindAsync(reference, cancellationToken) ?? throw new LotNotFoundException(reference);

        var detail = await statistics.ForLotAsync(lot, profile, state.Now, cancellationToken);
        var evaluation = VerdictEngine.Evaluate(profile, LotFactsMapper.From(lot), detail.Stats, state.Now);
        return new EvaluateLotResult(lot, evaluation, detail.SimilarDeals, state);
    }
}
