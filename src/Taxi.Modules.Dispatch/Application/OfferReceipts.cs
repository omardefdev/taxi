using Microsoft.Extensions.Logging;
using Taxi.Modules.Dispatch.Domain;
using Taxi.Shared.Dispatch;

namespace Taxi.Modules.Dispatch.Application;

/// <summary>Notes that the app of a driver has read the card of his offer. Who reads it gets it, whatever becomes of the note.</summary>
internal sealed partial class OfferReceipts(ISearchStore store, TimeProvider clock, ILogger<OfferReceipts> logger)
{
    public async Task NoteAsync(OfferCard card, CancellationToken cancellationToken)
    {
        try
        {
            await store.NoteReceiptAsync(new() { OfferId = card.Offer.Id, ReceivedAt = clock.GetUtcNow() }, cancellationToken);
        }
#pragma warning disable CA1031 // Without the note a push goes out for an offer that the driver sees. That does no harm.
        catch (Exception failure) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
        {
            LogNotNoted(logger, failure.GetType().Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The reading of an offer could not be noted ({Failure})")]
    private static partial void LogNotNoted(ILogger logger, string failure);
}

/// <summary>Answers what a notification asks about the offers of a trip.</summary>
internal sealed class OfferFacts(ISearchStore store, TimeProvider clock) : IOfferFacts
{
    public async Task<int?> FindArrivalSecondsAsync(Guid tripId, Guid driverId, CancellationToken cancellationToken) =>
        await store.FindLastOfferAsync(tripId, driverId, cancellationToken) is { } last
            ? (await store.ReadOfferAsync(last, cancellationToken))?.ArrivalSeconds
            : null;

    public async Task<OfferStanding?> FindStandingAsync(Guid offerId, CancellationToken cancellationToken) =>
        await store.ReadOfferAsync(offerId, cancellationToken) is { } offer
            ? new(offer.TakesAnswer(clock.GetUtcNow()), await store.HasReceiptAsync(offerId, cancellationToken))
            : null;
}
