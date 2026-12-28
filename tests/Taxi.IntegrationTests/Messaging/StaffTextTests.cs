using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Shared.Messaging;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-q at the notifications: what staff write counts for the next one, and for no earlier one.</summary>
public sealed class StaffTextTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Accepted = "ntf.trip_accepted_rider";
    private const string Default = "قبِل السائق سامر حداد رحلتك، ويصل خلال 4 دقائق.";

    private readonly CapturedLog _log = new();
    private NoticeHost _host = null!;
    private AppUser _rider = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture, configure: _log.AddWithSettingsTo);
        _rider = await _host.RiderAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task The_next_notification_has_the_new_text_and_the_one_before_keeps_its_own()
    {
        const string Written = "<b>{driverName}</b> قادم[ خلال {minutes}] & معه سيارته.";
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await AcceptAsync();

        // A name can be missing, so it stands in brackets.
        await ChangeAsync(Accepted, Written.Replace("<b>{driverName}</b>", "السائق[ <b>{driverName}</b>]", StringComparison.Ordinal), "Your driver comes[ in {minutes}].", 0);
        await AcceptAsync();
        await _host.Search.CallAsync<INotificationTexts>(texts => texts.ResetAsync(Actor.System, Accepted, 1, Cancellation));
        await AcceptAsync();

        Assert.Equal(
            [Default, "السائق <b>سامر حداد</b> قادم خلال 4 دقائق & معه سيارته.", Default],
            await NoticeHost.TextsAsync(_rider));
        // The part with the name is left out of the push.
        await _host.RoundAfterAsync(5);
        Assert.Empty(_host.Pushes.Got);
        await ChangeAsync(Accepted, "السائق[ <b>{driverName}</b>] قادم.", "He comes.", 2);
        await AcceptAsync();
        await _host.RoundAfterAsync(5);
        Assert.Equal("السائق قادم.", Assert.Single(_host.Pushes.Got).Push.Text);
    }

    [Fact]
    public async Task The_verification_code_goes_out_with_the_text_of_staff()
    {
        await ChangeAsync("ntf.otp_code", "رمز تكسي {code}، ينتهي خلال {minutes}.", "Taxi code {code}, for {minutes}.", 0);

        // The helper of the tests reads the code in the SMS and signs in with it.
        var rider = await _host.RiderAsync();

        Assert.Matches("^رمز تكسي [0-9]{6}، ينتهي خلال دقيقتين\\.$", rider.Messages()[0]);
    }

    /// <summary>AC-19-e: a text of staff that an older version took is no reason to tell nobody.</summary>
    [Fact]
    public async Task A_text_that_no_longer_passes_leaves_the_default_and_a_line_in_the_log()
    {
        await _host.Trips.QueryAsync<int>(
            $$"""INSERT INTO messaging.notification_texts (kind, arabic, english, row_version) VALUES ('{{Accepted}}', 'قبِل {old} رحلتك.', 'Taken.', 1) RETURNING 1""");

        await AcceptAsync();

        Assert.Equal([Default], await NoticeHost.TextsAsync(_rider));
        _rider.Language = "en";
        Assert.Equal(["Taken."], await NoticeHost.TextsAsync(_rider));
        Assert.Contains(_log.Lines, line => line.Contains($"The text of staff for {Accepted} in Arabic does not count any more", StringComparison.Ordinal));
        await _host.AssertNothingWaitsAsync();
    }

    /// <summary>A driver takes a trip of the rider, and the trip ends without him, so that the next one can follow.</summary>
    private async Task AcceptAsync()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await _host.CancelAsync(trip, TripActor.Rider(await _host.AccountOfAsync(_rider)), CancellationReason.RiderChangedMind);
    }

    private Task ChangeAsync(string kind, string arabic, string english, long rowVersion) => _host.Search.CallAsync<INotificationTexts>(texts =>
        texts.ChangeAsync(CatalogCalls.StaffWith(Permissions.Messaging.TemplateManage), kind, new() { Arabic = arabic, English = english }, rowVersion, Cancellation));
}
