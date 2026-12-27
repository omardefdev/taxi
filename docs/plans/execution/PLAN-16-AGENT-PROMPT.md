# PLAN-16 agent prompt — The trip: its request and its states

You are the implementation agent for **PLAN-16** of the taxi system. Execute this prompt completely in this session.

This plan gives the system its trip: the request that turns an estimate into one, nine states with one function that moves a trip between them, the trip events, the rules of the cancellation, the cash with its payment, and the help of staff. It builds no dispatch, no trip code, no measured distance, no notification, no page and no screen of an app.

## 1. Situation

- `main` equals `origin/main` at `aeb678e`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has two plans: the service types, the vehicles and the zones, and the fare rules with the estimate of a rider. Gate G0 is open by the decision D-259 of the owner.
- A test environment stands on a host of the owner since PLAN-13A. Its pipeline is not connected, so a merge releases nothing there. Two parts of PLAN-13A are "not yet": a phone on its mobile network, and that pipeline. They wait for the owner and are no part of this plan, and the progress log of PLAN-13A stays as it is. This plan uses no host, no phone, no emulator and no browser, and it checks no condition of the gate.
- The modules `Trips` and `Payments` have their entry type and nothing else. `IOpenTrips` has no answer yet.
- Four questions of the company are open, `Q-02`, `Q-03`, `Q-04` and `Q-33`, and one of the team, `Q-116`. This plan builds on their defaults: no fee for a cancellation, the reasons of the lifecycle file, a wait of 10 minutes before a driver reports a rider who did not come, help of staff with a permission and a reason, and one trip for an estimate. Do not wait for an answer.
- Three things that a trip needs are built by later plans: the dispatch (PLAN-18), the trip code (PLAN-20) and the measured distance (PLAN-21). You build none of them. You leave what PLAN-16 §3.8 and PLAN-16 §3.9 say in their place.
- This plan adds nine operations for the apps and no page. Nothing at the proxy changes: a path under `/api/v1/` needs nothing there.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-15 one run of the stage `server`, with its two cultures, left 13,404 of them free. This plan adds many tests that start a server.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it.
- Each run of the pipeline uses about 30 minutes of the owner's account. Expect about 120 minutes in all, and say the real number at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-16-trip-request-state-machine.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 7 a table and its migration, an event and its handler, an event of the realtime channel, an error code, a setting, a path for riders or for drivers, a record of the catalog that your module uses, a question about a zone or the service area, a fare from another module, work that runs by itself, a permission, an audit entry, an endpoint, and the sending of the location. Sections 8 and 9.
3. `reports/plan15-final-report.md`, whole. In `reports/plan13a-final-report.md` sections 6 and 15, and in `reports/gate-g0.md` section 8: where the test environment stands.
4. `docs/reference/BUILD-PLAN.md`: «وحدات الخادم», «نموذج البيانات» and «دورة حياة الرحلة». In `docs/plans/ROADMAP.md`: the rows of PLAN-16 to PLAN-21, PLAN-24, PLAN-25, PLAN-28 to PLAN-30, PLAN-32 and PLAN-35.
5. `docs/spec/05-trip-lifecycle.md`, whole. `docs/spec/features/F-05-trip-request.md`, `F-08-driver-trip-control.md` and `F-09-cash-payment.md`, whole. In `F-02-service-types.md` BR-7 and F-02/AC-5, in `F-04-fare-estimate.md` F-04/AC-5 and F-04/AC-8, in `F-10-trip-history.md` sections 5 and 6, in `F-15-admin-catalog.md` F-15/AC-3, and in `F-16-admin-people-manual-assignment.md` F-16.3. The capabilities `C-02-dispatch-modes.md`, `C-05-trip-code.md` and `C-15-final-fare.md`, whole, and C-08/AC-3.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 5, 7 to 10 and 13. `04-roles-permissions.md`. `06-settings.md` with its rules and its limits. In `07-notifications.md` the rows of a trip. In `09-non-functional.md` N-07, N-08 and N-31. In `10-compliance.md` R-04.
7. In `docs/spec/11-open-questions.md`: `Q-02`, `Q-03`, `Q-04`, `Q-30`, `Q-33` and `Q-116`, on whose defaults this plan builds.
8. In `docs/DECISIONS.md`: D-259, D-283 to D-307, and of the older ones D-059 to D-072 and D-133 to D-148.
9. The code. `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Payments` and `src/Taxi.Modules.Tracking`, whole. In `src/Taxi.Modules.Catalog`: the estimate in `Api`, `Application/Estimates` and `Infrastructure/Estimates`, `Application/Records/RecordChanges.cs` and `Application/Fares/FareRuleUse.cs`. In `src/Taxi.Modules.Identity`: `Application/Sessions.cs`. In `src/Taxi.Modules.Support`: the migration that lets the audit log never change. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: `Errors` and `Requests`.
10. The tests in `tests/Taxi.IntegrationTests/Catalog`, `Events`, `Realtime`, `Tracking`, `Identity`, `Staff`, `Database` and `Logs`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`.

**Precedence:** this prompt and PLAN-16, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-16 §6 lists what waits for later plans. You work in the modules `Trips` and `Payments`, add one answer to the module `Tracking`, change in the module `Catalog` only what the eighth check of PLAN-16 §3.5 needs, and add to `Taxi.Shared`, `Taxi.Persistence` and `Taxi.Host` what PLAN-16 §4 names. Of the apps, only the client that is written from the descriptions changes. No page, no screen, no permission and no role is new, and nothing under `deploy/` changes.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The amounts of a fare and of a payment are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-16)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** Gate G0 is open, and nothing of this plan changes a word of its record. A test that plays a dispatch or a trip code proves the trip, and neither a dispatch nor a code. An amount in a test is invented and says nothing about what the company charges. The defaults of the four open questions are no answers of the company, and no file says that they are.
6. **Names.** The names of PLAN-16 §3.18 are fixed, and so are the names of the glossary and of the lifecycle file. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** A trip holds two places of a person and the way between them. No place, no line and no coordinate stands in a log, in the text of an error, in an event or in an audit entry. The text of a reason stands where PLAN-16 §3.4 says, and nowhere else. No code of a trip is in a log. A type that holds a place or such a text is a class and no record. Nothing is asked of another site at run time. The data of a test are invented.
8. **Amounts are exact.** An amount is a decimal with at most two places, beside its code. No binary fraction takes part, in the code or in a test. No code of this plan calculates or rounds a fare: `IFares` does. What is uncollected is a subtraction.
9. **One function, one transaction.** Only the function of PLAN-16 §3.3 sets the state of a trip, and each step is one transaction of the module `Trips`. No step writes into the tables of another module, and no module reads the tables of another one. What another module needs, it asks through an interface of `Taxi.Shared` or hears through the outbox.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form. Until PLAN-18 nothing ends a search and nothing accepts a trip. Until PLAN-20 no code is right. Until PLAN-21 the planned metres count. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. Every pair of a state, a step and an actor has a test (N-31). Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every code of an error and every reason has its text in Arabic and in English.
13. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. The Domain of a module knows no database and no web. A module knows another one only through `Taxi.Shared`. Only the module `Catalog` asks a map service, and this plan asks none.
14. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust what you remember of an interface, and do not trust a fact of PLAN-16 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of the local development database. A test that needs a key or a password makes it when it runs. If a secret was pushed, stop and tell the owner.
16. **No host and no device.** The test environment of the owner is not yours in this plan: no command goes to a host, nothing is released, and its address is asked nothing. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the container of the development database, and to start one more database for P-2. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. Nothing else.
20. **Git.** Work on the branch `plan-16-trip-request-state-machine`, created from the newest `origin/main`. Commit after every step with the message `plan-16: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green run. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-16 §3 and §7, and record the decision. Do not ask him for a host, a phone, or an answer of the company.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

