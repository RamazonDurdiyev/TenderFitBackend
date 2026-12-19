using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Routing;
using TenderFit.Api.Endpoints;
using TenderFit.Api.Errors;
using TenderFit.Application;
using TenderFit.Infrastructure;
using TenderFit.Infrastructure.Configuration;

namespace TenderFit.Api.Hosting;

/// <summary>Composition root of the API: services and the HTTP pipeline.</summary>
internal static class ApiHostExtensions
{
    public const string CorsPolicy = "web";
    public const string DocsPath = "/api/docs";
    public const string OpenApiDocumentPath = "/api/docs/openapi.json";

    public static WebApplicationBuilder AddTenderFitApi(this WebApplicationBuilder builder, AppSettings settings)
    {
        ConfigureLogging(builder.Logging, settings);

        // Bind to API_PORT unless the host already says where to listen (ASPNETCORE_URLS, --urls).
        if (string.IsNullOrEmpty(builder.Configuration["urls"]))
        {
            builder.WebHost.UseUrls($"http://localhost:{settings.ApiPort}");
        }

        builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);

        var services = builder.Services;
        services.AddSingleton(settings.Clock);
        services.AddApplication();
        if (settings.ConnectionString is { } connectionString)
        {
            services.AddPersistence(connectionString);
        }
        else
        {
            services.AddInMemoryData(settings.SnapshotDirectory);
        }

        services.Configure<JsonOptions>(options =>
        {
            options.SerializerOptions.Converters.Add(new UtcDateTimeOffsetConverter());
            options.SerializerOptions.Converters.Add(new NormalizedDecimalConverter());
        });

        // Binding failures (malformed JSON) throw, so ApiExceptionHandler answers them with the envelope.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true);
        services.AddExceptionHandler<ApiExceptionHandler>();
        services.AddProblemDetails();

        services.AddCors(options => options.AddPolicy(CorsPolicy, policy => policy
            .WithOrigins(settings.WebOrigin)
            .WithMethods(HttpMethods.Get, HttpMethods.Post)
            .WithHeaders("Content-Type", RequestLoggingMiddleware.RequestIdHeader)
            .WithExposedHeaders(RequestLoggingMiddleware.RequestIdHeader)));

        services.AddOpenApi(options => options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "TenderFit API";
            document.Info.Description =
                "Answers \"Bu tenderga kirsam arziydimi?\" for open etender.uzex.uz lots: " +
                "KIR / EHTIYOT_BOL / KIRMA with signals, evidence, sample sizes and source links. " +
                "Every data-dependent response carries meta.dataAsOf and meta.now.";
            return Task.CompletedTask;
        }));

        return builder;
    }

    public static WebApplication UseTenderFitApi(this WebApplication app)
    {
        app.UseMiddleware<RequestLoggingMiddleware>();
        app.UseExceptionHandler();
        app.UseStatusCodePages(ErrorWriter.WriteStatusCodePageAsync);
        app.UseCors(CorsPolicy);

        app.MapOpenApi(OpenApiDocumentPath);
        app.UseSwaggerUI(options =>
        {
            options.RoutePrefix = DocsPath.TrimStart('/');
            options.SwaggerEndpoint(OpenApiDocumentPath, "TenderFit API");
            options.DocumentTitle = "TenderFit API";
        });

        app.MapSystemEndpoints();
        app.MapLotEndpoints();
        return app;
    }

    private static void ConfigureLogging(ILoggingBuilder logging, AppSettings settings)
    {
        logging.ClearProviders();
        logging.AddJsonConsole(options =>
        {
            options.IncludeScopes = true;
            options.UseUtcTimestamp = true;
            options.TimestampFormat = "yyyy-MM-dd'T'HH:mm:ss.fff'Z'";
        });
        logging.SetMinimumLevel(settings.LogLevel);

        // Framework and EF Core chatter (one line per SQL command) only at debug.
        var frameworkLevel = settings.LogLevel <= LogLevel.Debug ? settings.LogLevel : LogLevel.Warning;
        logging.AddFilter("Microsoft", frameworkLevel);
        logging.AddFilter("System", frameworkLevel);
    }
}
