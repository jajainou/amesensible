using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ManageSoulsInNeedBetter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_urgent",
                table: "needs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "absence_reports",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    soul_in_need_id = table.Column<long>(type: "bigint", nullable: false),
                    reported_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reported_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_absence_reports", x => x.id);
                    table.ForeignKey(
                        name: "fk_absence_reports_souls_in_need_soul_in_need_id",
                        column: x => x.soul_in_need_id,
                        principalTable: "souls_in_need",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_absence_reports_soul_in_need_id",
                table: "absence_reports",
                column: "soul_in_need_id");

            // Hourly release of the overdue taken charge needs.
            migrationBuilder.Sql("CREATE INDEX ix_needs_taken_charge_at ON needs (taken_charge_at) WHERE status = 'TakenCharge';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_needs_taken_charge_at;");

            migrationBuilder.DropTable(
                name: "absence_reports");

            migrationBuilder.DropColumn(
                name: "is_urgent",
                table: "needs");
        }
    }
}