This ends one part and never the run:

- P-17 counts fewer free ports than AC-16-x asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan16-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the tools really do, in the progress log |
| P-3 | The ground: the settings, the codes, the events, the interfaces, a request that is sent twice | what every later step takes |
| P-4 | The machine | the states, the steps and the one function, without a database |
| P-5 | The tables | the trips and the trip events, and what the database refuses |
| P-6 | The request and the reading | `POST /trips`, and the two paths that read |
| P-7 | A driver for a trip, or none | the interface of the dispatch, `IOpenTrips`, `ICatalogUse` |
| P-8 | The steps of the driver | the newest place, `Arrive`, `Start`, `End` |
| P-9 | The cash and the payment | `Complete`, and the first table of the module `Payments` |
| P-10 | The cancellation and the report | `Cancel`, `GiveBack`, and a rider who does not come |
| P-11 | What staff do | the three acts, with their entries |
| P-12 | A payment that nobody confirms | the round, once for a trip |
| P-13 | What the others hear | the ten events and `TripStatusChanged` |
| P-14 | The descriptions and the client | the files that are written anew |
| P-15 | Races, logs, and what must not have changed | the tests of AC-16-t and AC-16-u, the comparisons |
| P-16 | Guide, specification, decisions, questions | the documents of PLAN-16 §4 |
| P-17 | Pipeline, request and green checks | every job green, and the ports |
| P-18 | Final report and merge | `reports/plan16-final-report.md`, the merge |

