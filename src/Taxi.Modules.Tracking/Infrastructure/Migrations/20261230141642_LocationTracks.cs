using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Tracking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LocationTracks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "compaction_runs",
                schema: "tracking",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    partition = table.Column<string>(type: "character varying(63)", maxLength: 63, nullable: false),
                    began_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    result = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    points = table.Column<long>(type: "bigint", nullable: false),
                    tracks = table.Column<long>(type: "bigint", nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_compaction_runs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "location_tracks",
                schema: "tracking",
                columns: table => new
                {
                    driver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    hour = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    month = table.Column<DateOnly>(type: "date", nullable: false),
                    part = table.Column<int>(type: "integer", nullable: false),
                    point_count = table.Column<int>(type: "integer", nullable: false),
                    points = table.Column<byte[]>(type: "bytea", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_location_tracks", x => new { x.driver_id, x.hour, x.month, x.part });
                });

            // A partition that has left the table of the points stands under this one until every point of it was compared. It
            // never has a row of its own, and no model of the module knows it.
            migrationBuilder.Sql("CREATE TABLE tracking.location_pings_leaving (LIKE tracking.location_pings);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // It fails while a partition stands under it, because its points are nowhere else.
            migrationBuilder.Sql("DROP TABLE tracking.location_pings_leaving;");

            migrationBuilder.DropTable(
                name: "compaction_runs",
                schema: "tracking");

            migrationBuilder.DropTable(
                name: "location_tracks",
                schema: "tracking");
        }
    }
}
