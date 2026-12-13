using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HandoverCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "handover_code",
                table: "offers",
                type: "character varying(6)",
                maxLength: 6,
                nullable: true);

            // The reservations in progress.
            migrationBuilder.Sql("UPDATE offers SET handover_code = lpad(floor(random() * 1000000)::int::text, 6, '0') WHERE status = 'Reserved';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "handover_code",
                table: "offers");
        }
    }
}
