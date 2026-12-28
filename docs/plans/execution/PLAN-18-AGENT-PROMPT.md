# PLAN-18 agent prompt — The dispatch

You are the implementation agent for **PLAN-18** of the taxi system. Execute this prompt completely in this session.

This plan lets a trip that searches find its driver: the candidates by their arrival time, offers with a deadline in two modes, an acceptance that two drivers can never win together, a radius that grows, the end as `NoDriverFound`, the mode in which staff choose, and the vehicle of a driver until its page comes. It builds no notification, no trip code, no page and no screen of an app. After the merge you bring the test environment of the owner to this state.

## 1. Situation

- `main` equals `origin/main` at `b82ec29`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has four plans: the catalog, the fares with the estimate, the trip with its states, and the locations with the presence. Gate G0 is open by the decision D-259 of the owner.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. By the record it runs a version from before PLAN-16, and since PLAN-17 it needs a `setup` before its next release. **You bring it to the merge of this plan in P-23, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- A trip searches, and nobody looks: `ITripDispatch` has no caller outside a test. The module `Dispatch` has the wish of a driver and one round, and no offer.
- Four questions are open: `Q-27` of the company, and `Q-28`, `Q-129` and `Q-135` of the team. This plan builds on their defaults. Do not wait for an answer.
- Five things that stand on this plan are built by later plans: the notifications (PLAN-19), the trip code (PLAN-20), the screens (PLAN-24 and PLAN-28), the page of staff (PLAN-32) and the file of a driver (PLAN-33). You build none of them. A trip that a driver accepted still cannot start outside a test, because every code is wrong until PLAN-20.
- This plan adds three operations for the driver app, two events of the channel, one command of the team and no page. Nothing at the proxy changes: a path under `/api/v1/` needs nothing there.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-17 one run of the stage `server`, with its two cultures, left 13,102 of them free.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it.
- Each run of the pipeline uses about 33 minutes of the owner's account, and one of its jobs took 12:46 in PLAN-17. The pipeline stops a job `server` after 20 minutes. Do not raise that limit. Expect about 150 minutes in all, and say the real number at the end. A rehearsal takes about a quarter of an hour on this computer. Run each once, and once more only after a repair.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-18-dispatch.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 7 a table and its migration, a table that the database keeps from a change, an event and its handler, an event of the realtime channel, the fast store from a module, an error code, a setting, a path for riders or for drivers, a request that is sent twice, a record of the catalog that your module uses, a step of a trip from another module, what another module hears and asks of a trip, where a driver is and whether he is present, whether a driver is available, work that runs by itself, a permission, an audit entry, an endpoint, and a route or travel times from another module. Sections 8 and 9. Section 11, whole.
3. `reports/plan17-final-report.md`, whole. In `reports/plan16-final-report.md` and `reports/plan11-final-report.md` what each tells PLAN-18. For P-23: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/plan13a-progress.md` the runs on the host, and in `reports/gate-g0.md` section 8.
4. `docs/reference/BUILD-PLAN.md`: «وحدات الخادم», «نموذج البيانات», «دورة حياة الرحلة» and «الإسناد والتتبع اللحظي». In `docs/plans/ROADMAP.md`: the rows of PLAN-18 to PLAN-20, PLAN-24, PLAN-28, PLAN-32, PLAN-33 and PLAN-43.
5. `docs/spec/capabilities/C-02-dispatch-modes.md`, `docs/spec/features/F-05-trip-request.md` and `F-06-driver-availability.md`, whole. In `F-16-admin-people-manual-assignment.md` F-16.3 with its rules and its criteria. In `F-08-driver-trip-control.md` BR-7 and F-08/AC-6. In `C-03-employee-drivers.md` the data and BR-4, and in `C-05-trip-code.md` what follows an acceptance.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 5, 7, 8 and 13. `04-roles-permissions.md`. `05-trip-lifecycle.md`, whole. `06-settings.md` with its rules and its limits. In `07-notifications.md` the rows of an offer, of a missing driver and of a trip that needs attention. In `09-non-functional.md` N-03, N-05 and N-07.
7. In `docs/spec/11-open-questions.md`: `Q-27`, `Q-28`, `Q-129` and `Q-135`.
8. In `docs/DECISIONS.md`: D-259, D-133 to D-148, D-333 to D-368 and D-369 to D-411.
9. The code. `src/Taxi.Modules.Dispatch` and `src/Taxi.Modules.Tracking`, whole. In `src/Taxi.Modules.Trips`: `Application` and `Api`. In `src/Taxi.Modules.Catalog`: the vehicles, the travel times, and how a record says what uses it. In `src/Taxi.Modules.Identity`: the account of a driver and the end of a session. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the commands.
10. In `deploy/host/host.py` the commands of the team, and in `tools/deploy.py` and `tools/deploy_rehearsal.py` where they run. For P-23: `deploy/host/guard.py`, `deploy/host/facts.py` and `deploy/host/release.py`. Never `deploy/test.local.json`.
11. The tests in `tests/Taxi.IntegrationTests/Dispatch`, `Trips`, `Tracking`, `Catalog`, `Realtime`, `Requests`, `Store`, `Staff`, `Identity`, `Logs`, `Database` and `Support`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`. `deploy/tests` and `tools/tests`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`.

**Precedence:** this prompt and PLAN-18, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-18 §6 lists what waits for later plans. You work in the module `Dispatch`. In the modules `Trips`, `Tracking`, `Catalog` and `Identity` you add what PLAN-18 §3.14 and PLAN-18 §3.12 name, and nothing else. You add to `Taxi.Shared`, `Taxi.Host`, `deploy/host/host.py` and the tools what PLAN-18 §4 names. Of the apps, only the client that is written from the descriptions changes. No page, no screen, no permission and no role is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare on a card is data of the system and is not meant.
4. **Status.** Your decisions are `Proposed (PLAN-18)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** Gate G0 is open, and nothing of this plan changes a word of its record. A played route service proves the order, and not the times of real roads. The races prove N-07 on this computer and in the pipeline, and neither N-03 nor N-05. No test of this plan had a phone. A rehearsal in a box proves the tools, and not the host of the owner. What P-23 shows holds for that one release. The defaults of the four open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-18 §3.18 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** An offer shows a driver where a rider is and where he goes. No place, no coordinate and no name of a rider stands in a log, in the text of an error, in an event, in a message of the channel, in an audit entry or in a row of the module `Dispatch`. A driver gets the two points of a trip only while his offer of it is open, or while he holds it. No card has a name or a phone number of the rider. A type that holds a place is a class and no record. Nothing is asked of another site at run time. The data of a test are invented.
8. **The trip decides.** The module `Dispatch` changes a trip through `ITripDispatch` alone, and writes no table of another module. Who won a trip is what the trip says. A lock of the fast store, a row of an offer and a message never decide it, and the store may lose anything at any time.
9. **One module, one transaction.** No transaction spans two modules. The other modules are asked before the transaction that writes. What two modules must agree on after a stop of the server is repaired from an event, and a test stops the server there.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no notification, no trip code, no page, no screen, no report. The interface of staff has no page. Nothing asks for a permit or a suspension. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. A test runs the round itself. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every code of an error has its text in Arabic and in English, and a card names its service type in the language of its driver. A number and a moment travel in one form whatever the culture is.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. The Domain of a module knows no database, no store and no web. A module knows another one only through `Taxi.Shared`. Only the module `Catalog` asks the route service, and only `FastStore` reaches the store.
14. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust what you remember of an interface, and do not trust a fact of PLAN-18 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of local development. A test, a rehearsal and a box make their own passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-23 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. The boxes of the rehearsal are yours. In P-23 only `python tools/deploy.py` reaches the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database and one more store for P-2, and the boxes of the rehearsal. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. In P-23 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-18-dispatch`, created from the newest `origin/main`. Commit after every step with the message `plan-18: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run and the rehearsals. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-18 §3 and §7, and record the decision. Do not ask him for a phone or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- P-19 meets a rehearsal that fails for a cause that this plan did not make, and that you cannot repair inside rule 1. Write exactly what failed, go on with the plan, and say it in the first line of your final reply. AC-18-v then fails, and the owner decides.
- P-23 meets a stop of PLAN-18 §3.16, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-18-z is "not yet" then.
- P-21 counts fewer free ports than AC-18-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan18-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the tools really do, in the progress log |
| P-3 | The ground: the settings, the codes, the events, the interfaces, the tables | what every later step takes |
| P-4 | The vehicle of a driver | the account, the interface, the command on a computer and on a host |
| P-5 | The candidates | the conditions, the way through the stored points, the order |
| P-6 | The search and its round | the two handlers that begin, the seven steps, the turn |
| P-7 | The offers in two modes | the slots, the end of an offer, the next candidate |
| P-8 | The radius, and no driver | the widening, the bound, the end of the time |
| P-9 | The three paths of a driver | the card, the checks, the rejection |
| P-10 | The acceptance | the lock, the trip, the kept answer, the repair |
| P-11 | How a search ends | the handlers of an acceptance and of a cancellation |
| P-12 | The mode `Manual`, and an offer from staff | the event, and `IStaffDispatch` |
| P-13 | A driver who leaves | the withdrawal with the wish |
| P-14 | What the driver and the modules hear | the two messages and the two events |
| P-15 | Without the fast store | a store that stops in the middle of a search |
| P-16 | The races | 1,000 with the store, 100 without it |
| P-17 | The descriptions and the client | the files that are written anew |
| P-18 | Logs, and what must not have changed | the test of AC-18-t, the comparisons |
| P-19 | The tools and the rehearsals | the stage `deploy`, and both rehearsals from nothing |
| P-20 | Guide, specification, decisions, questions | the documents of PLAN-18 §4 |
| P-21 | Pipeline, request and green checks | every job green, and the ports |
| P-22 | Final report and merge | `reports/plan18-final-report.md`, the merge |
| P-23 | The test environment of the owner | the merge runs there, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan18-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-18` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-18`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-18 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-27`, `Q-28`, `Q-129` or `Q-135`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `b82ec29` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan18-progress.md` with the start time, what you found for AC-18-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-18-dispatch`.
2. Commit `docs/plans/PLAN-18-dispatch.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-18 plan and prompt`. Record its hash for AC-18-a.

### P-2 First try

Before anything is built on them, try these in scratch folders outside the repository (AC-18-b). Every container, file and database of this step ends with the step.

1. **The ports.** Read in the guide how the ports of the tests are counted. Run the stage `server` and count the free ports at its end. This is the number before the plan.
2. **Rows that are due.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: a table like the one of the searches, with a moment at which a row is due and a row version. Two workers take the due rows at the same moment, 1,000 times. How does one keep the other out: with a lock of the database under a name, as D-394 does it, or with rows that the second one passes by? What does a worker meet when the row changed between its reading and its writing?
3. **One open offer for a driver.** An index that lets a driver have one row with the result `Open`. Write five offers in one statement while one of their drivers is taken: how does the statement leave that one out and say who got one? What does the context throw otherwise, and how do you tell it from another failure? Let two searches write offers for the same drivers in another order, 100 times, and then in one order: does one ever wait for the other without an end?
4. **A result that stays.** Read how the audit log and the trip events are kept from a change. Try a table whose row may change while it has one value in a column, after that only to one other value, and that is never deleted from. Read how the databases of the tests are emptied, and whether a refusal stands in their way.
5. **Two drivers and one trip.** Read `TripDispatch`, D-338 and D-343. Let two drivers accept one trip through `ITripDispatch` alone, 1,000 times, each time with a new trip: what does each of them get? Measure one race. Find the shortest honest way of a test to a trip that searches, and how many races can run side by side (PLAN-18 §7 item 13).
6. **The lock.** Through `FastStore`: a key that is set only when nobody has it, with an end of its own, and that only its taker removes. What does a taker get while the store is away, and after the store lost the key? Let two takers meet 1,000 times.
7. **A kept answer across two modules.** Read `IKeptAnswers` and what the guide says of a request that is sent twice. Where can the call to the other module stand so that two requests with one key make one change? What is left when the first module has written and the second one fails?
8. **The events.** Read the fields of `trips.trip.search_started.v1`, `trips.trip.returned_to_search.v1`, `trips.trip.accepted.v1`, `trips.trip.cancelled.v1` and `trips.trip.no_driver_found.v1`. Does each name what its handler needs? Read how a handler with an inbox drops a second delivery, and how a test delivers an event, holds one back, and delivers one twice.
9. **The questions of a round.** Read `DriverWork`, `IDriverLocator`, `IDriverPresence`, `IOpenTrips`, `IVehicles` and `IRoutes`. Count what a round asks for 100 present drivers with the interfaces of today, and with one question for a list each. Measure both in a server of the tests.
10. **The locator through the stored points.** On a table like the one of the points with a million rows: the present drivers near a point from the rows alone, by the rules of the store, with the plan and the time of the query, with and without an index over the moment that counts. Read how a module learns that the store went away and came back.
11. **A played route service.** Read how the tests play the route service for an estimate. Play travel times for chosen drivers, a driver without a road, and a service that does not answer.
12. **Work that runs by itself, with a signal.** Read the two rounds of the module `Dispatch` and of the module `Trips`, and how the events wake their worker. Try a loop that waits for a signal or for a second. How does a test run one round, and how does the stop of a server end the loop?
13. **The command.** Read the commands of `Taxi.Host`, the list of `deploy/host/host.py`, and where the rehearsal runs a command of the team.
14. **The descriptions and the client.** In a scratch copy of the repository, add a `GET` that answers with a thing or with none, a `POST` with a key and without a body, and an event of the channel about a record that is no trip. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in the files.
15. Write all of it into the progress log: what each try showed, and which fact of PLAN-18 §2 was wrong. Remove the containers, the database and the scratch folders.

### P-3 The ground: the settings, the codes, the events, the interfaces, the tables

1. Declare the seven settings of PLAN-18 §3.14, as the guide says for a setting, with their limits in `06-settings.md` and the order of the two times.
2. The three codes of PLAN-18 §3.14, as the guide says for an error code, with their texts in both languages (PLAN-18 §7 item 15). Two of them have their row in the conventions already.
3. The records of the two events in `Taxi.Shared/Dispatch`, and the two messages, registered as the guide says for an event of the realtime channel (PLAN-18 §7 item 8). None of them holds a place.
4. The interfaces of PLAN-18 §3.14 in the shape that you choose now (PLAN-18 §7 items 3, 9, 10 and 11). What you add to `ITripDispatch` and to its neighbours adds no step to a trip.
5. The search and the offer with their tables, as the guide says for a table (PLAN-18 §7 item 1): one running search for a trip, one open offer for a driver, an offer that is never deleted, and a result that changes only as PLAN-18 §3.4 says. The table of the kept answers of the module, as the guide says for its first path with a key.
6. The migration and its script.
7. Tests at the database itself, beside the context: a second running search for a trip, a second open offer for a driver, the deletion of an offer, and a change of a result are refused, and the one change of PLAN-18 §3.4 passes. Tests of the settings: each limit at its edge, and an offer time above the search time. This begins AC-18-c and AC-18-h.

### P-4 The vehicle of a driver

1. In the module `Identity`: the vehicle of a driver, where you decide (PLAN-18 §7 item 10), with its migration and its script.
2. `IDriverVehicles`: the vehicles of a list of drivers in one question, and the one of a driver set or cleared.
3. A vehicle that a driver has says so when staff would delete it, as the guide says for a record of the catalog that a module uses.
4. In the module `Catalog`: many vehicles in one question (PLAN-18 §7 item 3).
5. The command of PLAN-18 §3.12 in `Taxi.Host`, beside `add-driver`. It sets the vehicle, clears it, and says in one line what it did. It refuses a phone number that no driver has and a plate that no vehicle has, and `Production` refuses it whole.
6. On a host: the name in the list of `deploy/host/host.py`, the words of `tools/deploy.py`, their tests, and one line in the part of the rehearsal that runs the commands of the team. A box has no vehicle, so the command says there that no vehicle has the plate: that proves its way to the server. Nothing else under `deploy/` changes.
7. Tests: the interface for a driver with a vehicle, without one, and for a list with both. The command with each of its answers, in a server of `Staging` and of `Production`. A vehicle of a driver that staff would delete, with the sentence on the page of the refusal, and the same vehicle after the command cleared it. With P-5 this is AC-18-q.

### P-5 The candidates

1. In `DriverWork`: who of a list of drivers is available, by the rule that stands there for one driver. The rule keeps its one place.
2. In the module `Trips`: which drivers of a list hold a trip (PLAN-18 §7 item 3).
3. In the module `Tracking`: the way of `IDriverLocator.FindPresentAsync` through the stored points while the store is away, and for the time of a presence after its return and after a start of the server (PLAN-18 §7 item 4), with a migration when the query needs an index. The answer is the same on both ways. The tests of PLAN-17 that expect no answer there change with the decision.
4. The five conditions of PLAN-18 §3.3, with one question to each module for all drivers.
5. The order, as a function of the Domain that knows no server (PLAN-18 §7 item 5): the arrival time, then the metres on the roads, then the identifier. A driver without a road is left out, and without the route service the straight line orders.
6. Tests of the order, without a server: a driver who is nearer by the straight line and later by the road (C-02/AC-3), two with the same arrival time, two with the same arrival time and metres, one without a road, and all of them by the straight line.
7. Tests with a server, its drivers and a played route service (PLAN-18 §7 item 14). Each condition leaves a driver out, alone: offline, silent, a place that is older than his wish, in a trip, 10 metres beyond the radius, with an open offer of another trip, after a rejection, after an offer that ended, after he gave the trip back (F-08/AC-6), without a vehicle, with a vehicle that is switched off, and with one of another service type. A driver whose offer was withdrawn is a candidate again. With 120 drivers near, only the 100 nearest are in the question for the arrival times. This is AC-18-f and AC-18-g, and it ends AC-18-q.

### P-6 The search and its round

1. The handlers of `trips.trip.search_started.v1` and of `trips.trip.returned_to_search.v1`, each with an inbox. They begin a search with the start and the mode of the trip and with the seven values as they are now.
2. The round of PLAN-18 §3.2 with its seven steps, as the guide says for work that runs by itself (PLAN-18 §7 item 2): the turn of a search, the write that counts only when the search did not change, the signal, and the pause. A server of the tests does not start it.
3. What a round does when the module `Trips` or the database does not answer (PLAN-18 §7 item 16): this search waits for the next round, the others go on, and the log gets one warning without any data.
4. Tests: an event begins a search, and the same event again begins none. A trip that was cancelled before its event arrived gets no search. A trip that was given back gets a new search, from zero, with the values of that moment. A mode that staff change during a search changes nothing of it. A setting that staff change counts for the next search alone (C-02/AC-7, with P-7). This is AC-18-d, and it ends AC-18-c.
5. Tests of the round, with a moved clock: a new server on the database of a search with 100 seconds left goes on and ends it at its original time (C-02/AC-9). Two servers run the round for one search at the same moment, 100 times, and make one set of offers each time. One search whose trip cannot be read does not stop another one. A server that runs the round by itself sends the first offer when the search begins, without waiting for its next look. With P-7 this is AC-18-e.

### P-7 The offers in two modes

1. The slots of PLAN-18 §3.5, and the offer of PLAN-18 §3.4 with all that it notes. An offer ends by its own time, and never after its search.
2. The first step of the round: an offer whose deadline has passed becomes `Expired`.
3. A slot that became free goes to the next candidate in the same round, and the rejection of P-9 calls the round at once.
4. An offer that finds its driver taken is left out, and the next candidate gets the slot.
5. A vehicle that an offer names says so when staff would delete it, as the guide says for a record of the catalog that a module uses.
6. Tests, with a moved clock. `Broadcast`: of 7 drivers within 2 km the 5 with the shortest arrival times get an offer and the other 2 do not (F-05/AC-1). One of them lets it end: the sixth gets one, and the search never has more than 5 open. `Sequential`: of A at 3 minutes and B at 5 only A gets one (C-02/AC-1), and after 15 seconds A's ends and B gets one (C-02/AC-2). Two trips that want one driver: one of them offers him. An offer that is sent 5 seconds before the end of its search ends with the search. After staff set the time of an offer to 20 seconds, the offers of the next trip end after 20 seconds, and those of a running search after 15 (C-02/AC-7). A vehicle of an offer that staff would delete. This is AC-18-i, and with P-10 it ends AC-18-h.

### P-8 The radius, and no driver

1. The sixth step of the round, as PLAN-18 §3.6 says: the radius grows, keeps its bound, and at its largest the search looks again.
2. The third step of the round: at the end of the time `ITripDispatch.EndSearchAsync` ends the trip, and when it did, the open offers are withdrawn and the search ends.
3. Tests of the radius, without a server: 2, 4 and 8 km with the defaults, a factor of 1, no widening at all, and a factor and a number of widenings that would lead beyond 50 km.
4. Tests with a server and a moved clock: no driver within 2 km and one at 3.5 km gets his offer after the first widening (C-02/AC-4). The radius does not grow while an offer is open. A driver who comes online at the largest radius is found at the next look. With nobody within 8 km the trip is in `Searching` after 179 seconds and in `NoDriverFound` after 180 (C-02/AC-5, F-05/AC-4 at the state), and the rider reads it. This is AC-18-j.

### P-9 The three paths of a driver

1. The three paths of PLAN-18 §3.7, as the guide says for an endpoint and for a path of drivers, with the names that you choose (PLAN-18 §7 item 6). The acceptance asks for its key.
2. The card: the part of the offer from its row, and the part of the trip from the module `Trips` at the moment of the question (PLAN-18 §7 item 11). The seconds that are left come from the clock of the server.
3. The checks in the order of their table, and the rejection.
4. Tests: a driver with an open offer reads his card, with each of its five rows, in Arabic and in English, and with an offer by the straight line. A driver without one reads that he has none. The card and the description of the interface have no name and no phone number of a rider. A rider, a staff member and nobody are refused. An offer of another driver and an unknown one answer `common.not_found` for both acts (F-05/AC-8). A rejection frees its slot, the next candidate gets his offer without a second look of the round, and the driver never gets this trip again (F-06/AC-3). A second rejection, and a rejection of an offer that ended, answer like the first. A driver whose offer ended reads no point of that trip, and neither does one whose trip was cancelled a moment before its event. This is AC-18-k.

### P-10 The acceptance

1. The five steps of PLAN-18 §3.8 (PLAN-18 §7 item 7), with the lock in the `Infrastructure` of the module.
2. The handler of `trips.trip.accepted.v1`, with an inbox: it does the fifth step when nobody did it.
3. Tests with a moved clock: an acceptance after 10 seconds gives the trip its driver and his vehicle (F-06/AC-1), and the driver reads the trip as his. One after 16 seconds answers `dispatch.offer_no_longer_open`, also when no round ran in between (F-06/AC-2). A vehicle that staff switched off, that left the driver, or that got another service type since the offer ends the offer. Each answer of `ITripDispatch.AcceptAsync` has its answer here: a driver who got another trip a moment before, and a trip that its rider cancelled. The answer to the winner names the trip, and neither it nor the kept answer holds a place.
4. Tests of the key: the same request twice gets the same answer and makes one change, also at the same moment. An acceptance without its key is refused. An acceptance that comes again with a new key after the driver won answers as the first.
5. A test stops between the fourth and the fifth step: the trip has its driver, the offer is still open, and after the event the offer is `Accepted`, the other ones are `Withdrawn`, and the search has ended. The same acceptance again, before the event and after it, answers as the first one would have.
6. Between the check and the trip of an acceptance in time, the round notes the end of its offer. The same with a staff member who withdraws it. Each time the driver has the trip, and his offer is `Accepted` at the end. This is AC-18-l, and it ends AC-18-h.

### P-11 How a search ends

1. The handlers of `trips.trip.cancelled.v1` and of `trips.trip.no_driver_found.v1`, each with an inbox. With the handler of P-10 they share one function that ends a search.
2. Tests: an acceptance withdraws the offers of the other 4 drivers, and each of them hears it (F-05/AC-3 at the message). A rider who cancels while 5 offers are open, and a staff member who does: every offer is withdrawn, and the search has ended. A round that comes before the event sends no offer and ends nothing. A server that stops right after `ITripDispatch.EndSearchAsync` leaves a search that the event ends. The end of the time and an acceptance at the same moment, 100 times: the search says what the trip says. An event that comes twice, and one that comes after the end was noted, change nothing. A driver whose offer was withdrawn has no card any more. This is AC-18-n.

### P-12 The mode `Manual`, and an offer from staff

1. The fourth step of the round, and `dispatch.trip.assignment_needed.v1` at the start of a search in the mode `Manual`.
2. `IStaffDispatch`, as PLAN-18 §3.11 says (PLAN-18 §7 item 9), with the permission in its first line and the audit entry as the guide says.
3. Tests of the mode, with a moved clock: a trip of a type in the mode `Manual` sends no offer in ten rounds, and tells its event once (C-02/AC-6 at the event). A trip that a driver gave back tells it again. After 599 seconds the trip searches, and after 600 it is in `NoDriverFound` (F-16/AC-9). This is AC-18-o.
4. Tests of the offer of staff: each of the five roles, with the two that may. The audit entry names the staff member, the trip and the driver, and no place. In the mode `Manual` the chosen driver accepts within 15 seconds (F-16/AC-7), or rejects, and the trip still searches for the next choice (F-16/AC-8). In the mode `Broadcast` the 5 open offers are withdrawn before the chosen driver gets his (F-16/AC-10), also when he is one of the five, no other offer goes out while it is open, and after its end the search goes on by itself. A driver of another service type with seats enough gets it, and one with too few seats does not. A driver who is offline, silent, in a trip, with an open offer of another trip, or who gave this trip back answers `dispatch.driver_not_available`, and after each refusal the open offers are as before. A driver who rejected the trip before gets it. A trip that does not search answers `dispatch.trip_not_searching`. This is AC-18-p.

### P-13 A driver who leaves

1. In `DriverWork`, in the turn of the driver: going offline withdraws his open offer and calls the round.
2. Tests: a driver with an open offer goes offline by his tap, by a sign-out, by a second device, and by a block of staff. Each time the offer is `Withdrawn`, he hears it, and the next candidate gets the slot. A driver who went offline while the round asked the other modules gets no offer. A driver who is silent for 61 seconds keeps his offer until its end and gets no new one (F-06/AC-6 at the search). This is AC-18-r.

### P-14 What the driver and the modules hear

1. Tests with three drivers connected: `OfferCreated` reaches the driver of the offer and no other, with the offer and its deadline. `OfferWithdrawn` reaches him for each end without his answer: the time, another driver who won, a cancellation, the end of the search, an offer of staff, and his going offline. It does not come after his own acceptance or rejection. The messages about one offer arrive in their order.
2. Tests of the outbox: `dispatch.offer.sent.v1` once for each offer, with exactly its fields, and without an arrival time for an offer by the straight line. `dispatch.trip.assignment_needed.v1` as P-12 says. Read each stored body as a text: it holds no place.
3. With P-18 this is AC-18-t.

### P-15 Without the fast store

1. Tests with a store that the test stops and starts, in the middle of a search: the candidates and their order are the same from the stored points. After the return of the store, a driver who has not sent a point since is still found. An acceptance passes without the lock, and one whose lock the store lost in the middle. No search ends, and no driver gets an error.
2. Two servers with one store that stops: both go on.
3. This is AC-18-s.

### P-16 The races

1. One test, as P-2 found it best (PLAN-18 §7 item 13): 1,000 trips that search, each with 2 to 5 open offers whose drivers accept at the same moment, in servers with the store. Each time exactly one driver gets the trip. Every other one gets `dispatch.offer_no_longer_open`. The trip, its offers and its search are those of one winner, and no driver holds two trips.
2. The same 100 times in servers without the store.
3. Write the numbers and the time of the test under each culture into the progress log. When it takes more than two minutes, let it run under one culture alone, and say so in the decision. This is AC-18-m.

### P-17 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has three new operations with what they take and give, and no other change. The description of the channel has two new events. The client has their methods, and nothing that a screen needs is written by hand. If a tool cannot write one of them, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-18-u.

### P-18 Logs, and what must not have changed

1. A test runs a whole search with coordinates that it can find again: offers in both modes, a rejection, an acceptance, a cancellation, the end of a time, and an offer of staff. Then it reads the log of the server, the bodies of the events and of the stored messages, the audit entries, the kept answers and every row of the module `Dispatch`. None of the coordinates is there, and no name of the rider. This ends AC-18-t.
2. Look at `git diff --stat` against `main`: no page, no screen of an app, neither the list of the permissions nor the roles, no step of a trip and no table of the module `Trips`, and under `deploy/` only what P-4 names. Run `python tools/db.py check`: the new migrations add. With P-21 this is AC-18-w.

### P-19 The tools and the rehearsals

1. Run the stage `deploy`.
2. In a new copy of the repository, outside this folder, at the commit of this branch: `python tools/deploy.py rehearse`. Both rehearsals pass from nothing, the command of the team passes in each, and the played neighbour is as before and was never interrupted. Write the time of each into the progress log.
3. Remove the copy. This is AC-18-v.

### P-20 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 the new command. In section 3 the new files. In section 7: a search and its round, an offer and its results, how the dispatch finds its candidates, an acceptance across two modules, an act of staff on a search, and the vehicle of a driver. In section 8 the messages of the new checks. In section 11 the new command of the team, and that a host knows it after its `setup`.
2. **`docs/spec/`:** the words of PLAN-18 §3.18 in `01-glossary.md`. In `02-conventions.md`: section 1 with the three paths, section 2 with what the two messages hold, section 3 with the two events, section 5 with the new code, and section 8 with what decides an acceptance. In `05-trip-lifecycle.md`: what calls `Accept` and `EndSearch` now, and the timeouts as they are built. In `06-settings.md` the limits of the seven settings. In C-02, F-05, F-06, F-08 and F-16: the rules as they are built, the criteria that this plan closes or serves, and what the later plans of each complete. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-18 §7, with the limits that moved (PLAN-18 §7 item 12), and these points of PLAN-18 §3: a search that keeps no place, the slot that goes on at once, when the radius grows, a result that only the trip changes, a search that ends by what the trip says, what the card shows and to whom, the lock that decides nothing, the repair from the event, the offer of staff without a page, the vehicle in the account of a driver, the locator through the stored points with its change of D-391, and the release in the test environment by an agent, with the word of the owner for a release of the neighbour.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether a free slot of a broadcast goes to the next candidate at once, or only when all offers of its group have ended: `Team`, before PLAN-44. The default: at once;
   - whether the radius grows while an offer is still open: `Team`, before PLAN-44. The default: no;
   - whether a card shows the destination to a driver who has not accepted yet: `Team`, before PLAN-28. The default: yes, as F-05 BR-7 says;
   - what a card says in place of the arrival time while the route service is away: `Team`, before PLAN-28. The default: the metres as the crow flies;
   - whether the system sets a driver offline who lets offers end again and again: `Team`, before PLAN-36. The default: no, and a report counts them;
   - whether staff may give a trip to a driver who rejected it: `Team`, before PLAN-32. The default: yes;
   - how long an offer is kept: `Team`, before PLAN-40. The default: as long as its trip.

   Leave `Q-27`, `Q-28`, `Q-129` and `Q-135` open with their defaults, and write at each what PLAN-18 built on it. `Q-125` stays open too: write there that a run accepts a release of the neighbour only with the word of the owner in its message. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-18-x.

### P-21 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-18-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, and what a host that stands needs for the new command.
5. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
6. If a job took more than 14 minutes, say so in the final report, with what the races took in it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-22 Final report and merge

1. Write `reports/plan18-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test;
   - what exists: the search, the round, the candidates, the offers, the three paths, the acceptance, the offer of staff, the vehicle of a driver, and the tests by kind;
   - the table AC-18-a … AC-18-z with Pass or Fail, and its evidence;
   - the criteria of C-02, F-05 and F-06.1, and those of F-08 and F-16 that this plan touches, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-18 §7, each in one line, with their numbers in the register;
   - where you left PLAN-18 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-18 §2 was wrong;
   - the races: how many, with and without the store, and their time;
   - **the host of the owner:** that nothing went there before this file, what P-23 runs there after the merge in its order, that its result is in the answer to the owner, that the way back to a version from before PLAN-17 needs `back test --with-copy`, and how a driver gets a vehicle there one day: a vehicle in the panel, then the command;
   - the ports: the number before the plan and at its end;
   - the new questions, each with its owner and its plan, and the four open ones on whose defaults this plan stands;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-19, the two events with their fields, that `OfferWithdrawn` is what a driver hears of a lost offer, and where the arrival time of the offer that won stands; for PLAN-20, that an acceptance comes as `trips.trip.accepted.v1` and that nothing here makes a code; for PLAN-24, what a rider reads while his trip searches; for PLAN-28, the three operations with their answers, the fields of the card, the seconds by the clock of the server, the two messages, and what an app reads when the channel is away; for PLAN-31, the seven settings with their limits and their order; for PLAN-32, `IStaffDispatch`, the rows of the offers of a trip, and the function that orders the candidates; for PLAN-33, `IDriverVehicles`, the command that its page replaces, and what nothing checks yet; for PLAN-36 and PLAN-42, the rows that say how many offers were accepted and how long a search took; for PLAN-43, what a round asks of each module, the signal, and where N-03 and N-05 would be measured;
   - readiness for PLAN-19 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the boxes and the scratch folders.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-18-y.

