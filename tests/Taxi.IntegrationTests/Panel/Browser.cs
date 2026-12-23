using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing.Handlers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Panel;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// Speaks to the host as a browser does: it keeps cookies, follows redirects, and sends the forms that
/// it finds on a page with their hidden fields.
/// </summary>
internal sealed class Browser : IDisposable
{
    private static readonly Uri Origin = new("https://localhost");

    private readonly HttpClient _client;

    public Browser(TaxiHost host, CookieContainer? cookies = null)
    {
        Cookies = cookies ?? new();
        _client = host.CreateDefaultClient(Origin, new CookieContainerHandler(Cookies));
    }

    public CookieContainer Cookies { get; }

    /// <summary>The page that is open.</summary>
    public Page Page { get; private set; } = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    /// <summary>A browser of somebody who has signed in. The forms of the sign-in are tested on their own.</summary>
    public static Browser Of(TaxiHost host, Guid session)
    {
        var browser = new Browser(host);
        var format = host.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(PanelCookies.Session).TicketDataFormat;
        var person = new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier, session.ToString())], PanelCookies.Session));
        browser.SetCookie(PanelCookies.Session, format.Protect(new AuthenticationTicket(person, PanelCookies.Session)));
        return browser;
    }

    public string? Cookie(string name) =>
        Cookies.GetCookies(new(Origin, PanelRoutes.Home)).FirstOrDefault(cookie => cookie.Name == name)?.Value;

    public void SetCookie(string name, string value) =>
        Cookies.Add(new Cookie(name, value, PanelRoutes.Prefix, Origin.Host) { Secure = true });

    /// <summary>Opens an address, and follows the redirects.</summary>
    public async Task<Page> OpenAsync(string address) => await FollowAsync(await GetAsync(address));

    /// <summary>Opens an address, and stays there.</summary>
    public Task<Page> GetAsync(string address) => RequestAsync(new(HttpMethod.Get, address));

    /// <summary>Sends the form of the open page that has an action, or the only one in its middle, and follows the redirects.</summary>
    public async Task<Page> SendAsync(string? action, params (string Name, string? Value)[] fields) =>
        await FollowAsync(await SendAndStayAsync(action, fields));

    public Task<Page> SendAndStayAsync(string? action, params (string Name, string? Value)[] fields)
    {
        var form = Assert.Single(Page.Forms, form => action is null ? form.IsInTheMiddle : form.Action == action);
        var hidden = form.Hidden.Where(field => !fields.Any(typed => typed.Name == field.Name));
        return PostAsync(form.Action ?? Page.Address, [.. hidden, .. fields]);
    }

    /// <summary>Sends exactly these fields.</summary>
    public Task<Page> PostAsync(string address, params (string Name, string? Value)[] fields) => RequestAsync(new(HttpMethod.Post, address)
    {
        Content = new FormUrlEncodedContent(fields.Select(field => KeyValuePair.Create(field.Name, field.Value))),
    });

    public async Task<Page> RequestAsync(HttpRequestMessage request)
    {
        var address = request.RequestUri!.OriginalString;
        using var answer = await _client.SendAsync(request, Cancellation);
        return Page = new(address, (int)answer.StatusCode, answer.Headers, answer.Content.Headers, await answer.Content.ReadAsStringAsync(Cancellation));
    }

    public void Dispose() => _client.Dispose();

    private async Task<Page> FollowAsync(Page page)
    {
        for (var step = 0; page.Location is { } next; step++)
        {
            Assert.True(step < 5, "The redirects do not end.");
            Assert.Equal(303, page.Status);
            page = await GetAsync(next);
        }

        return page;
    }
}

/// <summary>An answer of the panel.</summary>
internal sealed partial record Page(
    string Address, int Status, HttpResponseHeaders Headers, HttpContentHeaders ContentHeaders, string Html)
{
    public string? Location => Headers.Location?.OriginalString;

    public string? Title => Heading().Match(Html) is { Success: true } match ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;

    /// <summary>The words of the page, without its tags.</summary>
    public string Text => WebUtility.HtmlDecode(Tag().Replace(Html, " "));

    public IReadOnlyList<Form> Forms =>
    [.. FormPart().Matches(Html).Select(match => new Form(
        Attribute(match.Groups[1].Value, "action"),
        match.Index > Html.IndexOf("<main", StringComparison.Ordinal),
        [.. Inputs(match.Groups[2].Value).Where(input => Attribute(input, "type") == "hidden")
            .Select(input => (Attribute(input, "name")!, Attribute(input, "value")))]))];

    /// <summary>The input with a name, as it stands in the source.</summary>
    public string Input(string name) => Inputs(Html).Single(input => Attribute(input, "name") == name);

    public bool Has(string name) => Inputs(Html).Any(input => Attribute(input, "name") == name);

    public static string? Attribute(string tag, string name) =>
        Regex.Match(tag, $@"\s{name}=""([^""]*)""") is { Success: true } match ? WebUtility.HtmlDecode(match.Groups[1].Value) : null;

    private static IEnumerable<string> Inputs(string html) => InputTag().Matches(html).Select(match => match.Value);

    [GeneratedRegex("<h1>(.*?)</h1>")]
    private static partial Regex Heading();

    [GeneratedRegex("<[^>]*>")]
    private static partial Regex Tag();

    [GeneratedRegex("<input[^>]*>")]
    private static partial Regex InputTag();

    [GeneratedRegex("<form([^>]*)>(.*?)</form>", RegexOptions.Singleline)]
    private static partial Regex FormPart();
}

/// <summary>A form of a page.</summary>
/// <param name="Action">Where it sends to, or null for the address of the page.</param>
/// <param name="IsInTheMiddle">Whether it is the work of the page, and not one of the buttons above.</param>
/// <param name="Hidden">The fields that nobody sees.</param>
internal sealed record Form(string? Action, bool IsInTheMiddle, IReadOnlyList<(string Name, string? Value)> Hidden);
