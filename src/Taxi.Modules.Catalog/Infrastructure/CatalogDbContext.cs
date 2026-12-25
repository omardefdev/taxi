using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taxi.Modules.Catalog.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Maps;

namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>The tables of the schema <c>catalog</c>.</summary>
internal sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : ModuleDbContext(options, ModuleNames.Catalog)
{
    public DbSet<Place> Places => Set<Place>();

    public DbSet<ServiceType> ServiceTypes => Set<ServiceType>();

    public DbSet<VehicleType> VehicleTypes => Set<VehicleType>();

    public DbSet<Vehicle> Vehicles => Set<Vehicle>();

    public DbSet<Zone> Zones => Set<Zone>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        // No index but the key: every reader takes the whole table, which has at most 2,000 rows.
        modelBuilder.Entity<Place>(place =>
        {
            place.Property(row => row.NameArabic).HasMaxLength(PlaceForm.LongestName);
            place.Property(row => row.NameEnglish).HasMaxLength(PlaceForm.LongestName);
        });
        modelBuilder.Entity<ServiceType>(type =>
        {
            ConfigureNames(type, ServiceTypeForm.LongestName);
            RequireEnglish(type);
        });
        modelBuilder.Entity<VehicleType>(type =>
        {
            ConfigureNames(type, VehicleTypeForm.LongestName);
            RequireEnglish(type);
        });
        modelBuilder.Entity<Vehicle>(vehicle =>
        {
            vehicle.Ignore(row => row.Values);
            vehicle.Property(row => row.Plate).HasMaxLength(VehicleForm.LongestPlate);
            vehicle.Property(row => row.Mark).HasMaxLength(VehicleForm.LongestMark);
            vehicle.HasOne(row => row.VehicleType).WithMany().HasForeignKey(row => row.VehicleTypeId).OnDelete(DeleteBehavior.Restrict);
            vehicle.HasOne(row => row.ServiceType).WithMany().HasForeignKey(row => row.ServiceTypeId).OnDelete(DeleteBehavior.Restrict);
            // A vehicle that is switched off keeps its plate and is in nobody's way.
            vehicle.HasIndex(row => row.PlateForm).IsUnique().HasFilter("is_active");
        });
        modelBuilder.Entity<Zone>(zone =>
        {
            ConfigureNames(zone, ZoneForm.LongestName);
            // For the question which zones hold a point.
            zone.HasIndex(row => row.Border).HasMethod("gist");
        });
        // The entries of the audit log leave through it.
        modelBuilder.MapOutbox();
    }

    /// <summary>
    /// The lock of the changes keeps a name free for one record. The indexes are the second guard, for a
    /// change that somebody makes past the module. A compared form can be longer than its name.
    /// </summary>
    private static void ConfigureNames<TRecord>(EntityTypeBuilder<TRecord> records, int longest)
        where TRecord : NamedRecord
    {
        records.Ignore(record => record.Values);
        records.Property(record => record.NameArabic).HasMaxLength(longest);
        records.Property(record => record.NameEnglish).HasMaxLength(longest);
        records.HasIndex(record => record.NameArabicForm).IsUnique();
        records.HasIndex(record => record.NameEnglishForm).IsUnique();
    }

    private static void RequireEnglish<TRecord>(EntityTypeBuilder<TRecord> records)
        where TRecord : NamedRecord
    {
        records.Property(record => record.NameEnglish).IsRequired();
        records.Property(record => record.NameEnglishForm).IsRequired();
    }
}
