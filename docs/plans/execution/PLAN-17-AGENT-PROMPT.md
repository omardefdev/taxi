# PLAN-17 agent prompt — Receiving locations, and presence

You are the implementation agent for **PLAN-17** of the taxi system. Execute this prompt completely in this session.

This plan gives the system the judgement of a location and the presence of a driver: a fast store with the newest place of every driver, points that are written in groups, the wish of a driver to be online, the place of the driver for the rider of a trip, and the realtime channel over that store. It builds no dispatch, no offer, no notification, no measured distance, no live map, no page and no screen of an app.

## 1. Situation

- `main` equals `origin/main` at `4e1483a`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has three plans: the catalog, the fares with the estimate, and the trip with its states. Gate G0 is open by the decision D-259 of the owner.
- A test environment stands on a host of the owner since PLAN-13A, beside another system of his. Its pipeline is not connected, so a merge releases nothing there. Two parts of PLAN-13A are "not yet": a phone on its mobile network, and that pipeline. They wait for the owner and are no part of this plan, and the progress log of PLAN-13A stays as it is.
- **This plan changes what an environment runs, and it uses no host.** It uses no phone, no emulator and no browser either, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. It is his.
- The server stores every point of a driver and judges none. `IDriverPlaces` answers from the table. The module `Dispatch` is empty. Nothing in the system is a fast store.
- Four questions are open: `Q-18` of the authority, and `Q-59`, `Q-85` and `Q-89` of the team. This plan builds on their defaults, and leaves the one of `Q-89` where PLAN-17 §3.5 says. Do not wait for an answer.
- Three things that stand on this plan are built by later plans: the dispatch (PLAN-18), the notifications (PLAN-19) and the live map (PLAN-31). You build none of them, and two questions of PLAN-17 §3.9 have no caller in the server yet.
- This plan adds three operations for the driver app, three events of the channel and no page. Nothing at the proxy changes: a path under `/api/v1/` needs nothing there.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-16 one run of the stage `server`, with its two cultures, left 13,412 of them free. When all stages and the images are built side by side, the database of a test can need more than 15 seconds for a connection.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it.
- Each run of the pipeline uses about 30 minutes of the owner's account. Expect about 150 minutes in all, and say the real number at the end. A rehearsal takes about a quarter of an hour on this computer. Run each as often as the steps say, and once more only after a repair.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-17-location-ingest-presence.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 6 the first start with the database. In section 7 a table and its migration, an event and its handler, an event of the realtime channel, a setting, a path for riders or for drivers, a step of a trip from another module, what another module hears and asks of a trip, the newest place of a driver, work that runs by itself, an endpoint, a live value on a screen, the sending of the location, a container of an environment, and a setting or a secret of an environment. Sections 8 and 9. Section 11, whole.
3. `reports/plan16-final-report.md`, whole. In `reports/plan13a-final-report.md` what it says of the fence, of the bounds and of the two rehearsals. In `reports/plan09-final-report.md` and `reports/plan08-final-report.md` what each tells PLAN-17.
4. `docs/reference/BUILD-PLAN.md`: «القرارات التقنية», «وحدات الخادم», «نموذج البيانات» and «الإسناد والتتبع اللحظي». In `docs/plans/ROADMAP.md`: the rows of PLAN-17 to PLAN-21, PLAN-25, PLAN-27, PLAN-29, PLAN-31, PLAN-33 and PLAN-41 to PLAN-43.
5. `docs/spec/features/F-06-driver-availability.md` and `F-07-live-tracking.md`, whole. In `docs/spec/capabilities/C-11-security-controls.md` C-11.3 with its rules and its criteria. In `F-14-admin-overview.md` the live map, in `F-08-driver-trip-control.md` the step `Arrive`, and in `C-03-employee-drivers.md` what joins a driver and a vehicle.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 5, 10, 13 and 18. In `04-roles-permissions.md` RL-5. `05-trip-lifecycle.md` with its timeouts. `06-settings.md` with its rules and its limits. In `07-notifications.md` the rows of a driver who is offline and of a trip that needs attention. In `09-non-functional.md` N-01, N-04, N-08 and N-20.
7. In `docs/spec/11-open-questions.md`: `Q-18`, `Q-59`, `Q-62`, `Q-85`, `Q-89` and `Q-128`.
8. In `docs/DECISIONS.md`: D-259, D-133 to D-165, D-308 to D-332 and D-333 to D-368.
9. The code. `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Dispatch` and `src/Taxi.Modules.Messaging`, whole. In `src/Taxi.Modules.Trips`: `Application`, `Api` and the round for late payments. In `src/Taxi.Modules.Identity`: where a session ends. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the start, the health and the files of its settings. In `packages/driver_location`: where a point and a batch get their times, and the sender. In `packages/core`: the folder `realtime`.
10. `compose.dev.yaml`, everything under `deploy/` except `deploy/test.local.json`, `tools/deploy.py` with the files `tools/deploy_*.py`, and `tools/live_trial.py`.
11. The tests in `tests/Taxi.IntegrationTests/Tracking`, `Trips`, `Realtime`, `Events`, `Identity`, `Settings`, `Deployment`, `Database`, `Logs` and `Support`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`. `deploy/tests` and `tools/tests`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`.

