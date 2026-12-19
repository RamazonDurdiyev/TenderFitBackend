using System.Data.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TenderFit.Application;
using TenderFit.Application.Ingestion;
using TenderFit.Cli.Commands;
using TenderFit.Infrastructure;
using TenderFit.Infrastructure.Configuration;
using TenderFit.Infrastructure.Persistence;

const string Usage = """
    TenderFit offline commands.

    Usage: tenderfit <command> [options]

    Commands:
      migrate                    Apply pending database migrations.
      import                     Import a snapshot into PostgreSQL (idempotent).
        --snapshot <runId|path>    Snapshot to import (default: the latest under SNAPSHOT_DIR).
        --allow-partial            Import a snapshot whose fetch did not complete.
        --dry-run                  Read, verify, validate and report; write nothing.
      classify-review            Print a seeded random sample of classified titles (no database needed).
        --snapshot <runId|path>    Snapshot to read (default: the latest).
        --count <n>                Sample size (default 30).
        --seed <n>                 Random seed (default 20261219).

    Configuration comes from environment variables or a .env file (see .env.example).
    """;

CommandLine commandLine;
try
{
    commandLine = CommandLine.Parse(args);
}
catch (UsageException exception)
{
    await Console.Error.WriteLineAsync(exception.Message + Environment.NewLine + Environment.NewLine + Usage);
    return 2;
}

if (commandLine.Command == "help")
{
    Console.WriteLine(Usage);
    return 0;
}

// Arguments are parsed above, never handed to the host: "--snapshot x" must not become configuration.
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [] });
builder.Configuration.AddDotEnvFile();
builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options => options.SingleLine = true);
builder.Logging.Services.Configure<Microsoft.Extensions.Logging.Console.ConsoleLoggerOptions>(
    options => options.LogToStandardErrorThreshold = LogLevel.Trace);
var logLevel = AppSettings.LoadLogLevel(builder.Configuration);
builder.Logging.SetMinimumLevel(logLevel);
builder.Logging.AddFilter("Microsoft", logLevel <= LogLevel.Debug ? logLevel : LogLevel.Warning);

try
{
    switch (commandLine.Command)
    {
        case "migrate":
            commandLine.AllowOnly();
            return await RunWithDatabaseAsync(async services =>
            {
                var applied = await services.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
                Console.WriteLine(applied.Count == 0
                    ? "Database is up to date."
                    : "Applied migrations: " + string.Join(", ", applied));
            });

        case "import":
            commandLine.AllowOnly("snapshot", "allow-partial", "dry-run");
            var options = new ImportOptions(
                commandLine.Value("snapshot"),
                commandLine.Flag("allow-partial"),
                commandLine.Flag("dry-run"));
            return await RunWithDatabaseAsync(async services =>
            {
                var report = await services.GetRequiredService<ImportSnapshotUseCase>().ExecuteAsync(options, CancellationToken.None);
                ReportPrinter.Print(Console.Out, report);
            });

        case "classify-review":
            commandLine.AllowOnly("snapshot", "count", "seed");
            var snapshot = commandLine.Value("snapshot");
            var count = commandLine.PositiveInt("count", ReviewClassificationUseCase.DefaultCount);
            var seed = commandLine.PositiveInt("seed", ReviewClassificationUseCase.DefaultSeed);
            builder.Services.AddIngestion();
            builder.Services.AddSnapshotFiles(AppSettings.LoadSnapshotDirectory(builder.Configuration));
            using (var host = builder.Build())
            using (var scope = host.Services.CreateScope())
            {
                var review = await scope.ServiceProvider.GetRequiredService<ReviewClassificationUseCase>()
                    .ExecuteAsync(snapshot, count, seed, CancellationToken.None);
                ReportPrinter.Print(Console.Out, review);
            }

            return 0;

        default:
            throw new UsageException($"Unknown command '{commandLine.Command}'.");
    }
}
catch (UsageException exception)
{
    await Console.Error.WriteLineAsync(exception.Message + Environment.NewLine + Environment.NewLine + Usage);
    return 2;
}
catch (Exception exception) when (exception is ConfigurationException or SnapshotException)
{
    await Console.Error.WriteLineAsync(exception.Message);
    return 1;
}
catch (Exception exception) when (FindDatabaseError(exception) is { } databaseError)
{
    // The database is unreachable or refused the work: one readable line, no stack trace.
    // An import is one transaction, so nothing was written.
    await Console.Error.WriteLineAsync($"Database error: {databaseError.Message}");
    return 1;
}

static DbException? FindDatabaseError(Exception? exception)
{
    for (; exception is not null; exception = exception.InnerException)
    {
        if (exception is DbException databaseError)
        {
            return databaseError;
        }
    }

    return null;
}

// Full configuration (DATABASE_URL required), every layer registered, one scope for the command.
async Task<int> RunWithDatabaseAsync(Func<IServiceProvider, Task> command)
{
    var settings = AppSettings.Load(builder.Configuration);
    builder.Services.AddSingleton(settings.Clock);
    builder.Services.AddApplication();
    builder.Services.AddIngestion();
    builder.Services.AddPersistence(settings.ConnectionString ?? throw new InvalidOperationException("DATABASE_URL is required."));
    builder.Services.AddSnapshotFiles(settings.SnapshotDirectory);

    using var host = builder.Build();
    using var scope = host.Services.CreateScope();
    await command(scope.ServiceProvider);
    return 0;
}
