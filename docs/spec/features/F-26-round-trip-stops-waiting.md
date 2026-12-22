# F-26 — Round trip, multiple stops, paid waiting

| Field | Value |
| --- | --- |
| ID | F-26 |
| Arabic name | الذهاب والعودة، والتوقفات المتعددة، والانتظار المدفوع |
| Release | 3 |
| Surfaces | R, D |
| Modules | Trips, Catalog |
| Plans | 61, 62, 63 |
| Parity basis | Row 26 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-26.1 Round trip: the driver takes the rider to a turning point, waits, and brings the rider back to the pickup point in one trip.
- F-26.2 Multiple stops: the trip visits stops in a fixed order before the destination.
- F-26.3 Paid waiting: waiting at a stop or at the turning point is free for a short time and is charged after that.

## 2. Actors and preconditions

- Rider with a pickup point and a destination. Driver with the trip in `InProgress`.
- The flag of each part is on: `cfg.feature.round_trip`, `cfg.feature.multi_stop`, `cfg.feature.paid_waiting`.

## 3. Main flow

1. The rider adds stops between the pickup point and the destination, or chooses «ذهاب وعودة».
2. The estimate covers all legs. The app shows the price of waiting beside it.
3. The driver sees all points in the offer and on the trip screen.
4. At a stop the driver taps "Arrived at the stop". The waiting time starts, and both apps show it.
5. The driver taps "Continue", and the route leads to the next point.
6. After the last point the driver ends the trip (T-07). The invoice shows the legs and the waiting.

## 4. Alternate and failure flows

- The rider adds or removes a stop during the trip: the app shows a new estimate, the rider confirms, and the driver gets `ntf.stops_changed_driver`.
- The driver passes a stop that the rider no longer needs: the driver taps "Skip the stop", with a confirmation. Nothing is charged for it.
- The rider ends a round trip at the turning point: the driver ends the trip there. Only the actual distance counts.
- The driver forgets to tap "Continue": the waiting ends by itself when the vehicle is more than 200 metres away from the stop.
- The free time ends: the rider gets `ntf.waiting_paid_rider`.

## 5. Business rules

- **BR-1** (F-26.1) [proposed] — A round trip is one trip with one flag-fall, one trip code, one driver and one invoice.
- **BR-2** (F-26.1) [proposed] — The return leg starts when the driver leaves the turning point. `cfg.fare.return_discount_pct` lowers the distance amount of this leg only.
- **BR-3** (F-26.1) [proposed] — A round trip and extra stops can be combined. The turning point is not counted as a stop.
- **BR-4** (F-26.2) [proposed] — A trip has at most `cfg.trip.max_stops` stops, in the order that the rider set. The system does not reorder them.
- **BR-5** (F-26.2) [proposed] — The rider can change stops that were not visited yet, until the trip ends. A visited stop stays.
- **BR-6** (F-26.2) — Stops happen inside `InProgress` and add no state to the trip.
- **BR-7** (F-26.2) — The final fare uses the actual distance over all legs (C-15).
- **BR-8** (F-26.3) [proposed] — Waiting at each stop is free for `cfg.trip.free_wait_min`. Every started minute after that costs the waiting price of the fare rule.
- **BR-9** (F-26.3) [proposed] — Waiting time is not part of the trip duration, so no minute is charged twice.
- **BR-10** (F-26.3) [proposed] — Waiting at the pickup point is never charged. There the no-show rule applies.
- **BR-11** (F-26.3) — The server measures the waiting time. The apps only show it.

## 6. Data

- `TripStop`: trip, order, point, waiting time.
- `FareRule`: the waiting price per minute is a field that BUILD-PLAN does not list. `Trip`: the mark of a round trip.

## 7. Interfaces

- `POST /catalog/estimates` and `POST /trips` with stops and the mark of a round trip
- `PUT /trips/{id}/stops`, `POST /trips/{id}/stops/{stopId}/arrive`, `POST /trips/{id}/stops/{stopId}/depart`
- DriverHub `TripStopsChanged`, RiderHub `TripStatusChanged`

## 8. Permissions

- Rider: `RL-1`, changes the stops. Driver: `RL-2`, marks arrival and departure.
- Staff set the waiting price with `perm.catalog.fare_rule.manage`.

## 9. Settings

- `cfg.feature.round_trip`, `cfg.feature.multi_stop`, `cfg.feature.paid_waiting`
- `cfg.trip.max_stops`, `cfg.trip.free_wait_min`, `cfg.fare.return_discount_pct`

## 10. Acceptance criteria

The amounts are test values in currency units. The test rule has flag-fall 100, 20 per kilometre, 5 per minute and 3 per waiting minute.

- **F-26/AC-1** (F-26.1) — Given legs of 10 km and 10 km with 15 minutes each and no waiting, when the round trip ends, then the fare is 100 + 400 + 150 = 650.
- **F-26/AC-2** (F-26.1) — Given the same trip and a return discount of 50 percent, when it ends, then the fare is 550.
- **F-26/AC-3** (F-26.1) — Given a round trip that the rider ends at the turning point after 10 km and 15 minutes, when the driver ends it there, then the fare is 375.
- **F-26/AC-4** (F-26.2) — Given a trip with 2 stops, when the driver opens the trip screen, then both stops and the destination are listed in the order of the rider.
- **F-26/AC-5** (F-26.2) — Given a trip with 3 stops, when the rider adds a fourth, then it is refused with a message about the limit.
- **F-26/AC-6** (F-26.2) — Given a trip in `InProgress` with one stop that was not visited, when the rider removes it and confirms the new estimate, then the driver is notified and the route leads to the destination.
- **F-26/AC-7** (F-26.2) — Given a stop that was visited, when the rider removes it, then the change is refused.
- **F-26/AC-8** (F-26.3) — Given a stop of 5 minutes, when the trip ends, then the invoice shows 5 minutes of waiting and an amount of 0.
- **F-26/AC-9** (F-26.3) — Given a stop of 12 minutes, when the trip ends, then 7 minutes are charged with 21, and they are not in the trip duration.
- **F-26/AC-10** (F-26.3) — Given the free time of a stop ends, when the next minute starts, then the rider gets `ntf.waiting_paid_rider` once.

## 11. Out of scope

- A change of the order by the system to shorten the route.
- Several riders who share one trip and split the fare.

## 12. Open questions

- `Q-52` decides the price of the return leg, `Q-53` the number of stops, and `Q-54` the free time and the waiting price.
