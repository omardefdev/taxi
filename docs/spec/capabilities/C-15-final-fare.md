# C-15 — Final fare from the actual distance and time

| Field | Value |
| --- | --- |
| ID | C-15 |
| Arabic name | الأجرة النهائية بالمسافة والزمن الفعليَّين |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Catalog, Tracking, Trips |
| Plans | 15, 21 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the trip lifecycle and on dispatch and tracking |
| Status | Proposed |

## 1. Summary

At the end of the trip the system measures the real route on the roads and the real duration, and calculates the final fare with the fare rule of the request.

## 2. Actors and preconditions

- System. The driver ends the trip (T-07).
- The trip has a fixed fare rule version (T-01) and location points between T-06 and T-07.

## 3. Main flow

1. The driver ends the trip. The app sends all waiting points with the request.
2. The server takes the valid points between T-06 and T-07.
3. The route service matches the trace to the roads and returns the distance and its confidence.
4. The duration is the time between T-06 and T-07.
5. The server calculates the fare with the rule version of the trip and stores it with its parts.
6. Both apps show the final fare.

## 4. Alternate and failure flows

- The confidence is below `cfg.fare.match_confidence_min_pct`: the distance is the sum of the distances between the cleaned points.
- The route service is down: the same fallback is used at once, so that the rider does not wait.
- The trace has a gap: the gap is filled with the road distance between its two ends.
- No usable points at all: the planned distance of the estimate is used, and staff get `ntf.trip_needs_attention_staff`.
- The driver ends the trip without a connection: the time of the press counts as the end. The fare appears when the connection returns.
- The final fare differs from the estimate by more than `cfg.fare.difference_alert_pct`: staff get `ntf.trip_needs_attention_staff`. The rider still sees the final fare.

## 5. Business rules

- **BR-1** — The final fare uses the formula and the rounding of the estimate: F-04/BR-1, F-04/BR-2 and F-04/BR-3. PLAN-15 built them once, behind `IFares`, and PLAN-21 asks there with the version of the trip. Nothing calculates a fare a second time.
- **BR-2** — Distance comes from the matched trace. With weak confidence it comes from the cleaned points.
- **BR-3** [proposed] — The confidence limit is `cfg.fare.match_confidence_min_pct`.
- **BR-4** — The fare rule version is the one that T-01 fixed, even if a new version is in force.
- **BR-5** [proposed] — The rider pays the final fare, also when it is higher or lower than the estimate. The payment screen shows both.
- **BR-6** [proposed] — A difference above `cfg.fare.difference_alert_pct` in either direction is shown to staff with its reason, for example a longer route.
- **BR-7** — The final fare is calculated once. It never changes after T-07.
- **BR-8** [proposed] — The trip stores the method: matched, cleaned points or planned distance.
- **BR-9** [proposed] — A mock or refused point is never part of the distance.

## 6. Data

- `Trip`: actual distance and duration, final fare. The method and the parts of the fare are fields that BUILD-PLAN does not list. The five parts are those of F-04/BR-3.
- `LocationPing`, `FareRule`.

## 7. Interfaces

- `POST /trips/{id}/end`, `GET /trips/{id}`
- `/admin/trips/{id}` shows route, method, parts and difference

PLAN-16 built the first two paths. Until PLAN-21 the distance is the planned one of the estimate, with the method `Planned`, and the duration is the whole seconds from the start to the end. The fare comes from `IFares` with the version of the trip, which serves AC-4, and no route service is asked, which serves AC-3. No path and no interface changes a final fare, and since PLAN-20 the database refuses every change of a trip that has ended (AC-7). PLAN-21 adds the measured distance and its methods, the time of the press, and the alert for a large difference.

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`.
- Staff: `perm.trips.trip.view`, `perm.tracking.track.view`.

## 9. Settings

- `cfg.fare.match_confidence_min_pct`, `cfg.fare.difference_alert_pct`

## 10. Acceptance criteria

The amounts are test values in currency units. The test rule has flag-fall 100, 20 per kilometre, 5 per minute, minimum 150 and rounding unit 10.

- **C-15/AC-1** — Given an estimate of 380 and an actual trip of 12 km and 20 minutes, when the driver ends it, then the final fare is 440.
- **C-15/AC-2** — Given a trace with a confidence of 40 percent, a matched distance of 9 km and 8 km between the cleaned points, when the fare is calculated, then it uses 8 km and the trip stores the method "cleaned points".
- **C-15/AC-3** — Given the route service is stopped, when the driver ends the trip, then a final fare is shown within 5 seconds.
- **C-15/AC-4** — Given a new rule version that came into force during the trip, when the trip ends, then the fare uses the version of the request.
- **C-15/AC-5** — Given an estimate of 380 and a final fare of 500, when the trip ends, then the rider sees both amounts and staff are alerted.
- **C-15/AC-6** — Given a trace of 10 km with one false point that is 30 km away, when the distance is calculated, then it stays 10 km, give or take 2 percent.
- **C-15/AC-7** — Given a completed trip, when a staff member tries to change its final fare by a request, then it is refused.
- **C-15/AC-8** — Given a trip that ended while the phone had no connection for 4 minutes, when the connection returns, then the duration ends at the time of the press.

## 11. Out of scope

- Prices for traffic. BUILD-PLAN replaces them with calibrated speeds.
- Stops, return legs and waiting, which F-26 adds.
- Tips, discounts and preferences, which later features add as their own lines.

## 12. Open questions

- `Q-42` decides whether the rider always pays the final fare. `Q-59` confirms the confidence limit.
