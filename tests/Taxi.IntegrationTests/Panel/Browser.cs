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

    /// <summary>Goes back to a page that was open before, as it was then.</summary>
    public void Return(Page page) => Page = page;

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

    /// <summary>
    /// Sends a form of a record as a person does: with everything that stands in it, and with other values in
    /// some fields. A field with null is left out, as a flag that is not set.
    /// </summary>
    public Task<Page> SaveAsync(params (string Name, string? Value)[] changes)
    {
        var form = Assert.Single(Page.Forms, form => form.IsInTheMiddle && form.IsPost && form.Fields.Count > form.Hidden.Count);
        var kept = form.Fields.Where(field => !changes.Any(change => change.Name == field.Name));
        return PostAsync(form.Action!, [.. kept, .. changes.Where(change => change.Value is not null)]);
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
            .Select(input => (Attribute(input, "name")!, Attribute(input, "value")))])
    {
        IsPost = Attribute(match.Groups[1].Value, "method") == "post",
        Fields = [.. FieldsOf(match.Groups[2].Value)],
    })];

    /// <summary>What stands in a field of any kind. Null for a flag that is not set, and for a field that is not there.</summary>
    public string? Value(string name) => FieldsOf(Html).Where(field => field.Name == name).Select(field => field.Value).FirstOrDefault();

    /// <summary>The words that mark a wrong field, or null.</summary>
    public string? ErrorOf(string name) => TextOf($"""<p class="field-error" id="{name}-error" role="alert">(.*?)</p>""");

    /// <summary>The words above a form that say what was refused, or null.</summary>
    public string? Refusal => TextOf("""<div class="wrong" role="alert">(.*?)</div>""");

    /// <summary>The words that say what was done, or that nothing is there.</summary>
    public string? Notice => TextOf("""<p class="notice"[^>]*>(.*?)</p>""");

    /// <summary>The rows of the list, each with the words of its cells.</summary>
    public IReadOnlyList<IReadOnlyList<string>> Rows =>
        [.. Row().Matches(Html).Select(row => Cell().Matches(row.Groups[1].Value).Select(cell => WordsOf(cell.Groups[1].Value)).ToList())];

    /// <summary>What a record shows to somebody who may only see it.</summary>
    public IReadOnlyList<string> Values => [.. Described().Matches(Html).Select(value => WordsOf(value.Groups[1].Value))];

    /// <summary>Where a link leads whose words are these, or null.</summary>
    public string? LinkOf(string words) => Link().Matches(Html).Where(link => WordsOf(link.Groups[2].Value) == words)
        .Select(link => Attribute(link.Groups[1].Value, "href")).FirstOrDefault();

    private string? TextOf(string pattern) =>
        Regex.Match(Html, pattern, RegexOptions.Singleline) is { Success: true } match ? WordsOf(match.Groups[1].Value) : null;

    private static string WordsOf(string html) =>
        string.Join(' ', WebUtility.HtmlDecode(Tag().Replace(html, " ")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>The fields as a browser sends them when nobody changes anything.</summary>
    private static IEnumerable<(string Name, string? Value)> FieldsOf(string html)
    {
        foreach (var input in Inputs(html).Where(input => Attribute(input, "type") != "checkbox" || input.Contains(" checked=", StringComparison.Ordinal)))
        {
            yield return (Attribute(input, "name")!, Attribute(input, "value") ?? "");
        }

        foreach (Match area in Area().Matches(html))
        {
            yield return (Attribute(area.Groups[1].Value, "name")!, WebUtility.HtmlDecode(area.Groups[2].Value));
        }

        foreach (Match select in Select().Matches(html))
        {
            var options = Option().Matches(select.Groups[2].Value).Select(option => option.Groups[1].Value).ToList();
            var chosen = options.Find(option => option.Contains(" selected=", StringComparison.Ordinal)) ?? options[0];
            yield return (Attribute(select.Groups[1].Value, "name")!, Attribute(chosen, "value"));
        }
    }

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

    [GeneratedRegex("<textarea([^>]*)>(.*?)</textarea>", RegexOptions.Singleline)]
    private static partial Regex Area();

    [GeneratedRegex("<select([^>]*)>(.*?)</select>", RegexOptions.Singleline)]
    private static partial Regex Select();

    [GeneratedRegex("<option([^>]*)>")]
    private static partial Regex Option();

    [GeneratedRegex("<tr>(?=\\s*<td)(.*?)</tr>", RegexOptions.Singleline)]
    private static partial Regex Row();

    [GeneratedRegex("<td[^>]*>(.*?)</td>", RegexOptions.Singleline)]
    private static partial Regex Cell();

    [GeneratedRegex("<dd[^>]*>(.*?)</dd>", RegexOptions.Singleline)]
    private static partial Regex Described();

    [GeneratedRegex("<a([^>]*)>(.*?)</a>", RegexOptions.Singleline)]
    private static partial Regex Link();
}

/// <summary>A form of a page.</summary>
/// <param name="Action">Where it sends to, or null for the address of the page.</param>
/// <param name="IsInTheMiddle">Whether it is the work of the page, and not one of the buttons above.</param>
/// <param name="Hidden">The fields that nobody sees.</param>
internal sealed record Form(string? Action, bool IsInTheMiddle, IReadOnlyList<(string Name, string? Value)> Hidden)
{
    /// <summary>Whether it changes something. The filter of a list does not.</summary>
    public required bool IsPost { get; init; }

    /// <summary>All its fields with what stands in them, also the ones that nobody sees.</summary>
    public required IReadOnlyList<(string Name, string? Value)> Fields { get; init; }
}
