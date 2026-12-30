# PLAN-21 agent prompt — The actual distance and the archive of the tracks

You are the implementation agent for **PLAN-21** of the taxi system. Execute this prompt completely in this session.

This plan lets a final fare count the way that was really driven: the points of the ride are cleaned and matched to the roads, a driver may end a ride without a connection, and staff hear of a fare that differs much from its estimate. It also splits the table of the points by month and compacts old months into tracks. It builds no screen of an app and no page of the panel. After the merge you bring the test environment of the owner to this state and drive one trip there.

## 1. Situation

- `main` equals `origin/main` at `dff791e`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has seven plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, the notifications, and the trip code with the invoice and the rating. Gate G0 is open by the decision D-259 of the owner.
- **A final fare counts the planned metres today,** whatever the vehicle drove. And the table of the points grows without an end: nothing splits it, and nothing compacts it.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. Since 2026-12-30 it runs `dff791e260cc`. **You bring it to the merge of this plan in P-19, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- One question of the company comes before this plan and is open: `Q-42`, whether the rider always pays the final fare. `Q-59` of the team, with the confidence of 50 percent, is open too. This plan builds on their defaults. Do not wait for an answer.
- Later plans stand on this one: the screens of the rider (PLAN-25 and PLAN-26), the end of a ride in the driver app (PLAN-29), the trip page (PLAN-32), the jobs of the retention (PLAN-40), production (PLAN-42) and the field trial (PLAN-44). You build none of them.
- This plan adds no operation for the apps. It gives `EndTrip` a body, the method of a distance two values, the alerts two reasons, staff one act, and the database a table of tracks and a record of runs. It makes the table of the points anew.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-20 one run of the stage `server`, with its two cultures, left at least 15,393 of them free.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it, except the folders that P-0 names.
- Each run of the pipeline on a request uses about 37 minutes of the owner's account. Its longest job took 14:13 in PLAN-20, and the pipeline stops a job `server` after 20 minutes. Do not raise that limit. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-21-actual-distance-track-archive.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 7 a table and its migration, a table that the database keeps from a change, an event and its handler, an event of the realtime channel, a setting, a fare from another module, a step of a trip in the module `Trips` and from another module, an invoice with the trip that never changes, what another module hears and asks of a trip, the way of a point, where a driver is, work that runs by itself, a permission, an audit entry, a route or travel times from another module, a call to another service, the sending of the location, and an endpoint. Sections 8 and 9. In section 10 what a server of the maps needs. Section 11, whole.
3. `reports/plan20-final-report.md`, `reports/plan17-final-report.md` and `reports/plan16-final-report.md`, whole. In `reports/plan11-final-report.md` and `reports/plan15-final-report.md` what each tells PLAN-21. For P-19: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «نموذج البيانات», «دورة حياة الرحلة», «الإسناد والتتبع اللحظي», «الخرائط المفتوحة المصدر», and the part about the requirements of the license. In `docs/plans/ROADMAP.md`: the rows that PLAN-21 §2 names.
5. `docs/spec/capabilities/C-15-final-fare.md` and `docs/spec/capabilities/C-10-retention-privacy.md`, whole. `docs/spec/features/F-07-live-tracking.md` and `docs/spec/05-trip-lifecycle.md`, whole. In F-04, F-08, F-09 and F-10, and in the capability C-08, every line about a final fare, a distance, the end of a ride or a route.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 5, 13, 17 and 18. `04-roles-permissions.md`: the permissions of the modules `Trips` and `Tracking`. `06-settings.md` with its rules and its limits. `07-notifications.md` with its rules and the row for staff. In `09-non-functional.md` N-02, N-04, N-25 and N-30. In `10-compliance.md` R-04 and R-05.
7. In `docs/spec/11-open-questions.md`: `Q-33`, `Q-38`, `Q-42`, `Q-59`, `Q-134` and `Q-139`.
8. In `docs/DECISIONS.md`: D-150, D-195, D-197, D-259, D-296, D-329, D-354, D-369 to D-411, D-480, D-482, D-483, and D-484 to D-510.
9. The code. `src/Taxi.Modules.Tracking` and `src/Taxi.Modules.Trips`, whole. In `src/Taxi.Modules.Catalog`: the map services with their limit of time and their pause, the route service, and the fares. In `src/Taxi.Modules.Messaging`: the alerts for staff with their words, and the handlers of the events of a trip. In `src/Taxi.Modules.Payments`: what it does with a completed trip. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the commands, the errors, and how a body is read.
10. The tests in `tests/Taxi.IntegrationTests/Tracking`, `Trips`, `Catalog`, `Messaging`, `Staff`, `Settings`, `Database` and `Support`, with the servers that they start and the played map services, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`.
11. `maps/compose.yaml` and `deploy/compose.yaml` at the route service. `tools/maps.py` in `start`, `stop` and `ask`. `tools/live_trial.py`, `packages/core/tool` and `packages/core/lib/src/testing`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`. For P-15 and P-19: `tools/deploy_rehearsal.py`, `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-21, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-21 §6 lists what waits for later plans. You work in the modules `Tracking`, `Trips` and `Catalog`. In the module `Messaging`, in the compose files at the route service and in the tools you add what PLAN-21 §3 and PLAN-21 §4 name, and nothing else. Of the apps, only the client that is written from the descriptions, the helpers of the trials and the trial `trip` change. No screen, no page, no permission and no role is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and its parts are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-21)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No vehicle drove a ride of this plan. Every trace of a test and of a trial is made up, and lies on its road better than the places of a phone ever do. So the limit of the confidence, the cleaning and the gap are defaults that the field trial corrects, and no file says more. No compaction ran in an environment. A size for a year is a calculation from invented points. What the trial shows holds for one trip at one server, and what P-19 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-21 §3.20 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **A place is a person's.** No place, no line and no trace stands in a log, in the text of an error, in an event, in a message of the channel, in an audit entry, in a kept answer or in the record of the runs. The one place in a message stays the one of `DriverLocationUpdated`. Nothing of a question to the route service is in a log or in an exception. A track holds places, and only the module `Tracking` reads one. A type with a place is a class and no record. The data of a test are invented.
8. **No end waits for somebody outside.** The route service has its time, and after it the cleaned points count. What the service lacks never makes an end fail. A handler that meets something new must not fail, because it would hold back every later event of its trip: so the module `Messaging` knows a new reason before the first event has it.
9. **One module, one transaction.** No transaction spans two modules, and none stays open while another module or a service is asked. The order of the locks of a trip stays as PLAN-20 left it. What two servers may do at one moment is decided by the database, and a test lets them meet.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no page with a route, no page of the retention, no job that removes a track, no alert about a compaction, no screen, and no line of the driven way for an app. A partition is removed only after its comparison. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock and with traces of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. A test builds its trace from places that it chooses, with a noise from a fixed seed, so no result hangs on chance. A server of the tests starts no round by itself, and a test runs it. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, and a number has the same digits in both. A place, a moment and a distance travel in one form whatever the culture is, also in a question to the route service.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. The Domain of a module knows no database and no web. A module knows another one only through `Taxi.Shared`. Only `Catalog` asks a map service, only `Tracking` reads and writes the points and the tracks, and `Trip.Take` stays the only place that sets the state of a trip.
14. **Tools of others.** This plan needs no new package, no new library and no new image. The route service and the database are the pinned ones. Of the route service only its options may change, in both compose files alike. Do not trust a fact of PLAN-21 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-19 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-19 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database for P-2, the containers of the stage, the map services and the box of a rehearsal, and to remove the folders of P-0. A port that you open listens on the loopback of the computer alone. Put every copy and every scratch file of this plan into one folder outside the repository, `C:\taxi-plan21`, and remove it at the end. At the end nothing that you started still runs, and the report says what the plan left on the disk.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. In P-19 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-21-actual-distance-track-archive`, created from the newest `origin/main`. Commit after every step with the message `plan-21: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-21 §3 and §7, and record the decision. Do not ask him for a phone, for a vehicle or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- P-2 or P-13 finds no live build of the maps on this computer, or the map services do not start for a cause that this plan did not make. Write exactly what failed, and go on with the plan: the tries of P-2 that need the real service fall away, the recorded answers come from the guide of the tool, and you say so in the first line of your final reply. AC-21-t then fails, and the trial at the test environment is the first one.
- P-17 counts fewer free ports than AC-21-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-19 meets a stop of PLAN-21 §3.18, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-21-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan21-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the route service, the database and the code really do, in the progress log |
| P-3 | The ground: reasons, settings, columns | what every later step takes |
| P-4 | The points, by month | the split table, and the round that keeps the months ahead |
| P-5 | The route service matches a trace | one question of `IRoutes`, also for a long trace |
| P-6 | The cleaning and the measured distance | the trace, the cleaned points, the gaps, the method |
| P-7 | The end of a ride | the press, the measured metres in the final fare, what the trip keeps |
| P-8 | The two alerts | a large difference, and a ride without a point |
| P-9 | The tracks and the compaction | the table, the guard, the round with its four steps, the record |
| P-10 | The trace for staff | one act, the same trace before and after a compaction |
| P-11 | At one moment, restarts and two servers | nothing lost, nothing twice, no write held up |
| P-12 | The descriptions and the client | the files that are written anew |
| P-13 | The trial of a driven trip | a ride that is driven at the real route service |
| P-14 | Logs, the version of before, and what must not have changed | the test of AC-21-u, the version of before, the comparisons |
| P-15 | The tools, the stage `deploy` and the rehearsal | the route service with its options, a release in a box |
| P-16 | Guide, specification, decisions, questions | the documents of PLAN-21 §4 |
| P-17 | Pipeline, request and green checks | every job green, and the ports |
| P-18 | Final report and merge | `reports/plan21-final-report.md`, the merge |
| P-19 | The test environment of the owner | the merge runs there with one driven trip, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan21-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-21` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-21`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-21 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-42` or `Q-59`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `dff791e` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything. When one test alone fails and passes at a second run of its stage, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. PLAN-19 and PLAN-20 left the folders `C:\taxi-plan19` and `C:\taxi-plan20` on this computer: scratch scripts, logs and drafts, which their reports call useless. A safety check of your program did not let an agent remove them before. Look that each holds nothing else and that nobody changed it since its plan, and try once to remove it. When you may not, leave it, and say so in one line of your final reply, without a command for the owner. Touch no other folder.
9. Create `reports/plan21-progress.md` with the start time, what you found for AC-21-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-21-actual-distance-track-archive`.
2. Commit `docs/plans/PLAN-21-actual-distance-track-archive.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-21 plan and prompt`. Record its hash for AC-21-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder outside the repository (AC-21-b). Every container, file and database of this step ends with the step.

1. **The ports and the times.** Read in the guide how the ports of the tests are counted. Run the stage `server`, and count the free ports and the seconds at its end. In a server of the tests, end 100 rides one after the other: the median of an end. These are the numbers before the plan.
2. **The route service.** Run `python tools/maps.py start` with the live build of this computer. Ask the pinned image for its options: what are the limits for the places of one match and for its radius called, and what are their defaults? Then ask `match` on the loopback, with a trace along a route of the live map and a point every 5 seconds: what does the answer have, with 50, 100, 101, 360 and 2,000 places, how long does each take, how long may an address be, and what comes above the limit? Try the same with a higher limit, in a scratch copy of the compose file.
3. **What the service does with a hard trace.** One place. Places that all stand on one spot. Two places of one second. A pause of 5 minutes, with and without `gaps=ignore`. One false point that is 30 km away. With and without `tidy`. With the accuracy of each place as its radius, and without a radius. Write the code and the body of each answer down, without a place.
4. **The confidence.** Twenty traces from routes of the live map, with a noise of 0, 10 and 30 metres from a fixed seed, one with a pause in a street, and one beside a parallel road: the confidence and the matched metres of each, beside the length of its line and the distance of its cleaned points. What would the limit of 50 do with them? This tells what the service does. It is no proof for the places of a phone, and the report says so.
5. **The cleaning,** as a scratch function: the three numbers of PLAN-21 §3.3, and the false point as the first, a middle and the last one. Try two ways to find a point that no vehicle reaches, and write down where each one fails.
6. **A long trace.** One question with a higher limit against parts that are asked side by side: the times, and what the border of two parts changes in the metres. Choose (PLAN-21 §7 item 5).
7. **The time of an end.** With a played service that hangs, that is away, and that answers after 2 seconds: how do several parts keep the 3 seconds together, and how many failures does the pause of the service count for one end in parts?
8. **The split table.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: the table of today with a million points of 300 drivers, and the same split by month with `location_pings_elsewhere`. The statement of the writer with a group of 5,000, the newest point of 100 drivers, the drivers near a point, and the arrivals of a report: the plans and the times, with 3 and with 14 months. Then what the database says to each of these: a unique key without the measured time, a point of the year 2000 and one of 2099, a new month while `location_pings_elsewhere` holds a point of it, and a partition that leaves the table while a writer writes every 100 ms, with and without `CONCURRENTLY`, and with a limit of time for the lock.
9. **The migration.** A database at `dff791e` with 100,000 points: the time of the migration, that every point is there, and the way back. Then the version at `dff791e`, from a scratch copy, writes and reads points on the new table.
10. **A track.** Two or three forms for the points of an hour. For a made-up day of 50 drivers who drive routes of the live map and stand in between: the bytes for a point in each form, and the time to write the day, to compare it, and to read a ride of 30 minutes. What does that mean for a year with 300 drivers, beside the 11 GB of N-25?
11. **The compaction.** With a writer that goes on: a stop after each of the four steps and a second run, two runs at one moment, and a planted difference. How long does a write wait at the worst?
12. **The guard of the tracks.** A trigger that refuses the deletion of a track that is younger than 365 days: what do the tests do with their tables, and what does the way back of the migration do?
13. **The press,** as a scratch function, with the cases of AC-21-d.
14. **The version of before and a new method.** At `dff791e`, with a trip whose row names the method `Matched`: what do `GET /trips/{id}`, the history and the confirmation of the cash answer? Then decide where the method stands (PLAN-21 §7 item 1).
15. **The tests of earlier plans.** In a scratch copy, with an end that alerts for every ride without a point, run the tests of the server once under one culture: which tests fail, and of which kinds? Decide whether the helper that ends a ride sends a trace, or whether a test expects the alert, so that each test still proves what it proved.
16. **The descriptions and the client.** In a scratch copy of the repository: a body that may be missing, two new values of an enumeration that the client has, and two new reasons. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes. What does the client send without a body, and what does it do with a value that it does not know?
17. **The trial.** Can the driver of the trial `trip` send a place every second along the planned line for two minutes, so that every point is accepted and more than 100 stay after the cleaning? Does the real service match them?
18. Write all of it into the progress log: what each try showed, and which fact of PLAN-21 §2 was wrong. Stop the map services unless they ran before you came, and remove the containers, the database and the scratch files.

### P-3 The ground: reasons, settings, columns

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. **Then the module `Messaging`, before anything tells an alert:** the reasons `FareDifference` and `NoUsablePoints` in both enumerations, with their words in both languages (PLAN-21 §7 item 9), so that no handler ever meets a reason that it does not know.
3. The three settings of PLAN-21 §3.10 with their limits, each in the module that reads it (PLAN-21 §7 item 9), as the guide says for a setting.
4. The columns of the trip (PLAN-21 §7 item 1): what the measurement saw, and what the trip notes of the arrival of an end. **Every new column of an old table has a default in the database or may be empty, and the column that the version of before reads for the method never gets a value that it does not know** (PLAN-21 §3.15).
5. Run `python tools/db.py script` and read what it writes: this migration adds.
6. Tests: each limit at its edge, and a change that counts from the next end or the next look on. The alert of each new reason reaches the staff who may hear it, in both languages, and the later events of the same trip are handled. This is AC-21-c, and it begins AC-21-l.

### P-4 The points, by month

1. The migration (PLAN-21 §7 item 10): an empty one whose SQL you write by hand, as the guide shows it for a table that the database keeps from a change, with the way back in `Down`. The table is split by the month of the measured time, with the same columns, the same key and the same index, the partitions of PLAN-21 §3.11, `location_pings_elsewhere`, and every point of before in its place. The model of the module does not change.
2. The round that keeps the months ahead, as the guide says for work that runs by itself. It makes the partition of a month that lacks one, also when `location_pings_elsewhere` holds points of that month, which move into it. It never waits long for a lock, and a failure leaves every write as it was.
3. The statements of `LocationStore` stay as they are, unless P-2 showed that one needs help on the split table.
4. Tests: a database with points of before, in the way of `PointsFromBeforeTests`, and every point after the migration. The same batch twice, and two batches with the same points at one moment, a hundred times. A point with a clock in the year 2000 and one in 2099: stored, judged and counted as before. The newest point, the drivers near a point and the arrivals answer as before, also for a point in `location_pings_elsewhere`. The round with a moved clock: the month after next gets its partition, a second run changes nothing, and points move out of `location_pings_elsewhere`. A test that moves its clock far away still stores its points, in `location_pings_elsewhere`. The times of P-2 stand in the progress log. This is AC-21-n.

### P-5 The route service matches a trace

1. The question in `IRoutes` and its answer (PLAN-21 §7 items 4 and 8), and its place in the route service of the module `Catalog`: the places with their moments and their accuracies go out, and the metres, the confidence and what the service left out come back. No road and not available are answers, as for a route. Nothing of a question is in a log or in an exception.
2. A long trace (PLAN-21 §7 item 5): the parts with their shared border, asked side by side. When the limit of the service moves, it moves in `maps/compose.yaml` and in `deploy/compose.yaml` alike, with a comment that says why. Look whether a test of the tools compares the options of the two files, and write one for this option when none does.
3. The played map services of the tests learn to play a match. They live in the tests alone.
4. Tests, with the answers that P-2 recorded, their places replaced by invented ones: one piece, two pieces, a place that was left out, each code of a failure, another status, a body that nobody can read, and a service that hangs. A trace of 2,000 places in parts, whose metres add up. Under both cultures a place and a moment go out in one form. Planted places are in no line of the log. The pause after five failures. This begins AC-21-g and AC-21-i.

### P-6 The cleaning and the measured distance

1. The cleaning of PLAN-21 §3.3 in the `Domain` of the module `Tracking`, without a database and without a clock (PLAN-21 §7 item 3), with the distance of the cleaned points.
2. The trace of a driver between two moments, read from the raw points with their index: accepted points alone, after the first moment and up to the second one, in the order of the measured times.
3. The question for the measured distance in `Taxi.Shared/Tracking` (PLAN-21 §7 item 8). It reads the trace, cleans it, asks `IRoutes` inside the time of PLAN-21 §3.7 (PLAN-21 §7 item 7), bridges the gaps (PLAN-21 §7 item 6), and says which distance counts by the table of PLAN-21 §3.6, with `cfg.fare.match_confidence_min_pct`. Its answer has numbers and no place.
4. Tests without a server for the cleaning: the three numbers of PLAN-21 §3.3, the false point as the first, a middle and the last one, and after a pause of two minutes. This is AC-21-f.
5. Tests at a server with played map services: a mock point, a refused one, a point of another driver, and one at each edge of the two moments. A confidence of 40, 49 and 50, and a changed limit. A service that is stopped, one that hangs, one that says nonsense, and the pause. A pause of 5 minutes with a route and without the service, a vehicle that stands for 5 minutes, a dropped place, two pieces, and six gaps of which five get a route. No point at all, and points on one spot. This begins AC-21-e, AC-21-h and AC-21-k, and it is AC-21-j. With P-5 and P-7 it is AC-21-i.

### P-7 The end of a ride

1. The body of `EndTrip` (PLAN-21 §7 item 2), and the moment of the press as a function of the `Domain` of the module `Trips`: the age of the press, the arrival, and the start of the ride. The trip keeps the end of the ride and the arrival, the trip event keeps the arrival, and the minutes of a late payment count from the arrival.
2. `TripRide.EndAsync` asks the state first, then for the measured distance, then `IFares` with the metres that count and the seconds of the ride, and takes the step at last. An end by staff goes the same way without a press. No transaction is open while another module is asked.
3. The methods `Matched` and `CleanedPoints` beside `Planned`, and what the trip keeps of its measurement (PLAN-21 §3.8), in the way that P-3 prepared for the version of before.
4. The tests of earlier plans end their rides as P-2 decided. None of them expects less than before, and the progress log names each one that changed.
5. Tests, with a moved clock: the amounts of C-15/AC-1, C-15/AC-2 and C-15/AC-5 through the path. A new rule version during the ride (C-15/AC-4). An end that arrives 4 minutes after its press, with a clock that is right, 10 minutes behind and 10 minutes ahead (C-15/AC-8). An end without a body, half a body, a press before the start, a press after its sending, and an end by staff. A late payment after an old press. A second end, and an end after the completion (C-15/AC-7). The parts of the fare and the invoice for each of the three methods. A point that arrives after the end. This is AC-21-d and AC-21-m, it ends AC-21-e, AC-21-g and AC-21-h, and with a running server it ends AC-21-i: the median of an end with 360 points.

### P-8 The two alerts

1. The rule of the difference in the `Domain`, without a division, and both alerts in the transaction of the end, through `TripNews` (PLAN-21 §3.9).
2. Tests: an estimate of 380 with a final fare of 500. An estimate of 300 with 390, 400, 210 and 200. A changed percent. A ride without a point: the planned metres and one alert, in both languages, for the staff who may hear it. A ride with both reasons. A ride on one spot: no alert for its points. The rider and the driver get nothing new. The later events of each trip are handled. This ends AC-21-k and AC-21-l.

### P-9 The tracks and the compaction

1. The form of a track in the `Domain` of the module `Tracking` (PLAN-21 §7 item 11): the points of an hour into one row and back, without a database. Tests without a server: every verdict, a mock, a place at each edge of the earth, two points of one millisecond, one point, and an hour of 3,600.
2. The table `tracking.location_tracks`, and its guard by a migration of your own (PLAN-21 §7 item 16), as the guide says for a table that the database keeps from a change.
3. The record of the runs (PLAN-21 §7 item 14).
4. The round of PLAN-21 §3.13, as the guide says for work that runs by itself (PLAN-21 §7 item 12): what is due, the four steps, the lock between two servers, the hours in which it may begin, and the due points of `location_pings_elsewhere` (PLAN-21 §7 item 13). Its log says a month, a step, numbers and a result, and never a driver or a place.
5. Tests, with a moved clock: a month of some drivers with every kind of point. After the run every point is in the tracks with what PLAN-21 §3.12 keeps, in its order, and the partition is gone. A month that is not due stays, also one day before its time, and with a changed setting. The due points of `location_pings_elsewhere`. A planted difference: the partition stays, the record says `Differs`, the log has one error without data, the next run leaves it, and the month after it is compacted. The record of each run. Outside its hours no compaction begins. The bytes for a point of a made-up hour stay below the limit. The forbidden SQL on the tracks, as the application is and after a `GRANT`. This is AC-21-o and AC-21-p, and it begins AC-21-s.
6. Write the bytes for a point and the times of P-2 into the progress log, with what they mean for a year.

### P-10 The trace for staff

1. The question for a trace in `Taxi.Shared/Tracking`, from the raw points and from the tracks alike (PLAN-21 §7 item 15). A point that stands in both is read once. The measured distance of P-6 reads its trace through the same reader from now on, so a point that was compacted in the meantime still counts for a fare.
2. The act in `IStaffTrips` (PLAN-21 §7 item 8), with `perm.tracking.track.view` in its first line: the trace of the ride, and what the trip keeps of its measurement with both fares.
3. Tests: each of the five roles, and a role with the permission alone. A trip that nobody knows, and each state. A ride that is 31 days old: its trace before the compaction and after it, point by point. A trace while its month is compacted, after each step. A point that arrived after the end of the ride. This is AC-21-r.

### P-11 At one moment, restarts and two servers

1. Races as in `TripRaceTests`, in which both sides meet each time, a hundred of each pair: an end by the driver and one by staff. An end and a batch of the driver. Each side gets the answer that fits the order in which the two came, and the row of the trip says the same as the answers.
2. The compaction: a run that stops after each of its four steps, and a second run, with the same tracks at the end. Two servers that begin at one moment, a hundred times. A batch that arrives during each step. A batch for a month whose partition has left the table. The step that takes a partition out while another connection holds the table: it gives up, a write passes, and the next look goes on. This is AC-21-q.

### P-12 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has the body of `EndTrip` and two new values of `distanceMethod`, and no other change. The description of the channel has two new reasons. The client has them, and nothing that a screen needs is written by hand. If a tool cannot write one of them, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-21-v.

### P-13 The trial of a driven trip

1. The trial `trip` in `tools/live_trial.py` and its file in `packages/core/tool` (PLAN-21 §7 item 17): between the start and the end the driver sends places along the planned line of his trip, in real time, as PLAN-21 §3.17 says. The end names a press some seconds before its sending.
2. It expects the method `Matched`, the metres of the line that was driven, the seconds that end at the press, a fare whose parts add up, and the same metres in the invoice. It prints no place, no code, no phone number and no token.
3. Run `python tools/maps.py start`, then `python tools/live_trial.py trip` twice, then the usual three trials, then `python tools/maps.py stop`, unless the services ran before you came. Write the time of each into the progress log, with the time that the end took. This is AC-21-t.

### P-14 Logs, the version of before, and what must not have changed

1. A test runs a driven ride with a trace that it can find again, an end with each method, both alerts, the act of staff, a compaction and a planted difference. Then it reads the log of the server at its finest level, the bodies of the events and of the stored messages, the kept answers, the audit entries and the record of the runs, as rule 7 says. This is AC-21-u.
2. The version at `dff791e` on a database of this branch, as in P-2: it stores and reads points, and takes a trip from its request to its completion. Then it reads three trips that this version ended, one with each method, as their party and in the history, and confirms the cash of one of them. This ends AC-21-s.
3. Look at `git diff --stat` against `main`: no screen of an app, no page of the panel, neither the list of the permissions nor the roles, no state and no way between two states. Run `python tools/db.py check`. With P-17 this is AC-21-w.

### P-15 The tools, the stage `deploy` and the rehearsal

1. Run the tests of the tools. When the route service got another option, both compose files have it.
2. Run the stage `deploy`.
3. Read `tools/deploy_rehearsal.py`. Run `python tools/deploy.py rehearse` once, in a new copy of the repository in the folder of this plan, and write its times down: this release makes a table anew, and it may start the route service with another option. When the rehearsal cannot begin with points of the version of before, say in the report that P-4 and P-14 are the proof for the migration.

### P-16 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 what the trial `trip` does now. In section 3 the new files. In section 7: the end of a ride with its press and its two moments, the distance of a ride from another module, the match of a trace beside the route, the split table with what a new statement over the points has to know, a new month, the tracks with their form, the compaction with its four steps and what to do after `Differs`, the trace for a page, and a new reason of an alert with what must come first. In section 8 the messages of the new checks. In section 10 what the route service needs for a match. In section 11 what a release does with the table of the points, and when the first compaction of an environment is due.
2. **`docs/spec/`:** C-15 as it is built, with its interfaces, its data and the criteria that later plans complete. Of C-10 the part C-10.1 as it is built, with what PLAN-40 completes. `05-trip-lifecycle.md` with T-07, the timeouts and the row of `End` in section 8. In `02-conventions.md`: section 1 with the body of `EndTrip` and the three methods, section 2 with the two reasons, section 13 with the traces and the tracks, and section 17 where it speaks of the route service. The limits of the three settings in `06-settings.md`, and that two settings of the retention wait for PLAN-40. In `07-notifications.md` the rule about the reasons and the row for staff. The words of PLAN-21 §3.20 in `01-glossary.md`. In `09-non-functional.md`, at N-25, and in `10-compliance.md`, at R-05, what this plan built and measured, without a change of a status. In F-04, F-07, F-08, F-09 and F-10, and in C-08, every line that waited for this plan. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-21 §7, with the limits that moved (PLAN-21 §7 item 18), and these points of PLAN-21 §3: the age of a press with the two moments of an end, the trace by its driver and its two moments, the cleaning, the confidence of the service as the only judgment of a match, the gap and what is not bridged, which distance counts, the 3 seconds of an end, what the trip keeps of its measurement, the two reasons, the split by the month of the measured time with `location_pings_elsewhere`, what a track keeps and drops, the comparison before a partition is removed, the partition that stays after a difference, the guard of 365 days, the act of staff, and the rule for a column that the version of before reads.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether a track has to keep more of a point than its moment, its place, its verdict and the mark of a mock location: `Authority`, before PLAN-40. The default: no;
   - what staff do for a rider whose final fare was measured wrongly, while no path changes a final fare: `Team`, before PLAN-38. The default: the system changes nothing, and staff decide outside it;
   - whether a press may be as old as the phone says, without a limit: `Team`, before PLAN-29. The default: yes;
   - in which hours a compaction may begin: `Team`, before PLAN-42. The default: 01:00 to 05:00 Damascus time;
   - whether an app shows the line of the driven way in a past trip: `Team`, before PLAN-26. The default: no, the planned line;
   - whether staff hear of a ride whose trace lacks its beginning or its end: `Team`, before PLAN-32. The default: no, the alert for a large difference tells it.

   Leave `Q-42` and `Q-59` open with their defaults, and write at both what PLAN-21 built on them. Write at `Q-134` that the age of a press needs no right clock, and where the points of a wrong clock stand. Write at `Q-139` that a track keeps a refused point, and at `Q-38` which setting of the retention is built. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-21-x.

### P-17 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-21-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan of the job `secrets` over the commits of this branch: the version that `ci.yml` names, checked by its hash, from the folder of this plan and never installed. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and what a release does with the table of the points and with the route service.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
7. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-18 Final report and merge

1. Write `reports/plan21-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test, and that no vehicle drove a ride of this plan;
   - what exists: the end with its press, the trace and the cleaning, the match with its parts, the gaps, the three methods, what the trip keeps, the two alerts, the split table with its round, the tracks, the compaction with its record, the guard, the act of staff, the trial, and the tests by kind;
   - the table AC-21-a … AC-21-z with Pass or Fail, and its evidence;
   - the criteria of C-15 and of C-10, and those of F-04, F-07, F-08, F-09, F-10 and C-08 that this plan touches, one line each: built here, or the plan that completes it. N-25 and R-05 with what was measured and built;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-21 §7, each in one line, with their numbers in the register;
   - where you left PLAN-21 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-21 §2 was wrong. The confidence of the twenty traces in one line, with the sentence that they are no places of a phone;
   - the times and the sizes: an end before the plan and now, the route service for 360 and for 2,000 places, the write of a group and the newest point before and after the split, the migration for a hundred thousand points, the compaction of a day, the bytes for a point as a raw one and in a track, and what that means for a year with 300 drivers;
   - **the host of the owner:** that nothing went there before this file, what P-19 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the ports and the time of the stage `server`: before the plan and at its end;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now, and what became of the folders of P-0;
   - what a later plan must know: for PLAN-25 and PLAN-26, the three methods and the estimate beside the final fare; for PLAN-29, that the app sends its queue, waits for the answer and then ends the ride with `pressedAt` and `sentAt`, and what `trips.invalid_transition` means after a lost answer; for PLAN-31 and PLAN-32, the two reasons, the act of staff with its fields, and the numbers that the trip keeps; for PLAN-38, that no path changes a final fare; for PLAN-40, the record of the runs with its three results, what `Differs` leaves behind, the guard of 365 days and the two settings that wait; for PLAN-42, the bytes of a point in both forms, the time and the hours of a compaction, what the migration does with many points, and the options of the route service; for PLAN-43, the time of an end and the parts that are asked side by side; for PLAN-44, what the trip keeps of every ride to judge the limits; for PLAN-62, the trace and the gap;
   - readiness for PLAN-22 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, the box of the rehearsal, and the folder of this plan outside the repository. When you may not remove the folder, leave it and say so in one line of your final reply.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-21-y.

