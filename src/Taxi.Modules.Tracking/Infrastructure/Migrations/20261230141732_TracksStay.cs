using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Tracking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class TracksStay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Nothing removes a track before it is 365 days old, by the hour of its points (R-05). The rule is for each row,
            // because the older ones may go. The role of the application owns the table and could give itself every right
            // again, and the triggers refuse it all the same.
            migrationBuilder.Sql(
                """
                CREATE FUNCTION tracking.refuse_track_removal() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'A track stays for 365 days.' USING ERRCODE = 'insufficient_privilege';
                END
                $$;

                CREATE TRIGGER young_tracks_stay
                    BEFORE DELETE ON tracking.location_tracks
                    FOR EACH ROW WHEN (OLD.hour + interval '1 hour' > now() - interval '365 days')
                    EXECUTE FUNCTION tracking.refuse_track_removal();

                CREATE TRIGGER tracks_are_never_emptied
                    BEFORE TRUNCATE ON tracking.location_tracks
                    FOR EACH STATEMENT EXECUTE FUNCTION tracking.refuse_track_removal();

                REVOKE TRUNCATE ON tracking.location_tracks FROM CURRENT_USER;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                GRANT TRUNCATE ON tracking.location_tracks TO CURRENT_USER;

                DROP TRIGGER tracks_are_never_emptied ON tracking.location_tracks;
                DROP TRIGGER young_tracks_stay ON tracking.location_tracks;
                DROP FUNCTION tracking.refuse_track_removal();
                """);
        }
    }
}
