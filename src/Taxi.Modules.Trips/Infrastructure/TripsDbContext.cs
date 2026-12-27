using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taxi.Modules.Trips.Domain;
using Taxi.Persistence;
using Taxi.Persistence.Events;
using Taxi.Persistence.Requests;
using Taxi.Shared;
using Taxi.Shared.Catalog;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>The tables of the schema <c>trips</c>.</summary>
internal sealed class TripsDbContext(DbContextOptions<TripsDbContext> options) : ModuleDbContext(options, ModuleNames.Trips)
{
    /// <summary>An estimate starts one trip.</summary>
    public const string OneTripForAnEstimate = "ix_trips_estimate_id";

    /// <summary>A driver holds one trip at a time.</summary>
    public const string OneTripForADriver = "ix_trips_driver_id";

    /// <summary>A trip gets each version once, so it has one event for it.</summary>
    public const string OneEventForAVersion = "ix_trip_events_trip_id_row_version";

    private const string Held = "state IN ('Accepted', 'Arrived', 'InProgress', 'AwaitingPayment')";

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<TripEvent> TripEvents => Set<TripEvent>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trip>(ConfigureTrips);
        modelBuilder.Entity<TripEvent>(ConfigureEvents);
        modelBuilder.MapEvents();
        modelBuilder.MapKeptAnswers();
    }

    private static void ConfigureTrips(EntityTypeBuilder<Trip> trips)
    {
        trips.Property(trip => trip.Number).UseIdentityAlwaysColumn();
        trips.HasIndex(trip => trip.Number).IsUnique();
        // Beside the version: a step is saved only while the trip is in the state that the step was allowed in.
        trips.Property(trip => trip.State).IsConcurrencyToken();
        // One currency for all amounts of a trip, as for the versions of a fare rule.
        trips.Property(trip => trip.Currency).HasColumnType("character(3)");
        foreach (var amount in (string[])
            [
                nameof(Trip.EstimatedFare), nameof(Trip.FinalFare), nameof(Trip.FlagFallPart), nameof(Trip.DistancePart), nameof(Trip.TimePart),
                nameof(Trip.MinimumPart), nameof(Trip.RoundingPart), nameof(Trip.ReceivedAmount), nameof(Trip.UncollectedAmount),
            ])
        {
            trips.Property(amount).HasColumnType("numeric(18,2)");
        }

        trips.Property(trip => trip.ServiceTypeArabic).HasMaxLength(ServiceTypeForm.LongestName);
        trips.Property(trip => trip.ServiceTypeEnglish).HasMaxLength(ServiceTypeForm.LongestName);
        trips.Property(trip => trip.VehiclePlate).HasMaxLength(VehicleForm.LongestPlate);
        trips.Property(trip => trip.VehicleTypeArabic).HasMaxLength(VehicleTypeForm.LongestName);
        trips.Property(trip => trip.VehicleTypeEnglish).HasMaxLength(VehicleTypeForm.LongestName);
        trips.Property(trip => trip.VehicleMark).HasMaxLength(VehicleForm.LongestMark);
        ConfigureReason(trips.Property(trip => trip.CancellationReason));

        trips.HasIndex(trip => trip.EstimateId).IsUnique().HasDatabaseName(OneTripForAnEstimate);
        trips.HasIndex(trip => trip.DriverId).IsUnique().HasFilter(Held).HasDatabaseName(OneTripForADriver);
        // For the open trips of a rider, and for the ones of the last hour.
        trips.HasIndex(trip => new { trip.RiderId, trip.RequestedAt });
        // For the question of the catalog whether a trip names a record. Such a trip can be years old.
        trips.HasIndex(trip => trip.ServiceTypeId);
        trips.HasIndex(trip => trip.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        // For the round that looks for a payment that nobody confirms.
        trips.HasIndex(trip => trip.EndedAt).HasFilter("state = 'AwaitingPayment' AND payment_attention_at IS NULL");
    }

    private static void ConfigureEvents(EntityTypeBuilder<TripEvent> events)
    {
        events.HasOne<Trip>().WithMany().HasForeignKey(written => written.TripId).OnDelete(DeleteBehavior.Restrict);
        events.HasIndex(written => new { written.TripId, written.RowVersion }).IsUnique().HasDatabaseName(OneEventForAVersion);
        // A vehicle that was given back with its trip stands here alone.
        events.HasIndex(written => written.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        events.Property(written => written.ReasonText).HasMaxLength(ReasonText.Longest);
        events.Property(written => written.LowerAmountReason).HasMaxLength(ReasonText.Longest);
        ConfigureReason(events.Property(written => written.Reason));
    }

    /// <summary>The code of the lifecycle file, and not the name of the value in the code.</summary>
    private static void ConfigureReason(PropertyBuilder<CancellationReason?> reason) => reason
        .HasConversion(value => CancellationReasons.CodeOf(value!.Value), code => CancellationReasons.Parse(code))
        .HasColumnName("reason_code");
}
