using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SilentDrivers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A trip from before gets the default of cfg.trip.attention_no_signal_min. A new one always names its minutes.
            migrationBuilder.AddColumn<int>(
                name: "signal_attention_minutes",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: false,
                defaultValue: 5);
            migrationBuilder.Sql("ALTER TABLE trips.trips ALTER COLUMN signal_attention_minutes DROP DEFAULT;");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "signal_lost_at",
                schema: "trips",
                table: "trips",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "signal_attention_minutes",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "signal_lost_at",
                schema: "trips",
                table: "trips");
        }
    }
}
