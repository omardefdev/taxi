using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Domain;
using Taxi.Shared.Errors;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>AC-19-o: the SMS as the third step (PLAN-19 sections 3.4 and 3.12).</summary>
public sealed class NotificationSmsTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private const string Setting = "cfg.messaging.sms_events";
    private const string Arrived = "ntf.driver_arrived_rider";
    private const string ArrivedText = "وصل السائق إلى نقطة الانطلاق.";

    private readonly PlayedSms _sms = new();
    private readonly CapturedLog _log = new();
    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Worker _driver = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture, configure: builder =>
        {
            _log.AddWithSettingsTo(builder);
            builder.ConfigureServices(services =>
            {
                // The codes go on to the provider that the sign-in of the tests reads.
                services.RemoveAll<ISmsProvider>();
                services.AddSingleton<ISmsProvider>(provider =>
                {
                    _sms.Codes = provider.GetRequiredService<ISentMessages>() as ISmsProvider;
                    return _sms;
                });
            });
        });
        _rider = await _host.RiderAsync();
        _driver = await _host.DriverAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task With_the_default_no_notification_becomes_an_sms()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.MoveAsync(trip, TripState.Completed, _driver);

        await _host.RoundAfterAsync(5);
        await _host.RoundAfterAsync(60);

        Assert.Empty(_sms.Got);
    }

    [Fact]
    public async Task A_rider_without_a_push_token_gets_one_sms_after_the_delay()
    {
        await AllowAsync(Arrived);
        await ArriveAsync();

        await _host.RoundAfterAsync(4);
        Assert.Empty(_sms.Got);
        await _host.RoundAfterAsync(1);
        await _host.RoundAfterAsync(60);

        var sent = Assert.Single(_sms.Got);
        Assert.Equal((Arrived, _rider.Phone, ArrivedText), (sent.Kind, sent.To.Value, sent.Text));
        await AssertAsync(PushState.Impossible, hasSms: true);
    }

    [Fact]
    public async Task The_sms_has_the_language_of_the_account()
    {
        await AllowAsync(Arrived);
        var rider = await _host.RiderAsync("en");
        var trip = await _host.AcceptedTripAsync(rider, _driver);
        await _host.MoveAsync(trip, TripState.Arrived, _driver);

        await _host.RoundAfterAsync(5);

        Assert.Equal("Your driver is at the pickup point.", Assert.Single(_sms.Got).Text);
    }

    [Theory]
    [InlineData(nameof(PushResult.Busy), nameof(PushState.Failed))]
    [InlineData(nameof(PushResult.Refused), nameof(PushState.Failed))]
    [InlineData(nameof(PushResult.Gone), nameof(PushState.Impossible))]
    public async Task A_push_that_nobody_took_at_the_first_try_becomes_an_sms_and_is_not_tried_again(string result, string state)
    {
        await AllowAsync(Arrived);
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        // The push before this one was taken, so nothing has happened to the token.
        await _host.RoundAfterAsync(5);
        _host.Pushes.Answer = _ => new(Enum.Parse<PushResult>(result));
        await _host.MoveAsync(trip, TripState.Arrived, _driver);

        await _host.RoundAfterAsync(5);
        await _host.RoundAfterAsync(60);
        await _host.RoundAfterAsync(600);

        Assert.Single(_sms.Got);
        Assert.Single(_host.Pushes.Got, got => got.Push.Kind == Arrived);
        await AssertAsync(Enum.Parse<PushState>(state), hasSms: true);
    }

    [Fact]
    public async Task A_push_that_was_taken_and_an_app_that_was_faster_need_no_sms()
    {
        await AllowAsync(Arrived);
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await ArriveAsync();
        await _host.RoundAfterAsync(5);
        await AssertAsync(PushState.Taken, hasSms: false);

        var other = await _host.RiderAsync();
        var second = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(other, second);
        await _host.MoveAsync(trip, TripState.Arrived, second);
        await NoticeHost.ListAsync(other);
        await _host.RoundAfterAsync(5);

        Assert.Empty(_sms.Got);
    }

    [Fact]
    public async Task An_app_that_reads_while_the_push_service_is_asked_needs_no_sms()
    {
        await AllowAsync(Arrived);
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        await ArriveAsync();
        _host.Pushes.Answer = _ => new(PushResult.Busy);
        _host.Pushes.Meanwhile = () => NoticeHost.ListAsync(_rider);

        await _host.RoundAfterAsync(5);

        Assert.Empty(_sms.Got);
        await AssertAsync(PushState.Received, hasSms: false);
    }

    [Theory]
    [InlineData("the flag")]
    [InlineData("no service")]
    public async Task Without_pushes_the_sms_still_goes(string cause)
    {
        await AllowAsync(Arrived);
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        if (cause == "the flag")
        {
            await _host.SetAsync("cfg.feature.push", "off");
        }
        else
        {
            _host.Pushes.IsThere = false;
        }

        await ArriveAsync();
        await _host.RoundAfterAsync(5);

        Assert.Single(_sms.Got);
        Assert.Empty(_host.Pushes.Got);
        await AssertAsync(PushState.Impossible, hasSms: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_setting_that_changes_while_a_notification_waits_counts_at_its_third_step(bool isAllowedLater)
    {
        if (!isAllowedLater)
        {
            await AllowAsync(Arrived);
        }

        await ArriveAsync();
        await AllowAsync(isAllowedLater ? [Arrived] : []);
        await _host.RoundAfterAsync(5);

        Assert.Equal(isAllowedLater ? 1 : 0, _sms.Got.Count);
    }

    [Fact]
    public async Task A_kind_that_staff_add_after_the_first_try_of_its_push_stays_with_the_push()
    {
        await NoticeHost.BringTokenAsync(_rider, "phone-a");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        // The push before this one was taken.
        await _host.RoundAfterAsync(5);
        _host.Pushes.Answer = _ => new(PushResult.Busy);
        await _host.MoveAsync(trip, TripState.Arrived, _driver);
        await _host.RoundAfterAsync(5);

        await AllowAsync(Arrived);
        await _host.RoundAfterAsync(60);

        Assert.Equal(2, _host.Pushes.Got.Count(got => got.Push.Kind == Arrived));
        Assert.Empty(_sms.Got);
    }

    [Fact]
    public async Task A_provider_that_fails_holds_nothing_back_and_gets_no_second_one()
    {
        await AllowAsync(Arrived);
        _sms.IsBroken = true;
        var other = await _host.RiderAsync();
        await NoticeHost.BringTokenAsync(other, "works");
        await ArriveAsync();
        await _host.AcceptedTripAsync(other, await _host.DriverAsync());

        await _host.RoundAfterAsync(5);
        _sms.IsBroken = false;
        await _host.RoundAfterAsync(120);

        Assert.Single(_sms.Got);
        Assert.Contains("works", _host.Pushes.Tokens);
        await AssertAsync(PushState.Impossible, hasSms: true);
        await _host.AssertNothingWaitsAsync();
        Assert.Contains(_log.Lines, line => line.Contains($"The provider of SMS did not take a notification {Arrived} (InvalidOperationException)", StringComparison.Ordinal));
        Assert.DoesNotContain(_log.Lines, line => line.Contains("The secret of a played failure", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_silent_driver_can_get_an_sms_too()
    {
        await AllowAsync("ntf.driver_offline_driver");
        await _host.Search.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        _host.Clock.Advance(TimeSpan.FromSeconds(61));
        await _host.Search.CallAsync<PresenceRound>(round => round.RunAsync(Cancellation));
        await _host.DeliverAsync();

        await _host.RoundAsync();

        Assert.Equal(("ntf.driver_offline_driver", _driver.User.Phone), (Assert.Single(_sms.Got).Kind, _sms.Got[0].To.Value));
    }

    [Theory]
    [InlineData("ntf.trip_code_rider", "required")]
    [InlineData("ntf.otp_code,ntf.offer_new_driver", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.trip_started_rider", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.trip_needs_attention_staff", "unknown_value")]
    [InlineData("ntf.otp_code,ntf.otp_code", "malformed")]
    [InlineData("", "required")]
    public async Task The_setting_takes_the_kinds_that_may_go_by_sms_and_never_loses_the_verification_code(string value, string error)
    {
        var refused = await Assert.ThrowsAsync<AppException>(() => _host.SetAsync(Setting, value));

        Assert.Equal([error], refused.Fields!["value"].Select(field => field.Code));
    }

    /// <summary>These kinds may go by SMS beside the codes.</summary>
    private Task AllowAsync(params string[] kinds) => _host.SetAsync(Setting, string.Join(',', ["ntf.otp_code", "ntf.trip_code_rider", .. kinds]));

    /// <summary>The driver of the trip of the rider arrives. The rider has read what came before.</summary>
    private async Task ArriveAsync()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.MoveAsync(trip, TripState.Arrived, _driver);
    }

    private async Task AssertAsync(PushState state, bool hasSms)
    {
        var row = Assert.Single(await _host.RowsAsync(await _host.AccountOfAsync(_rider)), row => row.Kind == Arrived);
        Assert.Equal((state, hasSms, null), (row.PushState, row.SmsAt is not null, row.DueAt));
    }

    /// <summary>Keeps what is no code, or fails with it.</summary>
    private sealed class PlayedSms : ISmsProvider
    {
        private readonly ConcurrentQueue<ReadySms> _got = new();

        public ISmsProvider? Codes { get; set; }

        public bool IsBroken { get; set; }

        public IReadOnlyList<ReadySms> Got => [.. _got];

        public Task DeliverAsync(ReadySms message, CancellationToken cancellationToken)
        {
            if (message.Kind == "ntf.otp_code")
            {
                return Codes!.DeliverAsync(message, cancellationToken);
            }

            _got.Enqueue(message);
            return IsBroken ? throw new InvalidOperationException("The secret of a played failure") : Task.CompletedTask;
        }
    }
}
