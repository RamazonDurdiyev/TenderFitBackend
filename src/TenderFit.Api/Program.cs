using TenderFit.Api.Hosting;
using TenderFit.Infrastructure.Configuration;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddDotEnvFile();

AppSettings settings;
try
{
    settings = AppSettings.Load(builder.Configuration);
}
catch (ConfigurationException exception)
{
    // Fail fast: the API never starts on an invalid configuration (spec 4, 10).
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}

var app = builder.AddTenderFitApi(settings).Build();
app.UseTenderFitApi();
await app.RunAsync();
return 0;

/// <summary>Exposed so integration tests can host this app through WebApplicationFactory.</summary>
public partial class Program;
