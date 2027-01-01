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
- A point fails a check: it is not used for the map, the presence or the distance. It is stored with its verdict, and the batch is answered like every other.
- The clock of the phone is wrong: the server takes the later of the two readings of a point and never a time after its arrival, and tells the app the difference.
- The fast store is away: the points are stored and answered as always, the answer of a trip has the last location, and the channel closes until the store is back.

## 5. Business rules

- **BR-1** (F-07.1) — Locations go to the server through REST, in batches of at most `cfg.tracking.batch_max_points`, and not through the realtime hub.
- **BR-2** (F-07.1) — A point is accepted when its accuracy is better than `cfg.tracking.max_accuracy_m`, it needs no speed above `cfg.tracking.max_speed_kmh` from the point before, and it is not a mock location.
- **BR-3** (F-07.1) — Points are stored in groups every `cfg.tracking.write_batch_s`. No accepted point is lost.
- **BR-4** (F-07.1) [proposed] — The rider sees the driver only in `Accepted`, `Arrived` and `InProgress` (`RL-5`).
- **BR-5** (F-07.1) — The arrival time comes from the route service. [proposed] It is calculated again at most every 15 seconds.
- **BR-6** (F-07.2) — The driver sees the rider's number only during the trip (`RL-3`).
- **BR-7** (F-07.2) [proposed] — The rider sees the driver's number in the same period (`RL-4`).
- **BR-8** (F-07.2) [proposed] — The call uses the phone app of the device. The system neither connects nor records calls.
- **BR-9** (F-07.1) [proposed] — The point before is the accepted one that was measured last before the point, when that was at most 20 seconds earlier. The accuracy of both is taken off the distance, and the time between them counts as one second at least. A point without an accuracy fails.
- **BR-10** (F-07.1) [proposed] — A point has a moment that counts: its measured time as it stands, or moved by the difference between the arrival and the sending of its batch, whichever is later, and never after the arrival. A point that was measured more than 30 seconds after both the sending and the arrival fails.
- **BR-11** (F-07.1) — A batch is answered when its points are stored, together with those of other drivers. One that cannot be stored is refused as a whole, and the app sends it again.
- **BR-12** (F-07.1) [proposed] — The rider hears of a location only when it is the newest one of the driver. The silence of a driver in a trip is told to staff once, and again after a location came in between.

## 6. Data

- `LocationPing`: driver, measured time, time of the sending and of the arrival, the moment that counts, point, speed, direction, accuracy, the mark of a mock location, and the verdict. The trace of a ride is found by its driver and its two moments, and no point names a trip (C-15). After some weeks the points of a month become tracks (C-10).
- `Trip`: rider, driver, state, and the moment at which its driver was found silent. The newest location of each driver lives in the fast store for 12 hours, and the table has it too.

## 7. Interfaces

- `POST /driver/locations`, `GET /trips/{id}`
- RiderHub `DriverLocationUpdated`, `TripStatusChanged`
- One entry inside the server takes locations, `ILocationIngest`. The path of the driver app is its only caller today, so a device in a vehicle can become a second one
- PLAN-17 built the checks, the storing in groups, the message to the rider, `driverPlace` in the answer of a trip and the alert for a silent driver: BR-2 to BR-4 and BR-9 to BR-12, AC-3 and AC-5 on the server. AC-6 stands since PLAN-16. PLAN-19 tells staff with `TripNeedsAttention` and the reason `SignalLost`
- **PLAN-25 built the numbers of both parties at the server:** `phone` in `driver` for the rider, and `phone` in `rider` for the driver, while a driver holds the trip and at no other time (BR-6, BR-7). This completes AC-8
- **In the rider app PLAN-25 built S-R-09:** the vehicle on the map, the way to the next point, the time that is left (BR-5), the lost signal with the age of the last place (AC-4), and the call (BR-8). How it works:
  - A place that the channel brings is shown as it comes, and nothing is read for it. An older one never replaces a newer one. The app keeps the newest one in its memory alone, and only in the three states of BR-4.
  - The vehicle looks where the event says. Without a direction it looks along its last move of more than 10 metres, and before any direction the map shows the sign of a place.
  - The app asks `GET /maps/route` for the time and the way: to the pickup point in `Accepted`, and to the destination in `InProgress`. It asks at most once in 15 seconds, after a move of more than 50 metres, while the place of the trip is in sight and the signal is not lost. Without an answer no time is shown, and everything else works.
  - The signal is lost when the newest place is older than `cfg.tracking.signal_lost_s` in the time of the server. The vehicle stays where it was seen last, and the time since then runs.
  - The button opens the phone app with the number. The number itself is not written on the screen (`Q-193`)
- Still to come: PLAN-28 and PLAN-29 bring the call of the driver with AC-7 and AC-9, and PLAN-44 measures AC-1 and AC-2 on real phones. No vehicle drove for what PLAN-25 built, and nobody called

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

- `Q-36` confirms the phone numbers that the parties see, and `Q-193` asks whether the rider reads the digits. `Q-195` asks who calculates the arrival time, and `Q-199` how long a vehicle stays on the map without a signal. `Q-18` asks whether tracking by phone is enough. `Q-59` covers the location thresholds, `Q-134` the clock that stamps a point on the phones of the drivers, and `Q-139` how long a point is kept that does not count.
