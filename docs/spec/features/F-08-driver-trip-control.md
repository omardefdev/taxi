# F-08 — Driver map and navigation, trip control and cancellation, sound alerts

| Field | Value |
| --- | --- |
| ID | F-08 |
| Arabic name | الخريطة والملاحة، وإدارة الرحلة والإلغاء، والتنبيهات الصوتية |
| Release | 1 |
| Surfaces | D |
| Modules | Trips, Catalog, Messaging |
| Plans | 12, 16, 28, 29 |
| Parity basis | Row 8 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-08.1 Map and navigation: the driver sees the route to the rider and then to the destination, with distance, time and the next turn.
- F-08.2 Trip control and cancellation: the driver moves the trip from arrival to payment, or cancels it with a reason.
- F-08.3 Sound alerts: the driver hears an offer, a cancellation and an important change without looking at the phone.

## 2. Actors and preconditions

- Driver with a trip in `Accepted`, `Arrived` or `InProgress`.
- The map package and the route service are available.

## 3. Main flow

1. After T-03 the map shows the route to the pickup point.
2. Near the pickup point the driver taps «وصلت» (T-05).
3. The driver types the trip code of the rider, and the trip starts (T-06). See C-05.
4. The map shows the route to the destination.
5. The driver ends the trip and confirms the question (T-07). The app goes to the payment screen (F-09).

## 4. Alternate and failure flows

- The driver is too far from the pickup point: «وصلت» is refused with `trips.not_at_pickup`, and the app shows the distance.
- The driver leaves the route: the app asks for a new route.
- The route service is down: the map shows both points without a route, and the trip buttons keep working.
- The rider does not come: after `cfg.trip.no_show_wait_min` the driver reports it, and staff close the trip (see [05-trip-lifecycle.md](../05-trip-lifecycle.md)).
- The rider or staff cancel: the driver gets `ntf.trip_cancelled_driver`. The app plays a sound, shows the reason and returns to the home screen.
- The driver cancels: the trip goes back to the search (T-09), and the driver does not get it again.
- The network is lost when a button is pressed: the app shows that the action is not confirmed yet and repeats it.

## 5. Business rules

- **BR-1** (F-08.1) — The route is a line on the company's own map. [proposed] The app also shows the remaining distance, the remaining time and the next turn as text.
- **BR-2** (F-08.1) [proposed] — A new route is requested when the driver is more than 100 metres from the line, at most once every 10 seconds.
- **BR-3** (F-08.1) — The map shows the text "© OpenMapTiles © OpenStreetMap contributors".
- **BR-4** (F-08.2) — The buttons follow the state. Only the next allowed action is offered: arrive, confirm the code, end.
- **BR-5** (F-08.2) — «وصلت» works within `cfg.trip.arrival_radius_m` of the pickup point. [proposed] The newest place of the driver decides, measured as a straight line. It is at most 60 seconds old and no mock location. Without such a place «وصلت» is refused, and the answer names no distance.
- **BR-6** (F-08.2) — The driver may cancel in `Accepted` and `Arrived` only, with one of the listed reasons.
- **BR-7** (F-08.2) — A cancellation by the driver returns the trip to `Searching`. [proposed] It costs the rider nothing: `cfg.trip.cancel_fee` is 0. The driver is free at once, may not read the trip any more, and never gets it again.
- **BR-8** (F-08.2) [proposed] — The app offers a button that calls `cfg.app.support_phone` during a trip.
- **BR-9** (F-08.3) — An offer plays a sound. [proposed] It repeats until the driver answers or the offer ends.
- **BR-10** (F-08.3) [proposed] — A cancellation and a returned connection play one short sound each. The two sounds differ from the sound of an offer.
- **BR-11** (F-08.3) [proposed] — The offer sound uses the alarm volume of the phone, so silent mode does not hide it. If the phone forbids this, the app warns the driver when they go online.
- **BR-12** (F-08.2) [proposed] — A trip keeps the radius and the wait of its request, so a change of a setting never moves a trip that is open.
- **BR-13** (F-08.2) [proposed] — The report that the rider did not come is noted once. A second one answers like the first and tells nobody again.

