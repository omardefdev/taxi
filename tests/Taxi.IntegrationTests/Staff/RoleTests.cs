using Taxi.IntegrationTests.Support;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>The initial roles and the rules of PLAN-06 section 3.2.</summary>
public sealed class RoleTests(StaffServer server) : IClassFixture<StaffServer>
{
    private const string FirstNames = "الاسم";

    private static readonly string[] Reading = [Permissions.Identity.StaffView, Permissions.Support.AuditView];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_new_database_has_the_five_roles_with_exactly_the_marks_of_the_specification()
    {
        await using var fresh = new TaxiHost(await NewDatabaseAsync());
        await fresh.MigrateAsync();

        var roles = await server.CallAsync<IStaffRoles, IReadOnlyList<StaffRoleView>>(
            service => service.ListAsync(Actor.System, Cancellation), fresh);

        Assert.Equal(5, RoleTable.Roles.Count);
        Assert.Equal(RoleTable.Roles, roles.Select(role => (role.Initial!, role.Name.Arabic)));
        Assert.All(roles, role => Assert.Equal(
            RoleTable.Of(role.Initial!).Order(StringComparer.Ordinal), role.Permissions.Order(StringComparer.Ordinal)));
        Assert.All(roles, role => Assert.Contains($"| `{role.Initial}` | {role.Name.English} | {role.Name.Arabic} |", Repository.Read("docs/spec/01-glossary.md"), StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_changed_role_survives_the_next_start()
    {
        var role = await FindAsync("OperationsSupervisor");
        await ChangeAsync(Actor.System, role, new("مشرف", "Supervisor", [Permissions.Trips.TripView]));

        await using var next = server.Start();
        await next.MigrateAsync();

        var after = await FindAsync("OperationsSupervisor");
        Assert.Equal(("مشرف", "Supervisor", role.RowVersion + 1), (after.Name.Arabic, after.Name.English, after.RowVersion));
        Assert.Equal([Permissions.Trips.TripView], after.Permissions);
    }

    [Fact]
    public async Task The_administrator_holds_every_permission_and_the_role_refuses_a_change()
    {
        var role = await FindAsync("SystemAdmin");

        Assert.Equal(Permissions.All, role.Permissions);
        Assert.Equal("identity.role_fixed", await StaffServer.CodeOfAsync(() => ChangeAsync(Actor.System, role, new("مدير", "Admin", []))));
        Assert.Equal("identity.role_fixed", await StaffServer.CodeOfAsync(() => DeleteAsync(Actor.System, role.Id)));
        // Not a copy of the list in the row, which a later version could not know.
        Assert.Equal([0], await server.QueryAsync<int>("SELECT cardinality(permissions) FROM identity.staff_roles WHERE initial = 'SystemAdmin'"));
    }

    [Fact]
    public async Task An_auditor_takes_only_permissions_that_change_nothing()
    {
        var role = await FindAsync("Auditor");
        var form = new StaffRoleForm(role.Name.Arabic, role.Name.English, [Permissions.Identity.StaffView, Permissions.Admin.ReportExport]);

        Assert.Equal("identity.role_read_only", await StaffServer.CodeOfAsync(
            () => ChangeAsync(Actor.System, role, form with { Permissions = [.. form.Permissions, Permissions.Identity.RiderBlock] })));
        Assert.Equal(role.Permissions, (await FindAsync("Auditor")).Permissions);
        await ChangeAsync(Actor.System, role, form);
        Assert.Equal(form.Permissions, (await FindAsync("Auditor")).Permissions);
    }

    [Fact]
    public async Task A_role_that_staff_hold_cannot_be_deleted()
    {
        var id = await CreateAsync(Actor.System, new(FirstNames + " أ", "Held role", Reading));
        var account = await server.CreateAsync(StaffServer.NewName(), "Held role");

        Assert.Equal("identity.role_in_use", await StaffServer.CodeOfAsync(() => DeleteAsync(Actor.System, id)));
        await Assert.ThrowsAsync<Npgsql.PostgresException>(() => server.ExecuteAsync($"DELETE FROM identity.staff_roles WHERE id = '{id}'"));

        var other = await server.RolesAsync("Accountant");
        await server.CallAsync<IStaffAccounts>(service => service.ChangeAsync(Actor.System, account.Id, "سارة", other, 1, Cancellation));
        await DeleteAsync(Actor.System, id);
        Assert.Equal("common.not_found", await StaffServer.CodeOfAsync(() => DeleteAsync(Actor.System, id)));
    }

    [Fact]
    public async Task A_role_needs_two_names_of_its_own_and_known_permissions()
    {
        await CreateAsync(Actor.System, new(FirstNames + " ب", "Taken name", Reading));

        Assert.Equal("identity.role_exists", await StaffServer.CodeOfAsync(() => CreateAsync(Actor.System, new("اسم آخر", "taken NAME", []))));
        Assert.Equal("identity.role_exists", await StaffServer.CodeOfAsync(() => CreateAsync(Actor.System, new(FirstNames + " ب", "Another name", []))));
        var refusal = await Assert.ThrowsAsync<Taxi.Shared.Errors.AppException>(
            () => CreateAsync(Actor.System, new(" ", "Tab\u202Ename", ["perm.identity.staff.delete"])));
        Assert.Equal(
            ["nameArabic required", "nameEnglish malformed", "permissions unknown_value"],
            refusal.Fields!.Select(field => $"{field.Key} {field.Value.Single().Code}").Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Nobody_widens_the_own_role_and_an_old_version_changes_nothing()
    {
        var id = await CreateAsync(Actor.System, new(FirstNames + " ج", "Role keeper", [Permissions.Identity.RoleManage]));
        var account = await server.CreateAsync(StaffServer.NewName(), "Role keeper");
        var keeper = Actor.Of(StaffServer.Caller(account.Id, Permissions.Identity.RoleManage));
        var own = await FindAsync(id);
        var other = await FindAsync("CustomerService");

        Assert.Equal("identity.own_account", await StaffServer.CodeOfAsync(
            () => ChangeAsync(keeper, own, new(own.Name.Arabic, own.Name.English, Permissions.All))));
        await ChangeAsync(keeper, other, new(other.Name.Arabic, other.Name.English, Reading));
        Assert.Equal("common.version_conflict", await StaffServer.CodeOfAsync(
            () => ChangeAsync(keeper, other, new(other.Name.Arabic, other.Name.English, []))));
        Assert.Equal(Reading, (await FindAsync("CustomerService")).Permissions);
    }

    [Fact]
    public async Task Every_change_of_a_role_needs_its_permission()
    {
        var reader = Actor.Of(StaffServer.Caller(Guid.NewGuid(), Permissions.All.Except([Permissions.Identity.RoleManage])));
        var stranger = Actor.Of(StaffServer.Caller(Guid.NewGuid(), Permissions.Trips.TripView));
        var role = await FindAsync("Accountant");

        Assert.Equal("common.permission_denied", await StaffServer.CodeOfAsync(() => CreateAsync(reader, new("دور", "Role", []))));
        Assert.Equal("common.permission_denied", await StaffServer.CodeOfAsync(() => ChangeAsync(reader, role, new("دور", "Role", []))));
        Assert.Equal("common.permission_denied", await StaffServer.CodeOfAsync(() => DeleteAsync(reader, role.Id)));
        Assert.Equal("common.permission_denied", await StaffServer.CodeOfAsync(
            () => server.CallAsync<IStaffRoles>(service => service.ListAsync(stranger, Cancellation))));
    }

    private Task<Guid> CreateAsync(Actor actor, StaffRoleForm form) =>
        server.CallAsync<IStaffRoles, Guid>(service => service.CreateAsync(actor, form, Cancellation));

    private Task ChangeAsync(Actor actor, StaffRoleView role, StaffRoleForm form) =>
        server.CallAsync<IStaffRoles>(service => service.ChangeAsync(actor, role.Id, form, role.RowVersion, Cancellation));

    private Task DeleteAsync(Actor actor, Guid id) =>
        server.CallAsync<IStaffRoles>(service => service.DeleteAsync(actor, id, Cancellation));

    private async Task<StaffRoleView> FindAsync(string initial) => await FindAsync((await server.RolesAsync(initial))[0]);

    private async Task<StaffRoleView> FindAsync(Guid id) =>
        (await server.CallAsync<IStaffRoles, IReadOnlyList<StaffRoleView>>(service => service.ListAsync(Actor.System, Cancellation)))
            .Single(role => role.Id == id);

    private Task<string> NewDatabaseAsync() => server.NewDatabaseAsync();
}
