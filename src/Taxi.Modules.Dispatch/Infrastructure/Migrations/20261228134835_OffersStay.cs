using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Dispatch.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OffersStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // As for a trip: the role of the application owns the table and could grant itself the right again, so the
            // trigger refuses too. An open offer gets its result once. One that ended without its driver becomes
            // Accepted when the trip says that he won, and everything else of an offer stays as it was sent.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION dispatch.refuse_offer_deletion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'An offer is never deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER offers_are_never_deleted
                    BEFORE DELETE OR TRUNCATE ON dispatch.trip_offers
                    FOR EACH STATEMENT EXECUTE FUNCTION dispatch.refuse_offer_deletion();

                REVOKE DELETE, TRUNCATE ON dispatch.trip_offers FROM CURRENT_USER;

                CREATE FUNCTION dispatch.guard_offer_change() RETURNS trigger LANGUAGE plpgsql AS $$
                DECLARE
                    result_alone CONSTANT text[] := ARRAY['result', 'ended_at', 'row_version'];
                BEGIN
                    IF to_jsonb(NEW) - result_alone = to_jsonb(OLD) - result_alone
                        AND ((OLD.result = 'Open' AND NEW.result <> 'Open')
                            OR (OLD.result NOT IN ('Open', 'Accepted') AND NEW.result = 'Accepted')) THEN
                        RETURN NEW;
                    END IF;
                    RAISE EXCEPTION 'The result of an offer stays.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER results_of_offers_stay
                    BEFORE UPDATE ON dispatch.trip_offers
                    FOR EACH ROW EXECUTE FUNCTION dispatch.guard_offer_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER results_of_offers_stay ON dispatch.trip_offers;
                DROP FUNCTION dispatch.guard_offer_change();

                GRANT DELETE, TRUNCATE ON dispatch.trip_offers TO CURRENT_USER;
                DROP TRIGGER offers_are_never_deleted ON dispatch.trip_offers;
                DROP FUNCTION dispatch.refuse_offer_deletion();
                """);
        }
    }
}
