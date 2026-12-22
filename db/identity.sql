DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'identity') THEN
        CREATE SCHEMA identity;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS identity.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'identity') THEN
        CREATE SCHEMA identity;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'identity') THEN
        CREATE SCHEMA identity;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE identity.devices (
    id uuid NOT NULL,
    account_kind text NOT NULL,
    account_id uuid NOT NULL,
    app_device_id uuid NOT NULL,
    platform text NOT NULL,
    app_version text NOT NULL,
    first_seen_at timestamp with time zone NOT NULL,
    last_seen_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_devices PRIMARY KEY (id)
);

CREATE TABLE identity.drivers (
    id uuid NOT NULL,
    phone text NOT NULL,
    name text NOT NULL,
    language text NOT NULL,
    state text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_drivers PRIMARY KEY (id)
);

CREATE TABLE identity.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE identity.outbox_events (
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

CREATE TABLE identity.riders (
    id uuid NOT NULL,
    phone text NOT NULL,
    name text,
    language text NOT NULL,
    state text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_riders PRIMARY KEY (id)
);

CREATE TABLE identity.verification_codes (
    id uuid NOT NULL,
    account_kind text NOT NULL,
    phone text NOT NULL,
    code_hash bytea NOT NULL,
    sent_at timestamp with time zone NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    attempts_left integer NOT NULL,
    ended_at timestamp with time zone,
    CONSTRAINT pk_verification_codes PRIMARY KEY (id)
);

CREATE TABLE identity.sessions (
    id uuid NOT NULL,
    account_kind text NOT NULL,
    account_id uuid NOT NULL,
    device_id uuid NOT NULL,
    started_at timestamp with time zone NOT NULL,
    refresh_token_hash bytea NOT NULL,
    previous_token_hash bytea,
    rotation_salt bytea,
    tokens_issued_at timestamp with time zone NOT NULL,
    access_token_expires_at timestamp with time zone NOT NULL,
    refresh_token_expires_at timestamp with time zone NOT NULL,
    ended_at timestamp with time zone,
    end_reason text,
    row_version bigint NOT NULL,
    CONSTRAINT pk_sessions PRIMARY KEY (id),
    CONSTRAINT fk_sessions_devices_device_id FOREIGN KEY (device_id) REFERENCES identity.devices (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ix_devices_account_kind_account_id_app_device_id ON identity.devices (account_kind, account_id, app_device_id);

CREATE UNIQUE INDEX ix_drivers_phone ON identity.drivers (phone);

CREATE INDEX ix_outbox_events_next_attempt_at ON identity.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON identity.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE UNIQUE INDEX ix_riders_phone ON identity.riders (phone);

CREATE INDEX ix_sessions_account_id ON identity.sessions (account_id) WHERE ended_at IS NULL;

CREATE INDEX ix_sessions_device_id ON identity.sessions (device_id);

CREATE INDEX ix_verification_codes_phone_sent_at ON identity.verification_codes (phone, sent_at);

INSERT INTO identity.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222212943_Initial', '10.0.16');

COMMIT;

