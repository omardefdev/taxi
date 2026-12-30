using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Tracking.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PointsByMonth : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The table of the points is split by the month of the measured time (PLAN-21 section 3.11). A table cannot be
            // split where it stands, so a new one takes its name and every point of it. Its columns, its key and its index
            // stay the same, so the model of the module and the version before do not see the difference.
            //
            // The function makes the partition of a month. The round of the server calls it too, while points arrive: the
            // points of that month that stand in location_pings_elsewhere move with it, in one transaction. It waits two
            // seconds for a lock at most, so that no write waits longer for it.
            migrationBuilder.Sql(
                """
                ALTER TABLE tracking.location_pings RENAME TO location_pings_before;
                ALTER TABLE tracking.location_pings_before RENAME CONSTRAINT pk_location_pings TO pk_location_pings_before;
                DROP INDEX tracking.ix_location_pings_driver_id_counts_at;

                CREATE TABLE tracking.location_pings (
                    LIKE tracking.location_pings_before,
                    CONSTRAINT pk_location_pings PRIMARY KEY (driver_id, measured_at)
                ) PARTITION BY RANGE (measured_at);
                CREATE INDEX ix_location_pings_driver_id_counts_at
                    ON tracking.location_pings (driver_id, counts_at DESC) WHERE verdict = 'Accepted';
                CREATE TABLE tracking.location_pings_elsewhere PARTITION OF tracking.location_pings DEFAULT;

                CREATE FUNCTION tracking.add_location_month(moment timestamptz) RETURNS boolean
                    LANGUAGE plpgsql SET lock_timeout = '2s' AS $$
                DECLARE
                    first timestamptz := date_trunc('month', moment, 'UTC');
                    next timestamptz := date_trunc('month', first + interval '32 days', 'UTC');
                    name text := 'location_pings_' || to_char(first AT TIME ZONE 'UTC', 'YYYY_MM');
                BEGIN
                    IF to_regclass('tracking.' || name) IS NOT NULL THEN
                        RETURN false;
                    END IF;
                    LOCK TABLE tracking.location_pings_elsewhere IN ACCESS EXCLUSIVE MODE;
                    -- Another server can have made it while this one waited.
                    IF to_regclass('tracking.' || name) IS NOT NULL THEN
                        RETURN false;
                    END IF;
                    EXECUTE format('CREATE TABLE tracking.%I (LIKE tracking.location_pings INCLUDING ALL)', name);
                    EXECUTE format(
                        'WITH moved AS (DELETE FROM tracking.location_pings_elsewhere WHERE measured_at >= $1 AND measured_at < $2 RETURNING *)
                            INSERT INTO tracking.%I SELECT * FROM moved', name) USING first, next;
                    EXECUTE format(
                        'ALTER TABLE tracking.location_pings ATTACH PARTITION tracking.%I FOR VALUES FROM (%L) TO (%L)', name, first, next);
                    RETURN true;
                END
                $$;

                DO $$
                DECLARE
                    this timestamptz := date_trunc('month', now(), 'UTC');
                BEGIN
                    PERFORM tracking.add_location_month(month) FROM (
                        SELECT DISTINCT date_trunc('month', measured_at, 'UTC') FROM tracking.location_pings_before
                            WHERE measured_at >= date_trunc('month', this - interval '12 months', 'UTC') AND measured_at < this
                        UNION SELECT date_trunc('month', this + months * interval '32 days', 'UTC') FROM generate_series(0, 2) AS months
                        ORDER BY 1) AS wanted (month);
                END
                $$;

                INSERT INTO tracking.location_pings SELECT * FROM tracking.location_pings_before;
                DROP TABLE tracking.location_pings_before;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DROP FUNCTION tracking.add_location_month(timestamptz);

                CREATE TABLE tracking.location_pings_before (LIKE tracking.location_pings);
                INSERT INTO tracking.location_pings_before SELECT * FROM tracking.location_pings;
                DROP TABLE tracking.location_pings;

                ALTER TABLE tracking.location_pings_before RENAME TO location_pings;
                ALTER TABLE tracking.location_pings ADD CONSTRAINT pk_location_pings PRIMARY KEY (driver_id, measured_at);
                CREATE INDEX ix_location_pings_driver_id_counts_at
                    ON tracking.location_pings (driver_id, counts_at DESC) WHERE verdict = 'Accepted';
                """);
        }
    }
}
