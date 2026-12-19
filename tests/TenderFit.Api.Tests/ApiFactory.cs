using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TenderFit.Application.Abstractions;
using TenderFit.TestSupport;

namespace TenderFit.Api.Tests;

/// <summary>
/// The real API pipeline (routing, validation, mapping, error handling, CORS, JSON) over
/// the in-memory repositories: no database. The configuration is complete and valid, so
/// startup validation runs as in production.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string WebOrigin = "http://localhost:3000";

    public InMemoryDatabase Database { get; } = new();

    /// <summary>Replaces a service for one test, e.g. a repository that fails.</summary>
    public Action<IServiceCollection>? OverrideServices { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("DATABASE_URL", "postgresql://tenderfit:tenderfit@localhost:5432/tenderfit_unused");
        builder.UseSetting("WEB_ORIGIN", WebOrigin);
        builder.UseSetting("APP_CLOCK", "snapshot");
        builder.UseSetting("LOG_LEVEL", "error");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ISnapshotRunRepository>();
            services.RemoveAll<ILotRepository>();
            services.RemoveAll<IDealRepository>();
            services.RemoveAll<IDatabaseHealth>();
            services.AddSingleton<ISnapshotRunRepository>(new InMemorySnapshotRunRepository(Database));
            services.AddSingleton<ILotRepository>(new InMemoryLotRepository(Database));
            services.AddSingleton<IDealRepository>(new InMemoryDealRepository(Database));
            services.AddSingleton<IDatabaseHealth>(new InMemoryDatabaseHealth(Database));
            OverrideServices?.Invoke(services);
        });
    }
}
