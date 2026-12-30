namespace Taxi.Modules.Trips.Domain;

/// <summary>
/// The press with which a driver ended a ride. Both moments come from the clock of one phone, so the time between them is
/// right, also when the clock is wrong.
/// </summary>
/// <param name="PressedAt">When the driver confirmed the end.</param>
/// <param name="SentAt">When the app sent it. A phone without a network keeps it until then.</param>
internal sealed record EndPress(DateTimeOffset PressedAt, DateTimeOffset SentAt)
{
    /// <summary>
    /// When the ride was over, by the clock of the server: so long before the arrival of the end as the press was before its
    /// sending. Without a press it is the arrival, and also when the press would be before the start of the ride: nobody
    /// believes such a phone.
    /// </summary>
    public static DateTimeOffset EndOf(EndPress? press, DateTimeOffset startedAt, DateTimeOffset arrivedAt)
    {
        // The ages are compared and no moment is made from them before, because a phone can name any year.
        var age = press is null || press.PressedAt > press.SentAt ? TimeSpan.Zero : press.SentAt - press.PressedAt;
        return age > arrivedAt - startedAt ? arrivedAt : arrivedAt - age;
    }
}
