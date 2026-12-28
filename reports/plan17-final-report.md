# PLAN-17 — Final report

## 1. Summary

1. Every location of a driver is judged, gets the moment that counts, and is stored with its verdict before its batch is answered. The server writes the points of all drivers together, once in a second.
2. A driver goes online and offline, the server knows who is present and who went silent, and the rider of a trip follows the driver on the open connection and in the answer of the trip.
3. The fast store, Valkey, stands in development, in the tests and in an environment. It holds the newest places and carries the realtime channel. Without it the server answers from its tables, and no trip changes.
4. 173 new tests of the server under each of two cultures, 1,843 in all, and new ones of the tools and of the apps. A store that stops, one that hangs, two servers, and 300 drivers who send at once are among them.
5. **What does not work yet outside a test:** nobody sends a driver an offer before PLAN-18, nobody gets a notification before PLAN-19, the driver app has no button for the new paths before PLAN-27, the rider app no map with the vehicle before PLAN-25, and staff no live map before PLAN-31.

## 2. What exists

| What | Content |
| --- | --- |
| The fast store | `FastStore` in the base opens the one connection. It gives an answer or none, and says once that the store is away and once that it is back. `/health/ready` asks it. ARCH-14 keeps its client inside |
| The way of a point | `ILocationIngest`: the moment that counts, the verdict, the write in a group, the newest place, the rider. The answer of a batch has two new parts, `refusedPoints` and `clockAheadSeconds` |
| The presence | Five questions in `Taxi.Shared/Tracking`: `IDriverLocator`, `IDriverPresence` and `IDriverPlaces`. What the store does not know, the table says by the same rules |
| The wish | `POST /driver/online`, `POST /driver/offline` and `GET /driver/state` in the module Dispatch, with a row for each change. One function says who is available |
| Two rounds | Every 5 seconds over the drivers who are online: `dispatch.driver.presence_ended.v1`. Every 30 seconds over the trips: `trips.trip.attention_needed.v1` with `SignalLost` |
| The channel | Over the fast store. `ChannelOpened` is the first event of a connection. New are also `DriverLocationUpdated` and `DriverStateChanged` |
| Settings | Six settings of the file are in use for the first time |
| Tests without a server | `PhoneClockTests`, `PointRulesTests`, ARCH-14 |
| Tests with a server | Batches, writer, places, wish, rounds, the rider's view, silent trips, and 300 drivers |
| Tests with a store that goes away, and with two servers | `FastStoreTests`, `StoreAwayTests`, `ChannelOverStoreTests`, `ChannelJoinTests` |
| Tests of the tools | The store of a developer and of an environment, the release that comes before its setup, the fence |
| Documents | Guide, glossary, conventions, lifecycle, settings, F-06, F-07, F-14, C-11. D-369 to D-411, Q-134 to Q-139 |

Four migrations: one in `Tracking`, two in `Dispatch`, one in `Trips`. They add, and one index goes.

## 3. Acceptance criteria of PLAN-17

| ID | Result | Evidence |
| --- | --- | --- |
| AC-17-a, AC-17-c | Pass | Progress log, P-0 and P-2 |
| AC-17-b | Pass | `f5fde97`. The read-only files have no difference to it |
| AC-17-d | Pass | `FastStoreTests`, `SecretFileTests`, `test_store.py`, `python tools/deploy.py check` |
| AC-17-e | Pass | `test_fence.py`, `test_environment.py`, `test_deploy_host.py`, the stage `deploy` |
| AC-17-f | Pass | 985 s and 748 s. The neighbour was asked 723 times and answered each time |
| AC-17-g | Pass | Progress log, P-17. Section 10 |
| AC-17-h, AC-17-i | Pass | `PhoneClockTests`, `PointRulesTests`, `LocationTests` |
| AC-17-j | Pass | `LocationTests`, `python tools/live_trial.py sending` |
| AC-17-k, AC-17-l | Pass | `LocationWriterTests`. `ManyDriversTests`: 3,300 requests, 3,000 points, 10 writes |
| AC-17-m, AC-17-n | Pass | `DriverPlacesTests`, with the store and without it |
| AC-17-o, AC-17-p | Pass | `DriverStateTests`, `PresenceRoundTests` |
| AC-17-q | Pass | `DriverOnTheMapTests`, with the store and without it, and `TripReadingTests` |
| AC-17-r, AC-17-s | Pass | `LostSignalTests`. `ChannelOverStoreTests`, `ChannelJoinTests` |
| AC-17-t | Pass | `StoreAwayTests`, for a store that stops and one that hangs, and 50 drivers after its return |
| AC-17-u | Pass | `PlaceLeakTests` |
| AC-17-v, AC-17-w | Pass | Progress log, P-15, P-3 and P-16. The stage `apps` |
| AC-17-x | Pass | 13,102 free ports. Section 11 |
| AC-17-y | Pass | 24 of 24, job `spec` |
| AC-17-z | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

