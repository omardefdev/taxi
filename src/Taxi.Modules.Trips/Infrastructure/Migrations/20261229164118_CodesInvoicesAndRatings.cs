using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CodesInvoicesAndRatings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "code_length",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: false,
                defaultValue: 4);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "code_locked_at",
                schema: "trips",
                table: "trips",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "code_most_attempts",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: false,
                defaultValue: 5);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "code_renewed_at",
                schema: "trips",
                table: "trips",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "driver_first_name",
                schema: "trips",
                table: "trips",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "invoice_number",
                schema: "trips",
                table: "trips",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "rating_window_hours",
                schema: "trips",
                table: "trips",
                type: "integer",
                nullable: false,
                defaultValue: 72);

            migrationBuilder.CreateTable(
                name: "ratings",
                schema: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    rater_kind = table.Column<string>(type: "text", nullable: false),
                    rater_id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    stars = table.Column<short>(type: "smallint", nullable: false),
                    comment = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_ratings", x => x.id);
                    table.CheckConstraint("ck_ratings_stars", "stars BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "fk_ratings_trips_trip_id",
                        column: x => x.trip_id,
                        principalSchema: "trips",
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "trip_codes",
                schema: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    @sealed = table.Column<string>(name: "sealed", type: "text", nullable: true),
                    attempts_left = table.Column<int>(type: "integer", nullable: false),
                    made_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    issued_by = table.Column<Guid>(type: "uuid", nullable: true),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    sms = table.Column<string>(type: "text", nullable: false),
                    sms_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trip_codes", x => x.id);
                    table.ForeignKey(
                        name: "fk_trip_codes_trips_trip_id",
                        column: x => x.trip_id,
                        principalSchema: "trips",
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "rating_criteria",
                schema: "trips",
                columns: table => new
                {
                    rating_id = table.Column<Guid>(type: "uuid", nullable: false),
                    criterion = table.Column<string>(type: "text", nullable: false),
                    is_good = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rating_criteria", x => new { x.rating_id, x.criterion });
                    table.ForeignKey(
                        name: "fk_rating_criteria_ratings_rating_id",
                        column: x => x.rating_id,
                        principalSchema: "trips",
                        principalTable: "ratings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_trips_driver_id_id",
                schema: "trips",
                table: "trips",
                columns: new[] { "driver_id", "id" },
                filter: "state IN ('Completed', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "ix_trips_invoice_number",
                schema: "trips",
                table: "trips",
                column: "invoice_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trips_rider_id_id",
                schema: "trips",
                table: "trips",
                columns: new[] { "rider_id", "id" },
                filter: "state IN ('Completed', 'Cancelled', 'NoDriverFound')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_trips_invoice_number",
                schema: "trips",
                table: "trips",
                sql: "invoice_number IS NULL OR state = 'Completed'");

            migrationBuilder.CreateIndex(
                name: "ix_trip_events_driver_id_trip_id",
                schema: "trips",
                table: "trip_events",
                columns: new[] { "driver_id", "trip_id" },
                filter: "step = 'GiveBack'");

            migrationBuilder.CreateIndex(
                name: "ix_ratings_driver_id",
                schema: "trips",
                table: "ratings",
                column: "driver_id",
                filter: "rater_kind = 'Rider'")
                .Annotation("Npgsql:IndexInclude", new[] { "stars" });

            migrationBuilder.CreateIndex(
                name: "ix_ratings_trip_id_rater_kind",
                schema: "trips",
                table: "ratings",
                columns: new[] { "trip_id", "rater_kind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trip_codes_number",
                schema: "trips",
                table: "trip_codes",
                column: "number",
                filter: "sealed IS NOT NULL")
                .Annotation("Npgsql:IndexInclude", new[] { "id" });

            migrationBuilder.CreateIndex(
                name: "ix_trip_codes_sms",
                schema: "trips",
                table: "trip_codes",
                column: "sms",
                filter: "sms = 'Waiting'");

            migrationBuilder.CreateIndex(
                name: "ix_trip_codes_trip_id",
                schema: "trips",
                table: "trip_codes",
                column: "trip_id",
                unique: true,
                filter: "ended_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_trip_codes_trip_id_sealed",
                schema: "trips",
                table: "trip_codes",
                column: "trip_id",
                filter: "sealed IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "rating_criteria",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "trip_codes",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "ratings",
                schema: "trips");

            migrationBuilder.DropIndex(
                name: "ix_trips_driver_id_id",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropIndex(
                name: "ix_trips_invoice_number",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropIndex(
                name: "ix_trips_rider_id_id",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropCheckConstraint(
                name: "ck_trips_invoice_number",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropIndex(
                name: "ix_trip_events_driver_id_trip_id",
                schema: "trips",
                table: "trip_events");

            migrationBuilder.DropColumn(
                name: "code_length",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "code_locked_at",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "code_most_attempts",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "code_renewed_at",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "driver_first_name",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "invoice_number",
                schema: "trips",
                table: "trips");

            migrationBuilder.DropColumn(
                name: "rating_window_hours",
                schema: "trips",
                table: "trips");
        }
    }
}
