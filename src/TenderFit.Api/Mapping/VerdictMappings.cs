using TenderFit.Api.Contracts;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Lots;
using TenderFit.Application.Lots.EvaluateLot;
using TenderFit.Domain.Localization;
using TenderFit.Domain.Verdicts;

namespace TenderFit.Api.Mapping;

internal static class VerdictMappings
{
    public static VerdictResponse ToResponse(this EvaluateLotResult result) => new(
        result.Lot.ToSummary(result.State.Now),
        result.Evaluation.Verdict.ToDto(),
        result.Evaluation.CompetitionLevel is { } level ? ToDto(level) : null,
        [.. result.Evaluation.Signals.Select(ToDto)],
        ToDto(result.SimilarDeals),
        [.. result.Evaluation.Checklist.Select(item => new ChecklistItemDto(item.Key, item.TextUz, ToDto(item.Scope)))],
        Uz.Text("disclaimer"),
        result.State.ToMeta());

    private static SignalDto ToDto(Signal signal) => new(
        ToDto(signal.Key),
        ToDto(signal.Status),
        signal.ReasonKey,
        signal.ReasonParams,
        signal.ReasonUz,
        new EvidenceDto(
            [.. signal.Evidence.Facts.Select(fact => new EvidenceFactDto(fact.LabelUz, fact.Value))],
            [.. signal.Evidence.Sources.Select(source => new SourceLinkDto(source.LabelUz, source.Url))]),
        signal.SampleSize);

    private static SimilarDealsDto ToDto(SimilarDealsDetail similar) => new(
        similar.Category is { } category ? CommonMappings.ToCategoryRef(category) : null,
        similar.WindowMonths,
        similar.Total,
        [.. similar.Items.Select(ToDto)]);

    private static SimilarDealDto ToDto(DealSummary deal) => new(
        deal.Id,
        deal.Title,
        deal.CustomerName,
        deal.ProviderName,
        deal.StartCost is { } startCost ? new MoneyDto(startCost, deal.Currency) : null,
        deal.DealCost is { } dealCost ? new MoneyDto(dealCost, deal.Currency) : null,
        deal.ParticipantsCount,
        deal.DealAt,
        deal.SourceUrl);

    private static SignalKeyDto ToDto(SignalKey key) => key switch
    {
        SignalKey.Category => SignalKeyDto.Category,
        SignalKey.TimeLeft => SignalKeyDto.TimeLeft,
        SignalKey.Budget => SignalKeyDto.Budget,
        SignalKey.Region => SignalKeyDto.Region,
        SignalKey.Competition => SignalKeyDto.Competition,
        SignalKey.BuyerConcentration => SignalKeyDto.BuyerConcentration,
        _ => throw new ArgumentOutOfRangeException(nameof(key), key, null),
    };

    private static SignalStatusDto ToDto(SignalStatus status) => status switch
    {
        SignalStatus.Good => SignalStatusDto.Good,
        SignalStatus.Warn => SignalStatusDto.Warn,
        SignalStatus.Block => SignalStatusDto.Block,
        SignalStatus.Unknown => SignalStatusDto.Unknown,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null),
    };

    private static CompetitionLevelDto ToDto(CompetitionLevel level) => level switch
    {
        CompetitionLevel.Past => CompetitionLevelDto.Past,
        CompetitionLevel.Orta => CompetitionLevelDto.Orta,
        CompetitionLevel.Yuqori => CompetitionLevelDto.Yuqori,
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };

    private static ChecklistScopeDto ToDto(ChecklistScope scope) => scope switch
    {
        ChecklistScope.General => ChecklistScopeDto.General,
        _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null),
    };
}
