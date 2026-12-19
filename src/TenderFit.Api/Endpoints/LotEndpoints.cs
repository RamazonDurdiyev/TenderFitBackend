using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using TenderFit.Api.Contracts;
using TenderFit.Api.Mapping;
using TenderFit.Api.Validation;
using TenderFit.Application.Lots.EvaluateLot;
using TenderFit.Application.Lots.GetLot;
using TenderFit.Application.Lots.ListLots;

namespace TenderFit.Api.Endpoints;

/// <summary>Lots: the listing, one lot, and the stateless verdict computation.</summary>
internal static class LotEndpoints
{
    public static IEndpointRouteBuilder MapLotEndpoints(this IEndpointRouteBuilder app)
    {
        var lots = app.MapGroup("/api/lots").WithTags("Lots");

        lots.MapGet(string.Empty, ListAsync)
            .WithName("ListLots")
            .WithSummary("Lists lots, with verdict badges when all three profile parameters are sent.")
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status503ServiceUnavailable);

        lots.MapGet("/{ref}", GetAsync)
            .WithName("GetLot")
            .WithSummary("Returns one lot by numeric id or 14-digit display number.")
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable);

        lots.MapPost("/{ref}/verdict", EvaluateAsync)
            .WithName("EvaluateLot")
            .WithSummary("Computes KIR / EHTIYOT_BOL / KIRMA for a lot and a profile. Stores nothing.")
            .Accepts<ProfileRequest>("application/json")
            .ProducesErrors(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable);

        return app;
    }

    private static async Task<Ok<LotListResponse>> ListAsync(
        HttpRequest request,
        ListLotsUseCase useCase,
        CancellationToken cancellationToken)
    {
        var query = LotListQueryParser.Parse(request.Query);
        var result = await useCase.ExecuteAsync(query, cancellationToken);
        return TypedResults.Ok(result.ToResponse());
    }

    private static async Task<Ok<LotDetailResponse>> GetAsync(
        [FromRoute(Name = "ref")] string reference,
        GetLotUseCase useCase,
        CancellationToken cancellationToken)
    {
        var lotReference = LotReferenceParser.Parse(reference);
        var result = await useCase.ExecuteAsync(lotReference, cancellationToken);
        return TypedResults.Ok(result.ToResponse());
    }

    private static async Task<Ok<VerdictResponse>> EvaluateAsync(
        [FromRoute(Name = "ref")] string reference,
        [FromBody] ProfileRequest? body,
        EvaluateLotUseCase useCase,
        CancellationToken cancellationToken)
    {
        var lotReference = LotReferenceParser.Parse(reference);
        var profile = ProfileRequestValidator.Validate(body);
        var result = await useCase.ExecuteAsync(lotReference, profile, cancellationToken);
        return TypedResults.Ok(result.ToResponse());
    }
}
