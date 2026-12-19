using TenderFit.Domain.Entities;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Application.Lots;

/// <summary>Projects a stored tender onto the facts the verdict engine reads.</summary>
internal static class LotFactsMapper
{
    public static LotFacts From(Tender tender) => new(
        tender.Id,
        tender.Categories,
        tender.RegionKey,
        tender.EstimatedCost,
        tender.Currency,
        tender.EndAt,
        tender.CustomerTin);
}
