using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Persistence.Requests;
using Taxi.Shared;

namespace Taxi.Modules.Dispatch.Infrastructure;

/// <summary>The tables of the schema <c>dispatch</c>.</summary>
internal sealed class DispatchDbContext(DbContextOptions<DispatchDbContext> options) : ModuleDbContext(options, ModuleNames.Dispatch)
{
    /// <summary>A trip has one running search at most.</summary>
    public const string OneRunningSearch = "ix_searches_trip_id_running";

    /// <summary>A driver has one open offer at most (F-06 BR-4).</summary>
    public const string OneOpenOffer = "ix_trip_offers_driver_id_open";

    public DbSet<DriverState> DriverStates => Set<DriverState>();

    public DbSet<WishChange> WishChanges => Set<WishChange>();

    public DbSet<Search> Searches => Set<Search>();

    public DbSet<TripOffer> TripOffers => Set<TripOffer>();

    public DbSet<OfferReceipt> OfferReceipts => Set<OfferReceipt>();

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
        modelBuilder.Entity<Search>(searches =>
        {
            searches.HasIndex(search => search.TripId).IsUnique().HasFilter("ended_at IS NULL").HasDatabaseName(OneRunningSearch);
            // An event that comes twice begins no second search.
            searches.HasIndex(search => new { search.TripId, search.TripVersion }).IsUnique();
            // For the round.
            searches.HasIndex(search => search.DueAt).HasFilter("ended_at IS NULL");
        });
        modelBuilder.Entity<TripOffer>(offers =>
        {
            offers.HasOne<Search>().WithMany().HasForeignKey(offer => offer.SearchId).OnDelete(DeleteBehavior.Restrict);
            offers.HasIndex(offer => offer.DriverId).IsUnique().HasFilter("result = 'Open'").HasDatabaseName(OneOpenOffer);
            // For who refused a trip before, and for the last offer of a driver.
            offers.HasIndex(offer => new { offer.TripId, offer.DriverId });
            // For the question of the catalog whether an offer names a vehicle.
            offers.HasIndex(offer => offer.VehicleId);
        });
        // No foreign key to the offer: its check would touch the row that an acceptance changes at the same moment.
        modelBuilder.Entity<OfferReceipt>(receipts => receipts.HasKey(receipt => receipt.OfferId));
        modelBuilder.MapEvents();
        modelBuilder.MapKeptAnswers();
    }
}
