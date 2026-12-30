using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Infrastructure;

namespace Taxi.IntegrationTests.Identity;

/// <summary>The terms of use and the privacy policy, and their samples: AC-22-c. Every test has a database of its own.</summary>
public sealed class DocumentTests(PostgresServer postgres, TestStore store) : IClassFixture<TestStore>
{
    private const string NotFound = "404 common.not_found";
    private const string Rows =
        "SELECT concat_ws(' ', type, number, is_sample, split_part(text_arabic, chr(10), 1), split_part(text_english, chr(10), 1)) FROM identity.documents ORDER BY type DESC";

    private static readonly string[] Samples =
    [
        "Terms 1 t نص تجريبي للاختبار فقط. ليس نص الشركة، ولا يُلزم أحداً. Sample text for trials only. It is not the text of the company, and it binds nobody.",
        "PrivacyPolicy 1 t نص تجريبي للاختبار فقط. ليس نص الشركة، ولا يُلزم أحداً. Sample text for trials only. It is not the text of the company, and it binds nobody.",
    ];

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Everybody_reads_the_version_in_force_in_the_language_of_the_request()
    {
        await using var server = await StartAsync();
        var begin = server.Clock.GetUtcNow();
        var reader = server.Rider();

        foreach (var (path, type, text) in new[] { ("terms", "Terms", SampleDocuments.Terms), ("privacy-policy", "PrivacyPolicy", SampleDocuments.PrivacyPolicy) })
        {
            reader.Language = "ar";
            var answer = await reader.AskAsync("/public/documents/" + path);
            Assert.Equal(["type", "number", "inForceFrom", "isSample", "text"], answer.Json.EnumerateObject().Select(member => member.Name));
            Assert.Equal((type, "1", "True", text.Arabic), (answer.Member("type"), answer.Member("number"), answer.Member("isSample"), answer.Member("text")));
            Assert.Equal(begin, answer.Json.GetProperty("inForceFrom").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
            reader.Language = "en";
            Assert.Equal(text.English, (await reader.AskAsync("/public/documents/" + path)).Member("text"));
        }

        // Without an app, without a session and without a language it is Arabic.
        using var client = server.Host.CreateClient();
        Assert.Equal(SampleDocuments.Terms.Arabic, (await client.SendAsync(HttpMethod.Get, "/api/v1/public/documents/terms", null)).Member("text"));
    }

    [Fact]
    public async Task A_version_counts_from_its_moment_on_and_the_highest_number_wins()
    {
        await using var server = await StartAsync();
        var begin = server.Clock.GetUtcNow();
        await server.AddDocumentAsync("Terms", 2, begin.AddDays(1));
        await server.AddDocumentAsync("Terms", 3, begin.AddDays(1).AddHours(1));
        var reader = server.Rider(language: "en");

        Assert.Equal("1 True", await ReadAsync());
        server.Clock.Advance(TimeSpan.FromDays(1) - TimeSpan.FromMilliseconds(1));
        Assert.Equal("1 True", await ReadAsync());
        server.Clock.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal("2 False", await ReadAsync());
        Assert.Equal("Text 2", (await reader.AskAsync("/public/documents/terms")).Member("text"));
        server.Clock.Advance(TimeSpan.FromHours(1));
        Assert.Equal("3 False", await ReadAsync());
        // The other document has its own versions.
        Assert.Equal("1", (await reader.AskAsync("/public/documents/privacy-policy")).Member("number"));

        async Task<string> ReadAsync()
        {
            var answer = await reader.AskAsync("/public/documents/terms");
            return $"{answer.Member("number")} {answer.Member("isSample")}";
        }
    }

    [Theory]
    [InlineData("Terms")]
    [InlineData("privacy_policy")]
    [InlineData("0")]
    [InlineData("contract")]
    public async Task Another_type_does_not_exist(string type)
    {
        await using var server = await StartAsync();
        Assert.Equal(NotFound, await server.Rider().TryAsync("/public/documents/" + type));
    }

    [Fact]
    public async Task Without_a_version_there_is_nothing_to_read()
    {
        await using var server = await StartAsync(hasSamples: false);
        Assert.Equal(NotFound, await server.Rider().TryAsync("/public/documents/terms"));
        await server.AddDocumentAsync("Terms", 1, server.Clock.GetUtcNow().AddDays(1));
        Assert.Equal(NotFound, await server.Rider().TryAsync("/public/documents/terms"));
    }

    // The samples

    [Theory]
    [InlineData("Development")]
    [InlineData("Staging")]
    public async Task Outside_of_production_a_server_writes_the_samples_once(string environment)
    {
        await using var server = await StartAsync(hasSamples: false);
        await using var first = Run(server, environment);
        await using var second = Run(server, environment);

        // Two servers that start at one moment, several times over.
        await Task.WhenAll(Enumerable.Range(0, 10).Select(number => WriteAsync(number % 2 == 0 ? first : second)));

        Assert.Equal(Samples, await server.QueryAsync<string>(Rows));
        var ids = await server.QueryAsync<Guid>("SELECT id FROM identity.documents ORDER BY id");
        await using var restarted = Run(server, environment);
        await WriteAsync(restarted);
        Assert.Equal(ids, await server.QueryAsync<Guid>("SELECT id FROM identity.documents ORDER BY id"));
        Assert.Equal("200", await server.Rider().TryAsync("/public/documents/terms"));
    }

    [Fact]
    public async Task A_document_that_has_a_version_gets_no_sample()
    {
        await using var server = await StartAsync(hasSamples: false);
        await server.AddDocumentAsync("Terms", 4, server.Clock.GetUtcNow().AddYears(1));
        await using var host = Run(server, "Staging");

        await WriteAsync(host);

        Assert.Equal(
            ["PrivacyPolicy 1", "Terms 4"], await server.QueryAsync<string>("SELECT concat_ws(' ', type, number) FROM identity.documents ORDER BY 1"));
    }

    [Fact]
    public async Task In_production_no_sample_is_written_and_none_counts()
    {
        await using var server = await StartAsync(hasSamples: false);
        await using var production = Run(server, "Production");
        await WriteAsync(production);
        Assert.Empty(await server.QueryAsync<string>(Rows));

        // A database that came from a server for trials.
        await using (var trials = Run(server, "Staging"))
        {
            await WriteAsync(trials);
        }

        var rider = server.Rider();
        rider.Host = production;
        Assert.Equal((2, NotFound), ((await server.QueryAsync<string>(Rows)).Count, await rider.TryAsync("/public/documents/terms")));
        // Behind the sample stands the text of the company, and that one counts.
        await server.AddDocumentAsync("Terms", 2, server.Clock.GetUtcNow());
        Assert.Equal("2", (await rider.AskAsync("/public/documents/terms")).Member("number"));
    }

    [Fact]
    public async Task A_server_writes_its_first_rows_by_itself_after_its_start()
    {
        var connection = await postgres.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection, builder =>
        {
            builder.UseEnvironment("Development");
            builder.ConfigureServices(services => services.Configure<FirstRowOptions>(rows => rows.IsOn = true));
        });
        using var client = host.CreateClient();

        for (var turn = 0; (await TestDatabase.QueryAsync<long>(connection, "SELECT count(*) FROM identity.number_keys"))[0] == 0; turn++)
        {
            Assert.True(turn < 300, "The server wrote no first rows.");
            await Task.Delay(100, Cancellation);
        }

        Assert.Equal(Samples, await TestDatabase.QueryAsync<string>(connection, Rows));
    }

