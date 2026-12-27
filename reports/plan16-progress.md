# PLAN-16 — Progress log

| | |
| --- | --- |
| Start | 2026-12-27 21:48, Damascus time |
| Branch | `plan-16-trip-request-state-machine`, from `aeb678e` |
| Input commit (AC-16-b) | `9a73ac4` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done |
| P-4 | Done. The check of the code failed once in a scratch copy, where `Trip.NoteLatePayment` set the state too |
| P-5 | Done. A race showed that a save may write the trip event before the trip, so the loser can meet the unique index of the events. That counts as a lost race too |
| P-6 | Done |
| P-7 | Done |
| P-8 | Done. A point counts by its real age: the time that the phone kept it and the time since it arrived |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Done. `tools/client.py` learned two things: the header that a caller gives, and a type that both descriptions have |
| P-15 | Done. `db/payments.sql` had been written before its second migration had its content; `tools/db.py check` found it, and it is right now |
| P-16 | Done. Decisions D-333 to D-368, questions Q-126 to Q-133. The checker says 24 of 24 (AC-16-y) |
| P-17 | Done. The pipeline passes on this computer, and the request is green in run 52169170546. See below |
| P-18 | The final report is written. The merge and the run on `main` follow it |

## P-0 (AC-16-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-16` |
| `main` | Equals `origin/main` at `aeb678e` |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/52145923975>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| The four stages of `python tools/ci.py all` | Passed on the untouched tree. They ran side by side, each as a call of its own: `spec` 0 s with 24 of 24, `server` 207 s with 1,451 tests in each culture, `apps` 206 s, `deploy` 145 s |

Another project of the owner runs containers on this computer. They are not touched.

## P-2 (AC-16-c)

No fact of PLAN-16 §2 was wrong. The database ran from the image that `compose.dev.yaml` pins, on a free port of the loopback. What each try showed:

| Try | Found |
| --- | --- |
| 1. The ports | The stage `server` alone, 147 s: 3,372 closed connections hold a port at its end, 13,012 of 16,384 are free. This is the number before the plan |
| 2. A change on a condition | 1,000 meetings of two changes: 1,000 won, and 1,000 got `AppException` with `common.version_conflict` from the base of the context. The state can stand in the condition beside the row version. After the refusal the transaction lives on, and a new read and a new save in it work |
| 3. Two guards | An index that refuses gives `DbUpdateException` with SqlState 23505 and the name of the index in `ConstraintName`. Nothing else has both. Of 100 pairs of trips for one driver, 100 were taken and 100 refused. A trip that ended does not count for the index |
| 4. A database that refuses | The way of the audit log works for both kinds: a trigger for each statement, and the right taken from the role. SqlState is 42501, also when the role gives itself the right again. A row with a foreign key to a trip can still be added. A test database is a copy of a template and is dropped as a whole, so nothing stands in the way |
| 5. One rider after the other | 20 requests at one moment with a limit of one: 1 trip with the lock of the transaction for the rider, 18 without it |
| 6. A request that is sent twice | 200 pairs with one key: 200 changes and 200 equal answers. 200 of 200 other bodies were refused. The same body is one that the server reads as the same: the order of the members and the spaces do not count |
| 7. Two modules | Each module has a context and a transaction of its own. A handler with an inbox writes its note in the transaction of its change, so a second delivery changes nothing. An event whose handler fails comes again with a growing pause, holds back only its own key, and is parked after 12 failures |
| 8. The channel | 30 trips with two messages each, in two saves: the two of one trip came in their order every time. The order between two trips is not promised |
| 9. The newest point | With 1,000,000 points of 20 drivers. By the key of the table alone a driver who sends takes 0.05 ms, and one who stopped an hour ago reads his 49,000 points in 7 ms. With an index on the driver and the moment of arrival both take under 0.1 ms. That index is taken |
| 10. An answer with a new fact | `AppException` carries the time to wait and the attempts, and one writer makes the document of it. A whole number of metres goes the same way, and is left out when it is null |
| 11. The path and the client | `api.py` writes the header, the list and the names. `client.py` refuses a header that the base does not send, and a schema that stands in both descriptions, as the state of a trip does. Both have to be taught. A name that may be null loses its type in the description, and the host has to say it |
| 12. Work that runs by itself | A round with `RunAsync` and a service around it, as in the removal of the estimates. Three rounds at one moment over 50 trips noted 31, 16 and 3 of them: the condition of the change lets each trip be noted once |

