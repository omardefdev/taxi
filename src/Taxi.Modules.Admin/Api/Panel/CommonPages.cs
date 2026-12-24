using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>The pages that belong to no module.</summary>
internal sealed class CommonPages(IRequestContext request, IStaffAccounts accounts) : PanelPages
{
    /// <summary>Names the staff member and the roles. PLAN-31 replaces it with the home page.</summary>
    [HttpGet(PanelRoutes.Home)]
    public IActionResult Home() => View("Home");

    /// <summary>The map at its first view, for everybody who is signed in. PLAN-31 replaces it with the live map.</summary>
    [HttpGet(PanelRoutes.Map)]
    [ShowsMap]
    public IActionResult Map() => View("Map", new PanelMap());

    /// <summary>A refused page sends the browser here. The refusal is in the audit log already.</summary>
    [HttpGet(PanelRoutes.AccessDenied)]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View("Failure", new PanelFailure(CommonErrors.PermissionDenied.Title, CommonErrors.PermissionDenied.Detail, TraceId: null));
    }

    /// <summary>The language switch. A signed-in staff member keeps the choice in the account.</summary>
    [HttpPost(PanelRoutes.Language)]
    public async Task<IActionResult> ChooseLanguage()
    {
        var language = Field("language") == Languages.English ? Language.English : Language.Arabic;
        if (request.Staff is { } staff)
        {
            await accounts.SpeakAsync(staff, language, HttpContext.RequestAborted);
        }

        Remember(language);
        return SeeOther(Field("returnTo") is { } address && IsPage(address) ? address : PanelRoutes.Home);
    }

    /// <summary>Whether an address is one of the panel, so that no form leads to another site.</summary>
    private static bool IsPage(string address) =>
        address.All(sign => sign is > ' ' and < '\u007F' and not '\\')
        && (address == PanelRoutes.Prefix || address.StartsWith(PanelRoutes.Prefix + "/", StringComparison.Ordinal));
}
