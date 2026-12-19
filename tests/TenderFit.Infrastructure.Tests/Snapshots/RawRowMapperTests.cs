using System.Text.Json;
using TenderFit.Infrastructure.Snapshots;

namespace TenderFit.Infrastructure.Tests.Snapshots;

public sealed class RawRowMapperTests
{
    // Real rows from snapshot 2026-12-19T11-27-19-883Z (public procurement data), trimmed to the fields used.
    private const string RealTender = """
        {"rn":1,"id":530371,"display_no":"26120012530371","total_count":838,"name":"Umumiy ovqatlanish xizmati ",
         "start_date":"2026-12-14T08:01:11","end_date":"2026-12-21T08:01:11","clarific_date":"2026-12-21T08:01:11",
         "cost":10976400000.0,"seller_name":"\"NAVOIYURAN\" DK","seller_tin":"201204514","region_name":"Навоий вилояти",
         "district_name":"Навоий шаҳри","seller_id":5986,"category_name":null,"currency_id":106,
         "currency_name":"Узбекский сум","currency_code123":"860","currency_codeabc":"UZS","type_id":1}
        """;

    private const string RealDeal = """
        {"deal_date":"2026-12-16T11:47:36","deal_id":180260,"trade_id":521704,"display_no":"26110012521704",
         "start_cost":1505700000.0,"deal_cost":868112000.0,"currency_name":"Сум","participants_count":7,
         "customer_name":"Билим ва малакаларни бахолаш агентлиги","customer_inn":"200626780",
         "provider_name":"BINOKOR SANOAT LOYIHA MCHJ","provider_inn":"306591037",
         "deal_status_name":"Буюртмачи томонидан рад етилган","category_name":"Fargona viloyati uchun mebel"}
        """;

    [Fact]
    public void MapTender_MapsSourceFieldsToDomainNames()
    {
        var record = RawRowMapper.MapTender(Parse(RealTender));

        Assert.NotNull(record);
        Assert.Equal(530371, record.Id);
        Assert.Equal("26120012530371", record.DisplayNo);
        Assert.Equal("Umumiy ovqatlanish xizmati", record.Title); // trimmed
        Assert.Equal("\"NAVOIYURAN\" DK", record.CustomerName);
        Assert.Equal("201204514", record.CustomerTin);
        Assert.Equal(10976400000m, record.EstimatedCost);
        Assert.Equal("UZS", record.CurrencyCode);
        Assert.Equal("Навоий вилояти", record.RegionName);
        Assert.Equal("Навоий шаҳри", record.DistrictName);
        Assert.Equal(1, record.TypeId);
    }

    [Fact]
    public void MapTender_ReadsTashkentLocalTimeAsUtcPlusFive()
    {
        var record = RawRowMapper.MapTender(Parse(RealTender));
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 3, 1, 11, TimeSpan.Zero), record?.EndAt);
        Assert.Equal(TimeSpan.Zero, record?.EndAt?.Offset);
    }

    [Fact]
    public void MapDeal_MapsSourceFieldsToDomainNames()
    {
        var record = RawRowMapper.MapDeal(Parse(RealDeal));

        Assert.NotNull(record);
        Assert.Equal(180260, record.Id);
        Assert.Equal(521704, record.TradeId);
        Assert.Equal("Fargona viloyati uchun mebel", record.Title); // the source's category_name
        Assert.Equal("200626780", record.CustomerTin);
        Assert.Equal("306591037", record.ProviderTin);
        Assert.Equal(1505700000m, record.StartCost);
        Assert.Equal(868112000m, record.DealCost);
        Assert.Equal("Сум", record.CurrencyName);
        Assert.Equal(7, record.ParticipantsCount);
        Assert.Equal("Буюртмачи томонидан рад етилган", record.StatusName);
        Assert.Equal(new DateTimeOffset(2026, 12, 16, 6, 47, 36, TimeSpan.Zero), record.DealAt);
    }

    [Fact]
    public void Map_ReturnsNull_ForANonObjectRow()
    {
        Assert.Null(RawRowMapper.MapTender(Parse("42")));
        Assert.Null(RawRowMapper.MapDeal(Parse("[]")));
    }

    [Fact]
    public void Map_ReadsNumbersFromStrings_AndBlanksAsNull()
    {
        var record = RawRowMapper.MapDeal(Parse("""
            {"deal_id":"177638","trade_id":null,"participants_count":"2","deal_cost":"95.5","provider_inn":"  ","customer_inn":200626780}
            """));

        Assert.Equal(177638, record?.Id);
        Assert.Null(record?.TradeId);
        Assert.Equal(2, record?.ParticipantsCount);
        Assert.Equal(95.5m, record?.DealCost);
        Assert.Null(record?.ProviderTin);
        Assert.Equal("200626780", record?.CustomerTin);
        Assert.Null(record?.Title);
    }

    [Fact]
    public void Map_LeavesUnreadableValuesNull_NeverGuessing()
    {
        var record = RawRowMapper.MapTender(Parse("""{"id":"abc","cost":true,"end_date":"tomorrow","type_id":1.5}"""));
        Assert.Null(record?.Id);
        Assert.Null(record?.EstimatedCost);
        Assert.Null(record?.EndAt);
        Assert.Null(record?.TypeId);
    }

    [Theory]
    [InlineData("2026-12-21T08:01:11", "2026-12-21T03:01:11Z")]
    [InlineData("2026-12-21T08:01:11.5", "2026-12-21T03:01:11.5Z")]
    [InlineData("2026-12-21T08:01:11Z", "2026-12-21T08:01:11Z")]
    [InlineData("2026-12-21T08:01:11+03:00", "2026-12-21T05:01:11Z")]
    public void ParseSourceTime_AssumesTashkentOnlyWithoutOffset(string text, string expectedUtc) =>
        Assert.Equal(DateTimeOffset.Parse(expectedUtc, System.Globalization.CultureInfo.InvariantCulture), RawRowMapper.ParseSourceTime(text));

    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement.Clone();
}
