using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VehicleOfADriver : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "vehicle_id",
                schema: "identity",
                table: "drivers",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_drivers_vehicle_id",
                schema: "identity",
                table: "drivers",
                column: "vehicle_id",
                filter: "vehicle_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_drivers_vehicle_id",
                schema: "identity",
                table: "drivers");

            migrationBuilder.DropColumn(
                name: "vehicle_id",
                schema: "identity",
                table: "drivers");
        }
    }
}
