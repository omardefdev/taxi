# PLAN-25 — The rider: the trip with a driver, the cancellation, the cash payment and the rating

| | |
| --- | --- |
| Wave | 1 (The first release). Its twelfth plan, and the fourth one of the rider app |
| Depends on | PLAN-17 (the place of the driver), PLAN-20 (the trip code, the invoice and the rating at the server), PLAN-21 (the final fare of the driven way) and PLAN-24 (the place of the trip, the open trip that the app follows, and the time of the server). It starts from `main` at `6e59075`, the merge of PLAN-24 |
| Unblocks | PLAN-26 (the history with the invoice and with a rating that was left out, and the screen of the notifications), PLAN-29 (the driver app calls the rider with the number that this plan gives it), PLAN-32 (the trips in the panel), PLAN-43 (the load of the places and of the routes), PLAN-44 (a trip on a real phone) and PLAN-45 (R-21 in the licensing file) |
| Form | Build phase: code and tests, at the server and in the rider app. The proof is the pipeline on the owner's computer, the checks of the request, tests of the server under two cultures, widget tests with a played server, a played channel and a played map, and a trial in which the state of the rider app goes through a whole trip at a running server. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2027-01-01 |
| Execution prompt | `docs/plans/execution/PLAN-25-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-24 a rider requests a trip and waits for a driver. When a driver accepts, the place of the trip shows the state in words and nothing else. The server has the rest since PLAN-17, PLAN-20 and PLAN-21: where the driver is, the trip code, the final fare and the rating. No screen shows any of it.

With this plan the rider sees the trip to its end. After the acceptance the place of the trip shows the driver with his first name and his average, the vehicle with its plate and its colour, the trip code that the rider tells the driver, the vehicle on the map with the time until it arrives, and the buttons that call the driver and that cancel. A cancellation asks for its reason, in the search too. At the end of the ride the place shows the final fare beside the estimate, and says that the rider pays the driver in cash. After the payment the rider rates the ride.

The server gets two things for it. **Each party of a trip reads the phone number of the other one while a driver holds the trip, and at no other time.** The rider calls the driver with it here, and the driver app gets its button in PLAN-29. And the rider app receives the setting that says after how many seconds without a new place the signal of a driver counts as lost.

Two rules of PLAN-24 carry this plan too. **The server decides, and the screen follows:** the state, the code, the fare and the place of the driver come from the server alone. **The clock of a phone decides nothing:** the age of a place is counted in the time of the server.

Not built here: the history of the trips, the invoice as a page, and the screen of the notifications. PLAN-26 builds them. No screen of the driver is built either.

After the merge the agent brings the test environment of the owner to this state (§3.18), so that the owner runs no command. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «دورة حياة الرحلة», «الإسناد والتتبع اللحظي», «تطبيقا Flutter» with the screens of the rider, and rows 7, 9 and 11 of its parity matrix |
| `docs/plans/ROADMAP.md` | The row of PLAN-25, and the rows of PLAN-26, PLAN-29, PLAN-30, PLAN-32, PLAN-43, PLAN-44 and PLAN-45 |
| `docs/spec/features/F-07-live-tracking.md`, `F-09-cash-payment.md`, `F-11-driver-rating.md` | The whole of each: the place of the driver with its age and the call, the payment that the driver confirms, and the rating with its window |
| `docs/spec/features/F-05-trip-request.md`, `F-08-driver-trip-control.md` | What a rider may cancel, and what the driver does at each step of the trip |
| `docs/spec/capabilities/C-05-trip-code.md`, `C-15-final-fare.md`, `C-01-arabic-first-ui.md`, `C-12-remote-config.md` | The code that only the rider reads, the final fare with its parts beside the estimate, a number on a screen, and what an app reads of the settings |
| `docs/spec/05-trip-lifecycle.md` | T-03 and T-05 to T-09, the table of who may cancel in which state, and the reasons with their words |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md`, `08-screens.md`, `09-non-functional.md`, `10-compliance.md`, `11-open-questions.md` | The words of a trip and of an amount. Sections 2, 4, 5, 6, 15 and 17 of the conventions. RL-3, RL-4 and RL-5. The rows `cfg.tracking.signal_lost_s`, `cfg.trip.rating_window_h` and `cfg.app.support_phone`. The notifications of a rider. S-R-09, S-R-10 and S-R-11. N-08. R-07 and R-21. `Q-36`, `Q-109`, `Q-187` and `Q-190` |
| `docs/DECISIONS.md` | D-037, D-259, D-480, D-482, D-552 to D-554, and D-581 to D-607, above all D-581, D-582, D-593, D-594, D-597 and D-599 |
| `docs/dev/README.md`, `reports/plan24-final-report.md`, `reports/plan20-final-report.md`, `reports/plan17-final-report.md`, `reports/plan21-final-report.md` | Sections 2 to 11 of the guide. What each of the plans tells this one |
| `api/openapi.v1.json`, `api/realtime.v1.json` | The answer of a trip, the rating, the route, and the three events of a trip for a rider |
| `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Identity`, `src/Taxi.Shared` | What a party sees of a trip in each state, the settings of the places, and how a module asks for the first name and the number of an account |
| `apps/rider`, `packages/core`, `packages/ui`, `packages/maps` | The place of the trip, the open trip that the app follows, the time of the server, the forms of the numbers, the button that calls, the marker of a vehicle, and the played parts |
| `tools/live_trial.py`, `apps/rider/tool`, `packages/core/tool` | The trials `trip` and `waiting`, and how a trial drives the state of an app |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `6e59075`: the merge of PLAN-24. Its tree is clean. Gate G0 is open.
- GitHub gives machines. The request of PLAN-24 was merged with green checks at its first run: the parts of the job `server` took 222, 714 and 689 seconds, the job `apps` 301 and the job `deploy` 237. That run used about 40 minutes of the owner's account.
- **The test environment runs `6e590755fe5d`, the merge of PLAN-24,** since 2027-01-01. The agent of that plan released it there when the owner asked for it after the merge: the message that started the agent had not named the environment. The server was away for 17.9 seconds, and the trials `apps`, `sending`, `notifications`, `trip` and `waiting` passed there.
- The answer of a trip gives a rider, while a driver holds the trip: `driver` with the first name and the average, which is null before the fifth rating, and `vehicle` with the plate, the name of its type, its colour as one of twelve names, the name of the colour in the language of the question, and the mark, which may be missing. In `Accepted` and `Arrived` it has `code`, which is null when nobody can read the code. In `Accepted`, `Arrived` and `InProgress` it has `driverPlace` with a place and its moment, and no direction. From the end of the ride it has `finalFare` with the total, five parts that add up to it, the metres and the seconds. A completed trip has `collectedCash`, `invoiceNumber`, and `rating` or `ratingOpenUntil`.
- **No answer has a phone number.** The driver reads the first name of the rider, and the rider the first name of the driver. RL-3 and RL-4 give each the number of the other one from `Accepted` until the trip leaves `AwaitingPayment`, R-21 asks for it, and `Q-36` asks the company. The module Identity gives another module the first name of an account, and gives the module Messaging its number.
- A rider hears three events of a trip: `TripStatusChanged` and `TripCodeRenewed`, each with the `sequence` of the trip, and `DriverLocationUpdated` with a place, a direction that may be null, and a moment. The `sequence` of that one is its moment in microseconds, and no version of the trip. `NotificationCreated` names a trip too.
- **The rider app reads the trip again at every event that names it:** at every place of the driver and at every notification. PLAN-24 built it so, when the place of the trip showed no driver.
- `cfg.tracking.signal_lost_s` stands in the settings file with 30 seconds and without limits. No code declares it, and no app receives it. `cfg.trip.rating_window_h` is 72, and the answer of a trip says until when a rating is possible.
- `GET /maps/route` gives a rider the distance, the duration and the line of the way by car between two places. The duration knows no traffic.
- `POST /trips/{id}/cancel` takes one of five reasons of a rider, and `rider_other` needs a text of one line with 1 to 200 characters. A rider may cancel in `Searching`, `Accepted` and `Arrived`, and every other state answers `trips.invalid_transition`. No cancellation has a fee.
- `POST /trips/{id}/rating` takes 1 to 5 stars, each of four criteria at most once as good or not good, and a comment of one line with at most 500 characters. It answers with the trip and its rating, and refuses with `trips.rating_closed` and `trips.already_rated`. Nobody changes a rating.
- In the rider app `TripScreen` is the place of the trip, at `/trip`. It shows the wait, and from the acceptance on the state in words with `TripFacts`. `openTripProvider` follows one trip as a live value. The button that cancels in the search asks one question and sends `rider_changed_mind`.
- The apps have `serverTimeProvider` with the time of the server, `RunningTime` and `Countdown`, `amountText`, `distanceText` and `durationText`, the help button that opens the dialer with the support number, a marker of a vehicle that looks into a direction, and a sheet with a part that never scrolls.
- The played server moves a trip through every state. Its trip has no driver, no vehicle, no code, no place, no final fare and no rating, and it knows no rating.
- The core knows the codes of the estimate and of the request. `trips.rating_closed` and `trips.already_rated` are not among them.
- The trial `trip` makes one whole trip through the client of `packages/core`. The trial `waiting` drives the state of the rider app up to a cancellation in the search, and plays the driver. No trial shows the state of the rider app with a driver.
- The interface has 50 operations.
- On the owner's computer `python tools/ci.py all` passed at its first run in PLAN-24, in 1,376 seconds: `spec` 1, `server` 1,058, `apps` 180 and `deploy` 138. The stage `apk` took 121 seconds. The tool gives the tests of the server 8 processors by itself (D-605). One of four runs of the stage `server` failed there, in one test of PLAN-04 that missed a limit of 2 seconds while another project started, and it passed in every later run. 15,141 of the 16,384 ports of Windows were free after the stage.
- The stage `server` runs 2,828 tests for each culture, and the stage `apps` 1,085.
- The folders `C:\taxi-plan21` and `C:\taxi-plan22` stand on that computer: an agent may not remove a folder outside the repository. The scratch folder of PLAN-24 stood in `build/plan24` and is gone (D-606).
- Four questions stand before this plan, all open: `Q-36` of the company, and `Q-109`, `Q-187` and `Q-190` of the team.
- The job `secrets` reads the whole history (D-482).

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The number of the other party

