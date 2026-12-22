using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Identity.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Identity.Infrastructure;

/// <summary>The tables of the schema <c>identity</c>.</summary>
internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : ModuleDbContext(options, ModuleNames.Identity)
{
    private const string Alive = "ended_at IS NULL";

    public DbSet<Rider> Riders => Set<Rider>();

    public DbSet<Driver> Drivers => Set<Driver>();

    public DbSet<VerificationCode> VerificationCodes => Set<VerificationCode>();

    public DbSet<Device> Devices => Set<Device>();

    public DbSet<Session> Sessions => Set<Session>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        // The accounts of a rider and of a driver know nothing of each other, so each table has its own rule.
        modelBuilder.Entity<Rider>().HasIndex(rider => rider.Phone).IsUnique();
        modelBuilder.Entity<Driver>().HasIndex(driver => driver.Phone).IsUnique();
        modelBuilder.Entity<VerificationCode>().HasIndex(code => new { code.Phone, code.SentAt });
        modelBuilder.Entity<Device>().HasIndex(device => new { device.AccountKind, device.AccountId, device.AppDeviceId }).IsUnique();
        modelBuilder.Entity<Session>(session =>
        {
            session.HasOne<Device>().WithMany().HasForeignKey(row => row.DeviceId).OnDelete(DeleteBehavior.Restrict);
            session.HasIndex(row => row.AccountId).HasFilter(Alive);
            session.Ignore(row => row.Caller);
        });
        modelBuilder.MapEvents();
    }
}