### P-0 Preflight, resume

1. If `reports/plan16-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-16` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-16`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-16 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-02`, `Q-03`, `Q-04` or `Q-33`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `aeb678e` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan16-progress.md` with the start time, what you found for AC-16-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-16-trip-request-state-machine`.
2. Commit `docs/plans/PLAN-16-trip-request-state-machine.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-16 plan and prompt`. Record its hash for AC-16-b.

### P-2 First try

Before anything is built on them, try these in scratch folders outside the repository (AC-16-c). Every container, file and database of this step ends with the step.

1. **The ports.** Read in the guide how the ports of the tests are counted. Run the stage `server` and count the free ports at its end. This is the number before the plan.
2. **A change on a condition.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: a table like the one of the trips, with a state and a row version. Change a row through a context like the one of a module, on the condition of its state and its version. Let two changes meet 1,000 times: what does the loser get from the base of the context, and how does a module turn that into a code of its own?
3. **Two guards of the database.** An index that lets a driver hold one trip in the four states of PLAN-16 §3.2, with the names of the states as texts, and one that lets an estimate stand once. What does the context throw when an index refuses, and how do you tell that from another failure?
4. **A database that refuses** (PLAN-16 §7 item 9). Read how the audit log is kept from a change. Try the same for a table that may be changed and never deleted from, and for one that may be neither. Read how the databases of the tests are made, emptied and removed, and whether a refusal stands in their way.
5. **One rider after the other.** Read how the estimate lets the requests of one rider wait for each other. Send 20 requests of one rider at one moment against a scratch table with a limit of one.
6. **A request that is sent twice** (PLAN-16 §7 item 4). A scratch table for a key with its answer, written in the transaction of a change. Send two requests with one key at the same moment, and the same key with another body. Decide what "the same body" is.
7. **Two modules.** Read how each module has a context and a transaction of its own, how a handler with an inbox drops a second delivery, and what happens to an event whose handler fails.
8. **The channel.** Read how a message is stored with a change and how a test opens a connection of a rider and of a driver. Send two messages about one trip in two saves, and see their order.
9. **The newest point** (PLAN-16 §7 item 7). Against a table like the one of the points: the question for the newest point of a driver that arrived in the last 60 seconds and is no mock, and the plan that the database makes for it with many points.
10. **An answer with a new fact.** Read how an error carries the time to wait and the attempts that are left, and what the host writes of them. Try a fact for whole metres.
11. **The path and the client.** In a scratch copy of the repository, add a `POST` that needs the header of PLAN-16 §3.6, an answer with a list, and a value that is one of nine names. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in the files. Do the same for an event of the channel.
12. **Work that runs by itself.** Read how the removal of old estimates runs, how a test runs one round, and how two servers are kept from doing a thing twice.
13. Write all of it into the progress log: what each try showed, and which fact of PLAN-16 §2 was wrong. Remove the database and the scratch folders.

### P-3 The ground: the settings, the codes, the events, the interfaces, a request that is sent twice

