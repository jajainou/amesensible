using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FollowTheDonations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "received_at",
                table: "offers",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "registration_number",
                table: "intermediary_applications",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_intermediary_applications_registration_number",
                table: "intermediary_applications",
                column: "registration_number");

            // The offers already received by an intermediary.
            migrationBuilder.Sql("UPDATE offers SET received_at = h.at FROM (SELECT offer_id, max(at) AS at FROM offer_handovers GROUP BY offer_id) h WHERE h.offer_id = offers.id;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_intermediary_applications_registration_number",
                table: "intermediary_applications");

            migrationBuilder.DropColumn(
                name: "received_at",
                table: "offers");

            migrationBuilder.DropColumn(
                name: "registration_number",
                table: "intermediary_applications");
        }
    }
}