    // The guards of the database (AC-22-p)

    [Fact]
    public async Task The_database_refuses_every_change_of_a_version_and_of_an_acceptance()
    {
        await using var server = await StartAsync();
        await server.Rider().EnterAsync();
        Assert.Equal([PostgresServer.ApplicationRole], await server.QueryAsync<string>("SELECT current_user::text"));

        await AssertRefusedAsync();
        // The application owns the tables, so it could take the rights back. The triggers still refuse.
        await server.ExecuteAsync("GRANT ALL ON identity.documents, identity.consents TO CURRENT_USER");
        await AssertRefusedAsync();

        // And no acceptance names a version that nobody wrote.
        var missing = await Assert.ThrowsAsync<PostgresException>(() => server.ExecuteAsync(
            "INSERT INTO identity.consents SELECT gen_random_uuid(), account_kind, account_id, document_type, 9, accepted_at FROM identity.consents"));
        Assert.Equal(PostgresErrorCodes.ForeignKeyViolation, missing.SqlState);

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])
                [
                    "UPDATE identity.documents SET text_arabic = 'x'", "DELETE FROM identity.documents", "TRUNCATE identity.documents CASCADE",
                    "UPDATE identity.consents SET accepted_at = now()", "DELETE FROM identity.consents", "TRUNCATE identity.consents",
                ])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => server.ExecuteAsync(sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    private async Task<IdentityServer> StartAsync(bool hasSamples = true)
    {
        var server = new IdentityServer(postgres) { HasSamples = hasSamples };
        await server.InitializeAsync();
        return server;
    }

    private TaxiHost Run(IdentityServer server, string environment) => server.Start(builder =>
    {
        builder.UseEnvironment(environment);
        store.AddTo(builder);
        SilentSmsProvider.AddTo(builder);
    });

    private static async Task WriteAsync(TaxiHost host)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FirstRows>().WriteAsync(Cancellation);
    }
}
