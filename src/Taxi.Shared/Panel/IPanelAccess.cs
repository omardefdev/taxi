using Microsoft.AspNetCore.Http;
using Taxi.Shared.Errors;
using Taxi.Shared.Staff;

namespace Taxi.Shared.Panel;

/// <summary>Decides whether a staff member may open a page, and records what it refuses. The module Admin implements it.</summary>
public interface IPanelAccess
{
    /// <summary>Whether the staff member has one permission of each group of the rule. A refusal is in the audit log.</summary>
    /// <param name="staff">Who asks, with the rights of this moment.</param>
    /// <param name="rule">What the page asks for.</param>
    /// <param name="page">The method and the template of the route, for the entry.</param>
    /// <param name="cancellationToken">Ends the wait.</param>
    Task<bool> AllowsAsync(StaffCaller staff, PanelRule rule, string page, CancellationToken cancellationToken);

    /// <summary>Records that the service behind a page refused its staff member.</summary>
    Task RecordRefusalAsync(StaffCaller staff, string page, CancellationToken cancellationToken);
}

/// <summary>Writes the page that shows a failure in the panel. The module Admin implements it.</summary>
public interface IPanelErrorPage
{
    /// <param name="context">The request. Its answer has not started.</param>
    /// <param name="failure">The failure. The page shows its title and its text, and nothing of the inside.</param>
    /// <param name="traceId">What the person can tell the support.</param>
    Task WriteAsync(HttpContext context, AppException failure, string traceId);
}
