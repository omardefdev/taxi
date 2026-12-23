DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'support') THEN
        CREATE SCHEMA support;
    END IF;
END $EF$;
CREATE TABLE IF NOT EXISTS support.__ef_migrations_history (
    migration_id character varying(150) NOT NULL,
    product_version character varying(32) NOT NULL,
    CONSTRAINT pk___ef_migrations_history PRIMARY KEY (migration_id)
);

START TRANSACTION;
DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'support') THEN
        CREATE SCHEMA support;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = 'support') THEN
        CREATE SCHEMA support;
    END IF;
END $EF$;

CREATE EXTENSION IF NOT EXISTS postgis;

CREATE TABLE support.audit_entries (
    id uuid NOT NULL,
    occurred_at timestamp with time zone NOT NULL,
    actor_id uuid,
    actor_name text,
    action text NOT NULL,
    subject_kind text NOT NULL,
    subject_id text NOT NULL,
    changes jsonb NOT NULL,
    network_address text,
    trace_id text,
    CONSTRAINT pk_audit_entries PRIMARY KEY (id)
);

CREATE TABLE support.inbox_events (
    event_id uuid NOT NULL,
    handler text NOT NULL,
    handled_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_inbox_events PRIMARY KEY (event_id, handler)
);

CREATE TABLE support.outbox_events (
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

CREATE INDEX ix_audit_entries_action_occurred_at ON support.audit_entries (action, occurred_at);

CREATE INDEX ix_audit_entries_actor_id_occurred_at ON support.audit_entries (actor_id, occurred_at);

CREATE INDEX ix_audit_entries_occurred_at ON support.audit_entries (occurred_at);

CREATE INDEX ix_audit_entries_subject_kind_subject_id_occurred_at ON support.audit_entries (subject_kind, subject_id, occurred_at);

CREATE INDEX ix_outbox_events_next_attempt_at ON support.outbox_events (next_attempt_at) WHERE handled_at IS NULL AND parked_at IS NULL;

CREATE INDEX ix_outbox_events_ordering_key_sequence_ordinal_id ON support.outbox_events (ordering_key, sequence, ordinal, id) WHERE handled_at IS NULL AND parked_at IS NULL;

INSERT INTO support.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222231221_Initial', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE FUNCTION support.refuse_audit_change() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'An entry of the audit log is never changed or deleted.' USING ERRCODE = 'insufficient_privilege';
END
$$;

CREATE TRIGGER audit_entries_never_change
    BEFORE UPDATE OR DELETE OR TRUNCATE ON support.audit_entries
    FOR EACH STATEMENT EXECUTE FUNCTION support.refuse_audit_change();

REVOKE UPDATE, DELETE, TRUNCATE ON support.audit_entries FROM CURRENT_USER;

INSERT INTO support.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222231245_AuditLogNeverChanges', '10.0.16');

COMMIT;

