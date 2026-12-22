using System.Text.RegularExpressions;
using Net.Codecrete.QrCodeGenerator;
using Taxi.IntegrationTests.Staff;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>AC-06-e and AC-06-n on the page of the setup, as a browser uses it.</summary>
public sealed partial class SetupPageTests(PanelServer server) : IClassFixture<PanelServer>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_owner_of_the_link_sets_up_both_parts_and_signs_in()
    {
        var userName = StaffServer.NewName();
        var account = await server.Staff.CreateAsync(userName, "Accountant");
        var address = "/admin/setup/" + account.Link.Token;
        var password = StaffServer.NewPassword();
        using var browser = new Browser(server.Host);

        Assert.Equal((200, "إعداد الدخول"), Seen(await browser.OpenAsync(address)));
        Assert.Contains(userName, browser.Page.Text, StringComparison.Ordinal);
        Assert.False(browser.Page.Has("code"));

        var app = await browser.SendAsync(null, ("password", password), ("passwordAgain", password));
        Assert.Equal((200, "تطبيق المصادقة"), Seen(app));
        var secret = SecretOf(app);
        AssertPicture(app, $"otpauth://totp/Taxi%3A{userName}?secret={secret}&issuer=Taxi");
        AssertHidden(app.Input("appCode"));
        Assert.Contains("inputmode=\"numeric\"", app.Input("appCode"), StringComparison.Ordinal);

        // No GET shows the secret, also not in the middle of the setup.
        using (var other = new Browser(server.Host, browser.Cookies))
        {
            var again = await other.OpenAsync(address);
            Assert.Equal((200, "إعداد الدخول"), Seen(again));
            Assert.DoesNotContain(secret[..4], again.Html, StringComparison.Ordinal);
            Assert.DoesNotContain("<svg", again.Html, StringComparison.Ordinal);
        }

        var phone = new AuthenticatorApp(secret);
        Assert.Equal((400, "تطبيق المصادقة"), Seen(await browser.SendAsync(null, ("appCode", phone.WrongCode()))));
        Assert.Contains("الرمز غير صحيح", browser.Page.Text, StringComparison.Ordinal);
        Assert.Equal(secret, SecretOf(browser.Page));

        var arabic = string.Concat(phone.Code().Select(digit => (char)('\u0660' + (digit - '0'))));
        var done = await browser.SendAsync(null, ("appCode", arabic));
        Assert.Equal((200, "رموز الاسترداد"), Seen(done));
        var codes = Code().Matches(done.Html).Select(match => match.Groups[1].Value).ToList();
        Assert.Equal(10, codes.Distinct().Count());
        Assert.DoesNotContain(secret[..4] + " ", done.Html, StringComparison.Ordinal);

        // Once, and then the link is dead.
        Assert.Equal((404, "رابط الإعداد"), Seen(await browser.OpenAsync(address)));
        Assert.DoesNotContain(codes[0], browser.Page.Html, StringComparison.Ordinal);
        Assert.Equal((404, "رابط الإعداد"), Seen(await PostAgainAsync(browser, address, password)));

        await browser.OpenAsync("/admin/sign-in");
        await browser.SendAsync(null, ("userName", userName), ("password", password));
        Assert.Equal((200, "الرئيسية"), Seen(await browser.SendAsync(null, ("code", codes[0]))));
    }

    [Fact]
    public async Task The_setup_is_complete_in_english_and_the_account_keeps_the_language()
    {
        var userName = StaffServer.NewName();
        var account = await server.Staff.CreateAsync(userName, "Accountant");
        var address = "/admin/setup/" + account.Link.Token;
        var password = StaffServer.NewPassword();
        using var browser = new Browser(server.Host);
        await browser.OpenAsync(address);

        var page = await browser.SendAsync("/admin/language", ("language", "en"));
        Assert.Equal((200, "Setup of the sign-in", address), (page.Status, page.Title, page.Address));
        AssertEnglish(page);
        page = await browser.SendAsync(null, ("password", password), ("passwordAgain", password));
        Assert.Equal((200, "Authenticator app"), Seen(page));
        AssertEnglish(page);
        page = await browser.SendAsync(null, ("appCode", new AuthenticatorApp(SecretOf(page)).Code()));
        Assert.Equal((200, "Recovery codes"), Seen(page));
        AssertEnglish(page);
        AssertEnglish(await browser.OpenAsync(address));

        Assert.Equal(Language.English, (await server.Staff.ViewAsync(account.Id)).Language);
    }

    [Theory]
    [InlineData("short", "short", "password", "من 12")]
    [InlineData("qwertyqwerty", "qwertyqwerty", "password", "شائعة")]
    [InlineData("twelve signs", "twelve sings", "passwordAgain", "غير متطابقتين")]
    public async Task A_wrong_new_password_is_refused_at_its_field(string password, string again, string field, string expected)
    {
        var account = await server.Staff.CreateAsync(StaffServer.NewName(), "Accountant");
        using var browser = new Browser(server.Host);
        await browser.OpenAsync("/admin/setup/" + account.Link.Token);
        AssertHidden(browser.Page.Input("password"));
        AssertHidden(browser.Page.Input("passwordAgain"));

        var page = await browser.SendAsync(null, ("password", password), ("passwordAgain", again));

        Assert.Equal((400, "إعداد الدخول"), Seen(page));
        var message = Assert.Single(FieldProblem().Matches(page.Html));
        Assert.Contains(expected, message.Value, StringComparison.Ordinal);
        Assert.Equal(
            field, Page.Attribute(InputTag().Matches(page.Html[..message.Index])[^1].Value, "name"));
        Assert.DoesNotContain(password, page.Html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_reset_password_is_set_again_on_the_page_with_the_second_step()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        await server.Staff.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(Actor.System, person.Id, Cancellation));
        var password = StaffServer.NewPassword();
        using var browser = new Browser(server.Host);
        await browser.OpenAsync("/admin/setup/" + await server.Staff.NewLinkAsync(person.Id));
        AssertHidden(browser.Page.Input("code"));

        var refused = await browser.SendAsync(null, ("password", password), ("passwordAgain", password), ("code", person.App.WrongCode()));
        Assert.Equal((400, "إعداد الدخول"), Seen(refused));
        Assert.Contains("بيانات الدخول غير صحيحة", refused.Text, StringComparison.Ordinal);

        var done = await browser.SendAsync(null, ("password", password), ("passwordAgain", password), ("code", person.App.Code()));
        Assert.Equal((200, "إعداد الدخول"), Seen(done));
        Assert.Contains("اكتمل الإعداد", done.Text, StringComparison.Ordinal);
        Assert.NotNull(await server.Staff.SignInAsync(person, password));
    }

    [Fact]
    public async Task A_reset_second_step_is_set_up_again_on_the_page_with_the_password()
    {
        var person = await server.Staff.JoinAsync("Accountant");
        await server.Staff.CallAsync<IStaffAccounts>(service => service.ResetSecondStepAsync(Actor.System, person.Id, Cancellation));
        using var browser = new Browser(server.Host);
        await browser.OpenAsync("/admin/setup/" + await server.Staff.NewLinkAsync(person.Id));
        Assert.False(browser.Page.Has("passwordAgain"));
        Assert.False(browser.Page.Has("code"));

        Assert.Equal((400, "إعداد الدخول"), Seen(await browser.SendAsync(null, ("password", "not the password"))));
        var app = await browser.SendAsync(null, ("password", person.Password));
        var phone = new AuthenticatorApp(SecretOf(app));
        Assert.Equal((200, "رموز الاسترداد"), Seen(await browser.SendAsync(null, ("appCode", phone.Code()))));
        Assert.NotNull(await server.Staff.SignInAsync(person, code: phone.Code()));
    }

    [Fact]
    public async Task A_link_that_never_was_and_one_that_is_over_have_the_same_page()
    {
        var account = await server.Staff.CreateAsync(StaffServer.NewName(), "Accountant");
        using var browser = new Browser(server.Host);
        var never = await browser.OpenAsync("/admin/setup/never");
        server.Staff.Clock.Advance(TimeSpan.FromHours(72));
        var over = await browser.OpenAsync("/admin/setup/" + account.Link.Token);

        Assert.Equal((404, "رابط الإعداد"), Seen(never));
        Assert.Equal(never.Text, over.Text);
    }

    private static (int, string?) Seen(Page page) => (page.Status, page.Title);

    private static string SecretOf(Page page) => Secret().Match(page.Html) is { Success: true } match
        ? match.Groups[1].Value.Replace(" ", "", StringComparison.Ordinal)
        : throw new InvalidOperationException("The page shows no secret.");

    private static void AssertHidden(string input) => Assert.All(
        ["""type="password""", """autocomplete="off""", """autocapitalize="off""", """autocorrect="off""", """spellcheck="false"""],
        property => Assert.Contains(property, input, StringComparison.Ordinal));

    /// <summary>Only the switch to the other language is Arabic.</summary>
    private static void AssertEnglish(Page page)
    {
        Assert.Contains("<html lang=\"en\" dir=\"ltr\">", page.Html, StringComparison.Ordinal);
        Assert.Matches(@"^[^\p{IsArabic}]*العربية[^\p{IsArabic}]*$", page.Text);
    }

    /// <summary>The dark modules of the picture are those of the address.</summary>
    private static void AssertPicture(Page page, string address)
    {
        var code = QrCode.EncodeText(address, QrCode.Ecc.Medium);
        Assert.Contains($"viewBox=\"0 0 {code.Size + 8} {code.Size + 8}\"", page.Html, StringComparison.Ordinal);
        Assert.Contains($"<path d=\"{code.ToGraphicsPath(4)}\"", page.Html, StringComparison.Ordinal);
    }

    /// <summary>Sends the first form once more, as after the button "back".</summary>
    private static async Task<Page> PostAgainAsync(Browser browser, string address, string password)
    {
        var token = browser.Page.Forms[0].Hidden.Single(field => field.Name == "__RequestVerificationToken");
        return await browser.PostAsync(address, token, ("password", password), ("passwordAgain", password));
    }

    [GeneratedRegex("<span class=\"code\">([A-Z2-7 ]{16,})</span>")]
    private static partial Regex Secret();

    [GeneratedRegex("<li class=\"code\">([^<]+)</li>")]
    private static partial Regex Code();

    [GeneratedRegex("<p class=\"field-error\"[^>]*>[^<]*</p>")]
    private static partial Regex FieldProblem();

    [GeneratedRegex("<input[^>]*>")]
    private static partial Regex InputTag();
}
