# PLAN-17 — Receiving locations, and presence

| | |
| --- | --- |
| Wave | 1 (The first release). Its fourth plan |
| Depends on | PLAN-04 (the base of the server) and PLAN-09 (the sending of the driver app, with its first receiver). It builds on PLAN-08 (the channel), PLAN-13 and PLAN-13A (the environments) and PLAN-16 (the trip). It starts from `main` at `4e1483a`, the merge of PLAN-16 |
| Unblocks | PLAN-18 (the dispatch: who is near and available, and a store for its locks), PLAN-21 (the points of a trip), PLAN-25 (the map of the rider), PLAN-27 (online and offline in the driver app), PLAN-31 (the live map), PLAN-41 and PLAN-43 |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and the rehearsals of an environment in their box. No host and no phone take part |
| Written | 2026-12-28 |
| Execution prompt | `docs/plans/execution/PLAN-17-AGENT-PROMPT.md` |

## 1. Goal

The phone of a driver sends where it is. Until now the server stores every point and judges none. With this plan a point is judged before it counts, the newest place of every driver stands in a fast store, and a presence that ends by itself says whose phone is still there. The points are written in groups, and none that the server took is lost.

On this ground a driver says that he is online or offline, the system knows who is available, the rider of a trip sees the driver move, and a trip whose driver went silent is marked for staff.

The fast store is new in the system. It comes into development, into the tests and into both kinds of environment, and the realtime channel goes over it, so that a second server needs no change later.

No driver gets an offer yet: PLAN-18 builds the dispatch on what this plan answers. The screens come with PLAN-25, PLAN-27 and PLAN-29, the live map with PLAN-31, and the measured distance of a trip with PLAN-21.

Gate G0 is still open, by the decision D-259 of the owner. This plan needs no host and no phone.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «القرارات التقنية» with the row of Redis, «المعمارية», «وحدات الخادم», «نموذج البيانات» with `LocationPing`, and «الإسناد والتتبع اللحظي» with the way of a location inside the server |
| `docs/plans/ROADMAP.md` | The row of PLAN-17, and the rows of PLAN-18, PLAN-21, PLAN-25, PLAN-27, PLAN-29, PLAN-31, PLAN-33 and PLAN-41 to PLAN-43 |
| `docs/spec/features/F-06-driver-availability.md` in F-06.2, `F-07-live-tracking.md` in F-07.1, and `docs/spec/capabilities/C-11-security-controls.md` in C-11.3 | The three that name this plan: availability, live tracking, and the check of a location |
| `docs/spec/features/F-14-admin-overview.md`, `F-08-driver-trip-control.md`, and the capabilities C-02, C-03 and C-15 | What the live map, the dispatch, the driver's file and the final fare will ask of a place |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `05-trip-lifecycle.md`, `06-settings.md`, `07-notifications.md`, `09-non-functional.md`, `11-open-questions.md` | Sections 1 to 5, 10, 13 and 18 of the conventions. RL-5. The timeouts of the lifecycle. The rows of the settings that §3.16 names. N-01, N-04, N-08 and N-20. `Q-18`, `Q-59`, `Q-62`, `Q-85`, `Q-89` and `Q-128` with their defaults |
| `docs/DECISIONS.md` | D-259, D-133 to D-148 (the channel, above all D-136 and D-141), D-149 to D-165 (the sending, above all D-149 to D-151, D-155 and D-157), D-308 to D-332 (the environments, above all D-315 and D-326), D-333 to D-368 (PLAN-16, above all D-351 and D-360) |
| `docs/dev/README.md`, `reports/plan16-final-report.md`, `reports/plan13a-final-report.md`, `reports/plan09-final-report.md`, `reports/plan08-final-report.md` | Sections 4 to 8 and 11 of the guide. What each of these plans tells this one |
| `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Dispatch`, `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Messaging/Api/Realtime`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The first receiver, the empty module, the trip with its rounds, the hubs, the interfaces, and the readiness of a server |
| `packages/driver_location`, and in `packages/core` the client of the channel | How the driver app stamps and sends a point, what it does with a refusal, and when an app calls its connection open |
| `compose.dev.yaml`, `deploy/compose.yaml`, `deploy/environments/test.env`, `deploy/host`, `tools/deploy.py` with its parts | What a container of development and of an environment is, how a release meets a host, and what the fence of a shared host allows |
| `tests/`, `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/ci.py`, `tools/live_trial.py` | The helpers of the tests with their container, the descriptions with the client, the migrations, the pipeline, and the trials with a server of their own |
| Pages of Redis, of Valkey, of NuGet, of Docker Hub and of Android, read on 2026-12-28 | The facts at the end of this section |

**Facts**

