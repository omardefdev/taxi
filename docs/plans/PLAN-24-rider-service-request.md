# PLAN-24 — The rider: the service, the estimated fare, the request and the wait for a driver

| | |
| --- | --- |
| Wave | 1 (The first release). Its eleventh plan, and the third one of the rider app |
| Depends on | PLAN-08 (the realtime channel with the live value), PLAN-15 (the estimate), PLAN-16 and PLAN-18 (the request of a trip and its search) and PLAN-23 (the main map with the trip points). It starts from `main` at `f7718fb`, the merge of PLAN-23 |
| Unblocks | PLAN-25 (the tracking, the trip code, the cancellation with a reason, the payment and the rating go into the place of the trip), PLAN-26 (the history and the notifications), PLAN-28 (the offer card of the driver, the other side of this wait), PLAN-41 (the exception for an old app version, §3.19), PLAN-43 (the load of the requests), PLAN-44 (a request on a real phone), PLAN-60 (§3.16) and PLAN-72 (§3.1) |
| Form | Build phase: code and tests, in the rider app and in the members that both apps share. The server gets one test, and no line of its code changes. The proof is the pipeline on the owner's computer, the checks of the request, widget tests with a played server, a played channel and a played map, and a trial that requests, waits and cancels at a running server. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2027-01-01 |
| Execution prompt | `docs/plans/execution/PLAN-24-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-23 the home of the rider app shows the pickup point and the destination of a trip, and nothing follows from them. The server estimates a fare since PLAN-15, takes the request of a trip since PLAN-16, looks for a driver since PLAN-18 and tells both sides since PLAN-19. No screen uses any of it.

With this plan a rider requests a trip from the app. With both points chosen, the home shows the service types that the company offers there, each with its capacity and its estimated fare, the distance and the duration of the planned route, and one button. The rider chooses a type and presses it. The app then shows the wait for a driver: that the search runs, for how long, and the way to cancel it. When no driver is found, the app says so and leads back to a new estimate for the same points.

Two rules carry the plan. **The rider confirms what he sees:** no request goes out with an amount that the rider did not see, and none goes out by itself. **The server decides, and the screen follows:** the state of a trip comes from the server alone, and the clock of a phone decides nothing.

Not built here: what a rider sees after a driver accepted. The driver, the vehicle, the trip code, the vehicle on the map, the cancellation with a reason, the payment and the rating are PLAN-25, and they go into the place that this plan makes.

After the merge the agent brings the test environment of the owner to this state (§3.21), so that the owner runs no command. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «دورة حياة الرحلة», «الإسناد والتتبع اللحظي», «تطبيقا Flutter» with the screens of the rider, and row 5 of its parity matrix |
| `docs/plans/ROADMAP.md` | The row of PLAN-24, and the rows of PLAN-25, PLAN-26, PLAN-28, PLAN-41, PLAN-43, PLAN-44, PLAN-60 and PLAN-72 |
| `docs/spec/features/F-02-service-types.md`, `F-04-fare-estimate.md`, `F-05-trip-request.md` | The whole of each: the list of the types, the estimate with its end, and the request with its refusals |
| `docs/spec/05-trip-lifecycle.md` | The states with their Arabic names, T-01, T-03, T-04 and T-09, the table of who may cancel in which state, and the limits of time |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `C-02-dispatch-modes.md`, `C-12-remote-config.md` | An amount with the name of its currency, what a search does, and what an app reads of the settings |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `06-settings.md`, `07-notifications.md`, `08-screens.md`, `09-non-functional.md`, `11-open-questions.md` | The words of a trip. Sections 2, 4, 5, 7, 10, 11 and 15 of the conventions. The rows `cfg.fare.estimate_ttl_min`, `cfg.trip.max_active_per_rider`, `cfg.dispatch.search_timeout_s` and `cfg.app.poll_interval_s`. The two notifications of a search. S-R-05, S-R-07 and S-R-08. N-08 and N-38. `Q-126`, `Q-133` and `Q-179` |
| `docs/DECISIONS.md` | D-259, D-480, D-482, D-552 to D-554, and D-555 to D-580, above all D-567, D-568, D-572 and D-579 |
| `docs/dev/README.md`, `reports/plan23-final-report.md`, `reports/plan23-progress.md`, `reports/plan08-final-report.md`, `reports/plan15-final-report.md`, `reports/plan16-final-report.md`, `reports/plan18-final-report.md` | Sections 2 to 11 of the guide. What each of the plans tells this one, and what the stage `server` did on the owner's computer |
| `api/openapi.v1.json`, `api/realtime.v1.json` | The five operations that this plan uses, their answers, and the event `TripStatusChanged` |
| `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Catalog` | Read alone: how a trip sets its moments, and what an estimate answers |
| `apps/rider`, `packages/core`, `packages/ui`, `packages/maps` | The home with the trip points and its sheet, the client, the live value, the played parts, the texts, and the map with its line |
| `tools/live_trial.py`, `packages/core/tool`, `tools/ci.py`, `tools/app_rules.py` | The trial `trip`, how a trial gives its own server a setting, the stages, and the rules of the apps |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `f7718fb`: the merge of PLAN-23. Its tree is clean. Gate G0 is open.
- GitHub gives machines. The request of PLAN-23 was merged with green checks, after two runs in which the part `ar-SA` of the job `server` was red, each time by a test of an earlier plan. Both tests are repaired. A part with a culture took 11 to 13 minutes there, and 16 on a slow machine.
- **The test environment runs `f7718fbdf388`, the merge of PLAN-23,** since 2026-12-31. The agent of that plan released it there, the server was away for 24.0 seconds, and the trials `apps`, `sending`, `notifications` and `trip` passed there.
- `POST /catalog/estimates` takes the pickup point and the destination. It answers with the distance, the duration and the line of the planned route, one `endsAt`, and one item for each service type that is offered at the pickup point, in the order of staff: an identifier, the name in the language of the question, the capacity and the fare. No item is an answer too. It refuses with `catalog.outside_service_area`, with `catalog.route_not_found`, with `common.validation_failed` for two points closer than 50 metres, with `common.rate_limited` after 30 questions in 5 minutes, and with `common.temporarily_unavailable` while the route service is away. An estimate holds for `cfg.fare.estimate_ttl_min`, which is 10 minutes.
- `POST /trips` takes the identifier of an estimate and the payment method, which is `Cash` alone, with the header `Idempotency-Key`. It answers 201 with the trip, which is in `Searching` already. It refuses with `trips.active_trip_exists`, with `common.rate_limited` after 10 requests in an hour, with `catalog.estimate_expired`, `trips.estimate_used`, `catalog.service_type_unavailable` and `catalog.outside_service_area`. A refusal is not kept: the same request is checked again when it comes again.
- `GET /trips/current` lists the open trips of the rider, and none is an answer. `GET /trips/{id}` reads one trip. `POST /trips/{id}/cancel` takes a reason, answers 204, and is open to a rider in `Searching`, `Accepted` and `Arrived`. A rider has five reasons, and `rider_other` needs a text.
- A trip in an answer has its number, its state, a `sequence` that grows with every change, the moments of its states, both places, the planned route with its line, the service type with its capacity, the estimated fare and the payment method. In the search it has no driver, no vehicle and no code. Nothing of the search is in it: no radius, no offer, and no end of the search.
- **The code of the server sets `moments.searchingAt` to the moment of the request at the first search, and to a later moment when a driver gave the trip back.** No test and no document says so.
- The rider hears `TripStatusChanged` on the channel. The server tells `ntf.trip_no_driver_rider` and `ntf.trip_searching_again_rider` through the channel and as a push, and the rider app has no screen for a notification before PLAN-26.
- The rider app receives a few settings. Neither the total search time nor the life of an estimate is among them. `cfg.app.poll_interval_s` is 5 seconds.
- The home of the rider app shows both points with their markers and their names, and by D-568 no route, no fare and no button. `tripPointsProvider` has the points, and `areBoth` says when both are there. The sheet of `MapWithSheet` takes 60 percent of the screen at most, and all of it scrolls. The map takes a line, and `readRouteLine` reads one.
- `TaxiCore.live` gives a live value: it reads at its start, at an event, every `cfg.app.poll_interval_s` while the channel is away, and once after the channel connected, and it never goes back. It reads nothing while the channel is closed, which it is while the app is hidden.
- **The apps compare every moment with the clock of the phone.** The core reads one header of an answer, `Retry-After`. An offer of a driver has `secondsLeft` beside its deadline, and a sent code has its seconds. An estimate and a trip have moments alone.
- The core knows 16 codes of an error. Of those of the estimate and of the request only `catalog.route_not_found` is among them.
- The played server knows no estimate and no trip. The played channel sends every event that a test gives it.
- Nothing in the apps shows an amount, a distance or a duration. `timeText` writes the rest of a time.
- The trial `trip` makes one whole trip through `packages/core`. It asks for the trip again and again, and holds no live value. The trial `apps` gives its own server another limit of the messages, with a row of the settings.
- The interface has 50 operations.
- **On the owner's computer the stage `server` failed or was cut off seven times in PLAN-23.** That computer has 32 processors and runs 32 classes of tests at one time, beside other projects of the owner in the same Docker, and tests of earlier plans missed their limits of real time. With `DOTNET_PROCESSOR_COUNT=8` before the command every test passed. Neither `tools/ci.py` nor the guide knows of it. The computer went to sleep once in the middle of a trial, and was started anew twice in the middle of a stage.
- The stage `server` runs 2,827 tests for each culture. Its three parts took 74, 645 and 444 seconds there at the end of PLAN-23, and 14,917 of the 16,384 ports of Windows were free after them. The stage `apps` runs 838 tests in 211 seconds, the stage `deploy` took 293 seconds and the stage `apk` 140.
- The first two runs of the pipeline for PLAN-23 used about 73 minutes of the owner's account.
- The folders `C:\taxi-plan21` and `C:\taxi-plan22` stand on that computer: an agent may not remove a folder outside the repository. The scratch folder of PLAN-23 stood in `build/plan23`, which git ignores and no stage reads, and it is gone (D-579).
- Three questions stand before this plan, all open and all of the team: `Q-126`, `Q-133` and `Q-179`.
- The job `secrets` reads the whole history (D-482).

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The time of the server

- A phone can have a wrong clock, by minutes or by a whole hour. Where an app compares a moment that the server named with now, such a clock ends an estimate before the rider saw it, or lets a search run for an hour on the screen.
- **So an app compares a moment of the server with the time of the server, «وقت الخادم», and never with the clock of the phone alone.** In this plan that holds for the end of an estimate (§3.5) and for the time of a search (§3.10).
- `packages/core` measures it. The server sends the header `Date` with an answer, and the core keeps the difference between that time and the clock of the phone at the arrival of the answer `[proposed]`. The newest answer counts. An answer without the header, one with a header that cannot be read, and an answer that is not the server's, as the page of a proxy, change nothing. Before the first answer the difference is zero.
- The header has whole seconds, and an answer travels for a moment. So the time of the server is right to a few seconds, and no screen of this plan decides anything by less.
- **The server stays the judge.** The count of an app serves its screen alone: a request with an estimate that ended is refused by the server, whatever the phone thought (§3.8).
- A length of time that the server names in seconds, as the pause before a new code, is counted from the arrival of its answer as before.
- The rider web of release 3 runs in a browser, which shows a page only the headers that the server opens to it. PLAN-72 opens this one, or takes the time from the settings.

### 3.2 Numbers on a screen

Nothing in the apps shows an amount, a distance or a duration yet. `packages/ui` gets one form for each, for both apps:

| What | Its form `[proposed]` |
| --- | --- |
| An amount | The number, and the name of its currency in the language of the app (C-01/BR-6). A whole amount has no decimals, and another one has two. The digits stand in groups of three |
| A currency that the app has no name for | Its code |
| A distance | Metres below one kilometre, and kilometres with one decimal from there on |
| A duration of a route | Whole minutes, and one at least |
| A capacity | The number of passengers with its word, as in «4 ركاب» (F-02/BR-4) |

- **An amount is made from its text, digit by digit, and never through a float.**
- Every number has Western digits in both languages, and the word after a number has its Arabic form for that number.

### 3.3 The estimate on the home (S-R-07)

- With both trip points chosen, the home asks the server for the estimate of the trip, with `POST /catalog/estimates`, and its sheet becomes S-R-07, «اختيار الخدمة والسعر التقديري». Until then the home is as PLAN-23 left it.
- The sheet shows the two points, each with its way to change it, the service types (§3.4), the distance and the duration of the planned route, the payment method, the sentence that the final fare follows the actual trip (F-04 section 3), and the button of the request (§3.7).
- The payment method is cash, «نقداً», the only one of release 1 (F-05/BR-1). The sheet says it, and offers no choice.
- **The amount is called «السعر التقديري» in Arabic and "Estimated fare" in English, on every screen of this plan, and no other word stands for it** (F-04/BR-9, F-04/AC-7).
- The map shows the line of the planned route between the two markers, and the whole of it stays free of the sheet.
- The sheet keeps its limit of 60 percent of the screen. **The button of the request stays in sight while the rest of the sheet scrolls** `[proposed]`.
- The app asks again when a point changes, when the language changes, because the names of the service types come in the language of the question, and when the rider asks for it after an end or a failure. **Only the answer for the two points that stand now is shown:** an answer for points of before is dropped.
- While an answer is on its way, the sheet shows a sign of it, the points can be changed, and the button of the request is off.
- An estimate that started a trip is gone from the app (F-05/BR-10).

### 3.4 The service types

- The sheet lists the service types of the answer in its order, which is the order of staff, and the first one is selected (F-02 section 3). One tap selects another one.
- Each type shows its name in the language of the app, its capacity beside the name (F-02/BR-4), and its estimated fare (F-02/AC-1, F-02/AC-4).
- The app asks for no number of passengers (F-02/BR-5).
- After a new answer the type that was selected stays selected when the answer still has it. Otherwise the first one is selected.
- An answer without a type is a row of §3.6.

### 3.5 The end of an estimate

- All estimates of one answer end together, at its `endsAt`, in the time of the server (F-04/BR-7, §3.1).
- When they end while the sheet shows them, the sheet says «انتهت صلاحية السعر التقديري», the button of the request is off, and one button asks for a new estimate. The amounts of before no longer look as if they held.
- **The app asks for no new estimate by itself** `[proposed]`: a phone that lies on a table asks nothing.
- **A request goes out only with an estimate that the rider sees and that has not ended, and only by his press** (F-04 section 4). A new estimate never requests a trip by itself: the rider reads the new amount and presses again.

### 3.6 What stands in the way of an estimate

| The answer | What the sheet shows |
| --- | --- |
| `catalog.outside_service_area` | The state "outside the service area" of S-R-05: the words of the server, and that the rider moves the pickup point (F-05/AC-7) |
| No service type | That the service does not cover this point, and the way to move it (F-02 section 4) |
| `catalog.route_not_found` | The words of the server, and that the rider moves a point (F-04 section 4) |
| `common.validation_failed` | The words of the server. Two points that lie closer than 50 metres get it (F-04/BR-10) |
| `common.rate_limited` | The words of the server and the time that is left, counted down. The app asks again only after it, and by the press of the rider |
| `common.temporarily_unavailable` | The words of the server, and the way to try again (F-04/AC-6) |
| A failure, or no connection | The notice of the failure, and the way to try again |

- In each of them the points can be changed, the map shows both markers without a line, and **the button of the request is off: no trip is requested without an estimate** (F-04/AC-6).

### 3.7 The request

- The button of the request is on only when an estimate that has not ended is shown, a service type is selected, the app follows no open trip (§3.9), and no request is on its way.
- **At the press the app makes the key of the request, a UUID, and sends `POST /trips` with the estimate of the selected type, cash and that key.** While the request is on its way, the button shows it, and neither the points nor the selection change.
- A second press while a request is on its way sends nothing.
- **Without an answer the sheet says so and offers to try again, and that try sends the same key with the same body** (F-05/AC-6, section 7 of the conventions). The core repeats no `POST` by itself.
- When the rider changes a point or the selection instead, the key goes. The next press makes a new one.
- With the answer 201 the trip is the open trip that the app follows (§3.9), and the app shows the place of the trip (§3.10). The trip points stay in the memory.

### 3.8 What a request is refused with

| The answer | What the app does |
| --- | --- |
| `catalog.estimate_expired`, `trips.estimate_used` | It asks for a new estimate and shows it, with the notice that the estimate is a new one. It requests nothing by itself (§3.5, and F-04/AC-5 on the screen) |
| `catalog.service_type_unavailable` | It loads the list again, with the words of the server (F-02/AC-5 on the screen) |
| `catalog.outside_service_area` | The state of §3.6 |
| `trips.active_trip_exists` | It asks for the open trips, and the home shows the link to the one that it finds (§3.9, §3.14, and F-05/AC-5 on the screen). A request whose answer was lost made that trip, or another phone of the rider did |
| `common.rate_limited` | The words of the server and the time that is left. The button stays off until then (F-05/AC-9 on the screen) |
| Another refusal, a failure, or no connection | The notice of it, and the way to try again as §3.7 says |

- What the core does with a session that ended, an account that is blocked and an app that is too old stays as it is.

### 3.9 The open trip that the app follows

- An open trip, «رحلة مفتوحة», is a trip from `Requested` to `AwaitingPayment` (F-05/BR-2). **The rider app follows one open trip at most:** the newest one of `GET /trips/current` `[proposed]`. Release 1 allows a rider one.
- The app asks `GET /trips/current` at these moments, and at no other:
  - when the home begins, after a sign-in and after a start of the app;
  - when the channel connects again while it follows no trip, as it does after a loss and when the app comes back to the front;
  - when an event `TripStatusChanged` names a trip that it does not follow;
  - after the refusal `trips.active_trip_exists`;
  - when it lets a trip go.
- **The home does not wait for that answer** (N-38).
- A trip that the app follows is a live value, as PLAN-08 built it: read with `GET /trips/{id}`, read again at every `TripStatusChanged` for it, read every `cfg.app.poll_interval_s` while the channel is away (F-05 section 4, N-08), and never set back to an older state.
- **The state of a trip comes from the server alone.** The app shows no state that it guessed, and changes none in its memory before the server answered.
- The app follows a trip until the rider has seen its end `[proposed]`: a trip that reached `Cancelled`, `NoDriverFound` or `Completed` stays until the rider leaves its place. A trip that the rider himself cancelled goes at once.
- **Nothing of a trip is stored on the phone.** After a start of the app `GET /trips/current` tells it again. A trip that ended while the app was closed is not shown: its notification tells of it, and PLAN-26 shows the notifications.
- A trip goes from the memory with the sign-out.

### 3.10 The place of the trip: the wait for a driver (S-R-08)

- The place of the trip is one place of the app, and what it shows follows the state of the trip that the app follows. This plan builds the wait, S-R-08, «انتظار السائق». PLAN-25 builds the rest into the same place.
- In `Requested` and in `Searching` it shows the map with the pickup point, the destination and the planned line of the trip, whole, and a sheet with these:
  - «البحث عن سائق», with a sign that moves;
  - the time of the search (F-05 section 3): how long the search has run, counted from `moments.searchingAt` in the time of the server (§3.1), in the form `1:05`;
  - the service type, the estimated fare with its name of §3.3, and cash;
  - the number of the trip, «رقم الرحلة», written from left to right;
  - the button that cancels (§3.11).
- **A search that began after a driver gave the trip back is told as such** (T-09): the sheet says «ألغى السائق الرحلة، ونبحث عن سائق آخر», and the time counts from the new beginning. The app knows it from the trip itself, because `moments.searchingAt` is later than `moments.requestedAt` then (§3.16). So it knows it after a start of the app too.
- It shows nothing of the search itself: no radius, no number of drivers and no offer. They are in no answer to a rider.
- **It shows no end of the search and no time that is left:** the total search time is not sent to an app.
- It shows no name of a point `[proposed]`: a trip has two places, and the map shows them.

| State | What the place shows |
| --- | --- |
| Loading | A sign of it, until the trip is read |
| The channel is late, or no connection | The notice of it, and the trip as it was read last. The app reads again by itself |
| A reading that failed | The notice of the failure, and the trip as it was read last |
| Searching again | The sentence above, and the time of the new search |
| No driver found | What §3.12 says |

- The way back leads to the home, which shows the link to the trip (§3.14). The search goes on.

### 3.11 A cancellation in the search

- The button «إلغاء الطلب» asks one question, and the answer "yes" sends `POST /trips/{id}/cancel` with the reason `rider_changed_mind` `[proposed]`.
- It is free of a fee (F-05/BR-9), and the question names none.
- With the answer 204 the app lets the trip go and shows the home, with the trip points as they were.
- With `trips.invalid_transition` the trip changed in the same moment: the app reads it again and shows what it is now.
- Without an answer the place says so, the trip stays as it is shown, and the rider can try again. **The app never shows a trip as cancelled before the server said so.**
- **The choice of a reason, S-R-10, is PLAN-25.** It takes the place of the question, in every state in which a rider may cancel. Until then every cancellation of a rider in the search carries this one reason, and from `Accepted` on the place has no button that cancels.

### 3.12 No driver found, and the new request

- In `NoDriverFound` the place says «لا يوجد سائق متاح الآن», and offers two ways: to request again, and to go back to the home.
- **To request again leads to the home with the two places of that trip as the trip points, and with its service type selected when a new estimate still has it** (F-05 section 4). There the app asks for a new estimate, and the rider reads it and presses the button of the request. **Nothing is requested by itself.**
- A place of the trip that the memory of the app has no name for is named as the point under a pin is.
- Both ways let the trip go.

### 3.13 A trip that has a driver

PLAN-25 builds what a rider sees from the acceptance on. Until then the place shows this, and nothing else:

| The trip | What the place shows |
| --- | --- |
| In `Accepted`, `Arrived`, `InProgress` or `AwaitingPayment` | The state in words, the service type, the estimated fare with its name, and the number of the trip |
| In `Completed` | That the trip is completed, and the way to the home |
| In `Cancelled` | That the trip was cancelled, with «ألغت الإدارة رحلتك» when the administration did it, and the way to the home |

- The state in words is the name that `docs/spec/05-trip-lifecycle.md` gives the state, in each language.
- **It shows no driver, no vehicle, no trip code, no vehicle on the map, no arrival time, no way to call, no button that cancels, no payment and no rating.**
- The rider has the trip code in an SMS since PLAN-20.

### 3.14 The home with an open trip

- While the app follows a trip, the sheet of the home shows the link to it in place of the trip points: the state of the trip in words, and the button that leads to the place of the trip. The pin, the way to the search and the button of the request are not there. The map, the own location, the profile and the saved addresses work as before.
- When that trip has ended and the rider has not seen its end, the link says the end, and leads to the place.
- **The app goes to the place of the trip by itself only after a request that succeeded.** At a start of the app the home shows the link (S-R-05).

### 3.15 The places of the app

- The place of the trip stands behind the home, as the search does. **Its address has no identifier of a trip, no point and no text.**
- Who goes there while the app follows no trip lands on the home.
- The state of the account decides the place as before: nobody who is registering or blocked reaches the place of the trip. `places_test.dart` and `navigation_test.dart` have the cases.

### 3.16 What the server guards, and the stage `server`

- **No line of the code of the server changes, and neither description of the interface.** The interface keeps its 50 operations.
- The app reads one fact that only the code of the server holds today: the first search of a trip begins at the moment of its request, so `moments.searchingAt` equals `moments.requestedAt`, and a search after a driver gave the trip back begins later. **A test of the server holds that from now on,** under both cultures, and `docs/spec/05-trip-lifecycle.md` says it.
- A booking of release 3 becomes a request at a later moment, so its first search would look like a new one. PLAN-60 gives the answer of a trip a sign of its own for that.
- **The stage `server` on a computer with many processors.** The owner's computer ran 32 classes of tests at one time, and tests of earlier plans missed their limits of real time there, again and again. With `DOTNET_PROCESSOR_COUNT=8` before the same command every test passed. From now on `tools/ci.py` sets that for the tests of the stage `server` itself, when the computer has more than 8 processors and nobody set the variable `[proposed]`. A machine of the pipeline has 4 and runs as before. No test changes for it.

### 3.17 What the phone keeps, and what a test plays

- **The phone stores nothing new:** no estimate, no trip, no key of a request, no amount and no place of a trip is in a store of the phone. The log of an app holds no place and no line of a route.
- Every text of a screen is in both ARB files, with the words of the glossary. The words of a refusal come from the server.
- A test plays the server, the channel, the map and the location. The played server learns the estimate with each answer of §3.6, the request with its key and each answer of §3.8, the open trips, the reading of a trip and the cancellation. A test moves a trip from state to state as the real server would, and the played channel tells it. The played server can have another clock than the phone.
- Every new screen and state is in `playedScreens`, so the tests try it in both languages at 130 percent on 360 by 640, and search it for leaks.
- The tests of PLAN-23 that say what the home with both points does not show change with this plan, and D-568 with them: the home now shows the route, the estimate and the button.

### 3.18 At one moment, and when something is away

| What | What happens |
| --- | --- |
| Two presses of the button of the request | One request goes out |
| The same request arrives twice | One trip exists, and both answers name it (F-05/AC-6) |
| The answer of a request is lost, and the app ends | The next start finds the trip with `GET /trips/current` |
| An estimate ends at the moment of the request | The server decides, and §3.8 says what follows |
| A cancellation of the rider at the moment at which a driver accepts | The trip is cancelled: a rider may cancel after the acceptance too |
| A cancellation of the rider at the moment at which the search ends | One of both happened. The app reads the trip and shows it |
| The channel is away | The trip is read every `cfg.app.poll_interval_s`, and the place says that the channel is late (N-08) |
| The server does not answer | The place shows what it read last, with the notice. The trip lives at the server |
| The app is hidden during a search | Nothing is read. When the app comes back, the trip is read before the place trusts an event |
| Another phone of the rider requests or cancels | The event, or the next reading, tells this phone |
| The clock of the phone is wrong | §3.1: an estimate ends and a search counts as on a phone with a right clock |
| The fast store is away | The channel is away then, and the place reads as above |

### 3.19 The questions that stood before this plan

- `Q-126`, what the number of a trip shows: the place of the trip shows the number as the server gives it, by the default.
- `Q-179`, the name of the point of a saved address: nothing of it changes, by the default.
- `Q-133`, an old app version in an open trip: **this plan builds no exception.** The default gave the exception to the first plan with a screen of a trip. But it is one rule for the server and for both apps, over every path of an open trip, and a part of it protects nobody: a driver in a ride would still be shut out. It is built once, when every screen of an open trip exists: in PLAN-41, before production `[proposed]`. Until then nobody raises a minimum version while trips are open, as the default says. The question moves to PLAN-41.

### 3.20 The trial

`python tools/live_trial.py waiting` is new. One rider and one driver meet at a running server with the map services, as in the trial `trip`:

1. The core of the rider has measured the time of the server.
2. The rider gets an estimate and requests a trip, and the same request goes out once more with the same key: one trip exists. A second request with a new estimate is refused with `trips.active_trip_exists`, and `GET /trips/current` has the one trip.
3. The trip is followed as the app follows it. The driver comes online, takes the trip and gives it back. The rider sees `Accepted`, and then a search that began anew, without asking for either.
4. Nobody else is there. The search ends, the rider sees `NoDriverFound`, and `GET /trips/current` is empty.
5. The rider requests again with the same points and a new estimate, and cancels in the search. The trip is `Cancelled`.

- **The rider is driven by the state of the rider app itself** `[proposed]`: the classes that its screens watch for the estimate, the request and the open trip, with a real core. The driver is played through `packages/core`, because the driver app has no screen of a trip yet.
- On the computer the server of the trial has a total search time of 30 seconds, the lowest that the settings allow. At an environment the trial waits for the time that stands there, which is 180 seconds by default.
- At its beginning the trial ends what its rider has open from a run that failed.
- With `--environment` it does the same against an environment, and it switches the records of its catalog off at the end, as `trip` does.
- The trials of before stay as they are, and pass.
- A trial prints no place, no code, no number and no token.

### 3.21 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host, our images, and the release with its copy of the database and its checks |
| `state`, `log`, and the trials `apps`, `sending`, `notifications`, `trip` and `waiting` | That the merge runs, that everything of ours is healthy, and that a rider requests, waits and cancels there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). A restart of the whole host is none, and D-553 says when an agent may accept one.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- This release brings no migration: the server of the merge is the one of PLAN-23 with another version. The command says for how long the server was away. It was 24.0 seconds the last time, with two migrations.
- The trial `waiting` waits there for the whole search time of that environment, and it leaves an invented rider with trips that ended.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.22 Checks

| Check | What it guards |
| --- | --- |
| Tests of the core with a played server whose clock differs from the phone's | §3.1 |
| Tests of the forms of the numbers, in both languages | §3.2 |
| Widget tests of the home with both points: the list, the line, each end and each refusal, with a moved clock | §3.3 to §3.6 |
| Widget tests of the request that read what the played server got: the key, the repeat, each refusal | §3.7 and §3.8 |
| Widget tests of the place of the trip with the played channel and a moved clock | §3.9 to §3.13 |
| Widget tests of the home with an open trip, and the cases of the navigation | §3.14 and §3.15 |
| The test of the server for the two moments, and the tests of `tools/ci.py` | §3.16 |
| The tests of the leaks, and the pictures of the screens | §3.17, and what a person sees in both languages |
| The trial | The request, the wait and the cancellation at a running server, on the computer and in the test environment |
| `git diff`, the two descriptions and the stage `apk` | That the server, the interface and the permissions are as they were |

- Every new rule and every new check is seen to fail once, in a scratch copy.
- A test that depends on time moves a clock of its own.

### 3.23 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Time of the server | وقت الخادم | The clock of the server, as an app measures it from the answers |
| Capacity | عدد الركاب | How many passengers a service type takes, without the driver |
| Payment method | طريقة الدفع | How the rider pays. In release 1 it is cash |
| Search time | مدة البحث | How long the search of a trip has run |
| Searching again | البحث عن سائق آخر | A search that began after a driver gave the trip back |
| Request again | الطلب من جديد | The way from a trip without a driver to a new estimate for the same points |
| Place of the trip | شاشة الرحلة | Where the rider app shows the open trip that it follows |

The glossary has «السعر التقديري» for the estimated fare, «نوع الخدمة» for a service type, «رحلة مفتوحة» for an open trip, «رقم الرحلة» for the number of a trip, «منطقة الخدمة» for the service area, «البحث» for a search, «لا يوجد سائق» for the state `NoDriverFound` and «إعادة المحاولة» for the button that repeats already. The file of the screens has «انتظار السائق» for S-R-08.

These names are fixed: the trial `waiting`, the reason `rider_changed_mind` for a cancellation in the search, the variable `DOTNET_PROCESSOR_COUNT` with the value 8, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `packages/core` | The time of the server, the codes of the errors that the app decides by, and the played server and the played channel with the estimate, the request and the trips |
| `packages/ui` | The forms of an amount, a distance, a duration and a capacity, the texts in both languages, and the played screens |
| `packages/maps` | Nothing new is planned. A gap that P-2 finds for the line of a route between two markers is closed there, with its test |
| `apps/rider` | S-R-07 in the sheet of the home, the request, the open trip, the place of the trip with S-R-08, the link on the home, their tests and their pictures, and the file of the trial |
| `tests/` | The test of the server of §3.16 |
| `tools/live_trial.py`, `tools/ci.py` | The trial `waiting`, and the stage `server` of §3.16, with their tests |
| `docs/dev/README.md` | Sections 2, 3, 6, 7, 8 and 11: the new trial, the new files, a request on a device and what nobody tried, the time of the server, a number on a screen, the estimate and the request on a screen, the open trip with the place that PLAN-25 builds into, a trial that drives the state of an app, and the stage `server` on a computer with many processors |
| `docs/spec/`, `docs/DECISIONS.md` | F-02, F-04 and F-05 as they are built in the app, the lifecycle with the two moments, the conventions, the screens, the glossary and N-08 with what this plan built, the decisions, `Q-133` before PLAN-41, and the new questions |
| `reports/` | `plan24-progress.md` and `plan24-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-24-a | Before any change `main` equals `origin/main`, `f7718fb` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-24-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-24-c | The core tells the time of the server from the header of the answers: the newest answer counts, an answer without the header, with one that cannot be read, or from something else than the server changes nothing, and before the first answer the difference is zero. On a played phone whose clock is an hour ahead, and on one that is an hour behind, an estimate ends at the same moment and a search shows the same time as on a phone with a right clock | Tests of the core, and widget tests with a moved clock |
| AC-24-d | An amount, a distance, a duration and a capacity have the forms of §3.2 in both languages, with Western digits and with the Arabic form of the word after each number. An amount is made from its text and never through a float: one of 18 digits keeps every digit. A currency without a name shows its code | Tests in `packages/ui` |
| AC-24-e | With both points chosen the home asks for the estimate and shows S-R-07: the types in the order of the answer with the first one selected, each with its name, its capacity and its estimated fare, the distance and the duration, cash, the sentence about the final fare, and the button. The amount is called «السعر التقديري» in Arabic and "Estimated fare" in English, and nothing else (F-02/AC-1, F-02/AC-4, F-04/AC-7, F-04/BR-9). The map shows both markers and the line, whole | Widget tests with the played parts, and the pictures |
| AC-24-f | The app asks again when a point changes and when the language changes, and the names of the types follow the language. An answer for points of before never shows. The selected type stays selected when a new answer has it, and one tap selects another one. The button of the request stays in sight at 130 percent on 360 by 640 with three types | Widget tests, and the pictures |
| AC-24-g | When an estimate ends in the time of the server, the sheet says so, the button of the request is off, and the app asks nothing by itself. The press of the rider brings a new estimate. No request ever goes out with an estimate that ended or that the sheet does not show (F-04 section 4) | Widget tests with a moved clock |
| AC-24-h | Each row of the table in §3.6 shows what it says: outside the service area (F-05/AC-7, and the state of S-R-05), no type (F-02 section 4), no route, two points too close, the limit with its time counted down and no question before its end, the route service away (F-04/AC-6), a failure and no connection. In each the button of the request is off, and the points can be changed | Widget tests, and the pictures |
| AC-24-i | One press sends one `POST /trips` with the estimate of the selected type, cash and a key that is a UUID. A press while a request is on its way sends nothing. After a request without an answer the next try sends the same key and the same body, and one trip exists. After a change of a point or of the selection the next press has a new key (F-05/AC-6) | Widget tests that read what the played server got |
| AC-24-j | Each row of the table in §3.8 does what it says: an estimate that ended or was used brings a new one and requests nothing, a type that was switched off loads the list again (F-02/AC-5), an open trip that exists is found and shown (F-05/AC-5), and the limit shows its time with the button off (F-05/AC-9) | Widget tests |
| AC-24-k | After the answer 201 the app shows the place of the trip with S-R-08: «البحث عن سائق», the time of the search counting in the time of the server, the type, the estimated fare with its name, cash, the number of the trip from left to right, the button that cancels, and the map with both places and the line of the trip. It shows no radius, no offer, no end of the search and no name of a point | Widget tests with a moved clock, and the pictures |
| AC-24-l | The trip on the place is a live value: an event `TripStatusChanged` changes what the place shows, with the channel away a change shows within `cfg.app.poll_interval_s` and the place says that the channel is late (N-08), an older reading never replaces a newer state, nothing is read while the app is hidden, and the trip is read again when the app comes back | Widget tests with the played channel |
| AC-24-m | A search after a driver gave the trip back is told as such, with its time from the new beginning: while the place shows the trip, and after a start of the app. A first search is never told so. A test of the server holds the two moments of §3.16 under both cultures | Widget tests, and the test of the server |
| AC-24-n | The button that cancels asks once. "No" changes nothing. "Yes" sends the reason `rider_changed_mind`, and after 204 the app shows the home with the trip points as they were and follows no trip. After `trips.invalid_transition` it shows what the trip is now. Without an answer the trip stays as it is shown. No trip is shown as cancelled before the server said so | Widget tests |
| AC-24-o | In `NoDriverFound` the place says so and offers both ways. To request again shows the home with the places of the trip, its type selected when the new estimate has it, and a new estimate. Nothing is requested before the rider presses the button (F-05 section 4). A place without a name in the memory is named as a point under a pin | Widget tests |
| AC-24-p | From `Accepted` on the place shows what the table in §3.13 says for each state, for a trip that the administration cancelled and for a completed one, and nothing of what §3.13 excludes | Widget tests, and the pictures |
| AC-24-q | The home asks `GET /trips/current` at each moment of §3.9 and at no other, and it can be used before the answer came. While the app follows a trip the sheet shows the link in place of the trip points, with the state in words, and it leads to the place. A trip that another phone requested appears, and an ended trip that nobody saw shows its end in the link. After a start of the app the home shows the link and does not open the place by itself | Widget tests, and the pictures |
| AC-24-r | The place of the trip has an address without an identifier, a point or a text. Without a trip that the app follows it leads to the home, and nobody who is registering or blocked reaches it. The way back from the place leads to the home, and the search goes on | `places_test.dart`, `navigation_test.dart`, and the tests of the rider app |
| AC-24-s | Nothing new is stored on the phone: no estimate, no trip, no key and no place is in a store, and the log of the app holds no place and no line of a route. Every new screen and state is in `playedScreens`, every text is in both ARB files, and `python tools/app_rules.py` and the stage `apps` pass | The tests of the leaks, and the stage |
| AC-24-t | The played server answers the estimate, the request, the open trips, the reading and the cancellation as the real one does, with every answer of §3.6 and §3.8, and each method of the client that this plan uses is tried against it. The codes of the errors that the app decides by are in the core | Tests in `packages/core` |
| AC-24-u | On a computer with more than 8 processors the tests of the stage `server` run with `DOTNET_PROCESSOR_COUNT` at 8, unless somebody set the variable, and on a smaller one as before. No test changed for it. `python tools/ci.py all` passes on the owner's computer | The tests of the tool, and the times in the progress log |
| AC-24-v | The trial `waiting` passes twice on the computer with what §3.20 says, and the trials `apps`, `sending`, `notifications`, `maps` and `trip` pass after it | The trials with their times |
| AC-24-w | No line under `src/` changed, and neither description of the interface: 50 operations, and the same events. No page of the panel changed, no permission of staff, no role, no state of a trip and no way between two states. The driver app shows what it showed, and no app has a new permission. After a run of the stage `server` at least 5,000 of the 16,384 ports are free | `git diff`, the stage `apk`, and the numbers in the progress log |
| AC-24-x | The guide, the specification, the register and the questions hold what §4 says, `Q-133` stands before PLAN-41 with what §3.19 says, and the checker passes with 24 of 24 | The checker |
| AC-24-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, the scratch folder of the plan is gone, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-24-z | The test environment runs the merge of this plan, as §3.21 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trials passed there, with a request, a wait, a search that ended and a cancellation. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.21 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The driver, the vehicle, the trip code, the vehicle on the map, the arrival time and the way to call | PLAN-25 |
| The cancellation with a reason (S-R-10), and every cancellation after the acceptance | PLAN-25 |
| The payment and the rating | PLAN-25 |
| The history of the trips, the invoice and the screen of the notifications | PLAN-26 |
| The offer card and every screen of the driver | PLAN-27 to PLAN-30 |
| A page of staff with the trips and the search | PLAN-32 |
| The exception for an old app version in an open trip | PLAN-41, with `Q-133` |
| The load of the estimates and of the requests | PLAN-43 |
| A request on a real phone, with a real driver | PLAN-44 |
| A second payment method | Wave 2 |
| A booking, a trip with a return, stops and preferences | Wave 3, from PLAN-60 on |
| The request in a browser | PLAN-73 |
| The end of a search on the waiting screen | Nowhere before its question is answered: nothing of it is sent to an app |
| A new operation, a new member of an answer, or a new setting | Nowhere in this plan: the interface and the server stay as they are |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-24)`.

1. The time of the server: its name and its interface in `packages/core`, which answers renew it, what reads the form of the header, and how a test gives the played server another clock.
2. The numbers on a screen: the form of an amount with its groups and the names of the currency in both languages, of a distance, of a duration and of a capacity, the forms of their words, and where they live.
3. The state of the estimate in the rider app: its form, when it asks, what becomes of an older answer, and how the selection survives a new answer.
4. The sheet of S-R-07: where the points, the types, the numbers of the route, the payment method, the sentence and the button stand, what scrolls and what stays, and how the map shows the line.
5. The end of an estimate: what the sheet shows of the amounts of before, and its words.
6. The words and the look of each row of §3.6, and the count of a limit.
7. The request: where the key lives, what is locked while a request is on its way, the words of the button, and what a new try keeps.
8. The open trip in the rider app: the form of the state that the home and the place watch, how it holds the live value, and how it lets a trip go.
9. The place of the trip: its address in the navigation, its sheet in the search, how the time of the search ticks, and what the way back does.
10. The cancellation in the search: the words of the question, and what the app does with each answer.
11. "No driver found" and the new request: the words, how the places and the type come back to the home, and what names a place that the memory does not know.
12. The seam to PLAN-25: the words of each state from `Accepted` on, of a cancellation by the administration and of a completed trip.
13. The link on the home: its words, what it shows of an ended trip that nobody saw, and what the sheet hides while a trip is followed.
14. The texts of the screens: their keys and their words in both languages, with the words of the glossary.
15. What the tests play: the estimates and the trips of the played server with their refusals, how a test moves a trip from state to state and tells its event, and the clock of the played server.
16. The trial `waiting`: where its file stands, what drives the rider, its numbers of phones, the search time of its own server, and what it prints.
17. The guard at the server and the stage `server`: the test of the two moments, and how `tools/ci.py` sets the variable.
18. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A rider requests a trip for an amount that he did not see | A request needs a shown estimate that has not ended, and a press. A new estimate never requests by itself, and a test tries every way to a request |
| One press makes two trips | One key for a press, the same key at a new try, the lock of the button, and the one open trip of the server |
| A request whose answer was lost leaves a trip that the app does not show | `GET /trips/current` at the start, after the connection came back, and after `trips.active_trip_exists` |
| A phone with a wrong clock ends every estimate at once, or counts a search wrong | The time of the server, with tests of a phone that is an hour off. The server stays the judge |
| The header of the time does not arrive behind a proxy | The difference stays zero then, and the app works as with the clock of the phone. The trial asks at the server and in the test environment whether the core measured it |
| The app shows a state that the server does not have | The state comes from the server alone, a live value never goes back, and nothing is shown as cancelled before the answer |
| A rider cannot leave a search | The cancellation in the search needs no screen of PLAN-25, and the search ends by itself at the server |
| The sheet hides the button or cuts a text at 130 percent | The button stays in sight, and the pictures are looked at in both languages |
| A driver accepts, and the rider has a place without a driver until PLAN-25 | §3.13 says what shows, the report says so, and the trip code comes as an SMS. No driver app can accept yet |
| The two moments stop being equal at the server | The test of the server |
| The trial in the rider app breaks a stage or a rule of the apps | P-2 tries an empty one first. When it cannot stand there, it stands in `packages/core`, and the report says so |
| A failed run of the trial leaves an open trip in the test environment | The trial ends what its rider has open at its beginning, and switches its catalog off at the end |
| The cap of the stage `server` hides a test that is too slow | No test changes, the pipeline runs as before, and the times of each part stand in the report |
| The stage `server` grows towards the limit of its job | This plan adds one test of the server. Above 17 minutes a part gets faster before the merge, and no test gets weaker |
| The release in the test environment meets a change of the neighbour | §3.21: only a release of the neighbour's own is accepted, and only with the word of the owner |
