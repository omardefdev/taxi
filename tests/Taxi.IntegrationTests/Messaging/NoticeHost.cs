using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Taxi.IntegrationTests.Dispatch;
using Taxi.IntegrationTests.Identity;
using Taxi.IntegrationTests.Support;
using Taxi.IntegrationTests.Trips;
using Taxi.Modules.Messaging.Application;
using Taxi.Modules.Messaging.Application.Notifications;
using Taxi.Modules.Messaging.Application.Pushes;
using Taxi.Modules.Messaging.Domain;
using Taxi.Modules.Messaging.Infrastructure;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Dispatch;
using Taxi.Shared.Identity;
using Taxi.Shared.Requests;
using Taxi.Shared.Trips;

namespace Taxi.IntegrationTests.Messaging;

/// <summary>A push service of a test. It keeps what it got, and says to each phone what the test wants.</summary>
internal sealed class PlayedPushes : IPushService
{
    private readonly ConcurrentQueue<(PushMessage Push, PushAddress Address)> _got = new();

    public bool IsThere { get; set; } = true;

    /// <summary>What it says to a push token.</summary>
    public Func<string, PushAnswer> Answer { get; set; } = _ => new(PushResult.Taken);

    /// <summary>What happens while the server waits for the answer.</summary>
    public Func<Task>? Meanwhile { get; set; }

    public IReadOnlyList<(PushMessage Push, PushAddress Address)> Got => [.. _got];

    public IEnumerable<string> Tokens => _got.Select(got => got.Address.Token);

    public async Task<PushAnswer> HandOverAsync(PushMessage push, PushAddress address, CancellationToken cancellationToken)
    {
        _got.Enqueue((push, address));
        await (Meanwhile?.Invoke() ?? Task.CompletedTask);
        return Answer(address.Token);
    }
}

/// <summary>The real answers of the other modules, until a test lets a question fail.</summary>
internal sealed class AskedModules(IServiceProvider provider, AskedModules.Faults faults) : IAccountContacts, IOfferFacts, ITripNumbers
{
    /// <summary>What a test does with a question, by the name of its method. It throws, or waits.</summary>
    internal sealed class Faults
    {
        public ConcurrentDictionary<string, Func<CancellationToken, Task>> Before { get; } = new();

        public void Throw(params string[] questions)
        {
            foreach (var question in questions)
            {
                Before[question] = _ => throw new InvalidOperationException("The secret of a played failure");
            }
        }
    }

    public async Task<AccountContact?> FindAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken)
    {
        await PlayAsync("contact", cancellationToken);
        return await Real<IAccountContacts>().FindAsync(kind, accountId, cancellationToken);
    }

    public async Task<IReadOnlyList<PushAddress>> ListPushAddressesAsync(AccountKind kind, Guid accountId, CancellationToken cancellationToken)
    {
        await PlayAsync("tokens", cancellationToken);
        return await Real<IAccountContacts>().ListPushAddressesAsync(kind, accountId, cancellationToken);
    }

    public async Task ForgetAsync(PushAddress address, CancellationToken cancellationToken)
    {
        await PlayAsync("forget", cancellationToken);
        await Real<IAccountContacts>().ForgetAsync(address, cancellationToken);
    }

    public async Task<int?> FindArrivalSecondsAsync(Guid tripId, Guid driverId, CancellationToken cancellationToken)
    {
        await PlayAsync("arrival", cancellationToken);
        return await Real<IOfferFacts>().FindArrivalSecondsAsync(tripId, driverId, cancellationToken);
    }

    public async Task<OfferStanding?> FindStandingAsync(Guid offerId, CancellationToken cancellationToken)
    {
        await PlayAsync("standing", cancellationToken);
        return await Real<IOfferFacts>().FindStandingAsync(offerId, cancellationToken);
    }

    public async Task<long?> FindAsync(Guid tripId, CancellationToken cancellationToken)
    {
        await PlayAsync("number", cancellationToken);
        return await Real<ITripNumbers>().FindAsync(tripId, cancellationToken);
    }

    /// <summary>Puts itself before the answers of the modules.</summary>
    public static void AddTo(IServiceCollection services, Faults faults)
    {
        KeepReal<IAccountContacts>(services);
        KeepReal<IOfferFacts>(services);
        KeepReal<ITripNumbers>(services);
        services.AddScoped(provider => new AskedModules(provider, faults));
        services.AddScoped<IAccountContacts>(provider => provider.GetRequiredService<AskedModules>());
        services.AddScoped<IOfferFacts>(provider => provider.GetRequiredService<AskedModules>());
        services.AddScoped<ITripNumbers>(provider => provider.GetRequiredService<AskedModules>());
    }

    private static void KeepReal<T>(IServiceCollection services)
        where T : class
    {
        var real = services.Single(service => service.ServiceType == typeof(T));
        services.Remove(real);
        services.AddKeyedScoped<T>("real", (provider, _) => (T)ActivatorUtilities.CreateInstance(provider, real.ImplementationType!));
    }

    private T Real<T>()
        where T : class => provider.GetRequiredKeyedService<T>("real");

    private Task PlayAsync(string question, CancellationToken cancellationToken) =>
        faults.Before.TryGetValue(question, out var play) ? play(cancellationToken) : Task.CompletedTask;
}

