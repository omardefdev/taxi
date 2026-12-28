# PLAN-17 — Progress log

| | |
| --- | --- |
| Start | 2026-12-28 01:13, Damascus time |
| Branch | `plan-17-location-ingest-presence`, from `4e1483a` |
| Input commit (AC-17-b) | `f5fde97` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done |
| P-4 | Done |
| P-5 | Done |
| P-6 | Done |
| P-7 | Done |
| P-8 | Done |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Done |
| P-15 | Done |
| P-16 | Done |
| P-17 | Done |
| P-18 | Done |
| P-19 | Done |
| P-20 | Done, but for the merge |

## P-0 (AC-17-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-17` |
| `main` | Equals `origin/main` at `4e1483a` |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/52171718684>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| `python tools/ci.py all` | Passed on the untouched tree, one stage after the other: `spec` 1 s with 24 of 24, `server` 283 s with 1,670 tests in each culture, `apps` 62 s, `deploy` 119 s |

Another project of the owner runs containers on this computer, and one database of development stands there without running. They are not touched.

## P-2 (AC-17-c)

Two facts of PLAN-17 §2 were wrong. Every other one that a try could reach was right.

| Fact | What is right |
| --- | --- |
| The newest release of the line 9 of Valkey is 9.2.1 | It is **9.2.2** of 2026-12-09, which repairs security faults |
| Nothing says so, but §3.14 needs it: `tools/client.py` can write every event of the channel | It cannot write one that holds nothing. The class for it is no Dart. The tool has to learn it for `ChannelOpened` |

| Try | Found |
| --- | --- |
| 1. The ports | Read as the guide says, with `netstat -ano -p tcp` and the lines with `TIME_WAIT`. At the end of the stage `server` of P-0, with both cultures: 2,981 closed connections, **13,403 of 16,384 ports free**. This is the number before the plan |
| 2. The image | `valkey/valkey:9.2.2-alpine3.25`, 22 MB packed, and the same release on Debian, 48 MB. Both start as the user 999 and declare no volume. The licence is not in the image: it is the BSD licence with three clauses in `COPYING` of the release. Without a right, with a file system that it cannot write, 64 MB, 0.1 core and no volume it stood after 0.5 s |
| 2. Its password | The file of its users holds the SHA-256 of the password. The first user, `default`, has no password and may say `PING` and nothing else, so the check of the health needs no secret. The user `server` may do everything with keys and channels, and none of `CONFIG`, `KEYS`, `FLUSHALL`, `MONITOR`, `ACL`, `SAVE`, `SHUTDOWN`. `docker inspect` and the log have neither the password nor the hash |
| 2. Its memory | Empty 0.65 MB, with 1,000 places 0.76 MB, the container 4 MB. Filled to its bound of 40 MB it refused 1,001 of 5,000 writes with `OOM command not allowed`, went on to answer questions and `PING`, and a deletion made room. The container then had 45 MB |
| 2. What it writes down | Nothing on a disk. Its log has the start and the end. The lists of slow and large commands, the list of refused users and the report of a crash hold commands with their values, and each has a switch |
| 3. The client | `StackExchange.Redis` 3.6.0, MIT, brings `RESPite` and `System.IO.Hashing`, both MIT. `Microsoft.AspNetCore.SignalR.StackExchangeRedis` 10.0.16, MIT, brings `MessagePack` 2.5.303 and `Microsoft.NET.StringTools`, both MIT. The restore warns of nothing, and NuGet knows no weakness of any of them. **With the newest client a message crosses between two servers in both directions** |
| 3. A store that is away | A first connection returns without one after two tries, and goes on trying. A call fails at once when the client is told not to queue it. After the start of the store the connection was back after 0.7 s by itself, with its channels. Two events tell of the loss and of the return, one for each of its two connections. A store that hangs costs each call the whole 2 seconds, and the loss is seen after 9 s. So the server needs a mark of its own that spares the next calls the wait |
| 3. The prefix | A prefix that stands in the options of the channel does not count when the connection comes from outside. It has to stand in the connection |
| 4. The channel | A client calls its connection open after the greeting, while the hub still holds the join. **A message to the group in that time was lost.** While the store is away a sending fails at once with an exception, the old connections stay open and hear nothing, and a new one is closed from inside the hub. An event that fails is tried again after 1, 2, 4 … seconds with a warning each time, and is parked after twelve failures. So the delivery of the channel needs a way to wait without a failure. A server closes a connection with `OpenConnections`, which has all of its own |
| 6. The writer | One million rows. One statement with an array for each column: 5,000 points in 76 ms, 200 in 4.7 ms, one in 2.0 ms. A binary copy into a table of the moment and then one statement: 82 ms, 8.2 ms and 5.5 ms. The arrays win. `RETURNING` names the new ones. Two writers with the same keys in another order: 99 of 100 meetings ended in a deadlock. With the keys in one order: none of 100, and the slowest took 59 ms |
| 7. The table | Two empty columns 1 ms, a million old rows filled 9.5 s, `NOT NULL` 0.15 s, the index 0.6 s. The transaction holds the table alone meanwhile. An index over the driver and the moment, of the accepted points alone, finds the newest one of a driver in 0.04 ms and of 1,000 drivers in 13 ms, one after the other. With `GROUP BY` it reads every point of theirs, 100 ms |
| 8. The readers of `compose.dev.yaml` | `PostgresServer` takes the only line with an image, and breaks with a second one. `live_trial.py` takes the first one. `pinned` of the deploy tests takes a name. `deploy_images.py` reads all of them. A container of the tests can get a file before its start and a port of the loopback |
| 9. The readiness | `/health` says that the server runs, and the proxy asks it. `/health/ready` asks the database for at most 3 s. The command `ready` asks it for the health of the container, and a release waits for that. `live_trial.py`, the tests of the image of the server and the test of the environment start a server and wait for it |
| 10. The environments | Everything that §2 says is right. The first step of a release refuses with `Refused` before it changed anything, and one of its refusals names `setup` already |
| 11. Two modules | `identity.session.ended.v1` names the session, the account and its kind. `completed` and `returned_to_search` name the driver, and `cancelled` names one when one held the trip. A round is a class that a test calls by itself, and a server of the tests does not start its watch |
| 12. A setting | As §2 says. An order of two settings is one line in the module |
| 13. The descriptions | A `POST` without a body, an event without a trip and a new part of an answer change the two files and the client, and nothing else. A number that is always there is `required`, and one that may be missing is `nullable`. An app of today leaves out what it does not know |

