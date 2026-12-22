using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Staff : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "panel_keys",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    xml = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_panel_keys", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "staff_accounts",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_name = table.Column<string>(type: "text", nullable: false),
                    user_name_key = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    language = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_accounts", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "staff_roles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    initial = table.Column<string>(type: "text", nullable: true),
                    name_arabic = table.Column<string>(type: "text", nullable: false),
                    name_english = table.Column<string>(type: "text", nullable: false),
                    permissions = table.Column<List<string>>(type: "text[]", nullable: false),
                    row_version = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "staff_credentials",
                schema: "identity",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: false),
                    authenticator_key = table.Column<string>(type: "text", nullable: true),
                    recovery_codes = table.Column<string>(type: "text", nullable: true),
                    second_step_set_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failed_attempts = table.Column<int>(type: "integer", nullable: false),
                    locked_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    setup_link_hash = table.Column<byte[]>(type: "bytea", nullable: true),
                    setup_link_ends_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_credentials", x => x.account_id);
                    table.ForeignKey(
                        name: "fk_staff_credentials_staff_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "identity",
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_sessions",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    started_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_request_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ended_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    end_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_sessions", x => x.id);
                    table.ForeignKey(
                        name: "fk_staff_sessions_staff_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "identity",
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_account_roles",
                schema: "identity",
                columns: table => new
                {
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_account_roles", x => new { x.account_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_staff_account_roles_staff_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "identity",
                        principalTable: "staff_accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_staff_account_roles_staff_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "identity",
                        principalTable: "staff_roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_staff_account_roles_role_id",
                schema: "identity",
                table: "staff_account_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_staff_accounts_user_name_key",
                schema: "identity",
                table: "staff_accounts",
                column: "user_name_key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_roles_initial",
                schema: "identity",
                table: "staff_roles",
                column: "initial",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_roles_name_arabic",
                schema: "identity",
                table: "staff_roles",
                column: "name_arabic",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_roles_name_english",
                schema: "identity",
                table: "staff_roles",
                column: "name_english",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_sessions_account_id",
                schema: "identity",
                table: "staff_sessions",
                column: "account_id",
                filter: "ended_at IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "panel_keys",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_account_roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_credentials",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_sessions",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "staff_accounts",
                schema: "identity");
        }
    }
}
