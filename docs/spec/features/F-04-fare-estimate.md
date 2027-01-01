# F-04 — Fare estimate by distance and time

| Field | Value |
| --- | --- |
| ID | F-04 |
| Arabic name | تقدير الأجرة بالمسافة والزمن |
| Release | 1 |
| Surfaces | R |
| Modules | Catalog |
| Plans | 15, 24 |
| Parity basis | Row 4 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

Before the request, the rider sees the estimated fare of each service type. It is calculated from the planned route and the fare rule in force.

## 2. Actors and preconditions

- Rider: signed in, with a pickup point and a destination.
- The route service is available, and a fare rule is in force for the service type.

## 3. Main flow

1. The app sends the pickup point and the destination.
2. The server gets the distance and duration of the planned route.
3. The server picks the fare rule of each service type and calculates the estimate.
4. The app shows the estimate, the distance and the duration, and says that the final fare follows the actual trip.

## 4. Alternate and failure flows

- No route between the points: the answer is `catalog.route_not_found`, and the app asks the rider to move a point.
- Route service down: the answer is `common.temporarily_unavailable`. The app offers to try again, and no trip can be requested without an estimate.
- The estimate is older than its validity: the app asks for a new one before the request.

## 5. Business rules

- **BR-1** — Fare = flag-fall + distance in km × price per kilometre + duration in minutes × price per minute. [proposed] Every step is a decimal, and nothing is rounded before the end of BR-3.
- **BR-2** — A fare below the minimum fare becomes the minimum fare.
- **BR-3** [proposed] — The minimum is applied first and the rounding last. The fare is rounded to the nearest multiple of the rule's rounding unit, and a half is rounded up. A fare has five parts that add up to it: flag-fall, distance, time, what the minimum adds, and the rounding, which can be below zero.
- **BR-4** [proposed] — The rule of the zone that contains the pickup point applies. Without one, the rule of the service type that has no zone applies.
- **BR-5** — The rule version is the newest one whose effective date has been reached.
- **BR-6** — The planned route and its duration come from the company's own route service. Live traffic is not part of the estimate.
- **BR-7** [proposed] — An estimate is valid for `cfg.fare.estimate_ttl_min`. All estimates of one answer end together. T-01 fixes it on the trip together with the rule version.
- **BR-8** — Amounts are decimals with the code of `cfg.fare.currency`.
- **BR-9** [proposed] — The app labels the amount as an estimate in both languages and never as a price.
- **BR-10** [proposed] — The destination lies at least 50 metres from the pickup point, as the crow flies. A rider may ask 30 times in 5 minutes.
- **BR-11** [proposed] — An estimate is known for 60 minutes after its end, so that the answer says that it ended. Then the server deletes it with both places.

## 6. Data

- `FareRule`: service type, zone, flag-fall, price per kilometre, price per minute, minimum, rounding, effective date, approval reference.
- `Trip`: estimated fare. The rule version on the trip is a field that BUILD-PLAN does not list.
- An estimate has its rider, both places, the route, and for each service type the version and the fare. PLAN-15 built its tables in the module Catalog.

## 7. Interfaces

- `POST /catalog/estimates` returns one estimate per available service type, with an identifier, and one expiry for all of them.
- For the other modules: `IFares` calculates a fare with its parts for a version that was published, also after its end. `IEstimates` gives one estimate to the rider who asked for it.
- PLAN-15 built the calculation, the path and both interfaces. Since PLAN-21 the final fare uses the same calculation with the measured distance (C-15). PLAN-16 takes the estimate over at the request of a trip, which completed AC-5 and AC-8: the trip copies the places, the route, the fare and the version, and an estimate starts one trip. PLAN-24 shows it in the rider app, which completes AC-6 and AC-7, and AC-5 on the screen.
- **In the rider app:** the home asks as soon as both trip points are there, and again when one of them or the language changes. The estimate ends on the screen at its moment in the time of the server, whatever the clock of the phone says. The app then asks for nothing: a press brings a new estimate, and only a second one requests the trip. A request that the server refused because its estimate had ended or was used brings a new one too, and requests nothing.

## 8. Permissions

- Every signed-in rider can ask for an estimate.

## 9. Settings

- `cfg.fare.currency`, `cfg.fare.rounding_unit`, `cfg.fare.estimate_ttl_min`

## 10. Acceptance criteria

The amounts are test values in currency units. The test rule has flag-fall 100, 20 per kilometre, 5 per minute, minimum 150 and rounding unit 10.

- **F-04/AC-1** — Given the test rule and a route of 10 km and 16 minutes, when the rider asks for an estimate, then it is 380.
- **F-04/AC-2** — Given the test rule and a route of 1 km and 2 minutes, when the rider asks for an estimate, then it is the minimum of 150.
- **F-04/AC-3** — Given the test rule and a route of 10.3 km and 15 minutes, when the rider asks for an estimate, then the sum of 381 is rounded to 380.
- **F-04/AC-4** — Given version 1 in force and version 2 with an effective date of tomorrow, when an estimate is made today, then it uses version 1.
- **F-04/AC-5** — Given an estimate that was made 11 minutes ago, when the rider requests a trip with it, then the request is refused with `catalog.estimate_expired`.
- **F-04/AC-6** — Given the route service is stopped, when the rider asks for an estimate, then the answer is `common.temporarily_unavailable` and the request button stays disabled.
- **F-04/AC-7** — Given the app is in Arabic, when the estimate is shown, then its label is «السعر التقديري».
- **F-04/AC-8** — Given an estimate that was made for one rider, when another rider requests a trip with it, then the answer is `common.not_found`.

## 11. Out of scope

- The final fare, which C-15 defines.
- Prices by time of day. BUILD-PLAN has no field for them.
- Coupons, which F-20 adds, and stops or round trips, which F-26 adds.

## 12. Open questions

- `Q-05` decides the currency code and the rounding unit. `Q-06` decides whether prices differ by zone or time of day. `Q-116` asks whether one estimate may start more than one trip, and `Q-117` how long an estimate is kept and how many a rider may ask for.