**The phone (try 5).** `location_point.dart` takes the time that the phone gives its fix, `batch_sender.dart` the clock of the phone at each try. A `200` takes the points out of the queue. An ended session, a blocked account and an old version end the sending. Every other answer keeps the points, and they come again.

A point that the phone kept for a minute, with A for the arrival. The moment that counts is the earlier one of A and the later reading:

| The clock of the phone | Who stamped the point | Measured | Sent | As it stands | Moved | Counts | Its real time |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Right | The satellites | A − 60 | A | A − 60 | A − 60 | A − 60 | A − 60 |
| Right | The phone | A − 60 | A | A − 60 | A − 60 | A − 60 | A − 60 |
| 2 minutes ahead | The satellites | A − 60 | A + 120 | A − 60 | A − 180 | A − 60 | A − 60 |
| 2 minutes ahead | The phone | A + 60 | A + 120 | A + 60 | A − 60 | A | A − 60 |
| 2 minutes behind | The satellites | A − 60 | A − 120 | A − 60 | A + 60 | A | A − 60 |
| 2 minutes behind | The phone | A − 180 | A − 120 | A − 180 | A − 60 | A − 60 | A − 60 |

No point counts as older than it is, and none as newer by more than the minute that the phone kept it.

The containers, the database and the scratch folders of this step are gone. The image of the store stays, because the next steps use it.

## P-3 (AC-17-d)

