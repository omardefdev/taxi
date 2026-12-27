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

