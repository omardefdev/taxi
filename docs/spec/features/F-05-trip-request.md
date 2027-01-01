# F-05 — Instant trip request, broadcast to drivers

| Field | Value |
| --- | --- |
| ID | F-05 |
| Arabic name | طلب رحلة فورية وتعميمه على السائقين |
| Release | 1 |
| Surfaces | R, D |
| Modules | Trips, Dispatch |
| Plans | 16, 18, 24, 28 |
| Parity basis | Row 5 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The rider requests a trip for now. The system offers it to the nearest drivers together, and the first driver who accepts gets it. The other dispatch modes are in C-02.

## 2. Actors and preconditions

- Rider: signed in, terms accepted, with a valid estimate (F-04) and no open trip.
- Drivers: online with a fresh presence (F-06).
- The service type is in the mode `Broadcast`.

## 3. Main flow

1. The rider confirms the points, the service type and the estimated fare.
2. The server creates the trip in `Requested` and performs T-01. The app shows the waiting screen with the search time.
3. The server finds the candidates around the pickup point and orders them by arrival time.
4. The offer goes to the nearest `cfg.dispatch.broadcast_size` drivers together with `ntf.offer_new_driver`.
5. The first acceptance wins (T-03). The other offers are withdrawn with `ntf.offer_withdrawn_driver`.
6. The rider gets `ntf.trip_accepted_rider` and sees the driver, the vehicle, the arrival time and the trip code.

## 4. Alternate and failure flows

- All drivers reject or do not answer: the next candidates get the offer, then the radius grows (C-02).
- The total search time ends: T-04, and the app offers to request again with the same points.
- The rider cancels while waiting: T-09, and all open offers are withdrawn.
- The pickup point is outside the service area: `catalog.outside_service_area`, and no trip is created.
- The connection is lost after the button was pressed: the app repeats the request with the same idempotency key, and one trip exists.
- The realtime channel is down: both apps poll every `cfg.app.poll_interval_s`.

## 5. Business rules

- **BR-1** — A request has a pickup point, a destination, a service type, an estimate and a payment method. In release 1 the method is cash.
- **BR-2** [proposed] — A rider has at most `cfg.trip.max_active_per_rider` open trip. Open means any state from `Requested` to `AwaitingPayment`. A booking in `Scheduled` does not count (F-25).
- **BR-3** [proposed] — The pickup point must be inside an active zone while `cfg.maps.service_area_required` is on. The destination must be on the covered map.
- **BR-4** — In a broadcast, an offer goes to the nearest `cfg.dispatch.broadcast_size` candidates by arrival time.
- **BR-5** — Exactly one driver can win a trip. A later acceptance is refused with `dispatch.offer_no_longer_open`.
- **BR-6** — A driver who rejected the trip, or who has another open offer, is not a candidate. [proposed] Neither is one who let an offer of this trip end, or who gave it back.
- **BR-7** [proposed] — An offer shows the pickup point, the destination, the arrival time, the estimated fare and the service type. It does not show the rider's name or phone number. The server gives both points only while the offer is open and in time.
- **BR-8** [proposed] — A rider can make at most `cfg.security.trip_requests_per_h` requests in one hour.
- **BR-9** [proposed] — Cancelling while the search runs costs nothing: `cfg.trip.cancel_fee` is 0.
- **BR-10** [proposed] — An estimate starts one trip. A second request with it is refused with `trips.estimate_used`, and the app asks for a new estimate.
- **BR-11** [proposed] — Only a trip that was created counts for BR-8. A refused request creates nothing and does not count.
- **BR-12** [proposed] — The checks of a request run in a fixed order, and the first that fails answers: the key, the body, BR-2, BR-8, the estimate, BR-10, BR-3. The requests of one rider wait for each other, so two at one moment never pass together.

## 6. Data

- `Trip`: rider, service type, state, pickup, destination, estimated fare, payment method, time of each state. [proposed] It also has a number for people that grows with every trip, the route of its estimate, the version of the fare rule, and the names, the capacity and the mode of its service type as they were at the request. The radius and the two waits of the settings are kept in the same way.
- `TripOffer`: trip, driver, sent at, deadline, result. C-02 has all of its fields.
- `TripEvent`: from, to, actor, time.

## 7. Interfaces