**Precedence:** this prompt and PLAN-17, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-17 §6 lists what waits for later plans. You work in the modules `Tracking` and `Dispatch`. In the module `Trips` you add what PLAN-17 §3.12 and PLAN-17 §3.13 name, and in the module `Messaging` what PLAN-17 §3.14 names. You add to `Taxi.Shared`, `Taxi.Persistence`, `Taxi.Host`, `compose.dev.yaml`, `deploy/` and the tools what PLAN-17 §4 names. Of the apps, the client that is written from the descriptions changes, and in `packages/core` the part that opens the channel. No page, no screen, no permission and no role is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The bounds of the memory and of the processor are data of an environment and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-17)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** Gate G0 is open, and nothing of this plan changes a word of its record. A rehearsal in a box proves the tools and the files of a release, and not the host of the owner. A test with 300 drivers proves the writer, and not N-01. No test of this plan had a phone: what a real phone says of its clock is not proven. The defaults of the four open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-17 §3.18 are fixed, and so are the names of the glossary and of BUILD-PLAN. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** A point is where a person is. No place and no coordinate of a driver stands in a log, in the text of an error, in an event or in an audit entry. The fast store holds places: it writes no command into a log, and nothing but the server reaches it. A place leaves the module `Tracking` only as PLAN-17 §3.9 says. A type that holds a place is a class and no record. Nothing is asked of another site at run time. The data of a test are invented.
8. **The table is the truth.** The fast store holds nothing that cannot be built again, and a point reaches it only after the write that stored the point. What the store cannot say of a driver, the table says by the same rules. No trip changes its state because of the store, and no person gets an error because it is away, except where PLAN-17 §3.15 says so.
9. **One module, one transaction.** A module writes its own tables and its own keys of the store alone, and no module reads the tables or the keys of another one. What another module needs, it asks through an interface of `Taxi.Shared` or hears through the outbox. The wish of a driver is of `Dispatch`, the places are of `Tracking`, and the trip is of `Trips`.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no offer, no search for a driver, no notification, no live map, no screen. The first two questions of PLAN-17 §3.9 are answered and tested, and nothing in the server asks them yet. No vehicle and no permit is checked. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. The presence is decided by the clock of the server, so no test waits for a store to forget a key. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures.** The server tests pass under `ar-SA` and `en-US`. A number, a moment and a coordinate travel in one form whatever the culture is, also into the fast store and out of it.
13. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change, and ARCH-14 is new. The Domain of a module knows no database, no store and no web. A module knows another one only through `Taxi.Shared`. Only `Messaging` and the host use a type of SignalR.
14. **Tools of others.** This plan brings one new image and two new packages, and nothing else: the fast store of PLAN-17 §3.1, its client, and the package of ASP.NET Core that carries the channel over it. Each is pinned, the image by one digest in every file, and the guide names the licence of each. Do not trust what you remember of an interface, and do not trust a fact of PLAN-17 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of local development: the one of the database and, from this plan on, the one of the store of a developer. The password of the store of an environment is made on its host by `setup` and stays there: no variable, no argument and no log holds it, and the store itself gets its hash alone. A test, a rehearsal and a box make their own passwords when they run. If a secret was pushed, stop and tell the owner.
16. **No host and no device.** The test environment of the owner is not yours in this plan: no command goes to a host, nothing is released there, and its address is asked nothing. Do not open `deploy/test.local.json`, and give no command of `tools/deploy.py` the name `test`. The boxes of the rehearsal are yours. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins and the image of the fast store, to add the two packages, to start the containers of development, one more database and one more store for P-2, and the boxes of the rehearsal. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins and of the image of the fast store, the pages of the makers of the three new things for P-2, and GitHub. Nothing else.
20. **Git.** Work on the branch `plan-17-location-ingest-presence`, created from the newest `origin/main`. Commit after every step with the message `plan-17: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run and the rehearsals. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-17 §3 and §7, and record the decision. Do not ask him for a host, a phone, or an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- P-2 finds no version of the client that works with the package of the channel. Build everything except PLAN-17 §3.14, let no environment send its channel over the store, and say it in the first line of your final reply. AC-17-s then fails, and the owner decides.
- P-17 shows that a release before `setup` is not refused in its first step, or that the release of before does not run on. The programs of a host that stands are not yours to change. Write exactly what happened and at which step, go on with the plan, and say it in the first line of your final reply. AC-17-g then fails, and the owner decides.
- P-19 counts fewer free ports than AC-17-x asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan17-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the tools really do, in the progress log |
| P-3 | The fast store in development and in the tests | the image, the connections, the readiness, ARCH-14 |
| P-4 | The fast store in an environment | the container, its secret, its bounds, what a release asks |
| P-5 | The settings, the clock and the verdicts | the judgement of a point, without a database |
| P-6 | The table and the writer | the two columns, and the points in groups |
| P-7 | The way of a batch, and its answer | `ILocationIngest`, and the path as its caller |
| P-8 | The newest place, the presence and the questions | the keys of the store, and the five questions |
| P-9 | Online and offline | the wish in the module `Dispatch`, with its three paths |
| P-10 | Who is available, and who went silent | the function, the round and its event |
| P-11 | The rider follows the driver | `DriverLocationUpdated`, and the place in an answer of a trip |
| P-12 | A driver who is silent in a trip | the round of the module `Trips`, once for a silence |
| P-13 | The channel over the fast store | two servers, the first event, a channel that closes |
| P-14 | When the fast store is away | every row of the table, with a store that stops |
| P-15 | The descriptions and the client | the files that are written anew |
| P-16 | Many drivers, logs, and what must not have changed | the tests of AC-17-l and AC-17-u, the comparisons |
| P-17 | The rehearsals, and a host that stands | both rehearsals from nothing, and the try in a box |
| P-18 | Guide, specification, decisions, questions | the documents of PLAN-17 §4 |
| P-19 | Pipeline, request and green checks | every job green, and the ports |
| P-20 | Final report and merge | `reports/plan17-final-report.md`, the merge |

### P-0 Preflight, resume

1. If `reports/plan17-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-17` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-17`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-17 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for another program of the fast store, and for an answer to `Q-59`, `Q-85` or `Q-89`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `4e1483a` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan17-progress.md` with the start time, what you found for AC-17-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-17-location-ingest-presence`.
2. Commit `docs/plans/PLAN-17-location-ingest-presence.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-17 plan and prompt`. Record its hash for AC-17-b.

