DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'tracking') THEN
        CREATE SCHEMA tracking;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS tracking.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'tracking') THEN
        CREATE SCHEMA tracking;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'tracking') THEN
        CREATE SCHEMA tracking;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE tracking.location_pings (
    driver_id uuid NOT NULL,
    measured_at timestamp with time zone NOT NULL,
    place geography (point, 4326) NOT NULL,
    accuracy_metres integer,
    speed_metres_per_second double precision,
    direction_degrees double precision,
    is_mock boolean NOT NULL,
    sent_at timestamp with time zone NOT NULL,
    received_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_location_pings PRIMARY KEY (driver_id, measured_at)
);

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261223180036_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE INDEX ix_location_pings_driver_id_received_at ON tracking.location_pings (driver_id, received_at);

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227193622_PointsByTheirArrival', '10.0.16');

COMMIT;

START TRANSACTION;
DROP INDEX tracking.ix_location_pings_driver_id_received_at;

ALTER TABLE tracking.location_pings ADD counts_at timestamp with time zone;

ALTER TABLE tracking.location_pings ADD verdict character varying(16);

UPDATE tracking.location_pings SET
    counts_at = LEAST(received_at, GREATEST(measured_at, measured_at + (received_at - sent_at))),
    verdict = CASE
        WHEN measured_at > GREATEST(sent_at, received_at) + interval '30 seconds' THEN 'Clock'
        WHEN is_mock THEN 'Mock'
        WHEN accuracy_metres IS NULL OR accuracy_metres > 50 THEN 'Accuracy'
        ELSE 'Accepted'
    END;

ALTER TABLE tracking.location_pings ALTER COLUMN counts_at SET NOT NULL;

ALTER TABLE tracking.location_pings ALTER COLUMN verdict SET NOT NULL;

CREATE INDEX ix_location_pings_driver_id_counts_at ON tracking.location_pings (driver_id, counts_at DESC) WHERE verdict = 'Accepted';

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227225835_PointsWithTheirVerdict', '10.0.16');

COMMIT;

START TRANSACTION;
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

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261230134512_PointsByMonth', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE tracking.compaction_runs (
    id uuid NOT NULL,
    partition character varying(63) NOT NULL,
    began_at timestamp with time zone NOT NULL,
    ended_at timestamp with time zone,
    result character varying(16),
    points bigint NOT NULL,
    tracks bigint NOT NULL,
    bytes bigint NOT NULL,
    CONSTRAINT pk_compaction_runs PRIMARY KEY (id)
);

CREATE TABLE tracking.location_tracks (
    driver_id uuid NOT NULL,
    hour timestamp with time zone NOT NULL,
    month date NOT NULL,
    part integer NOT NULL,
    point_count integer NOT NULL,
    points bytea NOT NULL,
    CONSTRAINT pk_location_tracks PRIMARY KEY (driver_id, hour, month, part)
);

CREATE TABLE tracking.location_pings_leaving (LIKE tracking.location_pings);

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261230141642_LocationTracks', '10.0.16');

COMMIT;

START TRANSACTION;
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

INSERT INTO tracking.__ef_migrations_history (migration_id, product_version)
VALUES ('20261230141732_TracksStay', '10.0.16');

COMMIT;