| What | How |
| --- | --- |
| The store of a developer | The service `store` in `compose.dev.yaml`, on `127.0.0.1:5443`, with no right, no disk and no volume. `store/valkey.conf` is the one file of its settings, for a developer, the tests and an environment |
| The connection | `FastStore` in `Taxi.Persistence`. A question gets its answer or none: a store that is away, full or slow never throws. After a failure the next questions do not wait, and a watch looks every second until the store is back. One warning tells of the loss, and one line of the return |
| The setting | `ConnectionStrings:Store`, and `Store:Prefix` for the names of one environment. A server in `Production` or `Staging` does not start without the address. It starts while the store is away. A command opens no connection |
| The readiness | `/health/ready` asks the database and the store. `/health` asks neither |
| The tests | One container for a run, and each test class has a prefix of its own. A test that takes the store away starts a container of its own |
| ARCH-14 | A type of the client stands in the base, the host, the `Infrastructure` of a module and in `Messaging`. In a copy outside the repository a type of it in the `Application` of `Tracking` made the test fail, with the names of both types |

Tests of earlier plans that changed, each because a server in `Production` or `Staging` now needs the address of a store (PLAN-17 §3.2):

| Test | Change |
| --- | --- |
| `SecretFileTests` | The good settings name a store, and the missing address is one more refusal |
| `MigrationTests`, `ProxyTests`, `SmsTests`, `DescriptionTests`, `MapPageTests`, `SigningKeyTests`, `EntranceTests`, `ClientMapTests`, `MapAddressTests` | Their servers in these environments name a store. In `MigrationTests` it is a real one, because the test asks for the readiness |
| `test_server` of the deployment | The image of the server runs beside a store |

`PostgresServer` and `live_trial.py` now read the image of a service by its name, because `compose.dev.yaml` has two. `python tools/deploy.py check` passes: every image has one digest in every file.

## P-4 (AC-17-e)

`python tools/deploy.py rehearse shared`, from nothing, in a new copy of the repository at `071f02b`: **passed in 747 s**. The played neighbour was asked 726 times and was never interrupted. A new copy has no build of the map, so the copy used the one of this computer by `TAXI_MAPS_OUT`; the first run stopped there and was repeated.

What each container used beside its bound, near the end of the work of the rehearsal:

| Container | Used | Bound | Bound before |
| --- | --- | --- | --- |
| routes | 439 MiB | 768 MiB | the same |
| search | 281 MiB, and 340 MiB in PLAN-13 | 960 MiB | 1,024 MiB |
| database | 200 MiB | 768 MiB | the same |
| server | 182 MiB | 512 MiB | the same |
| registry | 105 MiB, most of it a cache of files | 128 MiB | the same |
| maps | 25 MiB, and 47 MiB in PLAN-13 | 256 MiB | the same |
| proxy | 25 MiB | 128 MiB | the same |
| store | 4 MiB | 64 MiB | new |

The search alone gives memory, 64 MiB, and keeps more than twice what it ever used. It gives the 0.1 core too. The sums stay 3 cores with the command of the server, and 3.5 GB. P-17 measures again.

Tests of earlier plans that changed, because an environment has one more container, one more secret and two more things that the fence knows: the counts in `test_deploy_host`, the sums in `test_fence`, the set of secrets and the mount points in `test_environment`, the picture in `test_deploy_shared`, and the counts of both rehearsals.

## P-5 (AC-17-h, and the rules of AC-17-i)

The six settings of PLAN-17 §3.16 stand in their modules and in `06-settings.md` with their limits. `cfg.tracking.interval_idle_max_s` is never above `cfg.tracking.presence_ttl_s`.

The clock and the verdicts are three classes in the Domain of `Tracking` with no database and no store: `PhoneClock`, `PointRules` and `NewestPoint`. Their 55 tests run without a server.

| Edge | What holds |
| --- | --- |
| A time that the phone names in the year 1 or 9999 | The moment is counted in ticks, so nothing overflows |
| The point before | The one that was measured last before the point, whether it is in the batch or was known before |
| The answer about the clock | Whole seconds without their rest: 30.9 seconds are 30, and nobody hears of it |

## P-6 (AC-17-k)

| What | How |
| --- | --- |
| The columns | `counts_at` and `verdict`, both always there. One migration, `PointsWithTheirVerdict` |
| The points from before | Their moment by the rule of today, and the verdict that a point has without the one before it, with the limits of the defaults. Nobody judged their speed. A test compares them with the code, and goes the way back too |
| The indexes | New is `(driver_id, counts_at DESC)` over the accepted points alone. The one over the arrival went, because its only question moves to the new one |
| The writer | `LocationWriter`, one for a server. The first batch opens a group. The group is written after `cfg.tracking.write_batch_s`, or when it is full, or when the server begins to stop. One group after the other |
| Which points are new | The statement returns their keys. Of two points with one key in a group the first one counts, so a point is new for one batch alone |
| The time of a point | Cut to the microseconds of the database, because it is half of the key |

