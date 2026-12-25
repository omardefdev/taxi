using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Vehicles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vehicle_types",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    seats = table.Column<int>(type: "integer", nullable: false),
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
                    table.PrimaryKey("pk_vehicle_types", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    plate_form = table.Column<string>(type: "text", nullable: false),
                    vehicle_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    colour = table.Column<string>(type: "text", nullable: false),
                    mark = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    mark_form = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicles", x => x.id);
                    table.ForeignKey(
                        name: "fk_vehicles_service_types_service_type_id",
                        column: x => x.service_type_id,
                        principalSchema: "catalog",
                        principalTable: "service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicles_vehicle_types_vehicle_type_id",
                        column: x => x.vehicle_type_id,
                        principalSchema: "catalog",
                        principalTable: "vehicle_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_types_name_arabic_form",
                schema: "catalog",
                table: "vehicle_types",
                column: "name_arabic_form",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_types_name_english_form",
                schema: "catalog",
                table: "vehicle_types",
                column: "name_english_form",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_plate_form",
                schema: "catalog",
                table: "vehicles",
                column: "plate_form",
                unique: true,
                filter: "is_active");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_service_type_id",
                schema: "catalog",
                table: "vehicles",
                column: "service_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_vehicle_type_id",
                schema: "catalog",
                table: "vehicles",
                column: "vehicle_type_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vehicles",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "vehicle_types",
                schema: "catalog");
        }
    }
}