- **While a driver holds a trip, the rider reads the phone number of the driver in the answer of the trip, and the driver reads the number of the rider** (RL-3, RL-4, F-07/BR-6, F-07/BR-7, R-21, D-037). A driver holds a trip in `Accepted`, `Arrived`, `InProgress` and `AwaitingPayment`. This is the default of `Q-36`.
- In every other state the answer has no number: in the search, also after a driver gave the trip back, in a cancelled trip and in a completed one. So the number goes at once when the trip is cancelled or goes back to the search.
- No other answer has a number: no list of past trips, no invoice, no offer and no notification (F-07/AC-8, RL-8).
- The number is the one of the account, in the form E.164. The module Trips asks the module Identity for it when it makes an answer, as it asks for a first name, and never inside a transaction.
- **The module Trips keeps no number:** it stands in no column of its tables, in no event, in no kept answer and in no audit entry, and in no log of the server.
- An account without a number that can be read gets no number in the answer, and the answer is no failure.
- The server builds both directions now, because it is one rule. The rider app uses its half here. The driver app shows nothing new, and PLAN-29 gives it the button.

### 3.2 The setting of a lost signal

- `cfg.tracking.signal_lost_s` says after how many seconds without a new place of the driver the rider app says so (F-07 section 4). The module Tracking declares it: 30, from 10 to 300 `[proposed]`.
- The rider app receives it, and the driver app does not. The server itself does not read it: what staff hear of a silent driver follows `cfg.trip.attention_no_signal_min`, as before.
- `packages/core` reads it with the default of the settings file.

