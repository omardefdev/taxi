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

1. T-03 creates the code. The server sends `ntf.trip_code_rider` by SMS. The channel tells the app that the trip has changed, without the code.
2. The rider app reads the trip and shows the code with the driver's first name and the plate.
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
- **BR-5** [proposed] — After `cfg.trip.code_max_attempts` wrong attempts, the confirmation is locked until staff issue a new code. The attempts count for one code, so a new one has all of them.
- **BR-6** — The code becomes invalid at T-06 and at T-09, and when staff issue a new one.
- **BR-7** [proposed] — The driver may ask for the code before the rider sits in the vehicle, but the server accepts it only after T-05.
- **BR-8** [proposed] — When staff open or issue a code, the audit log records it without the code itself.
- **BR-9** — The code never appears in a push text or a log.

## 6. Data

- `Trip`: how many digits its code has and how many attempts each code gets, from the settings at the request.
- `TripCode`: a row for each code of a trip, with the encrypted digits, the attempts that are left, when it was made and by which staff member, when it ended, and the state of its SMS. BUILD-PLAN lists the code as a field of the trip.

## 7. Interfaces

- `POST /trips/{id}/start` with the code
- `GET /trips/{id}` returns the code to the rider only
- `/admin/trips/{id}` shows the code to staff with the permission, after a click

PLAN-16 built the first path, and PLAN-20 the codes behind it, at the server. This completes AC-2 to AC-6, AC-8 and AC-9 there, and AC-1 up to the screen. How it works:

- **The code.** It is made in the transaction of T-03, and it differs from the code of every other open trip and from every earlier code of its own trip. It counts in `Accepted` and `Arrived`. The state is checked before the code, which serves AC-3.
- **Where it stands.** `trips.trip_codes` holds it encrypted with the key ring of the server, and the trip is a part of the key. A copy of the database alone shows no code. When the trip has ended, the encrypted digits are gone too. What stays is when the code was made, who issued it, how many attempts were left, and what became of its SMS.
- **The rider** reads `code` in `GET /trips/{id}` while it counts. The driver gets `codeEntry` in `Arrived`, with `length` and `attemptsLeft`, and never the digits.
- **An attempt.** Digits count in both forms, and spaces around them do not count. A text that can be no code of the trip is `common.validation_failed` and costs nothing. A wrong code is `trips.code_wrong` with `attemptsLeft`. The attempt is stored although the request is refused, and requests of one moment are compared one after the other.
- **The lock.** After the last attempt every code is refused with `trips.code_locked`. Staff hear of it once, through `trips.trip.attention_needed.v1` with the reason `CodeLocked`. A trip whose code is not there or cannot be opened counts as locked too.
- **The SMS** goes out once for each code, right after the transaction, and it is noted before. The code itself says what became of it: `Waiting`, `Sending`, `Taken`, `Impossible` or `Failed`. A provider that fails or needs more than 10 seconds holds nothing back.
- **Staff** have two acts in `IStaffTrips`, both with the permission of section 8: to read the code, and to issue a new one. The entries are `trips.trip_code.opened` and `trips.trip_code.renewed`, and none holds a code. A new code can be issued whether the old one is locked or not. Both apps hear `TripCodeRenewed` and read the trip again.

**In the rider app PLAN-25 built the code on the screen,** which completes AC-1, and AC-6 for the rider. In `Accepted` and `Arrived` the place of the trip shows it in the largest digits of the app, from left to right, and it stays in sight while the rest of the sheet scrolls. After `TripCodeRenewed` and after a second driver accepted, the new one stands there. A trip whose code nobody can read says so, with the button for help. The app has the code in the last answer of the trip and nowhere else: in no store and in no log (BR-9). `Q-198` asks about a picture that the phone takes of the screen.

Still to come: PLAN-29 takes it from the driver, PLAN-32 builds the page of staff with AC-7, and PLAN-37 brings the provider and a second one behind it.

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
