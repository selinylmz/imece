using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Imece.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PreLaunchGrowth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "firm_leads",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    company_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contact_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    city = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    category = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    product_description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    target_unit_price = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: true),
                    needed_by = table.Column<DateOnly>(type: "date", nullable: true),
                    notes = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    admin_note = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    status_changed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    kvkk_version = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    consent_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    utm_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_medium = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_campaign = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    referrer = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_firm_leads", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "landing_visits",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    visitor_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    path = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    visited_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    utm_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_medium = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_campaign = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    referrer = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_landing_visits", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "waitlist_entries",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    phone_number = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    city = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    categories = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    weekly_hours = table.Column<int>(type: "integer", nullable: false),
                    interested_listing_id = table.Column<Guid>(type: "uuid", nullable: true),
                    kvkk_version = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    consent_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    consent_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    phone_verified_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    utm_source = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_medium = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    utm_campaign = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    referrer = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_waitlist_entries", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_firm_leads_status_created_at",
                schema: "core",
                table: "firm_leads",
                columns: new[] { "status", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_firm_leads_utm_source",
                schema: "core",
                table: "firm_leads",
                column: "utm_source");

            migrationBuilder.CreateIndex(
                name: "ix_landing_visits_utm_source",
                schema: "core",
                table: "landing_visits",
                column: "utm_source");

            migrationBuilder.CreateIndex(
                name: "ix_landing_visits_visited_at",
                schema: "core",
                table: "landing_visits",
                column: "visited_at");

            migrationBuilder.CreateIndex(
                name: "ix_landing_visits_visitor_id_visited_at",
                schema: "core",
                table: "landing_visits",
                columns: new[] { "visitor_id", "visited_at" });

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_created_at",
                schema: "core",
                table: "waitlist_entries",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_phone_number",
                schema: "core",
                table: "waitlist_entries",
                column: "phone_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_waitlist_entries_utm_source",
                schema: "core",
                table: "waitlist_entries",
                column: "utm_source");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "firm_leads",
                schema: "core");

            migrationBuilder.DropTable(
                name: "landing_visits",
                schema: "core");

            migrationBuilder.DropTable(
                name: "waitlist_entries",
                schema: "core");
        }
    }
}
