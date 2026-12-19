using Microsoft.AspNetCore.Http.HttpResults;
using TenderFit.Api.Contracts;
using TenderFit.Api.Mapping;
using TenderFit.Application.Health;
using TenderFit.Application.Stats;

namespace TenderFit.Api.Endpoints;

/// <summary>Reference data, statistics and health.</summary>
internal static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/reference", () => TypedResults.Ok(StatsMappings.Reference))
            .WithTags("Reference")
            .WithName("GetReference")
            .WithSummary("Category and region options for the profile screen.");

        app.MapGet("/api/stats/overview", GetOverviewAsync)
            .WithTags("Stats")
            .WithName("GetStatsOverview")
            .WithSummary("Counts of the imported data. Lot counts other than the total refer to open lots.")
            .ProducesErrors(StatusCodes.Status503ServiceUnavailable);

        app.MapGet("/api/health", GetHealthAsync)
            .WithTags("System")
            .WithName("GetHealth")
            .WithSummary("200 when the database answers and a snapshot is imported, otherwise 503.")
            .Produces<HealthResponse>(StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<StatsOverviewResponse>> GetOverviewAsync(
        GetOverviewUseCase useCase,
        CancellationToken cancellationToken)
    {
        var result = await useCase.ExecuteAsync(cancellationToken);
        return TypedResults.Ok(result.ToResponse());
    }

    private static async Task<JsonHttpResult<HealthResponse>> GetHealthAsync(
        GetHealthUseCase useCase,
        CancellationToken cancellationToken)
    {
        var report = await useCase.ExecuteAsync(cancellationToken);
        return TypedResults.Json(
            report.ToResponse(),
            statusCode: report.IsHealthy ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    }
}
