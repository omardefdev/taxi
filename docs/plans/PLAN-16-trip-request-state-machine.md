# PLAN-16 — The trip: its request and its states

| | |
| --- | --- |
| Wave | 1 (The first release). Its third plan |
| Depends on | PLAN-15 (the estimate that a request names, and the fare of a distance and a time). It starts from `main` at `aeb678e`, which holds PLAN-13A and the requests that put the test environment on a host of the owner |
| Unblocks | PLAN-18 (the dispatch gives a trip its driver), PLAN-19 (the notifications follow the events of a trip), PLAN-20 (the trip code, the invoice and the rating), PLAN-21 (the measured distance of the final fare), PLAN-24, PLAN-25 and PLAN-28 to PLAN-30 (the screens of both apps), PLAN-32 (the trips in the panel) and PLAN-35 (the cash of a day) |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer and the green run. No page, no screen, no host and no phone take part |
| Written | 2026-12-27 |
| Execution prompt | `docs/plans/execution/PLAN-16-AGENT-PROMPT.md` |

## 1. Goal

A rider turns an estimate into a trip. From then on the trip is one record with one state, and one function moves it: from the search to a driver, to the pickup point, through the ride, to the cash, and to its end. Every step leaves a trip event that never changes, tells the other modules through the outbox, and tells both apps through the realtime channel, all in the transaction of the step.

This plan builds the nine states of the first release and every step between them, the rules of the cancellation, the report about a rider who did not come, the cash that the driver confirms with the record of its payment, and the help of staff for a driver whose phone is gone.

It builds the trip, and not what moves around it. Nothing looks for a driver yet: PLAN-18 does. The trip code, the invoice and the rating come with PLAN-20, the measured distance with PLAN-21, the notifications with PLAN-19, the screens with PLAN-24 to PLAN-30, and the pages with PLAN-32. Where the machine needs one of them, this plan leaves a seam that stands on the safe side until its plan comes.

