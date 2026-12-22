using System.Text.RegularExpressions;
using Taxi.Shared;

namespace Taxi.UnitTests;

public partial class ModuleNamesTests
{
    [Fact]
    public void The_names_are_the_nine_of_the_build_plan_in_its_order()
    {
        string[] expected =
        [
            "Identity", "Catalog", "Trips", "Dispatch", "Tracking", "Payments", "Messaging", "Support", "Admin",
        ];

        Assert.Equal(expected, ModuleNames.All);
    }

    [Fact]
    public void Each_name_is_there_once_also_in_lower_case()
    {
        var lower = ModuleNames.All.Select(name => name.ToLowerInvariant()).ToList();

        Assert.Equal(9, lower.Distinct(StringComparer.Ordinal).Count());
        Assert.Equal(9, lower.Count);
    }

    [Fact]
    public void Each_name_fits_the_permission_syntax_in_lower_case()
    {
        Assert.All(ModuleNames.All, name =>
            Assert.Matches(PermissionSyntax(), $"perm.{name.ToLowerInvariant()}.resource.action"));
    }

    // docs/spec/02-conventions.md section 12: lower-case words joined by underscores.
    [GeneratedRegex(@"\Aperm(\.[a-z]+(_[a-z]+)*){3}\z", RegexOptions.CultureInvariant)]
    private static partial Regex PermissionSyntax();
}