- `main` equals `origin/main` at `4e1483a`, the merge of PLAN-16. Its tree is clean. Gate G0 is open. A test environment stands on a host of the owner, and its pipeline is not connected, so a merge releases nothing there.
- `POST /driver/locations` takes 1 to 500 points in at most 256 KiB, in any order, with the time at which the phone sent the batch. It checks the form and nothing else: no time, no accuracy, no speed and no mark. It stores each point once in `tracking.location_pings` with one statement, and answers with `newPoints` and `knownPoints` (D-149, D-150).
- A point has the time that the phone measured, the place, the accuracy, the speed, the direction, the mark of a mock location, the time at which its batch was sent, and the time of its arrival. The driver and the measured time are its key. A phone leaves out what it does not know, also the accuracy.
- The driver app stamps a point with the time that the location service of the phone gives its fix, and a batch with the clock of the phone at each try.
- The driver app sends a point every 5 seconds in a trip, and every 15 to 30 seconds outside one. It sends one batch at a time and tries again after pauses of up to 30 seconds (D-157). **A refusal deletes no point:** a batch that the server refuses comes again until its points are a day old.
- `IDriverPlaces.FindNewestAsync` of `Taxi.Shared/Tracking` gives the newest place of a driver from the stored points. A place counts for 60 seconds in all, the time that the phone kept it and the time since it arrived, and a mock location never counts (D-351). Only the step `Arrive` of a trip asks it.
- The module `Dispatch` has its entry type and nothing else: no table and no path.
- The module `Trips` keeps three values of the settings on each trip, has a round for late payments that runs once in a minute (D-360), and publishes `trips.trip.attention_needed.v1` with one of two reasons. `IOpenTrips` says whether an account is in a trip.
- The module `Identity` publishes `identity.session.started.v1` and `identity.session.ended.v1`. Only staff make a driver, and a driver whom staff blocked has no session. Nothing joins a driver and a vehicle: PLAN-33 does.
- `IRealtimeSender.SendNowAsync` sends to the connections that are open now and stores nothing: the way for a position. Conventions section 2 names `DriverLocationUpdated` for the rider app and `DriverStateChanged` for the driver app. Neither is registered.
- A hub adds a connection to its groups when it opens, and nothing tells the client when that is done. After a new connection the app reads the state through REST.
- A message of the channel reaches the connections of the server that delivers it (D-141). The sending names groups and no connection. Each server keeps the list of its own connections, can close each, and looks at their sessions every 10 seconds (D-136). The hubs are set up in one place, `HubEndpoints.AddHubs`.
- No fast store is in the system: no image, no client, no setting. `Q-85` has the default that it comes with this plan and carries the channel from then on.
- `compose.dev.yaml` has the database of a developer and nothing else. Several tools and tests of the repository read it. The tests take its image from that file and start one container of their own for a whole run, and every test class gets a database of its own. A test server has every map service away unless its test plays one.
- A container of an environment reads its own files only, has no right of the system, a file system that it cannot write, a bound of its memory, of its processor, of its processes and of its log, and an image that comes through the registry of the host with its digest. A secret is made on the host by `setup` and read as a file. A release starts the containers in a fixed order, and `SERVICES` of `deploy/host/environment.py` names six.
- On a shared host a fence reads every release before it starts. It allows all our containers together 3 cores and 3.5 GB of memory, with the registry (D-315, D-326). A command of the server counts for the cores and not for the memory. **Both sums are used up exactly today:** 3,456 MB and the 128 MB of the registry, and 2.85 cores and the 0.15 of the registry.
- A release takes its images from the registry of the host. Its first step, in which nothing that runs changes, refuses a release that names an image which is not there. `setup` brings the programs of a host, its secrets and the images of others, and no release changes the programs or the secrets.
- The container of the server is healthy when the server says that it is ready, and a release waits for that. The proxy asks `/health`, which says only that the server runs. `/health/ready` asks the database today.
- The rehearsal of an environment runs in a box on the owner's computer, once for a host of its own and once for a shared one with a played neighbour. Both together take about half an hour.
- `cfg.tracking.presence_ttl_s` with 60, `cfg.tracking.max_accuracy_m` with 50, `cfg.tracking.max_speed_kmh` with 160, `cfg.tracking.write_batch_s` with 1, `cfg.security.mock_location_block` with on and `cfg.trip.attention_no_signal_min` with 5 are rows of the settings file. The code declares none of them. A module can declare that one setting is never above another (D-151).
- F-06 belongs to PLAN-17, PLAN-18, PLAN-27 and PLAN-28, F-07 to PLAN-08, PLAN-09, PLAN-17, PLAN-25 and PLAN-29, and C-11 to PLAN-05, PLAN-06, PLAN-17 and PLAN-41. PLAN-27, which builds online and offline in the app, depends on this plan and not on PLAN-18.
- `Q-18` belongs to the authority: the phone is enough for tracking, and locations enter behind `ILocationIngest`. `Q-59`, `Q-85` and `Q-89` belong to the team: the thresholds of the settings file, the channel over the fast store from this plan on, and a batch whose times are moved when the clock of the phone is wrong by more than 30 seconds. All four are open.
- The stage `server` runs 1,670 tests for each culture. In the request of PLAN-16 its two jobs took 10:06 and 6:54, the job of the apps 3:39, and the stage `deploy` 6:36. On the owner's computer a run of the stage `server` left 13,412 of the 16,384 ports of Windows free.

These facts were read on the pages of their makers on 2026-12-28. P-2 confirms each one that it can with the thing itself.

