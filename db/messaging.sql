DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'messaging') THEN
        CREATE SCHEMA messaging;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS messaging.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'messaging') THEN
        CREATE SCHEMA messaging;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'messaging') THEN
        CREATE SCHEMA messaging;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE messaging.outbox_events (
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

CREATE INDEX ix_outbox_events_next_attempt_at ON messaging.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON messaging.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

INSERT INTO messaging.__ef_migrations_history (migration_id, product_version)
VALUES ('20261223113253_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE messaging.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE messaging.notification_texts (
    kind text NOT NULL,
    arabic text,
    english text,
    row_version bigint NOT NULL,
    CONSTRAINT pk_notification_texts PRIMARY KEY (kind)
);

CREATE TABLE messaging.notifications (
    id uuid NOT NULL,
    account_kind text NOT NULL,
    account_id uuid NOT NULL,
    kind text NOT NULL,
    event_id uuid NOT NULL,
    trip_id uuid,
    offer_id uuid,
    is_listed boolean NOT NULL,
    text_arabic text NOT NULL,
    text_english text NOT NULL,
    push_arabic text,
    push_english text,
    occurred_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone NOT NULL,
    received_at timestamp with time zone,
    read_at timestamp with time zone,
    push_state text,
    due_at timestamp with time zone,
    push_ends_at timestamp with time zone,
    tries integer NOT NULL,
    done_devices uuid[] NOT NULL,
    sms_at timestamp with time zone,
    CONSTRAINT pk_notifications PRIMARY KEY (id)
);

CREATE INDEX ix_notifications_account_id_account_kind ON messaging.notifications (account_id, account_kind) WHERE is_listed AND read_at IS NULL;

CREATE INDEX ix_notifications_account_id_account_kind_id ON messaging.notifications (account_id, account_kind, id) WHERE is_listed;

CREATE INDEX ix_notifications_created_at ON messaging.notifications (created_at);

CREATE INDEX ix_notifications_due_at ON messaging.notifications (due_at) WHERE due_at IS NOT NULL;

CREATE UNIQUE INDEX ix_notifications_event_id_account_kind_account_id_kind ON messaging.notifications (event_id, account_kind, account_id, kind);

INSERT INTO messaging.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228214108_Notifications', '10.0.16');

COMMIT;

