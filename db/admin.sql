DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'admin') THEN
        CREATE SCHEMA admin;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS admin.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'admin') THEN
        CREATE SCHEMA admin;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'admin') THEN
        CREATE SCHEMA admin;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE admin.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE admin.outbox_events (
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

CREATE TABLE admin.settings (
    id uuid NOT NULL,
    key text NOT NULL,
    scope text NOT NULL,
    value text NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_settings PRIMARY KEY (id)
);

CREATE INDEX ix_outbox_events_next_attempt_at ON admin.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON admin.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE UNIQUE INDEX ix_settings_key_scope ON admin.settings (key, scope);

INSERT INTO admin.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222201419_Initial', '10.0.16');

COMMIT;

