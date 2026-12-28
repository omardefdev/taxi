using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Dispatch.Application;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Dispatch;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>Keeps the wishes in the tables <c>dispatch.driver_states</c> and <c>dispatch.wish_changes</c>.</summary>
internal sealed class DriverStateStore(DispatchDbContext context) : IDriverStates
{
    public async Task<T> InTurnAsync<T>(Guid driverId, Func<Task<T>> change, CancellationToken cancellationToken)
    {
        if (context.Database.CurrentTransaction is not null)
        {
            await WaitForTurnAsync(driverId, cancellationToken);
            return await change();
        }

        // A request may change the wish twice, and each time it reads the state as it is now.
        context.ChangeTracker.Clear();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await WaitForTurnAsync(driverId, cancellationToken);
        var result = await change();
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public Task<DriverState?> ReadAsync(Guid driverId, CancellationToken cancellationToken) =>
        context.DriverStates.AsNoTracking().SingleOrDefaultAsync(state => state.DriverId == driverId, cancellationToken);

    public Task<DriverState?> LoadAsync(Guid driverId, CancellationToken cancellationToken) =>
        context.DriverStates.SingleOrDefaultAsync(state => state.DriverId == driverId, cancellationToken);

    public async Task<IReadOnlyList<DriverState>> ListOnlineAsync(CancellationToken cancellationToken) =>
        await context.DriverStates.AsNoTracking().Where(state => state.Wish == DriverWish.Online)
            .OrderBy(state => state.WishSince).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<DriverState>> ListOnlineAsync(
        IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        await context.DriverStates.AsNoTracking()
            .Where(state => state.Wish == DriverWish.Online && drivers.Contains(state.DriverId)).ToListAsync(cancellationToken);

    public void Add(DriverState state) => context.DriverStates.Add(state);

    public void Add(WishChange change) => context.WishChanges.Add(change);

    public Task SaveAsync(CancellationToken cancellationToken) => context.SaveChangesAsync(cancellationToken);

    private Task<int> WaitForTurnAsync(Guid driverId, CancellationToken cancellationToken) =>
        DriverTurns.WaitAsync(context, [driverId], cancellationToken);
}
