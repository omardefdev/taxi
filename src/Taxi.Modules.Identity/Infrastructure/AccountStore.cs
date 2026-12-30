using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Application;
using Taxi.Modules.Identity.Domain;
using Taxi.Shared.Identity;
using Taxi.Shared.Primitives;
using Taxi.Shared.Requests;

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
        await TryLockDriverAsync(id, cancellationToken) ?? throw new InvalidOperationException("The account of a session is gone.");

    public async Task<Driver?> TryLockDriverAsync(Guid id, CancellationToken cancellationToken) =>
        (await context.Drivers.FromSql($"SELECT * FROM identity.drivers WHERE id = {id} FOR UPDATE")
            .ToListAsync(cancellationToken)).SingleOrDefault();

    public Task<Driver> GetDriverAsync(Guid id, CancellationToken cancellationToken) =>
        context.Drivers.AsNoTracking().SingleAsync(driver => driver.Id == id, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, Guid>> FindVehiclesAsync(
        IReadOnlyCollection<Guid> drivers, CancellationToken cancellationToken) =>
        await context.Drivers.Where(driver => drivers.Contains(driver.Id) && driver.VehicleId != null)
            .Select(driver => new { driver.Id, Vehicle = driver.VehicleId!.Value })
            .ToDictionaryAsync(driver => driver.Id, driver => driver.Vehicle, cancellationToken);

    public Task<bool> HasDriverOfAsync(Guid vehicleId, CancellationToken cancellationToken) =>
        context.Drivers.AnyAsync(driver => driver.VehicleId == vehicleId, cancellationToken);

    public Task<AccountContact?> FindContactAsync(AccountKind kind, Guid id, CancellationToken cancellationToken)
    {
        var found = kind == AccountKind.Rider
            ? context.Riders.Where(rider => rider.Id == id && rider.Phone != null)
                .Select(rider => new AccountContact
                {
                    FirstName = rider.Name == null ? null : FirstName.Of(rider.Name),
                    Phone = rider.Phone!,
                    Language = rider.Language,
                })
            : context.Drivers.Where(driver => driver.Id == id)
                .Select(driver => new AccountContact { FirstName = FirstName.Of(driver.Name), Phone = driver.Phone, Language = driver.Language });
        return found.SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(
        AccountKind kind, IReadOnlyCollection<Guid> accounts, CancellationToken cancellationToken)
    {
        var found = kind == AccountKind.Rider
            ? context.Riders.Where(rider => accounts.Contains(rider.Id) && rider.Name != null).Select(rider => new { rider.Id, Name = rider.Name! })
            : context.Drivers.Where(driver => accounts.Contains(driver.Id)).Select(driver => new { driver.Id, driver.Name });
        return await found.ToDictionaryAsync(account => account.Id, account => account.Name, cancellationToken);
    }

    public async Task<Guid?> FindAsync(AccountKind kind, PhoneNumber phone, CancellationToken cancellationToken)
    {
        var found = kind == AccountKind.Rider
            ? context.Riders.Where(rider => rider.Phone == phone).Select(rider => rider.Id)
            : context.Drivers.Where(driver => driver.Phone == phone).Select(driver => driver.Id);
        return await found.Select(id => (Guid?)id).SingleOrDefaultAsync(cancellationToken);
    }

    public void Add(Rider rider) => context.Riders.Add(rider);

    public void Add(Driver driver) => context.Drivers.Add(driver);
}
