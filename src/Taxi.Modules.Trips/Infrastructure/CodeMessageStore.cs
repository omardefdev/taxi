using Microsoft.EntityFrameworkCore;
using Taxi.Modules.Trips.Application;
using Taxi.Modules.Trips.Domain;
using Taxi.Shared.Trips;

namespace Taxi.Modules.Trips.Infrastructure;

/// <summary>Keeps what became of the SMS of each code, beside the code.</summary>
internal sealed class CodeMessageStore(TripsDbContext context) : ICodeMessageStore
{
    public async Task<TakenCode?> TakeNextAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        // A row that another server takes at this moment is passed over.
        var taken = await context.Database.SqlQuery<Guid>(
            $"""
            UPDATE trips.trip_codes SET sms = 'Sending', sms_at = {now}
            WHERE id = (SELECT id FROM trips.trip_codes WHERE sms = 'Waiting' ORDER BY number LIMIT 1 FOR UPDATE SKIP LOCKED)
            RETURNING id
            """).ToListAsync(cancellationToken);
        return taken is [var id]
            ? await context.TripCodes.Where(code => code.Id == id)
                .Join(
                    context.Trips,
                    code => code.TripId,
                    trip => trip.Id,
                    (code, trip) => new TakenCode
                    {
                        Id = code.Id,
                        TripId = trip.Id,
                        RiderId = trip.RiderId,
                        Counts = code.EndedAt == null && code.MadeAt >= trip.AcceptedAt
                            && (trip.State == TripState.Accepted || trip.State == TripState.Arrived),
                        Sealed = code.Sealed,
                        DriverFirstName = trip.DriverFirstName,
                        Plate = trip.VehiclePlate,
                    })
                .SingleAsync(cancellationToken)
            : null;
    }

    public Task NoteAsync(Guid codeId, TripCodeSms result, DateTimeOffset now, CancellationToken cancellationToken) =>
        context.TripCodes.Where(code => code.Id == codeId && code.Sms == TripCodeSms.Sending)
            .ExecuteUpdateAsync(
                change => change.SetProperty(code => code.Sms, result).SetProperty(code => code.SmsAt, now), cancellationToken);

    public Task ClearAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        // It takes only rows that nobody holds, so it waits for no step, and no step waits long for it.
        context.Database.ExecuteSqlAsync(
            $"""
            UPDATE trips.trip_codes AS code
            SET ended_at = COALESCE(code.ended_at, {now}),
                sms = CASE code.sms WHEN 'Waiting' THEN 'Impossible' ELSE code.sms END,
                sealed = CASE WHEN found.has_ended THEN NULL ELSE code.sealed END
            FROM (
                SELECT kept.id, trip.state IN ('Completed', 'Cancelled', 'NoDriverFound') AS has_ended
                FROM trips.trip_codes AS kept JOIN trips.trips AS trip ON trip.id = kept.trip_id
                WHERE kept.sealed IS NOT NULL
                    AND (trip.state IN ('Completed', 'Cancelled', 'NoDriverFound')
                        OR (kept.ended_at IS NULL AND (trip.state NOT IN ('Accepted', 'Arrived') OR kept.made_at < trip.accepted_at)))
                FOR UPDATE OF kept SKIP LOCKED) AS found
            WHERE code.id = found.id
            """,
            cancellationToken);
}
