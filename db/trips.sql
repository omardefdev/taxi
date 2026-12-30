DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'trips') THEN
        CREATE SCHEMA trips;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS trips.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'trips') THEN
        CREATE SCHEMA trips;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'trips') THEN
        CREATE SCHEMA trips;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE trips.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE trips.kept_answers (
    account_id uuid NOT NULL,
    path text NOT NULL,
    key uuid NOT NULL,
    body_hash bytea NOT NULL,
    status integer NOT NULL,
    body text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_kept_answers PRIMARY KEY (account_id, path, key)
);

CREATE TABLE trips.outbox_events (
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

CREATE TABLE trips.trips (
    id uuid NOT NULL,
    number bigint GENERATED ALWAYS AS IDENTITY,
    rider_id uuid NOT NULL,
    estimate_id uuid NOT NULL,
    pickup geography (point, 4326) NOT NULL,
    dropoff geography (point, 4326) NOT NULL,
    planned_metres integer NOT NULL,
    planned_seconds integer NOT NULL,
    planned_line text NOT NULL,
    currency character(3) NOT NULL,
    estimated_fare numeric(18,2) NOT NULL,
    fare_rule_id uuid NOT NULL,
    fare_rule_number integer NOT NULL,
    service_type_id uuid NOT NULL,
    service_type_arabic character varying(60) NOT NULL,
    service_type_english character varying(60),
    capacity integer NOT NULL,
    dispatch_mode text NOT NULL,
    arrival_radius_metres integer NOT NULL,
    no_show_wait_minutes integer NOT NULL,
    payment_attention_minutes integer NOT NULL,
    payment_method text NOT NULL,
    state text NOT NULL,
    driver_id uuid,
    vehicle_id uuid,
    vehicle_plate character varying(20),
    vehicle_type_arabic character varying(60),
    vehicle_type_english character varying(60),
    vehicle_colour text,
    vehicle_mark character varying(50),
    requested_at timestamp with time zone NOT NULL,
    searching_at timestamp with time zone,
    accepted_at timestamp with time zone,
    arrived_at timestamp with time zone,
    started_at timestamp with time zone,
    ended_at timestamp with time zone,
    completed_at timestamp with time zone,
    cancelled_at timestamp with time zone,
    no_driver_found_at timestamp with time zone,
    no_show_reported_at timestamp with time zone,
    payment_attention_at timestamp with time zone,
    final_metres integer,
    final_seconds integer,
    distance_method text,
    final_fare numeric(18,2),
    flag_fall_part numeric(18,2),
    distance_part numeric(18,2),
    time_part numeric(18,2),
    minimum_part numeric(18,2),
    rounding_part numeric(18,2),
    received_amount numeric(18,2),
    uncollected_amount numeric(18,2),
    confirmed_by_kind text,
    confirmed_by_id uuid,
    cancelled_by_kind text,
    cancelled_by_id uuid,
    reason_code text,
    row_version bigint NOT NULL,
    CONSTRAINT pk_trips PRIMARY KEY (id)
);

CREATE TABLE trips.trip_events (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    step text,
    from_state text,
    to_state text NOT NULL,
    row_version bigint NOT NULL,
    actor_kind text NOT NULL,
    actor_id uuid,
    driver_id uuid,
    vehicle_id uuid,
    reason_code text,
    reason_text character varying(200),
    lower_amount_reason character varying(200),
    happened_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_trip_events PRIMARY KEY (id),
    CONSTRAINT fk_trip_events_trips_trip_id FOREIGN KEY (trip_id) REFERENCES trips.trips (id) ON DELETE RESTRICT
);

CREATE INDEX ix_kept_answers_created_at ON trips.kept_answers (created_at);

CREATE INDEX ix_outbox_events_next_attempt_at ON trips.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON trips.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE UNIQUE INDEX ix_trip_events_trip_id_row_version ON trips.trip_events (trip_id, row_version);

CREATE INDEX ix_trip_events_vehicle_id ON trips.trip_events (vehicle_id) WHERE vehicle_id IS NOT NULL;

CREATE UNIQUE INDEX ix_trips_driver_id ON trips.trips (driver_id) WHERE state IN ('Accepted', 'Arrived', 'InProgress', 'AwaitingPayment');

CREATE INDEX ix_trips_ended_at ON trips.trips (ended_at) WHERE state = 'AwaitingPayment' AND payment_attention_at IS NULL;

CREATE UNIQUE INDEX ix_trips_estimate_id ON trips.trips (estimate_id);

CREATE UNIQUE INDEX ix_trips_number ON trips.trips (number);

CREATE INDEX ix_trips_rider_id_requested_at ON trips.trips (rider_id, requested_at);

CREATE INDEX ix_trips_service_type_id ON trips.trips (service_type_id);

CREATE INDEX ix_trips_vehicle_id ON trips.trips (vehicle_id) WHERE vehicle_id IS NOT NULL;

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227192203_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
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

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227192234_TripsAndTheirEventsStay', '10.0.16');

COMMIT;

START TRANSACTION;
ALTER TABLE trips.trips ADD signal_attention_minutes integer NOT NULL DEFAULT 5;

ALTER TABLE trips.trips ALTER COLUMN signal_attention_minutes DROP DEFAULT;

ALTER TABLE trips.trips ADD signal_lost_at timestamp with time zone;

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227232956_SilentDrivers', '10.0.16');

COMMIT;

START TRANSACTION;
ALTER TABLE trips.trips ADD code_length integer NOT NULL DEFAULT 4;

ALTER TABLE trips.trips ADD code_locked_at timestamp with time zone;

ALTER TABLE trips.trips ADD code_most_attempts integer NOT NULL DEFAULT 5;

ALTER TABLE trips.trips ADD code_renewed_at timestamp with time zone;

ALTER TABLE trips.trips ADD driver_first_name text;

ALTER TABLE trips.trips ADD invoice_number bigint;

ALTER TABLE trips.trips ADD rating_window_hours integer NOT NULL DEFAULT 72;

CREATE TABLE trips.ratings (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    rater_kind text NOT NULL,
    rater_id uuid NOT NULL,
    driver_id uuid NOT NULL,
    stars smallint NOT NULL,
    comment character varying(500),
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_ratings PRIMARY KEY (id),
    CONSTRAINT ck_ratings_stars CHECK (stars BETWEEN 1 AND 5),
    CONSTRAINT fk_ratings_trips_trip_id FOREIGN KEY (trip_id) REFERENCES trips.trips (id) ON DELETE RESTRICT
);

CREATE TABLE trips.trip_codes (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    number bigint GENERATED ALWAYS AS IDENTITY,
    sealed text,
    attempts_left integer NOT NULL,
    made_at timestamp with time zone NOT NULL,
    issued_by uuid,
    ended_at timestamp with time zone,
    sms text NOT NULL,
    sms_at timestamp with time zone,
    CONSTRAINT pk_trip_codes PRIMARY KEY (id),
    CONSTRAINT fk_trip_codes_trips_trip_id FOREIGN KEY (trip_id) REFERENCES trips.trips (id) ON DELETE RESTRICT
);

CREATE TABLE trips.rating_criteria (
    rating_id uuid NOT NULL,
    criterion text NOT NULL,
    is_good boolean NOT NULL,
    CONSTRAINT pk_rating_criteria PRIMARY KEY (rating_id, criterion),
    CONSTRAINT fk_rating_criteria_ratings_rating_id FOREIGN KEY (rating_id) REFERENCES trips.ratings (id) ON DELETE RESTRICT
);

CREATE INDEX ix_trips_driver_id_id ON trips.trips (driver_id, id) WHERE state IN ('Completed', 'Cancelled');

CREATE UNIQUE INDEX ix_trips_invoice_number ON trips.trips (invoice_number);

CREATE INDEX ix_trips_rider_id_id ON trips.trips (rider_id, id) WHERE state IN ('Completed', 'Cancelled', 'NoDriverFound');

ALTER TABLE trips.trips ADD CONSTRAINT ck_trips_invoice_number CHECK (invoice_number IS NULL OR state = 'Completed');

CREATE INDEX ix_trip_events_driver_id_trip_id ON trips.trip_events (driver_id, trip_id) WHERE step = 'GiveBack';

CREATE INDEX ix_ratings_driver_id ON trips.ratings (driver_id) INCLUDE (stars) WHERE rater_kind = 'Rider';

CREATE UNIQUE INDEX ix_ratings_trip_id_rater_kind ON trips.ratings (trip_id, rater_kind);

CREATE INDEX ix_trip_codes_number ON trips.trip_codes (number) INCLUDE (id) WHERE sealed IS NOT NULL;

CREATE INDEX ix_trip_codes_sms ON trips.trip_codes (sms) WHERE sms = 'Waiting';

CREATE UNIQUE INDEX ix_trip_codes_trip_id ON trips.trip_codes (trip_id) WHERE ended_at IS NULL;

CREATE INDEX ix_trip_codes_trip_id_sealed ON trips.trip_codes (trip_id) WHERE sealed IS NOT NULL;

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261229164118_CodesInvoicesAndRatings', '10.0.16');

COMMIT;

START TRANSACTION;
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

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261229164125_EndedTripsStay', '10.0.16');

COMMIT;

START TRANSACTION;
ALTER TABLE trips.trips ADD bridged_gaps integer;

ALTER TABLE trips.trips ADD cleaned_metres integer;

ALTER TABLE trips.trips ADD cleaned_points integer;

ALTER TABLE trips.trips ADD end_received_at timestamp with time zone;

ALTER TABLE trips.trips ADD match_confidence integer;

ALTER TABLE trips.trips ADD matched_metres integer;

ALTER TABLE trips.trips ADD measured_method text;

ALTER TABLE trips.trips ADD trace_points integer;

INSERT INTO trips.__ef_migrations_history (migration_id, product_version)
VALUES ('20261230134226_MeasuredRides', '10.0.16');

COMMIT;

