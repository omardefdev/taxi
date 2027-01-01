# Interface conventions

These rules hold for every interface of the system. What BUILD-PLAN decides is marked `[decided]`. The rest is `[proposed]` and is registered in [../DECISIONS.md](../DECISIONS.md). The team confirms the proposed set in `Q-35`.

## 1. REST

- `[decided]` The two apps talk to the server through REST with JSON, described by OpenAPI. The Dart client is generated from that description.
- `[proposed]` Every path starts with `/api/v1`. BUILD-PLAN writes `POST /driver/locations`; the full path is `POST /api/v1/driver/locations`. The specs write paths without the prefix.
- `[proposed]` Operational paths stand outside `/api/v1`, because they serve the operation and no app. The first one is `GET /health`: 200 with `{"status":"ok","version":"<version>"}` while the server runs. The version is the commit of the build, or `none`. The proxy of an environment hides these paths from the world.
- `[proposed]` `GET /health/ready` answers 200 with the same body when the database and the fast store can be reached, and 503 with the status `unavailable` otherwise. A server that names no fast store asks the database alone. The description of the interface, `/openapi/v1.json`, is served only in development.
- `[proposed]` `GET /dev/sms` shows the messages that the test provider kept instead of sending them, so that a developer can read a verification code. Below them it shows the pushes that the test provider kept, without a phone number. The page also exists in the test environment, where the proxy asks for the password of the team before it (D-232). Elsewhere the path is unknown.
- `[proposed]` Path groups:

| Group | Caller | Example |
| --- | --- | --- |
| `/auth` | Rider and driver before and during a session | `POST /auth/otp/request` |
| `/rider` | The signed-in rider | `GET /rider/saved-addresses` |
| `/driver` | The signed-in driver | `GET /driver/offers/current` |
| `/trips` | A party of the trip. The rider alone creates one | `GET /trips/{id}` |
| `/complaints` | The signed-in rider or driver who sent the complaint | `POST /complaints` |
| `/devices` | The signed-in rider or driver, for the device of the session | `PUT /devices/current/push-token` |
| `/catalog` | The signed-in rider | `POST /catalog/estimates`, the one path of the group |
| `/maps` | Signed-in apps | `GET /maps/search`, `GET /maps/reverse`, `GET /maps/route` |
| `/public` | Anyone, without a session | `GET /public/prices` |
| `/webhooks` | External providers | `POST /webhooks/payments/{gateway}` |

- `[proposed]` The access token travels in the header `Authorization`, after the word `Bearer`. Every path under `/api/v1` needs it, except the groups `/public`, `/webhooks` and `/auth`. In `/auth` only the sign-out needs it. A path of the other app does not exist for the caller, and answers `common.not_found`.
- `[proposed]` The device identifier travels in the body, as `deviceId`, at the verification of a code and at a refresh. The app creates it once, as a random UUID, and keeps it for as long as it is installed, or until the account is deleted on this phone. The refresh token travels in the body too. Neither is ever in a header or in an address.
- `[proposed]` Resource names are plural nouns in lower case with hyphens. An action that is not a plain update is a sub-resource with a verb: `POST /trips/{id}/cancel`.
- `[proposed]` Property names are `camelCase`. Enumerations are strings that equal the glossary identifiers, for example `InProgress`. A client treats an unknown value as "not supported" and does not fail.
- `[proposed]` A new optional property or a new path is a compatible change. Removing or changing one needs `/api/v2`, and `v1` stays until the minimum app version has moved past it.
- `[proposed]` The paths of the saved addresses. Only a rider whose account is active calls them:

| Path | What it does |
| --- | --- |
| `GET /rider/saved-addresses` | `items` with the addresses of the rider: the home, the work, then the others, the newest first. No pages |
| `POST /rider/saved-addresses` | Saves an address with `id`, `type`, `place` and `description`, and answers 200 with it. The app makes the `id`, a UUID, at the press. A repeat with the same one changes nothing and answers with the address as it stands |
| `PATCH /rider/saved-addresses/{id}` | Changes `type`, `place` or `description`, one of them or more, and answers with the address |
| `DELETE /rider/saved-addresses/{id}` | 204. An address that is gone, and one of another rider, is `common.not_found` |

- `[proposed]` An address in an answer has `id`, `type`, `place`, `description`, `createdAt` and `changedAt`. A description is one line of at most 100 characters without a control character. It may be empty, and the spaces at its ends go. None of the four takes an `Idempotency-Key`.
- `[proposed]` The paths of a trip:

| Path | Caller | What it does |
| --- | --- | --- |
| `POST /trips` | Rider | Requests a trip with `estimateId` and `paymentMethod`. 201 with the trip, which searches already |
| `GET /trips` | Rider or driver | A part of the caller's past trips, as section 9 says. An item has `id`, `number`, `result`, `requestedAt`, `endedAt`, `serviceTypeName`, `pickup`, `dropoff`, `finalFare` and `canBeRated` |
| `GET /trips/current` | Rider or driver | `items` with the open trips of the caller, the newest first. A driver gets the one that he holds |
| `GET /trips/{id}` | A party | The trip |
| `GET /trips/{id}/invoice` | A party | The invoice of a completed trip. Every other trip has none: `common.not_found` |
| `POST /trips/{id}/arrive` | Its driver | The driver is at the pickup point. No body |
| `POST /trips/{id}/start` | Its driver | Starts the ride with `code` |
| `POST /trips/{id}/end` | Its driver | Ends the ride at the press. `pressedAt` and `sentAt` are two moments of the clock of the phone, and only the time between them counts. Both may be left out, also with the whole body: then the ride ends with the arrival. One without the other is `common.validation_failed`. The answer has the final fare |
| `POST /trips/{id}/cash-payment` | Its driver | Confirms the cash with `received`, and `lowerAmountReason` for less than the fare |
| `POST /trips/{id}/cancel` | A party | Ends the trip for a rider, and gives it back for a driver, with `reason`, and `text` for "another reason". 204, because a driver may not read the trip any more |
| `POST /trips/{id}/no-show` | Its driver | Reports that the rider did not come |
| `POST /trips/{id}/rating` | Its rider | Rates a completed trip with `stars`, `criteria` and `comment`. Each criterion has `criterion` and `isGood` |

- `[proposed]` Every step that keeps its caller as a party answers 200 with the trip as it is after the step. A member that has nothing to say yet is null. The answer never has the text of a reason.
- `[proposed]` In `Accepted`, `Arrived` and `InProgress` the answer of a trip has `driverPlace` for its rider: the newest location of the driver that counts, as `place`, and its moment, `at`, however old it is. In every other case it is null.
- `[proposed]` These members of a trip belong to one party, or come late. For everybody else, and at every other time, they are null:

