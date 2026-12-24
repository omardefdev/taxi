using System.Buffers.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection.KeyManagement;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Staff;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Panel;
using Taxi.Shared.Staff;

namespace Taxi.IntegrationTests.Panel;

/// <summary>
/// AC-06-l: after a full life of an account, from the command to the sign-out, its secrets are in no
/// line of the log, no event, no audit entry and no table. The database has hashes and encrypted
/// values, which PLAN-06 section 3.10 allows, and none of them has the form of a secret.
/// </summary>
public sealed partial class StaffLeakTests(PanelServer server) : IClassFixture<PanelServer>
{
    /// <summary>What the search looks for: the name of a secret, and one form of it.</summary>
    private readonly List<KeyValuePair<string, string>> _secrets =
    [
        new("key of the configuration", TaxiHost.PanelKey),
        new("key of the configuration as hex", Convert.ToHexString(Convert.FromBase64String(TaxiHost.PanelKey))),
    ];

    /// <summary>Codes of the app. Six digits also turn up by chance, so they are looked for in another way.</summary>
    private readonly HashSet<string> _codes = [];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task After_a_full_life_of_an_account_its_secrets_are_nowhere()
    {
        var log = new CapturedLog();
        // The command is a process of its own with the clock of the computer, so this server has that one too.
        await using var host = server.Staff.Start(builder =>
        {
            log.AddTo(builder);
            builder.ConfigureServices(services => services.AddSingleton(TimeProvider.System));
        });
        var userName = StaffServer.NewName();

        // The command prints the link once, for the person at the console.
        var (_, output, errors) = await HostProcess.RunAsync(
            "add-staff", userName, "Accountant", "Zenobia", "--environment", "Testing", "--ConnectionStrings:Taxi=" + server.Staff.Connection,
            "--Public:Address=" + TaxiHost.PublicAddress, "--Public:Proxy=" + TaxiHost.NoProxy, "--Logging:LogLevel:Default=Trace");
        var token = Assert.Single(Link().Matches(output + errors)).Groups[1].Value;
        KeepLink("first link", token);

        using var browser = new Browser(host);
        var (password, phone) = await SetUpAsync(browser, token);
        await SignInAsync(browser, userName, password, phone);
        await UseAsync(browser);
        await browser.SendAsync("/admin/sign-out");

        // The recovery code, a copy of an old cookie, and the two resets
        await browser.OpenAsync("/admin/sign-in");
        await browser.SendAsync(null, ("userName", userName), ("password", password));
        KeepCookies("recovery", browser);
        await browser.SendAsync(null, ("code", _secrets.First(secret => secret.Key == "recovery code 3").Value));
        KeepCookies("recovery", browser);
        var id = Assert.Single(await server.Staff.QueryAsync<Guid>($"SELECT id FROM identity.staff_accounts WHERE user_name = '{userName}'"));
        await server.Staff.CallAsync<IStaffAccounts>(service => service.ResetPasswordAsync(Actor.System, id, Cancellation), host);
        await server.Staff.CallAsync<IStaffAccounts>(service => service.ResetSecondStepAsync(Actor.System, id, Cancellation), host);
        await browser.OpenAsync("/admin");
        var second = (await server.Staff.CallAsync<IStaffAccounts, SetupLink>(service => service.CreateSetupLinkAsync(Actor.System, id, Cancellation), host)).Token;
        KeepLink("second link", second);
        (password, phone) = await SetUpAsync(browser, second);
        await SignInAsync(browser, userName, password, phone);
        await browser.SendAsync("/admin/sign-out");
        KeepRing(host);

        // The log, at its finest level
        Assert.Contains(log.Lines, line => line.Contains("POST admin/setup/{token} 200", StringComparison.Ordinal));
        Assert.Contains(log.Lines, line => line.Contains("INSERT INTO identity.staff_sessions", StringComparison.Ordinal));
        Assert.Contains(log.Lines, line => line.Contains("the inside of the server", StringComparison.Ordinal));
        AssertClean("the log", log.Lines);
        AssertClean("the output of the command", (output + errors).Split('\n').Where(line => !Link().IsMatch(line)));

        // Every table of every module, with the events and the audit log among them. The schema public has
        // only the table of PostGIS, which is full of numbers.
        await EventHost.WaitUntilAsync(async () => await server.Staff.QueryAsync<long>(
            "SELECT (SELECT count(*) FROM identity.outbox_events WHERE handled_at IS NULL) + (SELECT count(*) FROM admin.outbox_events WHERE handled_at IS NULL)") is [0L]);
        var tables = await server.Staff.QueryAsync<string>(
            "SELECT table_schema || '.' || table_name FROM information_schema.tables WHERE table_schema NOT IN ('pg_catalog', 'information_schema', 'public') AND table_type = 'BASE TABLE'");
        Assert.All(
            [
                "identity.staff_accounts", "identity.staff_credentials", "identity.staff_sessions", "identity.panel_keys",
                "identity.outbox_events", "admin.outbox_events", "support.audit_entries", "support.inbox_events",
            ],
            table => Assert.Contains(table, tables));
        foreach (var table in tables)
        {
            AssertClean(table, await server.Staff.QueryAsync<string>($"SELECT row_to_json(row)::text FROM {table} row"));
        }
    }

