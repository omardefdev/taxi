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

START TRANSACTION;
CREATE TABLE identity.panel_keys (
    id uuid NOT NULL,
    name text NOT NULL,
    xml text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_panel_keys PRIMARY KEY (id)
);

CREATE TABLE identity.staff_accounts (
    id uuid NOT NULL,
    user_name text NOT NULL,
    user_name_key text NOT NULL,
    name text NOT NULL,
    language text NOT NULL,
    state text NOT NULL,
    created_at timestamp with time zone NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_staff_accounts PRIMARY KEY (id)
);

CREATE TABLE identity.staff_roles (
    id uuid NOT NULL,
    initial text,
    name_arabic text NOT NULL,
    name_english text NOT NULL,
    permissions text[] NOT NULL,
    row_version bigint NOT NULL,
    CONSTRAINT pk_staff_roles PRIMARY KEY (id)
);

CREATE TABLE identity.staff_credentials (
    account_id uuid NOT NULL,
    password_hash text,
    security_stamp text NOT NULL,
    authenticator_key text,
    recovery_codes text,
    second_step_set_at timestamp with time zone,
    failed_attempts integer NOT NULL,
    locked_until timestamp with time zone,
    setup_link_hash bytea,
    setup_link_ends_at timestamp with time zone,
    CONSTRAINT pk_staff_credentials PRIMARY KEY (account_id),
    CONSTRAINT fk_staff_credentials_staff_accounts_account_id FOREIGN KEY (account_id) REFERENCES identity.staff_accounts (id) ON DELETE RESTRICT
);

CREATE TABLE identity.staff_sessions (
    id uuid NOT NULL,
    account_id uuid NOT NULL,
    started_at timestamp with time zone NOT NULL,
    last_request_at timestamp with time zone NOT NULL,
    ended_at timestamp with time zone,
    end_reason text,
    CONSTRAINT pk_staff_sessions PRIMARY KEY (id),
    CONSTRAINT fk_staff_sessions_staff_accounts_account_id FOREIGN KEY (account_id) REFERENCES identity.staff_accounts (id) ON DELETE RESTRICT
);

CREATE TABLE identity.staff_account_roles (
    account_id uuid NOT NULL,
    role_id uuid NOT NULL,
    CONSTRAINT pk_staff_account_roles PRIMARY KEY (account_id, role_id),
    CONSTRAINT fk_staff_account_roles_staff_accounts_account_id FOREIGN KEY (account_id) REFERENCES identity.staff_accounts (id) ON DELETE RESTRICT,
    CONSTRAINT fk_staff_account_roles_staff_roles_role_id FOREIGN KEY (role_id) REFERENCES identity.staff_roles (id) ON DELETE RESTRICT
);

CREATE INDEX ix_staff_account_roles_role_id ON identity.staff_account_roles (role_id);

CREATE UNIQUE INDEX ix_staff_accounts_user_name_key ON identity.staff_accounts (user_name_key);

CREATE UNIQUE INDEX ix_staff_roles_initial ON identity.staff_roles (initial);

CREATE UNIQUE INDEX ix_staff_roles_name_arabic ON identity.staff_roles (name_arabic);

CREATE UNIQUE INDEX ix_staff_roles_name_english ON identity.staff_roles (name_english);

CREATE INDEX ix_staff_sessions_account_id ON identity.staff_sessions (account_id) WHERE ended_at IS NULL;

INSERT INTO identity.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222231822_Staff', '10.0.16');

COMMIT;

