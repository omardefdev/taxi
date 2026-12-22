using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Staff;

/// <summary>The tables of docs/spec/04-roles-permissions.md: the initial roles, the permissions, and the marks.</summary>
internal static class RoleTable
{
    private const string Mark = "✔";

    private static readonly List<string[]> Rows =
        [.. Repository.Read("docs/spec/04-roles-permissions.md").Split('\n')
            .Where(line => line.StartsWith("| ", StringComparison.Ordinal))
            .Select(line => line.Trim().Trim('|').Split('|').Select(cell => cell.Trim().Trim('`')).ToArray())];

    /// <summary>The name and the Arabic name of every initial role.</summary>
    public static IReadOnlyList<(string Name, string Arabic)> Roles { get; } =
        [.. Rows.SkipWhile(row => row[0] != "Role").Skip(2).TakeWhile(row => row[0] != "Rule").Select(row => (row[0], row[1]))];

    public static IReadOnlyList<string> Permissions { get; } =
        [.. Rows.Where(row => row[0].StartsWith("perm.", StringComparison.Ordinal)).Select(row => row[0])];

    /// <summary>The permissions that have a mark in the column of a role.</summary>
    public static IReadOnlyList<string> Of(string role)
    {
        var column = Array.IndexOf(Rows.Single(row => row[0] == "Permission"), role);
        return [.. Rows.Where(row => row[0].StartsWith("perm.", StringComparison.Ordinal) && row[column] == Mark).Select(row => row[0])];
    }
}
