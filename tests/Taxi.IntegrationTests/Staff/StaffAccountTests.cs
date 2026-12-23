using Taxi.Shared.Errors;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>The rules of PLAN-06 section 3.1, and the one about the last administrator.</summary>
public sealed class StaffAccountTests(StaffServer server) : IClassFixture<StaffServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("sam", true)]
    [InlineData("  S.am_h-9  ", true)]
    [InlineData("abcdefghijklmnopqrstuvwxyz012345", true)]
    [InlineData("ab", false)]
    [InlineData("abcdefghijklmnopqrstuvwxyz0123456", false)]
    [InlineData("سامر", false)]
    [InlineData("sam haddad", false)]
    [InlineData("sam@taxi", false)]
    [InlineData("sam١٢", false)]
    public async Task A_user_name_has_its_form(string userName, bool isRight)
    {
        if (isRight)
        {
            Assert.Equal(userName.Trim(), (await server.ViewAsync((await server.CreateAsync(userName, "Accountant")).Id)).UserName);
        }
        else
        {
            var refusal = await Assert.ThrowsAsync<AppException>(() => server.CreateAsync(userName, "Accountant"));
            Assert.Equal("userName", Assert.Single(refusal.Fields!).Key);
        }
    }

    [Fact]
    public async Task A_user_name_is_unique_without_regard_to_case()
    {
        var name = StaffServer.NewName();
        await server.CreateAsync(name, "Accountant");

        Assert.Equal("identity.staff_exists", await StaffServer.CodeOfAsync(() => server.CreateAsync(name.ToUpperInvariant(), "Auditor")));
    }

    [Fact]
    public async Task An_account_needs_a_name_and_a_known_role_and_can_hold_several()
    {
        var refusal = await Assert.ThrowsAsync<AppException>(() => server.CallAsync<IStaffAccounts>(service => service.CreateAsync(
            Actor.System, new() { UserName = StaffServer.NewName(), Name = "1", Roles = [Guid.NewGuid()] }, Cancellation)));
        Assert.Equal(["name", "roles"], refusal.Fields!.Keys.Order(StringComparer.Ordinal));
        Assert.Equal("common.validation_failed", await StaffServer.CodeOfAsync(() => server.CreateAsync(StaffServer.NewName())));

        var account = await server.ViewAsync((await server.CreateAsync(StaffServer.NewName(), "Accountant", "CustomerService")).Id);
        Assert.Equal((await server.RolesAsync("Accountant", "CustomerService")).Order(), account.Roles.Order());
        Assert.Equal((false, false, false), (account.HasPassword, account.HasSecondStep, account.IsDisabled));
    }

    [Fact]
    public async Task Nobody_changes_the_own_roles_or_ends_the_own_access()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "Accountant")).Id;
        var own = Actor.Of(StaffServer.Caller(id, Permissions.All));

        Assert.Equal("identity.own_account", await RefusedAsync(service => service.DisableAsync(own, id, Cancellation)));
        Assert.Equal("identity.own_account", await RefusedAsync(service => service.ResetPasswordAsync(own, id, Cancellation)));
        Assert.Equal("identity.own_account", await RefusedAsync(service => service.ResetSecondStepAsync(own, id, Cancellation)));
        var more = await server.RolesAsync("Accountant", "SystemAdmin");
        Assert.Equal("identity.own_account", await RefusedAsync(service => service.ChangeAsync(own, id, "سارة", more, 1, Cancellation)));

        // The own name is no right.
        var same = await server.RolesAsync("Accountant");
        await server.CallAsync<IStaffAccounts>(service => service.ChangeAsync(own, id, "سارة علي", same, 1, Cancellation));
        var after = await server.ViewAsync(id);
        Assert.Equal(("سارة علي", 2L, false), (after.Name, after.RowVersion, after.IsDisabled));
        Assert.Equal(same, after.Roles);
    }

    [Fact]
    public async Task An_account_is_disabled_and_enabled_and_never_deleted()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "Accountant")).Id;

        await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, id, Cancellation));
        Assert.True((await server.ViewAsync(id)).IsDisabled);
        await server.CallAsync<IStaffAccounts>(service => service.EnableAsync(Actor.System, id, Cancellation));
        Assert.False((await server.ViewAsync(id)).IsDisabled);

        Assert.DoesNotContain(typeof(IStaffAccounts).GetMethods(), method => method.Name.StartsWith("Delete", StringComparison.Ordinal));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => server.ExecuteAsync($"DELETE FROM identity.staff_accounts WHERE id = '{id}'"));
    }

    [Fact]
    public async Task A_change_of_the_roles_raises_the_version_and_an_old_version_changes_nothing()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "Accountant")).Id;
        var roles = await server.RolesAsync("Auditor");
        await server.CallAsync<IStaffAccounts>(service => service.ChangeAsync(Actor.System, id, "سارة حداد", roles, 1, Cancellation));

        Assert.Equal("common.version_conflict", await RefusedAsync(
            service => service.ChangeAsync(Actor.System, id, "سارة علي", roles, 1, Cancellation)));
        var after = await server.ViewAsync(id);
        Assert.Equal(("سارة حداد", 2L), (after.Name, after.RowVersion));
        Assert.Equal(roles, after.Roles);
    }

    [Fact]
    public async Task The_last_administrator_who_can_sign_in_stays_one()
    {
        var first = await AdministratorAsync();
        var second = await AdministratorAsync();
        // This one has not finished the setup, and that one is disabled: neither can sign in.
        await server.CreateAsync(StaffServer.NewName(), "SystemAdmin");
        var disabled = await AdministratorAsync();
        await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, disabled, Cancellation));
        var accountant = await server.RolesAsync("Accountant");

        // One of two may go. Both at the same moment may not.
        var outcomes = await Task.WhenAll(((Guid[])[first, second]).Select(async id =>
        {
            try
            {
                await server.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, id, Cancellation));
                return "disabled";
            }
            catch (AppException refusal)
            {
                return refusal.Error.Code;
            }
        }));
        Assert.Equal(["disabled", "identity.last_administrator"], outcomes.Order(StringComparer.Ordinal));

        var last = (await server.ViewAsync(first)).IsDisabled ? second : first;
        Assert.Equal("identity.last_administrator", await RefusedAsync(
            service => service.ChangeAsync(Actor.System, last, "سارة حداد", accountant, 1, Cancellation)));
        await AdministratorAsync();
        await server.CallAsync<IStaffAccounts>(service => service.ChangeAsync(Actor.System, last, "سارة حداد", accountant, 1, Cancellation));
        Assert.Equal(accountant, (await server.ViewAsync(last)).Roles);
    }

    [Fact]
    public async Task Every_call_needs_its_permission()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "Accountant")).Id;
        var reader = Actor.Of(StaffServer.Caller(Guid.NewGuid(), Permissions.All.Except([Permissions.Identity.StaffManage])));
        var stranger = Actor.Of(StaffServer.Caller(Guid.NewGuid(), Permissions.All.Except([Permissions.Identity.StaffView])));
        Func<IStaffAccounts, Actor, Task>[] changes =
        [
            (service, actor) => service.CreateAsync(actor, new() { UserName = StaffServer.NewName() }, Cancellation),
            (service, actor) => service.ChangeAsync(actor, id, "سارة", [], 1, Cancellation),
            (service, actor) => service.DisableAsync(actor, id, Cancellation),
            (service, actor) => service.EnableAsync(actor, id, Cancellation),
            (service, actor) => service.CreateSetupLinkAsync(actor, id, Cancellation),
            (service, actor) => service.ResetPasswordAsync(actor, id, Cancellation),
            (service, actor) => service.ResetSecondStepAsync(actor, id, Cancellation),
        ];

        foreach (var change in changes)
        {
            Assert.Equal("common.permission_denied", await RefusedAsync(service => change(service, reader)));
        }

        Assert.Equal("common.permission_denied", await RefusedAsync(service => service.ListAsync(stranger, Cancellation)));
        Assert.Equal("common.permission_denied", await RefusedAsync(service => service.GetAsync(stranger, id, Cancellation)));
        Assert.Contains(
            await server.CallAsync<IStaffAccounts, IReadOnlyList<StaffAccountView>>(service => service.ListAsync(reader, Cancellation)),
            account => account.Id == id);
    }

    [Fact]
    public async Task An_account_that_does_not_exist_is_not_found()
    {
        var nobody = Guid.NewGuid();

        Assert.Equal("common.not_found", await RefusedAsync(service => service.GetAsync(Actor.System, nobody, Cancellation)));
        Assert.Equal("common.not_found", await RefusedAsync(service => service.DisableAsync(Actor.System, nobody, Cancellation)));
        Assert.Equal("common.not_found", await RefusedAsync(service => service.CreateSetupLinkAsync(Actor.System, nobody, Cancellation)));
    }

    [Fact]
    public async Task The_owner_chooses_the_language()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "Accountant")).Id;

        await server.CallAsync<IStaffAccounts>(service => service.SpeakAsync(StaffServer.Caller(id), Language.English, Cancellation));

        Assert.Equal(Language.English, (await server.ViewAsync(id)).Language);
    }

    /// <summary>An administrator who could sign in. The setup itself is tested elsewhere.</summary>
    private async Task<Guid> AdministratorAsync()
    {
        var id = (await server.CreateAsync(StaffServer.NewName(), "SystemAdmin")).Id;
        await server.ExecuteAsync(
            $"UPDATE identity.staff_credentials SET password_hash = 'x', second_step_set_at = now() WHERE account_id = '{id}'");
        return id;
    }

    private Task<string> RefusedAsync(Func<IStaffAccounts, Task> call) =>
        StaffServer.CodeOfAsync(() => server.CallAsync(call));
}
