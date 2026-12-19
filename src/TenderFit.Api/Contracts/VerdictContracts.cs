using System.Text.Json.Serialization;

namespace TenderFit.Api.Contracts;

/// <summary>
/// The supplier profile (body of <c>POST /api/lots/:ref/verdict</c>). Fields are nullable
/// here so a missing field becomes a VALIDATION_ERROR with a path, not a binding failure.
/// </summary>
/// <param name="Categories">1 to 10 known category ids, no duplicates.</param>
/// <param name="Regions">0 to 14 known region keys, no duplicates.</param>
/// <param name="MaxContractValue">Largest contract value in UZS: above 0, at most 1e13.</param>
public sealed record ProfileRequest(
    IReadOnlyList<string>? Categories,
    IReadOnlyList<string>? Regions,
    decimal? MaxContractValue);

/// <summary>Signal key, as sent on the wire.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SignalKeyDto>))]
public enum SignalKeyDto
{
    /// <summary>Category match.</summary>
    [JsonStringEnumMemberName("category")]
    Category,

    /// <summary>Time left.</summary>
    [JsonStringEnumMemberName("timeLeft")]
    TimeLeft,

    /// <summary>Budget versus maximum contract value.</summary>
    [JsonStringEnumMemberName("budget")]
    Budget,

    /// <summary>Region match.</summary>
    [JsonStringEnumMemberName("region")]
    Region,

    /// <summary>Competition in similar deals.</summary>
    [JsonStringEnumMemberName("competition")]
    Competition,

    /// <summary>Buyer concentration.</summary>
    [JsonStringEnumMemberName("buyerConcentration")]
    BuyerConcentration,
}

/// <summary>Signal status, as sent on the wire.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<SignalStatusDto>))]
public enum SignalStatusDto
{
    /// <summary>Favourable.</summary>
    [JsonStringEnumMemberName("GOOD")]
    Good,

    /// <summary>Worth a closer look.</summary>
    [JsonStringEnumMemberName("WARN")]
    Warn,

    /// <summary>Rules the lot out.</summary>
    [JsonStringEnumMemberName("BLOCK")]
    Block,

    /// <summary>Not enough data.</summary>
    [JsonStringEnumMemberName("UNKNOWN")]
    Unknown,
}

/// <summary>Competition level, as sent on the wire. Never a probability.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<CompetitionLevelDto>))]
public enum CompetitionLevelDto
{
    /// <summary>Low.</summary>
    [JsonStringEnumMemberName("past")]
    Past,

    /// <summary>Medium.</summary>
    [JsonStringEnumMemberName("orta")]
    Orta,

    /// <summary>High.</summary>
    [JsonStringEnumMemberName("yuqori")]
    Yuqori,
}

/// <summary>Checklist scope, as sent on the wire.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ChecklistScopeDto>))]
public enum ChecklistScopeDto
{
    /// <summary>General advice, not lot-specific.</summary>
    [JsonStringEnumMemberName("GENERAL")]
    General,
}

/// <summary>A labelled fact.</summary>
public sealed record EvidenceFactDto(string LabelUz, string Value);

/// <summary>Facts and source links behind a signal.</summary>
public sealed record EvidenceDto(IReadOnlyList<EvidenceFactDto> Facts, IReadOnlyList<SourceLinkDto> Sources);

/// <summary>One evaluated signal.</summary>
/// <param name="Key">Which signal.</param>
/// <param name="Status">Its status.</param>
/// <param name="ReasonKey">i18n key of the reason.</param>
/// <param name="ReasonParams">Placeholder values (strings and numbers).</param>
/// <param name="ReasonUz">The rendered Uzbek reason.</param>
/// <param name="Evidence">Facts and up to 5 source links.</param>
/// <param name="SampleSize">Data size behind a data claim; null when the signal is not one.</param>
public sealed record SignalDto(
    SignalKeyDto Key,
    SignalStatusDto Status,
    string ReasonKey,
    IReadOnlyDictionary<string, object> ReasonParams,
    string ReasonUz,
    EvidenceDto Evidence,
    int? SampleSize);

/// <summary>A similar past deal.</summary>
public sealed record SimilarDealDto(
    long Id,
    string Title,
    string CustomerName,
    string? ProviderName,
    MoneyDto? StartCost,
    MoneyDto? DealCost,
    int? ParticipantsCount,
    DateTimeOffset DealAt,
    string? SourceUrl);

/// <summary>Similar past deals: up to 10 most recent, newest first.</summary>
public sealed record SimilarDealsDto(CategoryRefDto? Category, int WindowMonths, int Total, IReadOnlyList<SimilarDealDto> Items);

/// <summary>A general checklist item.</summary>
public sealed record ChecklistItemDto(string Key, string TextUz, ChecklistScopeDto Scope);

/// <summary><c>POST /api/lots/:ref/verdict</c>.</summary>
public sealed record VerdictResponse(
    LotSummaryDto Lot,
    VerdictDto Verdict,
    CompetitionLevelDto? CompetitionLevel,
    IReadOnlyList<SignalDto> Signals,
    SimilarDealsDto SimilarDeals,
    IReadOnlyList<ChecklistItemDto> Checklist,
    string DisclaimerUz,
    MetaDto Meta);