- **Redis.** From version 8 on, Redis comes under three licences to choose from: two that are no open source, and the AGPL. The versions 7.4 to 7.8 had only the first two. Version 7.2, the last one under the BSD licence, has reached the end of its life.
- **Valkey.** A project of the Linux Foundation that began as a copy of Redis 7.2.4 and kept the BSD licence with three clauses. Its release 9.2 came on 2026-11-19, and 9.2.1 a week later. It has the commands `GEOADD` and `GEOSEARCH`, users with their rights in a file that may hold the hash of a password in place of the password, and its image `valkey/valkey` carries `valkey-server` and `valkey-cli`.
- **The client.** `StackExchange.Redis` has the MIT licence and calls itself a client of the protocol, for Redis and others. Its newest stable version was 3.6.0 of 2026-12-18, the third release of that month, beside a candidate of a version 4. The last version of its line 2 was 2.10.1 of November 2025.
- **The channel.** `Microsoft.AspNetCore.SignalR.StackExchangeRedis` has the MIT licence. Its newest version for .NET 10 was 10.0.16, and it asks for the client from 2.7.27 on and for `MessagePack`. Its guide says to give each application a prefix of its own when several share one store.
- **Android.** Its documents say of the time of a location: a fix of the satellites has the time of their clock, a fix of another source mostly has the clock of the phone, which can be wrong, and nothing promises that two locations have their time from the same clock.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The fast store

- The fast store is one server that keeps what it holds in memory and speaks the protocol of Redis. BUILD-PLAN calls this place Redis, and the documents keep that word where they have it.
- **The program is Valkey** `[proposed]`: the newest stable release of its line 9 on the day of P-2, by its digest. It is under the BSD licence. Redis itself is not taken: its versions under that licence have ended their life, and the newer ones come under licences that ask more of whoever runs them.
- The client is `StackExchange.Redis`, in the version that P-2 saw work together with the package of the channel.
- It holds the newest place of each driver, and the messages of the channel in passing. PLAN-18 adds the locks of the offers. **It holds nothing that cannot be built again**, and it writes nothing to a disk.
- The database stays the one truth: every point, every wish of a driver and every trip stands there.
- Its memory has a bound. When it is full, it refuses a write, and drops nothing in silence.
- It asks for a password, which stands in no argument and in no variable. It listens inside an environment alone, and on the loopback of a developer's computer.
- A server opens its connections to it in one place, the base of the server. A module asks that place and opens none.
- A module reads and writes its own keys alone, and every key begins with a part that two environments, or two test classes, never share.
- It holds places of persons. It writes no command into a log, and nothing but our server reaches it.

### 3.2 The fast store in development and in the tests

- `compose.dev.yaml` gets the fast store beside the database, with the same digest as an environment, on a port of the loopback that is not the usual one of such a store. It has the password of local development, as the database has `[proposed]`.
- Every reader of that file still finds its own image.
- The tests take the image from that file and start one container for a whole run, when the first test asks for it, as they do with the database. Its password is made at that start.
- **A test server names no fast store unless its test asks for one.** A server without a store does what §3.15 says for a store that is away, its channel stays inside the server, and its readiness asks no store. So most tests open no connection to it.
- In `Production` and in `Staging` a server that names no fast store does not start, and says which setting is missing.
- A tool of the repository that starts a server gives it a store of its own, as it gives it a database of its own, or names none.

### 3.3 The fast store in an environment

- It is one more container of `deploy/compose.yaml`, `store` `[proposed]`, made as the guide says for a container of an environment: its own files only, no right, no port of the host, the inner network, a check of its health with a program of its image, and its bounds.
- It has no volume, with a name or without one. What it holds lives in memory.
- Its password is a secret that the host makes at `setup`. The server reads it as a file. The store gets it without an argument and without a variable: as a file of its users that holds the hash alone `[proposed]`.
- **The bounds of D-315 and D-326 stay: 3 cores and 3.5 GB for all our containers, with the registry.** So the store takes what it gets from the others: 64 MB and 0.1 core `[proposed]`. Which containers give is decided by what the rehearsal measures, and none goes below its largest use there with a quarter to spare.
- A release starts the store before the server, asks it for its health, and asks the server for its readiness (§3.15). A command of the server, like the migration, never needs the store.
- **A host that stands needs `setup` before its next release:** it brings the image, the secret and the programs that know the new container. A release that comes first is refused in its first step, where nothing that runs has changed, and the release of before runs on.
- That way is tried once, in a box that was set up from the commit before this plan: the release is refused, `setup` runs, the release passes, and the database is the one of before.
- Both rehearsals pass from nothing with the new container, and the played neighbour is as before and was never interrupted.
- This plan does not touch the host of the owner. The final report says in plain words what he runs there.

### 3.4 The way of a point

Every batch goes this way, in this order:

1. **The form**, as today: `common.validation_failed` for a batch that has not its form.
2. **The moment that counts** of each point (§3.5).
3. **The checks**, which give each point its verdict (§3.6).
4. **The write**, together with the points of others (§3.8).
5. **The newest place** of the driver, from the newest accepted point that the write stored as a new one (§3.9).
6. **The rider** of the trip that the driver holds (§3.12).
7. **The answer** (§3.7).

- Every point that has its form is stored once, with its verdict.
- A point that the table knew already keeps its first verdict and moves nothing.
- One entry takes points, `ILocationIngest` (`Q-18`). The path of the driver app is its only caller today, and a device in a vehicle could become a second one.
- The fifth and the sixth step never fail a batch. When the store or the channel is away, the points are stored all the same, and the batch gets its answer.

### 3.5 The clock of a phone

A point brings two times from its phone, and the server adds a third:

| Time | What it is |
| --- | --- |
| Measured | The time of the point, as the location service of the phone gives it. It stays the key of a point |
| Sent | The time at which the phone sent the batch, by the clock of the phone |
| Arrival | The time at which the server took the batch, by the clock of the server |

- Nothing promises that Measured and Sent come from the same clock, and the clock of a phone can be wrong. So the server trusts neither for a moment.
- A point can be read in two ways: Measured as it stands, or Measured moved by the difference between Arrival and Sent. The first is right when the satellites stamped the point, the second when the clock of the phone did.
- **The moment that counts is the later of the two readings, and never later than Arrival** `[proposed]`.
- So a driver is never taken for absent because the clock of his phone is wrong. A point can count as newer than it is, by no more than the time that the phone kept it.
- The table keeps Measured, Sent, Arrival and the moment that counts. Every reader that needs a moment takes the last one: the presence, the newest place, the age of a place for `Arrive`, the map of the rider, and PLAN-21 for the edges of a trip. The order of the points of one driver stays the order of their measured times.
- A point whose measured time is more than 30 seconds later than both Sent and Arrival gets the verdict `Clock` `[proposed]`.
- The answer of a batch says by how many whole seconds Sent differs from Arrival, when that is more than 30 `[proposed]`. PLAN-27 tells the driver from 5 minutes on.
- This differs from the default of `Q-89` in one point: a time is never moved back, and it is moved forward also below 30 seconds. A decision gives the reason.

### 3.6 The checks of a point

The points of a batch are judged in the order of their measured times. The checks run in this order, and the first that fails names the verdict:

| Verdict | When | Setting |
| --- | --- | --- |
| `Clock` | Its measured time is later than both other times, as §3.5 says | None |
| `Mock` | The phone calls it a mock location, while the switch is on | `cfg.security.mock_location_block` |
| `Accuracy` | It names no accuracy, or one above the limit | `cfg.tracking.max_accuracy_m` |
| `Speed` | From the point before it, it would need more speed than the limit | `cfg.tracking.max_speed_kmh` |
| `Accepted` | None of these | |

- The point before is the accepted point of the driver that was measured last before it: in the same batch, or else the newest one that the fast store knows. A point before that was measured more than 20 seconds earlier does not count `[proposed]`, and without a point before the check passes.
- The speed is the straight line between the two places, less the accuracy of both `[proposed]`, by the time between their measurements, which counts as one second at least.
- **A point that is not accepted moves no place, keeps no presence, reaches no rider and is no part of a distance.** It stays in the table with its verdict, so that staff can see it later (C-11/AC-7) and N-04 can count it.
- While the switch is off, a mock location is judged like every other point and keeps its mark.
- A batch reads the settings once.

### 3.7 The answer of a batch

- The answer keeps `newPoints` and `knownPoints` as they are. New are `refusedPoints`, which says how many of the new points were not accepted, and the difference of the clock of §3.5.
- The limits of a batch and its form do not change. The driver app of today reads the answer without a change.
- **A batch is never refused for what its points are.** The driver app sends a refused batch again and again, so a point that does not count is stored with its verdict and answered like every other.
- A batch is taken whole or not at all. An answer of 200 says that every point of it is stored, as a new one or as a known one.
- When the write fails, the answer is `common.temporarily_unavailable`, and the app sends the batch again, as it does today.

### 3.8 Writing in groups

- All points that arrive within `cfg.tracking.write_batch_s` seconds are written together, in one write for all drivers, in the order of their keys. A point that is known is left out by its key, as today, and the write says which points were new.
- **A request gets its answer when its points are stored.** So the server never says that it took a point that a failure could still lose (F-07 BR-3, N-04).
- A group has at most 5,000 points `[proposed]`. A full group is written at once.
- At most 50,000 points wait for a write `[proposed]`. A batch beyond that gets the answer of §3.7 for a failed write at once.
- When the write of a group fails, every request that waits for it gets that answer, and nothing of the group counts as stored.
- A server that stops writes the group that waits before it ends.
- Two servers write their own groups, and the key keeps a point from being stored twice.
- A server can be told to write without the wait. The servers of the tests are, except in the tests of this section.
- The table of the points gets the verdict and the moment that counts. It is not split by month here: PLAN-21 does that with the tracks.

### 3.9 The newest place and the presence

- For each driver the fast store has the newest accepted point: the place, the moment that counts, the measured time, the accuracy, the speed and the direction. A point takes that place only when its moment is later. So a late batch with old points changes nothing.
- **The presence** of a driver holds while the moment of that point is not older than `cfg.tracking.presence_ttl_s` seconds, by the clock of the server at the time of the question. Nothing has to run for it to end, and the next accepted point brings it back, without a tap of the driver.
- What the store drops by itself is a matter of room and decides nothing. A place stays there for 12 hours after its moment `[proposed]`, so that a map can show where a silent driver was last.
- **The store is a faster way to what the table says.** A question about one driver, or about a list of drivers, that the store cannot answer for a driver is answered from the stored points, by the same rules.
- `cfg.tracking.interval_idle_max_s` is never above `cfg.tracking.presence_ttl_s`.
- `IDriverPlaces.FindNewestAsync` answers with the newest accepted place of a driver while its moment is not older than 60 seconds. So the age of a place is counted as §3.5 says, and a mock location counts for `Arrive` exactly while the switch of §3.6 lets it count anywhere `[proposed]`. This changes D-351 in these two points, and a decision says why.
- The module `Tracking` answers four more questions through `Taxi.Shared/Tracking`. The first one is `IDriverLocator`, the name of BUILD-PLAN:

| Question | For |
| --- | --- |
| The present drivers within so many metres of a point, the nearest first, at most so many, each with the place and the metres | The dispatch of PLAN-18 |
| Every driver whose newest place is not older than a given time, with the place, the moment, and whether the presence holds | The live map of PLAN-31 |
| For a list of drivers, the moment of the newest accepted point of each, and whether the presence holds | §3.11 and §3.13 |
| The newest place of one driver with its moment, however old it is | §3.12 |

- The first two questions need the fast store. Without it they answer that they cannot know, and never with an empty list.
- A place leaves the module through these questions and through §3.12, and in no other way.

### 3.10 Online and offline

The wish of a driver to get offers belongs to the module `Dispatch`. It is `Online` or `Offline`, the two words of the glossary.

| Path | What it does |
| --- | --- |
| `POST /driver/online` | The driver wants offers from now on |
| `POST /driver/offline` | The driver wants no offers. A driver who holds a trip goes offline when the trip leaves him |
| `GET /driver/state` | The wish, whether an offline waits for the end of a trip, whether the presence holds, and whether the driver holds a trip |

- The wish stands in the database. Every change is a row that stays: the driver, the moment, the new wish, and why it changed. PLAN-33 shows these rows in the file of a driver.
- Every driver with a session may go online. A vehicle and a permit are not asked: nothing knows them before PLAN-33 (`Q-62`).
- A path that is called twice answers the same, and changes nothing the second time.
- **Offline in a trip** waits (F-06 BR-9). The wish stays `Online` until the trip is completed, cancelled or given back, and then the driver is offline. A new `POST /driver/online` in that time takes the wait away.
- **The end of a session** makes the wish that this session set `Offline`, after the trip that the driver holds: a sign-out, another device, or a block of staff. The end of another session changes nothing. A new session begins `Offline`, as the app does (D-155).
- `DriverStateChanged` goes to the driver with every change of the wish and of the presence: of the wish with the change, and of the presence when the round of §3.11 sees it. It holds what `GET /driver/state` holds.

### 3.11 Who is available, and who went silent

- A driver is **available** when the wish is `Online`, the presence holds, and no trip is held (F-06 BR-5). One function of the module says it for a driver. PLAN-18 builds its search on it and on the first question of §3.9.
- A round of the module looks at the drivers whose wish is `Online`, every 5 seconds `[proposed]`, and asks the third question of §3.9 for all of them at once.
- The round remembers for each of them whether it saw him present. When the presence of a driver whom it saw present has ended, it notes the moment and publishes `dispatch.driver.presence_ended.v1`, once. When the presence is back, the note goes.
- A driver who went online and has sent no accepted point since is not present, and nothing is published for him.
- The event holds the driver and nothing else. PLAN-19 makes the notification of it (F-06/AC-6).
- **A loss needs a proof:** a newest accepted point that is older than the time of presence, in the store or in the table. So a start of the fast store sends no driver a false word (N-20), and the round works while the store is away.

### 3.12 The rider follows the driver

- When a batch stored a new accepted point of a driver who holds a trip in `Accepted`, `Arrived` or `InProgress`, the rider of that trip gets `DriverLocationUpdated` at once: the newest such place of the batch, its direction, and its moment. The message is stored nowhere, and nobody else gets it (RL-5).
- A point that is older than the newest place of the driver sends nothing. The `sequence` of the message grows with its moment, so an app drops an older one.
- Who that rider is, the module `Trips` says at that moment, through `Taxi.Shared/Trips`. So no place goes out after the step that ended the three states has answered (F-07/AC-5).
- An answer of `GET /trips/{id}` and of `GET /trips/current` holds, for the rider and in the three states alone, the newest accepted place of the driver with its moment, also when it is old. The app shows its age (F-07/AC-4).
- A point that is not accepted changes neither (F-07/AC-3).

### 3.13 A driver who is silent in a trip

- `cfg.trip.attention_no_signal_min` is a fourth value that a trip keeps from its request on. A trip from before this plan gets the default.
- A round of the module `Trips`, beside the one for late payments, looks at the trips in `Accepted`, `Arrived` and `InProgress`. When the driver of one has had no accepted point for longer than its minutes, the round notes the moment on the trip and publishes `trips.trip.attention_needed.v1` with the new reason `SignalLost`.
- The silence is counted from the newest accepted point of the driver, or from the moment at which he took the trip, whichever is later.
- The note goes when a point came again. So a second silence is raised again, and one silence once.
- The state of the trip does not change (F-07). PLAN-19 tells staff.
- A new reason is a new value of an event that no handler reads yet. It needs no new version.

### 3.14 The channel over the fast store

- The package of ASP.NET Core for it joins where the hubs are set up, and no module changes (`Q-85`, D-141).
- An environment says whether its channel goes over the store. Both kinds of environment say yes `[proposed]`. A server without a store says no.
- The messages of an environment have a prefix of their own.
- With two servers and one store, a message that one server delivers reaches a connection of the other, on each of the three hubs.
- **No message is lost between the opening of a connection and its groups.** Each hub tells a connection that it has joined its groups, with an event of the channel that is the first one of every connection, `ChannelOpened` `[proposed]`. The client of `packages/core` calls a connection open when it has that event, and only then the app reads the state through REST.
- No page of the panel listens to its hub yet. Its script learns the same with the first page that does, in PLAN-31.
- **A channel that cannot carry a message says so.** While the store does not answer, a server whose channel goes over it closes its connections and takes no new one. So every app sees that the channel is away and reads through REST (N-08).
- The limits of the connections and the end of a session stay as D-136 says.