### P-2 First try

Before anything is built on them, try these in scratch folders outside the repository (AC-17-c). Every container, file and database of this step ends with the step.

1. **The ports.** Read in the guide how the ports of the tests are counted. Run the stage `server` and count the free ports at its end. This is the number before the plan.
2. **The image.** On the page of the project, find the newest stable release of the line 9 of Valkey and its official image, and pull it by its digest, as the repository pins the others. Read its licence in the image, and what the image declares: its user, its folder of data, its first program. Run it as a container of an environment runs: no capability, a file system that it cannot write, a user of its own, its bounds, and no volume that nobody named. Give it a password through a file of its users that holds a hash, and find a check of its health that needs no secret. Switch off every writing to a disk. Fill it to its bound and see that it refuses a write. Write 1,000 places with `GEOADD`, search with `GEOSEARCH`, read how much memory it then holds, and see that its log has no command and no place.
3. **The client and the package.** On NuGet: the newest stable version of `StackExchange.Redis` and the newest `Microsoft.AspNetCore.SignalR.StackExchangeRedis` for .NET 10, with their licences, and what a restore says of them and of what they bring, also of a known weakness. In a scratch solution, two small servers with one hub and one store: does a message to a group cross with the newest client? If the two do not work together, take the newest version of the client that does, and write why (PLAN-17 §7 item 1). Then try what the client does at its first connection while the store is away, how long a call waits, what a call gets while the connection is lost, whether it comes back by itself, and which events tell it.
4. **The channel.** Read `HubEndpoints.AddHubs`, the hubs, and the folder `realtime` of `packages/core`. When does a client call its connection open, and when has the hub joined its groups? In the scratch servers, hold the join back and send to the group in that time. What does a sending do while the store is away, and what does the delivery of the channel do with a sending that fails? How does a server close its own connections (D-136)?
5. **The phone.** Read in `packages/driver_location` where a point gets its time, where a batch gets its time, and what the sender does with each kind of answer. Work out the moment that counts by hand for the six cases of AC-17-h, with a point that the phone kept for a minute, and write the table into the progress log.
6. **The writer.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: a table like the one of the points, with a million rows. Write groups of 5,000 points of many drivers in one statement that leaves out the known ones and says which were new. Try the two ways that the client of the database has for many rows, and measure both. Let two writers write groups with the same keys in another order, 100 times, and then with the keys in one order: does one ever wait for the other without an end?
7. **The table.** On the same table, add the two columns of PLAN-17 §3.8 and fill the old rows: how long does it take, and what does it lock? Find the newest accepted point of one driver and of 1,000 drivers at once, by the moment that counts, and read the plan that the database makes.
8. **The readers of `compose.dev.yaml`.** Find every file that reads it, and how each finds its image. Read how the tests start their database once for a run, and try the same for a container of the store: a file that is copied into it before its start, and a port of the loopback.
9. **The readiness.** Read `/health`, `/health/ready` and the command `ready` of the server, and how a release, the proxy and the tools ask each of them. Find every tool of the repository that starts a server and waits for it.
10. **The environments.** Read `deploy/compose.yaml` with its anchors, the files of `deploy/environments/`, and in `deploy/host` the fence, the order in which a release starts and stops the containers, the secrets, and what the parts of the rehearsal say of a container and of a secret. Read what the first step of a release refuses, and with which words.
11. **Two modules.** Read the fields of `identity.session.ended.v1`, `trips.trip.completed.v1`, `trips.trip.cancelled.v1` and `trips.trip.returned_to_search.v1`: does each name what PLAN-17 §3.10 needs? Read how a handler with an inbox drops a second delivery, how the round for late payments runs, and how a test runs one round.
12. **A setting.** Read how a setting gets its limits, how two settings keep an order (D-151), and how a trip keeps a value from its request on.
13. **The descriptions and the client.** In a scratch copy of the repository, add a `POST` without a body, an event of the channel without a trip, and a new part of an answer that an app of today must still read. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in the files.
14. Write all of it into the progress log: what each try showed, and which fact of PLAN-17 §2 was wrong. Remove the containers, the database and the scratch folders.