## 6. Data

- `Trip`: state, pickup, destination, time of each state.
- `TripEvent`: from, to, actor, time. The reason of a cancellation is a field that BUILD-PLAN does not list. [proposed] The step, the row version, the driver, the vehicle and the text of a reason are others. A row is never changed and never deleted, and it holds no place.

## 7. Interfaces

- `POST /trips/{id}/arrive`, `POST /trips/{id}/start`, `POST /trips/{id}/end`, `POST /trips/{id}/cancel`, `POST /trips/{id}/no-show`
- `GET /maps/route`
- DriverHub `TripStatusChanged`
- PLAN-16 built the five paths and the event. This completes AC-7 and AC-8, and the part of the server in AC-4, AC-5 and AC-6. PLAN-18 built the search that passes this driver by. PLAN-19 built the notifications of AC-4 and AC-6 at the server, and the push of AC-10 without its sound. PLAN-28 brings the sound, and PLAN-29 builds the screens. PLAN-20 built the code with which step 3 starts the trip, its attempts and its lock (C-05). Since PLAN-21 the end of a ride takes the moment of the press, and measures the way (C-15). PLAN-29 sends it.

## 8. Permissions

- Driver: `RL-2`. Only the assigned driver changes the trip.

## 9. Settings

- `cfg.trip.arrival_radius_m`, `cfg.trip.no_show_wait_min`, `cfg.trip.cancel_fee`, `cfg.app.support_phone`

## 10. Acceptance criteria

- **F-08/AC-1** (F-08.1) — Given a trip in `Accepted`, when the driver opens the trip screen, then the map shows the route from the driver to the pickup point with distance and time.
- **F-08/AC-2** (F-08.1) — Given a driver 150 metres away from the route line, when the next location arrives, then a new route from the current location is shown.
- **F-08/AC-3** (F-08.1) — Given the route service is stopped, when the driver opens the trip screen, then both points are on the map and the arrival button works.
- **F-08/AC-4** (F-08.2) — Given a driver 100 metres from the pickup point, when they tap «وصلت», then the trip is in `Arrived` and the rider gets `ntf.driver_arrived_rider`.
- **F-08/AC-5** (F-08.2) — Given a driver 400 metres from the pickup point, when they tap «وصلت», then the trip stays in `Accepted` and the app shows the distance.
- **F-08/AC-6** (F-08.2) — Given a trip in `Accepted`, when the driver cancels with the reason "Vehicle problem", then the trip is in `Searching`, the rider gets `ntf.trip_searching_again_rider`, and this driver gets no new offer for it.
- **F-08/AC-7** (F-08.2) — Given a trip in `InProgress`, when the driver sends a cancellation, then the answer is `trips.invalid_transition`.
- **F-08/AC-8** (F-08.2) — Given a driver who is not assigned to the trip, when they send the end of the trip, then the answer is `common.not_found`.
- **F-08/AC-9** (F-08.3) — Given an online driver with the phone locked, when an offer arrives, then the offer sound repeats until 15 seconds have passed or the driver answers.
- **F-08/AC-10** (F-08.3) — Given a trip in `Accepted` with the app in the background, when the rider cancels, then a sound plays and a notification shows the cancellation.
- **F-08/AC-11** (F-08.3) — Given a phone in silent mode that allows the alarm volume, when an offer arrives, then the sound is heard.
- **F-08/AC-12** (F-08.3) — Given a phone in silent mode that forbids the alarm volume, when the driver goes online, then the app warns that offers will be silent.

## 11. Out of scope

- Spoken directions.
- Handing the route to another navigation app.
- Stops on the way, which F-26 adds.

## 12. Open questions

- `Q-64` decides whether text directions are enough. `Q-03` and `Q-04` confirm the reasons and the no-show rule. `Q-43` gives the support phone number. `Q-128` asks how old the place of BR-5 may be, and `Q-132` whether something limits a driver who gives trips back often.
