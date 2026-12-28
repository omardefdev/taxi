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
| P-6 | In progress |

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
