# C-02 — Dispatch mode per service type

| Field | Value |
| --- | --- |
| ID | C-02 |
| Arabic name | أنماط الإسناد لكل نوع خدمة: تعميم، وآلي متتابع، ويدوي |
| Release | 1 |
| Surfaces | D, A |
| Modules | Dispatch, Catalog |
| Plans | 18, 32 |
| Parity basis | Above the matrix. BUILD-PLAN, section on dispatch and live tracking |
| Status | Proposed |

## 1. Summary

Each service type has one of three dispatch modes: `Broadcast`, `Sequential` or `Manual`. The search for a driver works in steps with values that staff can change.

## 2. Actors and preconditions

- System: runs the search. Driver: answers offers (F-06). Staff: choose the mode and the values.
- A trip in `Searching`, and drivers with a fresh presence.

## 3. Main flow

1. The server finds the available drivers within `cfg.dispatch.initial_radius_km` of the pickup point.
2. It leaves out drivers who rejected this trip, let its offer end, have an open offer, or cancelled this trip.
3. It orders the rest by arrival time from the route service, with one request for all.
4. `Sequential`: the first driver gets the offer alone. `Broadcast`: the first `cfg.dispatch.broadcast_size` drivers get it together.
5. After a rejection or the deadline of `cfg.dispatch.offer_timeout_s`, the next ones get it.
6. When the list is empty, the radius grows and the steps start again.
7. The first acceptance wins (T-03).

`Manual`: no automatic offer is sent. Staff choose the driver (F-16).

## 4. Alternate and failure flows

- Nobody accepts within `cfg.dispatch.search_timeout_s`: T-04.
- The list is empty at the largest radius: the server looks again every 5 seconds for newly available drivers until the total time ends.
- The route service is down: the order uses the straight-line distance, and staff see a warning.
- The server restarts during a search: the search continues with the time that is left.
- The mode of a type changes during a search: this search keeps the old mode.

## 5. Business rules

- **BR-1** — The mode is set per service type with `cfg.dispatch.mode`.
- **BR-2** [proposed] — A driver is a candidate only for trips of the service type of their vehicle, and only with a vehicle that is switched on. A driver to whom no road leads from the pickup point is none. Of two with the same arrival time the one with the shorter way is first.
- **BR-3** — Candidates are ordered by arrival time and not by the straight-line distance.
- **BR-4** — In `Sequential` a trip has at most one open offer. In `Broadcast` it has at most `cfg.dispatch.broadcast_size`. [proposed] An offer that ends makes room for the next candidate at once.
- **BR-5** — An acceptance is atomic: a lock, then a conditional change of the trip in the state `Searching`. Two drivers can never win one trip.
- **BR-6** — The radius grows `cfg.dispatch.radius_widenings` times. [proposed] Each time it is multiplied by `cfg.dispatch.radius_factor`: 2, 4 and 8 km. It grows when no offer is open and nobody is left inside it, and never beyond 50 km.
- **BR-7** — The initial values are 2 km, 15 seconds, 5 drivers and 3 minutes. Staff change them in the panel.
- **BR-8** [proposed] — A changed value applies to searches that start after the change.
- **BR-9** [proposed] — In `Manual` the total time is `cfg.dispatch.manual_search_timeout_s`, and staff are alerted at the start with `ntf.trip_needs_attention_staff`.
- **BR-10** [proposed] — Every offer is stored with its order, arrival time and result, so staff can see why a driver got the trip. It is never deleted, and it holds no place and no name.
- **BR-11** [proposed] — A search ends by what its trip says: an acceptance, a cancellation, or the end of its time. When two of them meet, the trip decides.

## 6. Data

- `ServiceType`: the dispatch mode is a field that BUILD-PLAN does not list there. PLAN-14 built it: `Broadcast`, `Sequential` or `Manual`. A trip keeps the mode of its request, and its search takes that one.
- `Search`: trip, mode, start, the values of the settings, how often the radius grew, when it is due next, how it ended. It keeps no place.
- `TripOffer`: trip, search, driver, vehicle, sent at, deadline, rank, arrival time, metres to the pickup point, how the candidates were ordered, radius, the staff member who sent it, result and its moment.
- The newest places of the drivers live in Redis. While it is away, and for a minute after its return, the stored locations say who is near.

## 7. Interfaces

- DriverHub `OfferCreated`, `OfferWithdrawn`. AdminHub `TripNeedsAttention`
- The events `dispatch.offer.sent.v1` and `dispatch.trip.assignment_needed.v1` for the notifications
- `/admin/service-types` for the mode, `/admin/settings/dispatch` for the values, `/admin/trips/{id}` for the list of offers

- PLAN-18 built the search in all three modes: BR-1 to BR-8, BR-10 and BR-11, with AC-1 to AC-5, AC-7 and AC-9. BR-9 and AC-6 have the search and their event since then, and the alert since PLAN-19: `TripNeedsAttention` reaches every open page of who may assign a trip. PLAN-31 and PLAN-32 show it. PLAN-31 brings the page of the values with AC-8, and PLAN-32 the list of the offers and the warning while the route service is away

## 8. Permissions

- `perm.catalog.service_type.manage` for the mode, `perm.dispatch.parameter.manage` for the values, `perm.dispatch.trip.assign` for a manual assignment, `perm.trips.trip.view` for the list of offers.

## 9. Settings

- `cfg.dispatch.mode`, `cfg.dispatch.initial_radius_km`, `cfg.dispatch.offer_timeout_s`, `cfg.dispatch.broadcast_size`, `cfg.dispatch.search_timeout_s`
- `cfg.dispatch.radius_widenings`, `cfg.dispatch.radius_factor`, `cfg.dispatch.manual_search_timeout_s`, `cfg.tracking.presence_ttl_s`

## 10. Acceptance criteria

- **C-02/AC-1** — Given the mode `Sequential` and drivers A and B who are 3 and 5 minutes away, when a trip is requested, then only A gets an offer.
- **C-02/AC-2** — Given the same case, when A does not answer for 15 seconds, then A's offer ends and B gets one.
- **C-02/AC-3** — Given driver A 1 km away in a straight line but 9 minutes by road, and driver B 1.8 km away but 4 minutes by road, when the search starts, then B is first.
- **C-02/AC-4** — Given no driver within 2 km and one driver 3.5 km away, when the search starts, then this driver gets an offer after the first widening.
- **C-02/AC-5** — Given no driver within 8 km, when 180 seconds have passed, then the trip is in `NoDriverFound`.
- **C-02/AC-6** — Given the mode `Manual`, when a trip is requested, then no driver gets an automatic offer and the supervisor is alerted.
- **C-02/AC-7** — Given a supervisor who changes the offer deadline to 20 seconds, when the next trip is requested, then its offers end after 20 seconds.
- **C-02/AC-8** — Given a member of customer service, when they send a change of the dispatch values, then it is refused and the values stay.
- **C-02/AC-9** — Given a search with 100 seconds left, when the server restarts, then the search ends at its original time.

## 11. Out of scope

- The driver's own distance filter, which F-32 adds. Until then this exclusion of BUILD-PLAN has no effect.
- The priority of a favorite driver (F-28).
- Matching many trips and drivers together.

## 12. Open questions

- `Q-27` decides the mode of each service type at launch. `Q-28` confirms how the radius grows. `Q-140` asks whether a free slot goes to the next driver at once, `Q-141` whether the radius grows while an offer is open, and `Q-146` how long an offer is kept.
