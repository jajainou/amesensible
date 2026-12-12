using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreventDonationAbuse : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "distributed_at_point_id",
                table: "offers",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "loss_note",
                table: "offers",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "loss_reason",
                table: "offers",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "abuse_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    offer_id = table.Column<long>(type: "bigint", nullable: true),
                    distribution_point_id = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    reporter_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reporter_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reviewed_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    reviewed_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    subject_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    subject_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_abuse_reports", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "intermediary_standings",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    custom_allowance = table.Column<int>(type: "integer", nullable: true),
                    suspended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    suspension_reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    last_reservation_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    intermediary_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    intermediary_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    suspended_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    suspended_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_intermediary_standings", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_abuse_reports_status",
                table: "abuse_reports",
                column: "status");

            // One standing per intermediary (two simultaneous first reservations conflict).
            migrationBuilder.Sql("CREATE UNIQUE INDEX ux_intermediary_standings_intermediary_id ON intermediary_standings (intermediary_id);");
            migrationBuilder.Sql("CREATE INDEX ix_abuse_reports_reporter_id ON abuse_reports (reporter_id);");
            // Hourly release of the overdue reservations.
            migrationBuilder.Sql("CREATE INDEX ix_offers_reserved_at ON offers (reserved_at) WHERE status = 'Reserved';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_offers_reserved_at;");

            migrationBuilder.DropTable(
                name: "abuse_reports");

            migrationBuilder.DropTable(
                name: "intermediary_standings");

            migrationBuilder.DropColumn(
                name: "distributed_at_point_id",
                table: "offers");

            migrationBuilder.DropColumn(
                name: "loss_note",
                table: "offers");

            migrationBuilder.DropColumn(
                name: "loss_reason",
                table: "offers");
        }
    }
}