/// <summary>
/// A server with trips, offers and notifications. The test moves the clock, hands over the events and runs the rounds, so
/// nothing happens between two of its lines.
/// </summary>
internal sealed class NoticeHost : IAsyncDisposable
{
    private NoticeHost(SearchHost search, PlayedPushes pushes, AskedModules.Faults faults) =>
        (Search, Pushes, Faults) = (search, pushes, faults);

    public SearchHost Search { get; }

    public TripHost Trips => Search.Trips;

    public TaxiHost Host => Search.Host;

    public TestClock Clock => Search.Clock;

    public DateTimeOffset Now => Clock.GetUtcNow();

    public PlayedPushes Pushes { get; }

    public AskedModules.Faults Faults { get; }

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public static async Task<NoticeHost> StartAsync(
        DispatchServer fixture, DispatchMode mode = DispatchMode.Broadcast, Action<IWebHostBuilder>? configure = null, bool playsPushes = true)
    {
        // The tests of a class share the database, and a round of one must find nothing of another.
        foreach (var table in (string[])
            [
                "messaging.notifications", "messaging.notification_texts", "messaging.outbox_events", "messaging.inbox_events",
                "identity.push_tokens", "admin.settings",
            ])
        {
            await fixture.Apps.QueryAsync<int>($"DELETE FROM {table} RETURNING 1");
        }

        var pushes = new PlayedPushes();
        var faults = new AskedModules.Faults();
        var search = await SearchHost.StartAsync(fixture, mode, builder =>
        {
            builder.ConfigureServices(services =>
            {
                AskedModules.AddTo(services, faults);
                if (playsPushes)
                {
                    services.RemoveAll<IPushService>();
                    services.AddSingleton<IPushService>(pushes);
                }
            });
            configure?.Invoke(builder);
        });
        // The database keeps microseconds, so the clock of a test stands on a whole one.
        search.Clock.Advance(TimeSpan.FromTicks(TimeSpan.TicksPerMicrosecond - (search.Clock.GetUtcNow().Ticks % TimeSpan.TicksPerMicrosecond)));
        return new(search, pushes, faults);
    }

    public Task<AppUser> RiderAsync(string language = "ar") => Trips.RiderAsync(language);

    /// <summary>A driver near the pickup point, who uses his app and is ready for an offer.</summary>
    public Task<Worker> DriverAsync(int seconds = 240) => Search.DriverAsync(1000, seconds, signsIn: true);

    public Task<Guid> AccountOfAsync(AppUser user) => Trips.AccountOfAsync(user);

    /// <summary>A trip of a rider that a driver has taken, before the dispatch noted it. Both have heard of it.</summary>
    public async Task<Guid> AcceptedTripAsync(AppUser rider, Worker driver)
    {
        var trip = await Search.SearchAsync(await AccountOfAsync(rider));
        await Search.RoundAsync();
        await DeliverAsync();
        await AcceptAsync(trip, driver);
        return trip;
    }

    /// <summary>A driver takes a trip, a second after what happened before.</summary>
    public async Task AcceptAsync(Guid trip, Worker driver)
    {
        PassSecond();
        Assert.Equal(AcceptOutcome.Done, await Trips.AcceptAsync(trip, driver.Account, Search.Vehicle));
        await DeliverAsync();
    }

    public async Task GiveBackAsync(Guid trip, Worker driver)
    {
        PassSecond();
        await Trips.GiveBackAsync(trip, driver.Account);
        await DeliverAsync();
    }

    /// <summary>Leads an accepted trip on, state by state, with a second between two of them.</summary>
    public async Task MoveAsync(Guid trip, TripState target, Worker driver)
    {
        foreach (var state in (TripState[])[TripState.Arrived, TripState.InProgress, TripState.AwaitingPayment, TripState.Completed])
        {
            PassSecond();
            await Trips.MoveAsync(trip, state, driver.Account);
            await DeliverAsync();
            if (state == target)
            {
                return;
            }
        }
    }

    public async Task CancelAsync(Guid trip, TripActor actor, CancellationReason reason)
    {
        PassSecond();
        await TripRows.TakeAsync(Host, trip, new CancelAct { Actor = actor, At = Now, Reason = reason });
        await DeliverAsync();
    }

    /// <summary>Hands over every event that waits, also the messages of the channel.</summary>
    public Task DeliverAsync(TaxiHost? host = null) => SearchHost.DeliverInAsync(
        host ?? Host, ModuleNames.Trips, ModuleNames.Identity, ModuleNames.Dispatch, ModuleNames.Messaging);