1. Declare the six settings of PLAN-16 §3.16, as the guide says for a setting, with their limits in `06-settings.md`. `cfg.trip.cancel_fee` stays undeclared.
2. The six codes of PLAN-16 §3.16, as the guide says for an error code, with their texts in both languages (PLAN-16 §7 item 13). Teach the answer of an error the metres of `trips.not_at_pickup`. The time to wait is there already.
3. The records of the ten events of PLAN-16 §3.15 in `Taxi.Shared/Trips`, and the interfaces of PLAN-16 §3.8, PLAN-16 §3.9 and PLAN-16 §3.13 in the shape that you choose now (PLAN-16 §7 item 3). A record of an event holds identifiers, states, codes and amounts, and nothing of rule 7.
4. The store of PLAN-16 §3.6, as P-2 found it, where a later module can take it: the header, the key of an account and a path, the answer in the transaction of the change, and the round that removes old answers (PLAN-16 §7 item 10). A test server does not start that round by itself.
5. Tests of the store by itself, with a path that lives in the tests alone: a missing header, a text that is no UUID, the first answer again, another body, another account with the same key, two requests at one moment, a refusal that is not kept, and the removal after the hours of the setting, with a moved clock. With P-6 and P-9 this is AC-16-f.

### P-4 The machine

1. In the Domain of the module `Trips`: the nine states with what PLAN-16 §3.2 says of each, the nine steps, who may take each, and the one function that decides (PLAN-16 §7 item 2). It knows no database.
2. The table of the callers in PLAN-16 §3.3, with its four answers in their order.
3. Tests without a database: every pair of a state, a step and an actor. Each row of the table passes and gives its next state, and each other pair is refused with its code. Read the pairs from the two tables, so that a new state without a test fails.
4. A check of the code, where the architecture tests stand: nothing outside the one function sets the state of a trip. See it fail once with a second place.
5. This is AC-16-d.

### P-5 The tables

1. The trip with what PLAN-16 §3.1 keeps, and the trip event of PLAN-16 §3.4, as the guide says for a table (PLAN-16 §7 item 1). Decide how the brief state `Requested` is saved, and how the trip number is given (PLAN-16 §7 item 16).
2. The two guards of P-2: one trip for a driver, and one trip for an estimate.
3. The store that changes a trip on the condition of its state and its row version, and writes the trip event in the same save. The loser of a race gets `trips.invalid_transition`.
4. What the database refuses: the deletion of a trip, and a change and a deletion of a trip event (PLAN-16 §7 item 9).
5. The migration and its script.
6. Tests that ask the database itself, beside the context: a deletion of a trip, a change of a trip event and a deletion of one are refused. With the payment of P-9 this is AC-16-s.

### P-6 The request and the reading

1. `POST /trips`, as the guide says for an endpoint and for a path of riders. Decide the names of its body, of its answer and of its operation (PLAN-16 §7 item 5). The rider comes from the session, and never from the body.
2. The eight checks of PLAN-16 §3.5 in their order, with the turn of one rider after the other (PLAN-16 §7 item 6). For the eighth check, only the module `Catalog` may throw its code: decide how its refusal reaches the caller (PLAN-16 §7 item 11).
3. The trip with its copies, the creation and `StartSearch` in one transaction, and the answer 201.
4. `GET /trips/{id}` and `GET /trips/current`, with one answer for a rider and one for a driver, as the table of PLAN-16 §3.7 says.
5. Tests of the request, with the played route service of the estimates and a moved clock:
   - a request that passes: the state, the two rows of the trip events, the event of the outbox, and every copy of PLAN-16 §3.1, also after the service type, the fare rule and the settings changed;
   - each refusal of the table, in the order of the table: a request that fails two checks gets the refusal of the first;
   - a trip in `Accepted` and a second request (F-05/AC-5), and the same with the setting at 2;
   - 10 trips in an hour and the next one, with its time to wait, and one more after the hour (F-05/AC-9). A refused request in between does not count;
   - an estimate of 11 minutes ago (F-04/AC-5), the estimate of another rider (F-04/AC-8), a type that was switched off since (F-02/AC-5), an estimate after its removal, and an estimate that started a trip already;
   - a zone that was switched off after the estimate (F-05/AC-7);
   - the same request twice with one key (F-05/AC-6), and a driver, a rider who has not finished the registration, and nobody.

   This is AC-16-e.
6. Tests of the reading: each row of the table in PLAN-16 §3.7 for the rider and for the driver, in each state where it differs, another rider and another driver who find nothing, the name of the service type in both languages, and the list of the open trips with none, one and two. This is AC-16-g.

### P-7 A driver for a trip, or none

