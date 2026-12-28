using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared.Messaging;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>The texts, the test provider and its page: AC-05-m.</summary>
public sealed partial class SmsTests(PostgresServer server)
{
    private static readonly PhoneNumber Somebody = PhoneNumber.Parse("+963944123456");

    [Fact]
    public void The_texts_are_those_of_the_specification()
    {
        var specified = Row().Matches(Repository.Read("docs/spec/07-notifications.md"))
            .ToDictionary(row => row.Groups["key"].Value, row => (row.Groups["ar"].Value, row.Groups["en"].Value), StringComparer.Ordinal);

        Assert.Equal([SmsKinds.VerificationCode], SmsTexts.All.Keys);
        Assert.All(SmsTexts.All, text => Assert.Equal(specified[text.Key], (text.Value.Arabic, text.Value.English)));
    }

    [Fact]
    public void A_text_needs_all_of_its_values_and_a_known_kind_and_the_error_repeats_no_value()
    {
        var withoutMinutes = new SmsMessage(SmsKinds.VerificationCode, Somebody, Language.Arabic, Values(("code", "482913")));
        var unknown = new SmsMessage("ntf.nothing", Somebody, Language.Arabic, Values(("code", "482913")));

        var missing = Assert.Throws<InvalidOperationException>(() => SmsTexts.Build(withoutMinutes));
        Assert.Equal("The message 'ntf.otp_code' came without 'minutes'.", missing.Message);
        Assert.DoesNotContain("482913", Assert.Throws<InvalidOperationException>(() => SmsTexts.Build(unknown)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_test_provider_keeps_the_last_fifty_messages()
    {
        var clock = new TestClock();
        var provider = new TestSmsProvider(clock);

        for (var number = 1; number <= 53; number++)
        {
            await provider.DeliverAsync(new("ntf.otp_code", Somebody, $"message {number}"), TestContext.Current.CancellationToken);
        }

        Assert.Equal(50, provider.Newest.Count);
        Assert.Equal(("message 53", "message 4"), (provider.Newest[0].Message.Text, provider.Newest[^1].Message.Text));
        Assert.Equal(clock.GetUtcNow(), provider.Newest[0].At);
    }

    [Theory]
    [InlineData("Development", 200)]
    [InlineData("Testing", 404)]
    [InlineData("Staging", 200)]
    [InlineData("Production", 404)]
    public async Task The_page_with_the_messages_exists_in_development_and_in_staging_and_never_in_production(string environment, int status)
    {
        var connection = await server.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection, builder =>
        {
            builder.RunIn(environment);
            if (environment == "Production")
            {
                SilentSmsProvider.AddTo(builder);
            }
        });
        using var client = host.CreateClient();
        await host.Services.GetRequiredService<ISmsSender>().SendAsync(
            new(SmsKinds.VerificationCode, Somebody, Language.English, Values(("code", "<b>48"), ("minutes", "2"))),
            TestContext.Current.CancellationToken);

        var answer = await client.AskAsync("/dev/sms");

        Assert.Equal(status, (int)answer.Status);
        if (status == StatusCodes.Status200OK)
        {
            Assert.Equal("text/html", answer.MediaType?.MediaType);
            Assert.True(answer.Headers.CacheControl?.NoStore);
            Assert.Contains("+963944123456", answer.Text, StringComparison.Ordinal);
            Assert.Contains("Verification code: &lt;b&gt;48. Valid for 2 minutes.", answer.Text, StringComparison.Ordinal);
        }
        else
        {
            Assert.Equal("", answer.Text);
        }
    }

    [Fact]
    public async Task Production_does_not_start_with_the_test_provider()
    {
        var (exitCode, _, errors) = await HostProcess.RunAsync(
            "--environment", "Production", "--ConnectionStrings:Taxi=" + TaxiHost.NoDatabase, "--urls", "http://127.0.0.1:0",
            "--ConnectionStrings:Store=" + StoreSettings.Nowhere, "--Store:Prefix=nowhere",
            "--Identity:SigningKeys:Current=" + TaxiHost.NewKey(), "--Identity:PanelKeys:Current=" + TaxiHost.NewKey(),
            "--Maps:RouteService=" + TaxiHost.NoMapService, "--Maps:SearchService=" + TaxiHost.NoMapService,
            "--Maps:MapService=" + TaxiHost.MapOfClients, "--Maps:FirstView=" + TaxiHost.FirstView);

        Assert.NotEqual(0, exitCode);
        Assert.Contains("Production has no provider of SMS", errors, StringComparison.Ordinal);
    }

    private static Dictionary<string, string> Values(params (string Name, string Value)[] values) =>
        values.ToDictionary(pair => pair.Name, pair => pair.Value, StringComparer.Ordinal);

    [GeneratedRegex(
        @"^\| `(?<key>ntf\.[a-z0-9_]+)` \| [^|]+ \| [^|]+ \| [^|]+ \| (?<ar>[^|]+) \| (?<en>[^|]+) \|",
        RegexOptions.Multiline | RegexOptions.CultureInvariant)]
    private static partial Regex Row();
}
