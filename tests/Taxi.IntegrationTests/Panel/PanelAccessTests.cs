using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-06-g and AC-06-h: the session on the server, and the permission of a page.</summary>
public sealed class PanelAccessTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string Ended = "/admin/sign-in?session=ended";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    // The session

    [Fact]
    public async Task A_session_stays_open_with_a_request_every_29_minutes_and_ends_after_31_without_one()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            for (var request = 0; request < 6; request++)
            {
                server.Staff.Clock.Advance(TimeSpan.FromMinutes(29));
                Assert.Equal(200, (await browser.GetAsync("/admin")).Status);
            }

            server.Staff.Clock.Advance(TimeSpan.FromMinutes(31));
            await AssertEndedAsync(browser, person, "Idle");
            // The browser has forgotten the cookie, so the next request is one of a stranger.
            Assert.Equal("/admin/sign-in", (await browser.GetAsync("/admin")).Location);
        }
    }

    [Fact]
    public async Task The_idle_time_is_the_one_of_the_setting_at_that_moment()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            server.Staff.Clock.Advance(TimeSpan.FromMinutes(6));
            Assert.Equal(200, (await browser.GetAsync("/admin")).Status);
            await ChangeAsync("5", 0);
            try
            {
                server.Staff.Clock.Advance(TimeSpan.FromMinutes(6));
                await AssertEndedAsync(browser, person, "Idle");
            }
            finally
            {
                await ChangeAsync("30", 1);
            }
        }

        Task ChangeAsync(string minutes, long rowVersion) => server.Staff.CallAsync<SettingService>(
            service => service.ChangeAsync(new("cfg.auth.staff_idle_min", "global", minutes, rowVersion), Cancellation));
    }

    [Theory]
    [InlineData("AccountDisabled")]
    [InlineData("PasswordChanged")]
    [InlineData("SecondStepChanged")]
    public async Task It_ends_at_the_next_request_after_a_change_of_the_account(string reason)
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using var second = await server.BrowserOfAsync(person);
        using (browser)
        {
            Assert.Equal(200, (await browser.GetAsync("/admin")).Status);
            await server.Staff.CallAsync<IStaffAccounts>(service => reason switch
            {
                "AccountDisabled" => service.DisableAsync(Actor.System, person.Id, Cancellation),
                "PasswordChanged" => service.ResetPasswordAsync(Actor.System, person.Id, Cancellation),
                _ => service.ResetSecondStepAsync(Actor.System, person.Id, Cancellation),
            });

            await AssertEndedAsync(browser, person, reason);
            Assert.Equal(Ended, (await second.GetAsync("/admin")).Location);
        }
    }

    [Fact]
    public async Task A_copy_of_the_cookie_of_a_signed_out_session_opens_nothing()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using var thief = new Browser(server.Host);
        thief.SetCookie(PanelCookies.Session, browser.Cookie(PanelCookies.Session)!);
        using var other = await server.BrowserOfAsync(person);
        using (browser)
        {
            Assert.Equal(200, (await thief.GetAsync("/admin")).Status);
            await browser.OpenAsync("/admin");
            await browser.SendAsync("/admin/sign-out");

            Assert.Null(browser.Cookie(PanelCookies.Session));
            Assert.Equal(Ended, (await thief.GetAsync("/admin")).Location);
            // The other session of the same person stays open.
            Assert.Equal(200, (await other.GetAsync("/admin")).Status);
        }
    }

    [Fact]
    public async Task A_cookie_that_the_server_did_not_make_opens_nothing()
    {
        using var stranger = new Browser(server.Host);
        stranger.SetCookie(PanelCookies.Session, "CfDJ8AAAA");
        Assert.Equal(Ended, (await stranger.GetAsync("/admin")).Location);

        using var guess = Browser.Of(server.Host, Guid.NewGuid());
        Assert.Equal(Ended, (await guess.GetAsync("/admin")).Location);
    }

    [Fact]
    public async Task Every_server_reads_the_cookie_and_an_open_session_survives_a_change_of_each_key()
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        var newKey = TaxiHost.NewKey();
        using (browser)
        {
            try
            {
                await AssertOpenAsync(TaxiHost.PanelKey);
                // The steps of docs/dev/README.md section 6.
                await AssertOpenAsync(TaxiHost.PanelKey, newKey);
                await AssertOpenAsync(newKey, TaxiHost.PanelKey);
                await AssertOpenAsync(newKey);
                await AssertOpenAsync(newKey, signingKey: TaxiHost.NewKey());
            }
            finally
            {
                await AssertOpenAsync(TaxiHost.PanelKey, newKey);
            }
        }

        async Task AssertOpenAsync(string current, string? previous = null, string? signingKey = null)
        {
            await using var host = server.Staff.Start(builder =>
            {
                builder.UseSetting("Identity:PanelKeys:Current", current);
                builder.UseSetting("Identity:PanelKeys:Previous", previous);
                builder.UseSetting("Identity:SigningKeys:Current", signingKey ?? TaxiHost.SigningKey);
            });
            using var same = new Browser(host, browser.Cookies);
            Assert.Equal(200, (await same.OpenAsync("/admin")).Status);
            // A form as well, whose token the same keys protect.
            Assert.Equal(200, (await same.SendAsync("/admin/language", ("language", "ar"))).Status);
        }
    }

    // The permission

    [Fact]
    public async Task A_role_opens_the_pages_of_its_permissions_and_no_other()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            Assert.Equal((200, $"read by {person.UserName}"), await OpenAsync(browser, ProbePages.Handovers));

            var refused = await browser.GetAsync(ProbePages.Staff);
            Assert.Equal((303, "/admin/access-denied"), (refused.Status, refused.Location));
            Assert.Equal((403, "لا تملك الصلاحية"), (await browser.OpenAsync(ProbePages.Staff) is var page ? page.Status : 0, page.Title));
            // Two marks add up.
            Assert.Equal("/admin/access-denied", (await browser.GetAsync(ProbePages.Both)).Location);
        }

        Assert.Equal(
            [
                "GET /admin/probe/both missing_permissions=>perm.identity.staff.view",
                "GET /admin/probe/staff missing_permissions=>perm.identity.staff.view",
                "GET /admin/probe/staff missing_permissions=>perm.identity.staff.view",
            ],
            await server.RefusalsAsync(person));
    }

    [Theory]
    [InlineData("Accountant", true)] // sees service types and handovers
    [InlineData("CustomerService", false)] // sees service types only
    public async Task Of_a_mark_with_two_permissions_one_is_enough(string role, bool isOpen)
    {
        var (person, browser) = await server.SignInAsync(role);
        using (browser)
        {
            var answer = await browser.GetAsync(ProbePages.Either);
            Assert.Equal(isOpen ? (200, null) : (303, "/admin/access-denied"), (answer.Status, answer.Location));
        }

        Assert.Equal(isOpen ? [] : ["GET /admin/probe/either missing_permissions=>perm.payments.handover.view"], await server.RefusalsAsync(person));
    }

    [Fact]
    public async Task The_other_permission_of_a_mark_opens_the_page_too_and_a_refusal_names_both()
    {
        var (_, browser) = await server.SignInWithAsync(Permissions.Catalog.VehicleManage, Permissions.Payments.HandoverView);
        var (stranger, other) = await server.SignInWithAsync(Permissions.Payments.HandoverView);
        using (browser)
        using (other)
        {
            Assert.Equal((200, "either"), await OpenAsync(browser, ProbePages.Either));
            Assert.Equal("/admin/access-denied", (await other.GetAsync(ProbePages.Either)).Location);
        }

        Assert.Equal(
            ["GET /admin/probe/either missing_permissions=>perm.catalog.service_type.view,perm.catalog.vehicle.manage"],
            await server.RefusalsAsync(stranger));
    }

    [Fact]
    public async Task A_refused_request_changes_nothing_and_leaves_an_entry()
    {
        var (auditor, browser) = await server.SignInAsync("Auditor");
        var (accountant, second) = await server.SignInAsync("Accountant");
        var state = server.Host.Services.GetRequiredService<ProbeState>();
        using (browser)
        using (second)
        {
            var before = state.Changes;
            await browser.OpenAsync("/admin");
            Assert.Equal("/admin/access-denied", (await browser.PostAsync(ProbePages.Handovers, TokenOf(browser))).Location);
            Assert.Equal(before, state.Changes);

            await second.OpenAsync("/admin");
            Assert.Equal((200, "changed"), (await second.PostAsync(ProbePages.Handovers, TokenOf(second)) is var page ? page.Status : 0, page.Html));
            Assert.Equal(before + 1, state.Changes);
        }

        Assert.Equal(["POST /admin/probe/handovers missing_permissions=>perm.payments.handover.record"], await server.RefusalsAsync(auditor));
        Assert.Empty(await server.RefusalsAsync(accountant));
    }

    [Fact]
    public async Task A_forged_request_changes_nothing_and_leaves_no_entry_in_the_name_of_its_victim()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        var (_, other) = await server.SignInAsync("Accountant");
        var state = server.Host.Services.GetRequiredService<ProbeState>();
        using (browser)
        using (other)
        {
            var before = state.Changes;
            await browser.OpenAsync("/admin");
            await other.OpenAsync("/admin");

            Assert.Equal(400, (await browser.PostAsync(ProbePages.Handovers)).Status);
            Assert.Equal(400, (await browser.PostAsync(ProbePages.Handovers, ("__RequestVerificationToken", "x"))).Status);
            // A token that is right, for the session of somebody else.
            Assert.Equal(400, (await browser.PostAsync(ProbePages.Handovers, TokenOf(other))).Status);
            Assert.Equal(before, state.Changes);
        }

        Assert.Empty(await server.RefusalsAsync(person));
    }

    [Fact]
    public async Task A_removed_permission_is_missing_at_the_next_request_without_a_new_sign_in()
    {
        var name = "Counter " + Guid.NewGuid().ToString("N")[..8];
        var form = new StaffRoleForm("عدّاد " + name, name, [Permissions.Payments.HandoverView]);
        var role = await server.Staff.CallAsync<IStaffRoles, Guid>(service => service.CreateAsync(Actor.System, form, Cancellation));
        var (_, browser) = await server.SignInAsync(name);
        using (browser)
        {
            Assert.Equal(200, (await browser.GetAsync(ProbePages.Handovers)).Status);

            await server.Staff.CallAsync<IStaffRoles>(service => service.ChangeAsync(
                Actor.System, role, form with { Permissions = [Permissions.Identity.StaffView] }, 1, Cancellation));

            Assert.Equal("/admin/access-denied", (await browser.GetAsync(ProbePages.Handovers)).Location);
            Assert.Equal(200, (await browser.GetAsync(ProbePages.Staff)).Status);
        }
    }

    [Fact]
    public async Task A_request_without_a_session_is_sent_to_the_sign_in_and_leaves_no_entry()
    {
        using var stranger = new Browser(server.Host);
        const string Count = "SELECT count(*) FROM admin.outbox_events WHERE body ->> 'action' = 'admin.access.refused' AND body ->> 'actorId' IS NULL";

        foreach (var address in (string[])["/admin", "/ADMIN", ProbePages.Staff, ProbePages.Handovers, "/admin/access-denied"])
        {
            var answer = await stranger.GetAsync(address);
            Assert.Equal((303, "/admin/sign-in"), (answer.Status, answer.Location));
        }

        Assert.Equal((303, "/admin/sign-in"), (await stranger.PostAsync(ProbePages.Handovers) is var page ? page.Status : 0, page.Location));
        Assert.Equal([0L], await server.Staff.QueryAsync<long>(Count));
    }

    [Fact]
    public async Task The_service_behind_a_page_checks_the_permission_itself_and_its_refusal_leaves_an_entry()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            Assert.Equal((403, "لا تملك الصلاحية"), (await browser.OpenAsync(ProbePages.BehindIt) is var page ? page.Status : 0, page.Title));
        }

        Assert.Equal(["GET /admin/probe/behind"], await server.RefusalsAsync(person));
    }

    [Fact]
    public async Task The_entry_of_a_refused_access_reaches_the_log_with_its_owner_and_its_trace()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.GetAsync(ProbePages.Staff);
        }

        await EventHost.WaitUntilAsync(async () => await server.Staff.QueryAsync<string>(
            $"""
            SELECT concat_ws(' ', actor_name, subject_kind, subject_id, trace_id ~ '^[0-9a-f]+$')
            FROM support.audit_entries WHERE actor_id = '{person.Id}' AND action = 'admin.access.refused'
            """) is [var entry] && entry == $"{person.UserName} page GET /admin/probe/staff t");
    }

    private static (string, string?) TokenOf(Browser browser) =>
        browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");

    private static async Task<(int, string)> OpenAsync(Browser browser, string address)
    {
        var page = await browser.GetAsync(address);
        return (page.Status, page.Html);
    }

    private async Task AssertEndedAsync(Browser browser, Person person, string reason)
    {
        var answer = await browser.GetAsync("/admin");
        Assert.Equal((303, Ended), (answer.Status, answer.Location));
        Assert.Null(browser.Cookie(PanelCookies.Session));
        Assert.Contains(reason, await server.Staff.QueryAsync<string>(
            $"SELECT end_reason FROM identity.staff_sessions WHERE account_id = '{person.Id}' AND ended_at IS NOT NULL"));
    }
}
