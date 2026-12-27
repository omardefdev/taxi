using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Dispatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DriverStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "dispatch");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:postgis", ",,");

            migrationBuilder.CreateTable(
                name: "driver_states",
                schema: "dispatch",
                columns: table => new
                {
                    driver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    wish = table.Column<string>(type: "text", nullable: false),
                    wish_since = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    session_id = table.Column<Guid>(type: "uuid", nullable: true),
                    offline_after_trip = table.Column<string>(type: "text", nullable: true),
                    was_present = table.Column<bool>(type: "boolean", nullable: false),
                    presence_ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_driver_states", x => x.driver_id);
                });

            migrationBuilder.CreateTable(
                name: "inbox_events",
                schema: "dispatch",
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
                name: "outbox_events",
                schema: "dispatch",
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
                name: "wish_changes",
                schema: "dispatch",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    driver_id = table.Column<Guid>(type: "uuid", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    wish = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    after_trip = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_wish_changes", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_driver_states_wish_since",
                schema: "dispatch",
                table: "driver_states",
                column: "wish_since",
                filter: "wish = 'Online'");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_events_next_attempt_at",
                schema: "dispatch",
                table: "outbox_events",
                column: "next_attempt_at",
                filter: "handled_at IS NULL AND parked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_events_ordering_key_sequence_ordinal_id",
                schema: "dispatch",
                table: "outbox_events",
                columns: new[] { "ordering_key", "sequence", "ordinal", "id" },
                filter: "handled_at IS NULL AND parked_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_wish_changes_driver_id_at",
                schema: "dispatch",
                table: "wish_changes",
                columns: new[] { "driver_id", "at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "driver_states",
                schema: "dispatch");

            migrationBuilder.DropTable(
                name: "inbox_events",
                schema: "dispatch");

            migrationBuilder.DropTable(
                name: "outbox_events",
                schema: "dispatch");

            migrationBuilder.DropTable(
                name: "wish_changes",
                schema: "dispatch");
        }
    }
}
