using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Taxi.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The roles of docs/spec/04-roles-permissions.md, once. What staff change later stays changed.
            // SystemAdmin has an empty list, because it holds every permission, also a later one.
            migrationBuilder.Sql(
                """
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
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM identity.staff_roles WHERE id::text LIKE '0193f000-0000-7000-8000-%'");
        }
    }
}