1. The interface of PLAN-16 §3.8 in the module `Trips`: what a search needs, `Accept` and `EndSearch`, each through the one function.
2. `Accept` takes what PLAN-16 §3.1 keeps of the vehicle from `IVehicles`. Decide whether it asks more of a vehicle than that it exists (PLAN-16 §7 item 16).
3. `IOpenTrips` from the trips, registered so that the module `Identity` gets it.
4. `ICatalogUse` for a service type that a trip names and for a vehicle that a trip or a trip event names, with its sentence in both languages.
5. Tests: each answer of the table in PLAN-16 §3.8, a driver with a trip who is asked to take a second one, a trip that its driver gave back and that the same driver would take again, an unknown trip, and what a search needs before and after a `GiveBack`, with its time from zero. This is AC-16-h.
6. Tests: `IOpenTrips` for a rider and for a driver in each of the nine states. A driver with a trip who signs in on a second device, as the module `Identity` treats it. A service type and a vehicle of a trip that staff would delete, with the sentence on the page of the refusal (F-15/AC-3). This is AC-16-r.

### P-8 The steps of the driver

1. The question of PLAN-16 §3.9 in `Taxi.Shared/Tracking`, answered by the module `Tracking` from its stored points (PLAN-16 §7 item 7). It gives a place to the module `Trips` alone, and writes none into a log.
2. `Arrive`: the place, the radius that the trip keeps, and the refusal with its metres.
3. `Start`: the state, then the question about the code inside the module, which says "no" (PLAN-16 §7 item 8). A test plays a code in the tests alone.
4. `End`: the seconds and the metres that count, the method `Planned`, and the final fare of `IFares` with its five parts.
5. Tests of `Arrive`, with points that the test sends as the driver app does: 100 metres from the pickup point (F-08/AC-4), 400 metres with the metres in the answer (F-08/AC-5), a point of two minutes ago, no point at all, a mock point that is near, and a radius that staff changed after the request. This is AC-16-i.
6. Tests of `Start`: a code in `Accepted`, also the right one of a test (C-05/AC-3), a wrong code in `Arrived`, the server as it runs without a test, where no code is right, and a played code that starts the trip. No answer and no line of the log holds a code. This is AC-16-j.
7. Tests of `End`, with a moved clock and the test rule of F-04: a planned route of 10 km and a ride of 20 minutes give 400, with five parts that add up. A new version that came into force during the ride changes nothing (C-08/AC-3). A second `End` is refused, and no path and no interface changes the final fare (C-15/AC-7). This is AC-16-k.

### P-9 The cash and the payment

1. `POST /trips/{id}/cash-payment` with the rules of PLAN-16 §3.10 and the header of PLAN-16 §3.6, then `Complete`.
2. In the module `Payments`: its database context, the payment of PLAN-16 §3.10 with its table, and the handler of `trips.trip.completed.v1` with an inbox (PLAN-16 §7 item 11). The database refuses a change and a deletion of a payment.
3. The migration of the module and its script.
4. Tests: a final fare of 380 and 380 received (F-09/AC-1), 300 with a reason and 80 uncollected (F-09/AC-2), 300 without a reason (F-09/AC-3), 381, an amount with three decimals, another currency, the same confirmation twice with one key (F-09/AC-4), the rider of the trip who confirms (F-09/AC-6), and a trip that is not in `AwaitingPayment`. The event is delivered twice, and one payment stands. This is AC-16-l, and it ends AC-16-f and AC-16-s.

### P-10 The cancellation and the report

1. `POST /trips/{id}/cancel` for the rider and for the driver, as the table of PLAN-16 §3.11 says, with the fourteen reasons and their texts in both languages.
2. `GiveBack`: the driver and the vehicle leave, the search begins again, and the driver can never take this trip again.
3. `POST /trips/{id}/no-show` with the rules of PLAN-16 §3.12.
4. Tests of the cancellation: every cell of the table for the rider and for the driver, each of their nine reasons, a reason of another actor, each `…_other` without a text, a text of 201 characters, a driver who gives a trip back and is free at once while the rider reads `Searching` (F-08/AC-6), and a trip that a rider cancelled, which its driver still reads. This is AC-16-m, with the cells of staff in P-11.
5. Tests of the report, with a moved clock: one second before the wait with the seconds that are left, one second after it, a second report, a report in `Accepted`, a wait that staff changed after the request, and a `GiveBack` after a report. This is AC-16-n.