| Member | For | When it is there |
| --- | --- | --- |
| `code` | The rider | In `Accepted` and `Arrived`. Null there too when nobody can read it, and staff issue a new one |
| `codeEntry` with `length` and `attemptsLeft` | The driver | In `Arrived`. 0 attempts say that the code is locked |
| `vehicle`, `driver` with `firstName` and `averageRating` | The rider | While a driver holds the trip, and in `Completed`. There the average is null |
| `rider` with `firstName` | The driver | Always |
| `phone` in `driver`, and `phone` in `rider` | The rider has the one of the driver, and the driver the one of the rider | While a driver holds the trip: in `Accepted`, `Arrived`, `InProgress` and `AwaitingPayment`. In the form E.164. Null at every other time, and when the account is gone. No list, no invoice, no offer and no event has one |
| `invoiceNumber` | Both | In `Completed` |
| `rating` with `stars`, `criteria` and `comment` | The rider | After the rating |
| `ratingOpenUntil` | The rider | In `Completed`, while a rating is possible. This moment still counts |

- `[proposed]` `distanceMethod` of a final fare is `Matched` for the way on the roads, `CleanedPoints` for the way between the points, or `Planned` for the way of the estimate. The metres beside it are the ones that count.
- `[proposed]` `result` of a past trip is `Completed`, `Cancelled`, `NoDriverFound` for its rider alone, or `GivenBack` for the driver who gave it back. The last one has no places.
- `[proposed]` The paths of a driver:

| Path | What it does |
| --- | --- |
| `POST /driver/online` | The driver wants offers from now on. It also takes back an offline that waits. No body |
| `POST /driver/offline` | The driver wants no offers. Who holds a trip goes offline when the trip leaves him. No body |
| `GET /driver/state` | Reads the state |
| `POST /driver/locations` | Takes a batch of points with `sentAt` and `points` |
| `GET /driver/offers/current` | Reads the open offer. `offer` has its card, or is null |
| `POST /driver/offers/{id}/accept` | The driver takes the trip. No body, and an `Idempotency-Key`. The answer has `tripId` alone |
| `POST /driver/offers/{id}/reject` | The driver says no, without a reason. No body. 204, also when the offer has ended already |

- `[proposed]` The first three answer the same: `wish` with `Online` or `Offline`, `offlineAfterTrip`, `isPresent`, `holdsTrip` and `sequence`. A second call changes nothing and answers the same.
- `[proposed]` The card of an offer has `id`, `deadline`, `secondsLeft` by the clock of the server, `arrival` with `durationSeconds`, `distanceMetres` and `foundBy`, `pickup`, `dropoff`, `plannedRoute`, `estimatedFare`, `serviceType` in the language of the request, and `paymentMethod`. `foundBy` is `Road`, or `StraightLine` while the route service is away, and `durationSeconds` is null then. The card has no name and no phone number of the rider. It is there only while the offer is open and in time and its trip searches.
- `[proposed]` An offer that is unknown or belongs to another driver answers `common.not_found`. One that has ended answers an acceptance with `dispatch.offer_no_longer_open`, unless this driver won the trip with it: then the answer is the one of the first time. The winner reads his trip with `GET /trips/{id}`.
- `[proposed]` The answer of a batch has `newPoints`, `knownPoints`, `refusedPoints` and `clockAheadSeconds`. `refusedPoints` counts the new points that do not count. `clockAheadSeconds` says by how many whole seconds the phone sent the batch ahead of the server, and a negative number says that the phone is behind. It is null up to 30 seconds. A batch is never refused for what its points are, and 200 says that every point is stored.
- `[proposed]` The paths of the notifications, for both apps:

| Path | What it does |
| --- | --- |
| `GET /rider/notifications`, `GET /driver/notifications` | A part of the caller's own list, as section 9 says, with `unreadCount` for the whole list. An item has `id`, `kind`, `text`, `tripId`, `occurredAt` and `isRead`. The text is in the language of the request |
| `POST /rider/notifications/read`, `POST /driver/notifications/read` | The person has seen every notification up to `upTo`, the newest one that the app showed. One that came after it stays unread. The answer has `unreadCount` |
| `PUT /devices/current/push-token` | The app brings its push token, as `service` and `token`. The only service is `Fcm`, and its token is the Firebase Installation ID. 204 |
| `DELETE /devices/current/push-token` | This device gets no push any more. 204, also the second time |

- `[proposed]` The paths of the documents and of the account deletion. A type is `terms` or `privacy-policy` in a path, and `Terms` or `PrivacyPolicy` in a body:

| Path | Caller | What it does |
| --- | --- | --- |
| `GET /public/documents/{type}` | Anyone | The version in force, with `type`, `number`, `inForceFrom`, `isSample` and `text` in the language of the request. Without a version it is `common.not_found` |
| `GET /rider/consents` | Rider | `accountState`, and in `documents` for each document `type`, `numberInForce` and `isAccepted` |
| `POST /rider/consents` | Rider | Accepts `type` with the `number` that the app showed. The answer is the one of the `GET`. Another number than the one in force is `common.version_conflict` |
| `POST /rider/account/deletion/code` | Rider | Sends a deletion code to the number of the account. The answer is the one of `POST /auth/otp/request` |
| `POST /rider/account/deletion` | Rider | Deletes the account with `code`. 204 |
| `POST /auth/account-deletion/code` | Anyone | The same as the first path of a deletion, for the number `phone`. The answer does not say whether a rider has it |
| `POST /auth/account-deletion` | Anyone | Deletes the rider account of `phone` with `code`. 204 |

- `[proposed]` A rider who is registering reaches the profile, the registration, the documents, the acceptances, the deletion and the sign-out. Everything else is `identity.consent_required`.
- `[proposed]` What an app reads in its list, or as the card of an offer, counts as received. It gets no push any more. So an app reads its list when it hears `NotificationCreated`, and not only when a person opens it.
- `[proposed]` An app brings its push token after a sign-in and at each start. The token belongs to one device: whoever brings it takes it from every other one. It goes with the session. No answer has it.
- `[decided]` The admin panel consists of server-rendered MVC pages. They have no public REST interface. The specs name them by area, for example `/admin/trips`.

## 2. Realtime

- `[decided]` Three SignalR hubs: `/hubs/driver` (DriverHub), `/hubs/rider` (RiderHub), `/admin/hub` (AdminHub). The cookie of the panel travels only to `/admin`, so its hub is there.
- `[proposed]` The channel only makes a change arrive sooner. It carries messages from the server to a client and nothing back: no hub has a method that a client calls. Whoever wants something uses REST, and every state can be read there.
- `[proposed]` WebSockets only. One `GET` opens a connection, without the `POST` with which the protocol can choose another way.
- `[proposed]` The hubs of the apps take the access token from the header `Authorization`, and never from the address. A refused caller gets the answer of a path under `/api/v1`. The AdminHub takes the session of the panel, and refuses a connection that another site starts.
- `[proposed]` A connection lives as long as its session, also after the access token has ended. It closes at most 30 seconds after the end of the session. A session has at most 3 connections in an app and 10 in the panel, and one more closes the oldest.
- `[proposed]` Each side sends a sign of life every 5 seconds, and takes the connection for dead after 15 seconds of silence.
- `[proposed]` The first event of every connection is `ChannelOpened`. It says that the connection has joined and misses nothing from now on. An app calls its channel connected when it has that event, and only then it reads the state through REST. An event that came before it is handled after it.
- `[proposed]` In an environment the channel goes over the fast store, so a message reaches the connections of every server. While the store does not answer, a server closes its connections, and a new one gets 503 with `common.temporarily_unavailable`. A message that is sent at once is lost then. A message of a change waits and goes out later.
- `[decided]` REST polling is the fallback: `GET /trips/{id}` and `GET /driver/offers/current`. The app polls every `cfg.app.poll_interval_s` while the hub is disconnected.
- `[decided]` Driver locations go to the server through REST and never through a hub.
- `[proposed]` An event name is a past-tense or state noun phrase in `PascalCase`: `OfferCreated`, `TripStatusChanged`, `DriverLocationUpdated`.
- `[proposed]` One method of the client, `ReceiveEvent`, receives every event. `api/realtime.v1.json` describes the events of every hub. A client ignores an event whose type it does not know or whose version is newer than it knows.
- `[proposed]` Every event has the same envelope:

| Field | Content |
| --- | --- |
| `eventId` | UUID v7. The client ignores an id that it has already handled |
| `type` | Event name |
| `version` | Version of the event body, starting at 1 |
| `occurredAt` | UTC time |
| `tripId` | The trip, when there is one |
| `sequence` | Row version of the trip, or of the record that the event is about. The client ignores an event older than the state it shows |
| `data` | The event body |

- `[proposed]` An event of a change goes through the outbox (section 3), and its delivery is at least once. A value of which only the newest counts, such as a position, and a secret go to the open connections at once. Such a message is stored nowhere and may be lost.
- `[proposed]` After a reconnection the app reads the current state through REST before it trusts new events.

| Hub | Events of release 1 | Added later |
| --- | --- | --- |
| All three | `ChannelOpened` | |
| DriverHub | `OfferCreated`, `OfferWithdrawn`, `TripStatusChanged`, `TripCodeRenewed`, `DriverStateChanged`, `NotificationCreated` | `ChatMessageReceived`, `TripStopsChanged` |
| RiderHub | `TripStatusChanged`, `TripCodeRenewed`, `DriverLocationUpdated`, `NotificationCreated` | `ChatMessageReceived`, `PaymentStatusChanged`, `SosStatusChanged` |
| AdminHub | `DriversSnapshot`, `ComplaintCreated`, `TripNeedsAttention`, `StaffAlertCreated` | `SosAlertCreated` |

`ChannelTested` goes to every hub. It proves the way, and a client does nothing with it.

`TripStatusChanged` holds the new state of a trip in `data.state` and nothing else. The envelope has the trip, and its `sequence` is the one that `GET /trips/{id}` answers. It goes to the parties that the trip has after the step: always to the rider, and to the driver when the trip has one. A driver who gave a trip back hears nothing of it any more. A report of a no-show changes no state and sends nothing.

`TripCodeRenewed` goes to the rider and to the driver when staff issued a new code. It holds nothing, because no message holds a code: the app reads the trip again. The envelope has the trip, and its `sequence` is the one that `GET /trips/{id}` answers then. An app that does not know the event sees the new code at its next reading.

`DriverLocationUpdated` goes at once to the rider of a trip in `Accepted`, `Arrived` or `InProgress`, and to nobody else. It holds `place`, `directionDegrees`, which may be null, and `at`, the moment that counts. Its `sequence` is that moment in microseconds and not a version of the trip, so an app compares it only with another `DriverLocationUpdated`.

`DriverStateChanged` goes to a driver with every change of the wish and of the presence. It holds what `GET /driver/state` answers, and its `sequence` is the one of that answer.

`OfferCreated` goes to a driver with each new offer. It holds `offerId` and `deadline`, and the app reads the card with `GET /driver/offers/current`. `OfferWithdrawn` goes to him when his open offer ends without his answer. It holds `offerId` and `result`: `Expired` for the end of its time, and `Withdrawn` for every other end. The `sequence` of both is the version of the offer, and `tripId` is null, because the driver may not read the trip yet. A driver hears nothing of his own answer.

`NotificationCreated` goes to a rider or a driver with each new notification of the list. It holds `notificationId`, `kind` and `tripId`, which may be null. It holds no text, because the app reads the list when it hears it, and by that the server learns that the notification arrived.

`TripNeedsAttention` goes to every staff member who holds `perm.dispatch.trip.assign`. It holds `tripId`, `tripNumber`, which may be null, `reason`, and `text` with `arabic` and `english`. The reason is `AssignmentNeeded`, `RiderNoShow`, `PaymentNotConfirmed`, `SignalLost` or `CodeLocked`. Nobody keeps it: a page that is not open hears nothing, and reads the state of the trip later.

The `sequence` of both is 1, because neither changes, and `tripId` of the envelope is null.

`ChannelOpened` holds nothing, and its `sequence` is 0.

`[proposed]` What the rider app does with an event while it follows a trip:

| Event | What the app does |
| --- | --- |
| `TripStatusChanged` of this trip | Reads the trip, because a new state brings more than its name |
| `TripStatusChanged` of another trip, or while it follows none | Asks `GET /trips/current` |
| `TripCodeRenewed` of this trip | Reads the trip |
| `DriverLocationUpdated` of this trip | Shows the place, when it is newer than the one that it has. **Reads nothing:** the event brings all there is, and one comes every few seconds |
| `DriverLocationUpdated` of another trip, or in a state without a place for the rider | Nothing |
| `NotificationCreated` | Nothing until PLAN-26 |

## 3. Domain events and the outbox

- `[decided]` An event that goes to SignalR or to notifications is first written to the Outbox table, in the same transaction as the trip change.
- `[proposed]` A domain event is named `<module>.<entity>.<past verb>.v<n>`, for example `trips.trip.accepted.v1`.
- `[proposed]` Handlers are idempotent. An event has an ordering key, for example the trip. Events of one key are handled in the order of their `sequence`.
- `[proposed]` A trip tells the other modules ten events. Each holds the trip and what the table says:

| Event | Beside the trip |
| --- | --- |
| `trips.trip.search_started.v1` | The rider, the service type, the dispatch mode |
| `trips.trip.accepted.v1` | The rider, the driver, the vehicle |
| `trips.trip.no_driver_found.v1` | The rider |
| `trips.trip.driver_arrived.v1` | The rider, the driver |
| `trips.trip.started.v1` | The rider, the driver |
| `trips.trip.ended.v1` | The rider, the driver, the final fare |
| `trips.trip.completed.v1` | The rider, the driver, the method, the due amount, the received amount, what is uncollected, and who confirmed |
| `trips.trip.cancelled.v1` | The rider, the driver when one held the trip, who cancelled, the code of the reason, the state before |
| `trips.trip.returned_to_search.v1` | The rider, the driver who gave it back, the code of the reason |
| `trips.trip.attention_needed.v1` | The reason: `RiderNoShow`, `PaymentNotConfirmed`, `SignalLost` or `CodeLocked` |

- `[proposed]` The module Dispatch tells three events:

| Event | When | What it holds |
| --- | --- | --- |
| `dispatch.driver.presence_ended.v1` | A driver who is online was seen present and is silent now. One silence is told once. A driver of whom nothing was seen since he went online is not told | The driver |
| `dispatch.offer.sent.v1` | A driver got an offer, from a search or from staff | The offer, the trip, the driver, the arrival time in seconds or null, and the deadline |
| `dispatch.trip.assignment_needed.v1` | A search in the mode `Manual` began, so the trip waits for staff. It is told once for a search | The trip |

- `[proposed]` No event of a trip or of the dispatch holds a place, a line, the text of a reason, a name, a phone number or a trip code.
- `[decided]` A module never reads the tables of another module. It uses the interfaces and events in `Taxi.Shared`.

## 4. Formats

| Value | Rule | Source |
| --- | --- | --- |
| Identifier | UUID v7 in every interface | decided |
| Number shown to people | A separate field: trip number, invoice number, complaint tracking number. Never the UUID | proposed |
| Time | Stored and sent in UTC, ISO 8601 with `Z`. Shown in Damascus time (`Asia/Damascus`) | decided |
| Day | A calendar day in Damascus time, starting at `cfg.cash.day_start` for cash | proposed |
| Moment on a page of the panel | The day and the time in Damascus to the minute, `2027-03-01 00:00`, the same in both languages. Damascus is three hours ahead of UTC in winter and in summer | proposed |
| Amount in a form of the panel | At most two decimals, in both forms of the digits. The decimal sign is the point or the Arabic one, and a comma is refused. A page shows a whole amount without decimals and another one with two, beside its code | proposed |
| Money | `numeric(18,2)` with an ISO 4217 currency code. Never a float | decided |
| Money in JSON | A decimal string beside its currency, because a JSON number becomes a float in Dart | proposed |
| Phone | E.164. Rider and driver numbers are Syrian mobile numbers that start with `cfg.auth.phone_prefix` | decided |
| Coordinates | WGS84 decimal degrees in the named properties `lat` and `lng`, with six decimals | decided, names proposed |
| Distance and duration | Metres and seconds, as integers | proposed |
| Average rating | A JSON number with one decimal, or null before the fifth rating. A half goes up | proposed |
| Language | `ar` or `en` | decided |
| Digits | Western digits (0-9) in both languages, and digits typed in Arabic-Indic form are accepted in input | proposed |

## 5. Errors

- `[proposed]` An error is a problem document (`application/problem+json`) with `type`, `title`, `status`, `detail`, `traceId`, a stable `code`, and `errors` per field for validation.
- `[proposed]` `code` has the form `<module>.<reason>` in `snake_case` and never changes. The apps decide by `code`, never by the text.
- `[proposed]` `type` is `urn:taxi:error:` and the code. `title` and `detail` are texts for a person, in the language of section 6.
- `[proposed]` `errors` is an object. Its names are the refused fields, written as in JSON (`pickup.lat`) or as the header (`X-App-Version`), and `body` for a body that cannot be read at all. Each value is a list of objects with a `code` and a `message`:

| Field code | When |
| --- | --- |
| `required` | The field is missing or empty |
| `malformed` | The value has another type or form |
| `unknown_value` | The value is not one of the known ones |
| `out_of_range` | The value is outside its limits. The message names both |

- `[proposed]` `identity.code_wrong` and `trips.code_wrong` also have `attemptsLeft`. `common.rate_limited` has the header `Retry-After` in seconds. A 401 has the header `WWW-Authenticate: Bearer`.
- `[proposed]` `common.app_update_required` also has `minimumVersion`, and `downloadUrl` when the address is set.
- `[proposed]` `trips.not_at_pickup` also has `distanceMetres`, a whole number, when a fresh place of the driver is known. `trips.no_show_too_early` has the header `Retry-After` in seconds.
- `[proposed]` An error never says whether another person's record exists: a record that the caller may not see returns 404.

| Status | Code | When |
| --- | --- | --- |
| 400 | `common.validation_failed` | A field is missing or malformed |
| 400 | `common.idempotency_key_required` | A protected request has no key |
| 400 | `common.form_expired` | A form of the panel came without the token against forged requests, or with an old one |
| 401 | `identity.session_expired` | The access token is missing, wrong or expired, or its session has ended. A refresh token is refused with the same code |
| 403 | `identity.consent_required` | The registration is not finished, or the current terms are not accepted |
| 403 | `common.app_update_required` | The app is below the minimum version |
| 403 | `identity.account_blocked` | The account is blocked or suspended, or a blocked account of this number was deleted |
| 403 | `identity.driver_not_registered` | No driver account has this number. Only staff create one |
| 403 | `identity.own_account` | A staff member would change the own roles, or end the own access |
| 403 | `common.feature_disabled` | The feature flag is off |
| 403 | `common.permission_denied` | The caller may see the record, but the role or the party may not do this |
| 404 | `common.not_found` | Nothing here, or not for this caller |
| 405 | `common.method_not_allowed` | The path does not accept this method |
| 409 | `trips.invalid_transition` | The state of the trip does not allow the action |
| 409 | `trips.active_trip_exists` | The rider has as many open trips as `cfg.trip.max_active_per_rider` allows |
| 409 | `trips.estimate_used` | The estimate started a trip already. The app asks for a new one |
| 409 | `trips.code_locked` | No code of the trip opens anything. The company issues a new one |
| 409 | `trips.already_rated` | The trip has a rating from this party |
| 409 | `trips.rating_closed` | The time for a rating has ended |
| 409 | `trips.not_at_pickup` | The driver is too far from the pickup point. `distanceMetres` says how far, when a fresh place of the driver is known |
| 409 | `trips.no_show_too_early` | The wait at the pickup point is not over. `Retry-After` says how long |
| 409 | `dispatch.offer_no_longer_open` | Another driver won, or the offer ended |
| 409 | `dispatch.driver_not_available` | The driver whom staff chose cannot get an offer of this trip now |
| 409 | `dispatch.trip_not_searching` | Staff offer a trip that has a driver, or whose search has ended |
| 409 | `catalog.estimate_expired` | The estimate is too old for a request |
| 409 | `catalog.service_type_unavailable` | The service type is switched off or has no price here |
| 409 | `catalog.preference_unavailable` | The ride preference is switched off or not offered here |
| 409 | `catalog.place_limit_reached` | The places table has 2,000 places already |
| 409 | `catalog.name_taken` | Another record of the same kind has this name |
| 409 | `catalog.plate_taken` | An active vehicle has this plate |
| 409 | `catalog.capacity_above_seats` | A service type would take more passengers than a vehicle of it has seats |
| 409 | `catalog.record_in_use` | Something uses the record, so it is not deleted |
| 409 | `catalog.zone_limit_reached` | 200 zones exist already |
| 409 | `catalog.fare_rule_fixed` | A version of a fare rule that is published or withdrawn would be changed, deleted or published again |
| 409 | `catalog.fare_rule_started` | A version that has started would be withdrawn. A new version corrects it |
| 409 | `catalog.fare_rule_start_taken` | Another published version of the same series starts at the same moment |
| 409 | `catalog.zones_overlap` | Two active zones that carry the same service type would overlap. The answer names the other zone |
| 409 | `identity.code_expired` | The verification code has ended, was replaced, or has no attempt left. The app offers a new one |
| 409 | `identity.driver_exists` | A driver account with this number exists already |
| 409 | `identity.staff_exists` | A staff account with this user name exists already |
| 409 | `identity.role_exists` | A role with this name exists already |
| 409 | `identity.role_in_use` | Staff hold the role, so it cannot be deleted |
| 409 | `identity.role_fixed` | `SystemAdmin` cannot be changed or deleted |
| 409 | `identity.role_read_only` | `Auditor` would receive a permission that changes something |
| 409 | `identity.last_administrator` | No other administrator could sign in afterwards |
| 409 | `identity.setup_not_needed` | The staff account has a password and a second step, so there is nothing to set up |
| 409 | `identity.open_trip_exists` | The account has an open trip and cannot be deleted |
| 409 | `identity.address_type_taken` | The rider has a home or a work already, and one of each is kept |
| 409 | `identity.address_limit_reached` | The rider has as many saved addresses as the setting allows. The detail names the limit |
| 409 | `payments.tip_closed` | The time for a tip has ended |
| 409 | `common.version_conflict` | The record changed since it was read |
| 413 | `common.payload_too_large` | The body is larger than the limit |
| 415 | `common.unsupported_media_type` | The body is not JSON |
| 422 | `common.idempotency_key_reused` | The same key came with another body |
| 422 | `trips.code_wrong` | The code is not the code of this trip. `attemptsLeft` says how many attempts are left |
| 422 | `identity.code_wrong` | The verification code is wrong. `attemptsLeft` says how many attempts are left |
| 422 | `catalog.outside_service_area` | The pickup point is outside the service area |
| 422 | `catalog.route_not_found` | No road connects the points |
| 422 | `catalog.zone_border_crosses` | The border of a zone crosses or touches itself. `at` holds the place |
| 429 | `common.rate_limited` | Too many requests |
| 500 | `common.unexpected_error` | A failure that nobody expected. The answer shows nothing of the inside |
| 503 | `common.temporarily_unavailable` | A dependency is down. The app may retry |