### 3.15 When the fast store is away

| What | While the store does not answer | When it is back |
| --- | --- | --- |
| A batch of points | It is judged, written and answered as always. The first point of a batch has no point before it | The next accepted point writes the place of its driver |
| A question about one driver, or about a list of drivers | It is answered from the stored points | It is answered from the store |
| The first two questions of §3.9 | They answer that they cannot know | A driver is in them again with his next point, within the pause of the driver app |
| Online, offline and the state | They work | The same |
| The rounds of §3.11 and §3.13 | They work, from the stored points | The same |
| The message to the rider | It goes out where the channel can carry it | The same |
| The channel, where it goes over the store | It closes its connections and takes none. No server fails, and the apps read through REST (N-08) | New connections open, without a restart of a server |
| `GET /health/ready` | 503 | 200 |

- No request fails for a person because the fast store is away, except where this table says so.
- A server writes one warning when the store goes away and one line when it is back, and no line for each request in between.
- A call to the store waits for 2 seconds at most `[proposed]`, and no request waits longer for it.
- `GET /health` does not ask the store, and a command of the server opens no connection to it.

### 3.16 Settings, events and questions between the modules

| Setting | Default | Allowed `[proposed]` | Who reads it |
| --- | --- | --- | --- |
| `cfg.tracking.presence_ttl_s` | 60 | 30 to 300, and not below `cfg.tracking.interval_idle_max_s` | Each question about a presence |
| `cfg.tracking.max_accuracy_m` | 50 | 10 to 500 | Each batch |
| `cfg.tracking.max_speed_kmh` | 160 | 60 to 300 | Each batch |
| `cfg.tracking.write_batch_s` | 1 | 1 to 5 | The writer of §3.8 |
| `cfg.security.mock_location_block` | on | on or off | Each batch |
| `cfg.trip.attention_no_signal_min` | 5 | 1 to 60 | A request, for the trip |

- No app receives one of them. `cfg.tracking.signal_lost_s` and `cfg.tracking.admin_broadcast_s` wait for PLAN-25 and PLAN-31.
- No code of an error is new.

| New | Where | What it holds |
| --- | --- | --- |
| `dispatch.driver.presence_ended.v1` | An event of `Dispatch` | The driver |
| `SignalLost` | A reason of `trips.trip.attention_needed.v1` | Nothing more than the trip |
| `DriverStateChanged` | The realtime channel, to the driver | What `GET /driver/state` holds |
| `DriverLocationUpdated` | The realtime channel, to the rider of a trip | A place, its direction and its moment |
| `ChannelOpened` | The realtime channel, to the connection that opened | Nothing |
| `IDriverLocator` and three more questions | `Taxi.Shared/Tracking` | §3.9 |
| The rider who follows a driver | `Taxi.Shared/Trips` | §3.12 |

- **No event holds a place.** The one message that holds one is `DriverLocationUpdated`, which is stored nowhere.
- ARCH-14 is new: a type of the client of the fast store is named only in the base of the server, in the host, in the `Infrastructure` of a module and in the module `Messaging`.

### 3.17 Checks

| Check | What it guards |
| --- | --- |
| Tests of the moment that counts and of the verdicts, without a server | §3.5 and §3.6, with every limit at its edge |
| Tests of the path with a database and a fast store, under two cultures | §3.4 to §3.9 and §3.12, with a clock that the test moves |
| A test with 300 drivers who send at the same moments | §3.8: every point once, and far fewer writes than requests |
| Tests of the wish, of the rounds and of the two questions that the module `Trips` asks and answers | §3.10, §3.11 and §3.13 |
| Tests with a fast store that stops and starts in the middle | Every row of §3.15 |
| Tests with two servers and one store | §3.14 |
| The tests of the tools of the environments, both rehearsals, and the try of a host that stands | §3.3 |
| A test of the log, and ARCH-14 | No place in a log, in an event or in an entry, and the border of the client |
| The descriptions and the client | Three new operations, three new events of the channel, and the new parts of the answer of a batch and of a trip |
| The ports of the tests | A run of the stage `server` leaves enough of them free |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.18 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Fast store | المخزن السريع | The server that keeps the newest places and the messages of the channel in memory |
| Presence | الحضور | Proof that the phone of a driver reported an accepted location a moment ago. The glossary has the word |
| Online, offline | متصل، غير متصل | The wish of a driver to get offers, or not. The glossary has both |
| Available | متاح | Online, present, and without a trip |
| Verdict of a point | الحكم على النقطة | Whether a point counts, or why it does not |
| The moment that counts | الوقت المعتمَد | The time of a point as the server takes it, whatever the clocks of its phone say |

