using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Primitives;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Api;

/// <summary>
/// The invoice of a completed trip (F-10.2). It is a view of the trip and never changes. It has no word in a language: an
/// app writes the labels and the name of the company. It is no record, because it holds places and a name.
/// </summary>
internal sealed class InvoiceAnswer
{
    /// <summary>The invoice number. The invoices are counted from 1 on without a gap.</summary>
    public required long Number { get; init; }

    public required long TripNumber { get; init; }

    /// <summary>The completion of the trip.</summary>
    public required DateTimeOffset IssuedAt { get; init; }

    /// <summary>Null when the name was not known at the acceptance.</summary>
    public required string? DriverFirstName { get; init; }

    public required string Plate { get; init; }

    public required GeoPoint Pickup { get; init; }

    public required GeoPoint Dropoff { get; init; }

    /// <summary>The metres that counted.</summary>
    public required int DistanceMetres { get; init; }

    /// <summary>The seconds that counted.</summary>
    public required int DurationSeconds { get; init; }

    public required Money FlagFall { get; init; }

    public required Money Distance { get; init; }

    public required Money Time { get; init; }

    /// <summary>What the minimum fare adds, or zero.</summary>
    public required Money Minimum { get; init; }

    /// <summary>What the rounding adds. It can be below zero.</summary>
    public required Money Rounding { get; init; }

    /// <summary>The final fare. The five parts above add up to it.</summary>
    public required Money Total { get; init; }

    public required PaymentMethod PaymentMethod { get; init; }

    /// <summary>What the driver received. An app shows it when it differs from the total.</summary>
    public required Money Received { get; init; }

    public static InvoiceAnswer Of(Trip trip) => new()
    {
        Number = trip.InvoiceNumber!.Value,
        TripNumber = trip.Number,
        IssuedAt = trip.CompletedAt!.Value,
        DriverFirstName = trip.DriverFirstName,
        Plate = trip.VehiclePlate!,
        Pickup = trip.Pickup,
        Dropoff = trip.Dropoff,
        DistanceMetres = trip.FinalMetres!.Value,
        DurationSeconds = trip.FinalSeconds!.Value,
        FlagFall = trip.MoneyOf(trip.FlagFallPart!.Value),
        Distance = trip.MoneyOf(trip.DistancePart!.Value),
        Time = trip.MoneyOf(trip.TimePart!.Value),
        Minimum = trip.MoneyOf(trip.MinimumPart!.Value),
        Rounding = trip.MoneyOf(trip.RoundingPart!.Value),
        Total = trip.MoneyOf(trip.FinalFare!.Value),
        PaymentMethod = trip.PaymentMethod,
        Received = trip.MoneyOf(trip.ReceivedAmount!.Value),
    };
}
