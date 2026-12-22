# F-10 — Trip history and invoices

| Field | Value |
| --- | --- |
| ID | F-10 |
| Arabic name | سجل الرحلات والفواتير |
| Release | 1 |
| Surfaces | R, D |
| Modules | Trips, Payments |
| Plans | 20, 26, 30 |
| Parity basis | Row 10 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-10.1 Trip history: riders and drivers see their past trips.
- F-10.2 Invoices: a completed trip has an invoice with the parts of the fare.

## 2. Actors and preconditions

- Rider or driver, signed in.

## 3. Main flow

1. The user opens the history. The app shows the newest trips first and loads more while scrolling.
2. The user opens a trip and sees its points, route, times, vehicle and state.
3. For a completed trip the user opens the invoice.

## 4. Alternate and failure flows

- No trips yet: the app shows a short text and, for a rider, a button to request a trip.
- No connection: the app shows the last list that it loaded and says that it is not up to date.
- The route of the trip is not stored any more: the trip opens without the line on the map.

## 5. Business rules

- **BR-1** (F-10.1) — A rider sees only their own trips (`RL-1`). A driver sees only the trips assigned to them (`RL-2`).
- **BR-2** (F-10.1) [proposed] — The list holds trips in `Completed`, `Cancelled` and `NoDriverFound`. A driver does not see a trip in `NoDriverFound`.
- **BR-3** (F-10.1) [proposed] — After the trip a driver sees the rider's first name and no phone number (`RL-8`).
- **BR-4** (F-10.1) [proposed] — A trip that a driver cancelled appears in that driver's history as "cancelled by you", and in the rider's history only with its final result.
- **BR-5** (F-10.1) — Trips are never deleted. A trip stays in the history of an active account without a time limit.
- **BR-6** (F-10.2) — T-08 issues the invoice. Every completed trip has exactly one.
- **BR-7** (F-10.2) [proposed] — An invoice has a number, the trip number, the time, the company name, the driver's first name, the plate, both points, distance, duration, flag-fall, distance amount, time amount, adjustment to the minimum, rounding, total, payment method and received amount.
- **BR-8** (F-10.2) [proposed] — Invoice numbers grow without gaps. A number is given in the transaction of T-08.
- **BR-9** (F-10.2) — An invoice is never edited.
- **BR-10** (F-10.2) [proposed] — The invoice uses the current language of the app. The numbers are the same in both languages.

## 6. Data

- `Trip`: number, state, points, distance, duration, fares, time of each state.
- `Payment`: method, amount. The invoice is a view of the trip and its payment. Its number is a field that BUILD-PLAN does not list.
- `LocationTrack`: the route of an older trip.

## 7. Interfaces

- `GET /trips` with a cursor, `GET /trips/{id}`, `GET /trips/{id}/invoice`

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`, `RL-8`.
- Staff open the same data with `perm.trips.trip.view`.

## 9. Settings

- None. The page size of the apps is a convention.

## 10. Acceptance criteria

- **F-10/AC-1** (F-10.1) — Given a rider with 45 past trips, when they open the history, then the newest 20 are shown, and scrolling loads the rest without a repeated or missing trip.
- **F-10/AC-2** (F-10.1) — Given the identifier of a trip of another rider, when a rider requests it, then the answer is `common.not_found`.
- **F-10/AC-3** (F-10.1) — Given a completed trip, when its driver opens it, then the rider's first name is shown and no phone number is in the answer.
- **F-10/AC-4** (F-10.1) — Given a trip that ended at 22:30 UTC, when the rider opens it, then the time is shown in Damascus time, as 01:30 of the next day.
- **F-10/AC-5** (F-10.2) — Given a completed trip with a final fare of 380 test units, when the rider opens the invoice, then the parts add up to 380 and the payment method is cash.
- **F-10/AC-6** (F-10.2) — Given a cancelled trip, when the rider opens it, then there is no invoice.
- **F-10/AC-7** (F-10.2) — Given 100 trips that are completed at the same time, when their invoices are issued, then the 100 numbers are unique and have no gap.
- **F-10/AC-8** (F-10.2) — Given the app in Arabic, when the rider opens the invoice, then all labels are Arabic, and after a change to English they are English with the same amounts.

## 11. Out of scope

- A PDF or printed invoice.
- Statistics of the driver (F-32) and earnings (F-22).
- The list of booked trips, which F-25 adds.

## 12. Open questions

- `Q-43` gives the company name that the invoice shows.
