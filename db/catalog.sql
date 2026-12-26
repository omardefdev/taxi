DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'catalog') THEN
        CREATE SCHEMA catalog;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS catalog.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'catalog') THEN
        CREATE SCHEMA catalog;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'catalog') THEN
        CREATE SCHEMA catalog;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE catalog.outbox_events (
    id uuid NOT NULL,
    type text NOT NULL,
    occurred_at timestamp with time zone NOT NULL,
    ordering_key text NOT NULL,
    sequence bigint NOT NULL,
    ordinal integer NOT NULL,
    body jsonb NOT NULL,
    trace_parent text,
    completed_handlers text[] NOT NULL,
    attempts integer NOT NULL,
    next_attempt_at timestamp with time zone NOT NULL,
    last_error text,
    handled_at timestamp with time zone,
    parked_at timestamp with time zone,
    CONSTRAINT pk_outbox_events PRIMARY KEY (id)
);

CREATE TABLE catalog.places (
    id uuid NOT NULL,
    name_arabic character varying(100) NOT NULL,
    name_english character varying(100),
    point geography (point, 4326) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_places PRIMARY KEY (id)
);

CREATE INDEX ix_outbox_events_next_attempt_at ON catalog.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON catalog.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261224111848_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE catalog.service_types (
    id uuid NOT NULL,
    capacity integer NOT NULL,
    "order" integer NOT NULL,
    mode text NOT NULL,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    name_arabic character varying(60) NOT NULL,
    name_english character varying(60) NOT NULL,
    name_arabic_form text NOT NULL,
    name_english_form text NOT NULL,
    CONSTRAINT pk_service_types PRIMARY KEY (id)
);

CREATE UNIQUE INDEX ix_service_types_name_arabic_form ON catalog.service_types (name_arabic_form);

CREATE UNIQUE INDEX ix_service_types_name_english_form ON catalog.service_types (name_english_form);

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261225094925_ServiceTypes', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE catalog.vehicle_types (
    id uuid NOT NULL,
    seats integer NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    name_arabic character varying(60) NOT NULL,
    name_english character varying(60) NOT NULL,
    name_arabic_form text NOT NULL,
    name_english_form text NOT NULL,
    CONSTRAINT pk_vehicle_types PRIMARY KEY (id)
);

