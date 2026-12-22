# F-32 — Driver profile, statistics, distance filter

| Field | Value |
| --- | --- |
| ID | F-32 |
| Arabic name | ملف السائق وإحصاءاته وفلتر المسافة |
| Release | 3 |
| Surfaces | D |
| Modules | Identity, Trips, Dispatch |
| Plans | 70 |
| Parity basis | Row 32 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-32.1 Profile: the driver sees their data, permit, vehicle and average rating.
- F-32.2 Statistics: the driver sees figures about their work for a day, a week or a month.
- F-32.3 Distance filter: the driver limits how far away a pickup point may be.

## 2. Actors and preconditions

- Driver, signed in.
- `cfg.feature.distance_filter` is on for the filter.

## 3. Main flow

1. The driver opens the profile and sees their data and the vehicle.
2. The driver opens the statistics and chooses a period.
3. The driver opens the filter, moves the slider to a distance and saves it.
4. From the next search on, offers come only from inside that distance.

## 4. Alternate and failure flows

- A field is wrong: the driver cannot edit it. The app shows the support phone number.
- A period without trips: the figures are zero with a short text.
- The company switches the filter off: the saved value is ignored, and the screen is hidden.
- The permit ends soon: the profile shows the date with a warning (C-03).

## 5. Business rules

- **BR-1** (F-32.1) — The profile shows name, phone number, permit number and expiry, vehicle with plate, model and colour, and average rating.
- **BR-2** (F-32.1) [proposed] — The driver changes only the language. Staff change everything else (C-03).
- **BR-3** (F-32.2) [proposed] — The figures are: completed trips, acceptance rate, own cancellations, driven kilometres with a rider, time online, and average rating of the period.
- **BR-4** (F-32.2) [proposed] — Acceptance rate = accepted offers ÷ (accepted + rejected + expired offers). A withdrawn offer does not count.
- **BR-5** (F-32.2) [proposed] — Money is not in the statistics. The earnings screen shows it (F-22).
- **BR-6** (F-32.2) [proposed] — The figures of the panel and of the app come from the same calculation.
- **BR-7** (F-32.3) — A driver whose distance to the pickup point is above their filter is not a candidate in the modes `Broadcast` and `Sequential`.
- **BR-8** (F-32.3) [proposed] — The filter lies between `cfg.driver.distance_filter_min_km` and `cfg.driver.distance_filter_max_km`. The highest value is the default.
- **BR-9** (F-32.3) [proposed] — The filter compares the road distance and not the straight line.
- **BR-10** (F-32.3) [proposed] — A manual assignment ignores the filter.

## 6. Data

- `Driver`: name, phone, permit, vehicle, average rating. The filter value is a field that BUILD-PLAN does not list.
- `Trip`, `TripOffer`: the source of the figures. The periods online need a new entity.

## 7. Interfaces

- `GET /driver/profile`, `GET /driver/statistics` with a period, `PUT /driver/distance-filter`

## 8. Permissions

- Driver: `RL-2`.
- Staff see the same figures with `perm.identity.driver.view`.

## 9. Settings

- `cfg.feature.distance_filter`, `cfg.driver.distance_filter_min_km`, `cfg.driver.distance_filter_max_km`, `cfg.app.support_phone`

## 10. Acceptance criteria

- **F-32/AC-1** (F-32.1) — Given a driver with a permit and a vehicle, when they open the profile, then permit number, expiry, plate and average rating are shown.
- **F-32/AC-2** (F-32.1) — Given a driver, when they send a change of the permit number to the server, then it is refused and nothing changes.
- **F-32/AC-3** (F-32.1) — Given a permit that ends in 20 days, when the driver opens the profile, then the date has a warning.
- **F-32/AC-4** (F-32.2) — Given 8 accepted, 1 rejected, 1 expired and 3 withdrawn offers in a week, when the driver opens the week, then the acceptance rate is 80 percent.
- **F-32/AC-5** (F-32.2) — Given 5 completed trips today, when the driver opens the day, then the app and the driver page of the panel both show 5.
- **F-32/AC-6** (F-32.2) — Given the identifier of another driver, when a driver requests those statistics, then the answer is `common.not_found`.
- **F-32/AC-7** (F-32.3) — Given a filter of 3 km and a pickup point 4 km away by road, when the trip is offered, then this driver gets no offer.
- **F-32/AC-8** (F-32.3) — Given a filter of 3 km, when a supervisor assigns a trip 5 km away by hand, then the driver gets the offer.
- **F-32/AC-9** (F-32.3) — Given a filter value of 1 km, when the driver saves it, then it is refused with the lowest value of 2 km.

## 11. Out of scope

- A comparison with other drivers or a ranking.
- A filter by destination or by fare.

## 12. Open questions

- `Q-61` decides whether employed drivers may use the filter at all.
