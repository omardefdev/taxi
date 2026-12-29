using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EndedTripsStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A final fare and an invoice are a view of their trip, so a trip that has ended stays as it is. The rule is
            // for each row and not for a statement, because other trips still change.
            //
            // The step to Completed gets the number of its invoice here and not in the application: the next one after
            // the largest, in a turn that all completions share until their transaction ends. So a completion that is
            // refused, that fails or that is tried again leaves no gap, and none can be written without a number.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION trips.refuse_ended_trip_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A trip that has ended is never changed.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER ended_trips_never_change
                    BEFORE UPDATE ON trips.trips
                    FOR EACH ROW WHEN (OLD.state IN ('Completed', 'Cancelled', 'NoDriverFound'))
                    EXECUTE FUNCTION trips.refuse_ended_trip_change();

                CREATE FUNCTION trips.give_invoice_number() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    PERFORM pg_advisory_xact_lock(hashtextextended('trips.invoice_numbers', 0));
                    NEW.invoice_number := (SELECT coalesce(max(invoice_number), 0) + 1 FROM trips.trips);
                    RETURN NEW;
                END
                $$;

                CREATE TRIGGER completed_trips_get_their_number
                    BEFORE UPDATE ON trips.trips
                    FOR EACH ROW WHEN (NEW.state = 'Completed' AND OLD.state <> 'Completed')
                    EXECUTE FUNCTION trips.give_invoice_number();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP TRIGGER completed_trips_get_their_number ON trips.trips;
                DROP FUNCTION trips.give_invoice_number();

                DROP TRIGGER ended_trips_never_change ON trips.trips;
                DROP FUNCTION trips.refuse_ended_trip_change();
                """);
        }
    }
}