- `POST /trips` with an idempotency key, `GET /trips/{id}`, `GET /trips/current`, `POST /trips/{id}/cancel`
- RiderHub `TripStatusChanged`. DriverHub `OfferCreated`, `OfferWithdrawn`
- For the dispatch: `ITripDispatch` says what a search needs, gives a trip its driver, and ends a search
- PLAN-16 built the request, the reading, the cancellation and that interface. This completes AC-5, AC-6, AC-7 and AC-9. PLAN-18 built the search and the offers: BR-4 to BR-7, with AC-1, AC-2 and AC-8, and AC-3 and AC-4 up to their notifications. PLAN-19 built these at the server. PLAN-20 built the trip code of step 6, with the first name of the driver and his average. PLAN-28 brings the screens of the driver.
- **In the rider app, PLAN-24 built** the request and the wait (S-R-07, S-R-08). One press sends one request with a key of its own, and a try after a lost answer sends the same one, which completes AC-6 there. AC-5, AC-7 and AC-9 have their screens: the link to the open trip, the way to another pickup point, and the time that is left. The app follows the newest open trip, over the channel and by reading it again while the channel is away. After a search without a driver, «الطلب من جديد» leads to a new estimate for the same two places, and never to a request by itself.
- **PLAN-25 built what follows an acceptance:** step 6 of section 3 with the driver, the vehicle and the code (S-R-09), and the cancellation with a reason (S-R-10), in the search too. In the search the rider chooses among three reasons: «غيّرت رأيي», «العنوان غير صحيح» and «سبب آخر» with its text. With a driver «تأخر السائق» and «طلب السائق الإلغاء» are there as well. The server takes all five in every state that can be cancelled, so the app alone leaves the two out (`Q-194`). None is chosen at the beginning.
- **What waits:** the notifications of a search for PLAN-26, and a request on a real phone for PLAN-44.

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`.
- Staff see the search with `perm.trips.trip.view`.

## 9. Settings

- `cfg.dispatch.mode`, `cfg.dispatch.initial_radius_km`, `cfg.dispatch.broadcast_size`, `cfg.dispatch.offer_timeout_s`, `cfg.dispatch.search_timeout_s`
- `cfg.trip.max_active_per_rider`, `cfg.trip.cancel_fee`, `cfg.maps.service_area_required`, `cfg.fare.estimate_ttl_min`
- `cfg.security.trip_requests_per_h`, `cfg.security.idempotency_ttl_h`, `cfg.app.poll_interval_s`

## 10. Acceptance criteria

- **F-05/AC-1** — Given 7 available drivers within 2 km, when a rider requests a trip in the mode `Broadcast`, then the 5 drivers with the shortest arrival time get the offer and the other 2 do not.
- **F-05/AC-2** — Given an open offer at 5 drivers, when two of them accept at the same moment, then one gets the trip and the other gets `dispatch.offer_no_longer_open`.
- **F-05/AC-3** — Given an accepted trip, when the other 4 drivers look at the app, then the offer card is gone and `ntf.offer_withdrawn_driver` was sent to them.
- **F-05/AC-4** — Given no driver accepts, when 180 seconds have passed since T-01, then the trip is in `NoDriverFound` and the rider gets `ntf.trip_no_driver_rider`.
- **F-05/AC-5** — Given a rider with a trip in `Accepted`, when they request another trip, then it is refused with `trips.active_trip_exists`.
- **F-05/AC-6** — Given the same request is sent twice with one idempotency key, when both arrive, then one trip exists and both answers name it.
- **F-05/AC-7** — Given a pickup point outside every active zone, when the rider requests a trip, then no trip is created and the answer is `catalog.outside_service_area`.
- **F-05/AC-8** — Given a driver who did not get the offer, when they accept it by its identifier, then the answer is `common.not_found`.
- **F-05/AC-9** — Given a rider who made 10 requests in the last hour, when they make another, then the answer is `common.rate_limited`.

## 11. Out of scope

- The sequential and manual modes, which C-02 defines.
- Booking for a later time (F-25), stops (F-26) and ride preferences (F-27).
- A request that staff enter for a caller. BUILD-PLAN does not have it.

## 12. Open questions

- `Q-27` decides the dispatch mode of each service type at launch. `Q-29` confirms the rule about the service area. `Q-126` asks whether the number of a trip may show how many trips there are, `Q-127` whether a refused request counts for BR-8, and `Q-131` whether a kept answer may hold the places of a trip. `Q-142` asks whether the card shows the destination, and `Q-143` what it says while the route service is away. PLAN-24 asks whether the wait shows how long a search may still take (`Q-185`), whether the app renews an estimate by itself (`Q-186`), whether a rider in the search is asked for a reason (`Q-187`), whether the app follows more than one trip (`Q-188`), and whether it opens the place of a trip at its start (`Q-189`).