    /// <summary>Both forms of the setup, with a mistake in each.</summary>
    private async Task<(string Password, AuthenticatorApp Phone)> SetUpAsync(Browser browser, string token)
    {
        var password = Keep("password", "Zz-" + Guid.NewGuid().ToString("N"));
        await browser.OpenAsync("/admin/setup/" + token);
        await browser.SendAsync(null, ("password", password), ("passwordAgain", Keep("password with a mistake", password[..^3] + "typo")));
        await browser.SendAsync("/admin/language", ("language", "en"));
        await browser.SendAsync(null, ("password", password), ("passwordAgain", password));
        KeepCookies("setup", browser);
        var secret = Keep("secret with spaces", Secret().Match(browser.Page.Html).Groups[1].Value);
        Keep("secret of the second step", secret.Replace(" ", "", StringComparison.Ordinal));

        var phone = new AuthenticatorApp(secret);
        Keep("secret as hex", Convert.ToHexString(phone.Key));
        Keep("secret as base64", Convert.ToBase64String(phone.Key).TrimEnd('='));
        await browser.SendAsync(null, ("appCode", Remember(phone.WrongCode())));
        await browser.SendAsync(null, ("appCode", Remember(phone.Code())));
        var codes = RecoveryCode().Matches(browser.Page.Html).Select(match => match.Groups[1].Value).ToList();
        Assert.Equal(10, codes.Count);
        for (var number = 0; number < codes.Count; number++)
        {
            Keep($"recovery code {number}", codes[number]);
            Keep($"recovery code {number} without its dash", codes[number].Replace("-", "", StringComparison.Ordinal));
        }

        // The dead link, once more.
        await browser.OpenAsync("/admin/setup/" + token);
        return (password, phone);
    }

    /// <summary>A sign-in with a mistake in each step.</summary>
    private async Task SignInAsync(Browser browser, string userName, string password, AuthenticatorApp phone)
    {
        await browser.OpenAsync("/admin/sign-in");
        // The password in the wrong field.
        await browser.SendAsync(null, ("userName", password), ("password", password));
        await browser.SendAsync(null, ("userName", userName), ("password", Keep("wrong password", "Yy-" + Guid.NewGuid().ToString("N"))));
        await browser.SendAsync(null, ("userName", userName), ("password", password));
        KeepCookies("sign-in", browser);
        await browser.SendAsync(null, ("code", Remember(phone.WrongCode())));
        await browser.SendAsync(null, ("code", Remember(phone.Code())));
        Assert.Equal((200, "/admin"), (browser.Page.Status, browser.Page.Address));
        KeepCookies("sign-in", browser);
    }

    /// <summary>A refused page, a failure that nobody expected, a page that is not there, and a form without its token.</summary>
    private static async Task UseAsync(Browser browser)
    {
        await browser.OpenAsync(ProbePages.Staff);
        await browser.OpenAsync(ProbePages.Broken);
        await browser.OpenAsync("/admin/nothing-here");
        await browser.PostAsync(ProbePages.Handovers, ("password", "x"));
        await browser.OpenAsync("/admin");
    }

    private string Keep(string name, string secret)
    {
        // A short one would be found by chance.
        Assert.True(secret.Length >= 10, name);
        _secrets.Add(new(name, secret));
        return secret;
    }

    private string Remember(string code)
    {
        _codes.Add(code);
        return code;
    }

    private void KeepLink(string name, string token)
    {
        var bytes = Base64Url.DecodeFromChars(token);
        Keep(name, token);
        Keep(name + ", its secret", Base64Url.EncodeToString(bytes.AsSpan(16)));
        Keep(name + " as hex", Convert.ToHexString(bytes));
        Keep(name + ", its secret as hex", Convert.ToHexString(bytes.AsSpan(16)));
        Keep(name + " as base64", Convert.ToBase64String(bytes));
    }

    private void KeepCookies(string name, Browser browser)
    {
        foreach (var cookie in (string[])[PanelCookies.Session, PanelCookies.Step, PanelCookies.Form])
        {
            if (browser.Cookie(cookie) is { Length: > 0 } value)
            {
                Keep($"cookie {cookie}, {name}", value);
                // What comes after the part that every value of the library shares.
                Keep($"cookie {cookie}, {name}, its end", value[^40..]);
            }
        }
    }

    /// <summary>The keys of the panel themselves, as the framework has them in memory.</summary>
    private void KeepRing(TaxiHost host)
    {
        var keys = host.Services.GetRequiredService<IKeyManager>().GetAllKeys();
        Assert.NotEmpty(keys);
        foreach (var key in keys)
        {
            var master = Assert.Single(key.Descriptor.ExportToXml().SerializedDescriptorElement.Descendants(), element => element.Name.LocalName == "value");
            Keep($"key {key.KeyId} of the panel", master.Value);
            Keep($"key {key.KeyId} of the panel as hex", Convert.ToHexString(Convert.FromBase64String(master.Value)));
        }
    }

    private void AssertClean(string place, IEnumerable<string> texts)
    {
        var all = texts.ToList();
        Assert.Equal([], _secrets.Where(secret => all.Exists(text => text.Contains(secret.Value, StringComparison.OrdinalIgnoreCase)))
            .Select(secret => $"{secret.Key} is in {place}"));
        Assert.Equal([], _codes.Where(code => all.Exists(text => Regex.IsMatch(ByChance().Replace(text, " "), $"(?<![0-9]){code}(?![0-9])")))
            .Select(code => $"a code of the app is in {place}"));
    }

    [GeneratedRegex(@"/admin/setup/([\w-]{64})")]
    private static partial Regex Link();

    [GeneratedRegex("<span class=\"code\">([A-Z2-7 ]{16,})</span>")]
    private static partial Regex Secret();

    [GeneratedRegex("<li class=\"code\">([^<]+)</li>")]
    private static partial Regex RecoveryCode();

    /// <summary>Identifiers, hashes, encrypted values and the parts of a second, which have digits by chance.</summary>
    [GeneratedRegex(
        @"[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}|[0-9a-f]{16,}|[0-9a-z+/_-]{40,}|:[0-9]{2}\.[0-9]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ByChance();
}
