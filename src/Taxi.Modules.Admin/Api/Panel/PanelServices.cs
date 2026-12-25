using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.WebEncoders;
using Taxi.Shared.Panel;

namespace Taxi.Modules.Admin.Api.Panel;

/// <summary>The pages of the panel: MVC with compiled views, and the cookies.</summary>
internal static class PanelServices
{
    /// <summary>How long somebody may take between two forms of a sign-in or of a setup.</summary>
    public static readonly TimeSpan StepLifetime = TimeSpan.FromMinutes(10);

    // The session on the server decides. The browser forgets the cookie when it closes.
    private static readonly TimeSpan Unlimited = TimeSpan.FromDays(3650);

    public static void AddPanel(this IServiceCollection services)
    {
        services.AddMvcCore()
            .AddViews()
            .AddRazorViewEngine()
            .ConfigureApplicationPartManager(Choose);
        services.AddOptions<MvcOptions>().Configure<IHostEnvironment>(
            (options, environment) => options.Conventions.Add(new PagesOfDevelopment(environment)));
        services.Configure<RazorViewEngineOptions>(LookForViews);
        // Arabic stays readable in the source of a page. What HTML needs is still escaped.
        services.Configure<WebEncoderOptions>(options => options.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

        services.AddAuthentication()
            .AddCookie(PanelCookies.Session, options => Protect(options, PanelCookies.Session, Unlimited))
            .AddCookie(PanelCookies.Step, options => Protect(options, PanelCookies.Step, StepLifetime));
        services.AddAntiforgery(Protect);

        services.AddHttpContextAccessor();
        services.AddScoped<PanelView>();
        services.AddScoped<HomeLinks>();
        services.AddScoped<IPanelErrorPage, PanelErrorPage>();
    }

    public static void MapPanel(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapControllers();
        endpoints.MapGet(PanelRoutes.Style, () => TypedResults.Bytes(Style.Value, "text/css; charset=utf-8")).ExcludeFromDescription();
        endpoints.MapGet(PanelRoutes.File, PanelFiles.Open)
            .WithMetadata(new NoActivity(), new KeptByBrowser(), new ShowsMapAttribute())
            .ExcludeFromDescription();
    }

    private static readonly Lazy<byte[]> Style = new(() => PanelFiles.Read("panel.css"));

    /// <summary>Only the pages of this module. The framework would look through every assembly of the server.</summary>
    private static void Choose(ApplicationPartManager parts)
    {
        var module = typeof(PanelServices).Assembly;
        parts.ApplicationParts.Clear();
        foreach (var part in ApplicationPartFactory.GetApplicationPartFactory(module).GetApplicationParts(module))
        {
            parts.ApplicationParts.Add(part);
        }

        parts.FeatureProviders.Remove(parts.FeatureProviders.OfType<ControllerFeatureProvider>().Single());
        parts.FeatureProviders.Add(new InternalControllers());
    }

    /// <summary>The folder of an area has the name of the module whose work its pages show (BUILD-PLAN).</summary>
    private static void LookForViews(RazorViewEngineOptions options)
    {
        const string Shared = "/Api/Panel/Views/{0}.cshtml";
        options.ViewLocationFormats.Clear();
        options.ViewLocationFormats.Add(Shared);
        options.AreaViewLocationFormats.Clear();
        options.AreaViewLocationFormats.Add("/Api/{2}/Views/{0}.cshtml");
        options.AreaViewLocationFormats.Add(Shared);
    }

    private static void Protect(CookieAuthenticationOptions options, string name, TimeSpan lifetime)
    {
        options.ExpireTimeSpan = lifetime;
        options.SlidingExpiration = false;
        options.Cookie = Protected(new CookieBuilder(), name);
    }

    private static void Protect(AntiforgeryOptions options)
    {
        options.Cookie = Protected(new SecureCookie(), PanelCookies.Form);
        // The library refuses to work over plain HTTP when it is asked for a secure cookie, and the proxy
        // of an installation speaks plain HTTP to the server. So the cookie itself says that it is secure.
        options.Cookie.SecurePolicy = CookieSecurePolicy.None;
        options.HeaderName = null;
        // The header of the panel is stricter.
        options.SuppressXFrameOptionsHeader = true;
    }

    private static CookieBuilder Protected(CookieBuilder cookie, string name)
    {
        cookie.Name = name;
        cookie.Path = PanelRoutes.Prefix;
        cookie.HttpOnly = true;
        cookie.SecurePolicy = CookieSecurePolicy.Always;
        cookie.SameSite = SameSiteMode.Strict;
        cookie.IsEssential = true;
        return cookie;
    }

    private sealed class SecureCookie : CookieBuilder
    {
        public override CookieOptions Build(HttpContext context, DateTimeOffset expiresFrom)
        {
            var options = base.Build(context, expiresFrom);
            options.Secure = true;
            return options;
        }
    }

    /// <summary>The types of a module are internal, and the framework takes only public controllers.</summary>
    private sealed class InternalControllers : ControllerFeatureProvider
    {
        protected override bool IsController(TypeInfo typeInfo) =>
            typeInfo is { IsClass: true, IsAbstract: false } && typeInfo.IsAssignableTo(typeof(ControllerBase));
    }
}
