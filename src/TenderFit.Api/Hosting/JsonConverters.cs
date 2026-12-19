using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace TenderFit.Api.Hosting;

/// <summary>Timestamps on the wire are ISO 8601 UTC with milliseconds: <c>2026-12-21T13:23:11.000Z</c>.</summary>
internal sealed class UtcDateTimeOffsetConverter : JsonConverter<DateTimeOffset>
{
    private const string Format = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";

    public override DateTimeOffset Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        DateTimeOffset.Parse(reader.GetString() ?? string.Empty, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);

    public override void Write(Utf8JsonWriter writer, DateTimeOffset value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.UtcDateTime.ToString(Format, CultureInfo.InvariantCulture));
}

/// <summary>
/// Writes decimals without trailing zeros: a <c>numeric(20,2)</c> column reads back as
/// <c>1882100000.00</c>, which goes out as <c>1882100000</c>.
/// </summary>
internal sealed class NormalizedDecimalConverter : JsonConverter<decimal>
{
    // Dividing by 1 with 28 zero decimals removes trailing zeros without changing the value.
    private const decimal One = 1.0000000000000000000000000000m;

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
        writer.WriteNumberValue(value / One);
}
