using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConsentAndAccountDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "purpose",
                schema: "identity",
                table: "verification_codes",
                type: "text",
                nullable: false,
                defaultValue: "SignIn");

            migrationBuilder.AlterColumn<string>(
                name: "phone",
                schema: "identity",
                table: "riders",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                schema: "identity",
                table: "riders",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "documents",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    text_arabic = table.Column<string>(type: "text", nullable: false),
                    text_english = table.Column<string>(type: "text", nullable: false),
                    in_force_from = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    is_sample = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_documents", x => x.id);
                    table.UniqueConstraint("ak_documents_type_number", x => new { x.type, x.number });
                    table.CheckConstraint("ck_documents_number", "number >= 1");
                    table.CheckConstraint("ck_documents_texts", "char_length(text_arabic) BETWEEN 1 AND 100000 AND char_length(text_english) BETWEEN 1 AND 100000");
                });

            migrationBuilder.CreateTable(
                name: "number_fingerprints",
                schema: "identity",
                columns: table => new
                {
                    fingerprint = table.Column<byte[]>(type: "bytea", nullable: false),
                    is_blocked = table.Column<bool>(type: "boolean", nullable: false),
                    sent_at = table.Column<List<DateTimeOffset>>(type: "timestamp with time zone[]", nullable: false),
                    deleted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_number_fingerprints", x => x.fingerprint);
                });

            migrationBuilder.CreateTable(
                name: "number_keys",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    protected_key = table.Column<byte[]>(type: "bytea", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_number_keys", x => x.id);
                    table.CheckConstraint("ck_number_keys_id", "id = 1");
                });

            migrationBuilder.CreateTable(
                name: "consents",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_kind = table.Column<string>(type: "text", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<string>(type: "text", nullable: false),
                    document_number = table.Column<int>(type: "integer", nullable: false),
                    accepted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consents", x => x.id);
                    table.ForeignKey(
                        name: "fk_consents_documents_document_type_document_number",
                        columns: x => new { x.document_type, x.document_number },
                        principalSchema: "identity",
                        principalTable: "documents",
                        principalColumns: new[] { "type", "number" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_riders_deleted_at",
                schema: "identity",
                table: "riders",
                sql: "CASE WHEN deleted_at IS NULL THEN phone IS NOT NULL ELSE phone IS NULL AND name IS NULL END");

            migrationBuilder.CreateIndex(
                name: "ix_consents_account_and_version",
                schema: "identity",
                table: "consents",
                columns: new[] { "account_kind", "account_id", "document_type", "document_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_consents_document_type_document_number",
                schema: "identity",
                table: "consents",
                columns: new[] { "document_type", "document_number" });

            migrationBuilder.CreateIndex(
                name: "ix_number_fingerprints_deleted_at",
                schema: "identity",
                table: "number_fingerprints",
                column: "deleted_at",
                filter: "NOT is_blocked");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consents",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "number_fingerprints",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "number_keys",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "documents",
                schema: "identity");

            migrationBuilder.DropCheckConstraint(
                name: "ck_riders_deleted_at",
                schema: "identity",
                table: "riders");

            migrationBuilder.DropColumn(
                name: "purpose",
                schema: "identity",
                table: "verification_codes");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                schema: "identity",
                table: "riders");

            // Two deleted accounts have no number, and the version of before wants one that is unique.
            migrationBuilder.Sql("UPDATE identity.riders SET phone = concat('deleted ', id) WHERE phone IS NULL;");

            migrationBuilder.AlterColumn<string>(
                name: "phone",
                schema: "identity",
                table: "riders",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);
        }
    }
}
