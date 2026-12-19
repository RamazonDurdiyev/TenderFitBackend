using TenderFit.Api.Hosting;
using TenderFit.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddDotEnvFile();

AppSettings settings;
try
{
    settings = AppSettings.Load(builder.Configuration, requireDatabase: false);
}
catch (ConfigurationException exception)
{
    // Fail fast: the API never starts on an invalid configuration (spec 4, 10).
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}

if (settings.ConnectionString is null && !Directory.Exists(settings.SnapshotDirectory))
{
    // No database and no snapshot: every data request would fail, so refuse to start with the fix.
    await Console.Error.WriteLineAsync(
        $"No DATABASE_URL and no snapshot folder at '{settings.SnapshotDirectory}'. " +
        "Set SNAPSHOT_DIR (env var or .env) to the folder holding the snapshot runs.");
    return 1;
}

var app = builder.AddTenderFitApi(settings).Build();
app.UseTenderFitApi();
app.Lifetime.ApplicationStarted.Register(() =>
    Console.WriteLine(
        $"TenderFit API ready: {string.Join(", ", app.Urls)} (data: {(settings.ConnectionString is null ? "snapshot in memory" : "PostgreSQL")})"));
await app.RunAsync();
return 0;

/// <summary>Exposed so integration tests can host this app through WebApplicationFactory.</summary>
public partial class Program;