`LocationWriterTests` has a clock that the test moves, and servers that wait: 7 tests, passed three times under `ar-SA`. The full queue is a real one: another transaction holds the table while 50,000 points wait. No test shows how long 50,000 points take on a small host.

## P-7 (AC-17-j, AC-17-i)

| What | How |
| --- | --- |
| The entry | `ILocationIngest` in the Application of `Tracking`. The path of the driver app is its only caller. It takes no token: a phone that hung up would send the same points again as known ones, which move nothing, so what began goes to its end |
| The answer | New are `refusedPoints` and `clockAheadSeconds`: whole seconds, negative when the phone is behind, and null up to 30 |
| The report of the team | `location-report` has one more line, `verdicts`, with the number of each |

`python tools/live_trial.py sending` passed in 54 s with the code of the driver app, which did not change. The largest and the smallest numbers that have their form are stored too, so no single batch can keep the points of others out.

| Test of an earlier plan | Change |
| --- | --- |
| `LocationTests.Nothing_is_judged` | Gone, because PLAN-17 §3.6 judges. In its place stand the tests of the verdicts, and that no batch is refused for its points |
| `LocationReportTests` | One more line of the report |
| The played server of the Dart tests | Its answer has the two new parts |

## P-8 (AC-17-m, AC-17-n)

| What | How |
| --- | --- |
| The keys | `tracking:places` is the index of the places, `tracking:moments` has the moment of each driver as a score, and `tracking:points` has the whole point. One script writes all three, so a driver is in all of them or in none, and a place that is older than 12 hours goes with the next write. Without a write all three end by themselves after 12 hours |
| A search near a point | One script: the index gives the drivers by their distance, and the moments leave the silent ones out before the drivers are counted. The server measures each distance again, because the store rounds a place by less than a metre |
| Two points with one moment | The one that was measured later is the newest. It happens inside a batch of a phone that is behind, where many points count from their arrival |
| The way through the table | The store is believed when it says that a point is recent. A driver of whom it knows an old point, or none, is looked up in the table. Without that a store that was cut off for five minutes would come back with old places, and every driver would be called silent |
| The questions | `IDriverLocator` has the first two, `IDriverPresence` the third, and `IDriverPlaces` the fourth beside the one of D-351. The first two answer null when the server cannot know |

`DriverPlacesTests` has a clock that the test moves: 13 tests, the ones about one driver on both ways. The 131 tests of the trips pass without a change.

## P-9 (AC-17-o)

| What | How |
| --- | --- |
| The tables | `dispatch.driver_states` has one row for a driver who was online once: the wish, its moment, the session that set it, an offline that waits, and what the rounds saw. `dispatch.wish_changes` has a row for each change, and the database refuses to change or delete one, as for a trip event |
| Two migrations | `DriverStates`, and `WishChangesStay` with the trigger |
| The turn of a driver | Every change of one driver takes a lock of the database under his name, so two devices, an event and a round never cross. A driver without a row could not be locked by one |
| An offline that waits | It keeps its reason. The trip can end between the question and the save, so the path asks once more after the save. From the end of the trip on the answer says `Offline`, also in the moment before the event comes |
| A session | The wish names the session that set it last. A second device that goes online takes it over without a new row |
| `isPresent` | For a driver who is online the newest place has to be at least as new as his wish, as section 3.11 says it |
| `sequence` | The answer has the row version, and the message has the same one |

`DriverStateTests`: 18 tests with real trips and real events. Tests of earlier plans that changed, because the module has its first tables, paths and event: the schemas in `MigrationTests`, the paths in `DescriptionTests`, and the events in `RealtimeDescriptionTests`.

## P-10 (AC-17-p)

