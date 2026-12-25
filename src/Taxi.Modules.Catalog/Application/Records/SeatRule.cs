using Taxi.Shared.Errors;

namespace Taxi.Modules.Catalog.Application.Records;

/// <summary>
/// The capacity of a service type is never above the seats of its vehicles (F-15 BR-10). It can break on
/// three ways: a vehicle is saved, a capacity goes up, or the seats of a vehicle type go down.
/// </summary>
internal static class SeatRule
{
    /// <summary>Refuses a change when a vehicle would have too few seats after it.</summary>
    /// <param name="vehicles">So many would.</param>
    public static void Refuse(int vehicles)
    {
        if (vehicles > 0)
        {
            throw new AppException(CatalogErrors.CapacityAboveSeats) { InTheWay = vehicles };
        }
    }
}
