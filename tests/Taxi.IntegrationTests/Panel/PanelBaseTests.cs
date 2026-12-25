using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Admin.Api.Panel;
using Taxi.Shared.Errors;
using Taxi.Shared.Panel;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-06-n for what all pages have in common: the languages, the headers and the error pages.</summary>
public sealed partial class PanelBaseTests(PanelServer server) : IClassFixture<PanelServer>
{
    // The texts

    [Theory]
    [InlineData("ar")]
    [InlineData("en")]
    public void Every_text_is_in_the_file_of_the_language_and_no_other(string language)
    {
        var texts = XDocument.Parse(Repository.Read($"src/Taxi.Modules.Admin/Api/Panel/PanelTexts.{language}.resx"))
            .Descendants("data").ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")!.Value);

        Assert.Equal(Enum.GetNames<PanelText>().Order(StringComparer.Ordinal), texts.Keys.Order(StringComparer.Ordinal));
        Assert.All(texts, text => Assert.Equal(language == "ar", ArabicLetter().IsMatch(text.Value)));
        Assert.All(Enum.GetValues<PanelText>(), text => Assert.Equal(texts[text.ToString()], PanelTexts.Read(text, Languages.Parse(language))));
    }

    [Fact]
    public void A_page_has_no_text_of_its_own()
    {
        var pages = Directory.GetFiles(Path.Combine(Repository.Root, "src", "Taxi.Modules.Admin", "Api"), "*.cshtml", SearchOption.AllDirectories);

        Assert.NotEmpty(pages);
        Assert.All(pages, page =>
        {
            var source = CodeBlock().Replace(File.ReadAllText(page), "");
            // What is left between two tags, without the expressions.
            Assert.DoesNotMatch(@"\p{L}", Expression().Replace(string.Join('\n', BetweenTags().Matches(source).Select(match => match.Groups[1].Value)), ""));
            Assert.DoesNotMatch("""(aria-label|title|placeholder|alt)="[^@"]""", source);
        });
    }

    [Fact]
    public async Task The_panel_is_arabic_from_right_to_left_until_somebody_chooses_english()
    {
        var (person, browser) = await server.SignInAsync("Accountant", "Auditor");
        using (browser)
        {
            var page = await browser.OpenAsync("/admin");
            Assert.Equal((200, "الرئيسية"), (page.Status, page.Title));
            Assert.Contains("""<html lang="ar" dir="rtl">""", page.Html, StringComparison.Ordinal);
            Assert.All(["سارة حداد", person.UserName, "المحاسب", "مدقق"], word => Assert.Contains(word, page.Text, StringComparison.Ordinal));

            page = await browser.SendAsync("/admin/language", ("language", "en"));
            Assert.Equal((200, "Home", "/admin"), (page.Status, page.Title, page.Address));
            Assert.Contains("""<html lang="en" dir="ltr">""", page.Html, StringComparison.Ordinal);
            Assert.All(["Accountant", "Auditor", "العربية"], word => Assert.Contains(word, page.Text, StringComparison.Ordinal));

            // The account keeps the choice, so another browser of the same person has it as well.
            using var other = await server.BrowserOfAsync(person);
            Assert.Equal("Home", (await other.OpenAsync("/admin")).Title);
        }
    }

    [Theory]
    [InlineData("/admin/probe/staff?page=2", "/admin/probe/staff?page=2")]
    [InlineData("https://example.org/", "/admin")]
    [InlineData("//example.org/admin", "/admin")]
    [InlineData("/administrator", "/admin")]
    [InlineData("/admin/\\example.org", "/admin")]
    [InlineData("/admin/\r\nSet-Cookie: x=y", "/admin")]
    [InlineData("", "/admin")]
    public async Task The_language_switch_comes_back_to_a_page_of_the_panel_only(string returnTo, string expected)
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            var answer = await browser.SendAndStayAsync("/admin/language", ("language", "ar"), ("returnTo", returnTo));

