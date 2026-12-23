using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application.Realtime;
using Taxi.Shared.Panel;
using Taxi.Shared.Realtime;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Realtime;

/// <summary>AdminHub: the session of the panel, the permissions, and the life of a connection (AC-08-c, AC-08-d).</summary>
public sealed class PanelHubTests(RealtimeServer server) : IClassFixture<RealtimeServer>
{
    private static readonly TimeSpan HalfAMinute = TimeSpan.FromSeconds(30);

    // Permissions that these roles hold, or do not hold, in docs/spec/04-roles-permissions.md.
    private const string OfAuditor = Permissions.Support.AuditView;
    private const string OfAdministrator = Permissions.Identity.RoleManage;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private StaffServer Staff => server.Staff;

    private TaxiHost Host => server.Staff.Host;

    // Who may connect

    [Theory]
    [InlineData("SystemAdmin")]
    [InlineData("Accountant")]
    public async Task Every_open_session_connects(string role)
    {
        var (_, _, browser) = await SignInAsync(role);

        await using var channel = await ChannelClient.OfAsync(Host, browser);

        Assert.True(channel.IsOpen);
    }

    [Fact]
    public async Task Without_an_open_session_nobody_connects()
    {
        using var nobody = new Browser(Host);
        await AssertRefusedAsync(nobody);

        using var stranger = Browser.Of(Host, Guid.NewGuid());
        await AssertRefusedAsync(stranger);

        var (_, session, browser) = await SignInAsync("Auditor");
        await SignOutAsync(session);
        await AssertRefusedAsync(browser);
    }

    [Fact]
    public async Task A_refused_connection_leaves_the_message_about_the_end_to_the_next_page()
    {
        var (_, session, browser) = await SignInAsync("Auditor");
        await SignOutAsync(session);

        await AssertRefusedAsync(browser);

        Assert.Equal("/admin/sign-in?session=ended", (await browser.GetAsync(PanelRoutes.Home)).Location);
    }

    [Theory]
    [InlineData("https://elsewhere.example")]
    [InlineData("http://localhost")]
    [InlineData("https://localhost:8443")]
    [InlineData("https://localhost.elsewhere.example")]
    [InlineData("null")]
    public async Task A_connection_that_another_site_starts_is_refused(string origin)
    {
        // Even when a browser sent the cookie, which it does not.
        var (_, _, browser) = await SignInAsync("SystemAdmin");

        await AssertRefusedAsync(browser, origin);
    }

    [Fact]
    public async Task The_hub_has_no_address_for_a_form()
    {
        var (_, _, browser) = await SignInAsync("SystemAdmin");

        Assert.Equal(404, (await browser.PostAsync(RealtimeRoutes.Admin + "/negotiate")).Status);
        Assert.Equal(405, (await browser.PostAsync(RealtimeRoutes.Admin)).Status);
    }

    // What a connection receives

    [Fact]
    public async Task A_connection_receives_by_the_permissions_of_its_staff_member()
    {
        var (_, _, auditor) = await SignInAsync("Auditor");
        var (_, _, administrator) = await SignInAsync("SystemAdmin");
        await using var ofAuditor = await ChannelClient.OfAsync(Host, auditor);
        await using var ofAdministrator = await ChannelClient.OfAsync(Host, administrator);

        await SendAsync(OfAdministrator, "roles");
        await SendAsync(OfAuditor, "audit");

        await ofAuditor.WaitForAsync("audit");
        await ofAdministrator.WaitForAsync("audit");
        Assert.Equal(["audit"], ofAuditor.Notes);
        Assert.Equal(["roles", "audit"], ofAdministrator.Notes);
    }

    // The life of a connection

    [Fact]
    public async Task The_channel_does_not_keep_a_session_open()
    {
        var (_, session, browser) = await SignInAsync("Auditor");
        await using var channel = await ChannelClient.OfAsync(Host, browser);
        var before = await LastRequestAsync(session);

        // The page is forgotten. It loses its connection now and then, and opens another one.
        Staff.Clock.Advance(TimeSpan.FromMinutes(29));
        await using var again = await ChannelClient.OfAsync(Host, browser);
        await AssertAliveAsync(channel);
        await AssertAliveAsync(again);
        Assert.Equal(before, await LastRequestAsync(session));

        Staff.Clock.Advance(TimeSpan.FromMinutes(2));

        await channel.WaitForCloseAsync();
        await again.WaitForCloseAsync();
        await AssertRefusedAsync(browser);
    }

    [Fact]
    public async Task A_page_that_somebody_uses_keeps_the_session_and_its_connection()
    {
        var (_, _, browser) = await SignInAsync("Auditor");
        await using var channel = await ChannelClient.OfAsync(Host, browser);

        for (var time = 0; time < 3; time++)
        {
            Staff.Clock.Advance(TimeSpan.FromMinutes(20));
            Assert.Equal(200, (await browser.GetAsync(PanelRoutes.Home)).Status);
        }

        await AssertAliveAsync(channel);
    }

