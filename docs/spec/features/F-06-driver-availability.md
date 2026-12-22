# F-06 — Accept or reject an offer; online and offline with one tap

| Field | Value |
| --- | --- |
| ID | F-06 |
| Arabic name | قبول الطلب أو رفضه، ومتصل وغير متصل بضغطة |
| Release | 1 |
| Surfaces | D |
| Modules | Dispatch, Tracking |
| Plans | 17, 18, 27, 28 |
| Parity basis | Row 6 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-06.1 Answer an offer: the driver sees the offer card with a countdown and accepts or rejects it.
- F-06.2 Availability: the driver goes online or offline with one tap, and the system removes a driver whose phone went silent.

## 2. Actors and preconditions

- Driver: signed in, not suspended, terms accepted, with a vehicle.
- The app may read the location in the background. On Android it runs a foreground service with a permanent notification.

## 3. Main flow

1. The driver taps «متصل». The app checks the location permission and starts to send locations.
2. The server marks the driver as available and shows them on the live map.
3. An offer arrives. The card shows the countdown, the arrival time, both points and the estimated fare, with a sound.
4. The driver accepts (T-03) and goes to the trip, or rejects and waits for the next offer.
5. The driver taps «غير متصل» at the end of the work.

## 4. Alternate and failure flows

- The deadline passes: the card closes. The result of the offer is "expired", and the driver stays online.
- Another driver was faster: the card closes with the text that the offer is no longer available.
- The app is in the background: the offer appears as a local notification with a sound, and opens the card.
- The location permission is missing: the driver cannot go online, and the app opens the settings of the phone.
- The phone loses the network: locations are kept on the phone. When the presence ends, the server takes the driver out of dispatch and sends `ntf.driver_offline_driver`.
- The server restarts: presence returns with the next location, within seconds.

## 5. Business rules

- **BR-1** (F-06.1) — An offer is open for `cfg.dispatch.offer_timeout_s`. The server decides whether an answer is in time.
- **BR-2** (F-06.1) — A rejected or expired offer of a trip is not sent to the same driver again for that trip.
- **BR-3** (F-06.1) [proposed] — Rejecting needs no reason and has no penalty. The number of rejected and expired offers is visible to staff in the activity log.
- **BR-4** (F-06.1) — A driver has at most one open offer at a time.
- **BR-5** (F-06.2) — A driver is available when they are online, their presence is fresh and they have no open trip.
- **BR-6** (F-06.2) — Presence ends `cfg.tracking.presence_ttl_s` after the last accepted location.
- **BR-7** (F-06.2) — Outside a trip the app sends a location every `cfg.tracking.interval_idle_min_s` to `cfg.tracking.interval_idle_max_s`. [proposed] It uses the short interval while the vehicle moves and the long one while it stands.
- **BR-8** (F-06.2) [proposed] — A suspended driver, a driver without a vehicle, or a driver with an expired permit cannot go online.
- **BR-9** (F-06.2) [proposed] — A driver who goes offline during a trip finishes the trip first. The change takes effect when the trip is completed.
- **BR-10** (F-06.2) [proposed] — Suspension by staff takes the driver offline at once, or after the open trip.
- **BR-11** (F-06.2) — While online, the driver app asks to be exempt from battery saving on Android.

## 6. Data

- `Driver`: status, vehicle, permit expiry.
- `TripOffer`: sent at, deadline, result (accepted, rejected, expired, withdrawn).
- Online state and presence live in Redis and are rebuilt from the next location.

## 7. Interfaces

- `POST /driver/online`, `POST /driver/offline`, `GET /driver/state`
- `GET /driver/offers/current`, `POST /driver/offers/{id}/accept` with an idempotency key, `POST /driver/offers/{id}/reject`
- `POST /driver/locations`
- DriverHub `OfferCreated`, `OfferWithdrawn`, `DriverStateChanged`

## 8. Permissions

- Driver: `RL-2`.

## 9. Settings

- `cfg.dispatch.offer_timeout_s`, `cfg.tracking.presence_ttl_s`, `cfg.tracking.interval_idle_min_s`, `cfg.tracking.interval_idle_max_s`, `cfg.app.poll_interval_s`

## 10. Acceptance criteria

- **F-06/AC-1** (F-06.1) — Given an open offer, when the driver accepts it after 10 seconds, then the trip is in `Accepted` with this driver.
- **F-06/AC-2** (F-06.1) — Given an open offer, when the driver accepts it after 16 seconds, then the answer is `dispatch.offer_no_longer_open`.
- **F-06/AC-3** (F-06.1) — Given a driver who rejected a trip, when the search of this trip continues, then the driver does not get an offer for it again.
- **F-06/AC-4** (F-06.1) — Given the driver app is in the background, when an offer arrives, then a notification with a sound appears, and a tap on it opens the card with the time that is left.
- **F-06/AC-5** (F-06.2) — Given an offline driver who may work, when they tap «متصل», then they are shown as online and appear on the live map after their first location.
- **F-06/AC-6** (F-06.2) — Given an online driver whose phone is switched off, when 60 seconds have passed since the last location, then the driver gets no more offers and `ntf.driver_offline_driver` is sent.
- **F-06/AC-7** (F-06.2) — Given a suspended driver, when they tap «متصل», then they stay offline and the app shows that the account is suspended.
- **F-06/AC-8** (F-06.2) — Given a driver with a trip in `InProgress`, when they tap «غير متصل», then the trip continues, and they go offline when it is completed.
- **F-06/AC-9** (F-06.2) — Given the driver refused the location permission, when they tap «متصل», then they stay offline and the app explains which permission is needed.

## 11. Out of scope

- A filter on the pickup distance, which F-32 adds.
- Shifts and working hours. BUILD-PLAN does not have them.

## 12. Open questions

- `Q-62` decides whether an expired permit stops a driver from going online. `Q-45` covers the phones that the drivers use.