### P-11 What staff do

1. The interface of PLAN-16 §3.13 in the module `Trips`, with an `Actor` in each act and the permission in its first line.
2. The trip event names the staff member, and the driver too for the two acts of help. Each act writes its entry, as the guide says for an audit entry.
3. Tests, for each of the five roles: who may cancel and who may help. The cells of staff in the table of PLAN-16 §3.11, with the five reasons. A trip in `Accepted` that a supervisor cancels for safety (F-16/AC-11 at the interface). A trip that a supervisor ends for its driver, and whose cash he confirms. An act without its reason. The entries hold no place. This is AC-16-o, and it ends AC-16-m.

### P-12 A payment that nobody confirms

1. The round of PLAN-16 §3.14, as the guide says for work that runs by itself (PLAN-16 §7 item 10). A test server does not start it.
2. Tests with a moved clock: a trip of 14 minutes in `AwaitingPayment` and one of 16 (F-09/AC-5 at the event), two rounds at the same moment, a round on a new server, minutes that staff changed after the request, and a trip that was completed in time. This is AC-16-p.

### P-13 What the others hear

1. Register `TripStatusChanged`, as the guide says for an event of the realtime channel, and send it with the change of each step to whom PLAN-16 §3.15 names.
2. Tests of the outbox: after each of the nine steps, after a report and after the round, one event with its name, its ordering key, its sequence, and exactly the fields of the table. Read the stored body as a text: it holds no place and no text of a reason.
3. Tests of the channel, with a rider and two drivers connected: a whole trip from the request to the cash, a `GiveBack` with a second driver, and a `Cancel`. Each receiver gets what the plan names, in the order of the steps, and nobody else gets anything. This is AC-16-q.

### P-14 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has nine new operations with what they take and give, and no other change. The description of the channel has one new event. The client has their methods, and nothing that a screen needs is written by hand. If a tool cannot write one of these bodies or answers, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-16-v.

### P-15 Races, logs, and what must not have changed

1. Tests of races, 100 times each, through the paths and the interfaces of one server: a `Cancel` of the rider against an `Accept`, two `End` for one trip, two confirmations of the cash with two keys, two requests of one rider with two keys while the setting is 1, and two trips that would take the same driver. Each time one wins, the other gets its refusal, and the rows, the events and the payments are those of one. Share servers as P-2 found best (PLAN-16 §7 item 14). This is AC-16-t.
2. A test runs a whole trip, a cancellation with a text and a lower amount with a reason, with coordinates and texts that it can find again. It also runs an act of staff with a reason. Then it reads the log of the server, the bodies of the outbox, the audit entries and the answers of the errors. None of the coordinates and none of the codes of a trip is there. The text of the rider and the one of the driver are in none of them, and the reason of staff is in its audit entry alone. This is AC-16-u.
3. Look at `git diff --stat` against `main`: no page, no screen, nothing under `deploy/`, neither the list of the permissions nor the roles, and in the module `Catalog` only what the eighth check needs. Run `python tools/db.py check`: new migrations stand in three modules alone, and they add (PLAN-16 §7 item 15). This is AC-16-w.

