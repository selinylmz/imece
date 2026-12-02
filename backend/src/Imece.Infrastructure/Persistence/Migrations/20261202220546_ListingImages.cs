using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Imece.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ListingImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "image_url",
                schema: "core",
                table: "listings");

            migrationBuilder.AddColumn<Guid[]>(
                name: "image_ids",
                schema: "core",
                table: "listings",
                type: "uuid[]",
                nullable: false,
                defaultValue: new Guid[0]);

            migrationBuilder.CreateTable(
                name: "stored_files",
                schema: "core",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    content_type = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    attached_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_stored_files", x => x.id);
                    table.ForeignKey(
                        name: "fk_stored_files_users_owner_id",
                        column: x => x.owner_id,
                        principalSchema: "core",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_stored_files_created_at",
                schema: "core",
                table: "stored_files",
                column: "created_at",
                filter: "attached_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_stored_files_owner_id_created_at",
                schema: "core",
                table: "stored_files",
                columns: new[] { "owner_id", "created_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "stored_files",
                schema: "core");

            migrationBuilder.DropColumn(
                name: "image_ids",
                schema: "core",
                table: "listings");

            migrationBuilder.AddColumn<string>(
                name: "image_url",
                schema: "core",
                table: "listings",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }
    }
}