### P-3 The fast store in development and in the tests

1. The image in `compose.dev.yaml`, with the digest of P-2 and what PLAN-17 §3.2 says of it (PLAN-17 §7 items 1, 2 and 17). Teach every reader of that file to find its own image, with its tests.
2. The two packages, pinned where the repository pins its packages.
3. In `Taxi.Persistence`, the one place that opens the connections to the store, with its setting and with the first part of every key (PLAN-17 §3.1). A module gets from it what its `Infrastructure` needs, and nothing of the client reaches its Domain, its Application or its Api.
4. A server without a store, as PLAN-17 §3.2 allows it outside `Production` and `Staging`. A server that names none in one of the two does not start, and says which setting is missing. A command of the server opens no connection.
5. `GET /health/ready` asks the store when the server names one, with the patience that the database has there. `GET /health` asks nothing.
6. ARCH-14, where the architecture tests stand (PLAN-17 §7 item 12). See it fail once with a type of the client in the Application of a module.
7. The store of the tests (PLAN-17 §7 item 11): one container for a run, started when the first test asks, with a password that is made at that start and a first part of the keys for each test class. A test server names no store unless its test asks, and a test that stops or fills a store gets one of its own.
8. `tools/live_trial.py`, and every other tool of P-2 that starts a server: a store of its own, or none.
9. Tests: a key written and read through the one place, under both cultures, with a number that has a fraction. Two test classes that do not see each other's keys. A store of its own with a small bound refuses a write when it is full, and the server treats that like a store that does not answer. A server of `Staging` without a store, with its message. `GET /health/ready` with a store, with a store that stopped, and without one. Run `python tools/deploy.py check`. This is AC-17-d.

### P-4 The fast store in an environment

1. The container in `deploy/compose.yaml`, in the five steps of the guide for a container of an environment (PLAN-17 §7 item 17). It has no port of the host and no volume, with a name or without one, and the check of its health needs no secret.
2. The secret (PLAN-17 §7 item 2): `setup` makes the password once, the server reads it as a file, and the store gets the file of its users with the hash alone. A second `setup` changes nothing.
3. The bounds in the files of `deploy/environments/` (PLAN-17 §7 item 3). Begin with the numbers of PLAN-17 §3.3. In the box of step 7, measure what each container uses at its most, and then let those give that can. If none can give that much, the store gets the least that P-2 saw it need with a quarter to spare. The sums of D-315 do not move by one megabyte.
4. The programs of a host: the name in `SERVICES`, the store before the server in the order of a start, its health in the check of a release, and its part in the way back, in the removal of old releases, in the log and in the state. A way back to a release that has no store leaves no store running.
5. The words of a refusal. A release that names an image which the registry lacks, or that finds no secret of the store, names the command `setup` in its refusal.
6. The tests of the tools, in `deploy/tests` and `tools/tests`: the fence accepts the container as it is. It still refuses it with a port of the host, with a right, with a file system that it can write, and with more memory than the sum allows. A test reads the files of a release: the store has no volume, and no variable and no argument of it holds a secret. Run the stage `deploy`.
7. Run `python tools/deploy.py rehearse shared` once, to see the container stand beside the played neighbour, and read what each part says. Repair what fails. The two rehearsals of AC-17-f come in P-17.
8. This is AC-17-e.