## 6. Localization

- `[proposed]` The app sends `Accept-Language` with `ar` or `en`. A missing or unknown value means `ar`.
- `[proposed]` The server localizes the title and detail of an error, the notification texts and the catalogue names. The apps localize their own texts from ARB files, and the panel from resx files.
- `[proposed]` A record with two languages has both fields. If the English text is empty, the Arabic text is shown.

## 7. Idempotency

- `[proposed]` These requests need an `Idempotency-Key` header with a UUID: a trip request, an offer acceptance, a payment or cash confirmation, and from release 2 a top-up, a tip and a gift-card redemption.
- `[proposed]` The server keeps the first answer for `cfg.security.idempotency_ttl_h` and returns it again for the same key and the same body.
- `[proposed]` A key belongs to one account and one path. Two bodies are the same when they are the same JSON: spaces and the order of the members do not count. Another body with the same key is `common.idempotency_key_reused`.
- `[proposed]` The answer is stored in the transaction of the change, in the schema of the module that makes it. So two requests with one key at the same moment make one change, and both get its answer. A refusal is not kept: the same request is checked again when it comes again.
- `[proposed]` The body of such a request has at most 16 KiB. The header without a UUID is `common.validation_failed`, and without a value `common.idempotency_key_required`.
- `[proposed]` The app creates the key when the user presses the button and keeps it for every retry of that press.
- `[proposed]` A location batch needs no key: the server ignores a point that it already has for the same driver and time. Its answer says how many points were new and how many were known, so the app may send a batch again without harm.

## 8. Concurrency

- `[decided]` A trip transition is a conditional update on the state and the row version. `[proposed]` The loser of a race gets `trips.invalid_transition` and reads the trip again. In the race for an offer the loser gets `dispatch.offer_no_longer_open`.
- `[decided]` Offer acceptance is atomic: a lock in Redis, then the conditional update in PostgreSQL. `[proposed]` The update decides who won, and the lock decides nothing: whoever does not get it in 2 seconds, or finds the store away, goes on without it. The offer, the other offers and the search follow in a second transaction, or from `trips.trip.accepted.v1` when the server stopped in between.
- `[proposed]` An edit form in the panel carries the row version. A stale save returns `common.version_conflict`, and the page shows the newer values.

## 9. Pagination and filtering

- `[proposed]` App lists use a cursor: `limit` (default 20, maximum 100) and `cursor`. The answer has `items` and `nextCursor`, which is null at the end of the list.
- `[proposed]` An app sends a cursor back as it came and does not look into it. It names the last item of the part before, and the list is ordered by identifiers that grow with the time. So an item that comes between two questions moves nothing. A `limit` outside its bounds and a cursor in another form are `common.validation_failed`.
- `[decided]` Panel tables are paged and filtered on the server. `[proposed]` The page size is `cfg.admin.page_size`, 10 to 100 rows. No page holds more rows than that. A map that shows every record of a kind is the exception, and the page of the zones has the only one.
- `[proposed]` The address of a list holds its page and its filters, `?page=2&text=…`, so it can be kept and sent. Pages are counted from 1. A number above the last page shows the last one, and what is no number shows the first. A filter with a value that the page does not offer filters nothing.
- `[proposed]` A text in a filter is a part of the name or of the plate. It is compared as section 14 says for names, and none of its signs is a pattern.
- `[proposed]` Lists are sorted newest first unless a spec says otherwise.

## 10. Rate limits

- `[decided]` Limits apply at the reverse proxy and on the verification-code and trip-request paths.
- `[proposed]` A limited request returns 429 with `common.rate_limited` and a `Retry-After` header in seconds. The app shows the remaining time and does not retry before it.
- `[proposed]` The limits per address stand at the reverse proxy, with their numbers in section 18. The server has the limits per phone number, per user and per rider.
- `[proposed]` A rider may ask for 30 estimates in 5 minutes. A request with a wrong body does not count, and one that fails later does. The database counts, so the limit holds for several servers together.

## 11. App versions

- `[proposed]` Every app request carries `X-App` (`rider` or `driver`), `X-App-Version` (three numbers, for example `1.2.0`) and `X-App-Platform` (`android`, `ios` or `web`). A path of the apps refuses a request without them with `common.validation_failed`. The groups `/public` and `/webhooks` do not need them.
- `[proposed]` An app below `cfg.app.min_version_rider` or `cfg.app.min_version_driver` gets 403 with `common.app_update_required`, the minimum version and the download address. It shows the update screen and nothing else.
- `[proposed]` The group `/public` never refuses an old version, so the app can always read its settings.
- `[proposed]` The check never interrupts a trip that is in progress: the trip, location and payment paths of an open trip stay available to an old version.
- `[proposed]` An app compares its own version with the stored minimum too, so an old app shows the update without asking, and an updated one opens without waiting.

## 12. Key syntaxes

The checker reads these three forms. Areas, modules, resources, names and events are lower-case words joined by underscores.

