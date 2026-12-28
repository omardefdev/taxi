# PLAN-18 — Progress log

| | |
| --- | --- |
| Start | 2026-12-28 16:07, Damascus time |
| Branch | `plan-18-dispatch`, from `b82ec29` |
| Input commit (AC-18-a) | `53f83cc` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done. The seven settings with their limits, the three codes, two events, two messages, the interfaces, the tables `dispatch.searches`, `dispatch.trip_offers` and `dispatch.kept_answers` in two migrations. 41 new tests |
| P-4 | Done. `identity.drivers.vehicle_id`, `IDriverVehicles`, `set-vehicle` on a computer and in the list of a host, many vehicles in one question. 8 new tests |
| P-5 | Done. Who of a list is available, the locator through the stored points, the five conditions and the order. AC-18-f, AC-18-g and AC-18-q. 6 new tests |
| P-6 | Done. The search with its round, the two modes, the signal, two servers. AC-18-d and AC-18-e. 12 tests of the search |
| P-7 | Done. Offers with a deadline, and what follows an offer that ended. AC-18-h and AC-18-i. 8 tests |
| P-8 | Done. The radius. AC-18-j. 4 tests |
| P-9 | Done. The three operations of a driver. AC-18-k. 8 tests |
| P-10 | Done. The acceptance across two modules, with its repair. AC-18-l. 13 tests |
| P-11 | Done. The end of a search. AC-18-n. 9 tests |
| P-12 | Done. `IStaffDispatch`, and the mode `Manual`. AC-18-o and AC-18-p. 13 tests |
| P-13 | Done. Drivers who go offline or fall silent. AC-18-r. 6 tests |
| P-14 | Done. The events and the messages, the first half of AC-18-t. 2 tests |
| P-15 | Done. Without the store, and with one that comes back. AC-18-s. 4 tests |
| P-16 | Done. The races. AC-18-m. Two tests |
| P-17 | Done. The descriptions and the client. AC-18-u |
| P-18 | Done. No place and no name where it does not belong, the second half of AC-18-t. One test |
| P-19 | Done. The stage `deploy` and both rehearsals. AC-18-v |
| P-20 | Done. Guide, specification, 29 decisions D-412 to D-440, seven questions Q-140 to Q-146. The checker: 24 of 24. AC-18-x |
| P-21 | Done. The checks of the request are green |

