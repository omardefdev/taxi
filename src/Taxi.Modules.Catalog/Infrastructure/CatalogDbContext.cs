using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Catalog.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;
using Taxi.Shared.Maps;

namespace Taxi.Modules.Catalog.Infrastructure;

/// <summary>The tables of the schema <c>catalog</c>.</summary>
internal sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : ModuleDbContext(options, ModuleNames.Catalog)
{
    public DbSet<Place> Places => Set<Place>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        // No index but the key: every reader takes the whole table, which has at most 2,000 rows.
        modelBuilder.Entity<Place>(place =>
        {
            place.Property(row => row.NameArabic).HasMaxLength(PlaceForm.LongestName);
            place.Property(row => row.NameEnglish).HasMaxLength(PlaceForm.LongestName);
        });
        // The entries of the audit log leave through it.
        modelBuilder.MapOutbox();
    }
}