| Kind | Form | Example |
| --- | --- | --- |
| Setting | `cfg.<area>.<name>` | `cfg.dispatch.initial_radius_km` |
| Permission | `perm.<module>.<resource>.<action>` | `perm.trips.trip.cancel` |
| Notification | `ntf.<event>` | `ntf.driver_arrived_rider` |

- `[proposed]` The module in a permission is one of the nine modules in lower case.
- `[proposed]` The last word of a setting name is its unit when it has one: `_s`, `_min`, `_h`, `_days`, `_m`, `_km`, `_pct`.
- `[proposed]` A notification event ends with its recipient: `_rider`, `_driver`, `_user` (either app), `_staff`. The one exception is `ntf.otp_code`, which goes to a phone number that may have no account yet.

## 13. Logs and personal data

- `[decided]` Phone numbers and names are masked in logs, and no external log service is used.
- `[proposed]` A phone number shows its first five characters and its last two: `+9639*****12`. A name shows only its first letter.
- `[proposed]` Verification codes, trip codes, tokens, passwords, card data, message texts and coordinates are never written to a log.
- `[proposed]` The text of a search and the places of a request for a route are in no log: not of the server, not of the route service, not of the search service, and not of the reverse proxy. The text of a search is stored nowhere.
- `[proposed]` An estimate holds two places of a person and the way between them. None of them is in a log, in the text of an error, in an event or in the audit log. The server deletes an estimate 60 minutes after its end.
- `[proposed]` The module Dispatch stores no place and no name. It asks the module Trips for the two points each time that it needs them, and a driver sees them only while his offer is open and in time, or while he holds the trip.
- `[proposed]` A trip holds two places of a person and the way between them, and its first answer is kept with them for the hours of `cfg.security.idempotency_ttl_h`. No place, no line and no trip code is in a log, in the text of an error, in an event or in the audit log. The text of a reason stands in the trip event, and for an act of staff in the entry of the audit log too. It stands nowhere else.
- `[proposed]` A trip code stands encrypted in one table until its trip has ended, and nowhere as a text that somebody can read. It is in the answer of a trip for its rider, in the SMS, and in what a staff member with the permission opens. No answer for a driver, no kept answer, no push and no list of notifications holds one.
- `[proposed]` The other party of a trip sees a first name and never a whole one. The first name of a driver stands in the trip and in its invoice, and the one of a rider is asked at each reading. Both are in the answers of a trip and in the text of a notification, and nowhere else.
- `[proposed]` The number of the other party of a trip is asked from the module Identity at each reading, and stands in that answer alone. The module Trips keeps none: no table, no kept answer, no event, no entry of the audit log and no log line has one.
- `[proposed]` The comment of a rating stands in its row and in the answer to its rider.
- `[proposed]` After the deletion of an account its name and its number stand nowhere any more. The number fingerprint and the number key are in no log, in no text of an error, in no event and in no answer.
- `[proposed]` A location of a driver is where a person is. It stands in the table of the locations, in the fast store, in the answer of a trip for its rider, and in `DriverLocationUpdated`, which is stored nowhere. It is in no log, in no text of an error, in no event of section 3 and in no entry of the audit log. The fast store writes no command into its log and nothing to a disk.
- `[proposed]` The trace of a ride and a track are many such places. They stand in the points and in the tracks of the module Tracking, in the question to the route service, and in the answer for staff with `perm.tracking.track.view`. They are in no log, in no text of an error, in no event, in no message of the channel, in no entry of the audit log, in no kept answer and in no record of a compaction.
- `[proposed]` The text of a notification says what a person does and when. It stands in the table of the notifications, in the list of its person, in the push and in an SMS. It is in no log, in no text of an error, in no event, in no message of the channel and in no entry of the audit log. Two things are allowed: the text of `TripNeedsAttention`, because it names nobody, and the texts that staff write, in their audit entry. A text with a code is stored nowhere.
- `[proposed]` A push passes through a service outside Syria, and a locked phone shows it to everybody. It holds no name, no phone number, no place and no code. A name that stands in the text of the list is left out there.
- `[proposed]` A push token stands in one table of the module Identity and in the question to its push service, and nowhere else. The server writes no line about that question.
- `[proposed]` The reverse proxy writes no line for a request (section 18). So no log joins the address of a client with what the client asked.
- `[proposed]` Every request has a `traceId` that connects the error, the log lines and the audit record.

## 14. Pages of the panel

- `[proposed]` Every page is in the module `Admin`. The module that owns the data does the work behind an interface of `Taxi.Shared`.
- `[decided]` Every page and every action has its permission, and the server checks it at every request. `[proposed]` The service that does the work checks it again. The few pages that need no permission are in one list in the code, and a page that names nothing stays closed.
- `[proposed]` A `GET` changes nothing and shows no secret. Everything that changes something is a form with a token against forged requests, and nothing switches that check off. After a change the browser is sent to another page with 303.
- `[proposed]` Every text is in both languages, in one file per language. Arabic runs from right to left, English from left to right, and the switch is on every page. The account of the staff member keeps the choice.
- `[proposed]` **The list of a kind of record** is `GET /admin/<records>`, the empty form is `/new`, one record is `/{id}`, its flag is `/{id}/active`, and the question before a deletion is `/{id}/delete`. A list says how many records match and which page it shows. It tells "no record yet" from "nothing matches", and its order is fixed.
- `[proposed]` **A form** that is refused comes back with 400, with everything that was typed, and marks each wrong field with words. A stale save comes back with 409 and the newer values, and the next save from that page works. A change ends at the list, with 303 and `?done=added`, `changed` or `removed` in the address, from which the list takes its words. No cookie carries them.
- `[proposed]` **A deletion** asks on a page of its own. A record that something uses stays, the page says what uses it, and offers to switch the record off when it has a flag.
- `[proposed]` **Who may see and not change** gets the values as a text, and no form, no button and no field.
- `[proposed]` **A record with states** has a page of its own before each step to another state, `/{id}/<step>`, with what the step needs to know. After the step the list says so. In a state in which nobody can change the record, everybody gets the values as a text, a change that comes all the same is refused with 409 and changes nothing, and the page of a step that is not possible leads to the record.
- `[proposed]` Two names are the same when they differ only in upper and lower case, in the number of spaces between two words, in signs of direction, in the marks of the vowels, in the forms of the Arabic letters that PLAN-11 joins, or in the form of the digits. Every other sign counts. Of a plate only the letters and the digits count.
- `[proposed]` A name that a person typed keeps its own direction on the page. Without an English name the Arabic one is shown.
- `[proposed]` **A page with a drawing** has a field with the corners, and the drawing on the map follows it. One corner stands in a line, the latitude and then the longitude, each with at most six decimals, with a comma, an Arabic comma or a space between them. The form sends the field alone, so it works without the script. The server decides whether a border is right. The script may show a hint, and it holds no form back.
- `[proposed]` A page loads nothing from another site, except the map of section 16. The headers of the answer forbid it, forbid a script inside the page, forbid that another site shows the page in a frame, and keep the page out of every cache.
- `[proposed]` The panel has two content policies. A page without a map loads a style of this server and nothing else, no script either. A page with a map carries a mark in the code, and may besides that run scripts of this server, ask the map service, and show pictures that the library makes itself. A form with a map that comes back with 400 or 409 keeps the second one, or its map would be gone at the moment of the refusal. An error page and a redirect always have the first one.
- `[proposed]` A script of the panel is a file of this server. No page holds the text of a script or of a style, or a handler of an event. Its values stand in attributes of the page. The library of the map stands unchanged in the repository, with its version, its hashes and its licence. The address of such a file has its version or its hash, so a browser may keep it.
- `[proposed]` A page that needs a script says so by itself when the script does not run, and its fields and forms still work.
- `[decided]` A password and a code are typed into hidden fields without automatic completion and without keyboard memory, and no button shows them. `[proposed]` The same holds for a recovery code.
- `[proposed]` A failure has a page of the panel with the texts of its code and the trace number, in place of the JSON of the interface.

