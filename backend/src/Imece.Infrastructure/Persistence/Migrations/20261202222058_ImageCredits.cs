using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Imece.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ImageCredits : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "credit",
                schema: "core",
                table: "stored_files",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "source_url",
                schema: "core",
                table: "stored_files",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "credit",
                schema: "core",
                table: "stored_files");

            migrationBuilder.DropColumn(
                name: "source_url",
                schema: "core",
                table: "stored_files");
        }
    }
}
