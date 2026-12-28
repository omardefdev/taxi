using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>One round that advances every search that is due (PLAN-18 section 3.2). Two servers may run it at one moment.</summary>
internal sealed partial class SearchRound(IServiceScopeFactory scopes, ISearchStore store, TimeProvider clock, ILogger<SearchRound> logger)
{
    /// <summary>So many searches of a round go on side by side. Each one has a connection of its own.</summary>
    private const int SideBySide = 4;

    public async Task RunAsync(CancellationToken cancellationToken) => await Parallel.ForEachAsync(
        await store.ListDueAsync(clock.GetUtcNow(), cancellationToken),
        new ParallelOptions { MaxDegreeOfParallelism = SideBySide, CancellationToken = cancellationToken },
        AdvanceAsync);

    private async ValueTask AdvanceAsync(Guid search, CancellationToken cancellationToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<SearchSteps>().AdvanceAsync(search, cancellationToken);
        }
#pragma warning disable CA1031 // The search is still due, so the next round tries it again. The others go on.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            // The kind alone: the text of a failure could repeat what somebody asked with.
            LogFailed(logger, failure.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A search for a driver could not go on ({Failure}). The next round tries it again")]
    private static partial void LogFailed(ILogger logger, string failure);
}

/// <summary>
/// Advances one search as far as it can go now. The other modules are asked before the transaction that writes, and a
/// write counts only when the search did not change in between. So two servers make one set of offers.
/// </summary>
internal sealed class SearchSteps(ISearchStore store, Offers offers, Candidates candidates, ITripDispatch trips, TimeProvider clock)
{
    /// <summary>Enough for every widening with some meetings. A search that needs more goes on in the next round.</summary>
    private const int MostSteps = 20;

    public async Task AdvanceAsync(Guid id, CancellationToken cancellationToken)
    {
        for (var step = 0; step < MostSteps && await TakeAsync(id, cancellationToken); step++)
        {
        }
    }

    /// <summary>One step.</summary>
    /// <returns>Whether the search can go on now.</returns>
    private async Task<bool> TakeAsync(Guid id, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        if ((await store.ListOpenAsync(id, cancellationToken)).Any(offer => !offer.TakesAnswer(now)))
        {
            await store.InTransactionAsync(
                async () =>
                {
                    await offers.WithdrawAsync(await store.LockAsync(id, cancellationToken), onlyOverdue: true, cancellationToken);
                    await store.SaveAsync(cancellationToken);
                    return true;
                },
                cancellationToken);
        }

        if (await store.ReadAsync(id, cancellationToken) is not { IsRunning: true } search || search.DueAt > now)
        {
            return false;
        }

        // A trip that does not search any more ends its search by its event, and until then nothing is sent.
        if (await trips.FindSearchAsync(search.TripId, cancellationToken) is not { } trip || trip.Version != search.TripVersion)
        {
            return await WaitAsync(search, now + Search.Pause, cancellationToken);
        }

        if (now >= search.EndsAt)
        {
            return await EndAsync(search, cancellationToken);
        }

        var open = await store.ListOpenAsync(id, cancellationToken);
        var next = open.Aggregate(search.EndsAt, (first, offer) => Search.Earlier(first, offer.Deadline));
        // While a staff member waits for the answer of his driver, nobody else is asked (F-16/AC-10).
        var free = open.Any(offer => offer.StaffId is not null) ? 0 : search.Slots - open.Count;
        if (free <= 0)
        {
            return await WaitAsync(search, next, cancellationToken);
        }

        var asked = clock.GetUtcNow();
        var found = await candidates.FindAsync(trip, search.RadiusMetres, cancellationToken);
        if (found.Count > 0)
        {
            return await SendAsync(search, [.. found.Take(free)], isLast: found.Count < free, next, asked, cancellationToken);
        }

        return open.Count == 0
            ? await WidenAsync(search, Search.Earlier(next, now + Search.Pause), cancellationToken)
            : await WaitAsync(search, Search.Earlier(next, now + Search.Pause), cancellationToken);
    }

