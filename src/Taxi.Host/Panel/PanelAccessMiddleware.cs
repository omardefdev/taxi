using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Taxi.Host.Requests;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.Host.Panel;

/// <summary>
/// Stands before every page of the panel: the session, the token against forged requests, and the
/// permission, in this order. It works from the outside, so a page is protected without a line of its
/// own, and no mark on a page switches a check off. A page that names no permission stays closed.
/// </summary>
internal sealed class PanelAccessMiddleware(RequestDelegate next, IAntiforgery antiforgery)
{
    public async Task InvokeAsync(HttpContext context, RequestContext request)
    {
        if (!PanelRoutes.Contains(context.Request.Path))
        {
            await next(context);
            return;
        }

        // Not of the browser: Arabic is the default of the panel, until somebody chooses.
        request.Language = context.Request.Cookies[PanelCookies.Language] == Languages.English ? Language.English : Language.Arabic;
        if (context.GetEndpoint() is not RouteEndpoint endpoint)
        {
            await next(context);
            return;
        }

        var template = "/" + endpoint.RoutePattern.RawText?.Trim('/');
        var page = $"{context.Request.Method} {template}";
        var rule = PanelRules.Find(template, endpoint.Metadata)
            ?? throw new InvalidOperationException($"{page} names no permission, so nobody may open it (ARCH-11).");

        var isActivity = endpoint.Metadata.GetMetadata<NoActivity>() is null;
        if (await FindStaffAsync(context, isActivity) is { } staff)
        {
            request.Staff = staff;
            request.Language = staff.Language;
        }
        else if (rule.NeedsSession)
        {
            if (!isActivity)
            {
                // Nobody would see the sign-in. The cookie stays, so that the next page can say what happened.
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            await SendToSignInAsync(context);
            return;
        }

        await RefuseForgedAsync(context);
        await OpenAsync(context, request.Staff, rule, page);
    }

    private async Task OpenAsync(HttpContext context, StaffCaller? staff, PanelRule rule, string page)
    {
        if (staff is null)
        {
            await next(context);
            return;
        }

        var access = context.RequestServices.GetRequiredService<IPanelAccess>();
        if (!await access.AllowsAsync(staff, rule, page, context.RequestAborted))
        {
            SeeOther(context, PanelRoutes.AccessDenied);
            return;
        }

        try
        {
            await next(context);
        }
        catch (AppException refusal) when (refusal.Error == CommonErrors.PermissionDenied && !context.Response.HasStarted)
        {
            // The service behind the page asks for the same permission, and has changed nothing.
            context.Response.Clear();
            await access.RecordRefusalAsync(staff, page, context.RequestAborted);
            SeeOther(context, PanelRoutes.AccessDenied);
        }
    }

    /// <summary>The staff member of the cookie, when its session is still open on the server.</summary>
    private static async Task<StaffCaller?> FindStaffAsync(HttpContext context, bool isActivity)
    {
        var ticket = await context.AuthenticateAsync(PanelCookies.Session);
        if (!Guid.TryParse(ticket.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var session))
        {
            return null;
        }

        var sessions = context.RequestServices.GetRequiredService<IStaffSessions>();
        var staff = isActivity
            ? await sessions.FindAsync(session, context.RequestAborted)
            : (await sessions.FindOpenAsync([session], context.RequestAborted)).SingleOrDefault();
        if (staff is not null)
        {
            // Ties the tokens of the forms to this session.
            context.User = ticket.Principal!;
        }

        return staff;
    }

    /// <summary>A form of another site does not have the token, and neither has a form of an earlier session.</summary>
    private async Task RefuseForgedAsync(HttpContext context)
    {
        if (HttpMethods.IsGet(context.Request.Method))
        {
            return;
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException failure)
        {
            throw new AppException(CommonErrors.FormExpired, cause: failure);
        }
    }

    private static async Task SendToSignInAsync(HttpContext context)
    {
        if (!context.Request.Cookies.ContainsKey(PanelCookies.Session))
        {
            SeeOther(context, PanelRoutes.SignIn);
            return;
        }

        await context.SignOutAsync(PanelCookies.Session);
        SeeOther(context, PanelRoutes.SignIn + "?session=ended");
    }

    /// <summary>The browser asks for the other page with a <c>GET</c>, whatever it sent here.</summary>
    private static void SeeOther(HttpContext context, string address)
    {
        context.Response.StatusCode = StatusCodes.Status303SeeOther;
        context.Response.Headers.Location = address;
    }
}
