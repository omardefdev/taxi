using Taxi.IntegrationTests.Support;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The acceptance of the documents, and the registration that needs it: AC-22-d and AC-22-e.</summary>
public sealed class ConsentTests(IdentityServer server, PostgresServer postgres) : IClassFixture<IdentityServer>
{
    private const string Conflict = "409 common.version_conflict";
    private const string Unfinished = "403 identity.consent_required";
    private const string Name = "ليلى حداد";

    /// <summary>The steps of a trip that only its driver takes.</summary>
    private static readonly string[] OfADriver = ["arrive", "start", "end", "no-show", "cash-payment"];

    [Theory]
    [InlineData("name Terms PrivacyPolicy")]
    [InlineData("name PrivacyPolicy Terms")]
    [InlineData("Terms name PrivacyPolicy")]
    [InlineData("PrivacyPolicy Terms name")]
    public async Task The_last_thing_that_is_missing_makes_the_account_active_in_every_order(string order)
    {
        var rider = server.Rider();
        await rider.SignInAsync();
        var states = new List<string>();
        foreach (var step in order.Split(' '))
        {
            var answer = step == "name" ? await rider.PostAsync("/rider/registration", new { name = Name }) : await rider.AcceptAsync(step);
            states.Add($"{answer.Member("accountState")} {await rider.TryAsync("/rider/caller")}");
        }

        Assert.Equal(["Registering " + Unfinished, "Registering " + Unfinished, "Active 200"], states);
        Assert.Equal(
            $$"""{"name":"{{Name}}","language":"ar","accountState":"Active"}""",
            System.Text.RegularExpressions.Regex.Unescape((await rider.AskAsync("/rider/profile")).Text));
        Assert.Equal(1, await EventsAsync(rider));
    }

    [Fact]
    public async Task The_answer_says_for_each_document_what_is_in_force_and_what_is_accepted()
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal(Answer("Registering", false, false), (await rider.AskAsync("/rider/consents")).Text);
        Assert.Equal(Answer("Registering", false, true), (await rider.AcceptAsync("PrivacyPolicy")).Text);
        Assert.Equal(Answer("Registering", false, true), (await rider.AskAsync("/rider/consents")).Text);
        // The same one again changes nothing.
        var rows = await RowsAsync(rider);
        server.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(Answer("Registering", false, true), (await rider.AcceptAsync("PrivacyPolicy")).Text);
        Assert.Equal(rows, await RowsAsync(rider));
        Assert.Equal(["Rider PrivacyPolicy 1"], rows.Select(row => row[..row.LastIndexOf(' ')]));

        await rider.PostAsync("/rider/registration", new { name = Name });
        Assert.Equal(Answer("Active", true, true), (await rider.AcceptAsync("Terms")).Text);
        Assert.Equal(Answer("Active", true, true), (await rider.AcceptAsync("Terms")).Text);
        Assert.Equal(1, await EventsAsync(rider));

        static string Answer(string state, bool terms, bool policy) =>
            $$"""
            {"accountState":"{{state}}","documents":[{"type":"Terms","numberInForce":1,"isAccepted":{{Text(terms)}}},{"type":"PrivacyPolicy","numberInForce":1,"isAccepted":{{Text(policy)}}}]}
            """;