These names are fixed: the five verdicts, `DriverStateChanged` and `DriverLocationUpdated`, the event and the reason of §3.16, `ILocationIngest` and `IDriverLocator`, the name `store` once P-2 kept it, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `compose.dev.yaml`, `deploy/`, `tools/deploy.py` with its parts and their tests | The fast store in development and in an environment, with its secret, its bounds, its checks and what a release asks of it |
| `src/Taxi.Persistence`, `src/Taxi.Host` | The connections to the fast store, what a server does without it, and the readiness |
| `src/Taxi.Modules.Tracking` | The way of a point, the writer of §3.8, the newest place with the presence, the five questions, and the message to the rider, with its migration |
| `src/Taxi.Modules.Dispatch` | The wish with its rows, the three paths, the function of §3.11 and its round, with its first migration |
| `src/Taxi.Modules.Trips` | The rider who follows a driver, the place in an answer of a trip, and the round of §3.13, with its migration |
| `src/Taxi.Modules.Messaging` | The channel over the fast store, the first event of a connection, and a channel that closes when it cannot carry |
| `src/Taxi.Shared` | The questions of §3.16, the three events of the channel, the event and the reason |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | Three new operations, three new events, the new parts of two answers, the client that is written from them, and the part of the client that opens the channel |
| `tests/`, `tools/live_trial.py` | The tests of §3.17 with the container of the fast store, and the trials with a store of their own |
| `docs/dev/README.md` | Sections 1 to 3, 5 to 8 and 11: the fast store for a developer, ARCH-14, how a module uses the store, the way of a point, the licences, and what a host needs |
| `docs/spec/`, `docs/DECISIONS.md` | The conventions, the settings, the glossary, the lifecycle, F-06, F-07, F-14 and C-11 as they are built, the decisions of this plan, and the new questions |
| `reports/` | `plan17-progress.md` and `plan17-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-17-a | Before any change `main` equals `origin/main`, `4e1483a` is its ancestor, its last run is green, and `python tools/ci.py all` passes | The progress log |
| AC-17-b | The first commit of the branch holds the two input files, unmodified | The hash of the commit |
| AC-17-c | P-2 confirmed or corrected every fact of §2 that it could try, with the image, the client and the package themselves, before anything was built on it | The progress log |
| AC-17-d | The fast store is what §3.1 and §3.2 say: one digest in every file, nothing of it on a disk, a password that no argument and no variable holds, a bound of its memory with a refusal when it is full, and a server that names none does not start in an environment | Tests, and `python tools/deploy.py check` |
| AC-17-e | The container of an environment is what §3.3 says, the fence of a shared host accepts it, and the sums of D-315 did not move | The tests of the tools, in the stage `deploy` |
| AC-17-f | Both rehearsals pass from nothing in a new copy of the repository, and the played neighbour is as before and was never interrupted | The two rehearsals, with their times |
| AC-17-g | In a box that was set up from the commit before this plan, a release of this plan is refused in its first step, and the release of before runs on. After `setup` it passes, and the database is the one of before | The try of P-17, in the progress log |
| AC-17-h | The moment that counts follows §3.5 for a phone whose clock is right, ahead and behind, each with a point that the satellites stamped and one that the clock stamped, and the answer says the difference | Tests, with a moved clock |
| AC-17-i | Each verdict of §3.6 is given at the edge of its limit and in the order of the table, and a point that is not accepted moves nothing and stays in the table (F-07/AC-3, C-11/AC-7 at the data, C-11/AC-8) | Tests |
| AC-17-j | The answer of §3.7 holds, no batch is refused for what its points are, the limits of a batch did not change, a batch that comes twice does no harm, and the sending of the driver app works as before | Tests, and `python tools/live_trial.py sending` |
| AC-17-k | §3.8 holds: the points of a second are one write, an answer comes after its write, a failed write answers every waiting request and stores nothing of the group, a full queue answers at once, and a server that stops loses no point (F-07 BR-3) | Tests, with a moved clock |
| AC-17-l | With 300 drivers who send at the same moments for ten rounds, every point is stored once, and the writes are far fewer than the requests (N-04 in small) | A test, with its numbers in the progress log |
| AC-17-m | §3.9 holds: the newest moment decides, the presence ends and returns by the clock alone, a driver whom the store does not know is answered from the table with the same result, the order of the two settings is refused when it breaks, and `IDriverPlaces.FindNewestAsync` follows its rules on both ways | Tests, with a moved clock |
| AC-17-n | The four questions of §3.9 answer as their table says, also at the edge of a radius and of a time, and the first two say that they cannot know when the store is away | Tests |
| AC-17-o | The three paths of §3.10 work for a driver and for nobody else. An offline in a trip waits for each of the three ends (F-06/AC-8), the end of the session that set a wish ends it, every change is a row, and `DriverStateChanged` reaches the driver alone | Tests |
| AC-17-p | A driver is available exactly as §3.11 says. The round raises a lost presence once, nothing for a driver who was never present, and nothing false after a start of the store (F-06/AC-6 at the event) | Tests, with a moved clock |
| AC-17-q | `DriverLocationUpdated` reaches the rider of the trip in the three states and nobody else, and no place goes out after `End` (F-07/AC-5). An answer of a trip holds the place with its moment for its rider alone (F-07/AC-4 at the answer), and another rider finds nothing (F-07/AC-6) | Tests with open connections |
| AC-17-r | The round of §3.13 raises one silence once and a second one again, with the minutes that the trip keeps, and changes no state | Tests, with a moved clock |
| AC-17-s | §3.14 holds with two servers and one store, on each hub. A change that happens while a connection joins its groups is seen by its client, and a server whose store went away closes its connections | Tests |
| AC-17-t | Every row of §3.15 holds with a store that stops and starts in the middle of the work. After its start the drivers who send are in every question again within 60 seconds, and no trip changed its state (N-20 in small) | Tests |
| AC-17-u | No place and no coordinate of a driver stands in the log of the server, in an event, in an audit entry or in the text of an error, and the fast store writes no command into a log | A test that reads them |
| AC-17-v | The descriptions have three new operations, three new events of the channel and the new parts of two answers, and no other change, and the client has them | The differences, and the stage `apps` |
| AC-17-w | ARCH-14 holds and is seen to fail. No page and no screen changed, no permission and no role. The new migrations add, and change only what §3.8 and §3.13 name | The architecture tests, `git diff`, and `python tools/db.py check` |
| AC-17-x | After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | The count, in the progress log |
| AC-17-y | The guide, the specification, the register and the questions hold what §4 says, with the licence of each new thing, and the checker passes with 24 of 24 | The checker |
| AC-17-z | The request is merged with green checks, the final report has at most 200 lines and says what the owner runs on his host, nothing that the plan started still runs on his computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The offers, the candidates by their arrival time, the locks, and the acceptance | PLAN-18, on §3.9 and §3.11 |
| The notification of a driver whose presence ended, and the one of staff | PLAN-19, from the two events |
| The distance of a trip, the match of a trace to the roads, the tracks, the split of the table by month, and what is kept for a year | PLAN-21 |
| The screens of both apps, and the word to a driver whose clock is wrong | PLAN-25, PLAN-27 and PLAN-29 |
| A driver app that tells the age of a point by a clock that never jumps | PLAN-27, by a new question |
| The live map, its message to the panel, and a script of the panel that waits for the first event of its connection | PLAN-31, on the second question of §3.9 |
| The vehicle and the permit of a driver, the block by staff as a page, and the file of a driver with these rows | PLAN-33 |
| A limit for the batches of one driver, a driver with three mock locations, and every finer way to find a false place | PLAN-41 |
| The watch over the fast store, its alarms, and N-20 on a real environment | PLAN-42 |
| The load of N-01 to N-06 | PLAN-43 |
| A device in a vehicle | `Q-18` |
| The test environment on the host of the owner | The owner, with `setup` and a release |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-17)`.

