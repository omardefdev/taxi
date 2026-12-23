using Taxi.Shared.Errors;
using Taxi.Shared.Requests;

namespace Taxi.Shared.Staff;

/// <summary>
/// The staff member who sends a request to the panel, with the rights of this moment. They are read
/// again for each request, so a changed role counts at the next one. It is no record, because it has a name.
/// </summary>
public sealed class StaffCaller
{
    public required Guid AccountId { get; init; }

    /// <summary>The session of the panel.</summary>
    public required Guid SessionId { get; init; }

    public required string UserName { get; init; }

    /// <summary>The name of the person.</summary>
    public required string Name { get; init; }

    /// <summary>The language of the pages of this staff member.</summary>
    public required Language Language { get; init; }

    /// <summary>The names of the roles.</summary>
    public required IReadOnlyList<LocalizedText> Roles { get; init; }

    /// <summary>What all roles together allow, as names of <see cref="Permissions"/>.</summary>
    public required IReadOnlySet<string> Permissions { get; init; }

    public bool May(string permission) => Permissions.Contains(permission);
}