### P-23 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار». Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. The fast store is not there before its first release.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of PLAN-18 §3.16 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. Otherwise this part ends, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, the fast store is among them, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place or a number of a phone.
7. `python tools/deploy.py server test set-vehicle` with a number that no driver has and a plate that no vehicle has. It says so, which proves the command there. Set no vehicle for anybody.
8. When the public address answers from this computer, run `python tools/live_trial.py --environment test apps sending`, and write what it showed. When it does not answer, or the file with the password of the team is missing, leave the trial out and say so: the way through the VPN of this computer did not lead there before. Make no new password.
9. Write into `build/deploy/test-releases.md`, which git ignores: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, and the differences of the neighbour in numbers. No address, no name and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-18-z.

## 6. Done means

- AC-18-a … AC-18-z of PLAN-18 §5 all pass, each with its evidence in the final report. AC-18-v and AC-18-w may fail only as section 4 says, and AC-18-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, both rehearsals pass, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-23.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No page and no screen changed, no permission and no role, and no step of a trip. The description of the interface has three new operations, and the one of the channel two new events.
- In 1,000 races no trip has two drivers, and no driver two trips.
- No place and no name of a rider stands in a log, in an event, in a message, in an audit entry or in a row of the module `Dispatch`.
- No search ends because the fast store is away, and none outlives its time.
- No notification, no trip code, no page and no screen was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <البحث عن سائق، والعروض بنمطيها، والقبول الذي لا يفوز به اثنان، وحالة «لا يوجد سائق»، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، وزمن كل بروفة>
- ما لا يعمل بعد خارج الاختبارات: <لا إشعار قبل PLAN-19، ولا تبدأ رحلة قبل رمز الرحلة في PLAN-20، ولا شاشات قبل PLAN-24 و PLAN-28، ولا صفحة إسناد يدوي قبل PLAN-32>
- السباقات: <عددها مع المخزن السريع ودونه، ونتيجتها، وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير C-02 و F-05 و F-06: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-27 و Q-28 و Q-129 و Q-135>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-19 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan18-final-report.md
```
