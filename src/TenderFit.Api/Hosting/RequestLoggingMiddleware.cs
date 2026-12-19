using System.Diagnostics;
using System.Text.RegularExpressions;

namespace TenderFit.Api.Hosting;

/// <summary>
/// One structured log line per request: request id, route template, status and duration.
/// Bodies are never logged. The request id comes from a well-formed <c>X-Request-Id</c>
/// header or is generated, and is echoed back.
/// </summary>
internal sealed partial class RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
{
    public const string RequestIdHeader = "X-Request-Id";

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = ResolveRequestId(context.Request.Headers[RequestIdHeader].ToString());
        context.TraceIdentifier = requestId;
        context.Response.Headers[RequestIdHeader] = requestId;

        using var scope = logger.BeginScope(new Dictionary<string, object> { ["RequestId"] = requestId });
        var started = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            // The route template ("/api/lots/{ref}") groups requests; the raw path is the fallback.
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? context.Request.Path.Value ?? "/";
            LogRequest(
                context.Request.Method,
                route,
                context.Response.StatusCode,
                Math.Round(Stopwatch.GetElapsedTime(started).TotalMilliseconds, 1));
        }
    }

    private static string ResolveRequestId(string candidate) =>
        SafeRequestId().IsMatch(candidate) ? candidate : Guid.NewGuid().ToString("N");

    [GeneratedRegex("^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex SafeRequestId();

    [LoggerMessage(Level = LogLevel.Information, Message = "{Method} {Route} {StatusCode} {DurationMs} ms")]
    private partial void LogRequest(string method, string route, int statusCode, double durationMs);
}