40 rules were broken on purpose in a copy outside the repository, and at least one test noticed each of them. The list is in the progress log. What is not proven: 300 drivers of a test prove the writer and not N-01, and no test had a phone, so nothing here says what the clock of a real phone does.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-06/AC-5 | The wish is built. PLAN-27 brings the button, PLAN-31 the live map |
| F-06/AC-6 | The event is built and goes out once. PLAN-18 stops the offers, PLAN-19 sends the notification |
| F-06/AC-7 | PLAN-33. Until then a block of the account ends the session, and with it the wish |
| F-06/AC-9 | PLAN-27 |
| F-07/AC-1, AC-2 | The sending and the storing are built. PLAN-44 measures them on real phones |
| F-07/AC-3, AC-5 | Built on the server. PLAN-25 brings the map |
| F-07/AC-4 | The answer has the place with its moment. PLAN-25 shows its age |
| F-06/AC-8, F-07/AC-6, C-11/AC-8 | Built |
| C-11/AC-7 | The point is refused and stays with its verdict. PLAN-31 or PLAN-33 shows staff the mark |
| C-11/AC-9, AC-10 | They hold since PLAN-07 and PLAN-09. This plan changed neither |

## 5. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/31>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

| Run | Commit | Result |
| --- | --- | --- |
| [52199266430](https://github.com/omardefdev/taxi/actions/runs/52199266430) | `d49fc9f` | **Green:** `server` 10:53 under `ar-SA` and 12:46 under `en-US`, `deploy` 4:54, `apps` 3:36, `spec` 7 s, `secrets` 9 s |

One job took more than 12 minutes: `server (en-US)`, by 46 seconds. Before this plan the slowest one took 10:58. The rehearsals took 985 s and 748 s. On this computer: `server` 362 s for both cultures, `apps` 91 s, `deploy` 142 s, `spec` 1 s. Two tests were corrected on the way, and none was weakened: one waited without an end when a rule was broken, and one read a row before it was written. A third one was red once and right: the first use of the channel (section 8).

## 6. Choices of PLAN-17 section 7

| Choice | Taken |
| --- | --- |
| 1 | D-369 Valkey 9.2.2, D-370 the two packages. The guide has the licences in section 10 |
| 2, 17 | D-371 a file of the users with the hash, D-372 what it keeps, D-374 the store of a developer, `store` and the port 5443 |
| 3 | D-373 the search gives 64 MB and 0.1 core |
| 4 | D-378 three keys and one script, D-379 a search near a point, D-380 12 hours |
| 5 | D-388 `counts_at`, `verdict`, and an index over the accepted points |
| 6 | D-385 a request waits for its group, D-386 one statement in the order of the keys |
| 7 | D-381 and D-382 the clock, D-383 the verdicts |
| 8 | D-391 the five questions, D-400 who follows a driver, D-387 the one entry |
| 9, 10 | D-393 two tables and three paths, D-400, D-401 and D-404 the messages. D-398 the two rounds, D-399 what a silence needs |
| 11, 12 | D-408 one container for a run, and a prefix for a class. D-407 ARCH-14 reads the built code |
| 13 | D-403 the prefix and the setting, D-404 the first event |
| 14 | D-375 and D-376 the start, the log and the wait, D-405 the connections |
| 15, 16 | D-411 no limit moved. D-409 four migrations, D-402 a trip from before has 5 minutes |

Beside them: D-377 the readiness, D-384 no batch is refused for its points, D-389 the presence, D-390 the table behind the store, D-392 two changes of D-351, D-394 the turn of a driver, D-395 to D-397 the wish, D-406 what the package may do, D-410 a host that stands.

## 7. Where this plan left PLAN-17 section 3

In no rule. The release of the store is 9.2.2 and not 9.2.1, because section 3.1 asks for the newest one of its line. Two points say more than the plan did:

- **Who is present while online.** The newest place has to be at least as new as the wish. Section 3.11 says it for the round, and the answer and the function for "available" follow it too.
- **A store that was cut off.** It comes back with old places, so a question believes the store only when it says that a point is recent. Otherwise the table answers.

BUILD-PLAN names Redis, and PLAN-17 names Valkey. By the order of precedence the plan holds, and D-369 says why.

## 8. The first try

Fourteen tries are in the progress log. Two facts were wrong: the newest release of the store was 9.2.2, and the writer of the client could not write an event that holds nothing. What changed the design:

| Try | Found |
| --- | --- |
| The channel | A client calls its connection open while the server still joins it to its groups. A message in that time was lost. So there is a first event |
| The channel, in the last run | The package for SignalR calls its connection to the store open a moment too early, and a message in that moment failed: 24 times in 6,000 first uses. The first use is alone now |
| A store that hangs | Each call waits the whole time, and the client sees the loss after 9 seconds. So the server has a mark of its own |
| Two writers | 99 of 100 meetings ended in a deadlock, and with the keys in one order none |
| The phone | Nothing says which clock stamped a point. Of the two readings the later one never makes a driver silent who is there |

## 9. The fast store

| | |
| --- | --- |
| Program | Valkey 9.2.2 on Alpine, BSD licence with three clauses |
| Packages | `StackExchange.Redis` 3.6.0 and `Microsoft.AspNetCore.SignalR.StackExchangeRedis` 10.0.16, both MIT |
| Memory | 64 MB, of which 40 MB for what it holds. The search gave it: 960 MB in place of 1,024 MB. In the rehearsals the store used up to 11 MB, and the search 280 MB |
| Processor | 0.1 core, from the search too: 0.4 in place of 0.5 |
| Sums | 3 cores and 3.5 GB, as before |

## 10. The host of the owner

This plan did not touch it: no command went there, and nobody asked its address. It needs these commands once, in this order, on the newest `main`:

```
python tools/deploy.py build
python tools/deploy.py setup test
python tools/deploy.py bring test
python tools/deploy.py release test
```

- **A release that comes before the setup is refused** in its first step, and nothing changes: the server of before answers on, and its containers are not started anew. You see: `valkey/valkey:9.2.2-alpine3.25 is not in the registry of the host`, and the line that names the command `setup`.
- On a shared host the setup first compares the neighbour with the last picture. When something of it changed, look at `python tools/deploy.py picture test`, ask its owner, and accept it with `--accept`. The setup also wants 10 GB of the disk free there.
- The setup keeps the database, the secrets and the version that runs. In a box the server was away for 21 s during the release, and the driver from before was there.
- The way back to a version from before this plan needs `back test --with-copy`, because that version does not know the new columns.

A box proves the tools and the files of a release, and not this host. Gate G0 is open, and this plan changes nothing of it.

## 11. The ports of the tests

The stage `server` alone, with its two cultures. Windows has 16,384 ports and keeps the one of a closed connection for two minutes.

| When | Closed connections at its end | Free ports |
| --- | --- | --- |
| Before the plan | 2,981 | 13,403 |
| At the end, with the 173 new tests | 3,282 | 13,102 |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-134: which clock stamps a point on the phones of the drivers | Team, PLAN-27 |
| Q-135: with which vehicle does a driver work before PLAN-33 | Team, PLAN-18 |
| Q-136: does Valkey stay the program of the fast store | Team, PLAN-42 |
| Q-137: are 60 seconds of presence long enough | Team, PLAN-44 |
| Q-138: does the system set a driver offline who is absent for long | Team, PLAN-36 |
| Q-139: how long is a point kept that does not count | Team, PLAN-40 |

This plan stands on the defaults of four open questions, and nobody has answered them: **Q-18** (Authority) the phone is enough, **Q-59** (Team) the limits, **Q-85** (Team) the channel over the store, **Q-89** (Team) a wrong clock. It left the default of Q-89 in one point: a time is never moved back, and it is moved forward also below 30 seconds.

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| The image of the fast store, 76 MB. Development and the tests need it | `docker image rm valkey/valkey@sha256:63acba13b60aa26caba528dd1db935fc635607daf043cd49f76162187059784c` |
| The two packages in the folder of NuGet. A build needs them | `dotnet nuget locals global-packages --clear` removes every package |
| The store of Docker for builds, also of other projects, and small folders of the .NET SDK for temporary files | `docker builder prune`, and "Disk Cleanup" of Windows |

Nothing that the plan started still runs, nothing was installed, and no setting of Windows changed. Its scratch copies, boxes, images of versions and volumes are gone. What stood there before is as it was: the stopped database of a developer, the image `taxi/box:rehearsal`, six images `taxi/server` and `taxi/proxy` with the tag `38d8c99cf5c7-changed-…`, volumes without a name from earlier plans, and the containers of the owner's other projects.

## 14. What a later plan must know

- **PLAN-18:** `IDriverLocator.FindPresentAsync` gives the present drivers near a point, the nearest first, and null when the server cannot know. In the first seconds after a start of the store the list is short, because each driver comes back with his next point. `DriverWork.IsAvailableAsync` says who is available. The keys of the store begin with the module, so the locks of the offers are `dispatch:…`, through `FastStore` in the `Infrastructure`. The store may lose a lock at any time, so the condition in the database decides. Q-135 asks for the vehicle.
- **PLAN-19:** `dispatch.driver.presence_ended.v1` holds the driver. `trips.trip.attention_needed.v1` holds the trip and the reason, new is `SignalLost`, and the same reason can come twice for a trip.
- **PLAN-21:** take `counts_at` for the edges of a trip and `measured_at` for the order of the points. Only `Accepted` points belong to a distance. The table is not split by month yet, and has no trip.
- **PLAN-25, PLAN-29:** `DriverLocationUpdated` has `place`, `directionDegrees` and `at`. Its `sequence` is a moment, so compare it with its own kind alone. `driverPlace` in the answer of a trip has `place` and `at`.
- **PLAN-27:** `goOnline`, `goOffline` and `getDriverState` in the client, with one answer. `DriverStateChanged` holds the same. `clockAheadSeconds` is in the answer of a batch. The channel says connected after `ChannelOpened`, and `RealtimeChannel` does that already.
- **PLAN-31:** `IDriverLocator.ListAsync` for the map, with `isPresent`. The wish of a driver is in the module Dispatch, which needs a question for a list of drivers. The script of the panel has to wait for `ChannelOpened`.
- **PLAN-33:** `dispatch.wish_changes` has every change with its reason. `GoOnline` asks for no vehicle, no permit and no suspension yet.
- **PLAN-41, PLAN-42:** the verdicts are in `tracking.location_pings`. A limit of the batches belongs before `LocationIngest`, by the account. The store needs 64 MB, 0.1 core, no disk and no port. Its absence costs the realtime channel and the two questions about many drivers, and nothing else.
- **PLAN-43:** a batch reads the settings from the memory, asks the store once for the point before, joins a group, writes once into the store, and asks one query for the rider. A group is one statement.

## 15. Readiness

**PLAN-18 can start:** Q-27, Q-28, Q-129 and Q-135 come before it. Then PLAN-19: Q-20. PLAN-20: Q-08, Q-32. PLAN-21: Q-42. PLAN-25: Q-36, Q-109. PLAN-27: Q-87, Q-88, Q-134. PLAN-29: Q-64, Q-92, Q-128. PLAN-31: Q-76. PLAN-33: Q-62, Q-108, Q-111.

## 16. Timing

Start 2026-12-28 01:13 Damascus time. This file: 04:50. No time was spent waiting for the owner. The run above used 33 minutes of the pipeline. The whole number is in the answer to the owner.
