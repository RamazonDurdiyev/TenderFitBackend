using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using TenderFit.Api.Contracts;

namespace TenderFit.Api.Errors;

/// <summary>Writes the error envelope.</summary>
internal static class ErrorWriter
{
    public static Task WriteAsync(
        HttpContext context,
        int statusCode,
        ErrorBody body,
        JsonSerializerOptions options,
        CancellationToken cancellationToken)
    {
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        return JsonSerializer.SerializeAsync(context.Response.Body, new ErrorResponse(body), options, cancellationToken);
    }

    /// <summary>Gives the empty 404 and 405 that routing produces the same envelope as every other error.</summary>
    public static async Task WriteStatusCodePageAsync(StatusCodeContext statusCodeContext)
    {
        var context = statusCodeContext.HttpContext;
        var (code, message) = context.Response.StatusCode switch
        {
            StatusCodes.Status404NotFound => (ErrorCodes.NotFound, "No such endpoint."),
            StatusCodes.Status405MethodNotAllowed => (ErrorCodes.MethodNotAllowed, "This endpoint does not support the method."),
            _ => (ErrorCodes.InternalError, "The request could not be completed."),
        };

        var options = context.RequestServices.GetRequiredService<IOptions<JsonOptions>>().Value.SerializerOptions;
        await WriteAsync(context, context.Response.StatusCode, new ErrorBody(code, message, []), options, context.RequestAborted);
    }
}
