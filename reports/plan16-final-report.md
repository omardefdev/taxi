# PLAN-16 — Final report

## 1. Summary

1. A rider turns an estimate into a trip with one request. The trip has nine states, and one function moves it from one to another. Nothing else can set a state, and a check of the code guards that.
2. The rider and the driver cancel, the driver arrives, starts, ends and confirms the cash, and staff help through an interface. The payment follows from the event of a completed trip.
3. A request that is sent twice makes one change and gets one answer. This is a part of the base, and every module can use it.
4. 219 new tests of the server under each of two cultures. Five races meet a hundred times each. The database refuses to delete a trip, a trip event and a payment.
5. **What does not work yet outside a test:** nobody looks for a driver before PLAN-18, no ride starts before PLAN-20, because every code is wrong, and the final fare counts the planned distance until PLAN-21.

## 2. What exists

| What | Content |
| --- | --- |
| The trip | `trips.trips` with everything that it copies from the estimate, the service type, the vehicle and the settings. `trips.trip_events` with one row for each step |
| The machine | `Trip.Take` in the Domain of `Trips`, the table of the steps in `TripRules`, and `TripSteps` as the only caller. It saves the trip, its trip event, its event, its message and the entry of the audit log together |
| Paths | `POST /trips`, `GET /trips/current`, `GET /trips/{id}`, and six steps: `arrive`, `start`, `end`, `cash-payment`, `cancel`, `no-show` |
| Interfaces | `ITripDispatch`, `IStaffTrips`, `IOpenTrips` and the ten events in `Taxi.Shared/Trips`. `IDriverPlaces` in `Taxi.Shared/Tracking`. `IServiceArea.RequireServedAsync` in the catalog |
| A request sent twice | `RequireIdempotencyKey` and `IKeptAnswers`. The answer is stored in the transaction of the change |
| The payment | `payments.payments`, one row for each completed trip, made from the event |
| Rounds | Late payments once in a minute, and the removal of old answers |
| Settings and codes | Six settings of the file are in use for the first time. Three new codes: `trips.estimate_used`, `trips.no_show_too_early`, `trips.code_wrong` |
| Tests without a server | `TripMachineTests` with every state, step and actor against the lifecycle file, `TripGuardTests`, the check of the code |
| Tests with a server | Request, reading, ride, payment, cancellation, staff, dispatch, late payments, events and channel, repeated requests |
| Tests of the database | `TripTableTests`, and the last one of `TripPaymentTests` |
| Tests of races and of the log | `TripRaceTests`, `TripLeakTests` |
| Documents | Guide, glossary, conventions, settings, lifecycle, compliance, F-02, F-04, F-05, F-08, F-09, F-15, C-05, C-08, C-15. D-333 to D-368, Q-126 to Q-133 |

No package, no library and no image is new. Five migrations only add: two in `Trips`, two in `Payments`, one in `Tracking`.

## 3. Acceptance criteria of PLAN-16

| ID | Result | Evidence |
| --- | --- | --- |
| AC-16-a | Pass | Progress log, P-0 |
| AC-16-b | Pass | `9a73ac4`. The read-only files have no difference to it |
| AC-16-c | Pass | Progress log, P-2 |
| AC-16-d | Pass | `TripMachineTests`, `TripGuardTests`, `Only_one_function_sets_the_state_of_a_trip` |
| AC-16-e | Pass | `TripRequestTests` |
| AC-16-f | Pass | `RepeatedRequestTests`, and one test for each of the two paths in `TripRequestTests` and `TripPaymentTests` |
| AC-16-g | Pass | `TripReadingTests` |
| AC-16-h | Pass | `TripDispatchTests` |
| AC-16-i, AC-16-j, AC-16-k | Pass | `TripRideTests` |
| AC-16-l | Pass | `TripPaymentTests` |
| AC-16-m, AC-16-n | Pass | `TripCancellationTests` |
| AC-16-o | Pass | `StaffTripTests`, with each of the five roles |
| AC-16-p | Pass | `LatePaymentTests` |
| AC-16-q | Pass | `TripNewsTests`, with the outbox and with open connections |
| AC-16-r | Pass | `TripDispatchTests` |
| AC-16-s | Pass | `TripTableTests`, `TripPaymentTests` |
| AC-16-t | Pass | `TripRaceTests`: both sides wait at a lock until the database says so, a hundred times for each pair |
| AC-16-u | Pass | `TripLeakTests`: 22 refusals, 4 entries, more than 30 events and the finest log |
| AC-16-v | Pass | Nine operations and one event are new, and no other changed. The stage `apps` |
| AC-16-w | Pass | `git diff`: nothing in `deploy/` and `apps/`, no page, no permission, no role. In the catalog one method. `python tools/db.py check` |
| AC-16-x | Pass | 13,412 free ports. Section 9 |
| AC-16-y | Pass | 24 of 24, job `spec` |
| AC-16-z | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

