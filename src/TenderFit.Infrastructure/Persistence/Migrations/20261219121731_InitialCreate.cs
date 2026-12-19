using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace TenderFit.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "snapshot_runs",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    run_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    fetched_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    imported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    tender_count = table.Column<int>(type: "integer", nullable: false),
                    deal_count = table.Column<int>(type: "integer", nullable: false),
                    skipped_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_snapshot_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "deals",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    trade_id = table.Column<long>(type: "bigint", nullable: true),
                    display_no = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    title = table.Column<string>(type: "text", nullable: false),
                    customer_name = table.Column<string>(type: "text", nullable: false),
                    customer_tin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    provider_name = table.Column<string>(type: "text", nullable: true),
                    provider_tin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    supplier_key = table.Column<string>(type: "text", nullable: true),
                    start_cost = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    deal_cost = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: true),
                    currency = table.Column<string>(type: "char(3)", nullable: true),
                    participants_count = table.Column<int>(type: "integer", nullable: true),
                    deal_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status_raw = table.Column<string>(type: "text", nullable: true),
                    outcome = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    categories = table.Column<string[]>(type: "text[]", nullable: false),
                    snapshot_run_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_deals", x => x.id);
                    table.ForeignKey(
                        name: "fk_deals_snapshot_runs_snapshot_run_id",
                        column: x => x.snapshot_run_id,
                        principalTable: "snapshot_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "tenders",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false),
                    display_no = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    customer_name = table.Column<string>(type: "text", nullable: false),
                    customer_tin = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    estimated_cost = table.Column<decimal>(type: "numeric(20,2)", precision: 20, scale: 2, nullable: false),
                    currency = table.Column<string>(type: "char(3)", nullable: true),
                    start_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    end_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    region_key = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    region_raw = table.Column<string>(type: "text", nullable: true),
                    district_raw = table.Column<string>(type: "text", nullable: true),
                    type_id = table.Column<int>(type: "integer", nullable: true),
                    categories = table.Column<string[]>(type: "text[]", nullable: false),
                    snapshot_run_id = table.Column<int>(type: "integer", nullable: false),
                    first_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_seen_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_tenders", x => x.id);
                    table.ForeignKey(
                        name: "fk_tenders_snapshot_runs_snapshot_run_id",
                        column: x => x.snapshot_run_id,
                        principalTable: "snapshot_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_deals_categories",
                table: "deals",
                column: "categories")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_deals_customer_tin_deal_at",
                table: "deals",
                columns: new[] { "customer_tin", "deal_at" });

            migrationBuilder.CreateIndex(
                name: "ix_deals_deal_at",
                table: "deals",
                column: "deal_at");

            migrationBuilder.CreateIndex(
                name: "ix_deals_snapshot_run_id",
                table: "deals",
                column: "snapshot_run_id");

            migrationBuilder.CreateIndex(
                name: "ix_snapshot_runs_run_id",
                table: "snapshot_runs",
                column: "run_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenders_categories",
                table: "tenders",
                column: "categories")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ix_tenders_customer_tin",
                table: "tenders",
                column: "customer_tin");

            migrationBuilder.CreateIndex(
                name: "ix_tenders_display_no",
                table: "tenders",
                column: "display_no",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tenders_end_at",
                table: "tenders",
                column: "end_at");

            migrationBuilder.CreateIndex(
                name: "ix_tenders_snapshot_run_id",
                table: "tenders",
                column: "snapshot_run_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "deals");

            migrationBuilder.DropTable(
                name: "tenders");

            migrationBuilder.DropTable(
                name: "snapshot_runs");
        }
    }
}
