using System.Text.Json.Serialization;

namespace TenderFit.Api.Contracts;

/// <summary>Every time- or data-dependent response carries the data state it was computed under.</summary>
/// <param name="DataAsOf">When the imported snapshot was fetched.</param>
/// <param name="Now">The clock used for computations (frozen in snapshot mode).</param>
public sealed record MetaDto(DateTimeOffset DataAsOf, DateTimeOffset Now);

/// <summary>A money amount in major units, with its ISO 4217 currency (null when unknown).</summary>
public sealed record MoneyDto(decimal Amount, string? Currency);

/// <summary>A region key and its Uzbek name.</summary>
public sealed record RegionRefDto(string Key, string NameUz);

/// <summary>A category id and its Uzbek label.</summary>
public sealed record CategoryRefDto(string Id, string LabelUz);

/// <summary>A link to a public source page.</summary>
public sealed record SourceLinkDto(string LabelUz, string Url);

/// <summary>The buyer of a lot.</summary>
public sealed record CustomerDto(string Name, string Tin);

/// <summary>Whole days and hours left until the deadline, floored, relative to <c>meta.now</c>.</summary>
public sealed record TimeLeftDto(bool IsOpen, int Days, int Hours);

/// <summary>A lot as listed and as shown above its verdict.</summary>
/// <param name="Id">Source id.</param>
/// <param name="DisplayNo">14-digit display number.</param>
/// <param name="Title">Lot title.</param>
/// <param name="Customer">Buyer.</param>
/// <param name="Budget">Lot value.</param>
/// <param name="Region">Derived region; null when unknown.</param>
/// <param name="District">Raw source district text, shown as-is.</param>
/// <param name="Categories">Classifier output; empty means unclassified.</param>
/// <param name="StartAt">Publication time.</param>
/// <param name="EndAt">Application deadline.</param>
/// <param name="TimeLeft">Time left until <paramref name="EndAt"/>.</param>
/// <param name="SourceUrl">The public lot page.</param>
public sealed record LotSummaryDto(
    long Id,
    string DisplayNo,
    string Title,
    CustomerDto Customer,
    MoneyDto Budget,
    RegionRefDto? Region,
    string? District,
    IReadOnlyList<CategoryRefDto> Categories,
    DateTimeOffset StartAt,
    DateTimeOffset EndAt,
    TimeLeftDto TimeLeft,
    string SourceUrl);

/// <summary>The overall verdict, as sent on the wire.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<VerdictDto>))]
public enum VerdictDto
{
    /// <summary>Enter.</summary>
    [JsonStringEnumMemberName("KIR")]
    Kir,

    /// <summary>Be careful.</summary>
    [JsonStringEnumMemberName("EHTIYOT_BOL")]
    EhtiyotBol,

    /// <summary>Do not enter.</summary>
    [JsonStringEnumMemberName("KIRMA")]
    Kirma,
}

/// <summary>How many signals have each status.</summary>
public sealed record SignalCountsDto(int Good, int Warn, int Block, int Unknown);

/// <summary>A verdict badge for a listed lot.</summary>
public sealed record VerdictSummaryDto(VerdictDto Verdict, SignalCountsDto Counts);
