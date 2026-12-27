using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Trips.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TripsAndTheirEventsStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // As for the audit log: the role of the application owns the tables and could grant itself the right
            // again, so the trigger refuses too. A trip still changes with its steps, and its events never do.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION trips.refuse_trip_deletion() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A trip is never deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER trips_are_never_deleted
                    BEFORE DELETE OR TRUNCATE ON trips.trips
                    FOR EACH STATEMENT EXECUTE FUNCTION trips.refuse_trip_deletion();

                REVOKE DELETE, TRUNCATE ON trips.trips FROM CURRENT_USER;

                CREATE FUNCTION trips.refuse_trip_event_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A trip event is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER trip_events_never_change
                    BEFORE UPDATE OR DELETE OR TRUNCATE ON trips.trip_events
                    FOR EACH STATEMENT EXECUTE FUNCTION trips.refuse_trip_event_change();

                REVOKE UPDATE, DELETE, TRUNCATE ON trips.trip_events FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT UPDATE, DELETE, TRUNCATE ON trips.trip_events TO CURRENT_USER;
                DROP TRIGGER trip_events_never_change ON trips.trip_events;
                DROP FUNCTION trips.refuse_trip_event_change();

                GRANT DELETE, TRUNCATE ON trips.trips TO CURRENT_USER;
                DROP TRIGGER trips_are_never_deleted ON trips.trips;
                DROP FUNCTION trips.refuse_trip_deletion();
                """);
        }
    }
}