## 15. The two apps

- `[proposed]` The apps speak to this server, to the map service of section 16 for the map, and to nothing else: no analytics, no crash service, no font and no picture from another site. The server's address comes from the build. Only a debug build may speak without TLS, and a release build without a right address does not start.
- `[proposed]` A `GET` without an answer is repeated at most twice, after 0.5 and 1.5 seconds. No other method is repeated by itself, except a location batch. The time limits are 10 seconds for the connection, 15 for sending and 20 for the answer.
- `[proposed]` `identity.session_expired` leads to one refresh and one repetition of the request, without a word to the person. Requests that fail at one moment share the refresh. The new tokens are stored before they are used. A refused refresh ends the session.
- `[proposed]` A request that was limited is not sent again before the time of `Retry-After`.
- `[proposed]` The driver app sends the locations in batches of at most `cfg.tracking.batch_max_points`, the oldest points first, one batch after the other. A point leaves the queue on the phone when the server has taken it, or when it is older than `cfg.tracking.queue_max_h`. Without a yes of the server the app sends the batch again, with pauses that grow up to 30 seconds and differ from phone to phone.
- `[proposed]` The queue of the locations belongs to one session. A sign-out tries once to send what waits, and every end of a session empties the queue.
- `[proposed]` The account holds the language. A choice before the sign-in goes to the account after it. Without a choice the app takes the language of the account. The language of the phone is never asked, and Arabic is the first one.
- `[proposed]` Tokens and the device identifier are in the secure store of the phone only. The verification code, the phone number and the name are never stored there or elsewhere on the phone. None of them reaches the log of the phone in any build, and no coordinate does. A coordinate of the driver is on the phone in the queue and nowhere else. The apps are closed to the backup and to the copy to a new phone.
- `[proposed]` After the deletion of an account the phone keeps nothing of it: the tokens, the device identifier and a choice of the language that was not sent are gone. The app asks the server for no sign-out, because the sessions ended with the account.
- `[proposed]` Every text for a person is in the ARB files, with the same keys in both languages. A number shows Western digits. A phone number, a code and a trace number are written from left to right inside an Arabic text.
- `[proposed]` The map asks for no location and shows none by itself. A screen that knows a position gives it to the map. The map library writes nothing into the log of the phone, because it would name the tiles that it could not load, and a tile is a place.
- `[proposed]` The rider app reads the location of the phone only while the main map, the search or the pin is in front. It asks the person after a press of the button for it, and never for the location in the background. The location leaves the phone as the position of a question to this server alone.
- `[proposed]` The rider app stores no place, no text of a search, no result, no description of a saved address and no own location, and writes none of them into the log of the phone. The trip points live in its memory and go with the sign-out. The saved addresses are read from the server each time.
- `[proposed]` **The clock of the phone decides nothing.** An app compares a moment that the server named with the time of the server: the clock of the phone and the difference that the header `Date` of the newest answer showed. An answer without the header, or one that did not come from this server, changes nothing, and before the first answer the phone is believed. The difference is right to a few seconds, and the server stays the judge. A length of time that the server names in seconds is counted from the arrival of its answer.
- `[proposed]` The rider app makes one key for one press of the button that requests a trip (section 7). A try after a request without an answer sends the same key with the same body. Another point, another service type or another estimate ends the key. The app requests no trip by itself, and none with an estimate that has ended or that the screen does not show.
- `[proposed]` The rider app stores no estimate, no trip, no key of a request and no amount, and writes neither a place nor a line of a route into the log of the phone. After a start it asks `GET /trips/current`. The state of a trip comes from the server alone.
- `[proposed]` The rider app has the number of the driver, the trip code, the place of the driver and the comment of a rating in its memory, and nowhere else on the phone: in no store and in no log. The number and the code are what the newest answer of the trip has, and go with it. The place goes with the last state that shows it. The number reaches the phone app of the device by a press, and is not written on the screen.
- `[proposed]` While a driver is on the way, and in the ride, the rider app asks `GET /maps/route` from the place of the driver to the next point of the trip: at most once in 15 seconds, after a move of more than 50 metres, and only while the place of the trip is in sight.
- `[proposed]` An amount has its digits in groups of three, separated by a comma, and the name of its currency behind it. It has two decimals when it is not whole. An app makes it from the text of the server and never through a float. A distance is in metres below one kilometre, and in kilometres with one decimal from there on. The duration of a route has whole minutes, and one at least.
- `[proposed]` The rider app asks one question for a text that a person types, 300 ms after the last letter, and one for the name of a point, 400 ms after the map came to rest. Only the answer to the newest question is shown.
- `[proposed]` A failure that the app does not know shows the trace number, so that the support can find it.
- `[proposed]` Every permission of an app is in `apps/permissions.json` with its reason. A build with another one fails.

## 16. The map service

- `[proposed]` A client knows one address of the map: the style of its language, `<map service>/style/taxi-ar` or `<map service>/style/taxi-en`. The address of the service is a value of the environment. On a developer's computer it is `http://localhost:3200`. Elsewhere it is `/tiles` of the public address, so a client speaks to one name alone.
- `[proposed]` The server has the address of the map service and the first view of a map in its configuration, and does not start without them. The apps get both in `map` of `GET /public/app-config`: `address`, `firstPlace` and `firstZoom`. The panel takes the same two values. They are values of the environment and no settings of the staff. While a zone is active, the place is the middle of the active zones in place of the one of the configuration, and the zoom stays. A larger zone counts more. A change of a zone is in the answer within one minute.
- `[proposed]` An app takes the address only when it is whole, and only a debug build takes one without TLS. Without an address the app says that the map cannot be shown, and everything else works.
- `[proposed]` The style names everything else as a whole address: the description of the tiles at `<map service>/<build>`, and the glyphs at `<map service>/font/<font>/<range>`. The description names the tiles, `<map service>/<build>/{z}/{x}/{y}`, and carries the credit line. A client builds none of these addresses itself and stores none of them, because each exchange of the build changes them.
- `[proposed]` A style is asked for again each time, `Cache-Control: must-revalidate`. A description may be kept for one hour, and tiles and glyphs for 30 days, because the name of a build is never used twice.
- `[proposed]` The two styles differ in the names that they show, and in nothing else. A name that is missing in the language of the style is shown as the map data have it.
- `[proposed]` The layers of a style that write a name stand last, and their names begin with `name-`. What a client draws itself, such as the line of a route, goes below the first of them. A client names no other layer of the style.
- `[proposed]` The map is public data. The service asks for no sign-in, and a request to it carries no token and nothing about a person.

