using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Tracking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PointsWithTheirVerdict : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_location_pings_driver_id_received_at",
                schema: "tracking",
                table: "location_pings");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "counts_at",
                schema: "tracking",
                table: "location_pings",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "verdict",
                schema: "tracking",
                table: "location_pings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);

            // The points from before get their moment by the same rule, and the verdict that a point has without the one
            // before it, with the limits that hold until somebody changes a setting. Nobody judged their speed.
            migrationBuilder.Sql(
                """
                UPDATE tracking.location_pings SET
                    counts_at = LEAST(received_at, GREATEST(measured_at, measured_at + (received_at - sent_at))),
                    verdict = CASE
                        WHEN measured_at > GREATEST(sent_at, received_at) + interval '30 seconds' THEN 'Clock'
                        WHEN is_mock THEN 'Mock'
                        WHEN accuracy_metres IS NULL OR accuracy_metres > 50 THEN 'Accuracy'
                        ELSE 'Accepted'
                    END;
                """);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "counts_at",
                schema: "tracking",
                table: "location_pings",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "verdict",
                schema: "tracking",
                table: "location_pings",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_location_pings_driver_id_counts_at",
                schema: "tracking",
                table: "location_pings",
                columns: new[] { "driver_id", "counts_at" },
                descending: new[] { false, true },
                filter: "verdict = 'Accepted'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_location_pings_driver_id_counts_at",
                schema: "tracking",
                table: "location_pings");

            migrationBuilder.DropColumn(
                name: "counts_at",
                schema: "tracking",
                table: "location_pings");

            migrationBuilder.DropColumn(
                name: "verdict",
                schema: "tracking",
                table: "location_pings");

            migrationBuilder.CreateIndex(
                name: "ix_location_pings_driver_id_received_at",
                schema: "tracking",
                table: "location_pings",
                columns: new[] { "driver_id", "received_at" });
        }
    }
}
