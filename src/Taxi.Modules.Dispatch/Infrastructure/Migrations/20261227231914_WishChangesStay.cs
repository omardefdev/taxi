using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Dispatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WishChangesStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // As for a trip event: the role of the application owns the table and could grant itself the right again,
            // so the trigger refuses too.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION dispatch.refuse_wish_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A change of a wish is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER wish_changes_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON dispatch.wish_changes
                    FOR EACH STATEMENT EXECUTE FUNCTION dispatch.refuse_wish_change();

                REVOKE UPDATE, DELETE, TRUNCATE ON dispatch.wish_changes FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT UPDATE, DELETE, TRUNCATE ON dispatch.wish_changes TO CURRENT_USER;
                DROP TRIGGER wish_changes_never_change ON dispatch.wish_changes;
                DROP FUNCTION dispatch.refuse_wish_change();
                """);
        }
    }
}
