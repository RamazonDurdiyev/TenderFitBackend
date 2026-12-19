using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TenderFit.Infrastructure.Persistence;

namespace TenderFit.Infrastructure.Tests.Persistence;

/// <summary>
/// Runs repository code against the real Npgsql provider WITHOUT a database: opening the
/// connection is suppressed and every command is answered with an empty result (or a
/// count of zero). The SQL is captured, which proves each LINQ query translates, and shows
/// what the server would be asked to run.
/// </summary>
internal sealed class SqlCapture : DbConnectionInterceptor, IDbCommandInterceptor
{
    private readonly List<string> _commands = [];

    public IReadOnlyList<string> Commands => _commands;

    public string Sql => string.Join("\n---\n", _commands);

    public static (TenderFitDbContext Db, SqlCapture Capture) CreateContext()
    {
        var capture = new SqlCapture();
        var builder = new DbContextOptionsBuilder<TenderFitDbContext>();
        PersistenceOptions.Configure(builder, "Host=offline.invalid;Database=tenderfit;Username=tenderfit");
        builder.AddInterceptors(capture);
        return (new TenderFitDbContext(builder.Options), capture);
    }

    public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
        DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(InterceptionResult.Suppress());

    public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result) =>
        InterceptionResult.Suppress();

    public ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        _commands.Add(command.CommandText);
        return ValueTask.FromResult(InterceptionResult<DbDataReader>.SuppressWithResult(EmptyResult(command.CommandText)));
    }

    private static DataTableReader EmptyResult(string sql)
    {
        var table = new DataTable();
        if (sql.StartsWith("SELECT count(*)", StringComparison.OrdinalIgnoreCase))
        {
            table.Columns.Add("count", typeof(int));
            table.Rows.Add(0);
        }

        return table.CreateDataReader();
    }
}
