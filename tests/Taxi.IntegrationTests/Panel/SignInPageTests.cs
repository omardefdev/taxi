using System.Net;
using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-06-f, AC-06-g and AC-06-n on the pages of the sign-in, as a browser uses them.</summary>
public sealed partial class SignInPageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private const string SignIn = "/admin/sign-in";
    private const string General = "بيانات الدخول غير صحيحة. المحاولات الخاطئة المتكررة تقفل الحساب لبعض الوقت.";

    private static readonly string[] Quiet =
        ["""autocomplete="off""", """autocapitalize="off""", """autocorrect="off""", """spellcheck="false"""];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_right_password_leads_to_the_second_step_and_no_page_opens_before_that_is_right()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);

        Assert.Equal((200, "دخول الموظفين"), Seen(await browser.OpenAsync("/admin")));
        Assert.Equal((200, "التحقق بخطوتين"), Seen(await TypePasswordAsync(browser, person.UserName, person.Password)));
        Assert.Equal(SignIn, (await browser.GetAsync("/admin")).Location);
        Assert.Equal(SignIn, (await browser.GetAsync(ProbePages.Handovers)).Location);
        Assert.Null(browser.Cookie(PanelCookies.Session));

        await browser.OpenAsync(SignIn);
        Assert.Equal((400, "التحقق بخطوتين"), Seen(await browser.SendAsync(null, ("code", person.App.WrongCode()))));
        Assert.Contains(General, browser.Page.Text, StringComparison.Ordinal);

        // As a phone with an Arabic keyboard types it.
        var arabic = string.Concat(person.App.Code().Select(digit => (char)('\u0660' + (digit - '0'))));
        Assert.Equal((200, "الرئيسية"), Seen(await browser.SendAsync(null, ("code", arabic))));
        Assert.Null(browser.Cookie(PanelCookies.Step));
        // Somebody who is signed in has nothing to do here.
        Assert.Equal("/admin", (await browser.OpenAsync(SignIn)).Address);
    }

    [Fact]
    public async Task A_recovery_code_opens_the_panel_once()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        for (var time = 0; time < 2; time++)
        {
            using var browser = new Browser(server.Host);
            await browser.OpenAsync(SignIn);
            await TypePasswordAsync(browser, person.UserName, person.Password);
            Assert.Equal(time == 0 ? 200 : 400, (await browser.SendAsync(null, ("code", person.RecoveryCodes[4]))).Status);
        }
    }

    [Fact]
    public async Task The_page_of_a_wrong_sign_in_is_the_same_in_each_of_the_five_cases()
    {
        var known = await server.Staff.JoinAsync("Accountant");
        var disabled = await server.Staff.JoinAsync("Accountant");
        await server.Staff.CallAsync<IStaffAccounts>(service => service.DisableAsync(Actor.System, disabled.Id, Cancellation));
        var locked = await server.Staff.JoinAsync("Accountant");
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await server.Staff.PasswordAsync(locked.UserName, "wrong");
        }

        var unfinished = StaffServer.NewName();
        await server.Staff.CreateAsync(unfinished, "Accountant");

        var pages = new List<string>();
        foreach (var (userName, password) in ((string, string)[])
        [
            ("nobody", known.Password), (known.UserName, "wrong"), (disabled.UserName, disabled.Password),
            (unfinished, known.Password), (locked.UserName, locked.Password),
        ])
        {
            using var browser = new Browser(server.Host);
            await browser.OpenAsync(SignIn);
            var page = await TypePasswordAsync(browser, userName, password);
            Assert.Equal((400, "دخول الموظفين"), Seen(page));
            Assert.Null(browser.Cookie(PanelCookies.Step));
            Assert.DoesNotContain(userName, page.Html, StringComparison.Ordinal);
            pages.Add(TokenValue().Replace(page.Html, ""));
        }

        Assert.Contains(General, WebUtility.HtmlDecode(pages[0]), StringComparison.Ordinal);
        Assert.Single(pages.Distinct());
    }

    [Fact]
    public async Task Five_wrong_attempts_on_the_pages_lock_the_account_for_fifteen_minutes()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        await browser.OpenAsync(SignIn);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await TypePasswordAsync(browser, person.UserName, "wrong");
        }

        Assert.Equal(400, (await TypePasswordAsync(browser, person.UserName, person.Password)).Status);
        server.Staff.Clock.Advance(TimeSpan.FromMinutes(15));
        await TypePasswordAsync(browser, person.UserName, person.Password);
        Assert.Equal((200, "الرئيسية"), Seen(await browser.SendAsync(null, ("code", person.App.Code()))));
    }

    [Fact]
    public async Task The_first_step_is_worth_something_for_ten_minutes()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        await browser.OpenAsync(SignIn);
        await TypePasswordAsync(browser, person.UserName, person.Password);

        server.Staff.Clock.Advance(TimeSpan.FromMinutes(11));
        var page = await browser.SendAsync(null, ("code", person.App.Code()));

        Assert.Equal((200, "دخول الموظفين"), Seen(page));
        Assert.Contains("انتهت مهلة هذه الخطوة", page.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Somebody_can_start_over()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        await browser.OpenAsync(SignIn);
        await TypePasswordAsync(browser, person.UserName, person.Password);

        Assert.Contains("href=\"/admin/sign-in?start=over\"", browser.Page.Html, StringComparison.Ordinal);
        Assert.Equal("دخول الموظفين", (await browser.OpenAsync(SignIn + "?start=over")).Title);
    }

    [Fact]
    public async Task After_an_ended_session_the_page_says_so()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            server.Staff.Clock.Advance(TimeSpan.FromMinutes(31));

            var page = await browser.SendAsync("/admin/sign-out");

            Assert.Equal((200, "دخول الموظفين"), Seen(page));
            Assert.Contains("انتهت جلستك", page.Text, StringComparison.Ordinal);
            await TypePasswordAsync(browser, person.UserName, person.Password);
            Assert.Equal((200, "الرئيسية"), Seen(await browser.SendAsync(null, ("code", person.App.Code()))));
        }
    }

    [Fact]
    public async Task The_sign_out_is_a_form_and_ends_the_session()
    {
        var (person, browser) = await server.SignInAsync("Accountant");
        using (browser)
        {
            await browser.OpenAsync("/admin");
            Assert.Equal(405, (await browser.GetAsync("/admin/sign-out")).Status);
            await browser.OpenAsync("/admin");
            Assert.Equal((200, "دخول الموظفين"), Seen(await browser.SendAsync("/admin/sign-out")));
            Assert.Equal(SignIn, (await browser.GetAsync("/admin")).Location);
        }

        Assert.Contains("identity.staff.signed_out", await server.Staff.RecordedAsync(person.Id.ToString()));
    }

    [Fact]
    public async Task The_sensitive_fields_are_hidden_and_the_browser_keeps_nothing()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        var first = await browser.OpenAsync(SignIn);
        var second = await TypePasswordAsync(browser, person.UserName, person.Password);

        Assert.All([first.Input("password"), second.Input("code")], input =>
        {
            Assert.Contains("""type="password""", input, StringComparison.Ordinal);
            Assert.All(Quiet, property => Assert.Contains(property, input, StringComparison.Ordinal));
        });
        Assert.All(Quiet, property => Assert.Contains(property, first.Input("userName"), StringComparison.Ordinal));
        Assert.Contains("::-ms-reveal", (await browser.GetAsync("/admin/panel.css")).Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Every_cookie_is_closed_to_scripts_travels_only_over_TLS_and_only_to_the_panel()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        var cookies = new List<string>();
        void Collect() => cookies.AddRange(browser.Page.Headers.TryGetValues("Set-Cookie", out var set) ? set : []);

        await browser.GetAsync(SignIn);
        Collect();
        await browser.SendAndStayAsync("/admin/language", ("language", "en"));
        Collect();
        await browser.GetAsync(SignIn);
        await browser.SendAndStayAsync(null, ("userName", person.UserName), ("password", person.Password));
        Collect();
        await browser.GetAsync(SignIn);
        await browser.SendAndStayAsync(null, ("code", person.App.Code()));
        Collect();

        Assert.Equal(
            ["taxi-panel", "taxi-panel-form", "taxi-panel-language", "taxi-panel-step"],
            cookies.Select(cookie => cookie[..cookie.IndexOf('=', StringComparison.Ordinal)]).Distinct().Order(StringComparer.Ordinal));
        Assert.All(cookies, cookie => Assert.All(
            ["; path=/admin", "; secure", "; samesite=strict", "; httponly"],
            property => Assert.Contains(property, cookie, StringComparison.OrdinalIgnoreCase)));
        // The browser forgets the session when it closes.
        Assert.DoesNotContain("expires", cookies.Single(cookie => cookie.StartsWith("taxi-panel=", StringComparison.Ordinal)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_pages_work_over_plain_HTTP_behind_a_proxy_and_on_the_computer_of_a_developer()
    {
        await using var host = server.Staff.Start();
        using var client = host.CreateDefaultClient(new Uri("http://localhost:5135"));

        using var answer = await client.GetAsync(SignIn, Cancellation);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Contains("; secure", Assert.Single(answer.Headers.GetValues("Set-Cookie")), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_sign_in_is_complete_in_english()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        using var browser = new Browser(server.Host);
        await browser.OpenAsync(SignIn);

        var page = await browser.SendAsync("/admin/language", ("language", "en"));
        Assert.Equal((200, "Staff sign-in", SignIn), (page.Status, page.Title, page.Address));
        Assert.All(["User name", "Password", "Continue"], word => Assert.Contains(word, page.Text, StringComparison.Ordinal));

        page = await TypePasswordAsync(browser, person.UserName, person.Password);
        Assert.Equal((200, "Two-step verification"), Seen(page));
        Assert.Contains("Code of the authenticator app, or a recovery code", page.Text, StringComparison.Ordinal);
        Assert.Matches(@"^[^\p{IsArabic}]*العربية[^\p{IsArabic}]*$", page.Text);

        // From here on the account decides, and it speaks Arabic.
        Assert.Equal((200, "الرئيسية"), Seen(await browser.SendAsync(null, ("code", person.App.Code()))));
    }

    private static (int, string?) Seen(Page page) => (page.Status, page.Title);

    private static Task<Page> TypePasswordAsync(Browser browser, string userName, string password) =>
        browser.SendAsync(null, ("userName", userName), ("password", password));

    [GeneratedRegex("name=\"__RequestVerificationToken\"[^>]*>")]
    private static partial Regex TokenValue();
}