### P-5 The settings, the clock and the verdicts

1. Declare the six settings of PLAN-17 §3.16, as the guide says for a setting, with their limits in `06-settings.md` and with the order of the two settings of PLAN-17 §3.9.
2. In the Domain of the module `Tracking`: the moment that counts of PLAN-17 §3.5, and the five verdicts of PLAN-17 §3.6 in their order (PLAN-17 §7 item 7). It knows no database and no store.
3. Tests of the clock, without a server. A phone whose clock is right, one that is 2 minutes ahead and one that is 2 minutes behind, each with a point that the satellites stamped and one that the clock of the phone stamped, each sent at once and after a minute on the phone. A phone that is 25 seconds behind. A point whose time is later than its arrival. No moment is later than the arrival. `Clock` at 30 seconds and at 31. The difference in the answer at 30 seconds and at 31, in both directions. This is AC-17-h.
4. Tests of the verdicts, without a server. An accuracy of 50 metres, of 51 and none (F-07/AC-3 with 80). A mock location with the switch on and off. A speed at the limit and just above it, with the accuracies of both points. Two points within one second. A point before of 20 seconds ago and one of 21. A jump of 5 km within 10 seconds (C-11/AC-8). A point that fails two checks gets the first verdict of the table. A batch in a mixed order is judged in the order of its measured times. With P-7 this is AC-17-i.

### P-6 The table and the writer

1. The two columns of PLAN-17 §3.8 with their migration and its script (PLAN-17 §7 items 5 and 16): what the points from before get, and the indexes that P-2 found.
2. The writer of PLAN-17 §3.8 (PLAN-17 §7 item 6): the group, the order of its keys, which points were new, the two bounds, and the last group of a server that stops.
3. A server can be told to write without the wait, and the servers of the tests are.
4. Tests with a moved clock, in servers that keep the wait: three requests of three drivers within one second are one write, and each answer comes after it. A request is not answered before the clock moved. A group of 5,000 points is written at once. A write that fails answers every waiting request with `common.temporarily_unavailable` and stores no point of the group, and the next group is written. A queue that is full answers at once. A server that stops writes what waits. Two servers that write the same points store each once. This is AC-17-k.

### P-7 The way of a batch, and its answer

1. `ILocationIngest`, where you decide (PLAN-17 §7 item 8), with the path of the driver app as its only caller. The order is the one of PLAN-17 §3.4. The fifth and the sixth step come with P-8 and P-11.
2. The answer of PLAN-17 §3.7, with `refusedPoints` and the difference of the clock. No batch is refused for what its points are.
3. The report of the team about the points of a driver names how many points have each verdict.
4. Tests of the path, under both cultures: a batch with a point of each verdict, with its numbers in the answer and its rows in the table. The same batch again: every point is known, and no verdict changed. A point that the table knew keeps its first verdict when the settings changed in between. A batch of 500 points, of 501, and of 257 KiB. A rider, and nobody. Then run `python tools/live_trial.py sending`. This is AC-17-j, and it ends AC-17-i.

### P-8 The newest place, the presence and the questions

1. The keys of the module `Tracking` in the store (PLAN-17 §7 item 4): the newest accepted point of a driver, written only when its moment is later, and gone 12 hours after it.
2. The presence, decided at the moment of a question by the clock of the server.
3. The way through the table for a driver whom the store does not know, by the same rules.
4. `IDriverPlaces.FindNewestAsync` as PLAN-17 §3.9 says, with a decision that names the two points in which D-351 changes.
5. The four questions of PLAN-17 §3.9 in `Taxi.Shared/Tracking`, in the shape that you choose (PLAN-17 §7 item 8). The first one is `IDriverLocator`.
6. Tests with a moved clock: a point, then an older one, then a newer one. A presence at 60 seconds and at 61, and back with the next point. A setting of 30 seconds, and a change that would break the order of the two settings. A point that is not accepted keeps no presence. A driver whom the store forgot gets the same answer from the table. `Arrive` with a place of 59 seconds and of 61, with a mock location while the switch is on and while it is off, with the store and without it. This is AC-17-m.
7. Tests of the four questions: drivers at 990 and at 1,010 metres of a point with a radius of 1,000, the nearest first, at most so many, and no driver without a presence. Every driver with a place of the last ten minutes, with and without a presence. A list of drivers with one who has no point. The place of one driver from yesterday. Without the store the first two say that they cannot know, and the other two answer. This is AC-17-n.