### P-16 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 7, a step of a trip from its own module and from another one, a request that is sent twice, the newest place of a driver, what another module hears and asks of a trip, and a table that the database keeps from a change. The new files in the map of the repository, and the messages of the new checks in the table of the failures.
2. **`docs/spec/`:** the words of PLAN-16 §3.18 in `01-glossary.md`. In `05-trip-lifecycle.md`: the steps as they are built, and what PLAN-18, PLAN-20 and PLAN-21 complete. In `02-conventions.md`: section 1 with the paths of the group, section 2 with what `TripStatusChanged` holds, section 3 with the ten events, section 5 with the three new codes, section 7 with what PLAN-16 §3.6 adds, and section 13 with the places of a trip. In `06-settings.md`: the limits of the six settings. In F-05, F-08 and F-09: the paths, the limits, and what the later plans of each complete. In F-02, F-04, F-15, C-05, C-08 and C-15: the criteria that this plan closes or serves. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-16 §7, with the limits that moved (PLAN-16 §7 item 12), and these points of PLAN-16 §3: the trip number, one trip for an estimate, the order of the checks of a request, what a kept answer is, the four answers to a caller, the seams for the dispatch, for the code and for the distance, the payment from the event, the report as a row of the trip events, and what no event holds.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether the trip number may show how many trips the company has: `Team`, before PLAN-24. The default: a number that grows;
   - whether a request that is refused counts for the limit of a rider: `Team`, before PLAN-41. The default: only a trip that was created counts;
   - how old the newest place of a driver may be for `Arrive`, and whether a mock point counts: `Team`, before PLAN-29. The default: 60 seconds, and no;
   - whether `Accept` checks that the vehicle is switched on and of the service type of the trip: `Team`, before PLAN-18. The default: the dispatch checks it;
   - whether the reason of a lower amount is a free text or one of a list: `Team`, before PLAN-30. The default: a text;
   - whether a kept answer may hold the places of a trip for the hours of its setting: `Team`, before PLAN-40. The default: yes, and it goes with the answer;
   - whether something limits a driver who gives trips back often: `Team`, before PLAN-36. The default: nothing does, and a report shows it.

   Leave `Q-02`, `Q-03`, `Q-04`, `Q-30`, `Q-33` and `Q-116` open with their defaults, and write at each that PLAN-16 built on it. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-16-y.

### P-17 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This is AC-16-x.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
5. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
6. If a job took more than 12 minutes, say so in the final report.

### P-18 Final report and merge

1. Write `reports/plan16-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test;
   - what exists: the trip, the machine, the paths, the interfaces, the payment, and the tests by kind;
   - the table AC-16-a … AC-16-z with Pass or Fail, and its evidence;
   - the criteria of F-05, F-08 and F-09, and those of F-02, F-04, F-15, C-05, C-08 and C-15 that this plan touches, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-16 §7, each in one line, with their numbers in the register;
   - where you left PLAN-16 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-16 §2 was wrong;
   - the ports: the number before the plan and at its end;
   - the new questions, each with its owner and its plan, and the questions of the company that are still open;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-17, the question about the newest place and who asks it; for PLAN-18, the interface of the dispatch with its answers, the two events that begin a search, the mode and the drivers that a trip keeps, and the store for a request that is sent twice; for PLAN-19, the ten events with their fields, and that a reason travels as a code; for PLAN-20, the question about the code inside the module, where a code begins and ends, the trip number, and what an invoice finds on a trip and on a payment; for PLAN-21, where the metres of `End` come from and how a method is stored; for PLAN-24, PLAN-25 and PLAN-28 to PLAN-30, the nine operations with their answers and their failures, and the methods of the client; for PLAN-32, the interface of staff and the trip events as a line of time; for PLAN-35, the table of the payments; for PLAN-41, the limits of a rider; for PLAN-43, what a request and a step ask of the database;
   - readiness for PLAN-17, PLAN-18 and the plans after them, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers and the scratch folders.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-16-z.

## 6. Done means

- AC-16-a … AC-16-z of PLAN-16 §5 all pass, each with its evidence in the final report. AC-16-x may fail only as section 4 says, and then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or holds a secret.
- No page and no screen changed, no permission, no role, and nothing under `deploy/`. The description of the interface has nine new operations, and the one of the channel one new event.
- Only one function sets the state of a trip, and no step writes into two modules.
- No place and no code of a trip stands in a log, in an event or in an audit entry, and the text of a reason stands only where PLAN-16 §3.4 says.
- No dispatch, no trip code, no measured distance and no notification was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل جواب الشركة عن الأسئلة Q-02 و Q-03 و Q-04 و Q-33، أو «لا شيء الآن»>

- ما أُنجز: <الرحلة بحالاتها التسع، وطلبها، وإلغاؤها، ونقدها، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- ما لا يعمل بعد خارج الاختبارات: <لا شيء يبحث عن سائق قبل PLAN-18، ولا تبدأ رحلة قبل رمز الرحلة في PLAN-20، والمسافة الفعلية في PLAN-21>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-05 و F-08 و F-09: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم تجب عنه الشركة: <رسم الإلغاء، وأسباب الإلغاء، وانتظار الزبون الغائب، ومساعدة الموظفين>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- بيئة الاختبار على الخادم: <لم تُمسّ، وما يلزم لتصلها هذه النسخة>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-17 و PLAN-18 وما بعدهما، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan16-final-report.md
```
