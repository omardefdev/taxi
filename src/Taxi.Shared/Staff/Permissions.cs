using System.Reflection;

namespace Taxi.Shared.Staff;

/// <summary>
/// What a staff member can be allowed to do. This is the one place of the names, and a test compares
/// them with docs/spec/04-roles-permissions.md. A page and the service behind it name the same constant.
/// </summary>
public static class Permissions
{
    // An auditor may hold a permission with one of these actions, and no other one.
    private static readonly string[] ReadingActions = ["view", "export"];

    /// <summary>All of them, in the order of the modules.</summary>
    public static IReadOnlyList<string> All { get; } =
        [.. typeof(Permissions).GetNestedTypes()
            .SelectMany(module => module.GetFields(BindingFlags.Public | BindingFlags.Static))
            .Select(field => (string)field.GetRawConstantValue()!)];

    /// <summary>Whether the permission changes nothing: its action is <c>view</c> or <c>export</c>.</summary>
    public static bool OnlyReads(string permission) =>
        ReadingActions.Contains(permission[(permission.LastIndexOf('.') + 1)..], StringComparer.Ordinal);

    public static class Identity
    {
        /// <summary>Search riders and open a rider's page.</summary>
        public const string RiderView = "perm.identity.rider.view";

        /// <summary>Block and unblock a rider.</summary>
        public const string RiderBlock = "perm.identity.rider.block";

        /// <summary>Open driver pages and the activity log of a driver.</summary>
        public const string DriverView = "perm.identity.driver.view";

        /// <summary>Create and edit driver accounts, permits and vehicle assignment.</summary>
        public const string DriverManage = "perm.identity.driver.manage";

        /// <summary>Suspend and reactivate a driver.</summary>
        public const string DriverSuspend = "perm.identity.driver.suspend";

        /// <summary>See full phone numbers.</summary>
        public const string ContactView = "perm.identity.contact.view";

        /// <summary>See staff accounts.</summary>
        public const string StaffView = "perm.identity.staff.view";

        /// <summary>Create, edit and disable staff accounts, reset two-step verification.</summary>
        public const string StaffManage = "perm.identity.staff.manage";

        /// <summary>Create and edit roles.</summary>
        public const string RoleManage = "perm.identity.role.manage";

        /// <summary>Publish a new version of the terms or the privacy policy.</summary>
        public const string DocumentPublish = "perm.identity.document.publish";
    }

    public static class Catalog
    {
        /// <summary>See service types, vehicles, zones and fare rules.</summary>
        public const string ServiceTypeView = "perm.catalog.service_type.view";

        /// <summary>Create and edit service types and their dispatch mode.</summary>
        public const string ServiceTypeManage = "perm.catalog.service_type.manage";

        /// <summary>Create and edit vehicles and vehicle types.</summary>
        public const string VehicleManage = "perm.catalog.vehicle.manage";

        /// <summary>Draw and edit zones.</summary>
        public const string ZoneManage = "perm.catalog.zone.manage";

        /// <summary>Prepare a new version of a fare rule.</summary>
        public const string FareRuleManage = "perm.catalog.fare_rule.manage";

        /// <summary>Publish a fare rule version.</summary>
        public const string FareRulePublish = "perm.catalog.fare_rule.publish";

        /// <summary>Add and edit entries of the places table.</summary>
        public const string PlaceManage = "perm.catalog.place.manage";

        /// <summary>Create and edit ride preferences.</summary>
        public const string PreferenceManage = "perm.catalog.preference.manage";
    }

    public static class Trips
    {
        /// <summary>See the trip list and the trip page.</summary>
        public const string TripView = "perm.trips.trip.view";

        /// <summary>Cancel a trip for the administration.</summary>
        public const string TripCancel = "perm.trips.trip.cancel";

        /// <summary>End a trip or confirm its cash on behalf of its driver.</summary>
        public const string TripAssist = "perm.trips.trip.assist";

        /// <summary>Read the trip code to a rider who lost it, or issue a new code after too many wrong attempts.</summary>
        public const string TripCodeView = "perm.trips.trip_code.view";
    }

    public static class Dispatch
    {
        /// <summary>Assign a trip to a driver by hand.</summary>
        public const string TripAssign = "perm.dispatch.trip.assign";

        /// <summary>Change the dispatch settings.</summary>
        public const string ParameterManage = "perm.dispatch.parameter.manage";
    }