## P-0 (AC-18-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-18` |
| `main` | Equals `origin/main` at `b82ec29`. The tree has the two input files of this plan and nothing else |
| The last run on `main` | [52291129617](https://github.com/omardefdev/taxi/actions/runs/52291129617), green: `spec`, `server` twice, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tools | Python 3.15.3, Flutter 3.50.3 as pinned, Docker 29.9.3, `gh` signed in |
| `python tools/ci.py all` | Passed in 10:54. `server` 371 s with 1,843 tests for each culture (2:43 and 2:35), `apps` 143 s, `deploy` 138 s |
| What stood on the computer | Containers of other projects of the owner run. The database of the development stands still. Images of earlier plans. All of it stays |

## P-2 (AC-18-b)

Tried in a scratch clone of `b82ec29` with containers of the pinned images. The clone, its containers and its files are gone.

| Item | What it showed |
| --- | --- |
| 1. Ports | Right after a run of the stage `server` (452 s) 3,131 ports are closed, so **13,253 of 16,384 are free**. This is the number before the plan |
| 2. Rows that are due | Two workers met 1,000 times. With `FOR UPDATE SKIP LOCKED` one advanced the row each time (2.5 s), and with a read, a pause and a write that counts only for the version that was read one did too (3.5 s). The second way keeps no connection open while the other modules are asked, so the round takes it. Who meets a changed row writes nothing and reads anew |
| 3. One open offer | `INSERT … ON CONFLICT (driver_id) WHERE result = 'Open' DO NOTHING RETURNING` leaves the taken driver out and names the other four. Without the clause the database answers `23505` with the name of the index. Two searches that write for the same five drivers in opposite orders blocked each other 100 times of 100, and each time cost the second that PostgreSQL takes to notice it. In one order: never, 500 offers in 0.6 s. The turns of five drivers in one statement, in one order, 800 times on 8 lanes: never |
| 4. A result that stays | A trigger for each row lets an open one take any end, and one that ended `Accepted` alone. Every other change answers `42501`: of another column too, a deletion and a truncation. The databases of the tests are dropped whole, and no test empties a table of offers |
| 5. Two drivers, one trip | 1,000 times one got `Done` and the other `NotSearching`. 36 ms for a race on one lane, 10 ms on four, 6 ms on eight. `TripRows.SearchAsync` is the shortest honest way to a trip that searches |
| 6. The lock | 1,000 meetings of two takers: one got it each time, 0.8 s. Another one cannot free it. After the store lost the key a new taker gets it, and the old one frees nothing. Without a store the question has no answer |
| 7. A kept answer | `OnceAsync` opens the transaction of the module, so the call to the module `Trips` stands before it. When the first module has written and the second one fails, the trip has its driver and no answer is kept, and the repeat finds that this driver holds the trip |
| 8. The events | Each names its trip, and `sequence` is the version of the trip. The end of a search does not say which search it ended, so the version decides it. A handler that throws keeps no note and comes again, and a second delivery stops at the note |
| 9. The questions | For 100 drivers one at a time: 300 questions and 470 ms for the availability, 100 and 190 ms for the vehicles. As lists: 3 ms for the presence, and 3 ms for three tables |
| 10. The stored points | A million points of 500 drivers: the present ones around a point in 4.1 ms with the index that is there, and in 2.4 ms with one over the moment (7 MB). PostgreSQL 18 skips through the first column of the index. So no new index and no migration |
| 11. Played travel times | The played service reads the places from the question and answers times that a test chose, also for one without a road. A broken service costs a millisecond, and after some failures nothing |
| 12. A signal | A loop on a semaphore woke after 1 s, at once after a signal, once more for the signal that came in between, and ended 6 ms after the stop |
| 13. The command | Read: `HostCommands.cs`, `OF_THE_TEAM` in `deploy/host/host.py`, the words in `tools/deploy.py`, and `tools/deploy_rehearsal.py` with its shared part |
| 14. Descriptions and client | Both tools write a thing or none, a `POST` with a key and no body, an answer without a body, and an event about a record that is no trip. No tool has to learn anything |

Facts of PLAN-18 §2 that were wrong: none. Two were less than the whole: the store tells when it goes away, and not since when it is there, so `FastStore` gets that moment. And a module had no way to wake a round of its own after a commit.

## Tests of earlier plans that changed

| Test | Why |
| --- | --- |
| `Settings/SettingTests.cs` | It declared `cfg.dispatch.offer_timeout_s` for itself. The setting is real now |
| `Identity/IdentityServer.cs` | The played answer for open trips got the question for many drivers |
| `Dispatch/PresenceRoundTests.cs` | The question who is available takes a list of drivers now |
| `Tracking/DriverPlacesTests.cs` | Without the store the stored points say who is near, which changes a decision of PLAN-17 (D-391). `Without_the_store_nobody_says_who_is_near` is `Without_the_store_nobody_lists_the_drivers_of_the_last_minutes` now |
| `Store/StoreAwayTests.cs` | The same: a driver is found while the store is away, and right after its return |
| `Realtime/RealtimeDescriptionTests.cs`, `OpenApi/DescriptionTests.cs`, `packages/core/test/client/taxi_client_test.dart` | Their lists of the messages, the paths and the methods got the new ones |
| `Realtime/ChannelClient.cs` | A helper: it gives the sign of life of the apps. See P-21 |
| `Support/TaxiHost.cs`, `Trips/TripRows.cs`, `Trips/TripHost.cs` | Helpers, no tests: a server of the tests starts no round of searches, and a trip can be made that searches since a given moment |

## P-16 The races (AC-18-m)

Eight lanes on two servers, each lane with five drivers. 2 to 5 of them accept one trip at the same moment.

| Culture | 1,000 with the store | 100 without it |
| --- | --- | --- |
| `en-US` | 19.6 s | 2.7 s |
| `ar-SA` | 19.4 s | 2.5 s |

- One winner each time. Every other one got `dispatch.offer_no_longer_open`, and no driver held two trips. Below two minutes, so both cultures keep the test.
- The end of the time against an acceptance, 100 times: the driver won 29 times under `en-US` and 32 times under `ar-SA`. The trip and the search told the same each time.

## P-17 and P-18 (AC-18-t, AC-18-u, AC-18-w)

- The description of the interface: three new operations with six new schemas, 406 lines more, and nothing changed or taken away. The one of the channel: `OfferCreated` and `OfferWithdrawn`. The client: 284 lines more, all written by the tool.
- Against `main`: no page, no screen, no permission, no role, no step and no table of the module `Trips`. Under `deploy/` one line changed, the list of the commands of the team. `python tools/db.py check` passes, and the three migrations add.
- The stage `apps` failed once, because a list in a test of the client did not have the three methods yet.

## P-19 The rehearsals (AC-18-v)

In a new clone at `9acfefd`, from nothing. What came after it changes tests, documents and one method of the server, `OfferAnswers.TakeTripAsync` (P-21). No image, no migration and no tool changed, so the rehearsals did not run again.

| Rehearsal | Result | Time |
| --- | --- | --- |
| A host of its own | Passed, with every part: setup, images, release, maps, team, trials, limit, drills, scan | 1,117 s |
| A host with a neighbour | Passed. The neighbour was asked 753 times in 752 s and answered each time, and every picture of it was as before | 781 s |

`set-vehicle` reached the server in both through `python tools/deploy.py server`: the new driver was found, and the plate that no vehicle has was refused by its name. No box has a vehicle, so the command that succeeds is proven by `DriverVehicleTests`. The stage `deploy` passed in 153 s.

## Every new check seen to fail

In three scratch clones, one fault after the other was planted, built and tried against the tests that should see it. **71 of 71 were seen**, with the one in the list of the commands of a host 72. Eight were not seen at the first try:

| Fault | What was wrong | What changed |
| --- | --- | --- |
| A deadline that can change together with a result | The test changed one column at a time, and an open offer refuses that anyway | `What_an_offer_said…` tries each change beside a valid result too |
| A round that writes for a search that changed meanwhile | The free drivers alone kept the two servers apart in that test | `A_round_writes_nothing_for_a_search_that_changed_while_it_asked` |
| A search of before that sends while its trip searches again | No test had an old search without its event | `The_search_of_before_sends_nothing_when_the_trip_searches_again` |
| An event of an older search that begins one | It needs a trip that was given back twice | `A_trip_that_was_given_back_twice_before_its_events_came_has_one_search` |
| The card of an old offer while the trip searches again | As above | One more part of `Who_may_not_take_the_trip_any_more…` |
| A turn that somebody else frees | The test had no key that had ended | `Whoever_worked_longer_than_his_turn_leaves_the_one_of_the_next_alone` |
| Other drivers beside an offer of staff | The search was not due, so the rule was not asked | The test makes it due |
| The repeat after a stop | The planted fault did not build | The fault itself |

No rule of the server was wrong in these. The tests did not say so before.

## P-21 What the whole runs found

| Run of `python tools/ci.py all` | Result |
| --- | --- |
| 1, beside the rehearsal | One test of 1,980 failed under `ar-SA`: 50 drivers signed in at once, and a connection to the database of the tests did not open in 15 s, while the rehearsal built its box. It passed three times alone |
| 2 | One test of 1,980 failed under `en-US`: `The_same_acceptance_makes_one_change_and_gets_one_answer`. **A fault of the server** |
| 3 | One test of 1,982 failed under `ar-SA`, and again when it was looked for: `Each_offer_and_each_end_without_his_answer…` waited for a message to a driver who had heard nothing for 25 s. **A fault of the played client of the tests** |
| 4 | `ar-SA` passed. One test of 1,982 failed under `en-US`: `StopTests.On_the_signal…` of PLAN-13, whose open request was cut off after the 20 seconds that a stop has. **Neither the server nor this plan**, see below |
| 5 | **Passed.** `spec` 1 s, `server` 615 s with 1,982 tests for each culture, `apps` 111 s, `deploy` 161 s |
| The stage `server` alone, to count the ports | The test of run 4 failed again, under `ar-SA` |
| The same stage once more | Nothing to count: the lid of the computer was closed from 19:32 to 22:24, in the middle of it |
| The same stage, with the cable | **Passed** in 435 s, 1,982 tests for each culture. **13,982 of 16,384 ports were free** at its end, and 13,253 before the plan. AC-18-w asks for 5,000 |

**Why the runs were slow.** The integration tests took 2:43 before the plan and 3:28 with it. From 18:14:59 on the computer ran on its battery, and then they took 4:10, and those of the version from before the plan 3:45. With the cable again, at 22:26, they took 3:25 and 3:23. That run of the old version lost a test of its own that time, `VehiclePageTests.A_vehicle_type_is_added_changed_and_deleted`, which expects that another test of its class has left a record. Nothing was changed for this.

**The fault of the server.** An app sends one acceptance several times at one moment, and no lock keeps them apart because the store is away. The second request reads a trip that still searches, then the first one wins, and then the second one reads that its driver holds a trip. It took this for another trip and answered 409 to the winner. The trip, the offer and the search were right all the time.

- Seen again on purpose: with 6 requests at a time it came in each of three runs of 1,000 trips.
- Now every refusal of the trip asks first whether this driver won with this offer. After that 3 runs of 1,000 trips passed.
- Two new tests: `Whoever_holds_the_trip_already_has_won_it_whatever_the_trip_refuses` fails without the change each time, and `An_acceptance_that_comes_five_times_at_one_moment_gets_one_answer` lets them meet 100 times.

**The fault of the played client.** `ChannelClient` gave a sign of life every 15 seconds, which is what its library does by itself, and after 15 seconds of silence the server takes a connection for dead. So a connection without messages closed by chance after some 25 seconds. The apps send their sign every 5 seconds. The played client does now as well. A silent one that was tried alone closed after 33 seconds before.

**The test of the stop, `StopTests.On_the_signal…` of PLAN-13.** It asks a stopping server again and again until nobody listens, and expects that an open request still runs then. Sometimes one question got its end only after many seconds, and the 20 seconds of the stop were over.

| Looked at, in copies outside the repository | Found |
| --- | --- |
| 32 servers stopped, 7 times with the version from before the plan and 7 times with this one | Slow stops in 2 of 7 runs of the old version and in 4 of 7 of this one, up to 15 s. So the fault is older than this plan |
| When the server closes its port | 32 ms after the signal, also in a slow stop |
| The same with a forced collection of the garbage after one second, 10 runs | No slow stop, and each late answer came at 1.1 s |

So a connection that arrives in the moment in which the port closes is dropped by the library on Windows without a word, and it ends only when the garbage collector finds it. The server does what it should. The first note of this log named a hanging connection as the reason before anybody had looked, and a first comparison of one run each blamed this plan. Both were wrong.

The test stays as it is, because this plan changes no rule of it. What would repair it: a time limit of 5 seconds on the second client of the test, so that a question without an answer is asked again. The owner decides.
