using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Messaging.Domain;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Catalog;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>Which event tells whom, and what a text says (PLAN-19 sections 3.1 to 3.3): AC-19-d and AC-19-e.</summary>
public sealed class NotificationStartTests(DispatchServer fixture) : IClassFixture<DispatchServer>, IAsyncLifetime
{
    private readonly CapturedLog _log = new();
    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Guid _account;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture, configure: _log.AddWithSettingsTo);
        _rider = await _host.RiderAsync();
        _account = await _host.AccountOfAsync(_rider);
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    // Who is told

    /// <summary>F-08/AC-4 at the notification, and every other step that a rider hears of.</summary>
    [Fact]
    public async Task A_trip_tells_its_rider_step_by_step_and_nobody_else()
    {
        var driver = await _host.DriverAsync(seconds: 241);
        await _host.RiderAsync();
        await _host.Search.AddAsync(5000);

        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await _host.MoveAsync(trip, TripState.Completed, driver);

        Assert.Equal(
            "trip_accepted_rider, driver_arrived_rider, trip_started_rider, trip_ended_rider, trip_completed_rider",
            await _host.KindsAsync(_account));
        Assert.Equal(
            [
                "تم الدفع وصدرت الفاتورة. قيّم السائق.",
                "انتهت الرحلة. الأجرة النهائية 380 SYP.",
                "بدأت الرحلة.",
                "وصل السائق إلى نقطة الانطلاق.",
                "قبِل السائق سامر رحلتك، ويصل خلال 5 دقائق.",
            ],
            await NoticeHost.TextsAsync(_rider));
        // The driver has the row of his offer, which stands in no list.
        Assert.Equal("offer_new_driver", await _host.KindsAsync(driver.Account));
        Assert.Empty(await NoticeHost.TextsAsync(driver.User));
        Assert.Equal(0, await _host.CountOfOthersAsync(_account, driver.Account));
        Assert.All(await _host.RowsAsync(_account), row =>
        {
            Assert.Equal(trip, row.TripId);
            Assert.Null(row.OfferId);
        });
        await _host.AssertNothingWaitsAsync();
    }

    /// <summary>With a longer one a text could need a third SMS. A family name does not count, because no text has one.</summary>
    [Theory]
    [InlineData(30, true)]
    [InlineData(31, false)]
    public async Task A_first_name_with_more_than_thirty_signs_is_left_out(int signs, bool isThere)
    {
        var driver = await _host.DriverAsync();
        var name = new string('س', signs);
        await _host.Trips.QueryAsync<int>($"UPDATE identity.drivers SET name = '{name} حداد حداد حداد حداد' WHERE id = '{driver.Account}'");

        await _host.AcceptedTripAsync(_rider, driver);

        Assert.Equal(
            $"قبِل السائق{(isThere ? " " + name : "")} رحلتك، ويصل خلال 4 دقائق.",
            Assert.Single(await NoticeHost.TextsAsync(_rider)));
    }

    [Fact]
    public async Task A_rider_who_cancels_tells_the_driver_and_not_himself()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);

        await _host.CancelAsync(trip, TripActor.Rider(_account), CancellationReason.RiderChangedMind);

        Assert.Equal("trip_accepted_rider", await _host.KindsAsync(_account));
        Assert.Equal(["أُلغيت الرحلة. السبب: غيّر الزبون رأيه."], await NoticeHost.TextsAsync(driver.User));
        var told = Assert.Single(await _host.RowsAsync(driver.Account), row => row.IsListed);
        Assert.Equal(("ntf.trip_cancelled_driver", trip, "The trip was cancelled. Reason: The rider changed their mind."),
            (told.Kind, told.TripId, told.TextEnglish));
    }

    /// <summary>F-16/AC-11 at the notification.</summary>
    [Fact]
    public async Task Staff_who_cancel_tell_both_and_each_in_his_own_words()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);

        await _host.CancelAsync(trip, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminRiderNoShow);

        Assert.Equal("The company cancelled your trip. Reason: You did not come to the pickup point.", (await _host.RowsAsync(_account))[^1].TextEnglish);
        Assert.Equal("The trip was cancelled. Reason: The rider did not show up.", (await _host.RowsAsync(driver.Account))[^1].TextEnglish);
    }

    [Fact]
    public async Task A_cancellation_while_the_trip_searches_tells_no_driver()
    {
        var driver = await _host.DriverAsync();
        var byRider = await _host.Search.SearchAsync(_account);
        await _host.Search.RoundAsync();
        await _host.CancelAsync(byRider, TripActor.Rider(_account), CancellationReason.RiderDriverLate);
        Assert.Empty(await _host.RowsAsync(_account));

        var byStaff = await _host.Search.SearchAsync(_account);
        await _host.CancelAsync(byStaff, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminDuplicate);

        Assert.Equal("trip_cancelled_rider", await _host.KindsAsync(_account));
        Assert.DoesNotContain(await _host.RowsAsync(driver.Account), row => row.IsListed);
    }

    /// <summary>F-08/AC-6 at the notification.</summary>
    [Fact]
    public async Task A_driver_who_gives_the_trip_back_tells_the_rider_and_the_next_one_too()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await _host.GiveBackAsync(trip, driver);
        var next = await _host.DriverAsync(seconds: 60);
        await _host.AcceptAsync(trip, next);

        Assert.Equal("trip_accepted_rider, trip_searching_again_rider, trip_accepted_rider", await _host.KindsAsync(_account));
        Assert.DoesNotContain(await _host.RowsAsync(driver.Account), row => row.IsListed);
        // The second one never had an offer, so nobody knows how long his way is.
        Assert.Equal("Your driver سامر accepted your trip.", (await _host.RowsAsync(_account))[^1].TextEnglish);
    }

    /// <summary>F-05/AC-4 at the notification.</summary>
    [Fact]
    public async Task A_search_that_finds_nobody_tells_the_rider()
    {
        await _host.Search.SearchAsync(_account);
        await _host.Search.AdvanceAsync(180);
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();

        var told = await _host.RowAsync(_account);
        Assert.Equal(("ntf.trip_no_driver_rider", "No driver is available now. You can request again."), (told.Kind, told.TextEnglish));
    }

    [Fact]
    public async Task An_event_that_comes_twice_tells_once_also_when_the_inbox_forgot_it()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await _host.CancelAsync(trip, TripActor.Staff(Guid.NewGuid()), CancellationReason.AdminDuplicate);
        var before = (await _host.KindsAsync(_account), await _host.KindsAsync(driver.Account));
        var messages = (await _host.MessagesAsync("NotificationCreated")).Count;

        foreach (var forgets in new[] { false, true })
        {
            if (forgets)
            {
                await _host.Trips.QueryAsync<int>("DELETE FROM messaging.inbox_events RETURNING 1");
            }

            await _host.Search.RepeatEventsAsync(trip);
            await _host.DeliverAsync();
        }

        Assert.Equal(("trip_accepted_rider, trip_cancelled_rider", "offer_new_driver, trip_cancelled_driver"), before);
        Assert.Equal(before, (await _host.KindsAsync(_account), await _host.KindsAsync(driver.Account)));
        Assert.Equal(messages, (await _host.MessagesAsync("NotificationCreated")).Count);
    }

    [Fact]
    public async Task The_database_refuses_a_second_notification_of_a_kind_for_one_event_and_person()
    {
        await _host.Search.SearchAsync(_account);
        await _host.Search.AdvanceAsync(180);
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();
        var row = await _host.RowAsync(_account);

        var failure = await Assert.ThrowsAsync<Npgsql.PostgresException>(() => _host.Trips.QueryAsync<int>(
            $"""
            INSERT INTO messaging.notifications (id, account_kind, account_id, kind, event_id, is_listed, text_arabic, text_english, occurred_at, created_at, tries, done_devices)
            SELECT '{Guid.NewGuid()}', account_kind, account_id, kind, event_id, is_listed, text_arabic, text_english, occurred_at, created_at, tries, done_devices
            FROM messaging.notifications WHERE id = '{row.Id}' RETURNING 1
            """));

        Assert.Equal(Npgsql.PostgresErrorCodes.UniqueViolation, failure.SqlState);
    }

    /// <summary>A text says what was true at that moment, in both languages, and the push of it names nobody.</summary>
    [Fact]
    public async Task A_notification_keeps_its_text_and_the_moment_of_its_event_and_of_its_push()
    {
        var driver = await _host.DriverAsync(seconds: 60);
        await _host.AcceptedTripAsync(_rider, driver);
        var at = _host.Now;
        var row = await _host.RowAsync(_account);
        await _host.Trips.QueryAsync<int>($"UPDATE identity.drivers SET name = 'رامي' WHERE id = '{driver.Account}' RETURNING 1");

        Assert.Equal(["قبِل السائق سامر رحلتك، ويصل خلال دقيقة واحدة."], await NoticeHost.TextsAsync(_rider));
        Assert.Equal(("قبِل السائق رحلتك، ويصل خلال دقيقة واحدة.", "Your driver accepted your trip and arrives in 1 minute."), (row.PushArabic, row.PushEnglish));
        Assert.Equal((at, at, PushState.Waiting, at.AddSeconds(5), at.AddHours(1)), (row.OccurredAt, row.CreatedAt, row.PushState, row.DueAt, row.PushEndsAt));
    }

    // What nobody knows

    /// <summary>
    /// Every question fails, and a text of staff does not count. The notification begins, and the events behind it are
    /// handled at once by every module.
    /// </summary>
    [Theory]
    [InlineData("contact", "قبِل السائق رحلتك، ويصل خلال 4 دقائق.")]
    [InlineData("arrival", "قبِل السائق سامر رحلتك.")]
    [InlineData("contact,arrival", "قبِل السائق رحلتك.")]
    public async Task A_question_that_fails_holds_back_nothing(string questions, string text)
    {
        var driver = await _host.DriverAsync();
        _host.Faults.Throw(questions.Split(','));
        await _host.Trips.QueryAsync<int>(
            "INSERT INTO messaging.notification_texts (kind, arabic, english, row_version) VALUES ('ntf.driver_arrived_rider', '{nobody}', '[', 1) RETURNING 1");

        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await _host.MoveAsync(trip, TripState.InProgress, driver);

        await _host.AssertNothingWaitsAsync();
        Assert.Equal(["بدأت الرحلة.", "وصل السائق إلى نقطة الانطلاق.", text], await NoticeHost.TextsAsync(_rider));
        // One line for each question, with the kind of the failure and nothing else.
        var warnings = _log.Lines.Where(line => line.Contains("A notification goes on without", StringComparison.Ordinal)).ToList();
        Assert.Equal(questions.Split(',').Length, warnings.Count);
        Assert.All(warnings, line => Assert.Contains("(InvalidOperationException)", line, StringComparison.Ordinal));
        Assert.DoesNotContain(_log.Lines, line => line.Contains("The secret of a played failure", StringComparison.Ordinal));
        Assert.Equal(2, _log.Lines.Count(line => line.Contains("does not count any more", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_question_without_an_answer_ends_after_its_patience()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.Search.SearchAsync(_account);
        await _host.Search.RoundAsync();
        await _host.Trips.AcceptAsync(trip, driver.Account, _host.Search.Vehicle);
        var asked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _host.Faults.Before["contact"] = async cancellationToken =>
        {
            asked.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        };
        _host.Clock.MovesPauses = true;

        var delivery = _host.DeliverAsync();
        await asked.Task.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        _host.Clock.Advance(TimeSpan.FromSeconds(3));
        await delivery.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);
        _host.Clock.MovesPauses = false;

        Assert.Equal("قبِل السائق رحلتك، ويصل خلال 4 دقائق.", (await _host.RowAsync(_account)).TextArabic);
        await _host.AssertNothingWaitsAsync();
    }

    [Fact]
    public async Task A_driver_whom_nobody_knows_and_a_way_by_the_straight_line_leave_their_parts_out()
    {
        // The route service gave no time, so the offer has none.
        var driver = await _host.DriverAsync();
        _host.Search.Lead(driver, seconds: null);
        var trip = await _host.AcceptedTripAsync(_rider, driver);
        Assert.Equal("Your driver سامر accepted your trip.", (await _host.RowAsync(_account)).TextEnglish);

        await _host.GiveBackAsync(trip, driver);
        _host.PassSecond();
        await _host.Trips.AcceptAsync(trip, Guid.NewGuid(), _host.Search.Vehicle);
        await _host.DeliverAsync();

        Assert.Equal("Your driver accepted your trip.", (await _host.RowsAsync(_account))[^1].TextEnglish);
        await _host.AssertNothingWaitsAsync();
    }

    [Fact]
    public async Task Another_reason_says_nothing_of_itself()
    {
        var driver = await _host.DriverAsync();
        var trip = await _host.AcceptedTripAsync(_rider, driver);
        await TripRows.TakeAsync(_host.Host, trip, new CancelAct
        {
            Actor = TripActor.Rider(_account),
            At = _host.Now,
            Reason = CancellationReason.RiderOther,
            Text = "سبب يخص ليلى وحدها",
        });
        await _host.DeliverAsync();

        Assert.Equal(["أُلغيت الرحلة."], await NoticeHost.TextsAsync(driver.User));
    }
}
