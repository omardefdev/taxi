DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'payments') THEN
        CREATE SCHEMA payments;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS payments.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'payments') THEN
        CREATE SCHEMA payments;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'payments') THEN
        CREATE SCHEMA payments;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE payments.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE payments.outbox_events (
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

CREATE TABLE payments.payments (
    id uuid NOT NULL,
    trip_id uuid NOT NULL,
    rider_id uuid NOT NULL,
    driver_id uuid NOT NULL,
    method text NOT NULL,
    status text NOT NULL,
    due_amount numeric(18,2) NOT NULL,
    received_amount numeric(18,2) NOT NULL,
    uncollected_amount numeric(18,2) NOT NULL,
    currency character(3) NOT NULL,
    confirmed_at timestamp with time zone NOT NULL,
    confirmed_by_kind text NOT NULL,
    confirmed_by_id uuid NOT NULL,
    CONSTRAINT pk_payments PRIMARY KEY (id)
);

CREATE INDEX ix_outbox_events_next_attempt_at ON payments.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON payments.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE UNIQUE INDEX ix_payments_trip_id ON payments.payments (trip_id);

INSERT INTO payments.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227193938_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE FUNCTION payments.refuse_payment_change() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'A payment is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
END
$$;

CREATE TRIGGER payments_never_change
    BEFORE UPDATE OR DELETE OR TRUNCATE ON payments.payments
    FOR EACH STATEMENT EXECUTE FUNCTION payments.refuse_payment_change();

REVOKE UPDATE, DELETE, TRUNCATE ON payments.payments FROM CURRENT_USER;

INSERT INTO payments.__ef_migrations_history (migration_id, product_version)
VALUES ('20261227194052_PaymentsNeverChange', '10.0.16');

COMMIT;