| What | How |
| --- | --- |
| Available | `DriverWork.IsAvailableAsync`: online, present and without a trip. An offline that waited for a trip counts from its end on |
| The round | Every 5 seconds. One query for everybody who is online, one question for all their presences, and a turn of its own for the few whose presence began or ended. In that turn the presence is asked again, so rounds of two servers tell a silence once |
| What a round remembers | Whether it saw the driver present since he went online, and when his presence ended. Both go with every change of the wish |
| A first presence | `DriverStateChanged` goes out for it too, because it is a change of the presence. The event of the silence needs a presence that a round saw |

`PresenceRoundTests`: 8 tests with a moved clock, one of them with a store whose keys were taken away between two rounds. The code of the round stands in the commit of P-9 and its tests in the one of P-10, because both share one class.

**A whole run of the tests of the server** at `73439c4`, in a new copy and under both cultures: 1,803 tests for each, and one failed under `ar-SA`: `LocationWriterTests.The_points_of_a_second_are_one_write_and_each_answer_comes_after_it`. The test moved its clock 300 ms after three requests, and on a busy computer the first request of a server had not come to the writer by then, so its group waited for a clock that nobody moved. It waits for the points at the writer now. The writer itself was right.

## P-11 (AC-17-q)

| What | How |
| --- | --- |
| Who follows a driver | `ITripFollowers` of `Taxi.Shared/Trips`, asked right before the message goes out |
| `DriverLocationUpdated` | The place, the direction and the moment. Its `sequence` is the moment in microseconds and no version of the trip: an app that compares two of them finds the newer place, and none is ever below a version |
| The newest place | The store says at the write whether a point became the newest one. While it is away the table says it |
| A failure | It costs the rider one message, writes one warning without a place, and the batch of the driver is answered all the same |
| The answer of a trip | `driverPlace` with its moment, however old, for the rider in the three states. In every other case it is null |
| The description of the channel | It knows the form of a place now, the same as in the description of the paths, so the apps have one type |

`DriverOnTheMapTests` runs with the fast store and without one: 6 tests each. A test of an earlier plan that changed, because a rider hears one thing more: `TripNewsTests.The_parties_hear_each_new_state_in_its_order_and_nobody_else_hears_anything`. The events in `RealtimeDescriptionTests` have one more too.

## P-12 (AC-17-r)

| What | How |
| --- | --- |
| The minutes | `signal_attention_minutes` is the fourth value that a trip keeps. The migration `SilentDrivers` gives a trip from before 5 minutes, the default of the setting, and leaves no default on the column |
| The round | Every 30 seconds. One query for the trips in the three states, one question for the presence of all their drivers, and a transaction for the few whose note comes or goes |
| Two rounds at one moment | The version of the trip lets one of them win, as for a late payment |
| Another driver | A trip that is given back loses its note, so the next driver begins without it |

`LostSignalTests`: 9 tests with a moved clock.

**A second whole run** at the commit of P-11 and P-12, in the copy: 1,824 tests under each culture, and none failed.

## P-13 (AC-17-s)

| What | How |
| --- | --- |
| Who says that the channel goes over the store | `Realtime:OverStore`. `deploy/compose.yaml` and the settings of development say yes. Without the setting it stays inside, and a server that is told so without a store does not start |
| The connection | The package gets the connection of the base and opens none of its own. So "the store is there" is one word for both, and a command of the server opens nothing |
| The prefix | Of the connection: every channel begins with the prefix of the environment |
| The first event | `ChannelOpened`, version 1, to the one connection, after its groups. It holds nothing, and its `sequence` is 0 |
| The app | `RealtimeChannel` says connected when it has that event. What came before it is passed on after it. A connection that closes before it, or that never gets it, is a loss like any other one |
| The store goes away | The base raises one word, and the server closes every connection. A new one gets 503 `common.temporarily_unavailable` before it becomes a WebSocket. A connection that joined while the store went away closes too |
| A stored message meanwhile | It waits and comes again after 5 seconds. That counts as no failure, writes no line and never parks, and the later messages of its key wait for it |
| A message at once meanwhile | It is lost, and its sender hears of no failure |
| The log of the package | Silent. The base says once that the store is away |

`ChannelOverStoreTests`: 11 tests, with two servers, one store and the three hubs, for a store that stops and one that hangs. `ChannelJoinTests` holds back the join of a real connection while a driver takes the trip. `realtime_channel_test.dart` has two new tests and `test_client.py` one: the writer of the client knows an event that holds nothing.