    [Theory]
    [InlineData("a sign-out")]
    [InlineData("a disabled account")]
    [InlineData("a new password")]
    [InlineData("another role")]
    [InlineData("other permissions of the role")]
    public async Task A_connection_closes_within_half_a_minute_after(string change)
    {
        var role = await NewRoleAsync(OfAuditor);
        var (person, session, browser) = await SignInAsync(role);
        var (_, _, colleague) = await SignInAsync("Auditor");
        await using var channel = await ChannelClient.OfAsync(Host, browser);
        await using var ofColleague = await ChannelClient.OfAsync(Host, colleague);
        await AssertAliveAsync(channel);

        await (change switch
        {
            "a sign-out" => SignOutAsync(session),
            "a disabled account" => Staff.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, person.Id, Cancellation)),
            "a new password" => Staff.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(Actor.System, person.Id, Cancellation)),
            "another role" => ChangeRolesAsync(person.Id, "CustomerService"),
            _ => ChangePermissionsAsync(role, OfAuditor, Permissions.Identity.RiderView),
        });
        Staff.Clock.Advance(HalfAMinute);

        await channel.WaitForCloseAsync();
        await AssertAliveAsync(ofColleague);
    }

    [Fact]
    public async Task After_a_changed_permission_the_next_connection_receives_by_the_new_ones()
    {
        var role = await NewRoleAsync(OfAuditor);
        var (_, _, browser) = await SignInAsync(role);
        await using var before = await ChannelClient.OfAsync(Host, browser);

        await ChangePermissionsAsync(role, OfAdministrator);
        Staff.Clock.Advance(HalfAMinute);
        await before.WaitForCloseAsync();
        await using var after = await ChannelClient.OfAsync(Host, browser);

        await SendAsync(OfAuditor, "audit");
        await SendAsync(OfAdministrator, "roles");
        await after.WaitForAsync("roles");
        Assert.Equal(["roles"], after.Notes);
    }

    [Fact]
    public async Task One_connection_more_than_the_limit_closes_the_oldest()
    {
        var (_, _, browser) = await SignInAsync("Auditor");
        await using var oldest = await ChannelClient.OfAsync(Host, browser);
        await using var second = await ChannelClient.OfAsync(Host, browser);
        var rest = new List<ChannelClient>();
        for (var number = 2; number < RealtimeTimes.ConnectionsOfPanel; number++)
        {
            rest.Add(await ChannelClient.OfAsync(Host, browser));
        }

        await AssertAliveAsync(oldest);

        rest.Add(await ChannelClient.OfAsync(Host, browser));

        await oldest.WaitForCloseAsync();
        await AssertAliveAsync(second);
        await AssertAliveAsync(rest[^1]);
        foreach (var channel in rest)
        {
            await channel.DisposeAsync();
        }
    }

    private async Task<(Person Person, Guid Session, Browser Browser)> SignInAsync(string role)
    {
        var person = await Staff.JoinAsync(role);
        var session = (await Staff.SignInAsync(person))!.Value;
        return (person, session, Browser.Of(Host, session));
    }

    private Task SignOutAsync(Guid session)
    {
        var caller = StaffServer.Caller(Guid.NewGuid(), []);
        return Staff.CallAsync<IStaffSignIn>(service => service.SignOutAsync(
            new()
            {
                AccountId = caller.AccountId,
                SessionId = session,
                UserName = caller.UserName,
                Name = caller.Name,
                Language = caller.Language,
                Roles = [],
                Permissions = caller.Permissions,
            },
            Cancellation));
    }

    /// <summary>A role of its own, so that no other test holds it. Returns its English name.</summary>
    private async Task<string> NewRoleAsync(params string[] permissions)
    {
        var name = "Role " + Guid.NewGuid().ToString("N")[..12];
        await Staff.CallAsync<IStaffRoles, Guid>(service => service.CreateAsync(Actor.System, FormOf(name, permissions), Cancellation));
        return name;
    }

    private async Task ChangePermissionsAsync(string role, params string[] permissions)
    {
        var known = await Staff.CallAsync<IStaffRoles, IReadOnlyList<StaffRoleView>>(service => service.ListAsync(Actor.System, Cancellation));
        var changing = known.Single(one => one.Name.English == role);
        await Staff.CallAsync<IStaffRoles>(service => service.ChangeAsync(
            Actor.System, changing.Id, FormOf(role, permissions), changing.RowVersion, Cancellation));
    }

    private async Task ChangeRolesAsync(Guid id, params string[] roles)
    {
        var account = await Staff.ViewAsync(id);
        var held = await Staff.RolesAsync(roles);
        await Staff.CallAsync<IStaffAccounts>(service => service.ChangeAsync(
            Actor.System, id, account.Name, held, account.RowVersion, Cancellation));
    }

    private static StaffRoleForm FormOf(string name, string[] permissions) =>
        new("دور " + name[5..], name, permissions);

    private Task<List<DateTime>> LastRequestAsync(Guid session) =>
        Staff.QueryAsync<DateTime>($"SELECT last_request_at FROM identity.staff_sessions WHERE id = '{session}'");

    private Task SendAsync(string permission, string note) =>
        RealtimeServer.SendNowAsync(Host, RealtimeReceiver.StaffWith(permission), new ProbeNews(note));

    /// <summary>Everybody here holds this permission. A connection is alive when a message comes through it.</summary>
    private async Task AssertAliveAsync(ChannelClient channel)
    {
        var note = Guid.NewGuid().ToString();
        await SendAsync(OfAuditor, note);
        await channel.WaitForAsync(note);
        Assert.True(channel.IsOpen);
    }

    private async Task AssertRefusedAsync(Browser browser, string origin = "https://localhost")
    {
        var refusal = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await using var channel = await ChannelClient.OfAsync(Host, browser, origin);
        });
        Assert.EndsWith("status code: 403", refusal.Message, StringComparison.Ordinal);
    }
}
