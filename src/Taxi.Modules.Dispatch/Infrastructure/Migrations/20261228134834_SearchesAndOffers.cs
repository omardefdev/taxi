using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Dispatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SearchesAndOffers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "kept_answers",
                schema: "dispatch",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    path = table.Column<string>(type: "text", nullable: false),
                    key = table.Column<Guid>(type: "uuid", nullable: false),
                    body_hash = table.Column<byte[]>(type: "bytea", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_kept_answers", x => new { x.account_id, x.path, x.key });
                });

            migrationBuilder.CreateTable(
                name: "searches",
                schema: "dispatch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_version = table.Column<long>(type: "bigint", nullable: false),
                    mode = table.Column<string>(type: "text", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    initial_radius_km = table.Column<int>(type: "integer", nullable: false),
                    offer_seconds = table.Column<int>(type: "integer", nullable: false),
                    broadcast_size = table.Column<int>(type: "integer", nullable: false),
                    search_seconds = table.Column<int>(type: "integer", nullable: false),
                    radius_widenings = table.Column<int>(type: "integer", nullable: false),
                    radius_factor = table.Column<int>(type: "integer", nullable: false),
                    manual_search_seconds = table.Column<int>(type: "integer", nullable: false),
                    widenings = table.Column<int>(type: "integer", nullable: false),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: true),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_searches", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trip_offers",
                schema: "dispatch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    search_id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sent_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    rank = table.Column<int>(type: "integer", nullable: true),
                    arrival_seconds = table.Column<int>(type: "integer", nullable: true),
                    pickup_metres = table.Column<int>(type: "integer", nullable: false),
                    ordering = table.Column<string>(type: "text", nullable: false),
                    radius_metres = table.Column<int>(type: "integer", nullable: false),
                    staff_id = table.Column<Guid>(type: "uuid", nullable: true),
                    result = table.Column<string>(type: "text", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trip_offers", x => x.id);
                    table.ForeignKey(
                        name: "fk_trip_offers_searches_search_id",
                        column: x => x.search_id,
                        principalSchema: "dispatch",
                        principalTable: "searches",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kept_answers_created_at",
                schema: "dispatch",
                table: "kept_answers",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_searches_due_at",
                schema: "dispatch",
                table: "searches",
                column: "due_at",
                filter: "ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_searches_trip_id_running",
                schema: "dispatch",
                table: "searches",
                column: "trip_id",
                unique: true,
                filter: "ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_searches_trip_id_trip_version",
                schema: "dispatch",
                table: "searches",
                columns: new[] { "trip_id", "trip_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trip_offers_driver_id_open",
                schema: "dispatch",
                table: "trip_offers",
                column: "driver_id",
                unique: true,
                filter: "result = 'Open'");

            migrationBuilder.CreateIndex(
                name: "ix_trip_offers_search_id",
                schema: "dispatch",
                table: "trip_offers",
                column: "search_id");

            migrationBuilder.CreateIndex(
                name: "ix_trip_offers_trip_id_driver_id",
                schema: "dispatch",
                table: "trip_offers",
                columns: new[] { "trip_id", "driver_id" });

            migrationBuilder.CreateIndex(
                name: "ix_trip_offers_vehicle_id",
                schema: "dispatch",
                table: "trip_offers",
                column: "vehicle_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "kept_answers",
                schema: "dispatch");

            migrationBuilder.DropTable(
                name: "trip_offers",
                schema: "dispatch");

            migrationBuilder.DropTable(
                name: "searches",
                schema: "dispatch");
        }
    }
}