Gate G0 is still open, by the decision D-259 of the owner. This plan needs no host and no phone.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «وحدات الخادم», «نموذج البيانات» with `Trip`, `TripEvent` and `Payment`, and «دورة حياة الرحلة» |
| `docs/plans/ROADMAP.md` | The row of PLAN-16, and the rows of PLAN-17 to PLAN-21, PLAN-24, PLAN-25, PLAN-28 to PLAN-30, PLAN-32 and PLAN-35 |
| `docs/spec/05-trip-lifecycle.md` | The states, the transitions T-01 to T-09, the rules of the cancellation, the help from staff, and the timeouts |
| `docs/spec/features/F-05-trip-request.md`, `F-08-driver-trip-control.md`, `F-09-cash-payment.md` | The request, the steps of the driver, and the cash: the three features that name this plan |
| `docs/spec/features/F-02-service-types.md`, `F-04-fare-estimate.md`, `F-10-trip-history.md`, `F-15-admin-catalog.md`, `F-16-admin-people-manual-assignment.md`, and the capabilities C-02, C-05, C-08 and C-15 | What a request takes from an estimate, and what the dispatch, the trip code, the final fare, the history and the panel will ask of a trip |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md`, `09-non-functional.md`, `10-compliance.md`, `11-open-questions.md` | Sections 1 to 5, 7 to 10 and 13 of the conventions. The rules RL-1 to RL-6. The rows of the settings and of the permissions that §3 names. N-31 and R-04. `Q-02`, `Q-03`, `Q-04`, `Q-30`, `Q-33` and `Q-116` with their defaults |
| `docs/DECISIONS.md` | D-259 (wave 1 before gate G0), D-059 to D-072 (the events), D-133 to D-148 (the realtime channel), D-149 to D-165 (the locations), D-283 to D-307 (PLAN-15), above all D-292, D-293 and D-306 |
| `docs/dev/README.md`, `reports/plan15-final-report.md`, `reports/plan13a-final-report.md`, `reports/gate-g0.md` | Sections 4, 5, 7 and 8 of the guide. What PLAN-15 tells this plan. Where the test environment stands |
| `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Payments`, `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Catalog`, `src/Taxi.Modules.Identity/Application/Sessions.cs` | The two empty modules, the stored points of the drivers, the estimate, and who asks for an open trip |
| `src/Taxi.Shared` in `Trips`, `Catalog`, `Tracking`, `Events`, `Realtime`, `Requests`, `Api`, `Staff`, `Audit`, `Errors`, `Settings` and `Primitives`, and `src/Taxi.Persistence` | The interfaces, the events with their outbox and inbox, the realtime channel, the caller, the actor, and the base of a database context |
| `tests/`, `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/ci.py` | The helpers of the tests, the description of the interface with the client of the apps, the migrations, and the pipeline |

**Facts**

- `main` equals `origin/main` at `aeb678e`. Its tree is clean. Gate G0 is open, and D-259 holds the words of the owner about it.
- The test environment stands on a host of the owner since 2026-12-26. Its pipeline is not connected, so a merge releases nothing there by itself. This plan does not touch it.
- The modules `Trips`, `Payments` and `Dispatch` have their entry type and nothing else: no table, no path, no setting and no code of an error.
- `IOpenTrips` of `Taxi.Shared/Trips` asks whether an account is in a trip. Nobody implements it. The module `Identity` asks it when a driver signs in on another device, and takes a missing answer for "no".
- `IEstimates.GetAsync` gives a rider's own estimate: both places, the planned metres, seconds and line, the service type, the fare, the version of the fare rule with its number, and its end. It refuses with `common.not_found`, `catalog.estimate_expired` or `catalog.service_type_unavailable`. Reading does not use an estimate up, and the server deletes an estimate 60 minutes after its end.
- `IFares.FindAsync` gives the fare of whole metres and whole seconds by one version, with five parts that add up to it exactly. It also answers for a version that has ended.
- `IServiceArea.IsServedAsync` says whether a trip may start at a point. `IServiceTypes.FindAsync` gives the names, the capacity, the dispatch mode and the switch of a type. `IVehicles.FindAsync` gives the plate, the names of the vehicle type, the seats, the colour, the mark and the service type of a vehicle. Nothing says who drives a vehicle.
- `ICatalogUse` lets a module say that it uses a service type, a vehicle or a zone, with a sentence for the page of the refusal. Only the fare rules answer today.
- The codes of the catalog are declared inside its module. Another module cannot throw one of them.
- Each module has a database context and a transaction of its own, and no transaction holds two modules. What one module tells another goes through the outbox, and a handler that writes has an inbox that drops a second delivery.
- The base of a database context raises the row version of a record with every change, and turns a lost race into `common.version_conflict`.
- An event is published before the save of its change, with the trip as its ordering key and the row version as its sequence. `IRealtimeSender.SendWithChange` stores a message with a change. Only `ChannelTested` is registered as an event of the channel. Conventions section 2 names `TripStatusChanged` for both apps.
- The module `Tracking` stores the points that the driver app sends, one for a driver and a measured time, each with the mark of a mock location and with the moment of its arrival. `ILocationReports` counts points and tells no place. Nothing gives another module the newest place of a driver. Redis is not in the system yet.
- The table of conventions section 5 has `trips.invalid_transition`, `trips.active_trip_exists` and `trips.not_at_pickup`. The code declares none of them. `common.idempotency_key_required` and `common.idempotency_key_reused` are declared, nothing uses them, and nothing keeps an answer for a key.
- `cfg.trip.max_active_per_rider` with 1, `cfg.trip.arrival_radius_m` with 150, `cfg.trip.no_show_wait_min` with 10, `cfg.trip.attention_payment_min` with 15, `cfg.trip.cancel_fee` with 0, `cfg.security.trip_requests_per_h` with 10 and `cfg.security.idempotency_ttl_h` with 24 are rows of the settings file. The code declares none of them. A rule of that file says that a trip keeps the values it started with.
- `perm.trips.trip.cancel` is in the roles `SystemAdmin`, `OperationsSupervisor` and `CustomerService`. `perm.trips.trip.assist` is in `SystemAdmin` and `OperationsSupervisor`. Both are constants of the code, and no code asks for them yet.
- The audit log takes an entry before the save of a change, and the database refuses a change and a deletion of an entry with a trigger.
- Work that runs by itself is a round with a `RunAsync` and a background service around it. A test server does not start it, and a test runs one round.
- Conventions section 4 says that a number that people see is a field of its own, and never the UUID: the trip number is one of them. F-10 lists it among the data of a trip.
- The three features that name this plan belong to more plans: F-05 to PLAN-16, PLAN-18, PLAN-24 and PLAN-28, F-08 to PLAN-12, PLAN-16, PLAN-28 and PLAN-29, F-09 to PLAN-16, PLAN-25 and PLAN-30. Of F-09 only this plan works on the server. C-05 belongs to PLAN-20 and PLAN-29, and C-15 to PLAN-15 and PLAN-21.
- `Q-02`, `Q-03`, `Q-04` and `Q-33` belong to the company, are open, and are needed before this plan. Their defaults: no fee for a cancellation, the reasons of the lifecycle file, a wait of 10 minutes after which staff cancel for a rider who did not come, and help from supervisors with a reason. `Q-116` belongs to the team: an estimate starts one trip. `Q-30`, about a rider who pays less, is needed before PLAN-30.
- The stage `server` runs about 1,450 tests for each culture. At the end of PLAN-15 one run of it left 13,404 of the 16,384 ports of Windows free. In the request of PLAN-13A the two jobs of the server took 573 s and 453 s, the job of the apps 214 s, and the stage `deploy` 329 s.

These facts were read in the repository on 2026-12-27. None of them comes from a page of somebody else. P-2 confirms what a computer can confirm.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The trip and what it keeps

- A trip is one row of `trips.trips`. It has an identifier, a UUID v7, and a **trip number** that people see: a whole number that grows with every trip `[proposed]`. The numbers may have gaps.
- A trip belongs to one rider. It names the estimate that it came from, and an estimate starts one trip (`Q-116`).
- A trip copies what must stay as it was:

| From | What the trip keeps | When |
| --- | --- | --- |
| The estimate | The pickup point, the destination, the planned metres, seconds and line, the estimated fare, and the version of the fare rule with its number | At the request |
| The service type | Its identifier, both names, the capacity and the dispatch mode | At the request |
| The settings | The arrival radius, the wait before a report of §3.12, and the minutes of §3.14 | At the request |
| The vehicle | Its identifier, the plate, both names of its type, the colour and the mark, beside the driver | At `Accept`. Gone again at `GiveBack` |
| The end | The metres and the seconds that count, the method of the distance, and the final fare with its five parts | At `End` |
| The cash | The received amount, what is uncollected, and who confirmed | At `Complete` |
| Every step | The moment of each state | At the step |

- The payment method is `Cash`, the one value of the first release.
- A trip is never deleted, and the database refuses a deletion (R-04). An account that is deleted keeps its trips: a trip holds identifiers, and no name and no phone number.
- The type of a trip in the code is a class and no record, because a trip holds two places of a person.

### 3.2 The states

| State | Open | Held by a driver | End state |
| --- | --- | --- | --- |
| `Requested` | Yes | No | No |
| `Searching` | Yes | No | No |
| `Accepted` | Yes | Yes | No |
| `Arrived` | Yes | Yes | No |
| `InProgress` | Yes | Yes | No |
| `AwaitingPayment` | Yes | Yes | No |
| `Completed` | No | No | Yes |
| `Cancelled` | No | No | Yes |
| `NoDriverFound` | No | No | Yes |

- These are the nine states of the first release, with the identifiers of the glossary. A table stores the name. `Scheduled` belongs to the third release and is not in the code.
- `Requested` is brief: the request leaves it at once (§3.5), so nobody reads a trip in it.
- "Open" is what T-01, `IOpenTrips` and the limit of a rider mean. "Held" is what the limit of a driver means.

### 3.3 The steps and the one function

| Step | Lifecycle | From | To | Who acts | Arrives through |
| --- | --- | --- | --- | --- | --- |
| `StartSearch` | T-01 | `Requested` | `Searching` | Rider | `POST /trips`, inside the request |
| `Accept` | T-03 | `Searching` | `Accepted` | Driver | The interface of §3.8 |
| `EndSearch` | T-04 | `Searching` | `NoDriverFound` | System | The interface of §3.8 |
| `Arrive` | T-05 | `Accepted` | `Arrived` | Driver | `POST /trips/{id}/arrive` |
| `Start` | T-06 | `Arrived` | `InProgress` | Driver | `POST /trips/{id}/start` |
| `End` | T-07 | `InProgress` | `AwaitingPayment` | Driver, or staff for the driver | `POST /trips/{id}/end`, and §3.13 |
| `Complete` | T-08 | `AwaitingPayment` | `Completed` | Driver, or staff for the driver | `POST /trips/{id}/cash-payment`, and §3.13 |
| `Cancel` | T-09 | `Searching`, `Accepted` or `Arrived` | `Cancelled` | Rider, or staff | `POST /trips/{id}/cancel`, and §3.13 |
| `GiveBack` | T-09 by the driver | `Accepted` or `Arrived` | `Searching` | Driver | `POST /trips/{id}/cancel` |

- **One function performs every step.** In one transaction it reads the trip, checks who acts and the state, checks the guard of the step, changes the trip on the condition that its state and its row version are still the ones it read, writes the trip event of §3.4, publishes the event of §3.15, and sends the message of the realtime channel.
- Nothing else in the code sets the state of a trip. A check of the code guards that.
- Every other pair of a state and a step is refused with `trips.invalid_transition`. Who loses a race for a trip gets the same code, and never `common.version_conflict`.
- A step that is refused changes nothing: no row, no event, no message and no entry.
- A step that comes again after it succeeded finds the next state and is refused in the same way. The app then reads the trip. The two paths of §3.6 answer their first answer instead.
- The names of the nine steps are fixed. A trip event stores them.

| The caller | Answer |
| --- | --- |
| Is no party of the trip | `common.not_found` |
| Is a party, and the step belongs to the other kind of account | `common.permission_denied` |
| Is the right party, and the state does not allow the step | `trips.invalid_transition` |
| Is the right party in the right state, and the guard of the step fails | The code of the guard |

- The **parties** of a trip are its rider, and the driver who holds it. A driver stays a party of a trip that ended while he held it. A driver who gave a trip back is no party of it any more.

### 3.4 The trip event

- Every step writes one row of `trips.trip_events`: the trip, the step, the state before and after, the row version of the trip after the step, who acted, and the moment. The first row of a trip is its creation, with no state before it. A report of §3.12 writes a row too, and changes no state.
- Who acted is a rider, a driver, a staff member or the system, with the account. When staff act for a driver, the row names both.
- A row holds what belongs to its step: the driver and the vehicle of `Accept`, the driver of `GiveBack`, the code and the text of a reason, and the reason of a lower amount.
- A row is never changed and never deleted, and the database refuses both.
- A row holds no place. The text of a reason stands in its row and in the audit entry of §3.13, and nowhere else: in no event, no log and no answer of a path.

### 3.5 The request of a trip

`POST /trips` is for riders alone. Its body names an estimate and the payment method. The checks run in this order, and the first that fails answers:

| Order | Check | Refusal |
| --- | --- | --- |
| 1 | The header `Idempotency-Key` holds a UUID | `common.idempotency_key_required`, or `common.validation_failed` for a text that is none |
| 2 | The key is new for this rider (§3.6) | The first answer again, or `common.idempotency_key_reused` |
| 3 | The body names an estimate, and the payment method `Cash` | `common.validation_failed` |
| 4 | The rider has fewer open trips than `cfg.trip.max_active_per_rider` | `trips.active_trip_exists` |
| 5 | The rider created fewer trips in the last 60 minutes than `cfg.security.trip_requests_per_h` | `common.rate_limited`, with the time to wait |
| 6 | The estimate is the rider's own, has not ended, and its service type is switched on | The three refusals of `IEstimates`, as they come |
| 7 | No trip names this estimate | `trips.estimate_used` |
| 8 | The pickup point is still served | `catalog.outside_service_area`, from the module `Catalog` |

- From the fourth check on, the requests of one rider wait for each other, and the second check is asked again there. So two requests at one moment never give a rider one trip more than the setting allows.
- A request that is refused creates nothing and does not count for the fifth check. Only a trip that was created counts.
- An index of the database is the second guard of the seventh check.
- After the checks the trip is created in `Requested` with what §3.1 says, and `StartSearch` follows in the same transaction. The answer is 201 with the trip as §3.7 shows it to its rider, in `Searching`.
- From then on nothing ends the search by itself: see §3.8.

### 3.6 A request that is sent twice

- Two paths of this plan need the header `Idempotency-Key`: `POST /trips` and `POST /trips/{id}/cash-payment`. PLAN-18 adds the acceptance of an offer.
- A key belongs to one account and one path. The same key of another account, or on another path, is another key.
- The same key with the same body gets the first answer again, with its status, and nothing changes. The same key with another body gets `common.idempotency_key_reused`.
- Only the answer of a change that was saved is kept. A refusal is not kept: a request that comes again is checked again.
- The answer is stored in the transaction of the change. Two requests with one key at the same moment make one change, and both get the same answer.
- An answer is kept for `cfg.security.idempotency_ttl_h` hours. Then a round removes it, and the key is new again.
- The store is built once, where PLAN-18 and the plans of the second release take it: beside the outbox, with a table in the schema of the module that uses it.
- A stored answer of a request holds the two places of its trip. It stands in no log, and it goes with the removal.

### 3.7 Reading a trip

- `GET /trips/{id}` shows a trip to a party of it. For everybody else the trip does not exist.
- `GET /trips/current` gives the open trips of the caller as a list, the newest first: none, one, or for a rider as many as the setting allows. A driver gets the trip that he holds.
- Both paths change nothing. An app may ask them every `cfg.app.poll_interval_s` seconds while the channel is away (N-08).

| What an answer holds | Rider of the trip | Driver who is a party of it |
| --- | --- | --- |
| The identifier, the trip number, the state, the row version as `sequence`, and the moments of the states | Yes | Yes |
| The pickup point, the destination, and the planned metres, seconds and line | Yes | Yes |
| The service type with its name in the language of the request, and its capacity | Yes | Yes |
| The estimated fare and the payment method | Yes | Yes |
| The vehicle: the plate, the name of its type, the colour and the mark | Only in `Accepted`, `Arrived`, `InProgress` and `AwaitingPayment` (RL-4) | Yes |
| The final fare with its five parts, the metres and seconds that count, and the method | From `AwaitingPayment` on | From `AwaitingPayment` on |
| The received amount and what is uncollected | In `Completed` | In `Completed` |
| Who cancelled, and the code of the reason | In `Cancelled` | In `Cancelled` |
| From when a report of §3.12 is possible, and whether one was made | No | In `Arrived` |
| The text of a reason, and the reason of a lower amount | Never | Never |

- The name and the phone number of the other party (RL-3, RL-4) and the trip code are not in this plan: PLAN-20 and PLAN-25 add them.

### 3.8 A driver for a trip, or none

The dispatch of PLAN-18 gives a trip its driver. This plan builds what it will call, as an interface of `Taxi.Shared/Trips`:

| Question | Answer |
| --- | --- |
| What does the search of a trip need? | For a trip in `Searching` alone: the pickup point, the service type, the dispatch mode that the trip keeps, since when it searches, and the drivers who gave it back |
| `Accept`: this driver takes the trip with this vehicle | Done. Or: the trip does not search any more, the driver holds another trip, the driver gave this trip back, or the vehicle is unknown |
| `EndSearch`: no driver was found | Done. Or: the trip does not search any more |

- The answers are values and no exceptions, because the caller turns them into codes of its own, such as `dispatch.offer_no_longer_open`. A trip that nobody knows answers like one that does not search any more.
- `Accept` gives the trip its driver and its vehicle, with what §3.1 keeps of it from `IVehicles`.
- **A driver holds at most one trip at a time.** The function checks it, and an index of the database is the second guard.
- "Since when it searches" begins with the request, and begins again with every `GiveBack`.
- Whether a driver is online, near, and of the right service type is the business of the dispatch and not of the trip.
- Nothing in this plan calls `Accept` and `EndSearch` but its tests. Until PLAN-18, a trip stays in `Searching` until its rider or staff cancel it.
- The pickup point leaves the module through this interface and through §3.7 alone.

### 3.9 The steps of the driver

**Arrive.** The newest place of the driver decides, and nothing that the request says.

- A question of `Taxi.Shared/Tracking` gives the newest point of a driver that arrived at the server in the last 60 seconds `[proposed]`. A point that the phone calls a mock location does not count. The module `Tracking` answers from its stored points, and PLAN-17 moves the answer to its fast store.
- The step passes when that place lies within the arrival radius that the trip keeps, measured to the pickup point as a straight line.
- Else the answer is `trips.not_at_pickup`. It says how many whole metres lie between them when a place is known, and nothing about a distance when none is.

**Start.** The body holds the code that the rider told the driver.

- The state is checked before the code (C-05/AC-3).
- One question inside the module asks whether this is the code of this trip. Until PLAN-20 builds the codes, its answer is "no" for every code. **So no trip starts outside a test before that plan.**
- A wrong code is `trips.code_wrong`. PLAN-20 adds the attempts and the lock.

**End.** The step calculates the final fare, once.

- The seconds that count are the whole seconds from `Start` to `End`. A part of a second is dropped.
- The metres that count are the planned metres of the estimate, and the trip stores the method `Planned`. PLAN-21 brings the measured distance with its own methods.
- The final fare comes from `IFares` with the version that the trip keeps, also when a newer version is in force (C-08/AC-3). The trip stores it with its five parts.
- After `End` the final fare never changes. No path and no interface changes it (C-15/AC-7).
- When `IFares` does not know the version, the step fails with `common.unexpected_error`, and the trip stays in `InProgress`.

### 3.10 The cash and the payment

`POST /trips/{id}/cash-payment` is the word of the driver that the cash is in his hand. Its body holds the received amount with its code, and a reason when the amount is lower. It needs the header of §3.6.

| Rule | Refusal |
| --- | --- |
| The code of the currency is the one of the final fare. The amount is not below zero and has at most two decimals | `common.validation_failed` |
| The amount is not above the final fare | `common.validation_failed`, with both limits |
| An amount below the final fare comes with a reason of 1 to 200 characters | `common.validation_failed`, at the reason |

- Then `Complete` follows. The trip keeps the received amount, what is **uncollected**, which is the final fare less the received amount, and who confirmed. The reason of a lower amount stands in the trip event (§3.4). A reason that comes with the full amount is not kept.
- A trip is completed once, so it has exactly one confirmed payment (F-09 BR-2).
- The module `Payments` hears `trips.trip.completed.v1` and stores one payment in `payments.payments`: the trip, the rider, the driver, the method, the due amount, the received amount, what is uncollected, the status `Confirmed`, the moment, and who confirmed. A second delivery of the event stores nothing.
- A payment is never changed and never deleted, and the database refuses both (F-09 BR-6, R-04).
- What is uncollected blocks nobody (F-09 BR-4). Every amount is a decimal, and nothing rounds one.

### 3.11 The cancellation

| State | Rider of the trip | Driver who holds it | Staff with `perm.trips.trip.cancel` |
| --- | --- | --- | --- |
| `Searching` | `Cancel` | No driver holds it | `Cancel` |
| `Accepted`, `Arrived` | `Cancel` | `GiveBack` | `Cancel` |
| `InProgress`, `AwaitingPayment` | Refused | Refused | Refused |
| An end state | Refused | Refused | Refused |

- Each cell that says "Refused" is `trips.invalid_transition`. A driver who does not hold a trip is no party of it (§3.3).
- The reasons are the fourteen codes of the lifecycle file, section 3: five of the rider, four of the driver, and five of the administration (`Q-03`). A code of another actor is refused with `common.validation_failed`.
- The codes `rider_other`, `driver_other` and `admin_other` need a text of 1 to 200 characters. A text beside another code is not kept.
- **`Cancel`** ends the trip. The trip keeps who cancelled and the code of the reason. A driver who held it is free at once, and stays a party of it.
- **`GiveBack`** sends the trip back to the search. The driver and the vehicle leave the trip, with the moments of his acceptance and arrival and with the note of a report. The rows of the trip events stay. The driver is free at once, and can never take this trip again.
- No cancellation charges anybody (`Q-02`). `cfg.trip.cancel_fee` stays a row of the settings file that no code declares.

### 3.12 A rider who does not come

- `POST /trips/{id}/no-show` is the report of the driver who holds a trip in `Arrived`. In another state it is refused with `trips.invalid_transition`.
- Before the minutes that the trip keeps have passed since `Arrive`, the answer is `trips.no_show_too_early`, with the seconds that are left.
- The report notes its moment on the trip, once, and writes one row of the trip events under the name `ReportNoShow`, with `Arrived` before and after it. The state does not change. The event `trips.trip.attention_needed.v1` goes out with the reason `RiderNoShow`. A second report answers like the first and adds nothing.
- Staff then call the rider and cancel with `admin_rider_no_show` (`Q-04`). The notification of staff comes with PLAN-19.

### 3.13 What staff do for a trip

An interface of `Taxi.Shared/Trips` takes an `Actor`. PLAN-32 builds its pages on it.

| Act | Permission | Step | What it needs |
| --- | --- | --- | --- |
| Cancel a trip | `perm.trips.trip.cancel` | `Cancel` | One of the five codes of the administration, and a text with `admin_other` |
| End a trip for its driver | `perm.trips.trip.assist` | `End` | A reason of 1 to 200 characters |
| Confirm the cash for its driver | `perm.trips.trip.assist` | `Complete` | The amount with the rules of §3.10, and a reason of 1 to 200 characters |

- Each act asks for its permission in its first line (`Q-33`).
- The trip event names the staff member, and for the two acts of help the driver too.
- Each act writes an entry into the audit log: `trips.trip.cancelled`, `trips.trip.ended` and `trips.trip.completed`, with the trip, the states, the code and the text of the reason, and the amounts. An entry holds no place.
- A step of a rider or of a driver writes no entry: the trip event is its record.

### 3.14 A payment that nobody confirms

- A round of the module looks for trips that have been in `AwaitingPayment` longer than the minutes they keep, and that have no note of it.
- For each one it notes the moment on the trip and publishes `trips.trip.attention_needed.v1` with the reason `PaymentNotConfirmed`.
- It happens once for a trip, also when two servers run the round at the same moment, and also after a restart, because the round reads nothing but the database.
- The state does not change. What staff see of it comes with PLAN-19 and PLAN-32.

### 3.15 What the other modules hear and ask

| Event | When | What it holds beside the trip |
| --- | --- | --- |
| `trips.trip.search_started.v1` | `StartSearch` | The rider, the service type, the dispatch mode |
| `trips.trip.accepted.v1` | `Accept` | The rider, the driver, the vehicle |
| `trips.trip.no_driver_found.v1` | `EndSearch` | The rider |
| `trips.trip.driver_arrived.v1` | `Arrive` | The rider, the driver |
| `trips.trip.started.v1` | `Start` | The rider, the driver |
| `trips.trip.ended.v1` | `End` | The rider, the driver, the final fare |
| `trips.trip.completed.v1` | `Complete` | The rider, the driver, the method, the due amount, the received amount, what is uncollected, and who confirmed |
| `trips.trip.cancelled.v1` | `Cancel` | The rider, the driver when one held it, who cancelled, the code of the reason, and the state before |
| `trips.trip.returned_to_search.v1` | `GiveBack` | The rider, the driver who gave it back, and the code of the reason |
| `trips.trip.attention_needed.v1` | §3.12 and §3.14 | The reason: `RiderNoShow` or `PaymentNotConfirmed` |

- The first nine names are those of the lifecycle file. The tenth is `[proposed]`. Their records stand in `Taxi.Shared/Trips`.
- **No event holds a place, a line, the text of a reason, a name, a phone number or a trip code.** A reason travels as its code.
- `TripStatusChanged` is the event of the realtime channel, for both apps. It holds the new state, and its envelope the trip and the sequence. It goes out with the change of every step, to the parties that the trip has after the step (§3.3): always its rider, and its driver when it has one. So the driver of a trip that was cancelled or completed gets it, and after `GiveBack` no driver does.
- `IOpenTrips` answers from the trips: a rider with a trip in an open state, and a driver who holds one.
- The module says through `ICatalogUse` that it uses a service type that a trip names, and a vehicle that a trip or a trip event names, in any state, with a sentence in both languages (F-15/AC-3).

### 3.16 Settings and codes

| Setting | Default | Allowed `[proposed]` | Who reads it |
| --- | --- | --- | --- |
| `cfg.trip.max_active_per_rider` | 1 | 1 to 5 | A request |
| `cfg.security.trip_requests_per_h` | 10 | 1 to 100 | A request |
| `cfg.security.idempotency_ttl_h` | 24 | 1 to 72 | The removal of §3.6 |
| `cfg.trip.arrival_radius_m` | 150 | 30 to 1000 | A request, for the trip |
| `cfg.trip.no_show_wait_min` | 10 | 1 to 60 | A request, for the trip |
| `cfg.trip.attention_payment_min` | 15 | 1 to 120 | A request, for the trip |

- No app receives one of them: an answer of §3.7 says what an app needs.

| Status | Code | When | Before this plan |
| --- | --- | --- | --- |
| 409 | `trips.invalid_transition` | The state of the trip does not allow the step | A row of the table |
| 409 | `trips.active_trip_exists` | The rider has as many open trips as the setting allows | A row of the table |
| 409 | `trips.not_at_pickup` | The driver is too far from the pickup point. `distanceMetres` when a place is known | A row of the table |
| 409 | `trips.estimate_used` | The estimate started a trip already. The app asks for a new one | New `[proposed]` |
| 409 | `trips.no_show_too_early` | The wait at the pickup point is not over. `Retry-After` in seconds | New `[proposed]` |
| 422 | `trips.code_wrong` | The code is not the code of this trip | New `[proposed]` |

- `common.idempotency_key_required` and `common.idempotency_key_reused` get their first use.

### 3.17 Checks

| Check | What it guards |
| --- | --- |
| Tests of the machine without a database | Every pair of a state, a step and an actor: each allowed one passes, and each other one is refused with its code (N-31) |
| A check of the code | Only the one function sets the state of a trip |
| Tests of the paths and of the interfaces, under two cultures | §3.5 to §3.14, with a clock that the test moves |
| Tests of races | Two steps for one trip, two requests of one rider, and two trips for one driver at the same moment, many times |
| Tests of the database | The refusals of §3.1, §3.4 and §3.10, and the two indexes |
| A test of the log | No place and no code of a trip stands in a log, an event or an entry, and the text of a reason only where §3.4 says |
| The description and the client | Nine new operations and one new event, and no other change |
| The ports of the tests | A run of the stage `server` leaves enough of them free |

- A test plays what is not built: the dispatch, by calling the interface of §3.8, and the code of a trip. The place of a driver is not played: a test sends points as the driver app does.
- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.18 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Open trip | رحلة مفتوحة | A trip in a state from `Requested` to `AwaitingPayment` |
| Party of a trip | طرف الرحلة | Its rider, or the driver who holds it |
| Trip number | رقم الرحلة | The number of a trip that people see |
| Give back | إعادة الرحلة إلى البحث | The cancellation by the driver, after which the trip looks for another one |
| Uncollected | غير محصَّل | What the received cash is below the final fare |
| No-show report | بلاغ عدم حضور الزبون | The word of the driver that the rider did not come |

These names are fixed: the nine states, the nine steps with `ReportNoShow`, the ten events, `TripStatusChanged`, the six codes of §3.16, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Trips` | The trip with its states, the one function, the trip events, the request, the reading, the steps of the driver, the cancellation, the report, the acts of staff and the round of §3.14, with their migrations |
| `src/Taxi.Modules.Payments` | The payment of a completed trip, from its event, with its migration |
| `src/Taxi.Modules.Tracking` | The newest place of a driver, for §3.9 |
| `src/Taxi.Modules.Catalog` | Only what the eighth check of §3.5 needs |
| `src/Taxi.Shared` | In `Trips`: the ten events, the interface of §3.8 and the interface of §3.13. In `Tracking`: the question of §3.9 |
| `src/Taxi.Persistence`, `src/Taxi.Host` | The store of §3.6, and what an answer needs for the two new facts of §3.16 |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | Nine new operations, one new event, and the client that is written from them |
| `tests/` | The tests of §3.17 |
| `docs/dev/README.md` | Section 7: a step of a trip, a request that is sent twice, the newest place of a driver, and what another module hears and asks of a trip |
| `docs/spec/`, `docs/DECISIONS.md` | The lifecycle, the conventions, the settings, the glossary, F-05, F-08 and F-09 as they are built, the decisions of this plan, and the new questions |
| `reports/` | `plan16-progress.md` and `plan16-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-16-a | Before any change `main` equals `origin/main`, `aeb678e` is its ancestor, its last run is green, and `python tools/ci.py all` passes | The progress log |
| AC-16-b | The first commit of the branch holds the two input files, unmodified | The hash of the commit |
| AC-16-c | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-16-d | Every pair of a state, a step and an actor is tested: each row of §3.3 passes, and each other pair is refused with the code of §3.3 (N-31, F-08/AC-7, F-08/AC-8). A check of the code finds a second place that sets a state | Tests without a database, and the check |
| AC-16-e | A request passes each check of §3.5 in its order, with its refusal. A trip keeps what §3.1 says of its estimate, of its service type and of the settings (F-05/AC-5, F-05/AC-7, F-05/AC-9, F-04/AC-5, F-04/AC-8, F-02/AC-5) | Tests of the path |
| AC-16-f | §3.6 holds for both paths: one key gives one change and equal answers, another body is refused, two requests at one moment make one change, and an old answer goes (F-05/AC-6, F-09/AC-4) | Tests, with a moved clock |
| AC-16-g | A party reads a trip with what §3.7 gives to it, and nobody else finds it. `GET /trips/current` gives the open trips | Tests of both paths |
| AC-16-h | `Accept` and `EndSearch` give each answer of §3.8. A driver never holds two trips, and never takes a trip again that he gave back | Tests of the interface |
| AC-16-i | `Arrive` passes near the pickup point, and is refused far from it with the metres, without a fresh point, and with a mock point. The radius is the one that the trip keeps (F-08/AC-4, F-08/AC-5) | Tests with sent points |
| AC-16-j | `Start` checks the state before the code (C-05/AC-3). A wrong code is `trips.code_wrong`. Without a played code no trip starts | Tests |
| AC-16-k | `End` stores the final fare of §3.9 with its parts, by the version that the trip keeps, and nothing changes it later (C-08/AC-3, C-15/AC-7) | Tests, with a moved clock |
| AC-16-l | The cash follows §3.10: the full amount, a lower one with and without a reason, a higher one, the rider who confirms, and one payment in `payments.payments` after two deliveries (F-09/AC-1 to F-09/AC-4, F-09/AC-6) | Tests |
| AC-16-m | Every cell of the table in §3.11 behaves as it says, for each of the fourteen reasons. After `GiveBack` the trip searches again, and its driver is free (F-08/AC-6) | Tests |
| AC-16-n | A report of §3.12 is refused too early with the seconds, passes after the wait, and goes out once | Tests, with a moved clock |
| AC-16-o | Each act of §3.13 asks for its permission, for each of the five roles, names both in the trip event, and writes its entry (F-16/AC-11 at the interface) | Tests |
| AC-16-p | The round of §3.14 raises a late payment once: with two rounds at one moment, and with a new server (F-09/AC-5 at the event) | Tests, with a moved clock |
| AC-16-q | Each step publishes its event of §3.15 with what the table says and nothing more. `TripStatusChanged` reaches the rider and the driver in the order of the steps | Tests with the outbox and with the channel |
| AC-16-r | `IOpenTrips` answers from the trips, for a rider and for a driver. A service type and a vehicle that a trip names are not deleted (F-15/AC-3) | Tests |
| AC-16-s | The database refuses the deletion of a trip, and a change and a deletion of a trip event and of a payment | Tests that ask the database itself |
| AC-16-t | In 100 races each: of two steps for one trip one wins and the other gets `trips.invalid_transition`, a rider never has more open trips than the setting, and a driver never holds two trips | Tests of races |
| AC-16-u | No place, no line and no code of a trip stands in the log of the server, in an event, in an audit entry or in the text of an error. The text of a reason stands in none of them but the audit entry of §3.13 | A test that reads them |
| AC-16-v | The description of the interface has nine new operations and no other change, the description of the channel has one new event, and the client has their methods | The two differences, and the stage `apps` |
| AC-16-w | No page and no screen changed, nothing under `deploy/`, no permission and no role. The module `Catalog` changed only for the eighth check of §3.5. New migrations stand in the modules `Trips`, `Payments` and `Tracking` alone. They add tables and indexes, and change and remove nothing that was there | `git diff`, and `python tools/db.py check` |
| AC-16-x | After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | The count, in the progress log |
| AC-16-y | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-16-z | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The search for a driver: the candidates, the offers and their times, the acceptance of an offer, and what ends a search | PLAN-18. Until then nothing calls `Accept` and `EndSearch` |
| The notifications of a trip, by the channel, by push and by SMS | PLAN-19, from the events of §3.15 |
| The trip code with its SMS, its attempts and its lock, the invoice, the list of past trips and the rating | PLAN-20 |
| The measured distance, the trace of a trip, the moment of a press without a connection, and the alert for a large difference | PLAN-21 |
| Online and offline, the presence, the fast store of the last place, and the alert for a lost signal | PLAN-17 |
| The name and the phone number of the other party, and the call | PLAN-25 and PLAN-29 |
| The screens of both apps | PLAN-24, PLAN-25 and PLAN-28 to PLAN-30 |
| The pages of the trips, with the manual assignment and the cancellation by staff | PLAN-32, on the interface of §3.13 |
| The cash of a day and its handover | PLAN-30 and PLAN-35 |
| A fee for a cancellation | `Q-02` |
| The electronic payment, the scheduled booking with its state, and the stops | The second and the third release |
| The test environment and its release | The owner, with the tool of PLAN-13A |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-16)`.

