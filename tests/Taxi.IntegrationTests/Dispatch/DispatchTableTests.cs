using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Taxi.IntegrationTests.Support;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Modules.Dispatch.Infrastructure;
using Taxi.Shared.Dispatch;

namespace Taxi.IntegrationTests.Dispatch;

/// <summary>What the database itself keeps and refuses of a search and of an offer (AC-18-d and AC-18-h).</summary>
public sealed class DispatchTableTests(TestDatabase database) : IClassFixture<TestDatabase>, IAsyncLifetime
{
    private readonly TestClock _clock = new();
    private TaxiHost _host = null!;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        await database.MigrateOnceAsync();
        _host = new(database.Connection, builder => builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(_clock)));
    }

    public ValueTask DisposeAsync() => _host.DisposeAsync();

    [Fact]
    public async Task A_trip_has_one_running_search_and_one_search_for_a_version()
    {
        var trip = Guid.NewGuid();
        var first = await BeginAsync(trip, version: 2);

        Assert.Equal(DispatchDbContext.OneRunningSearch, await RefusedByAsync(() => BeginAsync(trip, version: 4)));

        await ChangeAsync(first.Id, search => search.Finish(SearchEnd.Accepted, _clock.GetUtcNow()));
        Assert.Equal("ix_searches_trip_id_trip_version", await RefusedByAsync(() => BeginAsync(trip, version: 2)));
        // The one that a driver gave back searches anew, and another trip is in nobody's way.
        await BeginAsync(trip, version: 4);
        await BeginAsync(Guid.NewGuid(), version: 2);
    }

    [Fact]
    public async Task A_driver_has_one_open_offer()
    {
        var driver = Guid.NewGuid();
        var (one, other) = (await BeginAsync(Guid.NewGuid()), await BeginAsync(Guid.NewGuid()));
        var first = await SendAsync(one, driver);

        Assert.Equal(DispatchDbContext.OneOpenOffer, await RefusedByAsync(() => SendAsync(other, driver)));

        await FinishAsync(first, OfferResult.Rejected);
        await SendAsync(other, driver);
    }

    [Fact]
    public async Task The_database_refuses_the_deletion_of_an_offer()
    {
        await SendAsync(await BeginAsync(Guid.NewGuid()), Guid.NewGuid());
        Assert.Equal([PostgresServer.ApplicationRole], await database.QueryAsync<string>("SELECT current_user::text"));

        await AssertRefusedAsync();
        // The application owns the table, so it could take the rights back. The trigger still refuses.
        await database.ExecuteAsync("GRANT DELETE, TRUNCATE ON dispatch.trip_offers TO CURRENT_USER");
        await AssertRefusedAsync();

        async Task AssertRefusedAsync()
        {
            foreach (var sql in (string[])["DELETE FROM dispatch.trip_offers", "TRUNCATE dispatch.trip_offers", "TRUNCATE dispatch.searches CASCADE"])
            {
                var refusal = await Assert.ThrowsAsync<PostgresException>(() => database.ExecuteAsync(sql));
                Assert.Equal((sql, PostgresErrorCodes.InsufficientPrivilege), (sql, refusal.SqlState));
            }
        }
    }

    /// <summary>An open offer takes each result once. One that ended takes only the word of the trip that its driver won.</summary>
    [Fact]
    public async Task The_result_of_an_offer_stays_unless_the_trip_says_that_its_driver_won()
    {
        var search = await BeginAsync(Guid.NewGuid());
        var results = Enum.GetValues<OfferResult>();
        foreach (var before in results)
        {
            foreach (var after in results)
            {
                var offer = await SendAsync(search, Guid.NewGuid());
                if (before != OfferResult.Open)
                {
                    await SetAsync(offer, $"result = '{before}', ended_at = now()");
                }

                var change = await Record.ExceptionAsync(() => SetAsync(offer, $"result = '{after}', ended_at = now()"));

                var passes = before == OfferResult.Open ? after != OfferResult.Open
                    : before != OfferResult.Accepted && after == OfferResult.Accepted;
                Assert.Equal((before, after, passes), (before, after, change is null));
                Assert.True(change is null or PostgresException { SqlState: PostgresErrorCodes.InsufficientPrivilege }, change?.Message);
            }
        }
    }

    [Theory]
    [InlineData("driver_id = gen_random_uuid()")]
    [InlineData("vehicle_id = gen_random_uuid()")]
    [InlineData("trip_id = gen_random_uuid()")]
    [InlineData("deadline = deadline + interval '1 hour'")]
    [InlineData("rank = 2")]
    [InlineData("staff_id = gen_random_uuid()")]
    [InlineData("arrival_seconds = 1")]
    [InlineData("sent_at = sent_at - interval '1 hour'")]
    public async Task What_an_offer_said_when_it_was_sent_never_changes(string change)
    {
        var offer = await SendAsync(await BeginAsync(Guid.NewGuid()), Guid.NewGuid());

        // Alone, and beside a result that the offer may get.
        foreach (var beside in (string[])["", "result = 'Rejected', ended_at = now(), "])
        {
            var refusal = await Assert.ThrowsAsync<PostgresException>(() => SetAsync(offer, beside + change));
            Assert.Equal((beside, PostgresErrorCodes.InsufficientPrivilege), (beside, refusal.SqlState));
        }
    }

    [Fact]
    public async Task A_search_and_an_offer_come_back_as_they_were()
    {
        var search = await BeginAsync(Guid.NewGuid());
        var offer = await SendAsync(search, Guid.NewGuid());

        await using var scope = _host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISearchStore>();
        Assert.Equivalent(search, await store.ReadAsync(search.Id, Cancellation), strict: true);
        Assert.Equivalent(offer, await store.ReadOfferAsync(offer.Id, Cancellation), strict: true);
        Assert.Equal((1, OfferResult.Open, search.Id), (offer.RowVersion, offer.Result, offer.SearchId));
    }

    private async Task<Search> BeginAsync(Guid trip, long version = 2)
    {
        var search = Search.Begin(SearchRows.Trip(_clock.GetUtcNow(), trip, version), SearchRows.Terms, _clock.GetUtcNow());
        await SaveAsync(store => store.Add(search));
        return search;
    }

    private async Task<TripOffer> SendAsync(Search search, Guid driver)
    {
        var offer = SearchRows.Offer(search, _clock.GetUtcNow(), driver);
        await SaveAsync(store => store.Add(offer));
        return offer;
    }

    private Task FinishAsync(TripOffer offer, OfferResult result) =>
        SaveAsync(async store => (await store.LoadOfferAsync(offer.Id, Cancellation)).Finish(result, _clock.GetUtcNow()));

    private Task ChangeAsync(Guid search, Action<Search> change) =>
        SaveAsync(async store => change(await store.LockAsync(search, Cancellation)));

    private Task SetAsync(TripOffer offer, string change) =>
        database.ExecuteAsync($"UPDATE dispatch.trip_offers SET {change} WHERE id = '{offer.Id}'");

    private Task SaveAsync(Action<ISearchStore> change) => SaveAsync(store =>
    {
        change(store);
        return Task.CompletedTask;
    });

    private async Task SaveAsync(Func<ISearchStore, Task> change)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ISearchStore>();
        await store.InTransactionAsync(
            async () =>
            {
                await change(store);
                await store.SaveAsync(Cancellation);
                return true;
            },
            Cancellation);
    }

    private static async Task<string?> RefusedByAsync(Func<Task> change)
    {
        var refusal = await Assert.ThrowsAsync<DbUpdateException>(change);
        var cause = Assert.IsType<PostgresException>(refusal.InnerException);
        Assert.Equal(PostgresErrorCodes.UniqueViolation, cause.SqlState);
        return cause.ConstraintName;
    }
}