### 3.3 What an event means for the trip that the app follows

| Event | What the rider app does |
| --- | --- |
| `TripStatusChanged` for the trip | It reads the trip again |
| `TripCodeRenewed` for the trip | It reads the trip again, and shows the new code |
| `DriverLocationUpdated` for the trip | It takes the place of the driver from the event itself. **It reads nothing** |
| `NotificationCreated` | Nothing in this plan. PLAN-26 shows the notifications |
| An event of a trip that the app does not follow | What PLAN-24 built: a change of a state makes it ask for the open trips |

- So one trip makes one reading for each change of its state or of its code, and none for a place.
- While the channel is away the trip is read every `cfg.app.poll_interval_s`, as before, and each answer has the newest place of the driver (F-07 section 4, N-08).

### 3.4 The place of the driver

- The place of the driver is the newest one that the app knows: of the last reading of the trip or of an event, whichever has the later moment. An older one never replaces a newer one.
- The app has it only in `Accepted`, `Arrived` and `InProgress` (RL-5, F-07/BR-4). With any other state it is gone from the memory.
- The vehicle on the map looks where its event says. Without a direction it looks where it moved last: from its place of before to its place of now, when they lie more than 10 metres apart `[proposed]`.
- **The age of a place is counted in the time of the server** (D-582).
- **A place of the driver is stored nowhere on the phone, and it is written into no log.**
- Before the first place the map shows no vehicle, and the sheet says that the place of the driver is not known yet.

### 3.5 The trip with a driver (S-R-09)

From the acceptance to the end of the ride the place of the trip shows S-R-09, «تتبع الرحلة ورمزها». The state in words is the name of the lifecycle, as before.

| State | The sheet | The map |
| --- | --- | --- |
| `Accepted` | «قبِل السائق», the arrival time (§3.8), the trip code (§3.6), the driver and the vehicle (§3.7), the buttons that call, cancel and ask for help, and what the rider asked for | The vehicle, the pickup point, the destination, and the way of the driver to the pickup point |
| `Arrived` | «وصل السائق», that the driver waits at the pickup point, the trip code first of all, the driver and the vehicle, and the same buttons | The vehicle and the pickup point |
| `InProgress` | «الرحلة جارية», the time that is left (§3.8), the driver and the vehicle, and the buttons that call and ask for help. **No code and no button that cancels** | The vehicle, the destination, and the way to it |

- What the rider asked for is the service type, the estimated fare with its name, and the number of the trip, as `TripFacts` shows them.
- The sheet keeps its limit of 60 percent of the screen. In `Accepted` and `Arrived` the trip code and the button that calls stay in sight while the rest scrolls `[proposed]`.
- The notices of PLAN-24 stay: the channel is late, no connection, and a reading that failed. The trip stays as it was read last.
- The way back leads to the home, which shows the link to the trip. The trip goes on.

### 3.6 The trip code on the screen

- In `Accepted` and `Arrived` the place shows the trip code, «رمز الرحلة», in large digits from left to right, with the sentence that the rider gives it to the driver when getting into the vehicle (C-05 section 3, C-05/AC-1).
- The code is what the answer of the trip has. The app makes none, keeps none after the state that shows it, and writes none into a log or a store (C-05/BR-9).
- After `TripCodeRenewed`, and after a second driver accepted, the place shows the new code (C-05/AC-6).
- When the answer has no code in these two states, the place says that the code cannot be shown and that the company helps, with the help button (C-05 section 4). The SMS has the code too, and the app does not read an SMS.
- From `InProgress` on the place has no code.