## 17. Places and routes

- `[proposed]` The apps ask the server alone. The route service and the search service have no address that a client knows (N-16).

| Path | Query | Answer |
| --- | --- | --- |
| `GET /maps/search` | `q` with at most 100 characters. `lat` with `lng`, or neither | `items` and `complete`. An item has `name`, `description` and `place` |
| `GET /maps/reverse` | `lat`, `lng` | `name`, `description` and `complete` |
| `GET /maps/route` | `fromLat`, `fromLng`, `toLat`, `toLng` | `distanceMetres`, `durationSeconds` and `line` |

A rider gets a route with the fares of it from one path. Its two places stand in the body, so they are in no address:

| Path | Body | Answer |
| --- | --- | --- |
| `POST /catalog/estimates` | `pickup` and `dropoff`, each with `lat` and `lng` | `distanceMetres`, `durationSeconds`, `line`, `endsAt` and `items`. An item has `id`, `serviceTypeId`, `name`, `capacity` and `fare`, which has `amount` and `currency` |

- `[proposed]` The items have the order of the service types, and all of them end at `endsAt`. An empty list is an answer: no type is offered at the pickup point. It is not stored.
- `[proposed]` The steps are asked in this order, and the first one that fails gives the answer: the body with a distance of at least 50 metres between the two places, the limit of the rider, `catalog.outside_service_area` for the pickup point, and the route.
- `[proposed]` An answer whose `complete` is false came without the search service. It has what the server knows by itself: the entries of the places table. It is a success and no error, and the app says that the search is not available.
- `[proposed]` `name` and `description` are texts for a person, in the language of the request when the data have it. `description` says where the place is: the street, the quarter, the town and the governorate. What is not known is left out of the answer.
- `[proposed]` The items stand in the order in which the app shows them. An empty list is an answer.
- `[proposed]` A text with fewer letters and digits than `cfg.maps.search_min_chars` gets an empty list.
- `[proposed]` A `line` is one text, an encoded polyline with six decimals, from the start to the end. A reader that expects five decimals gets places that are ten times too large.
- `[proposed]` A distance is in whole metres and a duration in whole seconds, both rounded up. The duration knows no traffic.
- `[proposed]` The server asks the route service for the way of a trace too, when a ride ends. No app has a path for it, and no answer has its line.
- `[proposed]` A route that does not exist is `catalog.route_not_found`: no road connects the places, or one of them is more than 1,000 metres from every road. While the route service is down the answer is `common.temporarily_unavailable`.

## 18. The environments

- `[decided]` There are three: `Development` on the computer of a developer, the test environment, and production. The last two run the same containers on a host of the company. `[proposed]` The test environment has the name `Staging` inside the system, and production `Production`.
- `[proposed]` Every request from outside goes through the reverse proxy. It is the only container with a public port. The paths below are public, and every other one is 404:

| Path | Goes to | For |
| --- | --- | --- |
| `/api/v1/…` | The server | The apps |
| `/hubs/…` | The server, as WebSockets | The apps and the panel |
| `/admin/…` | The server | The staff |
| `/tiles/style/…`, `/tiles/font/…`, `/tiles/<build>`, `/tiles/<build>/{z}/{x}/{y}` | The map service, with `GET` and `HEAD` | The apps and the panel |
| `/dev/sms` | The server, after a password (D-232) | The team, in the test environment alone |

- `[proposed]` TLS 1.2 is the oldest version. On a host of its own, port 80 only leads to port 443.
- `[proposed]` **On a shared host** ours stands beside a neighbour, and the same paths are behind port 8443. Port 443 is the neighbour's. Port 80 is the plain port: it answers the proof of the authority of certificates, every other request ends without an answer, and with a certificate from files it is closed.
- `[proposed]` The public address of an environment is `https://` with a public name or an address of IPv4, and with the port where it is not 443. Apps, links, the map service and the hubs have that one address. With an address the certificate lives about six days and is renewed by itself. The server then hears the name `environment.internal` from the proxy (D-310).
- `[proposed]` On a shared host no step of ours changes, asks or names a thing of the neighbour. A picture before and after every step shows it, and a fence reads each release before it starts. Together the containers of ours may take 3 cores, 3.5 GB of memory and 10 GB of disk, and leave 10 GB of the disk free.
- `[proposed]` The proxy counts these requests per address of a connection, in a window that slides. The next one gets 429:

| What | Number |
| --- | --- |
| `POST /auth/otp/request` and `POST /auth/account-deletion/code` together (D-231, D-540) | 30 in 10 minutes |
| New connections to `/hubs/…` (D-234) | 300 in a minute |
| `POST` to the sign-in and to the setup of the panel | 60 in 10 minutes |
| `/dev/sms` | 120 in a minute |

- `[proposed]` A body has at most 1 MiB. The next plan that needs more raises it for its path alone.
- `[proposed]` What the proxy answers by itself under `/api/` and `/hubs/` is a problem document of section 5, in the language of the request: `common.not_found`, `common.payload_too_large`, `common.rate_limited` and `common.temporarily_unavailable`. The last two have `Retry-After`. Its `traceId` is a number of the proxy, and no log has it. Under `/admin/` it is a short page in both languages.
- `[proposed]` The proxy compresses the files of the panel below `/admin/files/` with gzip, and no other answer of the server (D-331).
- `[proposed]` The proxy writes no line for a request. Its log has its start, its certificates, and whether a service behind it answers.
- `[proposed]` The server takes the address of the client, the scheme and the host from the proxy of its environment alone, and from one hop. It answers under the public name of its environment and under no other one. `Development` believes nobody.
- `[proposed]` The version of the server is the start of the hash of its commit. `/health` has it, inside the environment only.
- `[proposed]` The fast store holds the newest places of the drivers and carries the messages of the channel. It holds nothing that cannot be built again from the database, and has no volume. Its password is made on the host by `setup`. The server reads it from a file, and the store gets its hash alone. Each environment has names of its own in it.
- `[proposed]` A server in the test environment or in production does not start without the address of a fast store. It starts and works while the store is away, and says 503 at `/health/ready` until it is back.
- `[proposed]` The route service, the search service, the database, the fast store and the registry of the images have no way in from outside, and none of the services has a way out. The proxy has one, for its certificate and for the two questions below.
- `[proposed]` The server asks the push service through the proxy, at an address inside the environment. The proxy passes two questions on, each to its one name outside: the one for an access token, and the one that hands a push over. It refuses every other path, method and name there, looks whether the other side has a certificate for that name, and writes no line about a question.
- `[proposed]` The key of the push service is a secret of the host. A person brings it with a command (D-475). Without a key the test environment keeps the pushes in its test provider, and production sends none. Everything else works.