START TRANSACTION;
INSERT INTO identity.staff_roles (id, initial, name_arabic, name_english, permissions, row_version) VALUES
    ('0193f000-0000-7000-8000-000000000001', 'SystemAdmin', 'مدير النظام', 'System administrator', '{}', 1),
    ('0193f000-0000-7000-8000-000000000002', 'OperationsSupervisor', 'مشرف العمليات', 'Operations supervisor', ARRAY[
        'perm.identity.rider.view',
        'perm.identity.rider.block',
        'perm.identity.driver.view',
        'perm.identity.driver.manage',
        'perm.identity.driver.suspend',
        'perm.identity.contact.view',
        'perm.catalog.service_type.view',
        'perm.catalog.service_type.manage',
        'perm.catalog.vehicle.manage',
        'perm.catalog.zone.manage',
        'perm.catalog.place.manage',
        'perm.catalog.preference.manage',
        'perm.trips.trip.view',
        'perm.trips.trip.cancel',
        'perm.trips.trip.assist',
        'perm.trips.trip_code.view',
        'perm.dispatch.trip.assign',
        'perm.dispatch.parameter.manage',
        'perm.tracking.live_map.view',
        'perm.tracking.track.view',
        'perm.payments.payment.view',
        'perm.payments.handover.view',
        'perm.payments.coupon.view',
        'perm.messaging.delivery.view',
        'perm.messaging.announcement.manage',
        'perm.messaging.alert.view',
        'perm.support.complaint.view',
        'perm.support.complaint.handle',
        'perm.support.sos.view',
        'perm.support.sos.handle',
        'perm.support.chat.view',
        'perm.admin.dashboard.view',
        'perm.admin.report.view',
        'perm.admin.report.export',
        'perm.admin.setting.view',
        'perm.admin.chart.view'], 1),
    ('0193f000-0000-7000-8000-000000000003', 'Accountant', 'المحاسب', 'Accountant', ARRAY[
        'perm.identity.driver.view',
        'perm.catalog.service_type.view',
        'perm.catalog.fare_rule.manage',
        'perm.trips.trip.view',
        'perm.payments.payment.view',
        'perm.payments.handover.view',
        'perm.payments.handover.record',
        'perm.payments.wallet.view',
        'perm.payments.wallet.adjust',
        'perm.payments.refund.create',
        'perm.payments.ledger.view',
        'perm.payments.coupon.view',
        'perm.payments.coupon.manage',
        'perm.payments.gift_card.view',
        'perm.payments.gift_card.manage',
        'perm.payments.gift_card.export',
        'perm.payments.commission.manage',
        'perm.payments.settlement.view',
        'perm.payments.settlement.manage',
        'perm.messaging.alert.view',
        'perm.admin.dashboard.view',
        'perm.admin.report.view',
        'perm.admin.report.export',
        'perm.admin.chart.view'], 1),
    ('0193f000-0000-7000-8000-000000000004', 'CustomerService', 'خدمة الزبائن', 'Customer service', ARRAY[
        'perm.identity.rider.view',
        'perm.identity.rider.block',
        'perm.identity.driver.view',
        'perm.identity.contact.view',
        'perm.catalog.service_type.view',
        'perm.catalog.place.manage',
        'perm.trips.trip.view',
        'perm.trips.trip.cancel',
        'perm.trips.trip_code.view',
        'perm.tracking.live_map.view',
        'perm.tracking.track.view',
        'perm.payments.wallet.view',
        'perm.payments.coupon.view',
        'perm.payments.gift_card.view',
        'perm.messaging.delivery.view',
        'perm.messaging.alert.view',
        'perm.support.complaint.view',
        'perm.support.complaint.handle',
        'perm.support.page.manage',
        'perm.support.sos.view',
        'perm.support.chat.view',
        'perm.admin.dashboard.view'], 1),
    ('0193f000-0000-7000-8000-000000000005', 'Auditor', 'مدقق', 'Auditor', ARRAY[
        'perm.identity.rider.view',
        'perm.identity.driver.view',
        'perm.identity.staff.view',
        'perm.catalog.service_type.view',
        'perm.trips.trip.view',
        'perm.tracking.track.view',
        'perm.payments.payment.view',
        'perm.payments.handover.view',
        'perm.payments.wallet.view',
        'perm.payments.ledger.view',
        'perm.payments.coupon.view',
        'perm.payments.gift_card.view',
        'perm.payments.settlement.view',
        'perm.messaging.delivery.view',
        'perm.support.complaint.view',
        'perm.support.audit.view',
        'perm.support.sos.view',
        'perm.support.chat.view',
        'perm.admin.dashboard.view',
        'perm.admin.report.view',
        'perm.admin.report.export',
        'perm.admin.authority_report.view',
        'perm.admin.setting.view',
        'perm.admin.chart.view'], 1);

INSERT INTO identity.__ef_migrations_history (migration_id, product_version)
VALUES ('20261222231846_InitialRoles', '10.0.16');

COMMIT;

START TRANSACTION;
ALTER TABLE identity.drivers ADD vehicle_id uuid;

CREATE INDEX ix_drivers_vehicle_id ON identity.drivers (vehicle_id) WHERE vehicle_id IS NOT NULL;

INSERT INTO identity.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228134840_VehicleOfADriver', '10.0.16');

COMMIT;

START TRANSACTION;
CREATE TABLE identity.push_tokens (
    device_id uuid NOT NULL,
    service text NOT NULL,
    value text NOT NULL,
    stored_at timestamp with time zone NOT NULL,
    CONSTRAINT pk_push_tokens PRIMARY KEY (device_id),
    CONSTRAINT fk_push_tokens_devices_device_id FOREIGN KEY (device_id) REFERENCES identity.devices (id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX ix_push_tokens_service_value ON identity.push_tokens (service, value);

INSERT INTO identity.__ef_migrations_history (migration_id, product_version)
VALUES ('20261228214210_PushTokens', '10.0.16');

COMMIT;