        static string Text(bool value) => value ? "true" : "false";
    }

    [Fact]
    public async Task A_hundred_acceptances_at_one_moment_are_one_row()
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        var answers = await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => rider.AcceptAsync("Terms")));

        Assert.All(answers, answer => Assert.Equal("200", AppUser.Short(answer)));
        Assert.Single(answers.Select(answer => answer.Text).Distinct());
        Assert.Single(await RowsAsync(rider));
    }

    [Theory]
    [InlineData("""{"type":"Terms","number":2}""", Conflict)]
    [InlineData("""{"type":"Terms","number":0}""", Conflict)]
    [InlineData("""{"type":"Contract","number":1}""", "400 common.validation_failed")]
    [InlineData("""{"type":1,"number":1}""", "400 common.validation_failed")]
    [InlineData("""{"number":1}""", "400 common.validation_failed")]
    [InlineData("""{"type":"Terms"}""", "400 common.validation_failed")]
    public async Task What_was_not_shown_is_not_accepted(string body, string expected)
    {
        var rider = server.Rider();
        await rider.SignInAsync();

        Assert.Equal(expected, AppUser.Short(await rider.PostTextAsync("/rider/consents", body)));
        Assert.Empty(await RowsAsync(rider));
    }

    [Fact]
    public async Task A_driver_has_no_such_path()
    {
        var driver = await (await server.DriverAsync()).EnterAsync();

        Assert.Equal("404 common.not_found", await driver.TryAsync("/rider/consents"));
        Assert.Equal("404 common.not_found", AppUser.Short(await driver.AcceptAsync("Terms")));
    }

    [Fact]
    public async Task A_version_that_comes_into_force_meanwhile_has_to_be_read_first()
    {
        await using var own = await StartAsync(hasSamples: true);
        var rider = own.Rider();
        await rider.SignInAsync();
        await rider.PostAsync("/rider/registration", new { name = Name });
        await rider.AcceptAsync("Terms");
        await own.AddDocumentAsync("Terms", 2, own.Clock.GetUtcNow().AddMinutes(1));
        await own.AddDocumentAsync("PrivacyPolicy", 2, own.Clock.GetUtcNow().AddMinutes(1));

        Assert.Equal(Conflict, AppUser.Short(await rider.AcceptAsync("PrivacyPolicy", 2)));
        own.Clock.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(Conflict, AppUser.Short(await rider.AcceptAsync("PrivacyPolicy", 1)));
        // The acceptance of version 1 of the terms says nothing about version 2.
        Assert.Equal("Registering", (await rider.AcceptAsync("PrivacyPolicy", 2)).Member("accountState"));
        Assert.Equal("Active", (await rider.AcceptAsync("Terms", 2)).Member("accountState"));
        Assert.Equal(3, (await own.QueryAsync<Guid>("SELECT id FROM identity.consents")).Count);
    }

    [Fact]
    public async Task Without_a_version_in_force_of_both_documents_no_registration_finishes()
    {
        await using var own = await StartAsync(hasSamples: false);
        await own.AddDocumentAsync("Terms", 1, own.Clock.GetUtcNow());
        var rider = own.Rider();
        await rider.SignInAsync();

        Assert.Equal("Registering", (await rider.PostAsync("/rider/registration", new { name = Name })).Member("accountState"));
        var accepted = await rider.AcceptAsync("Terms");
        Assert.Equal(
            """{"accountState":"Registering","documents":[{"type":"Terms","numberInForce":1,"isAccepted":true},{"type":"PrivacyPolicy","numberInForce":null,"isAccepted":false}]}""",
            accepted.Text);
        Assert.Equal(Conflict, AppUser.Short(await rider.AcceptAsync("PrivacyPolicy")));
        Assert.Equal(Unfinished, await rider.TryAsync("/rider/caller"));
    }

    [Fact]
    public async Task An_account_that_was_active_before_stays_active_without_an_acceptance()
    {
        var rider = server.Rider();
        await rider.SignInAsync();
        await server.ExecuteAsync($"UPDATE identity.riders SET state = 'Active', name = '{Name}' WHERE phone = '{rider.Phone}'");

        Assert.Equal("Active", (await rider.SignInAsync()).Member("accountState"));
        Assert.Equal("200", await rider.TryAsync("/rider/caller"));
        Assert.Equal("Active", (await rider.AskAsync("/rider/consents")).Member("accountState"));
        Assert.Equal("Active", (await rider.AcceptAsync("Terms")).Member("accountState"));
        Assert.Equal(0, await EventsAsync(rider));
    }

    /// <summary>F-01/AC-8: each path of the interface, for a rider who is registering.</summary>
    [Fact]
    public async Task Before_the_account_is_active_only_the_paths_of_the_registration_are_open()
    {
        var rider = server.Rider();
        await rider.SignInAsync();
        var open = new List<string>();
        foreach (var operation in DescribedOperations().Where(operation => operation != "POST /auth/sign-out"))
        {
            var (method, path) = (operation.Split(' ')[0], operation.Split(' ')[1].Replace("{type}", "terms", StringComparison.Ordinal));
            path = System.Text.RegularExpressions.Regex.Replace(path, @"\{\w+\}", _ => Guid.NewGuid().ToString());
            var answer = AppUser.Short(await rider.SendAsync(new(method), path));
            if (path.StartsWith("/driver/", StringComparison.Ordinal) || OfADriver.Contains(path.Split('/')[^1]))
            {
                Assert.Equal((operation, "404 common.not_found"), (operation, answer));
            }
            else if (answer != Unfinished)
            {
                open.Add(operation);
            }
        }

        Assert.Equal(
            [
                "GET /public/app-config", "GET /public/documents/{type}", "GET /rider/consents", "GET /rider/profile", "PATCH /rider/profile",
                "POST /auth/account-deletion", "POST /auth/account-deletion/code", "POST /auth/otp/request", "POST /auth/otp/verify",
                "POST /auth/token/refresh", "POST /rider/account/deletion", "POST /rider/account/deletion/code", "POST /rider/consents",
                "POST /rider/registration",
            ],
            open.Order(StringComparer.Ordinal));
    }

    private static IEnumerable<string> DescribedOperations()
    {
        using var description = System.Text.Json.JsonDocument.Parse(Repository.Read("api/openapi.v1.json"));
        return
        [
            .. description.RootElement.GetProperty("paths").EnumerateObject().SelectMany(path => path.Value.EnumerateObject()
                .Select(operation => $"{operation.Name.ToUpperInvariant()} {path.Name["/api/v1".Length..]}")),
        ];
    }

    private async Task<IdentityServer> StartAsync(bool hasSamples)
    {
        var own = new IdentityServer(postgres) { HasSamples = hasSamples };
        await own.InitializeAsync();
        return own;
    }

    private async Task<List<string>> RowsAsync(AppUser rider) => await server.QueryAsync<string>(
        $"""
        SELECT concat_ws(' ', account_kind, document_type, document_number, extract(epoch FROM accepted_at))
        FROM identity.consents WHERE account_id = '{await server.AccountOfAsync(rider)}'
        """);

    private async Task<int> EventsAsync(AppUser rider) => (await server.QueryAsync<Guid>(
        $"SELECT id FROM identity.outbox_events WHERE type = 'identity.rider.registered.v1' AND ordering_key = '{await server.AccountOfAsync(rider)}'")).Count;
}