48 rules were broken on purpose, one at a time, in a copy outside the repository. At least one test noticed each of them. The list is in the progress log.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-05/AC-5, AC-6, AC-7, AC-9 | Built |
| F-05/AC-1 to AC-4, AC-8 | PLAN-18 with the offers, and PLAN-19 with the notifications. The trip gives them `ITripDispatch` |
| F-08/AC-7, AC-8 | Built |
| F-08/AC-4, AC-5, AC-6 | Built on the server. PLAN-19 brings the notifications, PLAN-18 the search that passes the driver by, PLAN-29 the screen |
| F-08/AC-1 to AC-3 | PLAN-17 and PLAN-29 |
| F-08/AC-9 to AC-12 | PLAN-28 |
| F-09/AC-1 to AC-4, AC-6 | Built |
| F-09/AC-5 | The event is built and goes out once. PLAN-19 brings the notification |
| F-09/AC-7 | PLAN-25 |
| F-02/AC-5, F-04/AC-5, F-04/AC-8, F-15/AC-3 | Built, and tested through the request of a trip |
| C-05/AC-3 | The state is asked before the code. The codes themselves are PLAN-20 |
| C-08/AC-3 | Built: the final fare uses the version of the request |
| C-15/AC-3, AC-4, AC-7 | They hold with the planned distance. PLAN-21 keeps them with the measured one, and builds the others |
| F-16/AC-11 | Built at the interface. PLAN-19 tells both sides, PLAN-32 builds the page |

## 5. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/30>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