CREATE TABLE catalog.vehicles (
    id uuid NOT NULL,
    plate character varying(20) NOT NULL,
    plate_form text NOT NULL,
    vehicle_type_id uuid NOT NULL,
    service_type_id uuid NOT NULL,
    colour text NOT NULL,
    mark character varying(50),
    mark_form text,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_vehicles PRIMARY KEY (id),
    CONSTRAINT fk_vehicles_service_types_service_type_id FOREIGN KEY (service_type_id) REFERENCES catalog.service_types (id) ON DELETE RESTRICT,
    CONSTRAINT fk_vehicles_vehicle_types_vehicle_type_id FOREIGN KEY (vehicle_type_id) REFERENCES catalog.vehicle_types (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ix_vehicle_types_name_arabic_form ON catalog.vehicle_types (name_arabic_form);

CREATE UNIQUE INDEX ix_vehicle_types_name_english_form ON catalog.vehicle_types (name_english_form);

CREATE UNIQUE INDEX ix_vehicles_plate_form ON catalog.vehicles (plate_form) WHERE is_active;

CREATE INDEX ix_vehicles_service_type_id ON catalog.vehicles (service_type_id);

CREATE INDEX ix_vehicles_vehicle_type_id ON catalog.vehicles (vehicle_type_id);

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261225095342_Vehicles', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE catalog.zones (
    id uuid NOT NULL,
    border geography (polygon, 4326) NOT NULL,
    is_active boolean NOT NULL,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    name_arabic character varying(100) NOT NULL,
    name_english character varying(100),
    name_arabic_form text NOT NULL,
    name_english_form text,
    CONSTRAINT pk_zones PRIMARY KEY (id)
);

CREATE INDEX ix_zones_border ON catalog.zones USING gist (border);

CREATE UNIQUE INDEX ix_zones_name_arabic_form ON catalog.zones (name_arabic_form);

CREATE UNIQUE INDEX ix_zones_name_english_form ON catalog.zones (name_english_form);

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261225100011_Zones', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE catalog.fare_rule_versions (
    id uuid NOT NULL,
    service_type_id uuid NOT NULL,
    zone_id uuid,
    flag_fall numeric(18,2) NOT NULL,
    price_per_km numeric(18,2) NOT NULL,
    price_per_minute numeric(18,2) NOT NULL,
    minimum_fare numeric(18,2) NOT NULL,
    rounding numeric(18,2) NOT NULL,
    currency character(3) NOT NULL,
    effective_from timestamp with time zone,
    approval_reference character varying(100),
    state text NOT NULL,
    number integer,
    published_at timestamp with time zone,
    withdrawn_at timestamp with time zone,
    withdrawal_reason character varying(500),
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_fare_rule_versions PRIMARY KEY (id),
    CONSTRAINT fk_fare_rule_versions_service_types_service_type_id FOREIGN KEY (service_type_id) REFERENCES catalog.service_types (id) ON DELETE RESTRICT,
    CONSTRAINT fk_fare_rule_versions_zones_zone_id FOREIGN KEY (zone_id) REFERENCES catalog.zones (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ix_fare_rule_versions_service_type_id_zone_id_effective_from ON catalog.fare_rule_versions (service_type_id, zone_id, effective_from) NULLS NOT DISTINCT WHERE state = 'Published';

CREATE UNIQUE INDEX ix_fare_rule_versions_service_type_id_zone_id_number ON catalog.fare_rule_versions (service_type_id, zone_id, number) NULLS NOT DISTINCT WHERE number IS NOT NULL;

CREATE INDEX ix_fare_rule_versions_zone_id ON catalog.fare_rule_versions (zone_id);

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261225235224_FareRules', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE catalog.estimate_requests (
    id uuid NOT NULL,
    rider_id uuid NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_estimate_requests PRIMARY KEY (id)
);

CREATE TABLE catalog.estimated_routes (
    id uuid NOT NULL,
    rider_id uuid NOT NULL,
    pickup geography (point, 4326) NOT NULL,
    dropoff geography (point, 4326) NOT NULL,
    distance_metres integer NOT NULL,
    duration_seconds integer NOT NULL,
    line text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    ends_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_estimated_routes PRIMARY KEY (id)
);

CREATE TABLE catalog.estimated_fares (
    id uuid NOT NULL,
    route_id uuid NOT NULL,
    service_type_id uuid NOT NULL,
    fare_rule_id uuid NOT NULL,
    fare_amount numeric(18,2) NOT NULL,
    fare_currency character(3) NOT NULL,
    CONSTRAINT pk_estimated_fares PRIMARY KEY (id),
    CONSTRAINT fk_estimated_fares_estimated_routes_route_id FOREIGN KEY (route_id) REFERENCES catalog.estimated_routes (id) ON DELETE CASCADE,
    CONSTRAINT fk_estimated_fares_fare_rule_versions_fare_rule_id FOREIGN KEY (fare_rule_id) REFERENCES catalog.fare_rule_versions (id) ON DELETE RESTRICT,
    CONSTRAINT fk_estimated_fares_service_types_service_type_id FOREIGN KEY (service_type_id) REFERENCES catalog.service_types (id) ON DELETE RESTRICT
);

CREATE INDEX ix_estimate_requests_rider_id_created_at ON catalog.estimate_requests (rider_id, created_at);

CREATE INDEX ix_estimated_fares_fare_rule_id ON catalog.estimated_fares (fare_rule_id);

CREATE INDEX ix_estimated_fares_route_id ON catalog.estimated_fares (route_id);

CREATE INDEX ix_estimated_fares_service_type_id ON catalog.estimated_fares (service_type_id);

CREATE INDEX ix_estimated_routes_ends_at ON catalog.estimated_routes (ends_at);

INSERT INTO catalog.__ef_migrations_history (migration_id, product_version)
VALUES ('20261226000031_Estimates', '10.0.16');

COMMIT;