    /// <summary>The trip decides between the end of the time and an acceptance of the same moment.</summary>
    private async Task<bool> EndAsync(Search read, CancellationToken cancellationToken)
    {
        if (await trips.EndSearchAsync(read.TripId, cancellationToken) != EndSearchOutcome.Done)
        {
            return await WaitAsync(read, clock.GetUtcNow() + Search.Pause, cancellationToken);
        }

        return await store.InTransactionAsync(
            async () =>
            {
                await offers.EndAsync(
                    await store.LockAsync(read.Id, cancellationToken), SearchEnd.NoDriverFound, winner: null, cancellationToken);
                await store.SaveAsync(cancellationToken);
                return false;
            },
            cancellationToken);
    }

    /// <summary>Sends an offer to each of these candidates who is still free. The next step fills the slot of one who is not.</summary>
    /// <param name="read">The search as it was read.</param>
    /// <param name="chosen">One candidate for each free slot, or fewer.</param>
    /// <param name="isLast">Whether nobody stands behind them.</param>
    /// <param name="next">The first moment at which an open offer or the search ends.</param>
    /// <param name="asked">Before the other modules were asked.</param>
    /// <param name="cancellationToken">Ends the step.</param>
    private Task<bool> SendAsync(
        Search read, IReadOnlyList<Candidate> chosen, bool isLast, DateTimeOffset next, DateTimeOffset asked, CancellationToken cancellationToken)
    {
        var drivers = chosen.Select(candidate => candidate.Driver.DriverId).ToList();
        return WriteAsync(
            read,
            drivers,
            async search =>
            {
                var now = clock.GetUtcNow();
                var ready = await store.FindReadyAsync(drivers, asked, cancellationToken);
                if (now >= search.EndsAt)
                {
                    return true;
                }

                var deadline = search.DeadlineFrom(now);
                foreach (var (driver, vehicle) in chosen.Where(candidate => ready.Contains(candidate.Driver.DriverId)))
                {
                    offers.Send(new()
                    {
                        Id = Guid.CreateVersion7(now),
                        TripId = search.TripId,
                        SearchId = search.Id,
                        DriverId = driver.DriverId,
                        VehicleId = vehicle,
                        SentAt = now,
                        Deadline = deadline,
                        Rank = driver.Rank,
                        ArrivalSeconds = driver.ArrivalSeconds,
                        PickupMetres = driver.PickupMetres,
                        Ordering = driver.Ordering,
                        RadiusMetres = search.RadiusMetres,
                    });
                }

                if (ready.Count < chosen.Count)
                {
                    return true;
                }

                var moment = Search.Earlier(next, deadline);
                search.WaitUntil(isLast ? Search.Earlier(moment, now + Search.Pause) : moment);
                return false;
            },
            cancellationToken);
    }

    /// <summary>Nobody is left inside the radius, and nobody has an offer (PLAN-18 section 3.6).</summary>
    private Task<bool> WidenAsync(Search read, DateTimeOffset orLookAt, CancellationToken cancellationToken) => WriteAsync(
        read,
        [],
        search =>
        {
            var isWider = search.Widen();
            if (!isWider)
            {
                search.WaitUntil(orLookAt);
            }

            return Task.FromResult(isWider);
        },
        cancellationToken);

    private Task<bool> WaitAsync(Search read, DateTimeOffset moment, CancellationToken cancellationToken) => WriteAsync(
        read,
        [],
        search =>
        {
            search.WaitUntil(moment);
            return Task.FromResult(false);
        },
        cancellationToken);

    /// <summary>
    /// Changes a search that is still as it was read, in the turns of the drivers who get an offer. When somebody changed
    /// it or one of its offers meanwhile, nothing is written, and the next step reads it again.
    /// </summary>
    private Task<bool> WriteAsync(
        Search read, List<Guid> drivers, Func<Search, Task<bool>> change, CancellationToken cancellationToken) =>
        store.InTransactionAsync(
            async () =>
            {
                if (drivers.Count > 0)
                {
                    await store.WaitForTurnsAsync(drivers, cancellationToken);
                }

                var search = await store.LockAsync(read.Id, cancellationToken);
                if (search.RowVersion != read.RowVersion)
                {
                    return true;
                }

                var goesOn = await change(search);
                store.Touch(search);
                await store.SaveAsync(cancellationToken);
                return goesOn;
            },
            cancellationToken);
}
