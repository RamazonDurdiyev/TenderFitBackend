using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.Application.Lots.GetLot;

/// <summary>A lot and the data state it was read under.</summary>
public sealed record GetLotResult(Tender Lot, DataState State);

/// <summary>Reads one lot by id or display number.</summary>
public sealed class GetLotUseCase(ILotRepository lots, IDataStateProvider dataState)
{
    /// <summary>Returns the lot; throws <see cref="LotNotFoundException"/> when it is not imported.</summary>
    public async Task<GetLotResult> ExecuteAsync(LotReference reference, CancellationToken cancellationToken)
    {
        var state = await dataState.GetAsync(cancellationToken);
        var lot = await lots.FindAsync(reference, cancellationToken) ?? throw new LotNotFoundException(reference);
        return new GetLotResult(lot, state);
    }
}
