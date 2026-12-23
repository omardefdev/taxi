using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Tracking.Domain;
using Taxi.Persistence;
using Taxi.Shared;

namespace Taxi.Modules.Tracking.Infrastructure;

/// <summary>The tables of the schema <c>tracking</c>.</summary>
internal sealed class TrackingDbContext(DbContextOptions<TrackingDbContext> options)
    : ModuleDbContext(options, ModuleNames.Tracking)
{
    public DbSet<LocationPing> LocationPings => Set<LocationPing>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<LocationPing>().HasKey(ping => new { ping.DriverId, ping.MeasuredAt });
}
