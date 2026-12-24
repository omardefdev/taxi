using Taxi.Shared.Staff;

namespace Taxi.Shared.Panel;

/// <summary>
/// The mark of a page or an action of the panel: the staff member needs this permission. Several marks
/// add up, and a mark on a controller counts for each of its actions.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class NeedsPermissionAttribute(string permission) : Attribute
{
    /// <summary>One of <see cref="Permissions"/>.</summary>
    public string Permission { get; } = permission;
}

/// <summary>
/// The mark of an address that a page asks for by itself, such as the hub. Such a request is no activity
/// of the staff member, so it does not keep the session open. Without a session it is refused, and not
/// sent to the sign-in.
/// </summary>
public sealed record NoActivity;

/// <summary>What a page of the panel asks of whoever opens it.</summary>
/// <param name="NeedsSession">Whether somebody has to be signed in.</param>
/// <param name="Permissions">The permissions, all of them.</param>
public sealed record PanelRule(bool NeedsSession, IReadOnlyList<string> Permissions);

/// <summary>
/// Who may open a page. Every page and every action names its permission with
/// <see cref="NeedsPermissionAttribute"/>. The few that need none are the two lists here, and only here (ARCH-11).
/// </summary>
public static class PanelRules
{
    /// <summary>Open without a session.</summary>
    public static IReadOnlyList<string> WithoutSession { get; } =
        [PanelRoutes.SignIn, PanelRoutes.Setup, PanelRoutes.Language, PanelRoutes.Style, PanelRoutes.File];

    /// <summary>Open with any session.</summary>
    public static IReadOnlyList<string> WithAnySession { get; } =
        [PanelRoutes.Home, PanelRoutes.SignOut, PanelRoutes.AccessDenied, PanelRoutes.Hub, PanelRoutes.Map];

    /// <summary>The rule of a page, or null when it names nothing that the system knows. Such a page stays closed.</summary>
    /// <param name="page">The template of the route, and not the address of a request.</param>
    /// <param name="marks">The metadata of the endpoint.</param>
    public static PanelRule? Find(string page, IEnumerable<object> marks)
    {
        var permissions = marks.OfType<NeedsPermissionAttribute>().Select(mark => mark.Permission).Distinct().ToList();
        if (permissions.Count > 0)
        {
            return permissions.All(permission => Permissions.All.Contains(permission)) ? new(NeedsSession: true, permissions) : null;
        }

        return WithoutSession.Contains(page) ? new(NeedsSession: false, [])
            : WithAnySession.Contains(page) ? new(NeedsSession: true, [])
            : null;
    }
}
