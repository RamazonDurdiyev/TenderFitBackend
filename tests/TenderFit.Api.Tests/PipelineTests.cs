using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TenderFit.Application.Abstractions;
using TenderFit.Application.Common;
using TenderFit.Domain.Entities;
using TenderFit.Domain.LotReferences;

namespace TenderFit.Api.Tests;

public sealed class PipelineTests
{
    [Fact]
    public async Task UnknownRoute_ReturnsTheErrorEnvelope()
    {
        await using var factory = new ApiFactory();
        await JsonAssert.ErrorAsync(await factory.CreateClient().GetAsync("/api/nothing-here"), HttpStatusCode.NotFound, "NOT_FOUND");
    }

    [Fact]
    public async Task WrongMethod_ReturnsTheErrorEnvelope()
    {
        await using var factory = new ApiFactory();
        await JsonAssert.ErrorAsync(await factory.CreateClient().GetAsync("/api/lots/529731/verdict"), HttpStatusCode.MethodNotAllowed, "METHOD_NOT_ALLOWED");
    }

    [Fact]
    public async Task NoData_Returns503_OnDataEndpoints()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();
        await JsonAssert.ErrorAsync(await client.GetAsync("/api/lots"), HttpStatusCode.ServiceUnavailable, "NO_DATA");
        await JsonAssert.ErrorAsync(await client.GetAsync("/api/lots/529731"), HttpStatusCode.ServiceUnavailable, "NO_DATA");
    }

    [Fact]
    public async Task UnexpectedFailure_Returns500_WithoutInternals()
    {
        await using var factory = new ApiFactory
        {
            OverrideServices = services =>
            {
                services.RemoveAll<ILotRepository>();
                services.AddSingleton<ILotRepository, FailingLotRepository>();
            },
        };
        factory.Database.WithSnapshot();

        var response = await factory.CreateClient().GetAsync("/api/lots");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("INTERNAL_ERROR", body, StringComparison.Ordinal);
        Assert.DoesNotContain(FailingLotRepository.Secret, body, StringComparison.Ordinal);
        Assert.DoesNotContain("at TenderFit", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RequestId_IsEchoed_OrGenerated()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/reference");
        request.Headers.Add("X-Request-Id", "req-123");
        var echoed = await client.SendAsync(request);
        var generated = await client.GetAsync("/api/reference");

        Assert.Equal("req-123", echoed.Headers.GetValues("X-Request-Id").Single());
        Assert.False(string.IsNullOrWhiteSpace(generated.Headers.GetValues("X-Request-Id").Single()));
    }

    [Fact]
    public async Task Cors_AllowsOnlyTheWebOrigin()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var allowed = await client.SendAsync(Preflight(ApiFactory.WebOrigin));
        var refused = await client.SendAsync(Preflight("https://evil.example"));

        Assert.Equal(ApiFactory.WebOrigin, allowed.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.False(refused.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/lots/529731/verdict");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "content-type");
        return request;
    }

    private sealed class FailingLotRepository : ILotRepository
    {
        public const string Secret = "connection refused to db-internal-host:5432";

        public Task<PagedResult<Tender>> ListAsync(LotListCriteria criteria, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Secret);

        public Task<Tender?> FindAsync(LotReference reference, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Secret);

        public Task<TenderOverviewData> GetOverviewAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
            throw new InvalidOperationException(Secret);
    }
}
