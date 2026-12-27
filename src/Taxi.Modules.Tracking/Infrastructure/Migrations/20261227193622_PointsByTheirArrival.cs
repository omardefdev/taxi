using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Tracking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PointsByTheirArrival : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_location_pings_driver_id_received_at",
                schema: "tracking",
                table: "location_pings",
                columns: new[] { "driver_id", "received_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_location_pings_driver_id_received_at",
                schema: "tracking",
                table: "location_pings");
        }
    }
}