### P-19 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار». Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of PLAN-21 §3.18 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. Otherwise this part ends, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, and then `trip`. The trial `sending` shows that every point arrives once in the split table. The trial `trip` is the proof of this plan there: one driven trip with a matched distance, at the route service of the host. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended and which method the trip got.
8. How long was the server away? The release before took it away for 31.0 seconds, with two migrations. Write down what the command says. When it is above a minute, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, the method and the time of the end in the trial, and the differences of the neighbour in numbers. No address, no name, no place and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-21-z.

## 6. Done means

- AC-21-a … AC-21-z of PLAN-21 §5 all pass, each with its evidence in the final report. AC-21-t and AC-21-w may fail only as section 4 says, and AC-21-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, the trial of a driven trip passes, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-19.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No place, no line and no trace stands where rule 7 forbids it.
- No end of a ride waits for the route service longer than its time, none fails because of it, and no handler of an event fails because of a new reason.
- A final fare is calculated once. The version of before reads every trip and stores every point.
- No partition was removed without its comparison, and nothing removes a track.
- No screen of an app changed, no page of the panel, no permission and no role, no state and no way between two states. The description of the interface has no new operation.
- No page with a route, no page of the retention, no job that removes a track and no alert about a compaction was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <الأجرة النهائية بالمسافة الفعلية، ولحظة الضغط، وتنبيها الموظفين، وتقسيم جدول النقاط شهرياً وضغطه إلى مسارات، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، ونتيجة تجربة الرحلة المقطوعة على حاسوبك>
- ما لا يعمل بعد خارج الاختبارات: <لا شاشات قبل PLAN-25 و PLAN-26 و PLAN-29، ولا صفحة للمسار قبل PLAN-32، ولا حذف للمسارات القديمة ولا تنبيه عن الضغط قبل PLAN-40، ولم تُقطع أي رحلة بمركبة حقيقية>
- الأزمنة والأحجام: <زمن إنهاء رحلة من 360 نقطة، وزمن خدمة المسارات لها، وحجم النقطة في المسار المضغوط، وما يعنيه ذلك لسنة مع 300 سائق>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير C-15 و C-10 وغيرها: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-42 و Q-59>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة تجربة الرحلة المقطوعة عليه وطريقة حساب مسافتها، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <أو «لا شيء»، وما جرى لمجلدات الخطط 19 و 20 و 21>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-22 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan21-final-report.md
```
