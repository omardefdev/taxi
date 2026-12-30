using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class DocumentsAndConsentsStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // As for the audit log: the role of the application owns the tables and could grant itself the right
            // again, so the trigger refuses too. The right to change a document stays, because the foreign key of an
            // acceptance locks the row of its version, and PostgreSQL asks for that right then. The trigger refuses the change.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION identity.refuse_document_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A version of a document is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER documents_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON identity.documents
                    FOR EACH STATEMENT EXECUTE FUNCTION identity.refuse_document_change();

                REVOKE DELETE, TRUNCATE ON identity.documents FROM CURRENT_USER;

                CREATE FUNCTION identity.refuse_consent_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'An acceptance is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER consents_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON identity.consents
                    FOR EACH STATEMENT EXECUTE FUNCTION identity.refuse_consent_change();

                REVOKE UPDATE, DELETE, TRUNCATE ON identity.consents FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT UPDATE, DELETE, TRUNCATE ON identity.consents TO CURRENT_USER;
                DROP TRIGGER consents_never_change ON identity.consents;
                DROP FUNCTION identity.refuse_consent_change();

                GRANT DELETE, TRUNCATE ON identity.documents TO CURRENT_USER;
                DROP TRIGGER documents_never_change ON identity.documents;
                DROP FUNCTION identity.refuse_document_change();
                """);
        }
    }
}