### P-9 Online and offline

1. In the module `Dispatch`: its database context, the wish with its rows (PLAN-17 §7 item 9), the first migration of the module and its script (PLAN-17 §7 item 16).
2. The three paths of PLAN-17 §3.10, as the guide says for an endpoint and for a path of drivers.
3. An offline in a trip, with the handlers of the events that end it for a driver, each with an inbox.
4. The end of a session, with the session that set the wish.
5. `DriverStateChanged`, registered as the guide says for an event of the realtime channel, and sent with each change of the wish.
6. Tests: online, online again, offline, and the state after each, with a row for each change and none for a second call. A rider, a staff member and nobody. A driver in a trip who goes offline, for each of the three ends of the trip (F-06/AC-8), and one who goes online again before the end. A sign-out, a second device and a block of staff, each with a driver who holds a trip and one who does not. The end of an older session after a new one set the wish. An event that is delivered twice. `DriverStateChanged` reaches the connections of that driver and no other. This is AC-17-o.

### P-10 Who is available, and who went silent

1. The function of PLAN-17 §3.11, which asks the module `Trips` and the module `Tracking` at the moment of the question.
2. The round, as the guide says for work that runs by itself (PLAN-17 §7 item 10). A test server does not start it.
3. `dispatch.driver.presence_ended.v1`, as the guide says for an event, and `DriverStateChanged` with the note and with its end.
4. Tests with a moved clock: a driver is available in exactly one of the eight cases of the wish, the presence and a trip. A driver who went online and never sent a point: no event. A driver who was present and is silent for 61 seconds (F-06/AC-6 at the event): one event after one round, and none after ten more. The presence comes back, and a second silence is raised again. Two rounds at the same moment raise one event. An offline driver is never raised. A store that started a moment ago, with drivers who send and one who went silent before: only that one is raised. This is AC-17-p.

### P-11 The rider follows the driver

1. The question of PLAN-17 §3.12 in `Taxi.Shared/Trips`, answered by the module `Trips` at the moment of the question.
2. `DriverLocationUpdated`, registered and sent at once, with the fields that you choose (PLAN-17 §7 item 9). Its `sequence` grows with the moment of its place.
3. The newest place of the driver in the answer of a trip, for the rider and in the three states alone.
4. Tests with a rider, a second rider and two drivers connected: a point of the driver of the trip reaches its rider and nobody else, in each of the three states. A point that is not accepted, and one that is older than the newest place, send nothing. A batch with ten accepted points sends one message. After `End`, after a `Cancel` and after a `GiveBack` no message goes out (F-07/AC-5). The answer of the trip holds the place and its moment for the rider in the three states, also after 31 seconds without a point (F-07/AC-4 at the answer), and no place in another state or for the driver. Another rider gets `common.not_found` (F-07/AC-6). This is AC-17-q.

### P-12 A driver who is silent in a trip

1. `cfg.trip.attention_no_signal_min` as the fourth value that a trip keeps, with its migration and the default for the trips from before (PLAN-17 §7 item 16).
2. The round of PLAN-17 §3.13, beside the one for late payments (PLAN-17 §7 item 10). A test server does not start it.
3. The reason `SignalLost`, with the lifecycle file.
4. Tests with a moved clock: a trip in each of the three states whose driver is silent for 4 minutes and for 6. One event for one silence, also after ten rounds and with two rounds at the same moment. A point comes, and a second silence is raised again. Minutes that staff changed after the request. A trip in `AwaitingPayment`. A driver who took the trip 2 minutes ago and whose last point is 10 minutes old. No state changed. This is AC-17-r.

### P-13 The channel over the fast store

1. The package in `HubEndpoints.AddHubs`, with the setting of an environment and the prefix (PLAN-17 §7 item 13). A server without a store keeps its channel inside.
2. The first event of a connection, `ChannelOpened` or the name that you keep: each hub sends it to the connection that opened, after the groups. In `packages/core`, a connection is open when the client has that event, with the tests of the package.
3. A server whose store does not answer closes its connections and takes no new one, as PLAN-17 §3.14 says.
4. Tests with two servers and one store: a message that one server delivers reaches a connection of the other, on each of the three hubs, for a stored message and for one that is sent at once. A connection whose join is held back gets no first event before the join, and a change in that time is in the state that its client then reads. A session that ends on one server closes its connection on the other within the time of D-136. The store stops: both servers close their connections, and a new one is refused. The store starts: a new connection opens, and no server was started anew.
5. Run `python tools/live_trial.py apps`. This is AC-17-s.

