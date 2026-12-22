using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Staff;
using Taxi.Modules.Admin.Application;
using Taxi.Modules.Identity.Application.Staff;
using Taxi.Shared.Audit;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Audit;

/// <summary>AC-06-j: every kind of entry of PLAN-06 section 3.7, with its author, its fields and the time of its change.</summary>
public sealed partial class AuditEntryTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string FromPage = " from " + PanelServer.Address;

    private readonly List<string> _expected = [];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Every_kind_of_entry_is_written_with_its_author_its_fields_and_the_time_of_the_change()
    {
        var staff = server.Staff;
        var (admin, office) = await server.SignInAsync("SystemAdmin");
        var actor = Actor.Of(StaffServer.Caller(admin.Id, Permissions.All, admin.UserName));
        var accountant = await staff.RolesAsync("Accountant");
        var from = staff.Clock.GetUtcNow() + TimeSpan.FromSeconds(1);

        // Roles and accounts
        var role = Guid.Empty;
        await StepAsync(
            async () => role = await staff.CallAsync<IStaffRoles, Guid>(
                service => service.CreateAsync(actor, new("المناوب", "Shift", [Permissions.Trips.TripView]), Cancellation)),
            () => $"{admin.UserName} identity.role.created role {role} name_ar: > المناوب; name_en: > Shift; permissions: > perm.trips.trip.view");
        await StepAsync(
            () => staff.CallAsync<IStaffRoles>(service => service.ChangeAsync(
                actor, role, new("المناوب", "Shift", [Permissions.Trips.TripView, Permissions.Support.AuditView]), 1, Cancellation)),
            () => $"{admin.UserName} identity.role.changed role {role} permissions: perm.trips.trip.view > perm.trips.trip.view, perm.support.audit.view");
        var userName = StaffServer.NewName();
        var link = "";
        var id = Guid.Empty;
        await StepAsync(
            async () =>
            {
                var account = await staff.CallAsync<IStaffAccounts, NewStaffAccount>(service => service.CreateAsync(
                    actor, new() { UserName = userName, Name = "عمر", Roles = accountant }, Cancellation));
                (id, link) = (account.Id, account.Link.Token);
            },
            () => $"{admin.UserName} identity.setup_link.created staff_account {id} setup_link: hidden",
            () => $"{admin.UserName} identity.staff_account.created staff_account {id} user_name: > {userName}; name: > عمر; roles: > Accountant");
        await StepAsync(
            () => staff.CallAsync<IStaffAccounts>(service => service.ChangeAsync(actor, id, "عمر علي", [.. accountant, role], 1, Cancellation)),
            () => $"{admin.UserName} identity.staff_account.changed staff_account {id} name: عمر > عمر علي; roles: Accountant > Accountant, Shift");

        // What the owner does, on the pages
        using var browser = new Browser(server.Host);
        await browser.OpenAsync("/admin/setup/" + link);
        var password = StaffServer.NewPassword();
        await StepAsync(
            () => browser.SendAsync(null, ("password", password), ("passwordAgain", password)),
            () => $"{userName} identity.password.set staff_account {id} password: hidden" + FromPage);
        var phone = new AuthenticatorApp(Secret().Match(browser.Page.Html).Groups[1].Value);
        await StepAsync(
            () => browser.SendAsync(null, ("appCode", phone.Code())),
            () => $"{userName} identity.second_step.set_up staff_account {id} second_step: hidden; recovery_codes: hidden" + FromPage);
        await browser.OpenAsync("/admin/sign-in");
        await StepAsync(
            () => browser.SendAsync(null, ("userName", password[..20]), ("password", password)),
            () => "system identity.staff.sign_in_failed staff_account unknown reason: > unknown_user_name" + FromPage);
        await StepAsync(
            () => browser.SendAsync(null, ("userName", userName), ("password", "wrong")),
            () => $"{userName} identity.staff.sign_in_failed staff_account {id} reason: > wrong_password" + FromPage);
        await browser.SendAsync(null, ("userName", userName), ("password", password));
        await StepAsync(
            () => browser.SendAsync(null, ("code", phone.Code())),
            () => $"{userName} identity.staff.signed_in staff_account {id} second_step: > authenticator_app" + FromPage);
        await StepAsync(
            () => browser.OpenAsync(ProbePages.Staff),
            () => $"{userName} admin.access.refused page GET /admin/probe/staff missing_permissions: > perm.identity.staff.view" + FromPage);
        await browser.OpenAsync("/admin");
        await StepAsync(
            () => browser.PostAsync(ProbePages.Setting, TokenOf(browser), ("value", "15"), ("rowVersion", "0")),
            () => $"{userName} admin.access.refused page POST /admin/probe/setting" + FromPage);
        await browser.OpenAsync("/admin");
        await StepAsync(
            () => browser.SendAsync("/admin/sign-out"),
            () => $"{userName} identity.staff.signed_out staff_account {id}" + FromPage);

        // A setting, by a person and by the system
        using (office)
        {
            await office.OpenAsync("/admin");
            await StepAsync(
                async () => Assert.Equal(200, (await office.PostAsync(ProbePages.Setting, TokenOf(office), ("value", "15"), ("rowVersion", "0"))).Status),
                () => $"{admin.UserName} admin.setting.changed setting cfg.app.config_refresh_min global value: 60 > 15" + FromPage);
        }

        await StepAsync(
            () => staff.CallAsync<SettingService>(service => service.ChangeAsync(new("cfg.app.config_refresh_min", "global", "20", 1), Cancellation)),
            () => "system admin.setting.changed setting cfg.app.config_refresh_min global value: 15 > 20");

        // The end of an access
        await StepAsync(
            () => staff.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(actor, id, Cancellation)),
            () => $"{admin.UserName} identity.password.reset staff_account {id} password: hidden");
        await StepAsync(
            () => staff.CallAsync<IStaffAccounts>(service => service.ResetSecondStepAsync(actor, id, Cancellation)),
            () => $"{admin.UserName} identity.second_step.reset staff_account {id} second_step: hidden");
        await StepAsync(
            () => staff.CallAsync<IStaffAccounts>(service => service.DisableAsync(actor, id, Cancellation)),
            () => $"{admin.UserName} identity.staff_account.disabled staff_account {id} state: Active > Disabled");
        await StepAsync(
            () => staff.CallAsync<IStaffAccounts>(service => service.EnableAsync(actor, id, Cancellation)),
            () => $"{admin.UserName} identity.staff_account.enabled staff_account {id} state: Disabled > Active");
        var spare = await staff.CallAsync<IStaffRoles, Guid>(service => service.CreateAsync(Actor.System, new("احتياط", "Spare", [Permissions.Trips.TripView]), Cancellation));
        await StepAsync(
            () => staff.CallAsync<IStaffRoles>(service => service.DeleteAsync(actor, spare, Cancellation)),
            () => $"{admin.UserName} identity.role.deleted role {spare} name_ar: احتياط >; name_en: Spare >; permissions: perm.trips.trip.view >");

        var entries = await EntriesAsync(from, spare);
        Assert.Equal(_expected, entries);
        // A kind that a later change adds is missing here until somebody adds a step for it.
        var kinds = typeof(StaffAudit).GetFields(BindingFlags.Public | BindingFlags.Static).Select(field => (string)field.GetRawConstantValue()!)
            .Where(name => name.Contains('.', StringComparison.Ordinal)).Append(PanelAccess.Refused).Append(SettingService.Changed);
        Assert.Equal(kinds.Order(StringComparer.Ordinal), entries.Select(entry => entry.Split(' ')[2]).Distinct().Order(StringComparer.Ordinal));
    }

    /// <summary>One change, a second after the one before, and the entries that it leaves.</summary>
    private async Task StepAsync(Func<Task> change, params Func<string>[] entries)
    {
        server.Staff.Clock.Advance(TimeSpan.FromSeconds(1));
        var time = server.Staff.Clock.GetUtcNow().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        await change();
        _expected.AddRange(entries.Select(entry => $"{time} {entry()}"));
    }

    /// <summary>What the reading service shows, the oldest first.</summary>
    private async Task<List<string>> EntriesAsync(DateTimeOffset from, Guid spare)
    {
        var auditor = StaffServer.Caller(Guid.NewGuid(), Permissions.Support.AuditView);
        var filter = new AuditFilter { From = from, PageSize = AuditFilter.LargestPage };
        List<string> entries = [];
        await EventHost.WaitUntilAsync(async () =>
        {
            var page = await server.Staff.CallAsync<IAuditReader, AuditPage>(service => service.ReadAsync(auditor, filter, Cancellation));
            entries = [.. page.Entries.Where(entry => entry.SubjectId != spare.ToString() || entry.Action != StaffAudit.RoleCreated)
                .Select(Describe).Order(StringComparer.Ordinal)];
            return entries.Count >= _expected.Count;
        });
        return entries;
    }

    private static string Describe(AuditEntryView entry)
    {
        var changes = entry.Changes.Select(change => change.Kind == AuditValueKind.Hidden
            ? $"{change.Field}: hidden"
            : $"{change.Field}: {string.Join(", ", change.Before)} > {string.Join(", ", change.After)}".Replace("  ", " ", StringComparison.Ordinal).TrimEnd());
        var parts = string.Create(
            CultureInfo.InvariantCulture,
            $"{entry.OccurredAt:HH:mm:ss} {entry.ActorName ?? "system"} {entry.Action} {entry.SubjectKind} {entry.SubjectId} {string.Join("; ", changes)}").TrimEnd();
        return entry.NetworkAddress is { } address ? $"{parts} from {address}" : parts;
    }

    private static (string, string?) TokenOf(Browser browser) =>
        browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");

    [GeneratedRegex("<span class=\"code\">([A-Z2-7 ]{16,})</span>")]
    private static partial Regex Secret();
}
