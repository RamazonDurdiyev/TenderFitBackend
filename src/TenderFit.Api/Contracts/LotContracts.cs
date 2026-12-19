namespace TenderFit.Api.Contracts;

/// <summary>A listed lot and its verdict badge (null when no profile was sent).</summary>
public sealed record LotListItemDto(LotSummaryDto Lot, VerdictSummaryDto? Verdict);

/// <summary><c>GET /api/lots</c>.</summary>
public sealed record LotListResponse(IReadOnlyList<LotListItemDto> Items, int Page, int PageSize, int Total, MetaDto Meta);

/// <summary>The procurement procedure of a lot.</summary>
public sealed record ProcedureDto(int? TypeId, string TypeUz);

/// <summary>The deposit is not available from the source: always "check on the lot page".</summary>
public sealed record DepositDto(string Status, string MessageUz, string SourceUrl)
{
    /// <summary>The only deposit status today.</summary>
    public const string CheckOnLotPage = "CHECK_ON_LOT_PAGE";
}

/// <summary><c>GET /api/lots/:ref</c>.</summary>
public sealed record LotDetailResponse(LotSummaryDto Lot, ProcedureDto Procedure, DepositDto Deposit, MetaDto Meta);