The database, its container and the scratch folders of this step are gone.

## Broken on purpose (standing rule 11)

In a scratch copy outside the repository, one rule at a time was switched off, and the tests of its part ran. At least one test noticed each of them, and without a broken rule they pass. The check of the code (P-4) and the search of the log (P-15) were seen to fail in the same way: with the values of the parameters in the log, the test named 16 parts of places and texts.

| Part | Switched off or wrong |
| --- | --- |
| Machine | The party of a trip. A state too many for `Start`. The state before the code. The state of the loser of a race. The index of the trip events as a lost race |
| Arrival | The radius. The refusal without a place. The metres rounded down. A mock location that counts. The age from the arrival alone. The metres in the answer |
| Ride and cash | One metre and one second too many. An amount above the fare. A lower amount without a reason. The amount in the payment. A code that is always right |
| Cancellation | The reason of another actor. The text of "another reason". The driver who stays after `GiveBack`. The wait before a report. The second report |
| Request | The limit of open trips. The limit of an hour. The used estimate. The service area. The order of the checks. The lock of the rider |
| Dispatch | The driver who gave the trip back, in the answer and in the acceptance. The driver who holds another trip. The index behind it |
| Repeated request | The missing key. Another body. Another path. The lock of the key. The removal |
| Reading and the others | A stranger who reads. Trips that ended in the list. The open trip of a driver. The service type and the vehicle that a trip names. The state before in the event. The message to the driver. The entry of the audit log. The permission of staff. The second note of a late payment |
| Database | The trigger of the trips and of their events, and the one of the payments |

## P-17

| Stage | Time | Result |
| --- | --- | --- |
| `spec` | 0 s | 24 of 24 |
| `server` | 268 s | 1,670 tests in each culture. Before the plan they were 1,451 |
| `apps` | 84 s | Passed |
| `deploy` | 209 s | Passed |

In the first run the four stages ran side by side, and `server` failed for two reasons. `TripLeakTests` wrote a place with the digits of the machine and failed under `ar-SA`; it is corrected. And one database of the tests did not answer within 15 seconds, while the images of the stage `deploy` were built. The stage passed when it ran alone, as `python tools/ci.py all` runs it.

**The ports (AC-16-x).** The stage `server` alone, with its two cultures:

| When | Closed connections at its end | Free of 16,384 |
| --- | --- | --- |
| Before the plan (P-2) | 3,372 | 13,012 |
| After P-16 | 3,469 | 12,915 |
| At the end, with the corrected tests | 2,972 | 13,412 |

**The first run of the request**, <https://github.com/omardefdev/taxi/actions/runs/52166169671>: green but for `server (en-US)`, where one test of 1,670 failed. `SearchPracticeTests.It_tries_again_until_the_search_answers_…` is from the gate G0, and this plan did not touch it. It gave the practice 60 tries with 1 ms between them, and changed the played answer after the eighth question. On a busy computer the tries were over before the change. A pause at that place showed the same failure here. The tries of this test do not run out any more, and it checks what it checked before.

The repeat of the stage here found one more test that hoped for time, and this one is of this plan: `TripNewsTests` looked at the messages of a client as soon as the server had sent them all, and the last one was still on its way. A client that hears 100 ms late showed it every time. The test waits for the messages themselves now. `TripRaceTests` opened its connections in a pool of its own, against the guide, and uses the shared one now. After that the 158 tests of the trip, of the repeated request and of the practice ran four times side by side, twice under each culture, and all of them passed.
