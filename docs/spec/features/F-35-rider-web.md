# F-35 — Rider web version

| Field | Value |
| --- | --- |
| ID | F-35 |
| Arabic name | نسخة الويب للزبون |
| Release | 3 |
| Surfaces | W |
| Modules | Identity, Trips, Tracking, Payments |
| Plans | 72, 73 |
| Parity basis | Row 35 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-35.1 Foundation: the rider app runs in a browser, with sign-in, map and realtime channel.
- F-35.2 Request path: the rider requests, follows and pays a trip in the browser, and sees the history.

The web version is the rider app itself, built for the web. The rules of the features stay the same. This file names only what differs.

## 2. Actors and preconditions

- Rider with a phone that receives SMS, and a current browser.
- `cfg.feature.rider_web` is on.

## 3. Main flow

1. The rider opens the address of the web version and signs in with the phone number and the code (F-01).
2. The browser asks for the location. The rider can refuse and use the pin.
3. The rider sets both points, chooses the service type and requests the trip.
4. The page shows the search, the driver, the trip code and the moving vehicle.
5. The rider pays in cash or electronically, rates the driver and finds the trip in the history.

## 4. Alternate and failure flows

- The realtime channel cannot connect: the page reads the state every `cfg.app.poll_interval_s`.
- The page is closed or reloaded during a trip: after opening it again, the open trip is shown.
- The browser is too old or cannot draw the map: the page says which browsers work.
- The session ends: the page asks for a new sign-in and returns to the same place. The trip continues.
- The rider uses the phone app at the same time: both show the same trip.

## 5. Business rules

- **BR-1** (F-35.1) — The web version uses the same interfaces and the same code as the rider app.
- **BR-2** (F-35.1) [proposed] — A web session lives for `cfg.web.session_h`. The refresh token is kept in a cookie that scripts cannot read.
- **BR-3** (F-35.1) [proposed] — The last two versions of Chrome, Edge, Firefox and Safari are supported, on computers and phones.
- **BR-4** (F-35.1) — The phone field and the code field have no automatic completion.
- **BR-5** (F-35.1) — The page loads nothing from other companies: map, fonts and scripts come from the company's servers.
- **BR-6** (F-35.2) — Every rider function of releases 1 to 3 is available. [proposed] Push messages are the exception: the open page and the SMS with the trip code replace them.
- **BR-7** (F-35.2) [proposed] — The call button shows the number of the driver when the device cannot call.
- **BR-8** (F-35.2) [proposed] — An electronic payment opens the page of the gateway and returns to the trip.
- **BR-9** (F-35.2) [proposed] — A trip link (F-29) is shared with the share function of the browser, or copied.

## 6. Data

- `Device`: platform "web". No other entity is added.

## 7. Interfaces

- The rider interfaces of the features F-01 to F-31 and F-33, and RiderHub.
- `POST /auth/token/refresh` with the cookie.

## 8. Permissions

- Rider: `RL-1`, `RL-4`, `RL-5`.

## 9. Settings

- `cfg.feature.rider_web`, `cfg.web.session_h`, `cfg.app.poll_interval_s`

## 10. Acceptance criteria

- **F-35/AC-1** (F-35.1) — Given a registered rider, when they enter the correct code in a browser, then they see the main map with Arabic labels, right to left.
- **F-35/AC-2** (F-35.1) — Given a session that is 12 hours old, when the rider opens the page, then it asks for a new sign-in.
- **F-35/AC-3** (F-35.1) — Given a browser that blocks the realtime channel, when a driver accepts, then the page shows it within 10 seconds.
- **F-35/AC-4** (F-35.1) — Given the page is loaded, when its network requests are listed, then every request goes to the company's own addresses.
- **F-35/AC-5** (F-35.2) — Given a rider in the browser, when they request a trip and a driver completes it in cash, then the invoice is in the history of the web version and of the phone app.
- **F-35/AC-6** (F-35.2) — Given a trip in `InProgress`, when the rider reloads the page, then the same trip with the moving vehicle is shown.
- **F-35/AC-7** (F-35.2) — Given a rider who refused the location, when they set both points with the pin, then the request works.
- **F-35/AC-8** (F-35.2) — Given a rider with an open trip in the phone app, when they request another in the browser, then it is refused with `trips.active_trip_exists`.

## 11. Out of scope

- A web version of the driver app. A browser cannot send the location in the background.
- Installation of the page as an app on the phone.

## 12. Open questions

- `Q-58` confirms the session, the realtime client and the trip code on the web.
