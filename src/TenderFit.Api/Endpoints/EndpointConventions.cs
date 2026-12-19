using TenderFit.Api.Contracts;

namespace TenderFit.Api.Endpoints;

internal static class EndpointConventions
{
    /// <summary>Documents the error envelope for the given status codes.</summary>
    public static RouteHandlerBuilder ProducesErrors(this RouteHandlerBuilder builder, params int[] statusCodes)
    {
        foreach (var statusCode in statusCodes)
        {
            builder.Produces<ErrorResponse>(statusCode);
        }

        return builder.Produces<ErrorResponse>(StatusCodes.Status500InternalServerError);
    }
}
