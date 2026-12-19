using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;
using TenderFit.Application.Common;
using TenderFit.Infrastructure.Configuration;

namespace TenderFit.Infrastructure.Tests.Configuration;

public sealed class ConfigurationTests
{
    private const string Url = "postgresql://tenderfit:tenderfit@localhost:5432/tenderfit";

    private static IConfiguration Config(params (string Key, string? Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();

    [Fact]
    public void Load_AppliesDefaults()
    {
        var settings = AppSettings.Load(Config(("DATABASE_URL", Url)));

        Assert.Equal(4000, settings.ApiPort);
        Assert.Equal("http://localhost:3000", settings.WebOrigin);
        Assert.Equal(ClockMode.Snapshot, settings.Clock.Mode);
        Assert.Equal(LogLevel.Information, settings.LogLevel);
        Assert.True(Path.IsPathRooted(settings.SnapshotDirectory));
    }

    [Fact]
    public void Load_ReadsEveryVariable()
    {
        var settings = AppSettings.Load(Config(
            ("DATABASE_URL", Url),
            ("API_PORT", "4100"),
            ("WEB_ORIGIN", "https://tenderfit.uz/"),
            ("SNAPSHOT_DIR", "/data/snapshots"),
            ("APP_CLOCK", "2026-12-19T11:27:52.035Z"),
            ("LOG_LEVEL", "warn")));

        Assert.Equal(4100, settings.ApiPort);
        Assert.Equal("https://tenderfit.uz", settings.WebOrigin);
        Assert.Equal(ClockMode.Fixed, settings.Clock.Mode);
        Assert.Equal(new DateTimeOffset(2026, 12, 19, 11, 27, 52, 35, TimeSpan.Zero), settings.Clock.FixedAt);
        Assert.Equal(LogLevel.Warning, settings.LogLevel);
    }

    [Fact]
    public void Load_ReportsEveryProblemAtOnce()
    {
        var exception = Assert.Throws<ConfigurationException>(() => AppSettings.Load(Config(
            ("API_PORT", "99999"),
            ("WEB_ORIGIN", "localhost:3000/app"),
            ("APP_CLOCK", "yesterday"),
            ("LOG_LEVEL", "verbose"))));

        Assert.Equal(5, exception.Errors.Count);
        Assert.Contains(exception.Errors, error => error.StartsWith("DATABASE_URL", StringComparison.Ordinal));
    }

    [Fact]
    public void DatabaseUrl_ConvertsTheUrlForm()
    {
        var (connectionString, error) = DatabaseUrl.Parse("postgresql://user%40x:p%3Ass@db.local:6543/tender_fit?sslmode=require");

        Assert.Null(error);
        var builder = new NpgsqlConnectionStringBuilder(connectionString);
        Assert.Equal("db.local", builder.Host);
        Assert.Equal(6543, builder.Port);
        Assert.Equal("tender_fit", builder.Database);
        Assert.Equal("user@x", builder.Username);
        Assert.Equal("p:ss", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
    }

    [Fact]
    public void DatabaseUrl_DefaultsThePort() =>
        Assert.Equal(5432, new NpgsqlConnectionStringBuilder(DatabaseUrl.Parse("postgres://u:p@localhost/db").ConnectionString).Port);

    [Fact]
    public void DatabaseUrl_AcceptsAKeyValueConnectionString() =>
        Assert.Null(DatabaseUrl.Parse("Host=localhost;Database=tenderfit;Username=tenderfit").Error);

    [Theory]
    [InlineData("postgresql://localhost")]          // no database
    [InlineData("Host=localhost;Nonsense=1")]
    [InlineData("postgresql://u:p@localhost/db?bogus_option=1")]
    public void DatabaseUrl_RejectsInvalidValues_WithoutEchoingThem(string value)
    {
        var (connectionString, error) = DatabaseUrl.Parse(value);
        Assert.Null(connectionString);
        Assert.NotNull(error);
        Assert.DoesNotContain(value, error, StringComparison.Ordinal);
    }

    [Fact]
    public void DotEnv_ParsesCommentsQuotesAndExport()
    {
        var values = DotEnvFile.Parse(
        [
            "# comment",
            "",
            "DATABASE_URL=postgresql://a:b@h/d",
            "export LOG_LEVEL = 'debug'",
            "WEB_ORIGIN=\"http://localhost:3000\"",
            "BROKEN LINE",
        ]);

        Assert.Equal(3, values.Count);
        Assert.Equal("debug", values["LOG_LEVEL"]);
        Assert.Equal("http://localhost:3000", values["WEB_ORIGIN"]);
    }

    [Fact]
    public void DotEnv_HasLowerPriorityThanEnvironmentVariables()
    {
        var directory = Directory.CreateTempSubdirectory("tenderfit-env");
        try
        {
            File.WriteAllLines(Path.Combine(directory.FullName, ".env"), ["API_PORT=1111", "LOG_LEVEL=error"]);
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection([new KeyValuePair<string, string?>("API_PORT", "2222")])
                .AddDotEnvFile(directory.FullName)
                .Build();

            Assert.Equal("2222", configuration["API_PORT"]);
            Assert.Equal("error", configuration["LOG_LEVEL"]);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }
}
