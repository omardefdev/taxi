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

    public DbSet<PushToken> PushTokens => Set<PushToken>();

    public DbSet<StaffAccount> StaffAccounts => Set<StaffAccount>();

    public DbSet<StaffCredentials> StaffCredentials => Set<StaffCredentials>();

    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();

    public DbSet<StaffSession> StaffSessions => Set<StaffSession>();

    public DbSet<PanelKey> PanelKeys => Set<PanelKey>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        // The accounts of a rider and of a driver know nothing of each other, so each table has its own rule.
        modelBuilder.Entity<Rider>().HasIndex(rider => rider.Phone).IsUnique();
        modelBuilder.Entity<Driver>(drivers =>
        {
            drivers.HasIndex(driver => driver.Phone).IsUnique();
            // For the question of the catalog whether a driver has a vehicle.
            drivers.HasIndex(driver => driver.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        });
        modelBuilder.Entity<VerificationCode>().HasIndex(code => new { code.Phone, code.SentAt });
        modelBuilder.Entity<Device>().HasIndex(device => new { device.AccountKind, device.AccountId, device.AppDeviceId }).IsUnique();
        modelBuilder.Entity<Session>(session =>
        {
            session.HasOne<Device>().WithMany().HasForeignKey(row => row.DeviceId).OnDelete(DeleteBehavior.Restrict);
            session.HasIndex(row => row.AccountId).HasFilter(Alive);
            session.Ignore(row => row.Caller);
        });
        modelBuilder.Entity<PushToken>(token =>
        {
            token.HasKey(row => row.DeviceId);
            token.HasOne<Device>().WithOne().HasForeignKey<PushToken>(row => row.DeviceId).OnDelete(DeleteBehavior.Restrict);
            // A push token belongs to one device.
            token.HasIndex(row => new { row.Service, row.Value }).IsUnique();
        });
        ConfigureStaff(modelBuilder);
        modelBuilder.MapEvents();
    }

    private static void ConfigureStaff(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<StaffAccount>(account =>
        {
            account.HasIndex(row => row.UserNameKey).IsUnique();
            account.HasMany(row => row.Roles).WithMany().UsingEntity(
                "StaffAccountRole",
                // A role that staff hold cannot be deleted, also not past the service.
                right => right.HasOne(typeof(StaffRole)).WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Restrict),
                left => left.HasOne(typeof(StaffAccount)).WithMany().HasForeignKey("AccountId").OnDelete(DeleteBehavior.Restrict),
                held => held.ToTable("staff_account_roles"));
        });
        modelBuilder.Entity<StaffCredentials>(credentials =>
        {
            credentials.HasKey(row => row.AccountId);
            credentials.HasOne<StaffAccount>().WithOne().HasForeignKey<StaffCredentials>(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<StaffRole>(role =>
        {
            role.Property(row => row.StoredPermissions).HasColumnName("permissions");
            role.Ignore(row => row.Permissions);
            role.Ignore(row => row.Name);
            role.HasIndex(row => row.Initial).IsUnique();
            role.HasIndex(row => row.NameArabic).IsUnique();
            role.HasIndex(row => row.NameEnglish).IsUnique();
        });
        modelBuilder.Entity<StaffSession>(session =>
        {
            session.HasOne<StaffAccount>().WithMany().HasForeignKey(row => row.AccountId).OnDelete(DeleteBehavior.Restrict);
            session.HasIndex(row => row.AccountId).HasFilter(Alive);
        });
    }
}
