using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using TenderFit.Application.Ingestion;
using TenderFit.Domain.Common;

namespace TenderFit.Infrastructure.Snapshots;

/// <summary>
/// Maps raw source rows to domain records. This is the ONLY place raw source field names
/// (<c>seller_tin</c>, <c>customer_inn</c>, ...) appear (spec 3.2, 5.2). Values are read
/// leniently (a number may arrive as a string) but never invented: anything unreadable
/// becomes <see langword="null"/> and the importer decides whether the row is valid.
/// </summary>
internal static partial class RawRowMapper
{
    /// <summary>Maps a <c>TradeList</c> row; <see langword="null"/> when the row is not an object.</summary>
    public static TenderRecord? MapTender(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new TenderRecord(
            Id: Int64(row, "id"),
            DisplayNo: Text(row, "display_no"),
            Title: Text(row, "name"),
            CustomerName: Text(row, "seller_name"),
            CustomerTin: Text(row, "seller_tin"),
            EstimatedCost: Decimal(row, "cost"),
            CurrencyCode: Text(row, "currency_codeabc"),
            StartAt: SourceTime(row, "start_date"),
            EndAt: SourceTime(row, "end_date"),
            RegionName: Text(row, "region_name"),
            DistrictName: Text(row, "district_name"),
            TypeId: (int?)Int64(row, "type_id"));
    }

    /// <summary>Maps a <c>DealsList</c> row; <see langword="null"/> when the row is not an object.</summary>
    public static DealRecord? MapDeal(JsonElement row)
    {
        if (row.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        return new DealRecord(
            Id: Int64(row, "deal_id"),
            TradeId: Int64(row, "trade_id"),
            DisplayNo: Text(row, "display_no"),
            // Despite its name, the source's category_name holds the lot title.
            Title: Text(row, "category_name"),
            CustomerName: Text(row, "customer_name"),
            CustomerTin: Text(row, "customer_inn"),
            ProviderName: Text(row, "provider_name"),
            ProviderTin: Text(row, "provider_inn"),
            StartCost: Decimal(row, "start_cost"),
            DealCost: Decimal(row, "deal_cost"),
            CurrencyName: Text(row, "currency_name"),
            ParticipantsCount: (int?)Int64(row, "participants_count"),
            DealAt: SourceTime(row, "deal_date"),
            StatusName: Text(row, "deal_status_name"));
    }

    /// <summary>
    /// Source timestamps are Tashkent local time without an offset (e.g. <c>2026-12-21T08:01:11</c>).
    /// They are read as UTC+05:00 and returned in UTC. A value that already has an offset keeps it.
    /// </summary>
    internal static DateTimeOffset? ParseSourceTime(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        if (HasOffset().IsMatch(text))
        {
            return DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var withOffset)
                ? withOffset.ToUniversalTime()
                : null;
        }

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)
            ? TashkentTime.FromLocal(local).ToUniversalTime()
            : null;
    }

    private static string? Text(JsonElement row, string name)
    {
        if (!row.TryGetProperty(name, out var value))
        {
            return null;
        }

        var text = value.ValueKind switch
        {
            JsonValueKind.String => value.GetString(),
            JsonValueKind.Number => value.GetRawText(),
            _ => null,
        };

        return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static long? Int64(JsonElement row, string name)
    {
        if (!row.TryGetProperty(name, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number)
        {
            if (value.TryGetInt64(out var integer))
            {
                return integer;
            }

            // Whole numbers sometimes arrive with a fraction part (e.g. 7.0).
            return value.TryGetDecimal(out var number) && number == decimal.Truncate(number) && number is >= int.MinValue and <= long.MaxValue
                ? (long)number
                : null;
        }

        return value.ValueKind == JsonValueKind.String
            && long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed)
                ? parsed
                : null;
    }

    private static decimal? Decimal(JsonElement row, string name)
    {
        if (!row.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number when value.TryGetDecimal(out var number) => number,
            JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null,
        };
    }

    private static DateTimeOffset? SourceTime(JsonElement row, string name) => ParseSourceTime(Text(row, name));

    [GeneratedRegex(@"(?:[zZ]|[+-]\d{2}:?\d{2})$")]
    private static partial Regex HasOffset();
}
