namespace Taxi.Modules.Dispatch.Domain;

/// <summary>
/// The app of a driver has read the card of his offer, for the first time (PLAN-19 section 3.7). It stands beside the
/// offer and not in it: the row of an offer keeps its version, so this note never stands in the way of an acceptance.
/// </summary>
internal sealed class OfferReceipt
{
    public required Guid OfferId { get; init; }

    public required DateTimeOffset ReceivedAt { get; init; }
}