### 3.7 The driver, the vehicle and the call

- The driver shows his first name, and his average with one decimal. Before the fifth rating the answer has no average, and the place says «جديد» (F-11/BR-7, F-11/AC-2).
- The vehicle shows the name of its type, the name of its colour as the server sends it with a dot in that colour, its plate, and its mark when it has one (RL-4). The app has a colour for each of the twelve names, and no dot for a name that it does not know. This builds on `Q-109`.
- **The button «اتصال بالسائق» opens the phone app with the number of the driver** (F-07/BR-8). The system connects no call and records none. The button is there while the answer has a number.
- The number is not written on the screen `[proposed]`. When no phone app opens, a short message names the number, as the help button does.
- **The number is stored nowhere on the phone, and it is written into no log.**
- The help button calls `cfg.app.support_phone`, and is hidden while the setting is empty, as before.

### 3.8 The vehicle on the map, and the arrival time

- In `Accepted` the app asks the server for the way from the place of the driver to the pickup point, and in `InProgress` for the way to the destination, with `GET /maps/route`. In `Arrived` it asks nothing.
- **One question goes out in 15 seconds at most** (F-07/BR-5), and only while the place of the trip is on the screen and the app is in front, with a place that is not older than the setting of §3.2, and after the vehicle moved by more than 50 metres since the last question `[proposed]`.
- The answer gives the sheet the arrival time, «زمن الوصول», in `Accepted`, and the time that is left in `InProgress`, in minutes with the word "about", because the route service knows no traffic. It gives the map its line.
- Only the answer to the newest question shows. A question that fails shows no time, and before the ride no line. In the ride the planned line of the trip stays. None of it is a failure on the screen: the buttons work without a route.
- The map shows the vehicle and the next point of the trip whole, until the rider moves the map.

### 3.9 A signal that is lost

- When the newest place of the driver is older than `cfg.tracking.signal_lost_s`, in the time of the server, the place of the trip says so: the vehicle stays where it was seen last, and the sheet says since when, as a time that runs (F-07/AC-4).
- A new place ends it at once.
- The app asks for no route meanwhile, and the arrival time goes from the sheet.
- The trip goes on: every button works as before.

### 3.10 The cancellation with a reason (S-R-10)

- The button that cancels opens S-R-10, «إلغاء الرحلة», in `Searching`, `Accepted` and `Arrived`. It takes the place of the question of PLAN-24, in the search too. This is the default of `Q-187`.
- The rider chooses one reason with the words of the lifecycle. In the search three are offered `[proposed]`: `rider_changed_mind`, `rider_wrong_address` and `rider_other`. With a driver all five are offered.
- No reason is chosen at the beginning, and the button that confirms is off until one is. `rider_other` asks for a short text of one line, and the button is off until it has one.
- The screen names no fee: no cancellation has one.
- The answer "yes" sends `POST /trips/{id}/cancel` with the reason and the text.

| The answer | What the app does |
| --- | --- |
| 204 | It lets the trip go and shows the home, with the trip points as they were |
| `trips.invalid_transition` | The state "no longer possible": it says «لم يعد الإلغاء ممكناً», reads the trip again and shows what it is now |
| `common.validation_failed` | The words of the server at the text |
| A failure, or no connection | The notice of it. The trip stays as it is shown, and the rider can try again |

- **The app never shows a trip as cancelled before the server said so.**

### 3.11 The payment (S-R-11)

- In `AwaitingPayment` the place of the trip shows the first part of S-R-11, «الدفع والتقييم»:
  - the final fare, «الأجرة النهائية», with the name of its currency;
  - the estimated fare beside it (C-15/BR-5, C-15/AC-5);
  - the sentence «ادفع للسائق نقداً», in English "Pay the driver in cash" (F-09/AC-7);
  - the parts of the final fare: the flag-fall, the part of the distance with its metres, the part of the time with its duration, what the minimum adds, and the rounding (F-09 section 3). A part of the last two that is zero is not shown;
  - that the final fare follows the distance and the time of the ride;
  - that the driver confirms the payment.
- **The rider confirms nothing:** the place has no button for the payment (F-09/BR-1).
- The map shows both places of the trip and its planned line, and no vehicle (F-07/AC-5).
- The buttons that call the driver and ask for help stay.

### 3.12 The completed trip and the rating (S-R-11)

- In `Completed` the place shows that the trip is paid, the final fare, the received amount when it differs from the final fare (F-09/BR-5), and the number of the invoice. The invoice itself is PLAN-26.
- While the answer has `ratingOpenUntil`, the place shows the rating: 1 to 5 stars, the four criteria «القيادة الآمنة», «حسن التعامل», «نظافة المركبة» and «الالتزام بالموعد», each as good, as not good or left out (F-11/BR-3, F-11/AC-7), and a comment of one line with at most 500 characters (F-11/BR-9).
- The button that sends is off without a star. The place says that a rating cannot be changed afterwards (F-11/BR-5).

