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

