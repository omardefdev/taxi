# F-29 — Share trip details with contacts

| Field | Value |
| --- | --- |
| ID | F-29 |
| Arabic name | مشاركة تفاصيل الرحلة مع جهات الاتصال |
| Release | 3 |
| Surfaces | R |
| Modules | Trips, Tracking |
| Plans | 66 |
| Parity basis | Row 29 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The rider sends a link to people they trust. Whoever opens the link follows the trip on a public web page, without an account. The link goes through the share sheet of the phone, so the app needs no permission for contacts.

## 2. Actors and preconditions

- Rider with a trip in `Accepted`, `Arrived` or `InProgress`.
- Visitor: anyone who has the link.
- `cfg.feature.trip_sharing` is on.

## 3. Main flow

1. The rider taps «مشاركة الرحلة» on the trip screen.
2. The app says what the page shows. The server creates a link.
3. The share sheet of the phone opens with a short text and the link.
4. The visitor opens the link and sees the state of the trip, the vehicle and the moving driver.
5. After the end of the trip the page shows "The trip has ended". Later the link stops working.

## 4. Alternate and failure flows

- The rider stops the sharing: the link stops working at once.
- The trip goes back to the search: the page shows "Looking for a driver" without the old driver.
- The trip is cancelled: the page shows this and no location.
- The link has ended or never existed: one and the same page says that the link is not valid.
- The phone has no share sheet: the app copies the link.

## 5. Business rules

- **BR-1** — The link holds a random value that cannot be guessed. It contains no trip number, name or phone number.
- **BR-2** [proposed] — The page shows: state, pickup and destination on the map, the driver's location, the arrival time, the driver's first name, and the vehicle's plate, model and colour.
- **BR-3** [proposed] — The page never shows the rider's name, a phone number, the trip code or the fare.
- **BR-4** [proposed] — The link works until `cfg.share.link_ttl_min` after the trip ends.
- **BR-5** — The app does not ask for the contacts permission and does not learn who received the link.
- **BR-6** — The driver's location is visible only in the states of `RL-5`.
- **BR-7** [proposed] — A trip has one link at a time. Sharing again sends the same link.
- **BR-8** — The page uses the company's own map with its attribution, and search engines may not index it.

## 6. Data

- The share link (trip, random value as a hash, created, ended) is a new entity.
- `Trip`: state, points, vehicle.

## 7. Interfaces

- `POST /trips/{id}/share-link`, `DELETE /trips/{id}/share-link`
- `GET /public/shared-trips/{token}`, and the public page that reads it

## 8. Permissions

- Rider: `RL-1`, only for their own trip. A visitor needs no account.

## 9. Settings

- `cfg.feature.trip_sharing`, `cfg.share.link_ttl_min`

## 10. Acceptance criteria

- **F-29/AC-1** — Given a trip in `InProgress`, when the rider shares it and a visitor opens the link on another phone, then the visitor sees the vehicle move without signing in.
- **F-29/AC-2** — Given an open shared page, when the page and the answers of the server are searched, then they contain no phone number, no rider name, no trip code and no fare.
- **F-29/AC-3** — Given a trip that ended 31 minutes ago, when a visitor opens the link, then the page says that the link is not valid.
- **F-29/AC-4** — Given an active link, when the rider stops the sharing, then the next request of the page shows no trip data.
- **F-29/AC-5** — Given a trip in `Searching`, when the rider looks at the trip screen, then the share button is not offered.
- **F-29/AC-6** — Given a trip of another rider, when a rider asks for a link to it, then the answer is `common.not_found`.
- **F-29/AC-7** — Given a new installation, when the rider shares a trip, then the phone never asks for access to the contacts.

## 11. Out of scope

- Automatic sharing with saved contacts.
- Messages from the visitor to the driver or the rider.

## 12. Open questions

- `Q-13` confirms the content of the page and the lifetime of the link.
