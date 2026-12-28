using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Shared;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>The tables of the schema <c>dispatch</c>.</summary>
internal sealed class DispatchDbContext(DbContextOptions<DispatchDbContext> options) : ModuleDbContext(options, ModuleNames.Dispatch)
{
    public DbSet<DriverState> DriverStates => Set<DriverState>();

    public DbSet<WishChange> WishChanges => Set<WishChange>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DriverState>(states =>
        {
            states.HasKey(state => state.DriverId);
            // For the round that asks for the presence of everybody who is online.
            states.HasIndex(state => state.WishSince).HasFilter("wish = 'Online'");
        });
        // For the file of a driver, the newest first.
        modelBuilder.Entity<WishChange>().HasIndex(change => new { change.DriverId, change.At });
        modelBuilder.MapEvents();
    }
}