Tests of earlier plans that changed: the client of the tests of the channel (`ChannelClient`) waits for the first event and keeps it apart, so what each test counts stayed the same. `RealtimeDescriptionTests` and `taxi_client_test.dart` name the new event and the three operations of P-9. `test_fence.py` and `test_server.py` name the new setting.

`python tools/live_trial.py apps`: passed in 66 s, with the channel of a real server over a real store. Its log has no line of a warning.

## P-14 (AC-17-t)

`StoreAwayTests` goes through the table of PLAN-17 section 3.15 row by row on one server, for a store that stops and for one that hangs: a batch, the questions about one driver and about a list, the two questions that say that they cannot know, the answer of a trip, an arrival, the wish and the state of a driver, both rounds, and both paths of the health. After 100 requests in between, the log of the server had one warning and one line. The channel is in `ChannelOverStoreTests`.

N-20 in small: 50 drivers send every ten seconds while the store stops for 90 seconds and loses everything. After its start and one more point each of them is in every question again, no trip changed its state, and nobody was told as lost.

Three faults came out, and were repaired:

| Fault | Repair |
| --- | --- |
| A server whose store hangs could not stop: the package asks the store to forget each channel, waits for the answer and throws | The class `HubOverStore` asks for nothing at the end. The base closes the one connection anyway |
| The package wrote an error of its own when a server started before its store | `HubOverStore` gives the package no log |
| A connection that joined or left while the store gave no answer was an error in the log | A failure of the store closes the connection and counts as "the store is away". It writes nothing of its own |

`FastStoreTests.A_store_that_is_full_refuses_a_write_and_counts_as_away_until_it_has_room` failed once in a run: what a connection of the store needs counts as memory too, so a little room can come back. It fills the store again until the server sees it full.

## P-15 (AC-17-v)

`python tools/api.py write` and `python tools/client.py write` change nothing any more. Against `main`:

| Description | What is new |
| --- | --- |
| `api/openapi.v1.json` | `GoOnline`, `GoOffline`, `GetDriverState`. `refusedPoints` and `clockAheadSeconds` in the answer of a batch, `driverPlace` in the answer of a trip. One more sentence in the summary of `SendLocations`. Nothing else |
| `api/realtime.v1.json` | `ChannelOpened`, `DriverLocationUpdated`, `DriverStateChanged`, and the form of a place |

Two tools learned something, each with its test: the description of the channel knows the form of a place (P-11), and the writer of the client knows an event that holds nothing (P-13).

The stage `apps` of `tools/ci.py`, in the copy at the commit of P-14: passed in 99 s.

## P-16 (AC-17-l, AC-17-u, AC-17-w)

**300 drivers**, one server whose writer waits, ten rounds of a moved clock, and one driver in ten sends its batch twice (`ManyDriversTests`):

| Requests | New points | Known points | Rows | Writes |
| --- | --- | --- | --- | --- |
| 3,300 | 3,000 | 300 | 3,000 | 10 |

The ten rounds took 3.2 s on this computer, with the requests of all drivers at one moment. That is no measurement of N-01.

**The places** (`PlaceLeakTests`): a driver sends points that are accepted, refused by each check and refused as a whole. A rider follows the driver, the driver arrives, a write fails, both rounds run and the store stops. The coordinates, also as the bytes that the database shows, are in no line of the log of the server at its finest level, in no answer of an error, not in the log of the store, and in no table but `tracking.location_pings`.

**What did not change:** no page, no file of an app under `apps/`, not the list of the permissions and not the roles. `python tools/db.py check` passes. Four migrations are new, in `Tracking`, `Dispatch` (two) and `Trips`. They add tables, columns and one rule against a change of a kept row. The one thing that goes is an index of the points, in whose place a better one stands.

## P-17 (AC-17-f, AC-17-g)

**Both rehearsals**, from nothing, in a new copy of the repository at `4d3bc10`, with `python tools/deploy.py rehearse`:

| Rehearsal | Time | Result |
| --- | --- | --- |
| A host of its own | 985 s | Passed. 15 secrets were searched for in 1,309 places, and none was found. Of all ports 22, 80 and 443 answer |
| A host with a neighbour | 748 s | Passed. The neighbour was asked 723 times in 722 s and no answer is missing, the slowest took 0.5 s. It was compared 17 times, and is as before byte for byte. The fence refused 15 releases, two of them with a port or a disk for the store |

The memory of the containers, after the drills and an exchange of the map: store 10.7 of 64 MiB, search 261 of 960 MiB, routes 420 of 768 MiB, server 118 of 512 MiB, database 131 of 768 MiB, proxy 16 of 128 MiB, maps 7 of 256 MiB. The search has far more room than it uses, also with what the store took from it.

**A host that stands.** The box of the shared kind, with its neighbour, was set up by the tools of `4e1483a`, which released their own version and created one driver. Then the tools of this branch took over, with the files that the box had made:

| Step | Result |
| --- | --- |
| `bring` and `release` without a setup | Refused in the first of seven steps, after 2 s |
| After the refusal | The server of before answers `ready` with its own version. The names, the numbers and the start times of its containers are the same |
| `setup`, `bring`, `release` | Passed in 35, 4 and 27 s. The server was away for 21 s. The store stands, the server is ready, and the driver is the one of before |
| `back … --with-copy`, and `release` again | Passed. No container of the store stood after the way back, and the driver is there both times |
| The neighbour | Asked 189 times, no answer is missing. His containers, networks and volumes are as before, and nothing was started inside them |

The words of the refusal:

```
1 of 7: the images of 4d3bc10b7acd
The host says: valkey/valkey:9.2.2-alpine3.25 is not in the registry of the host
If the host says that it lacks an image of others or a secret, this version needs the setup once more: python tools/deploy.py setup <name>
```

The commands for a host that stands, on the commit that is released: `python tools/deploy.py build`, `setup`, `bring`, `release`, the last three with the name of the environment. A box proves the tools and the files of a release, and not the host of the owner. The box is gone.

## P-18 (AC-17-y)

- The guide: sections 1, 2, 3, 5, 6, 7, 8, 10 and 11, with the licence of each of the three new things and the way of a host that was set up before this plan.
- The specification: the glossary, the conventions, the settings, the lifecycle, F-06, F-07, F-14 and C-11.
- D-369 to D-411, all of them `Proposed (PLAN-17)`. Each of the 17 choices of PLAN-17 section 7 has its row.
- Q-134 to Q-139, all of the Team. Q-18, Q-59, Q-62, Q-85, Q-89 and Q-128 say what stands on their default, and stay open.
- `python tools/spec_check.py`: 24 of 24. Nothing under `docs/client/` and `docs/licensing/` changed.

## P-19 (AC-17-x)

The stages of `python tools/ci.py all` on this computer, one after the other:

| Stage | Before the plan | Now |
| --- | --- | --- |
| `spec` | 1 s | 1 s, 24 of 24 |
| `server`, both cultures | 283 s, 1,670 tests in each | 362 s, 1,843 tests in each |
| `apps` | 62 s | 91 s |
| `deploy` | 119 s | 142 s |

The first run found a fault in one new test, under `en-US`: `ChannelOverStoreTests` read the row of a message at the moment when its client had it, and the sender writes that row a moment later. The test waits for the row now, and still wants that no attempt was counted. `tools/live_trial.py` left the volume of its database on the disk at each run. It takes it away now.

**The ports** at the end of the stage `server` with both cultures: 3,282 closed connections, **13,102 of 16,384 ports free**. Before the plan it was 13,403.

**A fault of the server that a second run showed.** `StoreAwayTests` found once a warning in the log of a server: a message of the channel had failed and came a second time. The package calls its connection to the store open a moment before it is, so whoever uses the channel in that moment gets a `NullReferenceException`. A server builds its channel before it knows its store, so this moment comes after each start. A small program that did the same under load met it 24 times in 6,000 first uses. The first use is alone now, and the others wait for it (`HubOverStore`). `Whoever_comes_while_the_channel_opens_waits_until_it_is_open` makes the moment half a second long, and fails without the correction.