| The answer | What the place shows |
| --- | --- |
| The trip with its rating | The state "rated": thanks, and the way to the home |
| `trips.already_rated` | The app reads the trip again, and shows its rating as sent. A try after a lost answer ends so |
| `trips.rating_closed` | That the time for a rating has ended, and no form |
| `common.validation_failed` | The words of the server at the comment |
| A failure, or no connection | The notice of it, and the form as the rider filled it |

- «ليس الآن» leaves the rating out and leads to the home. The history of PLAN-26 offers it again until its time ends (F-11 section 4).
- Both ways let the trip go.
- A trip whose answer has neither a rating nor `ratingOpenUntil` shows no form.

### 3.13 What changes at the server, and what does not

- The answer of a trip gets one member for the driver and one for the rider (§3.1), and the settings of the rider app get one key (§3.2). **Nothing else of the interface changes:** the 50 operations, every other member and the description of the channel stay as they are.
- No table and no column is new, and the release has no migration.
- **An app that was built before this plan works with the new server as it did.**
- No state of a trip, no way between two states, no reason, no permission and no role is new.
- No page of the panel changes.

### 3.14 What the phone keeps, and what a test plays

- **The phone stores nothing new:** no number, no code, no place of a driver, no fare and no rating is in a store of the phone. The log of an app holds none of the first three, and no comment.
- Every text of a screen is in both ARB files, with the words of the glossary. The words of a refusal come from the server, and so does the name of a colour.
- A test plays the server, the channel, the map and the location. The played server learns the driver, the vehicle, the code, the number, the place of the driver with its event, the final fare, the collected cash and the rating with its refusals.
- Every new screen and state is in `playedScreens`, so the tests try it in both languages at 130 percent on 360 by 640, and search it for leaks.
- The tests of PLAN-24 that say what the place shows from the acceptance on change with this plan, and D-597 and D-599 with them.

### 3.15 At one moment, and when something is away

| What | What happens |
| --- | --- |
| A cancellation at the moment at which the ride starts | The server refuses it, and the place shows the ride (§3.10) |
| A cancellation at the moment at which the driver gives the trip back | The trip is cancelled: a rider may cancel in the search too |
| A rating that arrives twice | One rating is stored, and the place shows it |
| A new code while the place shows the old one | The place shows the new one after the reading |
| A place of the driver that is older than the one on the map | It is dropped |
| A place of the driver after the end of the ride | The server sends none (F-07/AC-5), and the app would drop it |
| The answer of a route for a place of before | Only the answer to the newest question shows |
| The channel is away | The trip is read every `cfg.app.poll_interval_s` with the place of the driver, and the place of the trip says that the channel is late (N-08) |
| The route service is away | No arrival time and no way of the driver. Everything else works |
| The clock of the phone is wrong | The age of a place and the end of a signal are the same as on a phone with a right clock |
| The app is hidden | No route is asked for and nothing is read. When the app comes back, the trip is read first |
| The driver gives the trip back | The place shows the search again, without a driver, a code and a number |

### 3.16 The questions that stood before this plan

- `Q-36`, the phone numbers during a trip: §3.1 builds on its default. It is a question of the company, and it stays open.
- `Q-109`, the colours of the vehicles: the app shows the name that the server sends in its language, and a dot for each of the twelve colours. It has no text of its own for a colour.
- `Q-187`, the reason of a cancellation in the search: §3.10 builds on its default.
- `Q-190`, the form of an amount: the final fare and its parts have the form that PLAN-24 built, by its default.

### 3.17 The trial

`python tools/live_trial.py ride` is new. The state of the rider app goes through two trips at a running server with the map services, and the driver is played through `packages/core`, as in the trial `waiting`:

1. The rider requests a trip, and the driver takes it. The app has the first name of the driver, the vehicle, a code and the number of the driver, which is the number of that driver. The driver has the number of the rider.
2. The driver sends places. The app has each as the place of the driver, and reads the trip for none of them. A route from that place is answered.
3. The rider cancels with the reason `rider_driver_late`. The trip is `Cancelled`, and neither answer has a number.
4. The rider requests again, and the driver takes the trip, arrives, and starts the ride with the code that the app shows. The app has no code any more. The driver drives for a short time and ends the ride.
5. The app has the final fare, whose parts add up to it. The driver confirms the cash. The app has a completed trip that can be rated, and no number. The rider rates it through the state of the app, and a second rating is refused.

- With `--environment` it does the same against an environment, and it switches the records of its catalog off at the end.
- At its beginning the trial ends what its rider has open from a run that failed.
- The trials of before stay as they are, and pass.
- A trial prints no place, no code, no number, no name and no token, and looks for them in the log of the app and of the server.

### 3.18 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host, our images, and the release with its copy of the database and its checks |
| `state`, `log`, and the trials `apps`, `sending`, `notifications`, `trip`, `waiting` and `ride` | That the merge runs, that everything of ours is healthy, and that the state of the rider app goes through a whole trip there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). A restart of the whole host is none, and D-553 says when an agent may accept one.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- This release brings no migration. The command says for how long the server was away. It was 17.9 seconds the last time.
- The trials leave invented drivers and riders there, with their trips. No SMS and no push reaches a phone.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.19 Checks

