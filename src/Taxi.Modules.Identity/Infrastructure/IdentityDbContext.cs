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

    public DbSet<SavedAddress> SavedAddresses => Set<SavedAddress>();

    public DbSet<Document> Documents => Set<Document>();

    public DbSet<Consent> Consents => Set<Consent>();

    public DbSet<NumberFingerprint> NumberFingerprints => Set<NumberFingerprint>();

    public DbSet<NumberKey> NumberKeys => Set<NumberKey>();

    public DbSet<StaffAccount> StaffAccounts => Set<StaffAccount>();

    public DbSet<StaffCredentials> StaffCredentials => Set<StaffCredentials>();

    public DbSet<StaffRole> StaffRoles => Set<StaffRole>();

    public DbSet<StaffSession> StaffSessions => Set<StaffSession>();

    public DbSet<PanelKey> PanelKeys => Set<PanelKey>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        // The accounts of a rider and of a driver know nothing of each other, so each table has its own rule.
        modelBuilder.Entity<Rider>(riders =>
        {
            riders.HasIndex(rider => rider.Phone).IsUnique();
            // Only a deleted account has no number, and it has no name either.
            riders.ToTable(table => table.HasCheckConstraint(
                "ck_riders_deleted_at",
                "CASE WHEN deleted_at IS NULL THEN phone IS NOT NULL ELSE phone IS NULL AND name IS NULL END"));
        });
        modelBuilder.Entity<Driver>(drivers =>
        {
            drivers.HasIndex(driver => driver.Phone).IsUnique();
            // For the question of the catalog whether a driver has a vehicle.
            drivers.HasIndex(driver => driver.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        });
        modelBuilder.Entity<VerificationCode>(codes =>
        {
            codes.HasIndex(code => new { code.Phone, code.SentAt });
            // A row that the version of before writes is the code of a sign-in.
            codes.Property(code => code.Purpose).HasDefaultValue(CodePurpose.SignIn).ValueGeneratedNever();
        });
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
        modelBuilder.Entity<SavedAddress>(addresses =>
        {
            // Two riders may have the same identifier, because an app makes it.
            addresses.HasKey(row => new { row.RiderId, row.Id });
            addresses.HasOne<Rider>().WithMany().HasForeignKey(row => row.RiderId).OnDelete(DeleteBehavior.Restrict);
            addresses.HasIndex(row => new { row.RiderId, row.Type }).IsUnique().HasFilter("type IN ('Home', 'Work')")
                .HasDatabaseName("ix_saved_addresses_home_and_work");
            addresses.Property(row => row.Description).HasMaxLength(SavedAddress.LongestDescription);
        });
        ConfigureDocuments(modelBuilder);
        modelBuilder.Entity<NumberFingerprint>(fingerprints =>
        {
            fingerprints.HasKey(row => row.Fingerprint);
            // For the removal of the rows that say nothing any more.
            fingerprints.HasIndex(row => row.DeletedAt).HasFilter("NOT is_blocked");
        });
        modelBuilder.Entity<NumberKey>(keys =>
        {
            keys.Property(row => row.Id).ValueGeneratedNever();
            keys.ToTable(table => table.HasCheckConstraint("ck_number_keys_id", $"id = {NumberKey.TheOne}"));
        });
        ConfigureStaff(modelBuilder);
        modelBuilder.MapEvents();
    }

    private static void ConfigureDocuments(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Document>(documents =>
        {
            documents.HasAlternateKey(row => new { row.Type, row.Number });
            documents.ToTable(table =>
            {
                table.HasCheckConstraint("ck_documents_number", "number >= 1");
                table.HasCheckConstraint(
                    "ck_documents_texts",
                    $"char_length(text_arabic) BETWEEN 1 AND {Document.LongestText} AND char_length(text_english) BETWEEN 1 AND {Document.LongestText}");
            });
        });
        modelBuilder.Entity<Consent>(consents =>
        {
            consents.HasOne<Document>().WithMany().HasForeignKey(row => new { row.DocumentType, row.DocumentNumber })
                .HasPrincipalKey(row => new { row.Type, row.Number }).OnDelete(DeleteBehavior.Restrict);
            // One acceptance of a version for an account, also when two servers store it at one moment.
            consents.HasIndex(row => new { row.AccountKind, row.AccountId, row.DocumentType, row.DocumentNumber }).IsUnique()
                .HasDatabaseName("ix_consents_account_and_version");
        });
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