    /// <summary>The number of a notification holds its millisecond. A server never does two steps of a trip in the same one.</summary>
    public void PassSecond() => Clock.Advance(TimeSpan.FromSeconds(1));

    /// <summary>One round of the notifications, as a server runs it every second.</summary>
    public Task RoundAsync(TaxiHost? host = null) => Search.CallAsync<NotificationRound>(round => round.RunAsync(Cancellation), host);

    /// <summary>Goes on so many seconds, and then runs a round.</summary>
    public async Task RoundAfterAsync(double seconds)
    {
        Clock.Advance(TimeSpan.FromMicroseconds(Math.Round(seconds * 1e6)));
        await RoundAsync();
    }

    public Task SetAsync(string key, string value) => Host.SetAsync(key, value);

    /// <summary>The app of somebody brings a push token.</summary>
    public static async Task BringTokenAsync(AppUser user, string token) => Assert.Equal(
        HttpStatusCode.NoContent, (await user.PutAsync("/devices/current/push-token", new { service = "Fcm", token })).Status);

    /// <summary>The rows of an account, the oldest first.</summary>
    public Task<List<Notification>> RowsAsync(Guid account) => InTablesAsync(context => context.Notifications.AsNoTracking()
        .Where(row => row.AccountId == account).OrderBy(row => row.Id).ToListAsync(Cancellation));

    /// <summary>The one row of an account.</summary>
    public async Task<Notification> RowAsync(Guid account) => Assert.Single(await RowsAsync(account));

    /// <summary>The kinds that an account got, the oldest first, without the part that all of them have.</summary>
    public async Task<string> KindsAsync(Guid account) =>
        string.Join(", ", (await RowsAsync(account)).Select(row => row.Kind["ntf.".Length..]));

    /// <summary>The notifications that nobody asked for: of every account but these.</summary>
    public Task<int> CountOfOthersAsync(params Guid[] accounts) => InTablesAsync(
        context => context.Notifications.CountAsync(row => !accounts.Contains(row.AccountId), Cancellation));

    public Task<T> InTablesAsync<T>(Func<MessagingDbContext, Task<T>> ask) => Trips.Catalog.CallAsync(ask);

    /// <summary>What an app reads of its list.</summary>
    public static async Task<JsonElement> ListAsync(AppUser user, string query = "")
    {
        var answer = await user.AskAsync(PathOf(user) + query);
        Assert.True(answer.Status == HttpStatusCode.OK, answer.Text);
        return answer.Json;
    }

    public static string PathOf(AppUser user) => user.IsRider ? "/rider/notifications" : "/driver/notifications";

    public static async Task<IReadOnlyList<string>> TextsAsync(AppUser user, string query = "") =>
        [.. (await ListAsync(user, query)).GetProperty("items").EnumerateArray().Select(item => item.GetProperty("text").GetString()!)];

    /// <summary>Puts notifications into the list of an account, a second between two of them, and returns them in their order.</summary>
    public async Task<IReadOnlyList<Guid>> FillAsync(Guid account, AccountKind kind, int count)
    {
        var ids = new List<Guid>();
        for (var number = 1; number <= count; number++)
        {
            Clock.Advance(TimeSpan.FromSeconds(1));
            ids.Add(Guid.CreateVersion7(Now));
            var row = new Notification
            {
                Id = ids[^1],
                AccountKind = kind,
                AccountId = account,
                Kind = NotificationKinds.DriverArrived.Key,
                EventId = Guid.NewGuid(),
                IsListed = true,
                TextArabic = $"خبر {ids.Count}",
                TextEnglish = $"news {ids.Count}",
                OccurredAt = Now,
                CreatedAt = Now,
            };
            await InTablesAsync(context =>
            {
                context.Notifications.Add(row);
                return context.SaveChangesAsync(Cancellation);
            });
        }

        return ids;
    }

    /// <summary>The bodies of the messages for the channel of a type, the oldest first.</summary>
    public async Task<IReadOnlyList<JsonElement>> MessagesAsync(string type) =>
        [.. (await Trips.QueryAsync<string>(
                $"""
                SELECT body::text FROM messaging.outbox_events
                WHERE type = 'messaging.realtime_message.sent.v1' AND body ->> 'type' = '{type}' ORDER BY occurred_at, id
                """))
            .Select(body => JsonDocument.Parse(body).RootElement)];

    /// <summary>Whether every event of the modules is handled, and none failed on its way.</summary>
    public async Task AssertNothingWaitsAsync()
    {
        foreach (var module in (string[])["trips", "dispatch", "messaging"])
        {
            Assert.Equal([0L], await Trips.QueryAsync<long>(
                $"SELECT count(*) FROM {module}.outbox_events WHERE handled_at IS NULL OR attempts > 0"));
        }
    }

    public ValueTask DisposeAsync() => Search.DisposeAsync();
}