    public static class Tracking
    {
        /// <summary>Open the live map.</summary>
        public const string LiveMapView = "perm.tracking.live_map.view";

        /// <summary>See the route of a finished trip.</summary>
        public const string TrackView = "perm.tracking.track.view";
    }

    public static class Payments
    {
        /// <summary>See payments and collected cash.</summary>
        public const string PaymentView = "perm.payments.payment.view";

        /// <summary>See cash handovers.</summary>
        public const string HandoverView = "perm.payments.handover.view";

        /// <summary>Record and correct a cash handover.</summary>
        public const string HandoverRecord = "perm.payments.handover.record";

        /// <summary>See wallets and their movements.</summary>
        public const string WalletView = "perm.payments.wallet.view";

        /// <summary>Correct a wallet with a reversing entry.</summary>
        public const string WalletAdjust = "perm.payments.wallet.adjust";

        /// <summary>Refund an electronic payment.</summary>
        public const string RefundCreate = "perm.payments.refund.create";

        /// <summary>See ledger accounts and entries.</summary>
        public const string LedgerView = "perm.payments.ledger.view";

        /// <summary>See coupons and their use.</summary>
        public const string CouponView = "perm.payments.coupon.view";

        /// <summary>Create, edit and stop coupons.</summary>
        public const string CouponManage = "perm.payments.coupon.manage";

        /// <summary>See gift cards, with hidden codes.</summary>
        public const string GiftCardView = "perm.payments.gift_card.view";

        /// <summary>Create gift cards one by one or in a batch, and cancel them.</summary>
        public const string GiftCardManage = "perm.payments.gift_card.manage";

        /// <summary>Export the codes of a batch.</summary>
        public const string GiftCardExport = "perm.payments.gift_card.export";

        /// <summary>Change the revenue and commission settings.</summary>
        public const string CommissionManage = "perm.payments.commission.manage";

        /// <summary>See settlements.</summary>
        public const string SettlementView = "perm.payments.settlement.view";

        /// <summary>Open and close a settlement.</summary>
        public const string SettlementManage = "perm.payments.settlement.manage";

        /// <summary>Set up payment gateways and their keys.</summary>
        public const string GatewayManage = "perm.payments.gateway.manage";
    }

    public static class Messaging
    {
        /// <summary>Edit notification texts.</summary>
        public const string TemplateManage = "perm.messaging.template.manage";

        /// <summary>See SMS delivery and failures.</summary>
        public const string DeliveryView = "perm.messaging.delivery.view";

        /// <summary>Create and stop announcements.</summary>
        public const string AnnouncementManage = "perm.messaging.announcement.manage";

        /// <summary>Open the notification center.</summary>
        public const string AlertView = "perm.messaging.alert.view";
    }

    public static class Support
    {
        /// <summary>See complaints.</summary>
        public const string ComplaintView = "perm.support.complaint.view";

        /// <summary>Change the status of a complaint and reply.</summary>
        public const string ComplaintHandle = "perm.support.complaint.handle";

        /// <summary>Edit the service guide.</summary>
        public const string PageManage = "perm.support.page.manage";

        /// <summary>Open the audit log.</summary>
        public const string AuditView = "perm.support.audit.view";

        /// <summary>See SOS alerts.</summary>
        public const string SosView = "perm.support.sos.view";

        /// <summary>Acknowledge and close an SOS alert.</summary>
        public const string SosHandle = "perm.support.sos.handle";

        /// <summary>Read the chat of a trip that has a complaint or an SOS alert.</summary>
        public const string ChatView = "perm.support.chat.view";
    }

    public static class Admin
    {
        /// <summary>Open the home page with the figures of the day.</summary>
        public const string DashboardView = "perm.admin.dashboard.view";

        /// <summary>Open the reports of trips and revenue.</summary>
        public const string ReportView = "perm.admin.report.view";

        /// <summary>Export a report to CSV.</summary>
        public const string ReportExport = "perm.admin.report.export";

        /// <summary>Open and export the reports for the authority.</summary>
        public const string AuthorityReportView = "perm.admin.authority_report.view";

        /// <summary>See the settings.</summary>
        public const string SettingView = "perm.admin.setting.view";

        /// <summary>Change the settings and feature flags.</summary>
        public const string SettingManage = "perm.admin.setting.manage";

        /// <summary>Open the registration and activity charts.</summary>
        public const string ChartView = "perm.admin.chart.view";
    }
}
