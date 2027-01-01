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

- **BR-1** — The final fare uses the formula and the rounding of the estimate: F-04/BR-1, F-04/BR-2 and F-04/BR-3. PLAN-15 built them once, behind `IFares`, and the end of a ride asks there with the version of the trip. Nothing calculates a fare a second time.
- **BR-2** — Distance comes from the matched trace. With weak confidence it comes from the cleaned points.
- **BR-3** [proposed] — The confidence limit is `cfg.fare.match_confidence_min_pct`.
- **BR-4** — The fare rule version is the one that T-01 fixed, even if a new version is in force.
- **BR-5** [proposed] — The rider pays the final fare, also when it is higher or lower than the estimate. The payment screen shows both.
- **BR-6** [proposed] — A difference above `cfg.fare.difference_alert_pct` in either direction is shown to staff with its reason, for example a longer route.
- **BR-7** — The final fare is calculated once. It never changes after T-07.
- **BR-8** [proposed] — The trip stores the method: matched, cleaned points or planned distance.
- **BR-9** [proposed] — A mock or refused point is never part of the distance.
- **BR-10** [proposed] — A ride ends as long before the arrival of its end as the press was before its sending. Both moments come from the phone, so its clock does not have to be right. Without them, for staff, and when the press would be before the start of the ride, it ends with the arrival. The minutes of a late payment count from the arrival.
- **BR-11** [proposed] — The trace has the accepted points of the driver whose moment is after the start and not after the end. The cleaning leaves out what no vehicle reaches with the speed of `cfg.tracking.max_speed_kmh`, and what is not farther from the last kept point than 20 metres or than the accuracy of that point.
- **BR-12** [proposed] — The confidence is the lowest one of all pieces of the match, and nothing else judges a match. A confidence that equals the limit is enough.
- **BR-13** [proposed] — A gap is a time of more than 60 seconds between two neighbours of the trace. What the match left out between two pieces is bridged in the same way. The five longest get the way on the roads, and the straight line counts for the others and without the service. Nothing is added before the first and after the last point.
- **BR-14** [proposed] — All questions of one end to the route service have 3 seconds together. What is not there then is replaced as section 4 says, and an end never fails for it.

## 6. Data

- `Trip`: actual distance and duration, final fare. The method and the parts of the fare are fields that BUILD-PLAN does not list. The five parts are those of F-04/BR-3.
- `Trip` keeps what the measurement saw, for staff and for the field trial: the matched metres, the metres between the cleaned points, the confidence, the number of the points before and after the cleaning, the bridged gaps, and the arrival of the end. No answer for an app has them.
- `LocationPing`, `FareRule`.

## 7. Interfaces

- `POST /trips/{id}/end`, `GET /trips/{id}`
- `/admin/trips/{id}` shows route, method, parts and difference

PLAN-16 built the first two paths, and PLAN-21 the measured distance. How it works:

- `POST /trips/{id}/end` takes `pressedAt` and `sentAt`, or no body. The answer has the final fare with its metres and its method: `Matched`, `CleanedPoints` or `Planned`.
- The module Trips asks the module Tracking for the distance, between the start of the ride and its end. Only Tracking reads the points, and only Catalog asks the route service. No transaction is open meanwhile.
- The duration is the whole seconds from the start to the end. The fare comes from `IFares` with the version of the trip.
- `trips.trip.attention_needed.v1` tells `FareDifference` and `NoUsablePoints`, together with the end. Staff hear them as `TripNeedsAttention`.
- `IStaffTrips` gives the trace, the method, both distances, the confidence and both fares of a ride that has ended, for `perm.tracking.track.view`. PLAN-32 makes the page of it.
- No path and no interface changes a final fare, and since PLAN-20 the database refuses every change of a trip that has ended.

This completes AC-1, AC-2, AC-4, AC-6 and AC-7, and the part of the server in AC-3, AC-5 and AC-8. **In the rider app PLAN-25 shows both amounts in `AwaitingPayment`,** the final fare with its parts and the estimated fare below it (BR-5), which completes AC-5. Its parts carry the metres and the duration that the fare counts. PLAN-26 shows them in the invoice, PLAN-29 lets the driver app send its queue and then the end with the moment of its press, also after a time without a connection, and PLAN-32 shows the route, the method and the difference to staff. No vehicle drove for any of it: every trace of a test is made up. PLAN-44 looks at the confidence, the cleaning and the gap on real roads.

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

- `Q-42` decides whether the rider always pays the final fare. `Q-59` confirms the confidence limit. `Q-162` asks what staff do after a wrong measurement, `Q-163` how old a press may be, `Q-165` whether an app shows the driven way, and `Q-166` whether staff hear of a trace without its beginning or its end.