1. The release of the fast store and its digest, the versions of the client and of the package of the channel, and where the licence of each stands.
2. How the fast store gets its password and its bounds, how its health is asked without a secret in an argument, and what the store of a developer has.
3. Which containers give memory and a share of the processor, and how much the store gets, inside §3.3.
4. The keys of the fast store: their names, what stands under each, and how a search near a point gives present drivers alone.
5. The new columns of the table of the points, what the migration says of the points from before, and the indexes.
6. The writer of §3.8: how a request waits, how a group is written, and what happens at the stop of a server.
7. The numbers of the clock and of the check of the speed, inside §3.5 and §3.6.
8. The shape of the five questions of `Taxi.Shared/Tracking`, of the question of `Taxi.Shared/Trips`, and where `ILocationIngest` stands.
9. The tables of the wish, the names of the three operations with their answers, and the names and the fields of the events of the channel.
10. The two rounds: their pauses, how they ask for many drivers at once, and what keeps two servers from raising a thing twice.
11. How the tests get a fast store, how two test classes stay apart, and which tests connect.
12. The words of ARCH-14 and how its check reads the code.
13. The prefix of the channel, the setting of an environment for it, the first event of a connection, and the test with two servers.
14. What a server does at its start, in its log and with its connections when the store is away, inside §3.15.
15. A limit that is marked `[proposed]` in §3 may move when P-2 or a rehearsal shows that it is wrong. The decision gives the reason.
16. How many migrations there are, and the default of a trip from before.
17. The name of the container, and the port of the store on a developer's computer.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A point is lost between the answer and the disk | The answer waits for the write (§3.8), and AC-17-k and AC-17-l try it |
| The fast store becomes a second truth | It holds nothing that cannot be built again, the table answers where the store cannot, and §3.15 says what each part does without it |
| A phone stamps a point with the time of the satellites or with its own clock, and the server cannot know which | §3.5 takes the later reading and never one after the arrival, so no clock shuts a driver out. A question asks the team before PLAN-27 |
| A vehicle that stands sends every 30 seconds, and one lost try ends a presence of 60 | The presence returns by itself with the next point, and a question asks the team before the field trial |
| The new container takes room from a neighbour on a shared host | The sums of D-315 stay, the fence checks them, and both rehearsals run |
| The host of the owner gets a release before its `setup` | The first step of a release refuses it and changes nothing, P-17 tries that, and the final report names the command |
| The channel now needs the fast store | It closes its connections when it cannot carry, the apps read through REST (N-08), and an environment can switch this way off |
| The client moves fast, and its newest line is young | P-2 tries the version with the package of the channel before it is pinned, and ARCH-14 keeps its types in few places |
| A place of a driver reaches a log | Only §3.9 and §3.12 let a place out, and AC-17-u reads the log |
| The program is not the one that BUILD-PLAN names | It speaks the same protocol, the image is one line, and a question asks the team before production |
| The many new tests use up the ports of the owner's computer, or the minutes of the pipeline | A test server names no store unless it needs one, and AC-17-x counts |
