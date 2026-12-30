using System.Diagnostics;
using System.Globalization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Events;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Domain;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Infrastructure;
using Taxi.Shared.Messaging;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;
using static Taxi.IntegrationTests.Trips.TripHost;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-20-i and AC-20-j: the one SMS of a trip, from its code to the provider (PLAN-20 section 3.4).</summary>
public sealed class CodeMessageTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private readonly PlayedSms _sms = new();
    private readonly CapturedLog _log = new();
    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Worker _driver = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        // The tests of a class share the database, and a round of one must find no code of another.
        await fixture.Apps.QueryAsync<int>("DELETE FROM trips.trip_codes RETURNING 1");
        _host = await NoticeHost.StartAsync(fixture, configure: builder =>
        {
            _log.AddWithSettingsTo(builder);
            _sms.AddTo(builder);
        });
        _rider = await _host.RiderAsync();
        _driver = await _host.DriverAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // What goes out

    /// <summary>C-05/AC-1, F-12/AC-5 and C-16/AC-7.</summary>
    [Theory]
    [InlineData("ar", "رمز رحلتك {0}. أعطه للسائق سامر عند الركوب. المركبة {1}.")]
    [InlineData("en", "Your trip code: {0}. Give it to the driver سامر at pickup. Vehicle {1}.")]
    public async Task From_the_request_to_the_invoice_a_trip_has_one_sms(string language, string expected)
    {
        var rider = await _host.RiderAsync(language);
        await NoticeHost.BringTokenAsync(rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(rider, _driver);
        var seen = await rider.AskAsync($"{Address}/{trip}");
        await RoundsAsync();

        foreach (var state in (TripState[])[TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment, TripState.Completed])
        {
            _host.PassSecond();
            await _host.Trips.MoveAsync(trip, state, _driver.Account);
            await _host.DeliverAsync();
            await RoundsAsync();
        }

        Assert.Equal("200", AppUser.Short(await rider.AskAsync($"{Address}/{trip}/invoice")));
        var sent = Assert.Single(_sms.Got);
        var plate = seen.Json.GetProperty("vehicle").GetProperty("plate").GetString();
        Assert.Equal(
            ("ntf.trip_code_rider", rider.Phone, string.Format(CultureInfo.InvariantCulture, expected, seen.Member("code"), plate)),
            (sent.Kind, sent.To.Value, sent.Text));
        Assert.Equal(["Taken"], await StatesAsync(trip));
        Assert.True(_host.Pushes.Got.Count > 3, "The other notifications were not on.");
    }

    [Theory]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public async Task A_first_name_that_is_too_long_is_left_out(int signs, bool isThere)
    {
        var name = new string('س', signs);
        await _host.Trips.QueryAsync<int>($"UPDATE identity.drivers SET name = '{name} حداد' WHERE id = '{_driver.Account}' RETURNING 1");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);

        await CodeRoundAsync();

        Assert.StartsWith(
            $"رمز رحلتك {await _host.Trips.CodeOfAsync(trip)}. أعطه للسائق{(isThere ? " " + name : "")} عند الركوب.",
            Assert.Single(_sms.Got).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Each_code_has_its_own_sms_with_its_driver()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        var first = await _host.Trips.CodeOfAsync(trip);
        await CodeRoundAsync();
        await _host.GiveBackAsync(trip, _driver);
        var next = await _host.DriverAsync(seconds: 60);
        await _host.Trips.QueryAsync<int>($"UPDATE identity.drivers SET name = 'عبد الله خوري' WHERE id = '{next.Account}' RETURNING 1");
        await _host.AcceptAsync(trip, next);
        var second = await _host.Trips.CodeOfAsync(trip);
        await CodeRoundAsync();
        // And the one that staff issue.
        var third = await RenewAsync(trip);
        await CodeRoundAsync();

        Assert.Equal(
            [$"رمز رحلتك {first}. أعطه للسائق سامر", $"رمز رحلتك {second}. أعطه للسائق عبد الله", $"رمز رحلتك {third}. أعطه للسائق عبد الله"],
            _sms.Got.Select(sent => sent.Text.Split(" عند")[0]));
        Assert.Equal(["Taken", "Taken", "Taken"], await StatesAsync(trip));
    }

    [Fact]
    public async Task The_text_of_staff_comes_in_place_of_the_default()
    {
        await _host.Search.CallAsync<INotificationTexts>(texts => texts.ChangeAsync(
            CatalogCalls.StaffWith(Permissions.Messaging.TemplateManage),
            NotificationKinds.TripCode.Key,
            new() { Arabic = "[السائق {driverName} ]رمزك {code}", English = "Code {code}" },
            0,
            Cancellation));
        var trip = await _host.AcceptedTripAsync(_rider, _driver);

        await CodeRoundAsync();

        Assert.Equal($"السائق سامر رمزك {await _host.Trips.CodeOfAsync(trip)}", Assert.Single(_sms.Got).Text);
    }

    // When none goes out

    [Fact]
    public async Task Without_the_kind_in_the_setting_none_goes_out()
    {
        await _host.SetAsync("cfg.messaging.sms_events", "ntf.otp_code,ntf.account_deletion_code");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);

        await CodeRoundAsync();

        Assert.Empty(_sms.Got);
        Assert.Equal(["Impossible"], await StatesAsync(trip));
        // A verification code goes out whatever the setting says.
        Assert.NotNull(await _host.RiderAsync());
        await _host.SetAsync("cfg.messaging.sms_events", "ntf.otp_code,ntf.account_deletion_code,ntf.trip_code_rider");
        await CodeRoundAsync();
        Assert.Empty(_sms.Got);
    }

    [Fact]
    public async Task A_trip_that_is_cancelled_while_its_sms_waits_gets_none()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        Assert.Equal("204", AppUser.Short(await StepAsync(_rider, trip, "cancel", new { reason = "rider_changed_mind" })));

        await CodeRoundAsync();

        Assert.Empty(_sms.Got);
        Assert.Equal(["Impossible"], await StatesAsync(trip));
    }

    /// <summary>C-05/AC-8. The version before PLAN-20 leaves such codes too, when a release went back to it.</summary>
    [Theory]
    [InlineData("UPDATE trips.trip_codes SET sealed = 'Q2ZESjg'")]
    [InlineData("UPDATE trips.trip_codes SET made_at = made_at - interval '1 minute'")]
    public async Task A_code_that_does_not_count_any_more_goes_to_nobody(string fault)
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.Trips.QueryAsync<int>($"{fault} WHERE trip_id = '{trip}' RETURNING 1");

        await CodeRoundAsync();

        Assert.Empty(_sms.Got);
        Assert.Equal(["Impossible"], await StatesAsync(trip));
    }

    // A provider in trouble

    /// <summary>C-05/AC-8.</summary>
    [Fact]
    public async Task With_a_provider_that_fails_the_ride_starts_with_the_code_of_the_trip()
    {
        _sms.IsBroken = true;
        var trip = await _host.AcceptedTripAsync(_rider, _driver);

        await RoundsAsync();
        await RoundsAsync();

        // Nobody tries again.
        var text = Assert.Single(_sms.Got).Text;
        Assert.Equal(["Failed"], await StatesAsync(trip));
        var line = Assert.Single(_log.Lines, line => line.Contains("An SMS", StringComparison.Ordinal));
        Assert.Contains("An SMS ntf.trip_code_rider ended as Failed (InvalidOperationException). Nobody tries again", line, StringComparison.Ordinal);
        var code = (await _rider.AskAsync($"{Address}/{trip}")).Member("code")!;
        Assert.Contains(code, text, StringComparison.Ordinal);
        Assert.False(ChosenDigits.Says(line, code) || line.Contains(_rider.Phone[4..], StringComparison.Ordinal) || line.Contains("secret", StringComparison.Ordinal));

        await _host.Trips.MoveAsync(trip, TripState.Arrived, _driver.Account);
        Assert.Equal("200", AppUser.Short(await StepAsync(_driver.User, trip, "start", new { code })));
    }

    /// <summary>A server that looks by itself, with a provider that keeps everybody waiting.</summary>
    [Fact]
    public async Task With_a_provider_that_needs_ten_seconds_the_acceptances_go_on()
    {
        var held = new TaskCompletionSource();
        _sms.Meanwhile = () => held.Task;
        await using var server = _host.Search.StartAnother(WithWatch);
        _ = server.Server;
        // The ten seconds are those of the clock of the test. A busy computer needs longer for 50 acceptances.
        _host.Clock.MovesPauses = true;
        try
        {
            var times = new List<double>();
            for (var number = 0; number < 50; number++)
            {
                var trip = await TripRows.SearchAsync(server, _host.Now, rider: await _host.AccountOfAsync(_rider));
                var watch = Stopwatch.StartNew();
                await using var scope = server.Services.CreateAsyncScope();
                Assert.Equal(
                    AcceptOutcome.Done,
                    await scope.ServiceProvider.GetRequiredService<ITripDispatch>().AcceptAsync(trip, Guid.NewGuid(), _host.Search.Vehicle, Cancellation));
                times.Add(watch.Elapsed.TotalMilliseconds);
            }

            // Ten wait for the provider, and the others for them.
            await EventHost.WaitUntilAsync(() => _sms.Got.Count == 10);
            Assert.Equal(["Sending 10", "Waiting 40"], await CountsAsync());
            Assert.True(times.Order().ElementAt(25) < 1000, $"An acceptance took {times.Order().ElementAt(25):F0} ms.");

            held.SetResult();
            await EventHost.WaitUntilAsync(async () => (await CountsAsync()).SequenceEqual(["Taken 50"]));
        }
        finally
        {
            _host.Clock.MovesPauses = false;
            held.TrySetResult();
        }

        Assert.Equal(50, _sms.Got.Select(sent => sent.Text).Distinct().Count());
    }

    [Fact]
    public async Task After_ten_seconds_nobody_waits_for_a_provider_any_more()
    {
        var held = new TaskCompletionSource();
        _sms.Meanwhile = () => held.Task;
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        _host.Clock.MovesPauses = true;
        try
        {
            var round = CodeRoundAsync();
            await EventHost.WaitUntilAsync(() => _sms.Got.Count == 1);
            _host.Clock.Advance(TimeSpan.FromSeconds(9.9));
            await Task.Delay(50, Cancellation);
            Assert.False(round.IsCompleted);
            _host.Clock.Advance(TimeSpan.FromSeconds(0.1));
            await round.WaitAsync(TimeSpan.FromSeconds(30), Cancellation);
        }
        finally
        {
            _host.Clock.MovesPauses = false;
            held.SetResult();
        }

        Assert.Equal(["Failed"], await StatesAsync(trip));
        Assert.Single(_log.Lines, line => line.Contains("ended as Failed (TaskCanceledException)", StringComparison.Ordinal)
            || line.Contains("ended as Failed (OperationCanceledException)", StringComparison.Ordinal));
    }

    // Restarts and two servers

    [Fact]
    public async Task What_waits_goes_out_after_a_restart_while_its_code_counts()
    {
        // The server stops right after two acceptances, and one of the trips is cancelled before the next server comes.
        var (trip, other) = (await _host.AcceptedTripAsync(_rider, _driver), await _host.AcceptedTripAsync(await _host.RiderAsync(), await _host.DriverAsync()));
        await _host.Trips.MoveAsync(other, TripState.Cancelled, Guid.Empty);
        _host.Clock.Advance(TimeSpan.FromMinutes(20));
        Assert.Empty(_sms.Got);

        await using var server = _host.Search.StartAnother(WithWatch);
        _ = server.Server;
        await EventHost.WaitUntilAsync(async () => (await StatesAsync(trip)).SequenceEqual(["Taken"]));

        Assert.Contains(await _host.Trips.CodeOfAsync(trip), Assert.Single(_sms.Got).Text, StringComparison.Ordinal);
        Assert.Equal(["Impossible"], await StatesAsync(other));
    }

    [Fact]
    public async Task A_server_that_stops_while_it_hands_a_message_over_leaves_it_to_nobody()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        using var stopping = new CancellationTokenSource();
        _sms.Meanwhile = async () =>
        {
            await stopping.CancelAsync();
            await Task.Delay(Timeout.Infinite, stopping.Token);
        };
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _host.Search.CallAsync<CodeMessages>(round => round.RunAsync(stopping.Token)));
        _sms.Meanwhile = null;

        // Nobody knows whether it went out, so it goes out no second time.
        await using var server = _host.Search.StartAnother();
        await CodeRoundAsync(server);
        Assert.Single(_sms.Got);
        Assert.Equal(["Sending"], await StatesAsync(trip));
        // The rider has the code in the trip all the same.
        Assert.NotNull((await _rider.AskAsync($"{Address}/{trip}")).Member("code"));
    }

    [Fact]
    public async Task A_server_that_stops_after_the_message_leaves_it_as_taken()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await CodeRoundAsync();

        await using var server = _host.Search.StartAnother();
        await CodeRoundAsync(server);

        Assert.Single(_sms.Got);
        Assert.Equal(["Taken"], await StatesAsync(trip));
    }

    [Fact]
    public async Task Two_servers_send_each_code_once()
    {
        await using var other = _host.Search.StartAnother();
        var rider = await _host.AccountOfAsync(_rider);
        for (var number = 1; number <= 100; number++)
        {
            var trip = await TripRows.SearchAsync(_host.Host, _host.Now, rider: rider);
            await _host.Trips.AcceptAsync(trip, Guid.NewGuid(), _host.Search.Vehicle);

            await Task.WhenAll(CodeRoundAsync(), CodeRoundAsync(other));

            Assert.Equal(number, _sms.Got.Count);
        }

        Assert.Equal(["Taken 100"], await CountsAsync());
        Assert.Equal(100, _sms.Got.Select(sent => sent.Text).Distinct().Count());
    }

    /// <summary>The version before PLAN-20 ends no code and removes none, and a release can go back to it for a while.</summary>
    [Fact]
    public async Task A_server_tidies_what_the_version_before_left()
    {
        var states = (TripState[])[TripState.Arrived, TripState.InProgress, TripState.Completed];
        var trips = new List<Guid>();
        foreach (var state in states)
        {
            var trip = await TripRows.SearchAsync(_host.Host, _host.Now, rider: await _host.AccountOfAsync(_rider));
            await _host.Trips.MoveAsync(trip, state, Guid.NewGuid());
            trips.Add(trip);
        }

        await _host.Trips.QueryAsync<int>("UPDATE trips.trip_codes SET sealed = 'left', ended_at = NULL, sms = 'Waiting' RETURNING 1");
        await using var server = _host.Search.StartAnother(WithWatch);
        _ = server.Server;
        await EventHost.WaitUntilAsync(async () => (await CountsAsync()).SequenceEqual(["Impossible 3"]));

        var rows = new List<string>();
        foreach (var trip in trips)
        {
            rows.AddRange(await _host.Trips.QueryAsync<string>(
                $"SELECT concat(CASE WHEN ended_at IS NULL THEN 'counts' ELSE 'ended' END, ' ', coalesce(sealed, 'gone')) FROM trips.trip_codes WHERE trip_id = '{trip}'"));
        }

        Assert.Equal(["counts left", "ended left", "ended gone"], rows);
    }

    private static void WithWatch(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        services.Configure<CodeMessageOptions>(messages => (messages.IsOn, messages.Interval) = (true, TimeSpan.FromMilliseconds(50))));

    private Task CodeRoundAsync(TaxiHost? host = null) => _host.Search.CallAsync<CodeMessages>(round => round.RunAsync(Cancellation), host);

    /// <summary>Everything that a server looks for by itself, with a time that is long enough for each notification.</summary>
    private async Task RoundsAsync()
    {
        await CodeRoundAsync();
        await _host.RoundAfterAsync(5);
    }

    private async Task<string?> RenewAsync(Guid trip) => (await _host.Trips.Catalog.CallAsync<IStaffTrips, StaffTripCode>(
        trips => trips.RenewCodeAsync(CatalogCalls.StaffWith(Permissions.Trips.TripCodeView), trip, Cancellation))).Code;

    private Task<List<string>> StatesAsync(Guid trip) =>
        _host.Trips.QueryAsync<string>($"SELECT sms FROM trips.trip_codes WHERE trip_id = '{trip}' ORDER BY number");

    private Task<List<string>> CountsAsync() =>
        _host.Trips.QueryAsync<string>("SELECT concat(sms, ' ', count(*)) FROM trips.trip_codes GROUP BY sms ORDER BY sms");
}
