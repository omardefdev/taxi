using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>
/// The base of every controller of the panel. A form is read by hand, field by field: the framework
/// writes the arguments of an action into its log, and keeps them for the next page.
/// </summary>
internal abstract class PanelPages : Controller
{
    /// <summary>One field of the form, as it was typed, or null.</summary>
    protected string? Field(string name) => Request.Form[name] is [{ Length: > 0 } value] ? value : null;

    /// <summary>
    /// After a change, the browser opens another page with a <c>GET</c>. A repeated load then repeats no
    /// change. The result of the framework would write the address into the log.
    /// </summary>
    protected static IActionResult SeeOther(string address) => new SeeOtherResult(address);

    /// <summary>Keeps the proof of a password until the next form.</summary>
    /// <param name="use">What it is for. It is worth nothing in another place.</param>
    /// <param name="proof">What the service gave.</param>
    protected Task KeepAsync(string use, StaffProof proof) => HttpContext.SignInAsync(
        PanelCookies.Step,
        new(new ClaimsIdentity(
            [new(ClaimTypes.NameIdentifier, proof.AccountId.ToString()), new("stamp", proof.Stamp), new("use", use)], PanelCookies.Step)));

    /// <summary>The proof that an earlier form left, or null when there is none or its time is over.</summary>
    protected async Task<StaffProof?> KeptAsync(string use)
    {
        var ticket = (await HttpContext.AuthenticateAsync(PanelCookies.Step)).Principal;
        return ticket?.FindFirstValue("use") == use
            && Guid.TryParse(ticket.FindFirstValue(ClaimTypes.NameIdentifier), out var account)
            && ticket.FindFirstValue("stamp") is { } stamp
                ? new(account, stamp)
                : null;
    }

    protected Task ForgetAsync() => HttpContext.SignOutAsync(PanelCookies.Step);

    /// <summary>The pages speak this language before the next sign-in as well.</summary>
    protected void Remember(Language language) => Response.Cookies.Append(PanelCookies.Language, Languages.CodeOf(language), new()
    {
        Path = PanelRoutes.Prefix,
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        IsEssential = true,
        MaxAge = TimeSpan.FromDays(365),
    });

    private sealed class SeeOtherResult(string address) : IActionResult
    {
        public Task ExecuteResultAsync(ActionContext context)
        {
            context.HttpContext.Response.StatusCode = StatusCodes.Status303SeeOther;
            context.HttpContext.Response.Headers.Location = address;
            return Task.CompletedTask;
        }
    }
}
