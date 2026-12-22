using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Identity;

/// <summary>The sign-in in two steps, on one address, and the sign-out (PLAN-06 section 3.5).</summary>
[Area("Identity")]
internal sealed class SignInPages(IStaffSignIn signIn, IRequestContext request) : PanelPages
{
    private const string Use = "sign-in";

    /// <summary>The second step for somebody whose password was right a moment ago, and else the first one.</summary>
    [HttpGet(PanelRoutes.SignIn)]
    public async Task<IActionResult> Show()
    {
        if (request.Staff is not null)
        {
            return SeeOther(PanelRoutes.Home);
        }

        var notice = Request.Query["session"] == "ended" ? PanelText.SessionEnded
            : Request.Query["step"] == "expired" ? PanelText.StepExpired
            : (PanelText?)null;
        return notice is null && !Request.Query.ContainsKey("start") && await KeptAsync(Use) is not null
            ? View("SecondStep", new SignInView())
            : View("FirstStep", new SignInView { Notice = notice });
    }

    [HttpPost(PanelRoutes.SignIn)]
    public async Task<IActionResult> Send()
    {
        // A second sign-in in the same browser would leave the first session open behind it.
        return request.Staff is not null ? SeeOther(PanelRoutes.Home)
            : Request.Form.ContainsKey("code") ? await CheckCodeAsync()
            : await CheckPasswordAsync();
    }

    [HttpPost(PanelRoutes.SignOut)]
    public async Task<IActionResult> Leave()
    {
        await signIn.SignOutAsync(request.RequireStaff(), HttpContext.RequestAborted);
        await HttpContext.SignOutAsync(PanelCookies.Session);
        return SeeOther(PanelRoutes.SignIn);
    }

    private async Task<IActionResult> CheckPasswordAsync()
    {
        var userName = Field("userName");
        if (await signIn.CheckPasswordAsync(userName, Field("password"), HttpContext.RequestAborted) is not { } proof)
        {
            return Refused("FirstStep");
        }

        await KeepAsync(Use, proof);
        return SeeOther(PanelRoutes.SignIn);
    }

    private async Task<IActionResult> CheckCodeAsync()
    {
        if (await KeptAsync(Use) is not { } proof)
        {
            return SeeOther(PanelRoutes.SignIn + "?step=expired");
        }

        if (await signIn.CheckCodeAsync(proof, Field("code"), HttpContext.RequestAborted) is not { } session)
        {
            return Refused("SecondStep");
        }

        await ForgetAsync();
        await HttpContext.SignInAsync(PanelCookies.Session, new(new ClaimsIdentity(
            [new(ClaimTypes.NameIdentifier, session.ToString())], PanelCookies.Session)));
        return SeeOther(PanelRoutes.Home);
    }

    /// <summary>The same words for every reason. What was typed is not shown again.</summary>
    private ViewResult Refused(string step)
    {
        Response.StatusCode = StatusCodes.Status400BadRequest;
        return View(step, new SignInView { IsRefused = true });
    }
}

/// <summary>What a step of the sign-in shows beside its fields.</summary>
internal sealed record SignInView
{
    public PanelText? Notice { get; init; }

    public bool IsRefused { get; init; }
}