| Check | What it guards |
| --- | --- |
| Tests of the server: the number for each reader in each state, after a cancellation and after a trip was given back, and in every other answer with a trip | §3.1 |
| A test that reads the log of the server at its finest level, the events, the messages of the channel, the kept answers, the audit entries and the tables of the module Trips for a planted number | §3.1 |
| Tests of the setting at its limits, and of what each app receives | §3.2 |
| The comparison of both descriptions, and a test with the client of before | §3.13 |
| Tests of the rider app that count the readings of a trip | §3.3 |
| Widget tests of the place of the trip in each state with a driver, with the played channel and a moved clock | §3.4 to §3.9 |
| Widget tests of S-R-10, of the payment and of the rating, with each answer of their tables | §3.10 to §3.12 |
| The tests of the leaks, and the pictures of the screens | §3.14, and what a person sees in both languages |
| The trial | A whole trip of the state of the rider app at a running server, on the computer and in the test environment |

- Every new rule and every new check is seen to fail once, in a scratch copy.
- A test that depends on time moves a clock of its own.

### 3.20 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Number of the other party | رقم الطرف الآخر | The phone number that a rider and a driver read of each other while a driver holds the trip |
| Place of the driver | موقع السائق | The newest place of the driver that the rider app knows, with its moment |
| Lost signal | انقطاع إشارة السائق | No new place of the driver for longer than the setting |
| Time left | الوقت المتبقي | The driving time from the vehicle to the destination, in a ride |
| Reason of a cancellation | سبب الإلغاء | One of the reasons of the lifecycle, which the rider chooses |
| New | جديد | What stands in place of the average of a driver with fewer than five ratings |

The glossary has «رمز الرحلة» for the trip code, «زمن الوصول» for the arrival time, «الأجرة النهائية» for the final fare, «السعر التقديري» for the estimated fare, «فتح العداد», «الحد الأدنى» and «التقريب» for three parts of a fare, «النقد المحصَّل» for the collected cash, «رقم الفاتورة» for the number of an invoice, «التقييم» with its four criteria and «التعليق», «متوسط التقييم» for the average, «نوع المركبة» and «العلامة المميزة» for a vehicle, and «الاسم الأول» for a first name already. The file of the screens has «تتبع الرحلة ورمزها», «إلغاء الرحلة» and «الدفع والتقييم».

