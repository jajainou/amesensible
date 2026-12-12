using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IntermediaryCharter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "charter_accepted_at",
                table: "intermediary_standings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "charter_accepted_at",
                table: "intermediary_applications",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "charter_accepted_at",
                table: "intermediary_standings");

            migrationBuilder.DropColumn(
                name: "charter_accepted_at",
                table: "intermediary_applications");
        }
    }
}
