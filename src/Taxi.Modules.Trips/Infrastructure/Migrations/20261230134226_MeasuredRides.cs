using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MeasuredRides : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "bridged_gaps",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "cleaned_metres",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "cleaned_points",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "end_received_at",
                schema: "trips",
                table: "trips",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "match_confidence",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "matched_metres",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "measured_method",
                schema: "trips",
                table: "trips",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "trace_points",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "bridged_gaps",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "cleaned_metres",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "cleaned_points",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "end_received_at",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "match_confidence",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "matched_metres",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "measured_method",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "trace_points",
                schema: "trips",
                table: "trips");
        }
    }
}
