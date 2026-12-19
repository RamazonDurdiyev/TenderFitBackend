using TenderFit.Api.Contracts;
using TenderFit.Application.Lots.GetLot;
using TenderFit.Application.Lots.ListLots;
using TenderFit.Domain.Localization;

namespace TenderFit.Api.Mapping;

internal static class LotMappings
{
    public static LotListResponse ToResponse(this ListLotsResult result) => new(
        [.. result.Items.Select(item => new LotListItemDto(
            item.Lot.ToSummary(result.State.Now),
            item.Evaluation?.ToSummary()))],
        result.Page,
        result.PageSize,
        result.Total,
        result.State.ToMeta());

    public static LotDetailResponse ToResponse(this GetLotResult result) => new(
        result.Lot.ToSummary(result.State.Now),
        new ProcedureDto(result.Lot.TypeId, Uz.ProcedureType(result.Lot.TypeId)),
        new DepositDto(DepositDto.CheckOnLotPage, Uz.Text("deposit.checkOnLotPage"), result.Lot.SourceUrl),
        result.State.ToMeta());
}
