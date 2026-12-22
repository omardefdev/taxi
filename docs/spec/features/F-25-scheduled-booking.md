# F-25 — Scheduled booking; list of booked trips

| Field | Value |
| --- | --- |
| ID | F-25 |
| Arabic name | الحجز المسبق وقائمة الرحلات المحجوزة |
| Release | 3 |
| Surfaces | R |
| Modules | Trips, Dispatch |
| Plans | 60 |
| Parity basis | Row 25 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-25.1 Booking: the rider requests a trip for a later time. The system starts the search shortly before that time.
- F-25.2 List of booked trips: the rider sees the open bookings and can cancel each of them.

## 2. Actors and preconditions

- Rider, signed in, terms accepted, with a pickup point and a destination.
- `cfg.feature.scheduled_booking` is on.

## 3. Main flow

1. The rider chooses «حجز مسبق» instead of an instant request and picks a day and a time.
2. The app shows the estimate for that time. The rider confirms.
3. The server creates the trip in `Scheduled` and sends `ntf.booking_confirmed_rider`.
4. `cfg.booking.activation_lead_min` before the booked time, the server performs T-02 and T-01.
5. The trip follows the normal path from now on (F-05).

## 4. Alternate and failure flows

- The time is too near or too far: the app shows the allowed period and saves nothing.
- The limit of open bookings is reached: the app asks the rider to cancel one first.
- The rider cancels before the activation: the booking goes to `Cancelled`.
- The search finds nobody: T-04. The rider gets `ntf.trip_no_driver_rider`, and staff get `ntf.booking_attention_staff`.
- The rider was blocked after the booking: T-02 does not happen. The administration cancels the booking.
- The server was down at the activation time: the job activates the booking as soon as the server runs again, if the booked time has not passed by more than the search time. A later booking is activated and ends at once with T-04, without a search. Its rider gets `ntf.trip_no_driver_rider`, and staff get `ntf.booking_attention_staff`.

## 5. Business rules

- **BR-1** (F-25.1) [proposed] — The booked time lies between `cfg.booking.min_lead_min` and `cfg.booking.max_days_ahead` from now.
- **BR-2** (F-25.1) [proposed] — A rider has at most `cfg.booking.max_open` open bookings. Two bookings of one rider lie at least 30 minutes apart.
- **BR-3** (F-25.1) — A scheduled job performs T-02 at `cfg.booking.activation_lead_min` before the booked time.
- **BR-4** (F-25.1) [proposed] — The estimate uses the fare rule that will be in force at the booked time. T-02 calculates it again. The rider is told if it changed.
- **BR-5** (F-25.1) [proposed] — A booking does not promise a driver. The app says this before the confirmation.
- **BR-6** (F-25.1) [proposed] — An open booking does not stop an instant request, and an instant trip does not stop the activation.
- **BR-7** (F-25.2) [proposed] — The rider or the administration can cancel a booking before its activation, without a fee.
- **BR-8** (F-25.2) [proposed] — A booking is not edited. The rider cancels it and books again.
- **BR-9** (F-25.2) — The list shows open bookings only, the nearest first. Finished ones are in the trip history (F-10).
- **BR-10** (F-25.2) [proposed] — An account with an open booking cannot be deleted. The app offers to cancel the booking first.

## 6. Data

- `Trip`: state `Scheduled`, points, service type, estimated fare. The booked time is a field that BUILD-PLAN does not list.
- `TripEvent`: from, to, actor, time.

## 7. Interfaces

- `POST /trips` with a booked time and an idempotency key, `GET /rider/bookings`, `POST /trips/{id}/cancel`
- RiderHub `TripStatusChanged`
- `/admin/trips` with a filter for booked trips

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.trips.trip.view`, `perm.trips.trip.cancel`, `perm.dispatch.trip.assign` after the activation.

## 9. Settings

- `cfg.feature.scheduled_booking`, `cfg.booking.min_lead_min`, `cfg.booking.max_days_ahead`, `cfg.booking.activation_lead_min`, `cfg.booking.max_open`

## 10. Acceptance criteria

- **F-25/AC-1** (F-25.1) — Given a rider at 08:00, when they book a trip for 10:00 on the same day, then a trip in `Scheduled` exists and no driver gets an offer.
- **F-25/AC-2** (F-25.1) — Given a booking for 10:00, when it is 09:45, then the trip goes through `Requested` to `Searching` and the rider gets `ntf.booking_activated_rider`.
- **F-25/AC-3** (F-25.1) — Given it is 08:00, when the rider books for 08:20, then nothing is saved and the app shows the shortest lead time of 30 minutes.
- **F-25/AC-4** (F-25.1) — Given an activated booking without a driver after the total search time, when T-04 happens, then the rider and the staff are notified.
- **F-25/AC-5** (F-25.1) — Given a rider with a booking for the evening, when they request an instant trip at noon, then the instant trip is accepted by the system.
- **F-25/AC-6** (F-25.2) — Given 2 open bookings, when the rider opens the list, then both are shown with day, time, points and estimate, the nearest first.
- **F-25/AC-7** (F-25.2) — Given a booking in `Scheduled`, when the rider cancels it, then it is in `Cancelled`, leaves the list and is never activated.
- **F-25/AC-8** (F-25.2) — Given a rider with 3 open bookings, when they save a fourth, then it is refused with a message about the limit.
- **F-25/AC-9** (F-25.2) — Given the booking of another rider, when a rider cancels it by its identifier, then the answer is `common.not_found`.

## 11. Out of scope

- Repeated bookings, for example every working day.
- A driver who is fixed before the activation.

## 12. Open questions

- `Q-50` decides the lead times and limits. `Q-51` confirms the cancellation out of `Scheduled`, which BUILD-PLAN does not list.
