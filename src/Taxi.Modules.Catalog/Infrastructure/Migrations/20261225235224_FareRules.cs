using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FareRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "fare_rule_versions",
                schema: "catalog",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    zone_id = table.Column<Guid>(type: "uuid", nullable: true),
                    flag_fall = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    price_per_km = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    price_per_minute = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    minimum_fare = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    rounding = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    currency = table.Column<string>(type: "character(3)", nullable: false),
                    effective_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    approval_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    state = table.Column<string>(type: "text", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: true),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    withdrawn_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    withdrawal_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_fare_rule_versions", x => x.id);
                    table.ForeignKey(
                        name: "fk_fare_rule_versions_service_types_service_type_id",
                        column: x => x.service_type_id,
                        principalSchema: "catalog",
                        principalTable: "service_types",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_fare_rule_versions_zones_zone_id",
                        column: x => x.zone_id,
                        principalSchema: "catalog",
                        principalTable: "zones",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_fare_rule_versions_service_type_id_zone_id_effective_from",
                schema: "catalog",
                table: "fare_rule_versions",
                columns: new[] { "service_type_id", "zone_id", "effective_from" },
                unique: true,
                filter: "state = 'Published'")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_fare_rule_versions_service_type_id_zone_id_number",
                schema: "catalog",
                table: "fare_rule_versions",
                columns: new[] { "service_type_id", "zone_id", "number" },
                unique: true,
                filter: "number IS NOT NULL")
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_fare_rule_versions_zone_id",
                schema: "catalog",
                table: "fare_rule_versions",
                column: "zone_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "fare_rule_versions",
                schema: "catalog");
        }
    }
}
