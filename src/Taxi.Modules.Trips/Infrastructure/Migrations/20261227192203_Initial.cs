using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "trips");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "inbox_events",
                schema: "trips",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    handler = table.Column<string>(type: "text", nullable: false),
                    handled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_events", x => new { x.event_id, x.handler });
                });

            migrationBuilder.CreateTable(
                name: "kept_answers",
                schema: "trips",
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
                name: "outbox_events",
                schema: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ordering_key = table.Column<string>(type: "text", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    body = table.Column<string>(type: "jsonb", nullable: false),
                    trace_parent = table.Column<string>(type: "text", nullable: true),
                    completed_handlers = table.Column<List<string>>(type: "text[]", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_error = table.Column<string>(type: "text", nullable: true),
                    handled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    parked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trips",
                schema: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    rider_id = table.Column<Guid>(type: "uuid", nullable: false),
                    estimate_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pickup = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    dropoff = table.Column<Point>(type: "geography (point, 4326)", nullable: false),
                    planned_metres = table.Column<int>(type: "integer", nullable: false),
                    planned_seconds = table.Column<int>(type: "integer", nullable: false),
                    planned_line = table.Column<string>(type: "text", nullable: false),
                    currency = table.Column<string>(type: "character(3)", nullable: false),
                    estimated_fare = table.Column<decimal>(type: "numeric(18,2)", nullable: false),
                    fare_rule_id = table.Column<Guid>(type: "uuid", nullable: false),
                    fare_rule_number = table.Column<int>(type: "integer", nullable: false),
                    service_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                    service_type_arabic = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    service_type_english = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    capacity = table.Column<int>(type: "integer", nullable: false),
                    dispatch_mode = table.Column<string>(type: "text", nullable: false),
                    arrival_radius_metres = table.Column<int>(type: "integer", nullable: false),
                    no_show_wait_minutes = table.Column<int>(type: "integer", nullable: false),
                    payment_attention_minutes = table.Column<int>(type: "integer", nullable: false),
                    payment_method = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    driver_id = table.Column<Guid>(type: "uuid", nullable: true),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    vehicle_plate = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    vehicle_type_arabic = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    vehicle_type_english = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                    vehicle_colour = table.Column<string>(type: "text", nullable: true),
                    vehicle_mark = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    requested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    searching_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    arrived_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancelled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    no_driver_found_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    no_show_reported_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    payment_attention_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    final_metres = table.Column<int>(type: "integer", nullable: true),
                    final_seconds = table.Column<int>(type: "integer", nullable: true),
                    distance_method = table.Column<string>(type: "text", nullable: true),
                    final_fare = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    flag_fall_part = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    distance_part = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    time_part = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    minimum_part = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    rounding_part = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    received_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    uncollected_amount = table.Column<decimal>(type: "numeric(18,2)", nullable: true),
                    confirmed_by_kind = table.Column<string>(type: "text", nullable: true),
                    confirmed_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cancelled_by_kind = table.Column<string>(type: "text", nullable: true),
                    cancelled_by_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trips", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "trip_events",
                schema: "trips",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: false),
                    step = table.Column<string>(type: "text", nullable: true),
                    from_state = table.Column<string>(type: "text", nullable: true),
                    to_state = table.Column<string>(type: "text", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false),
                    actor_kind = table.Column<string>(type: "text", nullable: false),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: true),
                    driver_id = table.Column<Guid>(type: "uuid", nullable: true),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    reason_text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    lower_amount_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    happened_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_trip_events", x => x.id);
                    table.ForeignKey(
                        name: "fk_trip_events_trips_trip_id",
                        column: x => x.trip_id,
                        principalSchema: "trips",
                        principalTable: "trips",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_kept_answers_created_at",
                schema: "trips",
                table: "kept_answers",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_events_next_attempt_at",
                schema: "trips",
                table: "outbox_events",
                column: "next_attempt_at",
                filter: "handled_at IS NULL AND parked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_events_ordering_key_sequence_ordinal_id",
                schema: "trips",
                table: "outbox_events",
                columns: new[] { "ordering_key", "sequence", "ordinal", "id" },
                filter: "handled_at IS NULL AND parked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_trip_events_trip_id_row_version",
                schema: "trips",
                table: "trip_events",
                columns: new[] { "trip_id", "row_version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trip_events_vehicle_id",
                schema: "trips",
                table: "trip_events",
                column: "vehicle_id",
                filter: "vehicle_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_trips_driver_id",
                schema: "trips",
                table: "trips",
                column: "driver_id",
                unique: true,
                filter: "state IN ('Accepted', 'Arrived', 'InProgress', 'AwaitingPayment')");

            migrationBuilder.CreateIndex(
                name: "ix_trips_ended_at",
                schema: "trips",
                table: "trips",
                column: "ended_at",
                filter: "state = 'AwaitingPayment' AND payment_attention_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_trips_estimate_id",
                schema: "trips",
                table: "trips",
                column: "estimate_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trips_number",
                schema: "trips",
                table: "trips",
                column: "number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_trips_rider_id_requested_at",
                schema: "trips",
                table: "trips",
                columns: new[] { "rider_id", "requested_at" });

            migrationBuilder.CreateIndex(
                name: "ix_trips_service_type_id",
                schema: "trips",
                table: "trips",
                column: "service_type_id");

            migrationBuilder.CreateIndex(
                name: "ix_trips_vehicle_id",
                schema: "trips",
                table: "trips",
                column: "vehicle_id",
                filter: "vehicle_id IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inbox_events",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "kept_answers",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "outbox_events",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "trip_events",
                schema: "trips");

            migrationBuilder.DropTable(
                name: "trips",
                schema: "trips");
        }
    }
}
