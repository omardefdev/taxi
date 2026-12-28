using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>The test provider of pushes, and its part of the page of the test messages (PLAN-19 section 3.10).</summary>
public sealed partial class PushPageTests(PostgresServer server)
{
    private const string Token = "a-secret-push-token";

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_test_provider_takes_every_push_and_keeps_the_last_fifty()
    {
        var clock = new TestClock();
        var provider = new TestPushService(clock);

        for (var number = 1; number <= 53; number++)
        {
            Assert.Equal(PushResult.Taken, (await HandOverAsync(provider, $"push {number}")).Result);
        }

        Assert.Equal(50, provider.Newest.Count);
        Assert.Equal(("push 53", "push 4", clock.GetUtcNow()), (provider.Newest[0].Message.Text, provider.Newest[^1].Message.Text, provider.Newest[0].At));
    }

    /// <summary>The programs of the trials look for the code of a number in the last cell of the first row with this number.</summary>
    [Fact]
    public async Task The_page_shows_the_pushes_below_the_messages_and_no_push_is_taken_for_a_code()
    {
        var connection = await server.CreateDatabaseAsync();
        await using var host = new TaxiHost(connection, builder => builder.RunIn("Staging"));
        await host.MigrateAsync();
        using var client = host.CreateClient();
        var phone = PhoneNumber.Parse("+963955000345");
        var (trip, offer) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await host.Services.GetRequiredService<ISmsProvider>().DeliverAsync(new("ntf.otp_code", phone, "رمز التحقق: 482913."), Cancellation);
        var pushes = host.Services.GetRequiredService<IPushService>();
        await HandOverAsync(pushes, "<b>123456</b>", trip: trip);
        await HandOverAsync(pushes, "رحلة جديدة 654321", AccountKind.Driver, offer: offer);

        var page = (await client.AskAsync("/dev/sms")).Text;

        var rows = PushRows().Matches(page).Select(row => row.Value).ToList();
        Assert.Equal(2, rows.Count);
        foreach (var part in (string[])["<td>Driver</td>", "رحلة جديدة 654321", $"offer {offer}", "channel offers", $"name offer-{offer}"])
        {
            Assert.Contains(part, rows[0], StringComparison.Ordinal);
        }

        foreach (var part in (string[])["<td>Rider</td>", "&lt;b&gt;123456&lt;/b&gt;", $"trip {trip}", "channel messages", $"name trip-{trip}"])
        {
            Assert.Contains(part, rows[1], StringComparison.Ordinal);
        }

        Assert.DoesNotContain(Token, page, StringComparison.Ordinal);
        var ofNumber = page.Split("<tr>").Where(row => row.Contains("955000345", StringComparison.Ordinal)).ToList();
        Assert.Equal("482913", SixDigits().Match(Assert.Single(ofNumber).Split("<td")[^1]).Value);
        Assert.True(page.IndexOf("482913", StringComparison.Ordinal) < page.IndexOf("654321", StringComparison.Ordinal));
    }

    private static Task<PushAnswer> HandOverAsync(
        IPushService service, string text, AccountKind reader = AccountKind.Rider, Guid? trip = null, Guid? offer = null) =>
        service.HandOverAsync(
            new()
            {
                NotificationId = Guid.CreateVersion7(),
                Kind = "ntf.test",
                Reader = reader,
                Text = text,
                TripId = trip,
                OfferId = offer,
                EndsAt = DateTimeOffset.UnixEpoch,
            },
            new() { DeviceId = Guid.NewGuid(), Service = PushServiceName.Fcm, Token = Token },
            Cancellation);

    [GeneratedRegex("<tr class=\"push\">.*?</tr>", RegexOptions.Singleline)]
    private static partial Regex PushRows();

    [GeneratedRegex(@"\b\d{6}\b")]
    private static partial Regex SixDigits();
}
