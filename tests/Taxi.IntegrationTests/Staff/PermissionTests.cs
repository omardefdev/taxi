using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Staff;

/// <summary>The names in the code against docs/spec/04-roles-permissions.md, in both directions.</summary>
public class PermissionTests
{
    [Fact]
    public void The_permissions_of_the_code_are_exactly_those_of_the_specification()
    {
        Assert.Equal(60, RoleTable.Permissions.Count);
        Assert.Equal(RoleTable.Permissions.Order(StringComparer.Ordinal), Permissions.All.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Every_permission_is_declared_in_its_module_and_named_after_its_parts()
    {
        var declared = typeof(Permissions).GetNestedTypes().SelectMany(
            module => module.GetFields(), (module, field) => (Name: $"{module.Name}.{field.Name}", Value: (string)field.GetRawConstantValue()!));

        Assert.All(declared, permission =>
        {
            var parts = permission.Value.Split('.');
            Assert.Equal(permission.Name, $"{Pascal(parts[1])}.{Pascal(parts[2])}{Pascal(parts[3])}");
        });
    }

    [Theory]
    [InlineData(Permissions.Support.AuditView, true)]
    [InlineData(Permissions.Admin.ReportExport, true)]
    [InlineData(Permissions.Payments.HandoverRecord, false)]
    [InlineData(Permissions.Identity.StaffManage, false)]
    public void Only_view_and_export_change_nothing(string permission, bool onlyReads)
    {
        Assert.Equal(onlyReads, Permissions.OnlyReads(permission));
    }

    private static string Pascal(string text) =>
        string.Concat(text.Split('_').Select(word => char.ToUpperInvariant(word[0]) + word[1..]));
}