            Assert.Equal((303, expected), (answer.Status, answer.Location));
        }
    }

    // The headers

    [Fact]
    public async Task Every_answer_of_the_panel_has_its_headers()
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        using var stranger = new Browser(server.Host);
        using (browser)
        {
            await browser.OpenAsync("/admin");
            List<Page> answers =
            [
                browser.Page,
                await browser.GetAsync("/admin/panel.css"),
                await browser.GetAsync("/admin/nothing-here"),
                await browser.GetAsync(ProbePages.Broken),
                await browser.GetAsync(ProbePages.Staff),
                await browser.GetAsync("/admin/access-denied"),
                await browser.PostAsync("/admin/language"),
                await browser.RequestAsync(new(HttpMethod.Delete, "/admin")),
                await stranger.GetAsync("/admin"),
            ];

            Assert.Equal([200, 200, 404, 500, 303, 403, 400, 405, 303], answers.Select(answer => answer.Status));
            Assert.All(answers, answer =>
            {
                Assert.Equal(
                    "default-src 'none'; style-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'",
                    Assert.Single(answer.Headers.GetValues("Content-Security-Policy")));
                Assert.Equal("DENY", Assert.Single(answer.Headers.GetValues("X-Frame-Options")));
                Assert.Equal("nosniff", Assert.Single(answer.Headers.GetValues("X-Content-Type-Options")));
                Assert.Equal("no-referrer", Assert.Single(answer.Headers.GetValues("Referrer-Policy")));
                Assert.Equal("no-store", Assert.Single(answer.Headers.GetValues("Cache-Control")));
            });
        }
    }

    [Fact]
    public async Task A_page_loads_nothing_from_another_site_and_has_no_script()
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            var page = await browser.OpenAsync("/admin");

            Assert.All(Address().Matches(page.Html), match => Assert.StartsWith("/admin", match.Groups[1].Value, StringComparison.Ordinal));
            Assert.DoesNotMatch("<script|<style|style=|onclick=|javascript:", page.Html);
            Assert.DoesNotMatch("url\\(|@import", (await browser.GetAsync("/admin/panel.css")).Html);
        }
    }

    // The error pages

    [Fact]
    public async Task A_missing_page_and_an_unexpected_failure_have_a_page_with_a_trace_and_nothing_of_the_inside()
    {
        var (_, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            foreach (var (language, missing, broken, conflict) in ((string, string, string, string)[])
            [
                ("ar", "غير موجود", "حدث خطأ غير متوقع", "تغيّر السجل"), ("en", "Not found", "Something went wrong", "The record has changed"),
            ])
            {
                await browser.SendAsync("/admin/language", ("language", language));
                AssertFailure(await browser.GetAsync("/admin/nothing-here"), 404, missing);
                AssertFailure(await browser.GetAsync(ProbePages.Broken), 500, broken);
                AssertFailure(await browser.GetAsync("/admin/probe/conflict"), 409, conflict);
                await browser.OpenAsync("/admin");
            }
        }

        static void AssertFailure(Page page, int status, string title)
        {
            Assert.Equal((status, title), (page.Status, page.Title));
            Assert.Matches("""<span class="code">[0-9a-f]{32}</span>""", page.Html);
            Assert.DoesNotContain("inside of the server", page.Html, StringComparison.Ordinal);
            Assert.DoesNotContain("Exception", page.Html, StringComparison.Ordinal);
            Assert.DoesNotContain("ProbePages", page.Html, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task A_path_of_the_interface_still_answers_with_a_problem_document()
    {
        using var client = server.Host.CreateClient();

        using var answer = await client.GetAsync("/api/v1/nothing-here", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Equal("application/problem+json", answer.Content.Headers.ContentType!.MediaType);
        Assert.False(answer.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task When_the_page_of_a_failure_fails_there_is_a_plain_one_in_both_languages()
    {
        await using var host = server.Staff.Start(builder => builder.ConfigureServices(
            services => services.AddScoped<IPanelErrorPage, BrokenErrorPage>()));
        using var browser = new Browser(host);

        var page = await browser.GetAsync("/admin/nothing-here");

        Assert.Equal((404, "غير موجود"), (page.Status, page.Title));
        Assert.Contains("Not found", page.Text, StringComparison.Ordinal);
        Assert.Matches("<code>[0-9a-f]{32}</code>", page.Html);
        Assert.Equal("text/html; charset=utf-8", page.ContentHeaders.ContentType!.ToString());
        Assert.Equal("DENY", Assert.Single(page.Headers.GetValues("X-Frame-Options")));
    }

    [Fact]
    public void No_page_is_in_the_description_of_the_interface()
    {
        Assert.DoesNotContain("/admin", Repository.Read("api/openapi.v1.json"), StringComparison.Ordinal);
    }

    private sealed class BrokenErrorPage : IPanelErrorPage
    {
        public Task WriteAsync(HttpContext context, AppException failure, string traceId) => throw new InvalidOperationException("no page");
    }

    [GeneratedRegex(@"\p{IsArabic}")]
    private static partial Regex ArabicLetter();

    [GeneratedRegex(@"@\{.*?\n\}|^@(using|model|inject).*$", RegexOptions.Singleline | RegexOptions.Multiline)]
    private static partial Regex CodeBlock();

    [GeneratedRegex(@">([^<>]*)<")]
    private static partial Regex BetweenTags();

    // The name of another view is no text of the page.
    [GeneratedRegex(@"@await Html\.PartialAsync\(""\w+"", [^\n]*\)|@(if|foreach) \([^\n]*|@[\w.!]+(\[[^\]]*\]|\([^)]*\))?|\belse\b")]
    private static partial Regex Expression();

    [GeneratedRegex("(?:href|src|action)=\"([^\"]*)\"")]
    private static partial Regex Address();
}
