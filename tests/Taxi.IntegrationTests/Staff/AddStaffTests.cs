using System.Text.RegularExpressions;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Panel;
using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Staff;

/// <summary>AC-06-o: the command <c>add-staff</c>, as a process of its own.</summary>
public sealed partial class AddStaffTests(StaffServer server) : IClassFixture<StaffServer>
{
    [Fact]
    public async Task It_brings_the_first_administrator_into_an_empty_installation()
    {
        var connection = await server.NewDatabaseAsync();
        await using var host = new TaxiHost(connection);
        await host.MigrateAsync();

        var (exitCode, output, errors) = await RunAsync(connection, "Production", "sara", "SystemAdmin", "سارة", "حداد");

        Assert.Equal((0, ""), (exitCode, errors));
        // With the public address of the environment in front.
        var link = Assert.Single(output.Split('\n', StringSplitOptions.TrimEntries), line => line.Contains("/admin/setup/", StringComparison.Ordinal));
        Assert.StartsWith("https://taxi.example.test:8443/admin/setup/", link, StringComparison.Ordinal);

        using var browser = new Browser(host);
        await browser.OpenAsync(new Uri(link).AbsolutePath);
        var password = StaffServer.NewPassword();
        var app = await browser.SendAsync(null, ("password", password), ("passwordAgain", password));
        var phone = new AuthenticatorApp(Secret().Match(app.Html).Groups[1].Value);
        await browser.SendAsync(null, ("appCode", phone.Code()));
        await browser.OpenAsync("/admin");
        await browser.SendAsync(null, ("userName", "sara"), ("password", password));
        var home = await browser.SendAsync(null, ("code", phone.Code()));

        Assert.Equal((200, "/admin"), (home.Status, home.Address));
        Assert.All(["سارة حداد", "مدير النظام"], word => Assert.Contains(word, home.Text, StringComparison.Ordinal));
        const string Entry = "SELECT concat_ws(' ', action, actor_id, actor_name, network_address) FROM support.audit_entries WHERE action LIKE '%created' ORDER BY action";
        await EventHost.WaitUntilAsync(async () => await TestDatabase.QueryAsync<string>(connection, Entry)
            is ["identity.setup_link.created", "identity.staff_account.created"]);
    }

    [Fact]
    public async Task A_developer_gets_the_whole_address()
    {
        // In Development the command also migrates, so it needs nothing before it.
        var (exitCode, output, _) = await RunAsync(
            await server.NewDatabaseAsync(), "Development", "omar", "accountant,Customer service", "Omar", "--urls", "http://localhost:5135");

        Assert.Equal(0, exitCode);
        Assert.Matches(@"(?m)^http://localhost:5135/admin/setup/[\w-]{64}\r?$", output);
    }

    [Theory]
    [InlineData("Usage: add-staff <user name> <role>[,<role>] <name>", "sara", "SystemAdmin")]
    [InlineData("Unknown role. There are: SystemAdmin, OperationsSupervisor, Accountant, CustomerService, Auditor", "sara", "Boss", "Sara")]
    [InlineData("userName:", "s", "Auditor", "Sara")]
    [InlineData("name:", "sara", "Auditor", "1")]
    public async Task It_says_what_is_wrong(string expected, params string[] words)
    {
        var (exitCode, output, errors) = await RunAsync(server.Connection, "Testing", words);

        Assert.Equal(1, exitCode);
        Assert.Contains(expected, errors, StringComparison.Ordinal);
        Assert.DoesNotContain("/admin/setup/", output, StringComparison.Ordinal);
        Assert.Equal([0L], await server.QueryAsync<long>("SELECT count(*) FROM identity.staff_accounts"));
    }

    private static Task<(int ExitCode, string Output, string Errors)> RunAsync(string connection, string environment, params string[] words) =>
        HostProcess.RunAsync(["add-staff", .. words, "--environment", environment, "--ConnectionStrings:Taxi=" + connection,
            "--Public:Address=https://taxi.example.test:8443/", "--Public:Proxy=" + TaxiHost.NoProxy]);

    [GeneratedRegex("<span class=\"code\">([A-Z2-7 ]{16,})</span>")]
    private static partial Regex Secret();
}