1. The tables of the trips, of the trip events and of the payments, with their columns and indexes, and how the brief state `Requested` is saved.
2. How the one function is written, and how the check of the code finds a second place that sets a state.
3. The shape of the interfaces of §3.8, §3.9 and §3.13, and the fields of the ten events inside what §3.15 allows.
4. The store of §3.6: its table, what counts as the same body, how an answer is kept, and its removal.
5. The names of the bodies, of the answers and of the nine operations, and the shape of an answer of §3.7.
6. How the requests of one rider and the trips of one driver wait for each other, and which guards the database holds.
7. How the newest point of a driver is found, and what "fresh" means inside §3.9.
8. The question about the code of a trip inside the module, and how a test plays it without a line of a test in the server.
9. How the database refuses, and how the databases of the tests live with it.
10. The round of §3.14 and the removal of §3.6: their pauses, and what keeps two servers from doing a thing twice.
11. How the module `Payments` stores a payment from the event, and how the refusal of the module `Catalog` for the eighth check of §3.5 reaches the caller.
12. A limit that is marked `[proposed]` in §3 may move when P-2 shows that it is wrong. The decision gives the reason.
13. The texts of the six codes and of the fourteen reasons in both languages, where the lifecycle file does not give them.
14. Which tests share a server, so that the ports of §3.17 stay free.
15. How many migrations there are. They add tables and indexes, and change and remove nothing that was there.
16. Whether `Accept` asks more of a vehicle than that it exists, and how the trip number is given.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| Two steps change one trip at the same moment | The change is conditional on the state and the row version, in one function, and AC-16-t runs the races |
| A trip is charged twice, or a request makes two trips | A key gives one change (§3.6), a trip is completed once, and an estimate starts one trip |
| A change of one module is saved and the one of another is not | No step writes into two modules. A payment follows from the event, and a second delivery stores nothing |
| A place of a rider reaches a log or an event | §3.4 and §3.15 name what a row and an event hold, and AC-16-u reads them |
| A seam is taken for the real thing | No trip starts without PLAN-20, and nothing ends a search without PLAN-18. The final report and the final reply say so in plain words |
| The defaults of the company are not its answers | `Q-02`, `Q-03`, `Q-04` and `Q-33` stay open. The reasons are one list, the wait and the radius are settings, and the help of staff is a permission: an answer of the company changes one of them and no step |
| The many new tests use up the ports of the owner's computer | AC-16-x, measured at the start and at the end |
| The trip number shows how many trips the company has | It is `[proposed]`, and a question asks the team before the first rider sees one |
