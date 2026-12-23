using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Support.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AuditLogNeverChanges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Two refusals. The role of the application owns the table, so the missing right alone could be
            // granted again, and the trigger also stops an administrator, for whom rights do not count.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION support.refuse_audit_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'An entry of the audit log is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER audit_entries_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON support.audit_entries
                    FOR EACH STATEMENT EXECUTE FUNCTION support.refuse_audit_change();

                REVOKE UPDATE, DELETE, TRUNCATE ON support.audit_entries FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT UPDATE, DELETE, TRUNCATE ON support.audit_entries TO CURRENT_USER;
                DROP TRIGGER audit_entries_never_change ON support.audit_entries;
                DROP FUNCTION support.refuse_audit_change();
                """);
        }
    }
}
