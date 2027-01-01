using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Taxi.IntegrationTests.Catalog;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Domain;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared;
using Taxi.Shared.Api;
using Taxi.Shared.Catalog;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Staff;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>
/// What the other modules keep and lose of a rider who deleted the account (PLAN-22 sections 3.8 and 3.10): AC-22-g,
/// AC-22-h, AC-22-i and AC-22-n. The trips, the offers and the notifications are real.
/// </summary>
public sealed class DeletedRiderTests(DispatchServer fixture, TestStore store)
    : IClassFixture<DispatchServer>, IClassFixture<TestStore>, IAsyncLifetime
{
    private const string OpenTrip = "409 identity.open_trip_exists";

    private NoticeHost _host = null!;
    private AppUser _rider = null!;
    private Worker _driver = null!;
    private Guid _account;

    /// <summary>A name that nobody else in the database has: the tests of the class share it.</summary>
    private readonly string _firstName = "Zq" + LettersOf(Guid.NewGuid(), 'a');
    private readonly string _familyName = "زق" + LettersOf(Guid.NewGuid(), 'ش');

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _host = await NoticeHost.StartAsync(fixture, configure: store.AddTo);
        _rider = await _host.RiderAsync();
        Assert.Equal(HttpStatusCode.OK, (await _rider.PatchAsync("/rider/profile", new { name = $"{_firstName} {_familyName}" })).Status);
        // A test asks for more codes than a person, without going through the hours between them.
        await _host.SetAsync("cfg.auth.otp_max_sends", "10");
        await NoticeHost.BringTokenAsync(_rider, "phone-of-rider");
        _account = await _host.AccountOfAsync(_rider);
        _driver = await _host.DriverAsync();
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    /// <summary>F-12/AC-8, with a trip in each open state.</summary>
    [Fact]
    public async Task A_trip_that_is_open_keeps_the_account_until_it_has_ended()
    {
        await RefuseAsync(await _host.Search.SearchAsync(_account), TripState.Searching);
        var trip = Assert.Single(await _host.Trips.QueryAsync<Guid>($"SELECT id FROM trips.trips WHERE rider_id = '{_account}'"));
        await _host.Search.RoundAsync();
        await _host.DeliverAsync();
        await _host.AcceptAsync(trip, _driver);
        await RefuseAsync(trip, TripState.Accepted);
        foreach (var state in (TripState[])[TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment])
        {
            await _host.Trips.MoveAsync(trip, state, _driver.Account);
            await RefuseAsync(trip, state);
        }

        await _host.Trips.MoveAsync(trip, TripState.Completed, _driver.Account);
        // No request leaves a trip in its first state, and it is open there too.
        var first = TripRows.New(_host.Now, rider: _account);
        await TripRows.AddAsync(_host.Host, first);
        await RefuseAsync(first.Id, TripState.Requested);
        await _host.Trips.MoveAsync(first.Id, TripState.Cancelled, _driver.Account);

        await DeleteAsync();

        async Task RefuseAsync(Guid id, TripState state)
        {
            Assert.Equal(state, (await TripRows.ReadAsync(_host.Host, id)).State);
            Assert.Equal((state, OpenTrip), (state, AppUser.Short(await _rider.DeleteAccountAsync(await _rider.NewDeletionCodeAsync()))));
            Assert.Equal("200", await _rider.TryAsync("/rider/profile"));
        }
    }

    /// <summary>F-12/AC-7 at the server, and C-10/BR-6.</summary>
    [Fact]
    public async Task The_trips_their_events_ratings_invoices_and_payments_stay_as_they_were()
    {
        var trips = new List<Guid>();
        for (var number = 1; number <= 3; number++)
        {
            var trip = await _host.AcceptedTripAsync(_rider, _driver);
            await _host.MoveAsync(trip, TripState.Completed, _driver);
            await RefreshAsync();
            Assert.Equal("200", AppUser.Short(await _rider.PostAsync(
                $"{TripHost.Address}/{trip}/rating", new { stars = number + 2, criteria = Array.Empty<object>(), comment = "سيارة نظيفة" })));
            trips.Add(trip);
        }

        await _host.DeliverAsync();
        var (before, invoices, trace) = (await RowsAsync(), await InvoicesAsync(), await TraceAsync());
        Assert.Equal((3, 3, 3), (Count("trips.trips"), Count("trips.ratings"), Count("payments.payments")));
        Assert.True(Count("trips.trip_events") >= 3 * 6, "There are not enough events of the trips.");

        await DeleteAsync();

        Assert.Equal(before, await RowsAsync());
        Assert.All(before, row => AssertNothingOf(row));
        // The driver still reads the trip and its invoice, and staff still work with it.
        await RefreshAsync();
        // Only the first name of the rider is gone there. A trip never held it.
        Assert.Contains(invoices, text => text.Contains($"\"firstName\":\"{_firstName}\"", StringComparison.Ordinal));
        Assert.Equal(invoices.Select(text => text.Replace($"\"{_firstName}\"", "null", StringComparison.Ordinal)), await InvoicesAsync());
        Assert.Equal(trace, await TraceAsync());

        int Count(string table) => before.Count(row => row.StartsWith(table + " ", StringComparison.Ordinal));

        async Task<List<string>> RowsAsync()
        {
            var rows = new List<string>();
            foreach (var (table, column) in new[]
                {
                    ("trips.trips", "id"), ("trips.trip_events", "trip_id"), ("trips.ratings", "trip_id"), ("trips.trip_codes", "trip_id"),
                    ("payments.payments", "trip_id"),
                })
            {
                rows.AddRange((await _host.Trips.QueryAsync<string>(
                    $"SELECT to_jsonb(kept)::text FROM {table} AS kept WHERE {column} IN ({string.Join(", ", trips.Select(id => $"'{id}'"))}) ORDER BY 1"))
                    .Select(row => $"{table} {row}"));
            }

            return rows;
        }

        async Task<List<string>> InvoicesAsync()
        {
            var answers = new List<string>();
            foreach (var trip in trips)
            {
                var (read, invoice) = (await _driver.User.AskAsync($"{TripHost.Address}/{trip}"), await _driver.User.AskAsync($"{TripHost.Address}/{trip}/invoice"));
                Assert.Equal(("200", "200"), (AppUser.Short(read), AppUser.Short(invoice)));
                answers.AddRange([read.Text, invoice.Text]);
            }

            return answers;
        }

        async Task<string> TraceAsync() => System.Text.Json.JsonSerializer.Serialize(await _host.Trips.Catalog.CallAsync<IStaffTrips, StaffTripTrace>(
            staff => staff.OpenTraceAsync(CatalogCalls.StaffWith([.. Taxi.IntegrationTests.Staff.RoleTable.Of("SystemAdmin")]), trips[0], Cancellation)));
    }

    /// <summary>
    /// C-10/AC-5: a rider who made a trip, got notifications and asked for codes, and after the deletion nothing of the name
    /// and of the number anywhere. A table that a later plan adds and forgets at the event is found here.
    /// </summary>
    [Fact]
    public async Task The_name_and_the_number_stand_nowhere_any_more()
    {
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);
        await _host.MoveAsync(trip, TripState.Completed, _driver);
        await _host.RoundAfterAsync(5);
        await _host.Search.SendAsync(_driver);
        await RefreshAsync();
        // An answer that is kept for a request that comes twice.
        var estimate = await _host.Trips.EstimateAsync(_rider);
        var key = Guid.NewGuid();
        var second = (await TripHost.RequestAsync(_rider, estimate, key)).Json.GetProperty("id").GetGuid();
        await _host.CancelAsync(second, TripActor.Rider(_account), CancellationReason.RiderChangedMind);
        Assert.NotEmpty(await NoticeHost.TextsAsync(_rider));
        await _rider.NewCodeAsync();

        // Both stand where they belong, so the search finds something to find.
        Assert.Equal(["identity.riders.name"], await ColumnsAsync([_firstName, _familyName]));
        Assert.Equal(["identity.riders.phone", "identity.verification_codes.phone"], await ColumnsAsync(FormsOf(_rider.Phone)));

        await DeleteAsync();
        await _host.RoundAsync();

        Assert.Empty(await ColumnsAsync([_firstName, _familyName, .. FormsOf(_rider.Phone)]));
        var kept = await StoreAsync();
        Assert.NotEmpty(kept);
        Assert.All(kept, AssertNothingOf);
        Assert.Empty(await _host.RowsAsync(_account));

        // The same number with a new account sees nothing of it.
        await _rider.EnterAsync();
        Assert.NotEqual(_account, await _host.AccountOfAsync(_rider));
        Assert.Empty(await NoticeHost.TextsAsync(_rider));
        Assert.Equal("""{"items":[],"nextCursor":null}""", (await _rider.AskAsync(TripHost.Address)).Text);
    }

    [Fact]
    public async Task Nobody_stands_behind_the_account_for_the_other_modules()
    {
        await AssertKnownAsync(isKnown: true);
        var other = await _host.RiderAsync();

        await DeleteAsync();

        await AssertKnownAsync(isKnown: false);
        _account = await _host.AccountOfAsync(other);
        _rider = other;
        Assert.NotNull(await AskAsync<IAccountContacts, AccountContact?>(accounts => accounts.FindAsync(AccountKind.Rider, _account, Cancellation)));

        async Task AssertKnownAsync(bool isKnown)
        {
            var contact = await AskAsync<IAccountContacts, AccountContact?>(accounts => accounts.FindAsync(AccountKind.Rider, _account, Cancellation));
            var tokens = await AskAsync<IAccountContacts, IReadOnlyList<PushAddress>>(
                accounts => accounts.ListPushAddressesAsync(AccountKind.Rider, _account, Cancellation));
            var names = await AskAsync<IFirstNames, IReadOnlyDictionary<Guid, string>>(all => all.FindAsync(AccountKind.Rider, [_account], Cancellation));
            var found = await AskAsync<IAccountSearch, Guid?>(search => search.FindAsync(AccountKind.Rider, _rider.Phone, Cancellation));
            Assert.Equal(
                (isKnown, isKnown ? 1 : 0, isKnown ? _firstName : null, isKnown ? _account : null),
                (contact is not null, tokens.Count, names.GetValueOrDefault(_account), found));
        }

        Task<TAnswer> AskAsync<TService, TAnswer>(Func<TService, Task<TAnswer>> ask)
            where TService : notnull => _host.Trips.Catalog.CallAsync(ask);
    }

    [Fact]
    public async Task The_event_removes_the_list_and_nothing_of_anybody_else()
    {
        var other = await _host.RiderAsync();
        var otherAccount = await _host.AccountOfAsync(other);
        await _host.FillAsync(_account, AccountKind.Rider, 3);
        await _host.FillAsync(otherAccount, AccountKind.Rider, 2);
        // A driver with the same identifier is another person.
        await _host.FillAsync(_account, AccountKind.Driver, 1);

        Assert.Equal("204", AppUser.Short(await _rider.DeleteAccountAsync(await _rider.NewDeletionCodeAsync())));
        // Until the event is handled the rows stand there, and nobody reads them: the sessions are gone.
        Assert.Equal(4, (await _host.RowsAsync(_account)).Count);
        await _host.DeliverAsync();

        Assert.Equal([AccountKind.Driver], (await _host.RowsAsync(_account)).Select(row => row.AccountKind));
        Assert.Equal(2, (await _host.RowsAsync(otherAccount)).Count);

        // The same event a second time, and one of an account that nobody knows here.
        await _host.Trips.QueryAsync<int>("DELETE FROM messaging.inbox_events WHERE handler LIKE '%DeletedRiders%' RETURNING 1");
        await _host.Trips.QueryAsync<int>("UPDATE identity.outbox_events SET handled_at = NULL WHERE type = 'identity.rider.deleted.v1' RETURNING 1");
        await _host.DeliverAsync();
        await _host.AssertNothingWaitsAsync();
        Assert.Equal(2, (await _host.RowsAsync(otherAccount)).Count);
    }

    /// <summary>
    /// A server that stops inside of the handler, after the rows went and before its transaction ended. The one that comes
    /// after it finds the event and the rows, and does all of it.
    /// </summary>
    [Fact]
    public async Task A_server_that_stops_on_the_way_loses_nothing()
    {
        await _host.FillAsync(_account, AccountKind.Rider, 3);
        // The transaction of the deletion is done, and nobody has handed its event over.
        await _rider.DeleteAccountAsync();
        Assert.Equal(3, (await _host.RowsAsync(_account)).Count);

        var counted = new List<int>();
        await using (var stopping = _host.Search.StartAnother(builder => builder.ConfigureServices(services =>
            services.AddScoped<INotificationStore>(provider => new StoppingStore(
                ActivatorUtilities.CreateInstance<NotificationStore>(provider), provider.GetRequiredService<MessagingDbContext>(), counted)))))
        {
            await SearchHost.DeliverInAsync(stopping, ModuleNames.Identity);
        }

        Assert.Equal([0], counted);
        Assert.Equal(3, (await _host.RowsAsync(_account)).Count);
        Assert.Equal([1], await WaitingAsync());

        _host.Clock.Advance(TimeSpan.FromMinutes(1));
        await _host.DeliverAsync();
        Assert.Empty(await _host.RowsAsync(_account));
        Assert.Empty(await WaitingAsync());

        Task<List<int>> WaitingAsync() => _host.Trips.QueryAsync<int>(
            "SELECT attempts FROM identity.outbox_events WHERE type = 'identity.rider.deleted.v1' AND handled_at IS NULL");
    }

    [Theory]
    [InlineData(nameof(PushResult.Taken))]
    [InlineData(nameof(PushResult.Busy))]
    [InlineData(nameof(PushResult.Gone))]
    public async Task A_notification_that_is_on_its_way_finds_its_row_gone_and_goes_no_further(string answer)
    {
        await _host.SetAsync("cfg.messaging.sms_events", "ntf.otp_code,ntf.account_deletion_code,ntf.trip_completed_rider");
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);
        await _host.MoveAsync(trip, TripState.AwaitingPayment, _driver);
        await _host.RoundAfterAsync(5);
        // The one notification that is due from here on.
        _host.PassSecond();
        await _host.Trips.MoveAsync(trip, TripState.Completed, _driver.Account);
        await _host.DeliverAsync();
        await PassTimeAsync();
        var code = await _rider.NewDeletionCodeAsync();
        _host.Pushes.Answer = _ => new(Enum.Parse<PushResult>(answer));
        var deletions = 0;
        _host.Pushes.Meanwhile = async () =>
        {
            if (Interlocked.Increment(ref deletions) == 1)
            {
                Assert.Equal("204", AppUser.Short(await _rider.DeleteAccountAsync(code)));
                await _host.DeliverAsync();
            }
        };
        var messages = _rider.Messages().Count;

        await _host.RoundAsync();
        _host.Pushes.Meanwhile = null;
        await _host.RoundAfterAsync(60);

        Assert.True(deletions >= 1, "No push was on its way.");
        Assert.Empty(await _host.RowsAsync(_account));
        Assert.Equal(messages, _rider.Messages().Count);
    }

    [Theory]
    [InlineData("on")]
    [InlineData("off")]
    public async Task An_event_of_a_trip_that_comes_after_the_deletion_reaches_nobody_and_leaves_nothing(string push)
    {
        await _host.SetAsync("cfg.feature.push", push);
        var trip = await _host.AcceptedTripAsync(_rider, _driver);
        await _host.RoundAfterAsync(5);
        // Nobody has handed over what happens from here on.
        foreach (var state in (TripState[])[TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment, TripState.Completed])
        {
            _host.PassSecond();
            await _host.Trips.MoveAsync(trip, state, _driver.Account);
        }

        var pushes = _host.Pushes.Got.Count;
        Assert.Equal("204", AppUser.Short(await _rider.DeleteAccountAsync(await _rider.NewDeletionCodeAsync())));
        await SearchHost.DeliverInAsync(_host.Host, ModuleNames.Identity);
        Assert.Empty(await _host.RowsAsync(_account));

        await _host.DeliverAsync();
        await _host.AssertNothingWaitsAsync();
        await _host.RoundAfterAsync(5);

        Assert.Empty(await _host.RowsAsync(_account));
        Assert.Equal(pushes, _host.Pushes.Got.Count);
    }

    /// <summary>The real store until it has deleted a list. Then its server stops.</summary>
    private sealed class StoppingStore(INotificationStore real, MessagingDbContext context, List<int> counted) : INotificationStore
    {
        public async Task DeleteAllAsync(Person person, CancellationToken cancellationToken)
        {
            await real.DeleteAllAsync(person, cancellationToken);
            counted.Add(await context.Notifications.CountAsync(row => row.AccountId == person.AccountId, cancellationToken));
            throw new InvalidOperationException("The server stops here.");
        }

        public Task<bool> HasAsync(Guid eventId, Person person, string kind, CancellationToken cancellationToken) => real.HasAsync(eventId, person, kind, cancellationToken);

        public void Add(Notification notification) => real.Add(notification);

        public Task<Notification?> TakeNextAsync(DateTimeOffset now, DateTimeOffset until, CancellationToken cancellationToken) => real.TakeNextAsync(now, until, cancellationToken);

        public Task ChangeAsync(Guid id, Action<Notification> change, CancellationToken cancellationToken) => real.ChangeAsync(id, change, cancellationToken);

        public Task<IReadOnlyList<Notification>> ListAsync(Person person, CursorRequest request, CancellationToken cancellationToken) => real.ListAsync(person, request, cancellationToken);

        public Task ReceiveAsync(IReadOnlyCollection<Guid> ids, DateTimeOffset now, CancellationToken cancellationToken) => real.ReceiveAsync(ids, now, cancellationToken);

        public Task<bool> IsInListAsync(Person person, Guid id, CancellationToken cancellationToken) => real.IsInListAsync(person, id, cancellationToken);

        public Task ReadUpToAsync(Person person, Guid upTo, DateTimeOffset now, CancellationToken cancellationToken) => real.ReadUpToAsync(person, upTo, now, cancellationToken);

        public Task<int> CountUnreadAsync(Person person, CancellationToken cancellationToken) => real.CountUnreadAsync(person, cancellationToken);

        public Task<int> DeleteBeforeAsync(bool isListed, DateTimeOffset moment, CancellationToken cancellationToken) => real.DeleteBeforeAsync(isListed, moment, cancellationToken);
    }

    /// <summary>Deletes the account, and lets the other modules hear of it.</summary>
    private async Task DeleteAsync()
    {
        await PassTimeAsync();
        await _rider.DeleteAccountAsync();
        await _host.DeliverAsync();
        await _host.AssertNothingWaitsAsync();
        Assert.Equal("401 identity.session_expired", await _rider.TryAsync("/rider/profile"));
    }

    /// <summary>Some minutes later. An access token lives for a quarter of an hour.</summary>
    private async Task PassTimeAsync()
    {
        _host.Clock.Advance(TimeSpan.FromMinutes(11));
        await RefreshAsync();
    }

    private async Task RefreshAsync()
    {
        await _rider.RefreshAsync();
        await _driver.User.RefreshAsync();
    }

    private static string LettersOf(Guid id, char first) =>
        string.Concat(id.ToByteArray().Take(8).Select(part => (char)(first + (part % 8))));

    /// <summary>Every way in which a person writes a number, and the way in which the database keeps it.</summary>
    private static string[] FormsOf(string phone)
    {
        var national = phone[4..];
        var arabic = string.Concat(national.Select(digit => (char)('٠' + (digit - '0'))));
        return [national, arabic, $"{national[..3]} {national[3..6]} {national[6..]}", $"{national[..3]}-{national[3..6]}-{national[6..]}"];
    }

    private void AssertNothingOf(string text)
    {
        var readable = Regex.Unescape(text.Replace("\\x", "x", StringComparison.Ordinal));
        foreach (var part in (string[])[_firstName, _familyName, .. FormsOf(_rider.Phone)])
        {
            Assert.DoesNotContain(part, readable, StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Each column of the whole database that has one of the parts, also inside of a body.</summary>
    private async Task<List<string>> ColumnsAsync(string[] parts)
    {
        var found = new List<string>();
        var condition = string.Join(" OR ", parts.Select(part => $"strpos(lower(field.value), lower('{part}')) > 0"));
        foreach (var table in await _host.Trips.QueryAsync<string>(
            "SELECT concat(schemaname, '.', tablename) FROM pg_tables WHERE schemaname NOT IN ('pg_catalog', 'information_schema')"))
        {
            found.AddRange(await _host.Trips.QueryAsync<string>(
                $"SELECT DISTINCT concat('{table}.', field.key) FROM {table} AS kept, jsonb_each_text(to_jsonb(kept)) AS field WHERE {condition}"));
        }

        return [.. found.Order(StringComparer.Ordinal)];
    }

    /// <summary>Every key of the fast store with its value, as a text.</summary>
    private async Task<List<string>> StoreAsync()
    {
        await using var connection = await store.Container.ConnectAsync();
        var (database, found) = (connection.GetDatabase(), new List<string>());
        await foreach (var key in connection.GetServers()[0].KeysAsync().WithCancellation(Cancellation))
        {
            var value = await database.KeyTypeAsync(key) switch
            {
                RedisType.String => (string?)await database.StringGetAsync(key),
                RedisType.Hash => string.Join(' ', await database.HashGetAllAsync(key)),
                RedisType.SortedSet => string.Join(' ', await database.SortedSetRangeByRankAsync(key)),
                RedisType.Set => string.Join(' ', await database.SetMembersAsync(key)),
                RedisType.List => string.Join(' ', await database.ListRangeAsync(key)),
                RedisType.Stream => string.Join(' ', (await database.StreamRangeAsync(key)).SelectMany(entry => entry.Values)),
                // Its time ended between the two questions, so it has a name and no value any more.
                RedisType.None => "",
                var other => throw new InvalidOperationException($"The search does not know a {other} of the fast store."),
            };
            found.Add($"{key} {value}");
        }

        return found;
    }
}
