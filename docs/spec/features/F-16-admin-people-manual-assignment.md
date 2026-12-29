# F-16 — Rider and driver management; manual assignment of a booking

| Field | Value |
| --- | --- |
| ID | F-16 |
| Arabic name | إدارة الزبائن والسائقين، والإسناد اليدوي للحجز |
| Release | 1 |
| Surfaces | A |
| Modules | Admin, Identity, Dispatch |
| Plans | 32, 33, 34 |
| Parity basis | Row 16 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-16.1 Riders: staff search riders, see their trips and block or unblock them.
- F-16.2 Drivers: staff find drivers and open their page. The account itself is in C-03.
- F-16.3 Trips and manual assignment: staff find a trip, choose a driver for it while it is in the search, or cancel it.

## 2. Actors and preconditions

- Staff with the permissions of section 8.
- For the manual assignment: a trip in `Searching` and at least one available driver.

## 3. Main flow

**Manual assignment**

1. The supervisor opens a trip in `Searching` from the trip list or from the attention list.
2. The page shows the available drivers on the live map and in a list by arrival time.
3. The supervisor chooses a driver and sends the offer.
4. The driver gets the offer with the usual countdown and accepts it (T-03).

**Riders and drivers**

1. The staff member searches by name, phone number or, for drivers, plate.
2. The staff member opens the page of the person with their trips and status.
3. The staff member blocks a rider with a reason, if needed.

## 4. Alternate and failure flows

- The chosen driver rejects the offer or lets it end: the trip stays in `Searching`, and the supervisor chooses again.
- The trip ended in the meantime: the page shows the new state and sends no offer.
- The chosen driver got another trip: the offer is refused with `dispatch.driver_not_available`.
- Nobody assigns the trip: T-04 after the total time of the mode.

## 5. Business rules

- **BR-1** (F-16.1) — A rider can be found by name or phone number. The page shows the trip history.
- **BR-2** (F-16.1) — Blocking needs a reason. A blocked rider cannot request a trip.
- **BR-3** (F-16.1) [proposed] — An open trip of a rider who is blocked continues to its end.
- **BR-4** (F-16.2) — A driver can be found by name, phone number or plate. The page shows the status, the vehicle, the permit, the average rating and the activity log.
- **BR-5** (F-16.1) [proposed] — Lists show masked phone numbers (`RL-7`).
- **BR-6** (F-16.3) — In the mode `Manual`, no automatic offer is sent. The staff member chooses the driver from the live map and sends the offer directly.
- **BR-7** (F-16.3) [proposed] — In the other two modes a staff member can also assign a trip while it is in the search. Open offers of the trip are withdrawn first. While the offer of the staff member is open, the search asks nobody else.
- **BR-8** (F-16.3) — The driver answers a manual offer like any other: `cfg.dispatch.offer_timeout_s`, accept or reject.
- **BR-9** (F-16.3) [proposed] — A trip in the mode `Manual` waits for `cfg.dispatch.manual_search_timeout_s` in total.
- **BR-10** (F-16.3) [proposed] — The staff member may choose a driver of another service type only if the vehicle's capacity is not smaller. The fare does not change. The driver has to be available and to have no offer of another trip, and the vehicle has to be switched on. A driver who rejected the trip may be chosen, and one who gave it back may not. A refusal says which condition failed, and withdraws nothing.
- **BR-11** (F-16.3) — The assignment is written to the audit log with the staff member, the trip and the driver.
- **BR-12** (F-16.3) — The trip list can be filtered by state, period, service type, driver and rider. The trip page shows the timeline of its events, its route, its offers, its fare and its payment.
- **BR-13** (F-16.3) — Staff can cancel a trip in `Searching`, `Accepted` or `Arrived` with a reason (T-09). Rider and driver are told with `ntf.trip_cancelled_rider` and `ntf.trip_cancelled_driver`.

## 6. Data

- `Rider`: name, phone, status. `Driver`: status, vehicle. `Trip`: state.
- `TripEvent`: the timeline. `TripOffer`: the staff member who sent it is a field that BUILD-PLAN does not list.

## 7. Interfaces

- `/admin/riders`, `/admin/drivers`, `/admin/trips`, `/admin/trips/{id}/assignment`
- DriverHub `OfferCreated`. AdminHub `TripNeedsAttention`
- PLAN-18 built the part of the server in F-16.3: `IStaffDispatch` offers a trip to a chosen driver, with BR-6 to BR-11 and AC-7 to AC-10. PLAN-32 brings its page, the list of the drivers and the offers of a trip, and PLAN-33 the file of a driver with his vehicle
- PLAN-19 built the notifications of BR-13 and AC-11 at the server, each with the reason in the words of its reader, and the alert for a trip that waits for staff
- PLAN-20 built what the pages show of a trip and a driver: the code with its two acts (C-05), the invoice and the rating of a trip, and the average of a driver. PLAN-32 and PLAN-33 bring the pages

## 8. Permissions

- `perm.identity.rider.view`, `perm.identity.rider.block`, `perm.identity.driver.view`, `perm.identity.contact.view`
- `perm.dispatch.trip.assign`, `perm.trips.trip.view`, `perm.trips.trip.cancel`, `perm.tracking.track.view` for the route

## 9. Settings

- `cfg.dispatch.offer_timeout_s`, `cfg.dispatch.manual_search_timeout_s`, `cfg.admin.page_size`

## 10. Acceptance criteria

- **F-16/AC-1** (F-16.1) — Given 60 riders with one family name, when a staff member searches for it, then the first page has 25 of them with masked phone numbers.
- **F-16/AC-2** (F-16.1) — Given a rider who is blocked with a reason, when they request a trip, then the answer is `identity.account_blocked`.
- **F-16/AC-3** (F-16.1) — Given an accountant without the permission for riders, when they open the rider page by its address, then access is refused.
- **F-16/AC-4** (F-16.2) — Given the plate of a vehicle, when a supervisor searches the drivers for it, then the driver of this vehicle is found.
- **F-16/AC-5** (F-16.2) — Given a driver page, when a supervisor opens it, then the status, the vehicle, the permit expiry and the average rating are shown.
- **F-16/AC-6** (F-16.2) — Given a customer-service member, when they open a driver page, then they see it without the button to suspend the driver.
- **F-16/AC-7** (F-16.3) — Given a trip in the mode `Manual`, when a supervisor sends it to an available driver who accepts within 15 seconds, then the trip is in `Accepted` with this driver.
- **F-16/AC-8** (F-16.3) — Given a manual offer that the driver rejected, when the supervisor looks at the trip, then it is still in `Searching` and another driver can be chosen.
- **F-16/AC-9** (F-16.3) — Given a trip in the mode `Manual` that nobody assigned, when 600 seconds have passed, then the trip is in `NoDriverFound`.
- **F-16/AC-10** (F-16.3) — Given an offer from a broadcast that is open at 5 drivers, when a supervisor assigns the trip by hand, then the 5 offers are withdrawn before the chosen driver gets the new one.
- **F-16/AC-11** (F-16.3) — Given a trip in `Accepted`, when a supervisor cancels it with the reason "Safety", then it is in `Cancelled` and rider and driver are told the reason.
- **F-16/AC-12** (F-16.3) — Given a completed trip, when a supervisor opens its page, then the timeline shows every state with its time and the map shows the driven route.

## 11. Out of scope

- Creating a trip for a caller. BUILD-PLAN does not have it.
- Assignment of trips that are booked for later, which F-25 adds.

## 12. Open questions

- `Q-27` decides which service types use the manual mode. `Q-145` asks whether staff may give a trip to a driver who rejected it.
