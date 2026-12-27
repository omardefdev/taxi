# C-05 — Trip code by SMS, confirmed by the driver

| Field | Value |
| --- | --- |
| ID | C-05 |
| Arabic name | رمز الرحلة: يُرسل إلى الزبون برسالة نصية ويؤكده السائق |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Trips, Messaging |
| Plans | 20, 29 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the trip lifecycle and compliance |
| Status | Proposed |

## 1. Summary

Each accepted trip has a code. The rider gets it by SMS and sees it in the app, tells it to the driver at the pickup point, and the driver types it to start the trip. So the right rider gets into the right vehicle.

## 2. Actors and preconditions

- Rider and driver of a trip that was accepted (T-03).
- The SMS service works or its fallback does (C-16).

## 3. Main flow

1. T-03 creates the code. The server sends `ntf.trip_code_rider` by SMS and through the realtime channel.
2. The rider app shows the code with the driver's name and the plate.
3. The driver arrives (T-05) and asks for the code.
4. The driver types the code. The server compares it, the trip starts (T-06), and the rider gets `ntf.trip_started_rider`.

## 4. Alternate and failure flows

- The SMS does not arrive: the code is in the app. The trip does not wait for the SMS.
- The rider has neither the SMS nor the app at hand: they call the company, and staff read the code to them after checking the phone number.
- Wrong code: the app says so and shows how many attempts are left.
- Too many wrong codes: the driver app shows the support phone number. Staff issue a new code.
- The driver cancels: the code becomes invalid. The next acceptance creates a new one.

## 5. Business rules

- **BR-1** — Every accepted trip has its own code, sent to the rider by SMS and shown in the rider app.
- **BR-2** [proposed] — The code has `cfg.trip.code_length` random digits and is different from the code of every other open trip.
- **BR-3** — The trip starts only after the driver confirmed the code in `Arrived`.
- **BR-4** — The driver app never receives the code from the server. Only the rider can give it.
- **BR-5** [proposed] — After `cfg.trip.code_max_attempts` wrong attempts, the confirmation is locked until staff issue a new code.
- **BR-6** — The code becomes invalid at T-06 and at T-09.
- **BR-7** [proposed] — The driver may ask for the code before the rider sits in the vehicle, but the server accepts it only after T-05.
- **BR-8** [proposed] — When staff open or issue a code, the audit log records it without the code itself.
- **BR-9** — The code never appears in a push text or a log.

## 6. Data

- `Trip`: trip code. The number of wrong attempts is a field that BUILD-PLAN does not list.

## 7. Interfaces

- `POST /trips/{id}/start` with the code
- `GET /trips/{id}` returns the code to the rider only
- `/admin/trips/{id}` shows the code to staff with the permission, after a click

PLAN-16 built the first path with its place for the code. The state is checked before the code, which serves AC-3, and a wrong code is `trips.code_wrong`. One question inside the module Trips, `ITripCodes`, asks whether a code is the one of the trip. It says no to every code until PLAN-20 builds the codes, with the attempts and the lock.

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`.
- Staff: `perm.trips.trip_code.view`.

## 9. Settings

- `cfg.trip.code_length`, `cfg.trip.code_max_attempts`, `cfg.messaging.sms_events`

## 10. Acceptance criteria

- **C-05/AC-1** — Given a driver accepts a trip, when T-03 is done, then one SMS with a code of 4 digits, the driver's name and the plate goes to the rider, and the app shows the same code.
- **C-05/AC-2** — Given a trip in `Arrived`, when the driver types the correct code, then the trip is in `InProgress`.
- **C-05/AC-3** — Given a trip in `Accepted`, when the driver sends the correct code, then the answer is `trips.invalid_transition`.
- **C-05/AC-4** — Given 5 wrong attempts, when the driver types the correct code, then it is refused and the trip stays in `Arrived`.
- **C-05/AC-5** — Given all answers of the server to the driver app during a trip, when they are searched for the code, then it is not found.
- **C-05/AC-6** — Given a trip whose driver cancelled, when a second driver accepts, then the rider gets a new code and the old one no longer works.
- **C-05/AC-7** — Given an accountant, when they open a trip page, then the code cannot be shown.
- **C-05/AC-8** — Given the SMS provider fails, when a driver accepts, then the rider sees the code in the app and can start the trip with it.
- **C-05/AC-9** — Given a code that is locked after 5 wrong attempts, when staff issue a new code and the driver types it, then the trip is in `InProgress`.

## 11. Out of scope

- Reading the code with a camera. The apps may not use the camera.
- A start without a code.

## 12. Open questions

- `Q-32` confirms the length of the code, the attempts and the help from staff.