These names are fixed: the setting `cfg.tracking.signal_lost_s`, the trial `ride`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Trips`, and `src/Taxi.Modules.Identity` and `src/Taxi.Shared` where the number needs them | The number of the other party in the answer of a trip, with its rule for each state |
| `src/Taxi.Modules.Tracking` | The setting `cfg.tracking.signal_lost_s`, with its limits and its receiver |
| `api/openapi.v1.json` | Two new members of the answer of a trip, and nothing else |
| `packages/core` | The client that is written from the description, the setting, the two codes of a rating, and the played server with a trip that has a driver |
| `packages/ui` | The texts in both languages, and the played screens |
| `packages/maps` | Nothing new is planned. A gap that P-2 finds for a vehicle that moves is closed there, with its test |
| `apps/rider` | S-R-09 with the place of the driver, the arrival time and the lost signal, S-R-10, the two parts of S-R-11, their tests and their pictures, and the file of the trial |
| `tests/` | The tests of the number, of the setting and of the descriptions |
| `tools/live_trial.py` | The trial `ride`, with its tests |
| `docs/dev/README.md` | Sections 2, 3, 6, 7 and 11: the new trial, the new files, a trip with a driver on a device and what nobody tried, the number of the other party from another module, what an event means for a trip that an app follows, the place of the driver on a screen, a route that a screen asks for again and again, and the place of the trip as PLAN-26 finds it |
| `docs/spec/`, `docs/DECISIONS.md` | F-07, F-09, F-11, C-05 and C-15 as they are built in the app, F-05 with the reasons in the search, the conventions, the roles, the settings, the screens, the glossary, N-08 and R-21 with what this plan built, the decisions, and the new questions |
| `reports/` | `plan25-progress.md` and `plan25-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-25-a | Before any change `main` equals `origin/main`, `6e59075` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-25-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-25-c | In `Accepted`, `Arrived`, `InProgress` and `AwaitingPayment` the rider reads the number of the driver and the driver the number of the rider, in the form E.164. In the search, also after a driver gave the trip back, in a cancelled trip and in a completed one neither reads a number. No list of past trips, no invoice, no offer and no notification has one (RL-3, RL-4, RL-8, F-07/BR-6, F-07/BR-7, F-07/AC-8, R-21), under both cultures | Tests of the server |
| AC-25-d | A planted number of a driver and of a rider stands in no log of the server at its finest level, in no event, in no message of the channel, in no kept answer, in no audit entry and in no column of a table of the module Trips, after a trip that both read in every state. An account whose number cannot be read gets an answer without one | Tests of the server |
| AC-25-e | `cfg.tracking.signal_lost_s` is declared with its limits, the rider app receives it and the driver app does not, and the core reads it with the default of the settings file. The description of the interface has two new members and no other difference, the description of the channel has none, and the client of before reads the answers of the new server | Tests, the differences, and the stage `apps` |
| AC-25-f | The rider app reads the trip once for a `TripStatusChanged` and once for a `TripCodeRenewed`, and not at all for a `DriverLocationUpdated` or a `NotificationCreated`. A test counts the readings of a trip with twenty places | Tests of the rider app that read what the played server got |
| AC-25-g | The place of the driver is the newest one of a reading and of the events, and an older one never replaces it. It is there only in `Accepted`, `Arrived` and `InProgress`. The vehicle looks where the event says, and without a direction where it moved last. No place of a driver is in a store or in the log of the app | Widget tests with the played channel, and the tests of the leaks |
| AC-25-h | In `Accepted` the place of the trip shows what the table in §3.5 says: the state, the code, the first name and the average of the driver or «جديد», the type, the colour with its dot, the plate and the mark of the vehicle, the buttons that call, cancel and ask for help, and what the rider asked for (RL-4, F-11/AC-2, F-11/BR-7). The code and the button that calls stay in sight at 130 percent on 360 by 640 | Widget tests, and the pictures |
| AC-25-i | In `Arrived` and in `InProgress` the place shows what the table in §3.5 says. In the ride it has no code and no button that cancels. After a driver gave the trip back it shows the search without a driver, a code and a number | Widget tests, and the pictures |
| AC-25-j | The code stands in large digits from left to right, follows `TripCodeRenewed` and a second acceptance (C-05/AC-1, C-05/AC-6), and is in no store and in no log of the app (C-05/BR-9). An answer without a code shows the words of §3.6 with the help button | Widget tests, and the tests of the leaks |
| AC-25-k | The button «اتصال بالسائق» opens the phone app with the number of the answer, and is not there without a number. The number is not written on the screen, and a phone without a phone app gets the short message with it. The number is in no store and in no log of the app. The help button is as before | Widget tests with played links |
| AC-25-l | In `Accepted` and in `InProgress` the app asks for a route at most once in 15 seconds, only in front and on the place of the trip, only with a fresh place, and only after the vehicle moved. It shows the minutes with "about" and the line, an older answer never shows, and a failure shows neither and no notice. In `Arrived` it asks nothing (F-07/BR-5) | Widget tests with a moved clock that read what the played server got |
| AC-25-m | When the newest place is older than `cfg.tracking.signal_lost_s` in the time of the server, the sheet says since when, the vehicle stays, and no route is asked for. A new place ends it. On a phone whose clock is an hour ahead, and on one that is an hour behind, it is the same (F-07/AC-4) | Widget tests with a moved clock |
| AC-25-n | S-R-10 opens in the search and with a driver, with three reasons in the search and five with a driver, none chosen, and the button off until one is chosen and `rider_other` has its text. It sends the reason and the text. Each row of the table in §3.10 does what it says, and no trip is shown as cancelled before the server said so | Widget tests that read what the played server got |
| AC-25-o | In `AwaitingPayment` the place shows the final fare with its name, the estimated fare beside it, «ادفع للسائق نقداً» and in English "Pay the driver in cash", the parts that add up to the final fare without a zero of the minimum or of the rounding, the metres and the duration, and that the driver confirms. It has no button for the payment, and the map has no vehicle (F-09/AC-7, F-09/BR-1, C-15/AC-5, C-15/BR-5, F-07/AC-5) | Widget tests, and the pictures |
| AC-25-p | In `Completed` the place shows the final fare, the received amount when it differs, and the number of the invoice. With `ratingOpenUntil` it shows the stars, the four criteria in both languages with their three answers, and the comment (F-11/AC-7, F-11/BR-3, F-11/BR-9). The button that sends is off without a star | Widget tests, and the pictures |
| AC-25-q | A rating goes out with its stars, its criteria and its comment, and the place then says "rated". Each row of the table in §3.12 does what it says: a try after a lost answer stores no second rating, and a closed time shows no form. «ليس الآن» leads to the home, and both ways let the trip go | Widget tests that read what the played server got |
| AC-25-r | Each row of the table in §3.15 ends as it says | Widget tests, and the tests of the server for the first two rows |
| AC-25-s | Nothing new is stored on the phone, and the log of the app holds no number, no code, no place of a driver and no comment. Every new screen and state is in `playedScreens`, every text is in both ARB files, and `python tools/app_rules.py` and the stage `apps` pass | The tests of the leaks, and the stage |
| AC-25-t | The played server answers a trip with a driver as the real one does: the driver, the vehicle, the code, the number, the place with its event, the final fare, the cash and the rating with its refusals. Each method of the client that this plan uses is tried against it, and the two codes of a rating are in the core | Tests in `packages/core` |
| AC-25-u | The trial `ride` passes twice on the computer with what §3.17 says, and the trials `waiting`, `trip`, `maps`, `apps`, `sending` and `notifications` pass after it | The trials with their times |
| AC-25-v | No page of the panel changed, no permission of staff or of an app, no role, no state of a trip, no way between two states and no reason. The database has no new table and no new column. Of the server only the modules `Trips` and `Tracking` changed, and `Identity` and `Taxi.Shared` where §3.1 needs them. The driver app shows what it showed. After a run of the stage `server` at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, the stage `apk`, and the numbers in the progress log |
| AC-25-w | `python tools/ci.py all` passes on the owner's computer, and every job of the request is green | The times in the progress log, and the links |
| AC-25-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-25-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, the scratch folder of the plan is gone, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-25-z | The test environment runs the merge of this plan, as §3.18 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trials passed there, with a whole trip of the state of the rider app. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.18 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The history of the trips, the invoice as a page, and a rating from the history | PLAN-26 |
| The screen of the notifications, and what a tap on a push opens | PLAN-26 |
| The button that calls the rider, and every screen of the driver | PLAN-27 to PLAN-30 |
| A page of staff with a trip, its code and its rating | PLAN-32 and PLAN-33 |
| A complaint about a trip | PLAN-38 |
| The exception for an old app version in an open trip | PLAN-41, with `Q-133` |
| The load of the places and of the routes | PLAN-43 |
| A trip on a real phone, with a real driver and a real call | PLAN-44 |
| A fee for a cancellation, a tip, a coupon and a second payment method | Wave 2 |
| The chat, the link that shares a trip, and the rating of a rider by the driver | Wave 3 |
| A call that the system connects, or a hidden number | Nowhere: F-07 section 11 |
| The line of the way that was really driven | Nowhere before `Q-165` is answered |
| The direction of the vehicle in the answer of a trip | Nowhere in this plan: the app takes it from the event or from the move |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-25)`.

1. The number of the other party at the server: the name of its member in both answers, where the module Trips asks for it and when, and what an account without a number answers.
2. The setting `cfg.tracking.signal_lost_s`: where it is declared, and its limits.
3. What an event means in the rider app: how the open trip tells a change from a place, and where the place of the driver lives.
4. The place of the driver: its form, how the newest one is chosen, its direction without one of the server, and what the map draws before a direction is known.
5. The sheet of S-R-09 in each state: where the state, the time, the code, the driver, the vehicle and the buttons stand, what scrolls and what stays in sight.
6. The trip code on the screen: its look, its sentence, and the words without a code.
7. The driver and the vehicle: the form of the average, the colour of each of the twelve names, and how the plate is written.
8. The call: the words of the button, and what happens without a phone app.
9. The map of a trip with a driver: what it shows whole in each state, which line, and how the vehicle moves from one place to the next.
10. The arrival time: when a question goes out, how far a vehicle must move for a new one, its words, and what a failure leaves on the screen.
11. A lost signal: its words, how its time runs, and how the vehicle looks then.
12. S-R-10: how it opens, the reasons of each state in their order, the field of the text, and the words of each refusal.
13. The payment: the order of the amounts and of the parts, and their words.
14. The completed trip and the rating: the stars, the three answers of a criterion, the comment, and the words after a rating.
15. The texts of the screens: their keys and their words in both languages, with the words of the glossary.
16. What the tests play: the trip with a driver in the played server, the events of a place, and the played links.
17. The trial `ride`: its steps, its numbers of phones, how long the driver drives, and what it prints.
18. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A phone number reaches somebody who may not have it | One place decides what a party sees in a state, both directions have the same rule, and tests read every answer with a trip in every state |
| A number outlives the trip somewhere | The module Trips keeps none, and a test searches its tables, the events, the kept answers, the log and the audit entries for a planted one |
| The company answers `Q-36` with "no" later | The number is one member of an answer with one rule. Without it the button that calls is not there, and everything else works |
| A place of a driver makes the app read the whole trip | An event of a place reads nothing, and a test counts the readings |
| The rider sees a vehicle that is not there any more | The age of a place is counted in the time of the server, and after the setting the place says since when |
| A phone with a wrong clock calls every place old | The time of the server, with tests of a phone that is an hour off |
| Every rider asks for a route every few seconds | One question in 15 seconds at most, only in front, only after a move, and none in `Arrived`. PLAN-43 measures the load |
| The trip code reaches a log or a picture of a real trip | The app writes no code into a log or a store, a test searches for it, and every code of a test is invented |
| A rider cannot cancel because a reason is asked for | Three or five reasons with one tap, and a text only for the last one |
| A cancellation shows as done although the ride began | Nothing is shown as cancelled before the server said so, and the refusal shows the ride |
| A rating is sent twice after a lost answer | The server stores one, and the app shows it after the second answer |
| The final fare surprises the rider | Both amounts stand beside each other with the parts and one sentence. `Q-42` is the company's |
| The sheet hides the code or a button at 130 percent | What must stay in sight never scrolls, and the pictures are looked at in both languages |
| No phone showed a vehicle that moves | The report says so. The played parts prove the screens, and PLAN-44 has the phone |
| An older app breaks at the new members | A test reads the new answers with the client of before |
| The stage `server` grows towards the limit of its job | The times of each part stand in the report. Above 17 minutes a part gets faster before the merge, and no test gets weaker |
| The release in the test environment meets a change of the neighbour | §3.18: only a release of the neighbour's own is accepted, and only with the word of the owner |
