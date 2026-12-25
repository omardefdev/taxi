using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ServiceTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "service_types",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    capacity = table.Column<int>(type: "integer", nullable: false),
                    order = table.Column<int>(type: "integer", nullable: false),
                    mode = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false),
                    name_arabic = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    name_english = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    name_arabic_form = table.Column<string>(type: "text", nullable: false),
                    name_english_form = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_service_types", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_service_types_name_arabic_form",
                schema: "catalog",
                table: "service_types",
                column: "name_arabic_form",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_service_types_name_english_form",
                schema: "catalog",
                table: "service_types",
                column: "name_english_form",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "service_types",
                schema: "catalog");
        }
    }
}