| Run | Commit | Result |
| --- | --- | --- |
| [52166169671](https://github.com/omardefdev/taxi/actions/runs/52166169671) | `a21b055` | Red in `server (en-US)` after 10:23, with one test of 1,670. Green: `server (ar-SA)` 10:58, `deploy` 4:55, `apps` 4:53, `spec` 8 s, `secrets` 8 s |
| [52169170546](https://github.com/omardefdev/taxi/actions/runs/52169170546) | `21237c4` | **Green:** `server` 10:06 under `ar-SA` and 6:54 under `en-US`, `deploy` 6:36, `apps` 3:39, `spec` 6 s, `secrets` 7 s |

No job took more than 12 minutes. The job `server` took 7:44 and 7:48 on `main` before this plan, so the new tests cost up to three minutes. On this computer: `server` 268 s for both cultures, `apps` 84 s, `deploy` 209 s, `spec` under a second.

Three tests were corrected on the way, and none was weakened. `SearchPracticeTests`, from the gate G0, let sixty tries run out on a slow computer: that was the red run. `TripNewsTests` looked before the last message had arrived. `TripLeakTests` wrote a place with the digits of the machine. When all four stages and the images are built side by side, the database of a test can need more than 15 seconds for a connection. That happened once, and never when a stage ran alone.

## 6. Choices of PLAN-16 section 7

| Choice | Taken |
| --- | --- |
| 1 | D-333 two tables, the creation and `StartSearch` in one transaction |
| 2 | D-336 `Trip.Take` with one caller. D-337 a check that reads the built code. D-338 who loses a race |
| 3 | D-349 `ITripDispatch` gives values. D-351 the place of a driver. D-359 staff. D-361 what no event holds |
| 4 | D-344 a row in the schema of the module. D-345 the same JSON is the same body. D-346 removal once in a minute |
| 5 | D-347 nine names and one `TripAnswer`. D-348 the cancellation answers 204 |
| 6 | D-342 a lock for a rider. D-343 a question and an index for a driver |
| 7 | D-351 the time on the phone and the time since the arrival, together 60 seconds |
| 8 | D-353 `ITripCodes`, which says no |
| 9 | D-356 a trigger, and the right taken away. A test database is dropped as a whole |
| 10 | D-360 and D-346: a condition in the change keeps two servers apart |
| 11 | D-355 the inbox and an index. D-363 `RequireServedAsync` |
| 12 | D-366 no limit moved |
| 13 | D-357 the texts |
| 14 | D-368 each class shares one server |
| 15 | D-367 five migrations |
| 16 | D-350 only that the vehicle exists. D-334 the number from the database |

Beside them: D-335 a trip is a class and no record, D-339 the four answers to a caller, D-340 one trip for an estimate, D-341 the order of the checks of a request, D-352 the distance as a straight line, D-354 the end of a ride, D-358 the report as a row of the trip events, D-362 who hears a new state, D-364 what a trip uses, D-365 the generated client.

## 7. Where this plan left PLAN-16 section 3

In one point, and to the stricter side: **the age of a place (3.9).** The plan counts from the arrival of a point. A phone without a network keeps its points and sends them later, so an old place would arrive as a new one. The time that the phone kept it counts too.

Two points say more than the plan did. `/cancel` answers 204, because a driver who gave a trip back may not read it any more. A body with a key has at most 16 KiB.

## 8. The first try

No fact of PLAN-16 section 2 was wrong. The twelve tries are in the progress log. What changed the design:

| Try | Found |
| --- | --- |
| Rider's limit | Of 20 requests at one moment 18 passed a limit of one. With a lock for the rider one passed |
| Newest place | A driver who stopped an hour ago cost 7 ms with a million points. A new index makes it 0.1 ms |
| Client | The tool refused a header of a call, and a type in both descriptions. It knows both now |
| Two modules | Each has a transaction of its own, so the payment follows from an event |

## 9. The ports of the tests

The stage `server` alone, with its two cultures. Windows has 16,384 ports and keeps the one of a closed connection for two minutes.

| When | Closed connections at its end | Free ports |
| --- | --- | --- |
| Before the plan | 3,372 | 13,012 |
| At the end, with the 219 new tests | 2,972 | 13,412 |

## 10. Questions

| New question | Owner, before |
| --- | --- |
| Q-126: may the trip number show how many trips there are | Team, PLAN-24 |
| Q-127: does a refused request count for the limit of a rider | Team, PLAN-41 |
| Q-128: how old may the place of an arrival be | Team, PLAN-29 |
| Q-129: does an acceptance check the vehicle | Team, PLAN-18 |
| Q-130: is the reason of a lower amount a text or a list | Team, PLAN-30 |
| Q-131: may a kept answer hold the places of a trip | Team, PLAN-40 |
| Q-132: does something limit a driver who gives trips back often | Team, PLAN-36 |
| Q-133: do the paths of an open trip stay open to an old app version | Team, PLAN-24 |

Q-133 comes from a difference that this plan found: the conventions say that the check of the app version never interrupts a trip, and the server has no such exception. PLAN-16 did not ask for it, so it is not built.

Open questions of the company, whose defaults are built: **Q-02** no fee, **Q-03** the fourteen reasons, **Q-04** ten minutes and a report, **Q-30** the trip is completed with a part uncollected, **Q-33** help with a permission and a reason.

## 11. What is on the computer now

| What | How it goes |
| --- | --- |
| The store of Docker for builds, which the stage `deploy` fills. It also holds what other projects of the owner built | `docker builder prune` |
| Small folders of the .NET SDK in the folder for temporary files, beside older ones | Windows clears that folder with "Disk Cleanup" |

Nothing that the plan started still runs, nothing was installed, and no setting of Windows changed. The images of its own runs, the scratch copy and the database of P-2 are gone. What stood there before is as it was: the stopped database of a developer, six images `taxi/server` and `taxi/proxy` with the tag `38d8c99cf5c7-changed-…`, four networks, the pictures in `build/`, and the containers of the owner's other projects.

## 12. What a later plan must know

- **PLAN-17:** `IDriverPlaces.FindNewestAsync` answers from the table of the points. Only `Arrive` asks it. Move the answer to the fast store and keep the two rules: 60 seconds in all, and no mock location.
- **PLAN-18:** `trips.trip.search_started.v1` and `trips.trip.returned_to_search.v1` begin a search. `FindSearchAsync` has the pickup point, the type, the mode, the start and the drivers who gave the trip back. `AcceptAsync` answers `Done`, `NotSearching`, `DriverHoldsAnotherTrip`, `DriverGaveItBack` or `VehicleUnknown`, and `EndSearchAsync` answers `Done` or `NotSearching`. An acceptance of a driver should use `RequireIdempotencyKey`.
- **PLAN-19:** ten events, listed in the conventions, section 3. A reason travels as a code, and `CancellationReasons` has its texts. `attention_needed` has `RiderNoShow` or `PaymentNotConfirmed`.
- **PLAN-20:** put a class behind `ITripCodes` in the module. A code begins at `Accept`, ends at `Start`, `Cancel` and `GiveBack`, and needs its attempts there. An invoice finds on the trip the number, the five parts of the fare, the metres, the seconds and the vehicle, and on the payment what was due, received and uncollected.
- **PLAN-21:** `TripRide.EndAsync` gives the planned metres to `IFares`, and `Trip.End` stores them with `DistanceMethod.Planned`. Add the methods to that enumeration.
- **PLAN-24, PLAN-25, PLAN-28 to PLAN-30:** the client has `requestTrip`, `listCurrentTrips`, `getTrip`, `arriveAtPickup`, `startTrip`, `endTrip`, `confirmCashPayment`, `cancelTrip` and `reportNoShow`. Two of them need an `idempotencyKey` from the screen. The codes are in the conventions, section 5. `trips.not_at_pickup` has `distanceMetres`, and `trips.no_show_too_early` has the time to wait.
- **PLAN-32:** `IStaffTrips` asks for the permission and writes the entry of the audit log itself. The trip events are a line of time with the actor, the code and the text.
- **PLAN-35:** `payments.payments` has a row for each trip, with the driver, three amounts, and who confirmed. It never changes.
- **PLAN-41:** one open trip and ten created trips in an hour for a rider. A refused request does not count.
- **PLAN-43:** a request asks the catalog for the estimate, the type and the service area, takes two locks, and writes the trip, two trip events, one event, one message and the kept answer. A step reads the trip and writes at most six rows.

## 13. Readiness

**PLAN-17 can start:** Q-18, Q-59, Q-85 and Q-89 come before it. **PLAN-18 can start:** Q-27, Q-28 and Q-129. Then PLAN-19: Q-20. PLAN-20: Q-08, Q-32. PLAN-21: Q-42. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-29: Q-64, Q-92, Q-128. PLAN-30: Q-30, Q-130.

Between PLAN-16 and PLAN-18 a trip that a person requests waits until somebody cancels it. The apps have no button for a request yet.

## 14. Timing

Start 2026-12-27 21:48 Damascus time. This file: 2026-12-27 23:57. No time was spent waiting for the owner. The two runs above used 59 minutes of the pipeline, or 65 with each job rounded up. The whole number is in the answer to the owner.
