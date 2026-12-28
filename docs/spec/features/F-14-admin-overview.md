# F-14 — Overview of users, trips and activity

| Field | Value |
| --- | --- |
| ID | F-14 |
| Arabic name | نظرة عامة على المستخدمين والرحلات والنشاط |
| Release | 1 |
| Surfaces | A |
| Modules | Admin, Tracking |
| Plans | 31 |
| Parity basis | Row 14 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The home page of the panel shows the figures of the day, the trips that need attention and a live map of the online drivers.

## 2. Actors and preconditions

- Staff with `perm.admin.dashboard.view`. The live map also needs `perm.tracking.live_map.view`.

## 3. Main flow

1. The staff member signs in and lands on the home page.
2. The page shows the figures of the current day.
3. The live map shows every online driver with their state.
4. The staff member clicks a driver and sees the name, the vehicle, the state and the open trip.
5. The staff member clicks a trip that needs attention and opens its page.

## 4. Alternate and failure flows

- The realtime channel is down: the page says so, shows the time of the last data and keeps trying.
- No online drivers: the map shows the governorate and a short text.
- A staff member without the map permission sees the figures only.

## 5. Business rules

- **BR-1** — The figures are: trips of the day, online drivers, cancellations and collected cash.
- **BR-2** [proposed] — Trips of the day are split into completed, open, cancelled and without a driver.
- **BR-3** [proposed] — The users part shows the number of active riders, new riders of the day, and active and suspended drivers.
- **BR-4** [proposed] — The figures are refreshed every minute while the page is open.
- **BR-5** — The live map gets the locations of all drivers together every `cfg.tracking.admin_broadcast_s`.
- **BR-6** [proposed] — A driver has one of three colours: available, in a trip, signal lost. The colour has a text beside it.
- **BR-7** [proposed] — The attention list holds trips that wait for a manual assignment, no-show reports, trips without a location, late payments and large fare differences. The longest wait is first.
- **BR-8** [proposed] — The day is the current calendar day in Damascus time.
- **BR-9** — The page shows only figures and rows that the staff member's permissions allow.

## 6. Data

- `Trip`: state, times. `Payment`: amount. `Rider` and `Driver`: status.
- The last location of each driver comes from the fast store: `IDriverLocator.ListAsync` gives every driver whose newest location is not older than a given time, with the place, its moment and whether the driver is present. Without the store it says that it cannot know, and the page says so too. PLAN-17 built it.

## 7. Interfaces

- `/admin` (home page)
- AdminHub `DriversSnapshot`, `TripNeedsAttention`, `StaffAlertCreated`

- The event `trips.trip.attention_needed.v1` tells a no-show report, a late payment and a driver without a signal. PLAN-31 makes the list of BR-7 of it, and PLAN-32 the answer of staff.

## 8. Permissions

- `perm.admin.dashboard.view`, `perm.tracking.live_map.view`, `perm.payments.payment.view` for the cash figure, `perm.trips.trip.view` for the trip page.

## 9. Settings

- `cfg.tracking.admin_broadcast_s`

## 10. Acceptance criteria

- **F-14/AC-1** — Given 10 trips completed today and 3 cancelled today, when a supervisor opens the home page, then it shows 10 completed and 3 cancelled trips.
- **F-14/AC-2** — Given an online driver who moves, when the supervisor watches the live map, then the marker changes its place at least every 5 seconds.
- **F-14/AC-3** — Given a driver whose presence ended, when the next data arrives, then the driver is no longer shown as available.
- **F-14/AC-4** — Given a trip in the mode `Manual` that waits for a driver, when the supervisor opens the home page, then the trip is in the attention list with its waiting time.
- **F-14/AC-5** — Given an accountant without the permission for the live map, when they open the home page, then the figures are shown and the map is not loaded.
- **F-14/AC-6** — Given a trip completed at 23:50 Damascus time yesterday, when the page is opened today, then this trip is not in the figures of the day.
- **F-14/AC-7** — Given the panel in Arabic, when the home page opens, then the layout runs from right to left and the map keeps its normal direction.
- **F-14/AC-8** — Given 50 active riders of whom 2 registered today, 10 active drivers and 1 suspended driver, when an administrator opens the home page, then the users part shows 50, 2, 10 and 1.

## 11. Out of scope

- Charts of registrations and service activity, which F-34 adds.
- The notification center, which F-33 adds.
- Reports by period, which C-13 defines.

## 12. Open questions

- None. The figures come from BUILD-PLAN, and the split is a proposed default.
