using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SavedAddressesGoWithTheAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The database removes the addresses itself (PLAN-23 section 3.6), so a version of the server that does not
            // know their table leaves none behind either. The row of the rider decides who comes first: the deletion
            // changes it, and a new address waits for it. A rider that does not exist is left to the foreign key.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION identity.remove_saved_addresses() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    DELETE FROM identity.saved_addresses WHERE rider_id = NEW.id;
                    RETURN NULL;
                END
                $$;

                CREATE TRIGGER riders_lose_saved_addresses
                    AFTER UPDATE ON identity.riders
                    FOR EACH ROW WHEN (NEW.deleted_at IS NOT NULL) EXECUTE FUNCTION identity.remove_saved_addresses();

                CREATE FUNCTION identity.refuse_saved_address_without_account() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF (SELECT deleted_at FROM identity.riders WHERE id = NEW.rider_id FOR SHARE) IS NOT NULL THEN
                        RAISE EXCEPTION 'A deleted account has no saved address.' USING ERRCODE = 'insufficient_privilege';
                    END IF;
                    RETURN NEW;
                END
                $$;

                CREATE TRIGGER saved_addresses_need_an_account
                    BEFORE INSERT OR UPDATE ON identity.saved_addresses
                    FOR EACH ROW EXECUTE FUNCTION identity.refuse_saved_address_without_account();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER saved_addresses_need_an_account ON identity.saved_addresses;
                DROP FUNCTION identity.refuse_saved_address_without_account();
                DROP TRIGGER riders_lose_saved_addresses ON identity.riders;
                DROP FUNCTION identity.remove_saved_addresses();
                """);
        }
    }
}
