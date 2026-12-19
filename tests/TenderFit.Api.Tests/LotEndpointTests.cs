using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using TenderFit.TestSupport;

namespace TenderFit.Api.Tests;

public sealed class LotEndpointTests : IAsyncLifetime
{
    private const string ProfileQuery = "profileCategories=furniture&profileRegions=samarqand,toshkent-sh&maxContractValue=1000000000";

    private readonly ApiFactory _factory = new();
    private HttpClient _client = null!; // Set in InitializeAsync, before any test runs.

    public Task InitializeAsync()
    {
        _factory.Database.WithSnapshot();
        _factory.Database.Tenders.AddRange(
        [
            // SYNTHETIC copy of the spec's example lot (8.5).
            Synthetic.Tender(529731, estimatedCost: 1_882_100_000m, endAt: new DateTimeOffset(2026, 12, 21, 13, 23, 11, TimeSpan.Zero)),
            Synthetic.Tender(2, categories: ["medical"], endAt: Synthetic.FetchedAt.AddDays(10)),
            Synthetic.Tender(3, endAt: Synthetic.FetchedAt.AddDays(-1)),
        ]);
        for (var id = 1; id <= 12; id++)
        {
            _factory.Database.Deals.Add(Synthetic.Deal(id, participants: 3, dealAt: Synthetic.FetchedAt.AddDays(-id)));
        }

        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task List_ReturnsOpenLots_WithoutVerdicts_ByDefault()
    {
        var json = await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots"), HttpStatusCode.OK);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(1, json.GetProperty("page").GetInt32());
        Assert.Equal(20, json.GetProperty("pageSize").GetInt32());
        var first = json.GetProperty("items")[0];
        Assert.Equal(529731, first.GetProperty("lot").GetProperty("id").GetInt64());
        Assert.Equal(JsonValueKind.Null, first.GetProperty("verdict").ValueKind);
        Assert.Equal("2026-12-19T11:27:52.035Z", json.GetProperty("meta").Str("dataAsOf"));
    }

    [Fact]
    public async Task List_AddsVerdictBadges_WithAProfile()
    {
        var json = await JsonAssert.ReadAsync(await _client.GetAsync($"/api/lots?{ProfileQuery}"), HttpStatusCode.OK);

        var medical = json.GetProperty("items").EnumerateArray().Single(item => item.GetProperty("lot").GetProperty("id").GetInt64() == 2);
        Assert.Equal("KIRMA", medical.GetProperty("verdict").Str("verdict"));
        var counts = medical.GetProperty("verdict").GetProperty("counts");
        Assert.Equal(["good", "warn", "block", "unknown"], counts.EnumerateObject().Select(property => property.Name));
    }

    [Fact]
    public async Task List_FiltersAndSorts()
    {
        var json = await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots?status=all&category=furniture&sort=budget&pageSize=1&page=2"), HttpStatusCode.OK);

        Assert.Equal(2, json.GetProperty("total").GetInt32());
        Assert.Equal(3, json.GetProperty("items")[0].GetProperty("lot").GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task List_ReturnsAnEmptyPage_With200() =>
        Assert.Equal(0, (await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots?region=xorazm"), HttpStatusCode.OK)).GetProperty("total").GetInt32());

    [Theory]
    [InlineData("pageSize=101", "pageSize", "too_big")]
    [InlineData("pageSize=0", "pageSize", "too_small")]
    [InlineData("page=abc", "page", "invalid_type")]
    [InlineData("status=closed", "status", "invalid_value")]
    [InlineData("sort=title", "sort", "invalid_value")]
    [InlineData("sort=match", "profile", "custom")]
    [InlineData("verdict=KIR", "profile", "custom")]
    [InlineData("verdict=MAYBE", "verdict", "invalid_value")]
    [InlineData("closingInDays=0", "closingInDays", "too_small")]
    [InlineData("closingInDays=91", "closingInDays", "too_big")]
    [InlineData("category=cars", "category", "invalid_value")]
    [InlineData("region=moscow", "region", "invalid_value")]
    [InlineData("page=1&page=2", "page", "invalid_type")]
    [InlineData("profileCategories=furniture&maxContractValue=5", "profile", "custom")]
    [InlineData("profileCategories=furniture&profileRegions=&maxContractValue=0", "maxContractValue", "too_small")]
    [InlineData("profileCategories=furniture,furniture&profileRegions=&maxContractValue=5", "profileCategories.1", "not_unique")]
    public async Task List_RejectsInvalidQueries(string query, string path, string issue)
    {
        var details = await JsonAssert.ErrorAsync(await _client.GetAsync($"/api/lots?{query}"), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.Contains((path, issue), details);
    }

    [Fact]
    public async Task List_AcceptsAProfileWithNoRegions() =>
        await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots?profileCategories=furniture&profileRegions=&maxContractValue=5"), HttpStatusCode.OK);

    [Fact]
    public async Task Get_MatchesTheContract()
    {
        var json = await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots/529731"), HttpStatusCode.OK);

        var lot = json.GetProperty("lot");
        Assert.Equal("26110010529731", lot.Str("displayNo"));
        Assert.Equal("1882100000", lot.GetProperty("budget").GetProperty("amount").GetRawText());
        Assert.Equal("UZS", lot.GetProperty("budget").Str("currency"));
        Assert.Equal("samarqand", lot.GetProperty("region").Str("key"));
        Assert.Equal("Samarqand viloyati", lot.GetProperty("region").Str("nameUz"));
        Assert.Equal("Mebel", lot.GetProperty("categories")[0].Str("labelUz"));
        Assert.Equal("2026-12-21T13:23:11.000Z", lot.Str("endAt"));
        Assert.Equal("2026-12-14T11:27:52.035Z", lot.Str("startAt"));
        var timeLeft = lot.GetProperty("timeLeft");
        Assert.True(timeLeft.GetProperty("isOpen").GetBoolean());
        Assert.Equal(2, timeLeft.GetProperty("days").GetInt32());
        Assert.Equal(1, timeLeft.GetProperty("hours").GetInt32());
        Assert.Equal("https://etender.uzex.uz/lot/529731", lot.Str("sourceUrl"));

        Assert.Equal(1, json.GetProperty("procedure").GetProperty("typeId").GetInt32());
        Assert.Equal("Eng yaxshi takliflarni tanlash", json.GetProperty("procedure").Str("typeUz"));
        Assert.Equal("CHECK_ON_LOT_PAGE", json.GetProperty("deposit").Str("status"));
        Assert.Equal("Lot sahifasida tekshiring", json.GetProperty("deposit").Str("messageUz"));
    }

    [Fact]
    public async Task Get_FindsByDisplayNo() =>
        Assert.Equal(529731, (await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots/26110010529731"), HttpStatusCode.OK))
            .GetProperty("lot").GetProperty("id").GetInt64());

    [Fact]
    public async Task Get_ReportsAClosedLotAsClosed()
    {
        var timeLeft = (await JsonAssert.ReadAsync(await _client.GetAsync("/api/lots/3"), HttpStatusCode.OK)).GetProperty("lot").GetProperty("timeLeft");
        Assert.False(timeLeft.GetProperty("isOpen").GetBoolean());
        Assert.Equal(0, timeLeft.GetProperty("days").GetInt32());
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("0")]
    [InlineData("1234567890123")]
    public async Task Get_RejectsAnInvalidReference(string reference) =>
        await JsonAssert.ErrorAsync(await _client.GetAsync($"/api/lots/{reference}"), HttpStatusCode.BadRequest, "INVALID_LOT_REFERENCE");

    [Fact]
    public async Task Get_Returns404_ForAnUnknownLot() =>
        await JsonAssert.ErrorAsync(await _client.GetAsync("/api/lots/999999"), HttpStatusCode.NotFound, "LOT_NOT_FOUND");

    [Fact]
    public async Task Verdict_MatchesTheContract()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/lots/529731/verdict",
            new { categories = new[] { "furniture" }, regions = new[] { "samarqand", "toshkent-sh" }, maxContractValue = 1_000_000_000 });
        var json = await JsonAssert.ReadAsync(response, HttpStatusCode.OK);

        Assert.Equal("EHTIYOT_BOL", json.Str("verdict"));
        Assert.Equal("orta", json.Str("competitionLevel"));

        var signals = json.GetProperty("signals").EnumerateArray().ToArray();
        Assert.Equal(["category", "timeLeft", "budget", "region", "competition", "buyerConcentration"], signals.Select(signal => signal.Str("key")));

        var budget = signals[2];
        Assert.Equal("WARN", budget.Str("status"));
        Assert.Equal("signal.budget.warn", budget.Str("reasonKey"));
        Assert.Equal("1.88", budget.GetProperty("reasonParams").GetProperty("ratio").GetRawText());
        Assert.Equal("Lot qiymati sizning maksimal shartnoma qiymatingizdan 1,88 baravar katta.", budget.Str("reasonUz"));
        Assert.Equal(JsonValueKind.Null, budget.GetProperty("sampleSize").ValueKind);

        var timeLeft = signals[1];
        Assert.Equal("Tugash vaqti", timeLeft.GetProperty("evidence").GetProperty("facts")[0].Str("labelUz"));
        Assert.Equal("21.12.2026 18:23", timeLeft.GetProperty("evidence").GetProperty("facts")[0].Str("value"));

        var competition = signals[4];
        Assert.Equal(12, competition.GetProperty("sampleSize").GetInt32());
        Assert.Equal("Bitim #1", competition.GetProperty("evidence").GetProperty("sources")[0].Str("labelUz"));

        var similar = json.GetProperty("similarDeals");
        Assert.Equal("furniture", similar.GetProperty("category").Str("id"));
        Assert.Equal(24, similar.GetProperty("windowMonths").GetInt32());
        Assert.Equal(12, similar.GetProperty("total").GetInt32());
        var deal = similar.GetProperty("items")[0];
        Assert.Equal(10, similar.GetProperty("items").GetArrayLength());
        Assert.Equal(1, deal.GetProperty("id").GetInt64());
        Assert.Equal("95000000", deal.GetProperty("dealCost").GetProperty("amount").GetRawText());
        Assert.Equal("https://etender.uzex.uz/lot/500001", deal.Str("sourceUrl"));

        var checklist = json.GetProperty("checklist")[0];
        Assert.Equal("checklist.deposit", checklist.Str("key"));
        Assert.Equal("GENERAL", checklist.Str("scope"));
        Assert.Equal("Bu tavsiya. Yakuniy qaror sizniki.", json.Str("disclaimerUz"));
        Assert.Equal("2026-12-19T11:27:52.035Z", json.GetProperty("meta").Str("now"));
    }

    [Fact]
    public async Task Verdict_NeverReturnsProbabilities()
    {
        var response = await _client.PostAsJsonAsync("/api/lots/529731/verdict", new { categories = new[] { "furniture" }, regions = Array.Empty<string>(), maxContractValue = 5 });
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("probab", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("chance", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ehtimol", body, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("""{"categories":["furniture"],"regions":[],"maxContractValue":0}""", "maxContractValue", "too_small")]
    [InlineData("""{"categories":["furniture"],"regions":[],"maxContractValue":10000000000001}""", "maxContractValue", "too_big")]
    [InlineData("""{"categories":["furniture"],"regions":[]}""", "maxContractValue", "invalid_type")]
    [InlineData("""{"categories":[],"regions":[],"maxContractValue":5}""", "categories", "too_small")]
    [InlineData("""{"categories":["cars"],"regions":[],"maxContractValue":5}""", "categories.0", "invalid_value")]
    [InlineData("""{"categories":["furniture"],"regions":["samarqand","samarqand"],"maxContractValue":5}""", "regions.1", "not_unique")]
    [InlineData("""{"categories":["furniture"],"regions":[],"maxContractValue":"5"}""", "maxContractValue", "invalid_type")]
    [InlineData("""{"categories":"furniture","regions":[],"maxContractValue":5}""", "categories", "invalid_type")]
    [InlineData("""{"categories":["furniture"],""", "", "invalid_type")]
    [InlineData("null", "", "invalid_type")]
    public async Task Verdict_RejectsInvalidProfiles(string body, string path, string issue)
    {
        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        var details = await JsonAssert.ErrorAsync(await _client.PostAsync("/api/lots/529731/verdict", content), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        Assert.Contains((path, issue), details);
    }

    [Fact]
    public async Task Verdict_Returns404_ForAnUnknownLot() =>
        await JsonAssert.ErrorAsync(
            await _client.PostAsJsonAsync("/api/lots/999999/verdict", new { categories = new[] { "furniture" }, regions = Array.Empty<string>(), maxContractValue = 5 }),
            HttpStatusCode.NotFound,
            "LOT_NOT_FOUND");
}
