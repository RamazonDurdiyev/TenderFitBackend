using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using TenderFit.Api.Contracts;
using TenderFit.Api.Validation;
using TenderFit.Application.Common;

namespace TenderFit.Api.Errors;

/// <summary>
/// Maps every exception to the error envelope, in one place. Endpoints and use cases throw;
/// they never build error responses. Unexpected exceptions are logged with the request id
/// and answered with a generic 500: no stack trace or internal message leaves the process.
/// </summary>
internal sealed partial class ApiExceptionHandler(
    IOptions<JsonOptions> jsonOptions,
    ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, body) = Map(exception);
        if (status == StatusCodes.Status500InternalServerError)
        {
            LogUnhandled(exception, httpContext.Request.Method, httpContext.Request.Path);
        }

        await ErrorWriter.WriteAsync(httpContext, status, body, jsonOptions.Value.SerializerOptions, cancellationToken);
        return true;
    }

    private static (int Status, ErrorBody Body) Map(Exception exception) => exception switch
    {
        RequestValidationException validation => (
            StatusCodes.Status400BadRequest,
            new ErrorBody(
                ErrorCodes.ValidationError,
                validation.Message,
                [.. validation.Issues.Select(issue => new ErrorDetail(issue.Path, issue.Issue))])),

        BadHttpRequestException badRequest => (
            StatusCodes.Status400BadRequest,
            new ErrorBody(ErrorCodes.ValidationError, "The request body is not valid JSON for this endpoint.", BodyDetails(badRequest))),

        InvalidLotReferenceException invalidReference => (
            StatusCodes.Status400BadRequest,
            new ErrorBody(ErrorCodes.InvalidLotReference, invalidReference.Message, [])),

        LotNotFoundException notFound => (
            StatusCodes.Status404NotFound,
            new ErrorBody(ErrorCodes.LotNotFound, notFound.Message, [])),

        NoDataException noData => (
            StatusCodes.Status503ServiceUnavailable,
            new ErrorBody(ErrorCodes.NoData, noData.Message, [])),

        _ => (
            StatusCodes.Status500InternalServerError,
            new ErrorBody(ErrorCodes.InternalError, "An unexpected error occurred.", [])),
    };

    /// <summary>Points at the offending JSON field when the serializer says which one.</summary>
    private static IReadOnlyList<ErrorDetail> BodyDetails(BadHttpRequestException exception)
    {
        if (exception.InnerException is JsonException { Path: { } path } && path.StartsWith("$.", StringComparison.Ordinal))
        {
            return [new ErrorDetail(path[2..], IssueCodes.InvalidType)];
        }

        return [new ErrorDetail(string.Empty, IssueCodes.InvalidType)];
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception for {Method} {Path}")]
    private partial void LogUnhandled(Exception exception, string method, string path);
}
