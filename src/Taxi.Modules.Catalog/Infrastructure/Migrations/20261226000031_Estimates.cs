using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace Taxi.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Estimates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "estimate_requests",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    rider_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_estimate_requests", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estimated_routes",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    rider_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pickup = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    dropoff = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    distance_metres = table.Column<int>(type: "integer", nullable: false),
                    duration_seconds = table.Column<int>(type: "integer", nullable: false),
                    line = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_estimated_routes", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "estimated_fares",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    route_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fare_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fare_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    fare_currency = table.Column<string>(type: "character(3)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_estimated_fares", x => x.id);
                    table.ForeignKey(
                        name: "fk_estimated_fares_estimated_routes_route_id",
                        column: x => x.route_id,
                        principalSchema: "catalog",
                        principalTable: "estimated_routes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_estimated_fares_fare_rule_versions_fare_rule_id",
                        column: x => x.fare_rule_id,
                        principalSchema: "catalog",
                        principalTable: "fare_rule_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_estimated_fares_service_types_service_type_id",
                        column: x => x.service_type_id,
                        principalSchema: "catalog",
                        principalTable: "service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_estimate_requests_rider_id_created_at",
                schema: "catalog",
                table: "estimate_requests",
                columns: new[] { "rider_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_estimated_fares_fare_rule_id",
                schema: "catalog",
                table: "estimated_fares",
                column: "fare_rule_id");

            migrationBuilder.CreateIndex(
                name: "ix_estimated_fares_route_id",
                schema: "catalog",
                table: "estimated_fares",
                column: "route_id");

            migrationBuilder.CreateIndex(
                name: "ix_estimated_fares_service_type_id",
                schema: "catalog",
                table: "estimated_fares",
                column: "service_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_estimated_routes_ends_at",
                schema: "catalog",
                table: "estimated_routes",
                column: "ends_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "estimate_requests",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "estimated_fares",
                schema: "catalog");

            migrationBuilder.DropTable(
                name: "estimated_routes",
                schema: "catalog");
        }
    }
}
