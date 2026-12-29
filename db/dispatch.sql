DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'dispatch') THEN
        CREATE SCHEMA dispatch;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS dispatch.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'dispatch') THEN
        CREATE SCHEMA dispatch;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'dispatch') THEN
        CREATE SCHEMA dispatch;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE dispatch.driver_states (
    driver_id uuid NOT NULL,
    wish text NOT NULL,
    wish_since timestamp with time zone NOT NULL,
    session_id uuid,
    offline_after_trip text,
    was_present boolean NOT NULL,
    presence_ended_at timestamp with time zone,
    row_version bigint NOT NULL,
    CONSTRAINT pk_driver_states PRIMARY KEY (driver_id)
);

CREATE TABLE dispatch.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE dispatch.outbox_events (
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

CREATE TABLE dispatch.wish_changes (
    id uuid NOT NULL,
    driver_id uuid NOT NULL,
    at timestamp with time zone NOT NULL,
    wish text NOT NULL,
    reason text NOT NULL,
    after_trip boolean NOT NULL,
    CONSTRAINT pk_wish_changes PRIMARY KEY (id)
);

CREATE INDEX ix_driver_states_wish_since ON dispatch.driver_states (wish_since) WHERE wish = 'Online';

CREATE INDEX ix_outbox_events_next_attempt_at ON dispatch.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON dispatch.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_wish_changes_driver_id_at ON dispatch.wish_changes (driver_id, at);

INSERT INTO dispatch.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227231834_DriverStates', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE FUNCTION dispatch.refuse_wish_change() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'A change of a wish is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
END
$$;

CREATE TRIGGER wish_changes_never_change
    BEFORE UPDATE OR DELETE OR TRUNCATE ON dispatch.wish_changes
    FOR EACH STATEMENT EXECUTE FUNCTION dispatch.refuse_wish_change();

REVOKE UPDATE, DELETE, TRUNCATE ON dispatch.wish_changes FROM CURRENT_USER;

INSERT INTO dispatch.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227231914_WishChangesStay', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE dispatch.kept_answers (
    account_id uuid NOT NULL,
    path text NOT NULL,
    key uuid NOT NULL,
    body_hash bytea NOT NULL,
    status integer NOT NULL,
    body text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_kept_answers PRIMARY KEY (account_id, path, key)
);

CREATE TABLE dispatch.searches (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    trip_version bigint NOT NULL,
    mode text NOT NULL,
    started_at timestamp with time zone NOT NULL,
    initial_radius_km integer NOT NULL,
    offer_seconds integer NOT NULL,
    broadcast_size integer NOT NULL,
    search_seconds integer NOT NULL,
    radius_widenings integer NOT NULL,
    radius_factor integer NOT NULL,
    manual_search_seconds integer NOT NULL,
    widenings integer NOT NULL,
    due_at timestamp with time zone NOT NULL,
    outcome text,
    ended_at timestamp with time zone,
    row_version bigint NOT NULL,
    CONSTRAINT pk_searches PRIMARY KEY (id)
);

CREATE TABLE dispatch.trip_offers (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    search_id uuid NOT NULL,
    driver_id uuid NOT NULL,
    vehicle_id uuid NOT NULL,
    sent_at timestamp with time zone NOT NULL,
    deadline timestamp with time zone NOT NULL,
    rank integer,
    arrival_seconds integer,
    pickup_metres integer NOT NULL,
    ordering text NOT NULL,
    radius_metres integer NOT NULL,
    staff_id uuid,
    result text NOT NULL,
    ended_at timestamp with time zone,
    row_version bigint NOT NULL,
    CONSTRAINT pk_trip_offers PRIMARY KEY (id),
    CONSTRAINT fk_trip_offers_searches_search_id FOREIGN KEY (search_id) REFERENCES dispatch.searches (id) ON DELETE RESTRICT
);

CREATE INDEX ix_kept_answers_created_at ON dispatch.kept_answers (created_at);

CREATE INDEX ix_searches_due_at ON dispatch.searches (due_at) WHERE ended_at IS NULL;

CREATE UNIQUE INDEX ix_searches_trip_id_running ON dispatch.searches (trip_id) WHERE ended_at IS NULL;

CREATE UNIQUE INDEX ix_searches_trip_id_trip_version ON dispatch.searches (trip_id, trip_version);

CREATE UNIQUE INDEX ix_trip_offers_driver_id_open ON dispatch.trip_offers (driver_id) WHERE result = 'Open';

CREATE INDEX ix_trip_offers_search_id ON dispatch.trip_offers (search_id);

CREATE INDEX ix_trip_offers_trip_id_driver_id ON dispatch.trip_offers (trip_id, driver_id);

CREATE INDEX ix_trip_offers_vehicle_id ON dispatch.trip_offers (vehicle_id);

INSERT INTO dispatch.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228134834_SearchesAndOffers', '10.0.16');

COMMIT;

START TRANSACTION;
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

INSERT INTO dispatch.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228134835_OffersStay', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE dispatch.offer_receipts (
    offer_id uuid NOT NULL,
    received_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_offer_receipts PRIMARY KEY (offer_id)
);

INSERT INTO dispatch.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228220426_OfferReceipts', '10.0.16');

COMMIT;

