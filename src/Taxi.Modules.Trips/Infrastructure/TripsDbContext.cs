using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Taxi.Modules.Trips.Application;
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

    /// <summary>A trip has one code that counts.</summary>
    public const string OneCodeForATrip = "ix_trip_codes_trip_id";

    /// <summary>A party rates a trip once.</summary>
    public const string OneRatingForAParty = "ix_ratings_trip_id_rater_kind";

    private const string SealedCodes = "ix_trip_codes_trip_id_sealed";

    private const string Held = "state IN ('Accepted', 'Arrived', 'InProgress', 'AwaitingPayment')";

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<TripEvent> TripEvents => Set<TripEvent>();

    public DbSet<TripCode> TripCodes => Set<TripCode>();

    public DbSet<Rating> Ratings => Set<Rating>();

    /// <inheritdoc />
    protected override void ConfigureModel(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Trip>(ConfigureTrips);
        modelBuilder.Entity<TripEvent>(ConfigureEvents);
        modelBuilder.Entity<TripCode>(ConfigureCodes);
        modelBuilder.Entity<Rating>(ConfigureRatings);
        modelBuilder.Entity<RatingMark>().ToTable("rating_criteria").HasKey(mark => new { mark.RatingId, mark.Criterion });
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
        // The version before PLAN-20 writes no value here, and its trips get the defaults of the settings.
        trips.Property(trip => trip.CodeLength).HasDefaultValue(TripSettings.CodeLength.Default);
        trips.Property(trip => trip.CodeMostAttempts).HasDefaultValue(TripSettings.CodeMostAttempts.Default);
        trips.Property(trip => trip.RatingWindowHours).HasDefaultValue(TripSettings.RatingWindowHours.Default);

        trips.HasIndex(trip => trip.EstimateId).IsUnique().HasDatabaseName(OneTripForAnEstimate);
        trips.HasIndex(trip => trip.DriverId).IsUnique().HasFilter(Held).HasDatabaseName(OneTripForADriver);
        // For the open trips of a rider, and for the ones of the last hour.
        trips.HasIndex(trip => new { trip.RiderId, trip.RequestedAt });
        // For the question of the catalog whether a trip names a record. Such a trip can be years old.
        trips.HasIndex(trip => trip.ServiceTypeId);
        trips.HasIndex(trip => trip.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        // For the history of a rider and of a driver, whose trips grow for years. The second source of a driver are the
        // events of the trips that he gave back.
        trips.HasIndex(trip => new { trip.RiderId, trip.Id }).HasFilter("state IN ('Completed', 'Cancelled', 'NoDriverFound')");
        trips.HasIndex(trip => new { trip.DriverId, trip.Id }).HasFilter("state IN ('Completed', 'Cancelled')");
        // The database gives the number with the step to Completed (migration EndedTripsStay), so nobody writes it here.
        trips.Property(trip => trip.InvoiceNumber).ValueGeneratedOnUpdate();
        trips.HasIndex(trip => trip.InvoiceNumber).IsUnique();
        trips.ToTable(table => table.HasCheckConstraint("ck_trips_invoice_number", "invoice_number IS NULL OR state = 'Completed'"));
        // The version before PLAN-21 reads this column and knows one text in it. The method stands in a column of its own.
        trips.Property(trip => trip.MethodForBefore).HasColumnName("distance_method");
        // For the round that looks for a payment that nobody confirms.
        trips.HasIndex(trip => trip.EndedAt).HasFilter("state = 'AwaitingPayment' AND payment_attention_at IS NULL");
    }

    private static void ConfigureEvents(EntityTypeBuilder<TripEvent> events)
    {
        events.HasOne<Trip>().WithMany().HasForeignKey(written => written.TripId).OnDelete(DeleteBehavior.Restrict);
        events.HasIndex(written => new { written.TripId, written.RowVersion }).IsUnique().HasDatabaseName(OneEventForAVersion);
        // A vehicle that was given back with its trip stands here alone.
        events.HasIndex(written => written.VehicleId).HasFilter("vehicle_id IS NOT NULL");
        events.HasIndex(written => new { written.DriverId, written.TripId }).HasFilter("step = 'GiveBack'");
        events.Property(written => written.ReasonText).HasMaxLength(ReasonText.Longest);
        events.Property(written => written.LowerAmountReason).HasMaxLength(ReasonText.Longest);
        ConfigureReason(events.Property(written => written.Reason));
    }

    private static void ConfigureRatings(EntityTypeBuilder<Rating> ratings)
    {
        ratings.HasOne<Trip>().WithMany().HasForeignKey(rating => rating.TripId).OnDelete(DeleteBehavior.Restrict);
        ratings.HasMany(rating => rating.Marks).WithOne().HasForeignKey(mark => mark.RatingId).OnDelete(DeleteBehavior.Restrict);
        ratings.HasIndex(rating => new { rating.TripId, rating.RaterKind }).IsUnique().HasDatabaseName(OneRatingForAParty);
        // For the average of a driver, which reads nothing but this index.
        ratings.HasIndex(rating => rating.DriverId).IncludeProperties(rating => rating.Stars).HasFilter("rater_kind = 'Rider'");
        ratings.Property(rating => rating.Stars).HasColumnType("smallint");
        ratings.Property(rating => rating.Comment).HasMaxLength(Rating.LongestComment);
        ratings.ToTable(table => table.HasCheckConstraint("ck_ratings_stars", $"stars BETWEEN {Rating.FewestStars} AND {Rating.MostStars}"));
    }

    private static void ConfigureCodes(EntityTypeBuilder<TripCode> codes)
    {
        codes.HasOne<Trip>().WithMany().HasForeignKey(code => code.TripId).OnDelete(DeleteBehavior.Restrict);
        codes.HasIndex(code => code.TripId, OneCodeForATrip).IsUnique().HasFilter("ended_at IS NULL").HasDatabaseName(OneCodeForATrip);
        // For the end of a trip, which takes the digits of all its codes away.
        codes.HasIndex(code => code.TripId, SealedCodes).HasFilter("sealed IS NOT NULL").HasDatabaseName(SealedCodes);
        codes.Property(code => code.Number).UseIdentityAlwaysColumn();
        // For the choice of a code that no open trip has: every code with its digits, and the ones after a number.
        codes.HasIndex(code => code.Number).IncludeProperties(code => code.Id).HasFilter("sealed IS NOT NULL");
        // For the round that sends the codes. It is empty nearly always.
        codes.HasIndex(code => code.Sms).HasFilter("sms = 'Waiting'");
    }

    /// <summary>The code of the lifecycle file, and not the name of the value in the code.</summary>
    private static void ConfigureReason(PropertyBuilder<CancellationReason?> reason) => reason
        .HasConversion(value => CancellationReasons.CodeOf(value!.Value), code => CancellationReasons.Parse(code))
        .HasColumnName("reason_code");
}
