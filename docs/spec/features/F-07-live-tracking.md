# F-07 — Live tracking; phone call between rider and driver

| Field | Value |
| --- | --- |
| ID | F-07 |
| Arabic name | التتبع الحي، والاتصال الهاتفي بين الطرفين |
| Release | 1 |
| Surfaces | R, D |
| Modules | Tracking, Trips |
| Plans | 08, 09, 17, 25, 29 |
| Parity basis | Row 7 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-07.1 Live tracking: the rider follows the driver on the map from the acceptance to the end of the trip.
- F-07.2 Phone call: rider and driver call each other with one tap while the trip is open.

## 2. Actors and preconditions

- Rider and driver of a trip in `Accepted`, `Arrived` or `InProgress`. The phone call is possible in `AwaitingPayment` too (`RL-3`).
- The driver app runs its location service in the foreground or the background.

## 3. Main flow

1. The driver accepts. From now on the driver app records a location every `cfg.tracking.interval_in_trip_s`.
2. The app writes each point to a local queue and sends the queue in batches.
3. The server checks each point, updates the last location and the presence, and stores the points.
4. The server sends `DriverLocationUpdated` to the rider of the trip.
5. The rider sees the vehicle move, the route and the remaining time.
6. Either party taps the call button, and the phone app opens with the number of the other party.

## 4. Alternate and failure flows

- The driver's phone has no network: points stay in the local queue and are sent in order when the network returns.
- The rider sees no new location for `cfg.tracking.signal_lost_s`: the app shows the last location with its age.
- No location during a trip for `cfg.trip.attention_no_signal_min`: staff get `ntf.trip_needs_attention_staff`. The trip continues.
- The realtime channel is down: the rider app polls `GET /trips/{id}` every `cfg.app.poll_interval_s`, and the answer holds the last location.
- A point fails a check: it is not used for the map, the presence or the distance.

## 5. Business rules

- **BR-1** (F-07.1) — Locations go to the server through REST, in batches of at most `cfg.tracking.batch_max_points`, and not through the realtime hub.
- **BR-2** (F-07.1) — A point is accepted when its accuracy is better than `cfg.tracking.max_accuracy_m`, it needs no speed above `cfg.tracking.max_speed_kmh` from the point before, and it is not a mock location.
- **BR-3** (F-07.1) — Points are stored in groups every `cfg.tracking.write_batch_s`. No accepted point is lost.
- **BR-4** (F-07.1) [proposed] — The rider sees the driver only in `Accepted`, `Arrived` and `InProgress` (`RL-5`).
- **BR-5** (F-07.1) — The arrival time comes from the route service. [proposed] It is calculated again at most every 15 seconds.
- **BR-6** (F-07.2) — The driver sees the rider's number only during the trip (`RL-3`).
- **BR-7** (F-07.2) [proposed] — The rider sees the driver's number in the same period (`RL-4`).
- **BR-8** (F-07.2) [proposed] — The call uses the phone app of the device. The system neither connects nor records calls.

## 6. Data

- `LocationPing`: driver, time, point, speed, direction, accuracy, trip.
- `Trip`: rider, driver, state. The last location of each driver lives in Redis.

## 7. Interfaces

- `POST /driver/locations`, `GET /trips/{id}`
- RiderHub `DriverLocationUpdated`, `TripStatusChanged`

## 8. Permissions

- Rider: `RL-1`, `RL-4`, `RL-5`. Driver: `RL-2`, `RL-3`.

## 9. Settings

- `cfg.tracking.interval_in_trip_s`, `cfg.tracking.batch_max_points`, `cfg.tracking.queue_max_h`, `cfg.tracking.max_accuracy_m`, `cfg.tracking.max_speed_kmh`, `cfg.tracking.write_batch_s`, `cfg.tracking.signal_lost_s`
- `cfg.trip.attention_no_signal_min`, `cfg.app.poll_interval_s`

## 10. Acceptance criteria

- **F-07/AC-1** (F-07.1) — Given a trip in `Accepted`, when the driver moves for one minute with a network connection, then the server stores 12 points with 5 seconds between them, give or take one point.
- **F-07/AC-2** (F-07.1) — Given a driver without a network for 3 minutes in a trip, when the network returns, then all points of these 3 minutes reach the server in their order.
- **F-07/AC-3** (F-07.1) — Given a point with an accuracy of 80 metres, when it arrives, then the driver's position on the rider's map does not change.
- **F-07/AC-4** (F-07.1) — Given no location for 31 seconds, when the rider looks at the map, then the app shows the last location with its age.
- **F-07/AC-5** (F-07.1) — Given a trip in `AwaitingPayment`, when the driver drives on, then the rider receives no more locations.
- **F-07/AC-6** (F-07.1) — Given a rider who is not the rider of the trip, when they request it by its identifier, then the answer is `common.not_found`.
- **F-07/AC-7** (F-07.2) — Given a trip in `Accepted`, when the driver taps the call button, then the phone app opens with the rider's number.
- **F-07/AC-8** (F-07.2) — Given a completed trip, when the driver opens it in the history, then no phone number of the rider is in the answer of the server.
- **F-07/AC-9** (F-07.2) — Given a trip that the rider cancelled, when the driver opens its last screen, then there is no call button.

## 11. Out of scope

- Chat (F-30) and the public tracking link (F-29).
- Hidden or forwarded numbers. Both parties see the real number during the trip.
- Tracking devices in the vehicles.

## 12. Open questions

- `Q-36` confirms the phone numbers that the parties see. `Q-18` asks whether tracking by phone is enough. `Q-59` covers the location thresholds.
