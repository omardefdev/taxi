using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Payments.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PaymentsNeverChange : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // As for the audit log: the role of the application owns the table and could grant itself the right again,
            // so the trigger refuses too.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION payments.refuse_payment_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A payment is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER payments_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON payments.payments
                    FOR EACH STATEMENT EXECUTE FUNCTION payments.refuse_payment_change();

                REVOKE UPDATE, DELETE, TRUNCATE ON payments.payments FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT UPDATE, DELETE, TRUNCATE ON payments.payments TO CURRENT_USER;
                DROP TRIGGER payments_never_change ON payments.payments;
                DROP FUNCTION payments.refuse_payment_change();
                """);
        }
    }
}
