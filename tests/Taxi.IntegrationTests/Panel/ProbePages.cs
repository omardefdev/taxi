using System.Reflection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.DependencyInjection;
using Taxi.Modules.Admin.Application;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>Pages that only a test adds to the panel of the host that it starts.</summary>
internal sealed class ProbePages(ProbeState state, IRequestContext request, IStaffRoles roles, SettingService settings) : Controller
{
    public const string Handovers = "/admin/probe/handovers";
    public const string Staff = "/admin/probe/staff";
    public const string Both = "/admin/probe/both";
    public const string Either = "/admin/probe/either";
    public const string Broken = "/admin/probe/broken";
    public const string BehindIt = "/admin/probe/behind";
    public const string Setting = "/admin/probe/setting";
    public const string Drawing = "/admin/probe/drawing";

    [HttpGet(Handovers)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public IActionResult Read() => Content($"read by {request.RequireStaff().UserName}");

    [HttpPost(Handovers)]
    [NeedsPermission(Permissions.Payments.HandoverRecord)]
    public IActionResult Change()
    {
        state.Changes++;
        return Content("changed");
    }

    [HttpGet(Staff)]
    [NeedsPermission(Permissions.Identity.StaffView)]
    public IActionResult ReadStaff() => Content("staff");

    [HttpGet(Both)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    [NeedsPermission(Permissions.Identity.StaffView)]
    public IActionResult ReadBoth() => Content("both");

    /// <summary>One of two is enough, and a third one is needed beside it.</summary>
    [HttpGet(Either)]
    [NeedsPermission(Permissions.Catalog.ServiceTypeView, Permissions.Catalog.VehicleManage)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public IActionResult ReadEither() => Content("either");

    [HttpGet(Broken)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public IActionResult Break() => throw new InvalidOperationException("the inside of the server, for " + request.RequireStaff().Name);

    /// <summary>Its mark asks for less than the service behind it.</summary>
    [HttpGet(BehindIt)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public async Task<IActionResult> AskService()
    {
        await roles.DeleteAsync(request.Actor, Guid.NewGuid(), HttpContext.RequestAborted);
        return Content("deleted");
    }

    /// <summary>Changes a setting for the staff member of the request. Its mark, too, asks for less than the service.</summary>
    [HttpPost(Setting)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public async Task<IActionResult> ChangeSetting([FromForm] string value, [FromForm] long rowVersion)
    {
        await settings.ChangeAsync(new("cfg.app.config_refresh_min", "global", value, rowVersion), HttpContext.RequestAborted);
        return Content("changed");
    }

    /// <summary>
    /// A form with a map. It comes back as a page of a record does, it fails after it said so, or it leads to
    /// another page.
    /// </summary>
    [HttpPost(Drawing)]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    [ShowsMap]
    public IActionResult Draw([FromForm] string outcome)
    {
        if (outcome is not "refused")
        {
            FormShownAgain.Say(HttpContext);
        }

        return outcome switch
        {
            "400" => new ContentResult { StatusCode = 400, Content = "the form again" },
            "409" => new ContentResult { StatusCode = 409, Content = "the form again" },
            "404" => new ContentResult { StatusCode = 404, Content = "no form" },
            "redirect" => new RedirectResult(Handovers) { Permanent = false },
            "fails" or "refused" => throw new AppException(CommonErrors.VersionConflict),
            _ => Content("saved"),
        };
    }

    /// <summary>The same words of a page without a map.</summary>
    [HttpPost(Drawing + "/without")]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public IActionResult DrawWithoutMap()
    {
        FormShownAgain.Say(HttpContext);
        return new ContentResult { StatusCode = 400, Content = "the form again" };
    }

    /// <summary>A refusal of a service that is no question of permission.</summary>
    [HttpGet("/admin/probe/conflict")]
    [NeedsPermission(Permissions.Payments.HandoverView)]
    public IActionResult Conflict409() => state.Changes < 0 ? NoContent() : throw new AppException(CommonErrors.VersionConflict);
}

/// <summary>What the pages of a test have changed.</summary>
internal sealed class ProbeState
{
    public int Changes { get; set; }
}

/// <summary>The violations that ARCH-11 and ARCH-12 look for, one each.</summary>
internal sealed class WrongPages : Controller
{
    [HttpGet("/admin/wrong/nameless")]
    public IActionResult Nameless() => Content("open to nobody");

    [HttpGet("/admin/wrong/unknown")]
    [NeedsPermission("perm.identity.staff.delete")]
    public IActionResult Unknown() => Content("open to nobody");

    /// <summary>One of the two names is known.</summary>
    [HttpGet("/admin/wrong/half-known")]
    [NeedsPermission(Permissions.Identity.StaffView, "perm.identity.staff.delete")]
    public IActionResult HalfKnown() => Content("open to nobody");

    [HttpGet("/admin/wrong/empty")]
    [NeedsPermission]
    public IActionResult NoNameAtAll() => Content("open to nobody");

    [HttpGet("/outside")]
    [NeedsPermission(Permissions.Identity.StaffView)]
    public IActionResult Outside() => Content("not under the panel");

    [Route("/admin/wrong/any-method")]
    [NeedsPermission(Permissions.Identity.StaffView)]
    public IActionResult AnyMethod() => Content("any method");

    [HttpPost("/admin/wrong/unchecked")]
    [NeedsPermission(Permissions.Identity.StaffView)]
    [IgnoreAntiforgeryToken]
    public IActionResult Unchecked() => Content("switched off");
}

internal static class PanelProbe
{
    /// <summary>Adds controllers of the test to a host.</summary>
    public static void AddTo(IWebHostBuilder builder, params Type[] controllers) => builder.ConfigureServices(services =>
    {
        services.AddSingleton<ProbeState>();
        services.AddMvcCore().ConfigureApplicationPartManager(parts => parts.ApplicationParts.Add(new Controllers(controllers)));
    });

    private sealed class Controllers(Type[] types) : ApplicationPart, IApplicationPartTypeProvider
    {
        public override string Name => "The controllers of a test";

        public IEnumerable<TypeInfo> Types => types.Select(type => type.GetTypeInfo());
    }
}
