using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Panel;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// ARCH-11 and ARCH-12 of PLAN-06 section 3.6. They read the endpoints of the real host, so a page
/// that somebody adds later does not escape them. docs/dev/README.md says what they mean for a new page.
/// </summary>
public sealed class PanelRuleTests(PanelServer server) : IClassFixture<PanelServer>
{
    [Fact]
    public async Task ARCH_11_every_page_and_action_of_the_panel_names_its_permission_or_is_in_the_list()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);
        var pages = EndpointsOf(host);

        Assert.Equal([], Nameless(pages));
        // Each line of the list is a page that exists, so an old line does not open a new page.
        var templates = pages.Select(TemplateOf).Where(PanelRoutesHas).ToHashSet();
        Assert.All(PanelRules.WithoutSession.Concat(PanelRules.WithAnySession), page => Assert.Contains(page, templates));
    }

    [Fact]
    public async Task ARCH_12_every_action_names_its_method_and_none_switches_the_check_of_the_token_off()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase);

        Assert.Equal([], Unprotected(EndpointsOf(host)));
    }

    [Fact]
    public async Task ARCH_12_every_action_that_is_no_GET_refuses_a_request_without_the_token()
    {
        var (_, browser) = await server.SignInAsync("SystemAdmin");
        using (browser)
        {
            var actions = EndpointsOf(server.Host).Where(page => PanelRoutesHas(TemplateOf(page)))
                .SelectMany(page => MethodsOf(page).Where(method => !HttpMethods.IsGet(method)), (page, method) => (method, Template: TemplateOf(page)))
                .ToList();

            Assert.NotEmpty(actions);
            foreach (var (method, template) in actions)
            {
                var address = template.Replace("{token}", "x", StringComparison.Ordinal).Replace("{id:guid}", Guid.NewGuid().ToString(), StringComparison.Ordinal);
                var answer = await browser.RequestAsync(new(new(method), address));
                Assert.Equal((template, 400, "انتهت صلاحية الصفحة"), (template, answer.Status, answer.Title));
            }
        }
    }

    [Fact]
    public async Task The_rules_find_every_violation_of_the_sample()
    {
        await using var host = new TaxiHost(TaxiHost.NoDatabase, builder => PanelProbe.AddTo(builder, typeof(WrongPages)));
        var pages = EndpointsOf(host);

        Assert.Equal(
            [
                "/admin/wrong/empty names no permission", "/admin/wrong/half-known names no permission", "/admin/wrong/nameless names no permission",
                "/admin/wrong/unknown names no permission", "/outside is a page outside the panel",
            ],
            Nameless(pages).Order(StringComparer.Ordinal));
        Assert.Equal(
            ["/admin/wrong/any-method names no method", "/admin/wrong/unchecked switches the check of the token off"],
            Unprotected(pages).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("/admin/wrong/nameless")]
    [InlineData("/admin/wrong/unknown")]
    [InlineData("/admin/wrong/half-known")]
    [InlineData("/admin/wrong/empty")]
    public async Task A_page_that_names_nothing_stays_closed_for_everybody(string page)
    {
        await using var host = server.Staff.Start(builder => PanelProbe.AddTo(builder, typeof(WrongPages)));
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"));
        using var other = new Browser(host, browser.Cookies);

        var answer = await other.GetAsync(page);

        Assert.Equal(500, answer.Status);
        Assert.DoesNotContain("open to nobody", answer.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_mark_that_switches_the_check_off_changes_nothing()
    {
        await using var host = server.Staff.Start(builder => PanelProbe.AddTo(builder, typeof(WrongPages)));
        using var browser = await server.BrowserOfAsync(await server.Staff.JoinAsync("SystemAdmin"));
        using var other = new Browser(host, browser.Cookies);

        Assert.Equal(400, (await other.PostAsync("/admin/wrong/unchecked")).Status);
    }

    // The rules, as readable lines

    private static List<string> Nameless(IReadOnlyList<RouteEndpoint> pages) =>
    [.. pages.Where(page => !PanelRoutesHas(TemplateOf(page))).Select(page => $"{TemplateOf(page)} is a page outside the panel"),
        .. pages.Where(page => PanelRoutesHas(TemplateOf(page)) && PanelRules.Find(TemplateOf(page), page.Metadata) is null)
            .Select(page => $"{TemplateOf(page)} names no permission")];

    private static List<string> Unprotected(IReadOnlyList<RouteEndpoint> pages) =>
    [.. pages.Where(page => MethodsOf(page).Count == 0).Select(page => $"{TemplateOf(page)} names no method"),
        .. pages.Where(page => !MethodsOf(page).All(HttpMethods.IsGet) && SwitchesOff(page))
            .Select(page => $"{TemplateOf(page)} switches the check of the token off")];

    private static bool SwitchesOff(Endpoint page) =>
        page.Metadata.OfType<IAntiforgeryMetadata>().Any(mark => !mark.RequiresValidation)
        || page.Metadata.OfType<IgnoreAntiforgeryTokenAttribute>().Any()
        || page.Metadata.GetMetadata<ControllerActionDescriptor>()?.FilterDescriptors.Any(filter => filter.Filter is IgnoreAntiforgeryTokenAttribute) == true;

    private static IReadOnlyList<string> MethodsOf(Endpoint page) => page.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? [];

    /// <summary>All that is under the panel, and all controllers wherever they are.</summary>
    private static List<RouteEndpoint> EndpointsOf(TaxiHost host) =>
        [.. host.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(page => PanelRoutesHas(TemplateOf(page)) || page.Metadata.GetMetadata<ControllerActionDescriptor>() is not null)];

    private static string TemplateOf(RouteEndpoint page) => "/" + page.RoutePattern.RawText?.Trim('/');

    private static bool PanelRoutesHas(string template) => PanelRoutes.Contains(template);
}