### P-14 When the fast store is away

1. What a server does without an answer of the store (PLAN-17 §7 item 14): a wait of 2 seconds at most, one warning when it goes and one line when it is back.
2. Tests with a store that the test stops and starts, row by row of the table in PLAN-17 §3.15: a batch is judged, written and answered. `Arrive`, the state of a driver and the answer of a trip come from the table. The first two questions say that they cannot know. Both rounds work. `GET /health/ready` is 503 and `GET /health` is 200. The log has one warning and one line, also after 100 requests in between.
3. After the start of the store: 50 drivers send their next point, and each is in every question again. No trip changed its state, and no presence was raised as lost for a driver who kept sending (N-20 in small).
4. This is AC-17-t.

### P-15 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has three new operations, the two new parts in the answer of a batch and the place in the answer of a trip, and no other change. The description of the channel has three new events. The client has their methods, and nothing that a screen needs is written by hand. If a tool cannot write one of them, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-17-v.

### P-16 Many drivers, logs, and what must not have changed

1. A test with 300 drivers in one server that keeps the wait of the writer. Each sends a batch of one point at the same moment, for ten rounds of a moved clock, and one driver in ten sends its batch twice. Every point is stored once, the answers add up, and the writes are far fewer than the requests. Write the numbers into the progress log. This is AC-17-l.
2. A test sends points with coordinates that it can find again, lets a rider follow a driver, runs both rounds and stops the store. Then it reads the log of the server, the bodies of the outbox, the audit entries and the answers of the errors, and the log of the store: none of the coordinates is there. This is AC-17-u.
3. Look at `git diff --stat` against `main`: no page, no screen of an app, neither the list of the permissions nor the roles, and in the modules `Trips` and `Messaging` only what rule 1 names. Run `python tools/db.py check`: new migrations stand in three modules alone, and they add. With P-3 this is AC-17-w.

### P-17 The rehearsals, and a host that stands

1. In a new copy of the repository, outside this folder, at the commit of this branch: `python tools/deploy.py rehearse`. Both rehearsals pass from nothing, and the played neighbour is as before and was never interrupted. Write the time of each into the progress log. This is AC-17-f.
2. **A host that stands.** In a scratch copy of the repository at `4e1483a`: build its images, start the box of the shared kind, set it up and release that commit, as the guide of that commit says. Put a driver into its database with the command of the team.
3. Give the tools of this branch the description and the key of that box: both are files that the box made, and they end with it. Bring and release this branch without a `setup`. The release must be refused in its first step. The release of before still answers, and its containers were not started anew.
4. Then `setup`, bring and release. It passes: the store stands, the server is ready, the driver is there, and the played neighbour was never interrupted. Write the words of the refusal and the three commands into the progress log, for the final report.
5. Stop the box, and remove the scratch copies. This is AC-17-g.

### P-18 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in sections 1, 2 and 6, the store of a developer. In section 3 the new files. In section 5 ARCH-14. In section 7: how a module uses the fast store, the way of a point, a question about the place or the presence of a driver, whether a driver is available, and the first event of a connection. In section 8 the messages of the new checks. In section 11: the new container, what a host that stands needs before its next release, and what a release says without it. The licence of each of the three new things, where the guide keeps licences.
2. **`docs/spec/`:** the words of PLAN-17 §3.18 in `01-glossary.md`. In `02-conventions.md`: section 1 with the three paths and with the readiness, section 2 with the three events and with what a connection waits for, section 3 with the new event and the new reason, section 13 with the places of a driver, and section 18 with the store of an environment. In `05-trip-lifecycle.md` the silence of a driver. In `06-settings.md` the limits of the six settings. In F-06, F-07, F-14 and C-11: the paths, the rules as they are built, and what the later plans of each complete. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-17 §7, with the limits that moved (PLAN-17 §7 item 15), and these points of PLAN-17 §3: the program of the fast store and why not the one that BUILD-PLAN names, the moment that counts and where it leaves the default of `Q-89`, a batch that is never refused for its points, the answer after the write, the presence by the clock of the server, the table behind the store, the two changes of D-351, the wish in the module `Dispatch`, the first event of a connection, and a channel that closes.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - which clock stamps a point on the phones of the drivers, and whether the driver app shall tell the age of a point by a clock that never jumps: `Team`, before PLAN-27. The default: the rule of PLAN-17 §3.5;
   - with which vehicle a driver works before PLAN-33 joins them: `Team`, before PLAN-18. The default: PLAN-18 asks through an interface, and a command of the team sets the vehicle until PLAN-33;
   - whether the program of the fast store stays the one of this plan: `Team`, before PLAN-42. The default: yes;
   - whether a presence of 60 seconds is long enough for a vehicle that stands and sends every 30: `Team`, before PLAN-44. The default: the settings as they are, and the field trial counts the lost presences;
   - whether the system sets a driver offline who is online and absent for a long time: `Team`, before PLAN-36. The default: no, and a report counts the present time alone;
   - whether a point that is not accepted is kept as long as an accepted one: `Team`, before PLAN-40. The default: yes.

   Leave `Q-18`, `Q-59`, `Q-62`, `Q-85`, `Q-89` and `Q-128` open with their defaults, and write at each what PLAN-17 built on it or beside it. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-17-y.

