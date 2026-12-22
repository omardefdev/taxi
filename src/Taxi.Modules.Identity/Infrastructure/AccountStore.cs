using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Primitives;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>Keeps the accounts in <c>identity.riders</c> and <c>identity.drivers</c>.</summary>
internal sealed class AccountStore(IdentityDbContext context) : IAccountStore
{
    public async Task<Rider?> LockRiderAsync(PhoneNumber phone, CancellationToken cancellationToken) =>
        (await context.Riders.FromSql($"SELECT * FROM identity.riders WHERE phone = {phone.Value} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task<Rider> LockRiderAsync(Guid id, CancellationToken cancellationToken) =>
        (await context.Riders.FromSql($"SELECT * FROM identity.riders WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).Single();

    public Task<Rider> GetRiderAsync(Guid id, CancellationToken cancellationToken) =>
        context.Riders.AsNoTracking().SingleAsync(rider => rider.Id == id, cancellationToken);

    public async Task<Driver?> LockDriverAsync(PhoneNumber phone, CancellationToken cancellationToken) =>
        (await context.Drivers.FromSql($"SELECT * FROM identity.drivers WHERE phone = {phone.Value} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();

    public async Task<Driver> LockDriverAsync(Guid id, CancellationToken cancellationToken) =>
        (await context.Drivers.FromSql($"SELECT * FROM identity.drivers WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).Single();

    public Task<Driver> GetDriverAsync(Guid id, CancellationToken cancellationToken) =>
        context.Drivers.AsNoTracking().SingleAsync(driver => driver.Id == id, cancellationToken);

    public Task<bool> HasDriverAsync(PhoneNumber phone, CancellationToken cancellationToken) =>
        context.Drivers.AnyAsync(driver => driver.Phone == phone, cancellationToken);

    public void Add(Rider rider) => context.Riders.Add(rider);

    public void Add(Driver driver) => context.Drivers.Add(driver);
}
