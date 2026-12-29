using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Messaging.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Notifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inbox_events",
                schema: "messaging",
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
                name: "notification_texts",
                schema: "messaging",
                columns: table => new
                {
                    kind = table.Column<string>(type: "text", nullable: false),
                    arabic = table.Column<string>(type: "text", nullable: true),
                    english = table.Column<string>(type: "text", nullable: true),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification_texts", x => x.kind);
                });

            migrationBuilder.CreateTable(
                name: "notifications",
                schema: "messaging",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_kind = table.Column<string>(type: "text", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    trip_id = table.Column<Guid>(type: "uuid", nullable: true),
                    offer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    is_listed = table.Column<bool>(type: "boolean", nullable: false),
                    text_arabic = table.Column<string>(type: "text", nullable: false),
                    text_english = table.Column<string>(type: "text", nullable: false),
                    push_arabic = table.Column<string>(type: "text", nullable: true),
                    push_english = table.Column<string>(type: "text", nullable: true),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    received_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    push_state = table.Column<string>(type: "text", nullable: true),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    push_ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    tries = table.Column<int>(type: "integer", nullable: false),
                    done_devices = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    sms_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notifications", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_notifications_account_id_account_kind",
                schema: "messaging",
                table: "notifications",
                columns: new[] { "account_id", "account_kind" },
                filter: "is_listed AND read_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_account_id_account_kind_id",
                schema: "messaging",
                table: "notifications",
                columns: new[] { "account_id", "account_kind", "id" },
                filter: "is_listed");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_created_at",
                schema: "messaging",
                table: "notifications",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_due_at",
                schema: "messaging",
                table: "notifications",
                column: "due_at",
                filter: "due_at IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_notifications_event_id_account_kind_account_id_kind",
                schema: "messaging",
                table: "notifications",
                columns: new[] { "event_id", "account_kind", "account_id", "kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inbox_events",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "notification_texts",
                schema: "messaging");

            migrationBuilder.DropTable(
                name: "notifications",
                schema: "messaging");
        }
    }
}