**The request:** <https://github.com/omardefdev/taxi/pull/31>. Its first run, [52199266430](https://github.com/omardefdev/taxi/actions/runs/52199266430), was green in every job, before the fault above was corrected. `server (en-US)` took 12:46, more than the 12 minutes that the prompt names.

**What the request holds:** 210 files. The largest new file of a person is this plan itself with 437 lines. The largest one of a tool is the picture of a migration of `Trips` with 551 lines.

## P-20 (AC-17-z)

The report is `reports/plan17-final-report.md`. The containers, the boxes, the images of versions, three volumes that the trials of this plan had left, and the scratch copies are gone. The checks of the last commit, the merge and the run on `main` come after this file, and are in the answer to the owner.

**The run on `main`, [52206527039](https://github.com/omardefdev/taxi/actions/runs/52206527039).** The first try started no job, because of the billing of the account. In the second one every job was green, with `apk`, but for `deploy`: `test_map` compares what a container said, and Docker had written there that it brings the image of PostGIS. Before, another test had always brought it first. `Stage.once` runs with `--quiet` now, and the test compares as before. Seen with an image that was not there: without `--quiet` the words of Docker stand in the answer, and with it only those of the container.

The first run of that repair, [52227688399](https://github.com/omardefdev/taxi/actions/runs/52227688399), was green in `deploy` and red in `server (en-US)`. `PresenceRoundTests` connected a driver after he went online, and the message of that came late, so he heard one more than the test expected. He connects first now, and the test expects that message too. With a delivery that was made 0.4 s slower in a copy, the old test fails each time with the same words and the new one passes. All 349 tests of the channel, the drivers, the trips and the store ran with that slow delivery: two gave up after their ten seconds, because they wait for a long row of messages, one of them for 1,700. None of those had failed, and with a shorter pause or a longer patience all of them came. No other test failed.

## Every new rule, seen to fail

In a copy outside the repository the rules below were broken, and the copy was put back after each round. Each of them made at least one test fail.

| Broken on purpose | The test that failed |
| --- | --- |
| The clock of a phone is not judged. A mock location is never refused. A point counts later than its arrival | `PointRulesTests`, `PhoneClockTests`, `LocationTests` |
| An older point takes the place of the newest one in the store | `DriverPlacesTests.The_newest_moment_decides` |
| The table gives no answer while the store is away | `StoreAwayTests`, `DriverPlacesTests` |
| Each batch is written by itself | Five tests of `LocationWriterTests`, `ManyDriversTests` |
| The log of a failed write says a place | `PlaceLeakTests` |
| An old point is told to the rider. The driver sees his own place in the trip too | `DriverOnTheMapTests` |
| A point from before the wish makes a driver present | `DriverStateTests`, `PresenceRoundTests` |
| The end of any session ends the wish. A driver who holds a trip goes offline at once | `DriverStateTests` |
| The end of a presence is told in each round | `PresenceRoundTests` |
| The silence of a driver counts from before he took the trip. A silent driver is told in each round | `LostSignalTests` |
| The first event comes before the groups | `ChannelJoinTests` |
| The connections stay open without the store. A new one is taken without it. The package asks the store at its end. A stored message counts as failed. The first use of the channel is not alone | `ChannelOverStoreTests` |
| The readiness does not ask the store. A server waits for each question to a store that hangs | `FastStoreTests` |
| A server of an environment starts without the name of a store | `SecretFileTests` |
| A full store drops something in silence | `FastStoreTests` |
| The longest pause of an app may be longer than a presence | `DriverPlacesTests` |
| ARCH-14: another project uses the client of the store | `ArchitectureTests`, see P-3 |
| A release without the secret of the store is not refused. A way back leaves the store running. Another database keeps the places. The hash of an old password stays | `test_deploy_host.py` |
| Anybody may do everything in the store. The store of a developer listens to the network. Two files name two images. The store writes large commands into a list | `test_store.py` |
| The store of an environment has a volume, or no bound of its memory | `test_fence.py` |
| The writer of the client leaves an event without content out | `test_client.py` |
| An app calls its channel open before the first event, or forgets what came before it | `realtime_channel_test.dart` |

This found one fault in the tests: with two of these rules broken, `FastStoreTests` waited without an end and did not fail. Its waits have an end now.
