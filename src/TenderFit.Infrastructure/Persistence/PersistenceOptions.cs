using Microsoft.EntityFrameworkCore;

namespace TenderFit.Infrastructure.Persistence;

/// <summary>The single place the database provider is configured.</summary>
internal static class PersistenceOptions
{
    public const string MigrationsHistoryTable = "__ef_migrations_history";

    public static void Configure(DbContextOptionsBuilder builder, string connectionString) =>
        builder.UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable(MigrationsHistoryTable));
}
