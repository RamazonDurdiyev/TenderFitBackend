using System.Net;
using TenderFit.TestSupport;

namespace TenderFit.Api.Tests;

public sealed class SystemEndpointTests
{
    [Fact]
    public async Task Reference_ListsCategoriesRegionsAndDefaults()
    {
        await using var factory = new ApiFactory();
        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/reference"), HttpStatusCode.OK);

        var furniture = json.GetProperty("categories")[0];
        Assert.Equal("furniture", furniture.Str("id"));
        Assert.Equal("Mebel", furniture.Str("labelUz"));
        Assert.Equal(14, json.GetProperty("regions").GetArrayLength());
        Assert.Equal("toshkent-sh", json.GetProperty("regions")[0].Str("key"));
        Assert.Equal("furniture", json.GetProperty("defaults").Str("category"));
        Assert.Equal("UZS", json.GetProperty("defaults").Str("currency"));
    }

    [Fact]
    public async Task Reference_WorksWithoutData()
    {
        await using var factory = new ApiFactory();
        Assert.Equal(HttpStatusCode.OK, (await factory.CreateClient().GetAsync("/api/reference")).StatusCode);
    }

    [Fact]
    public async Task Health_IsOk_WithDatabaseAndSnapshot()
    {
        await using var factory = new ApiFactory();
        factory.Database.WithSnapshot();

        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/health"), HttpStatusCode.OK);

        Assert.Equal("ok", json.Str("status"));
        Assert.Equal("ok", json.Str("db"));
        Assert.Equal(Synthetic.RunId, json.Str("snapshot"));
    }

    [Fact]
    public async Task Health_Is503_WithoutSnapshot()
    {
        await using var factory = new ApiFactory();
        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/health"), HttpStatusCode.ServiceUnavailable);
        Assert.Equal("ok", json.Str("db"));
    }

    [Fact]
    public async Task Health_Is503_WhenDatabaseDown()
    {
        await using var factory = new ApiFactory();
        factory.Database.WithSnapshot().IsUp = false;

        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/health"), HttpStatusCode.ServiceUnavailable);
        Assert.NotEqual("ok", json.Str("db"));
    }

    [Fact]
    public async Task Overview_MatchesTheContract()
    {
        await using var factory = new ApiFactory();
        factory.Database.WithSnapshot();
        factory.Database.Tenders.AddRange([Synthetic.Tender(1), Synthetic.Tender(2, categories: [], regionKey: null)]);
        factory.Database.Deals.AddRange([Synthetic.Deal(1, participants: 2), Synthetic.Deal(2, participants: 4)]);

        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/stats/overview"), HttpStatusCode.OK);

        Assert.Equal(Synthetic.RunId, json.GetProperty("snapshot").Str("runId"));
        Assert.Equal("2026-12-19T11:27:52.035Z", json.GetProperty("snapshot").Str("fetchedAt"));
        var tenders = json.GetProperty("tenders");
        Assert.Equal(2, tenders.GetProperty("total").GetInt32());
        Assert.Equal(1, tenders.GetProperty("unclassified").GetInt32());
        Assert.Equal(1, tenders.GetProperty("regionUnknown").GetInt32());
        var furnitureDeals = json.GetProperty("deals").GetProperty("byCategory")[0];
        Assert.Equal("furniture", furnitureDeals.GetProperty("category").Str("id"));
        Assert.Equal(2, furnitureDeals.GetProperty("last24Months").GetInt32());
        Assert.Equal("3", furnitureDeals.GetProperty("medianParticipants").GetRawText());
        Assert.Equal("2026-12-19T11:27:52.035Z", json.GetProperty("meta").Str("now"));
    }

    [Fact]
    public async Task Overview_Is503NoData_BeforeAnyImport()
    {
        await using var factory = new ApiFactory();
        await JsonAssert.ErrorAsync(await factory.CreateClient().GetAsync("/api/stats/overview"), HttpStatusCode.ServiceUnavailable, "NO_DATA");
    }

    [Fact]
    public async Task OpenApiDocument_DescribesTheEndpoints()
    {
        await using var factory = new ApiFactory();
        var json = await JsonAssert.ReadAsync(await factory.CreateClient().GetAsync("/api/docs/openapi.json"), HttpStatusCode.OK);

        var paths = json.GetProperty("paths");
        foreach (var path in new[] { "/api/reference", "/api/lots", "/api/lots/{ref}", "/api/lots/{ref}/verdict", "/api/stats/overview", "/api/health" })
        {
            Assert.True(paths.TryGetProperty(path, out _), $"{path} is missing from the OpenAPI document");
        }
    }

    [Fact]
    public async Task SwaggerUi_IsServed()
    {
        await using var factory = new ApiFactory();
        var response = await factory.CreateClient().GetAsync("/api/docs/index.html");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
