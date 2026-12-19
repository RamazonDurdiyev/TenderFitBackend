using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using TenderFit.Application;
using TenderFit.Application.Common;
using TenderFit.Infrastructure.Configuration;
using TenderFit.Infrastructure.Persistence;

namespace TenderFit.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs only when <c>TEST_DATABASE_URL</c> names a PostgreSQL server (CI provides one).
/// Tests never touch the database that URL names: each fixture creates its own throwaway
/// database next to it and drops it afterwards.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public const string Variable = "TEST_DATABASE_URL";

    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)))
        {
            Skip = $"Set {Variable} to run PostgreSQL integration tests.";
        }
    }
}

/// <summary>A migrated, empty throwaway database with the application wired to it.</summary>
public sealed class PostgresDatabase : IAsyncLifetime
{
    private string? _adminConnectionString;
    private string? _databaseName;

    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        var url = Environment.GetEnvironmentVariable(PostgresFactAttribute.Variable);
        if (string.IsNullOrWhiteSpace(url))
        {
            return;
        }

        var (admin, error) = DatabaseUrl.Parse(url);
        _adminConnectionString = admin ?? throw new InvalidOperationException($"{PostgresFactAttribute.Variable}: {error}");
        _databaseName = $"tenderfit_test_{Guid.NewGuid():N}";
        await ExecuteAdminAsync($"CREATE DATABASE \"{_databaseName}\"");

        ConnectionString = new NpgsqlConnectionStringBuilder(_adminConnectionString) { Database = _databaseName, Pooling = false }.ConnectionString;
        await using var scope = Services().CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseMigrator>().MigrateAsync(CancellationToken.None);
    }

    public async Task DisposeAsync()
    {
        if (_databaseName is not null)
        {
            await ExecuteAdminAsync($"DROP DATABASE IF EXISTS \"{_databaseName}\" WITH (FORCE)");
        }
    }

    /// <summary>The application over this database; snapshots are read from <paramref name="snapshotRoot"/>.</summary>
    public ServiceProvider Services(string? snapshotRoot = null, ClockSettings? clock = null)
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(clock ?? ClockSettings.Snapshot)
            .AddApplication()
            .AddIngestion()
            .AddPersistence(ConnectionString);
        if (snapshotRoot is not null)
        {
            services.AddSnapshotFiles(snapshotRoot);
        }

        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = snapshotRoot is not null });
    }

    private async Task ExecuteAdminAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(_adminConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
