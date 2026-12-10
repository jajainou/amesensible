using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace AmeSensible.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "distribution_points",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    opening_hours = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    contact = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    categories = table.Column<string[]>(type: "text[]", nullable: false),
                    manager_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    manager_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    position_latitude = table.Column<double>(type: "double precision", nullable: false),
                    position_longitude = table.Column<double>(type: "double precision", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_distribution_points", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "intermediary_applications",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    organization_name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    motivation = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    reviewed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    review_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    applicant_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    applicant_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    reviewed_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    reviewed_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_intermediary_applications", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "offers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    title = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    reserved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    distributed_to_soul_in_need_id = table.Column<long>(type: "bigint", nullable: true),
                    distributed_to_need_id = table.Column<long>(type: "bigint", nullable: true),
                    distributed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    donor_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    donor_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    holder_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    holder_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    pickup_latitude = table.Column<double>(type: "double precision", nullable: true),
                    pickup_longitude = table.Column<double>(type: "double precision", nullable: true),
                    public_latitude = table.Column<double>(type: "double precision", nullable: true),
                    public_longitude = table.Column<double>(type: "double precision", nullable: true),
                    reserved_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    reserved_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_offers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "souls_in_need",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    description = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: true),
                    reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    exact_latitude = table.Column<double>(type: "double precision", nullable: false),
                    exact_longitude = table.Column<double>(type: "double precision", nullable: false),
                    public_latitude = table.Column<double>(type: "double precision", nullable: false),
                    public_longitude = table.Column<double>(type: "double precision", nullable: false),
                    reported_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    reported_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_souls_in_need", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "offer_handovers",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    offer_id = table.Column<long>(type: "bigint", nullable: false),
                    from_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    from_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    to_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    to_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_offer_handovers", x => x.id);
                    table.ForeignKey(
                        name: "fk_offer_handovers_offers_offer_id",
                        column: x => x.offer_id,
                        principalTable: "offers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "needs",
                columns: table => new
                {
                    id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    category = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    taken_charge_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fulfilled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fulfilled_with_offer_id = table.Column<long>(type: "bigint", nullable: true),
                    soul_in_need_id = table.Column<long>(type: "bigint", nullable: false),
                    fulfilled_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    fulfilled_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    taken_charge_by_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    taken_charge_by_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_needs", x => x.id);
                    table.ForeignKey(
                        name: "fk_needs_souls_in_need_soul_in_need_id",
                        column: x => x.soul_in_need_id,
                        principalTable: "souls_in_need",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_distribution_points_is_active",
                table: "distribution_points",
                column: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_intermediary_applications_status",
                table: "intermediary_applications",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_needs_soul_in_need_id",
                table: "needs",
                column: "soul_in_need_id");

            migrationBuilder.CreateIndex(
                name: "ix_needs_status",
                table: "needs",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ix_offer_handovers_offer_id",
                table: "offer_handovers",
                column: "offer_id");

            migrationBuilder.CreateIndex(
                name: "ix_offers_status_category",
                table: "offers",
                columns: new[] { "status", "category" });

            migrationBuilder.CreateIndex(
                name: "ix_souls_in_need_status_last_activity_at",
                table: "souls_in_need",
                columns: new[] { "status", "last_activity_at" });

            // EF Core cannot declare indexes on complex type properties: geographic and per-user lookups.
            migrationBuilder.Sql("CREATE INDEX ix_souls_in_need_exact_position ON souls_in_need (exact_latitude, exact_longitude);");
            migrationBuilder.Sql("CREATE INDEX ix_souls_in_need_public_position ON souls_in_need (public_latitude, public_longitude);");
            migrationBuilder.Sql("CREATE INDEX ix_souls_in_need_reported_by_id ON souls_in_need (reported_by_id);");
            migrationBuilder.Sql("CREATE INDEX ix_needs_taken_charge_by_id ON needs (taken_charge_by_id);");
            migrationBuilder.Sql("CREATE INDEX ix_offers_public_position ON offers (public_latitude, public_longitude);");
            migrationBuilder.Sql("CREATE INDEX ix_offers_donor_id ON offers (donor_id);");
            migrationBuilder.Sql("CREATE INDEX ix_offers_holder_id ON offers (holder_id);");
            migrationBuilder.Sql("CREATE INDEX ix_offers_reserved_by_id ON offers (reserved_by_id);");
            migrationBuilder.Sql("CREATE INDEX ix_offer_handovers_from_id ON offer_handovers (from_id);");
            migrationBuilder.Sql("CREATE INDEX ix_offer_handovers_to_id ON offer_handovers (to_id);");
            migrationBuilder.Sql("CREATE INDEX ix_distribution_points_position ON distribution_points (position_latitude, position_longitude);");
            migrationBuilder.Sql("CREATE INDEX ix_distribution_points_manager_id ON distribution_points (manager_id);");
            migrationBuilder.Sql("CREATE INDEX ix_intermediary_applications_applicant_id ON intermediary_applications (applicant_id);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "distribution_points");

            migrationBuilder.DropTable(
                name: "intermediary_applications");

            migrationBuilder.DropTable(
                name: "needs");

            migrationBuilder.DropTable(
                name: "offer_handovers");

            migrationBuilder.DropTable(
                name: "souls_in_need");

            migrationBuilder.DropTable(
                name: "offers");
        }
    }
}
