using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using TenderFit.Domain.Entities;
using TenderFit.Infrastructure.Persistence;

namespace TenderFit.Infrastructure.Tests.Persistence;

public sealed class ModelTests
{
    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var db = SqlCapture.CreateContext().Db;
        Assert.False(db.Database.HasPendingModelChanges(), "The model changed: add a migration.");
        Assert.NotEmpty(db.Database.GetMigrations());
    }

    [Fact]
    public void Model_UsesSnakeCaseTablesAndColumns()
    {
        using var db = SqlCapture.CreateContext().Db;
        foreach (var entity in db.Model.GetEntityTypes())
        {
            Assert.Matches("^[a-z_]+$", entity.GetTableName());
            foreach (var property in entity.GetProperties())
            {
                Assert.Matches("^[a-z_]+$", property.GetColumnName());
            }
        }

        Assert.Equal("snapshot_runs", db.Model.FindEntityType(typeof(SnapshotRun))?.GetTableName());
        Assert.Equal("estimated_cost", db.Model.FindEntityType(typeof(Tender))?.FindProperty(nameof(Tender.EstimatedCost))?.GetColumnName());
    }

    [Fact]
    public void Model_HasTheSpecIndexes()
    {
        using var db = SqlCapture.CreateContext().Db;
        var tenderIndexes = IndexNames(db, typeof(Tender));
        var dealIndexes = IndexNames(db, typeof(Deal));

        Assert.Contains("ix_tenders_end_at", tenderIndexes);
        Assert.Contains("ix_tenders_categories", tenderIndexes);
        Assert.Contains("ix_tenders_customer_tin", tenderIndexes);
        Assert.Contains("ix_tenders_display_no", tenderIndexes);
        Assert.Contains("ix_deals_deal_at", dealIndexes);
        Assert.Contains("ix_deals_categories", dealIndexes);
        Assert.Contains("ix_deals_customer_tin_deal_at", dealIndexes);
    }

    [Fact]
    public void Model_StoresMoneyAsNumeric_AndOutcomeAsText()
    {
        using var db = SqlCapture.CreateContext().Db;
        var deal = db.Model.FindEntityType(typeof(Deal));
        Assert.Equal("numeric(20,2)", deal?.FindProperty(nameof(Deal.DealCost))?.GetColumnType());
        Assert.Equal("character varying(16)", deal?.FindProperty(nameof(Deal.Outcome))?.GetColumnType());
        Assert.Null(deal?.FindProperty(nameof(Deal.SourceUrl)));
    }

    [Fact]
    public void Model_UsesItsOwnMigrationsHistoryTable()
    {
        using var db = SqlCapture.CreateContext().Db;
        var history = db.GetInfrastructure().GetRequiredService<IHistoryRepository>();
        Assert.Contains(PersistenceOptions.MigrationsHistoryTable, history.GetCreateIfNotExistsScript(), StringComparison.Ordinal);
    }

    [Fact]
    public void SnakeCase_ConvertsPascalCase()
    {
        Assert.Equal("participants_count", SnakeCaseNaming.ToSnakeCase("ParticipantsCount"));
        Assert.Equal("customer_tin", SnakeCaseNaming.ToSnakeCase("CustomerTin"));
        Assert.Equal("id", SnakeCaseNaming.ToSnakeCase("Id"));
    }

    private static string[] IndexNames(DbContext db, Type type) =>
        [.. db.Model.FindEntityType(type)!.GetIndexes().Select(index => index.GetDatabaseName() ?? string.Empty)];
}
