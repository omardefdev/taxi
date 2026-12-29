using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.AspNetCore.Routing;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The pages that the home page links to. Each page says itself who may open it, so this class knows no
/// permission. PLAN-31 puts the menu of the shell in its place.
/// </summary>
internal sealed class HomeLinks(EndpointDataSource endpoints, IRequestContext request)
{
    private static readonly IReadOnlyList<(string Address, PanelText Text)> All =
    [
        (PanelRoutes.Map, PanelText.Map),
        (PanelRoutes.ServiceTypes, PanelText.ServiceTypes),
        (PanelRoutes.VehicleTypes, PanelText.VehicleTypes),
        (PanelRoutes.Vehicles, PanelText.Vehicles),
        (PanelRoutes.Zones, PanelText.Zones),
        (PanelRoutes.FareRules, PanelText.FareRules),
        (PanelRoutes.Places, PanelText.Places),
        (PanelRoutes.NotificationTexts, PanelText.NotificationTexts),
    ];

    /// <summary>The ones that the signed-in staff member may open.</summary>
    public IEnumerable<(string Address, PanelText Text)> List() => All.Where(link => MayOpen(link.Address));

    private bool MayOpen(string address)
    {
        var page = endpoints.Endpoints.OfType<RouteEndpoint>().Single(endpoint =>
            "/" + endpoint.RoutePattern.RawText?.TrimStart('/') == address
            && endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods is ["GET"]);
        return PanelRules.Find(address, page.Metadata) is { } rule && rule.Permissions.All(anyOf => anyOf.Any(request.Actor.May));
    }
}