### P-19 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This is AC-17-x.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, and what a host that stands needs.
5. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
6. If a job took more than 12 minutes, say so in the final report.

### P-20 Final report and merge

1. Write `reports/plan17-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test;
   - what exists: the fast store, the way of a point, the presence, the wish, the two rounds, the channel, and the tests by kind;
   - the table AC-17-a … AC-17-z with Pass or Fail, and its evidence;
   - the criteria of F-06.2, F-07.1 and C-11.3, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-17 §7, each in one line, with their numbers in the register;
   - where you left PLAN-17 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-17 §2 was wrong;
   - the fast store: its program, its release and its licence, the versions of the two packages, what it got of the memory and of the processor, and which container gave;
   - **the host of the owner:** that this plan did not touch it, the commands that he runs there in their order, what he sees when a release comes before `setup`, and what a shared host asks before a `setup`;
   - the ports: the number before the plan and at its end;
   - the new questions, each with its owner and its plan, and the four open ones on whose defaults this plan stands;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-18, `IDriverLocator` with its answer, the function that says who is available, the keys of the store and the place for its locks, what a search gets in the first seconds after a start of the store, and the question about the vehicle of a driver; for PLAN-19, the two events and what each holds; for PLAN-21, the two times of a point, the verdicts, the order of the points of a driver, and that the table is not split yet; for PLAN-25 and PLAN-29, `DriverLocationUpdated` with its fields and the place in the answer of a trip; for PLAN-27, the three operations with their answers, `DriverStateChanged`, the difference of the clock in the answer of a batch, and the first event of a connection; for PLAN-31, the second question and the wish of a driver; for PLAN-33, the rows of the wish and what a driver is not asked yet; for PLAN-41, the verdicts and where a limit of the batches would stand; for PLAN-42, what the store needs of a host and what its absence does; for PLAN-43, what a batch asks of the database and of the store;
   - readiness for PLAN-18 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the boxes and the scratch folders.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-17-z.

## 6. Done means

- AC-17-a … AC-17-z of PLAN-17 §5 all pass, each with its evidence in the final report. AC-17-g, AC-17-s and AC-17-x may fail only as section 4 says, and then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, both rehearsals pass, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or holds a secret, and no command went to a host.
- No page and no screen changed, no permission and no role. The description of the interface has three new operations, and the one of the channel three new events.
- Every point that has its form is stored once with its verdict, and no answer comes before its write.
- No place of a driver stands in a log, in an event or in an audit entry, and nothing but the server reaches the fast store.
- The sums of D-315 did not move, and the fence refuses what it refused before.
- No dispatch, no offer, no notification, no live map and no measured distance was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل تشغيل setup ثم إصدار على خادم الاختبار ليصله المخزن السريع، أو «لا شيء الآن»>

- ما أُنجز: <الحكم على النقاط، والحضور، ومتصل وغير متصل، وموقع السائق لزبون الرحلة، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، وزمن كل بروفة>
- ما لا يعمل بعد خارج الاختبارات: <لا إسناد قبل PLAN-18، ولا إشعار قبل PLAN-19، ولا خريطة حية قبل PLAN-31، ولا شاشات>
- المخزن السريع: <البرنامج وإصداره وترخيصه، وما أخذه من الذاكرة والمعالج وممّن>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-06 و F-07 و C-11: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-18 و Q-59 و Q-85 و Q-89، وأين تُرك افتراض Q-89>
- خادم الاختبار: <لم يُمسّ، والأوامر التي تشغّلها أنت بترتيبها، وما ستراه إن أصدرت قبل setup>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-18 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan17-final-report.md
```
