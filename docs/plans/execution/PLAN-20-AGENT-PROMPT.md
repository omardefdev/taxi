# PLAN-20 agent prompt — The trip code, the invoice and the rating

You are the implementation agent for **PLAN-20** of the taxi system. Execute this prompt completely in this session.

This plan gives a trip its second half at the server: a code that the rider gets by SMS and the driver types, an invoice with a number of its own, a list of the past trips for both parties, and a rating with the average of the driver. It builds no screen of an app and no page of the panel. After the merge you bring the test environment of the owner to this state and run one whole trip there.

## 1. Situation

- `main` equals `origin/main` at `2c13bfb`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has six plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, and the notifications. Gate G0 is open by the decision D-259 of the owner.
- **A trip ends at the pickup point today,** because `NoTripCodes` calls every code wrong. Outside the tests no ride has ever started, no trip is completed anywhere, and no person has had a real trip.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. Since 2026-12-29 it runs `2c13bfb63bf9`. **You bring it to the merge of this plan in P-21, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- Two questions of the company come before this plan and are open: `Q-08` with the criteria of a rating, and `Q-32` with the length of a code, its attempts and the help from staff. This plan builds on their defaults. Do not wait for an answer.
- Later plans stand on this one: the screens of the rider (PLAN-25 and PLAN-26) and of the driver (PLAN-29 and PLAN-30), the pages of staff (PLAN-32 and PLAN-33), the measured distance (PLAN-21) and the provider of SMS (PLAN-37). You build none of them.
- This plan adds three operations for the apps, new members to the answer of a trip, one event of the channel, one reason of an alert, one error code, two acts of staff, one command of the server and one trial.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-19 one run of the stage `server`, with its two cultures, left 15,722 of them free.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it, except the folder that P-0 names.
- Each run of the pipeline on a request uses about 31 minutes of the owner's account. Its longest job took 13:07 in PLAN-19, and the pipeline stops a job `server` after 20 minutes. Do not raise that limit. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-20-trip-code-invoice-rating.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 6 the first sign-in of an app, the signing key and the keys of the panel. In section 7 a table and its migration, a table that the database keeps from a change, an event of the realtime channel, an error code, a setting, a path for riders or for drivers, a request that is sent twice, a step of a trip in its three parts, an acceptance across two modules, work that runs by itself, a permission, an audit entry, a kind of notification, the text of a notification, a list with a cursor, an SMS and an endpoint. Sections 8 and 9. Section 11, whole.
3. `reports/plan19-final-report.md` and `reports/plan16-final-report.md`, whole. In `reports/plan18-final-report.md` what it tells PLAN-20. For P-21: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «وحدات الخادم», «نموذج البيانات», and the parts about the life of a trip and about the requirements of the license. In `docs/plans/ROADMAP.md`: the rows that PLAN-20 §2 names.
5. `docs/spec/capabilities/C-05-trip-code.md`, `docs/spec/features/F-10-trip-history.md` and `docs/spec/features/F-11-driver-rating.md`, whole. `docs/spec/05-trip-lifecycle.md`, whole. In F-05, F-08, F-09, F-12 and F-16, and in the capabilities C-10, C-14, C-15 and C-16, every line about a code, an invoice, a rating, a name or the past trips.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 5, 7, 9, 13 and 18. `04-roles-permissions.md`: RL-1 to RL-8, and the permissions of the module `Trips`. `06-settings.md` with its rules and its limits. `07-notifications.md` with its rules and the rows of the first release. In `08-screens.md` S-R-09, S-R-11, S-R-12, S-D-07, S-D-11 and S-A-05. In `09-non-functional.md` N-02, N-08, N-28 and N-30. In `10-compliance.md` R-07.
7. In `docs/spec/11-open-questions.md`: `Q-08`, `Q-32`, `Q-36`, `Q-43`, `Q-126`, `Q-131` and `Q-132`.
8. In `docs/DECISIONS.md`: D-080, D-100, D-108, D-259, D-333 to D-368, D-429, and D-441 to D-483.
9. The code. `src/Taxi.Modules.Trips` and `src/Taxi.Modules.Payments`, whole. In `src/Taxi.Modules.Messaging`: the SMS with its test provider and its page, the kinds, the texts, the handlers of the events of a trip, the alerts, and the round with its signal. In `src/Taxi.Modules.Identity`: the names, the contacts, the key ring of the panel, how the second step of staff is encrypted, and the attempts of a verification code. In `src/Taxi.Modules.Dispatch`: the answers to an offer. In `src/Taxi.Modules.Admin`: the page of the notification texts. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the commands, the errors and the rules about a caller.
10. The tests in `tests/Taxi.IntegrationTests/Trips`, `Messaging`, `Dispatch`, `Identity`, `Staff`, `Settings`, `Requests`, `Database` and `Support`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`.
11. `tools/live_trial.py`, `tools/deploy_trial.py`, `packages/core/tool`, `packages/core/lib/src/testing`, `deploy/tests/stage.py`, `deploy/host/host.py` and `tools/tests/test_deploy_host.py`. `tools/maps.py` in `start` and `stop`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`. For P-21: `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-20, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-20 §6 lists what waits for later plans. You work in the module `Trips`. In the modules `Identity` and `Messaging`, in the host and in the tools you add what PLAN-20 §3 and PLAN-20 §4 name, and nothing else. Of the apps, only the client that is written from the descriptions, the helpers of the trials and the new trial change. No screen, no page, no permission and no role is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and the amounts of an invoice are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-20)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No SMS of this plan reached a phone, because the test provider sends nothing. No app shows a code, an invoice or a rating. The final fare counts the planned distance. What the trial shows holds for one trip at one server, and what P-21 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-20 §3.18 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **A code opens a ride.** No code stands in a log, in the text of an error, in an event, in a message of the channel, in a push, in a kept answer or in an audit entry, and no table holds one that somebody can read. The driver never gets it from the server, in no form and in no answer. No name and no comment stands in a log, in an event, in a message or in an audit entry, and no place beside the one that `DriverLocationUpdated` holds. A type that holds one of these is a class and no record. The data of a test are invented.
8. **No step waits for somebody outside.** The SMS goes out after the transaction, beside the request. What a name or an SMS lacks never makes a step fail. A handler that meets something new must not fail, because it would hold back every later event of its trip: so the module `Messaging` knows a new reason before the first event has it.
9. **One module, one transaction.** No transaction spans two modules, and none stays open while another module or a provider is asked. Every step takes its locks in one order. What two servers may do at one moment is decided by the database, and a test lets them meet.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no page that shows a code, no measured distance, no real SMS, no rating by a driver, no average for the driver himself. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock and with digits of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. A test chooses the digits of a code, so that no result hangs on chance, and it looks for a code as a whole word. A server of the tests starts no round by itself, and a test runs it. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, and a number has the same digits in both. A code, a number and a moment travel in one form whatever the culture is.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. The Domain of a module knows no database, no key ring and no web. A module knows another one only through `Taxi.Shared`. Only `Messaging` hands over an SMS, and every other module sends one through `ISmsSender` alone. `Trip.Take` stays the only place that sets the state of a trip.
14. **Tools of others.** This plan needs no new package, no new library and no new image. The key ring is the one that the framework has already. Do not trust a fact of PLAN-20 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-21 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-21 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database for P-2, the containers of the stage and the map services, and to remove the folder of P-0. A port that you open listens on the loopback of the computer alone. Put every copy and every scratch file of this plan into one folder outside the repository, `C:\taxi-plan20`, and remove it at the end. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. In P-21 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-20-trip-code-invoice-rating`, created from the newest `origin/main`. Commit after every step with the message `plan-20: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-20 §3 and §7, and record the decision. Do not ask him for a phone, for a provider or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- P-15 finds no live build of the maps on this computer, or the map services do not start for a cause that this plan did not make. Write exactly what failed, go on with the plan, and say it in the first line of your final reply. AC-20-t then fails, and the trial at the test environment is the first one.
- P-19 counts fewer free ports than AC-20-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-21 meets a stop of PLAN-20 §3.16, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-20-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan20-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the code and the database really do, in the progress log |
| P-3 | The ground: settings, tables, guards | what every later step takes |
| P-4 | First names | one rule, and a driver whose first name the trip keeps |
| P-5 | A code is made and ends | digits, encryption, no two the same |
| P-6 | The driver types it | attempts, the lock, the alert |
| P-7 | The SMS of a code | the kind with its text, once for each code, after the transaction |
| P-8 | What staff do | two acts, two audit entries, `TripCodeRenewed` |
| P-9 | The answer of a trip | who sees what in which state |
| P-10 | The invoice | the number without a gap, and its path |
| P-11 | The trip history | one path, two readers |
| P-12 | The rating and the average | one path, and the average beside the first name of a driver |
| P-13 | At one moment, restarts and two servers | nothing lost, nothing twice, no deadlock |
| P-14 | The descriptions and the client | the files that are written anew |
| P-15 | The trial of a whole trip | the command, the three readers, the whole way at a running server |
| P-16 | Logs, and what must not have changed | the test of AC-20-u, the version of before, the comparisons |
| P-17 | The tools and the stage `deploy` | the command on a host, the image |
| P-18 | Guide, specification, decisions, questions | the documents of PLAN-20 §4 |
| P-19 | Pipeline, request and green checks | every job green, and the ports |
| P-20 | Final report and merge | `reports/plan20-final-report.md`, the merge |
| P-21 | The test environment of the owner | the merge runs there with one whole trip, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan20-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-20` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-20`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-20 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-08` or `Q-32`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `2c13bfb` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything. When one test alone fails and passes at a second run of its stage, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. PLAN-19 left the folder `C:\taxi-plan19` on this computer, about 14 MB of scratch scripts, logs and drafts, which its report calls useless. When it is there, look that it holds nothing else and that nobody changed it since that plan, and remove it. Touch no other folder. When you may not remove it, leave it, and put the command into your final reply.
9. Create `reports/plan20-progress.md` with the start time, what you found for AC-20-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-20-trip-code-invoice-rating`.
2. Commit `docs/plans/PLAN-20-trip-code-invoice-rating.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-20 plan and prompt`. Record its hash for AC-20-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder outside the repository (AC-20-b). Every container, file and database of this step ends with the step.

1. **The ports and the time.** Read in the guide how the ports of the tests are counted. Run the stage `server`, and count the free ports and the seconds at its end. These are the numbers before the plan.
2. **The key ring.** In a server of the tests: encrypt a text of four digits with the data protection of the framework, under a purpose that names the trip, and open it again. How long is the result, and how long do 1,000 openings take? What happens in a second server on the same database, in one with another key of the panel, and when nobody has opened the panel before?
3. **A code that nobody else has.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: 1,000 kept codes, and 50 acceptances at one moment that choose one after the other. Does each find a free code, how long does the last one wait, and what does a transaction hold while it waits? Compare it with your other ideas, and write down why you take one.
4. **The order of the locks.** A start with a code, a cancellation, a driver who gives the trip back, a new code of staff, an acceptance and a completion each touch the trip, and some touch its code or a turn that all trips share. In which order can all of them take these, so that none waits for ever? Let 1,000 pairs meet in the wrong order first, and count what PostgreSQL ends with `40P01`.
5. **An attempt that survives its refusal.** `Trip.Take` throws, and the transaction goes back. How is a wrong attempt stored all the same, while a right code and its step stay one transaction? Send 100 wrong codes at one moment: how many are compared?
6. **Numbers without a gap.** 100 completions at one moment through the path with its kept answer, one in between that is refused, one that throws after its number was taken, and one that is tried again inside its transaction because of a note. What are the numbers, and how long does the last one wait?
7. **An ended trip that never changes.** With a trigger that refuses a change of such a trip, run the stage `server` once: which code of today changes a trip after its end?
8. **The history.** In the same database a million trips of 10,000 riders and 1,000 drivers, with some that were given back: the newest 20 of a rider, the next 20 after a cursor, and the same for a driver with both of his sources. The plans and the times, and the indexes that they need.
9. **The average.** One driver with 20,000 ratings: how long does the mean take, with which index?
10. **The text of the SMS.** As a scratch function: how many signs and how many SMS does each text of `ntf.trip_code_rider` need, the one of today and the one of PLAN-20 §3.4, with a code of 4 and of 6 digits, with the names of PLAN-20 §3.6 and with plates of 6, 10 and 20 signs? One sign outside the small alphabet of the SMS makes the whole message shorter: 70 signs for one, 67 for each of several.
11. **The SMS after the transaction.** Read `NotificationWatch`, its signal and how a round takes a row. With a played provider that needs 10 seconds: how long do 50 acceptances take, and what becomes of a code whose server stopped before, while and after it handed the message over?
12. **The page `/dev/sms`.** Read the three places that find a code on it. Which of them takes the plate `123456` of a trip code for a verification code? What tells the two rows apart?
13. **First names.** The rule of PLAN-20 §3.6 on 40 invented names in both scripts, with marks of the vowels, joined forms, a hyphen, and names of one word.
14. **The descriptions and the client.** In a scratch copy of the repository: a number with one decimal, a list of criteria in a body and in an answer, a new value in an enumeration that the client has, and an event without data. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in the files. What does the client do with a value that it does not know?
15. **The way back.** The version at `2c13bfb`, from a scratch copy, on a database with new columns and guards as you plan them: a request, an acceptance, an arrival, a driver who gives the trip back, and a cancellation.
16. **What a trial of a trip needs.** Which records of the catalog, in which order, through which services? How soon does a published version of a fare rule count? Which live build of the maps is on this computer, and do both services answer after `python tools/maps.py start`?
17. Write all of it into the progress log: what each try showed, and which fact of PLAN-20 §2 was wrong. Remove the containers, the database and the scratch files.

### P-3 The ground: settings, tables, guards

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. The three settings of PLAN-20 §3.12 with their limits, as the guide says for a setting. A trip keeps the three values from its request on, beside the ones that it keeps already.
3. The tables and columns (PLAN-20 §7 item 1), as the guide says for a table: a code with its trip, when it was made, who issued it, its attempts, when it ended, and what became of its SMS. The number of an invoice. The first name of the driver. What the trip notes of a locked code and of a new one. A rating with who rated, its stars, its criteria and its comment. **Every new column of an old table has a default in the database or may be empty** (PLAN-20 §3.13).
4. The guards of PLAN-20 §3.13, as the guide says for a table that the database keeps from a change, with the way back in `Down`. An ended trip is a rule for each row and not for a statement.
5. The four criteria in `Taxi.Shared/Trips`, with their names in both languages (PLAN-20 §7 item 12), compared with F-11 by a test.
6. Run `python tools/db.py script` and read what it writes: the migrations add.
7. Tests: each limit at its edge. A change of each setting while a trip is open counts for the next trip. Each forbidden change, as the application is and after a `GRANT`, and every step of a trip still works. This is AC-20-c, and it begins AC-20-s.

### P-4 First names

1. The rule of PLAN-20 §3.6 in the `Domain` of the module `Identity`, without a server (PLAN-20 §7 item 6).
2. The question for the first name of one or of several accounts, in `Taxi.Shared/Identity` (PLAN-20 §7 item 7). It gives no number and no whole name. What the module `Messaging` asks of an account gets the first name too.
3. An acceptance asks for the first name of the driver before its transaction, as it asks for the vehicle, and the trip keeps it. A name that nobody knows makes no acceptance fail. It leaves the trip with `GiveBack`.
4. `ntf.trip_accepted_rider` names the driver by the first name, and a text leaves out one with more than 30 signs.
5. Tests: the names of P-2 with their results, under both cultures. A trip after its acceptance, after `GiveBack`, and with its second driver. A driver whose account was changed after the acceptance. The notification. This begins AC-20-k.

### P-5 A code is made and ends

1. The source of the digits stands behind an interface of the module, so that a test chooses them. The server takes them from the random numbers that the platform has for secrets.
2. The encryption with the key ring of the server, in the `Infrastructure` (PLAN-20 §7 item 2). The trip is a part of its purpose, so a value that somebody copies into the row of another trip does not open there.
3. In `TripSteps`, for every way to a step: an acceptance makes a code. `Start`, `Cancel` and `GiveBack` end it. A trip that reaches one of its three ends has no encrypted code any more. **The turn in which a code is chosen begins after everything else of the step.**
4. The one order of the locks that P-2 found, for every step, in one place of the code, with the reason beside it.
5. Tests: every way of PLAN-20 §3.1 in which a code begins and ends, with an acceptance through an offer and through an offer of staff. A code that begins with a zero. With digits that the test chooses: a taken code is passed over, and so is an earlier one of the same trip. 1,000 kept codes and 50 acceptances at one moment. The rows after each end. A copy of the tables, read without the key: no code. A held trip without a code, and one that another key wrote. This is AC-20-d, and it begins AC-20-h.

### P-6 The driver types it

1. **First the module `Messaging`:** the reason `CodeLocked` in both enumerations and its words in both languages (PLAN-20 §7 item 12), so that no handler ever meets a reason that it does not know.
2. `ITripCodes` gets what the driver typed, and says whether it is right, wrong with the attempts that are left, or locked. `NoTripCodes` goes. A text that can be no code of this trip is refused at its field before anything is compared.
3. The attempt that survives its refusal (PLAN-20 §7 item 3). The right code and the step stay one transaction.
4. The lock: the note on the trip, and `trips.trip.attention_needed.v1` once for a code, also for a held trip that has no readable one. The note goes with a new code and with `GiveBack`. `trips.code_locked` in the conventions and in the code, with its two texts (PLAN-20 §7 item 12). `trips.code_wrong` has `attemptsLeft`.
5. The tests of earlier plans that played a code get theirs from the source that they choose. None of them expects less than before.
6. Tests: the right code in both forms of the digits, with spaces, in `Accepted` and in `Arrived`. A letter, three digits, five digits and nothing. Four wrong ones and the right one. Five wrong ones and the right one, and then the report of a no-show and `GiveBack`. 100 wrong requests at one moment. The alert in both languages for the staff who may hear it, once, and the later events of the same trip. A setting with 3 attempts and one with a code of 6 digits. A held trip without a readable code: the first try tells the staff, and the second one does not. This is AC-20-e and AC-20-f.

### P-7 The SMS of a code

1. The kind `ntf.trip_code_rider` in `NotificationKinds`, at its place in the order of the specification, with its ways, its values and the Arabic text of PLAN-20 §3.4, and its row in `07-notifications.md`. It stands in no list. The page of the texts shows it by itself.
2. `ISmsSender` asks `cfg.messaging.sms_events` and says whether the message went to a provider, and a value that may be missing can be missing (PLAN-20 §7 item 5). The verification code goes out as before.
3. The round of the module `Trips` (PLAN-20 §7 item 4), with a signal right after the transaction: it takes a code whose SMS waits and that still counts, notes `Sending`, opens the code, asks for the number and the language of the rider, hands the message over, and notes the result. No transaction is open while somebody is asked. Its log says a kind, a state and the kind of a failure, and nothing else.
4. Tests: a whole trip from the request to the invoice with every notification on: one SMS, with the code that the rider reads in his trip, the first name and the plate, for an account in Arabic and for one in English. A driver without a name that is short enough. A setting without the kind: none goes out, and the state is `Impossible`. A provider that fails: `Failed`, one line in the log without a code and without a number, and the ride starts with the code of the trip. A provider that needs 10 seconds. A trip that is cancelled while its SMS waits: `Impossible`. The text of staff in place of the default. This is AC-20-i, and it begins AC-20-j.

### P-8 What staff do

1. The two acts of PLAN-20 §3.5 in `IStaffTrips` (PLAN-20 §7 item 7), with the permission in their first line and the entry of the audit log in the transaction of the act. The entry of a new code says whether the old one was locked, and holds no digit of either.
2. A new code of staff: the old one ends, the new one is chosen as in P-5, its SMS waits for the round, the note of the lock goes, and `TripCodeRenewed` goes to both apps with the change (PLAN-20 §7 item 13). An app that already shows the trip reads it again when it hears this.
3. Tests: each of the five roles, and a role with the permission alone. A trip that nobody knows, and each state in which there is nothing to read. A locked code and one that is not. The old code after a new one, and the new one with all its attempts (C-05/AC-9). An audit log that cannot be written: no code comes back, and the old one still counts. The reader of the audit log finds both entries by their name. A new code for a trip without one, and for one that no key opens. This is AC-20-g, and it ends AC-20-h.

### P-9 The answer of a trip

1. The new members of PLAN-20 §3.7, with the rules of PLAN-20 §3.3 and PLAN-20 §3.6 (PLAN-20 §7 item 8). One function decides what a reader sees in a state, and nothing else does. `GET /trips/current` and every step answer in the same way. What belongs to the invoice and to the rating comes with P-10 and P-12, and the table of the tests grows with it.
2. The names and the code are asked for only when the reader may see them.
3. Tests: a table of every state, for the rider and for the driver, with the members that are there and those that are null, and a stranger of each kind. The vehicle and the first name of the driver for the rider in each end of a trip. A rider whose account changed its name. The text of every answer: no phone number and no whole name. This ends AC-20-k. With a server that carries notifications and the channel: a whole trip, in which every answer, message and push for the driver is read for the code, as a whole word. This is AC-20-l.

### P-10 The invoice

1. The number in the step `Complete` (PLAN-20 §7 item 9): taken in its transaction, after the guards of the step, one completion after the other. It is saved together with the new state, because an ended trip takes no second change. A step that is tried again inside its transaction takes one number.
2. `GET /trips/{id}/invoice` with the members of PLAN-20 §3.8, for both parties. It reads the trip and nothing of the module `Payments`.
3. Tests: the amounts of F-10/AC-5, a rounding below zero, a lower received amount with its reason, a confirmation by staff, the invoice right after the completion while the module `Payments` still waits, and the same answer in both languages. A trip in every other state, a stranger, and a trip that nobody knows. The first invoice has the number 1. A refused amount, a completion that throws, one that a note met, and one request sent twice: no gap. This is AC-20-m, and with P-13 AC-20-n.

### P-11 The trip history

1. `GET /trips` with the shared form of a list with a cursor and the items of PLAN-20 §3.9 (PLAN-20 §7 item 10). For a driver the trips that he held at their end and the ones that he gave back come in one order, by their identifiers.
2. Tests: a rider with 45 past trips and an open one, in three parts, with a trip that ends between two questions. Each result for each reader. A driver who gave one trip back, was cancelled in another one and drove a third. Two trips given back of one rider. The places that are not there. `canBeRated` before the end of the window, after it, and after a rating. A wrong cursor and a wrong limit. A trip of another person by its identifier. The names of the service type in both languages. This is AC-20-o and AC-20-p.

### P-12 The rating and the average

1. `POST /trips/{id}/rating` with the checks of PLAN-20 §3.10 in their order (PLAN-20 §7 item 8). The answer is the trip with its rating.
2. The average for the rider (PLAN-20 §7 item 11), with one decimal, a half goes up, and null before the fifth rating.
3. Tests, with a moved clock: F-11/AC-1 to F-11/AC-6. 0, 1, 5 and 6 stars. A criterion twice, one that nobody knows, and all four left out. A comment with 500 and with 501 characters, with signs of HTML, with new lines, and one of spaces alone. The last moment of the window and the next one, and a window that staff changed while the trip was open. A second rating before and after the end of the window. The averages 4.6, 4.65 and one of five equal ratings. The next trip of another rider with this driver. Every answer to the driver after a rating: no star, no comment, no average, and no notification. This is AC-20-q and AC-20-r.

### P-13 At one moment, restarts and two servers

1. Races as in `TripRaceTests`, in which both sides meet each time, a hundred of each pair: the right code and a cancellation by the rider. The right code and a new code of staff. A wrong code that locks and `GiveBack`. A new code and `GiveBack`. Two starts with the right code. Two ratings of one trip. A completion by the driver and one by staff. Each side gets the answer that fits the order in which the two came, and the rows say the same as the answers. No pair ends in a deadlock.
2. 100 trips that are completed at one moment through their paths: 100 numbers without a gap (F-10/AC-7). This ends AC-20-n.
3. Restarts with a moved clock: a server that stops after an acceptance and before the SMS, one that stops while it hands the message over, and one that stops after it. Two servers run the round at the same moment, 100 times, and the played provider gets each code once. This ends AC-20-j.

### P-14 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has three new operations, the new members of a trip, the new types behind them, and no other change. The description of the channel has `TripCodeRenewed` and the reason `CodeLocked`. The client has them, and nothing that a screen needs is written by hand. If a tool cannot write one of them, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-20-v.

### P-15 The trial of a whole trip

1. The command `trial-catalog` of PLAN-20 §3.15 in `src/Taxi.Host` (PLAN-20 §7 item 14), through the services of the catalog and of the drivers: what is there stays, what is missing is made, what is switched off is switched on. With `off` it switches the three records of the trial off. It says from which moment the fare rule counts, and `Production` refuses it. Its name stands in the list of `deploy/host/host.py` and in the help of `tools/deploy.py`. Tests: the command twice, `off` twice, a zone that covers the pickup point already, a driver whom nobody knows, and an estimate of a rider before, between and after.
2. The three readers of `/dev/sms` look for a verification code in the rows of `ntf.otp_code` alone (PLAN-20 §7 item 15). The trial reads the trip code from the rows of its own kind.
3. The trial in `tools/live_trial.py` with the name `trip`, and its file in `packages/core/tool`, through the client of the apps: a rider and a driver sign in. The driver goes online with one place beside the pickup point. The rider asks for estimates until the service type of the trial has one, and requests the trip. The driver reads the card and accepts. The rider reads the code in his trip, and it is the one of the SMS. The driver sees no code and arrives. He sends a wrong code and has four attempts left, starts with the right one, ends the ride and confirms the cash. The rider reads the invoice, whose parts add up, rates the driver, and both find the trip in their history. Then the driver goes offline, and `trial-catalog off` runs, also when a step before it failed.
4. It runs on this computer with a server of its own and the map services, and with `--environment` against an environment, with numbers that this run made up. It prints no phone number, no code, no place and no token, as the other trials do.
5. Run `python tools/maps.py start`, then `python tools/live_trial.py trip` twice, then the usual three trials, then `python tools/maps.py stop`, unless the services ran before you came. Write the time of each into the progress log. This is AC-20-t.

### P-16 Logs, and what must not have changed

1. A test runs a whole trip, a locked code, both acts of staff, a trip that is given back, a rating with a comment, and every refusal of this plan, with a code, a name, a plate, places and a comment that it can find again. Then it reads the log of the server at its finest level, the bodies of the events and of the stored messages, the kept answers and the audit entries, as PLAN-20 §3.3 and PLAN-20 §3.10 say. This is AC-20-u.
2. The version at `2c13bfb` on a database of this branch, as in P-2: a request, an acceptance, an arrival, `GiveBack` and a cancellation work. A trip that it left in `Accepted` has a locked code for the new version, and staff open it. This ends AC-20-s.
3. Look at `git diff --stat` against `main`: no screen of an app, no page of the panel, neither the list of the permissions nor the roles, no state and no way between two states. Run `python tools/db.py check`: the new migrations add. With P-19 this is AC-20-w.

### P-17 The tools and the stage `deploy`

1. Run the tests of the tools: the commands of the server and the list on the host are the same, and `sign_in` in the stage finds its code beside a row of a trip code.
2. Run the stage `deploy`.
3. No rehearsal is needed, because nothing changes at an environment but one name in a list. When you changed more under `deploy/` than that, run `python tools/deploy.py rehearse` once, in a new copy of the repository in the folder of this plan, and write its times down.

### P-18 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 the new trial and the new command. In section 3 the new files. In section 6, at the keys of the panel, that they protect the codes of the open trips too, and what to do when they are lost. In section 7: the code of a trip from its making to its end with the order of the locks, `ITripCodes` as it is now, the SMS of a code beside the rule for the verification code, a first name for another module, the number of an invoice, the history with its two sources, a rating, and a new reason of an alert with what must come first. In section 8 the messages of the new checks, without the line about codes before PLAN-20. In section 11 the command, and what the page of the team shows.
2. **`docs/spec/`:** C-05, F-10 and F-11 as they are built, with their interfaces, their data and the criteria that later plans complete. `05-trip-lifecycle.md` with T-03, T-06 and T-08 in section 8, and what a lock is. In `02-conventions.md`: section 1 with the three paths and the new members, section 2 with `TripCodeRenewed` and `CodeLocked`, section 4 with the average, section 5 with `trips.code_locked` and `attemptsLeft`, and section 13 with the codes, the first names and the comments. RL-4 in `04-roles-permissions.md` with the completed trip. The limits in `06-settings.md`, and that the attempts count for a code and not for a trip. In `07-notifications.md` the text of the code, how it goes out, and the row for staff. The words of PLAN-20 §3.18 in `01-glossary.md`. In `10-compliance.md`, at R-07, what this plan built, without a change of a status. In F-05, F-08, F-09, F-12, F-16, C-14, C-15 and C-16 every line that waited for this plan. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-20 §7, with the limits that moved (PLAN-20 §7 item 16), and these points of PLAN-20 §3: a code that differs from every open and every earlier one, where it is kept encrypted and until when, the count that survives a refusal, the lock with its alert, the SMS after the transaction as the exception from D-080, no code in a message, a new code of staff at any time while it counts, the first name with its rule, what a rider sees of a completed trip, the invoice as a view with a number of its own, the ended trip that never changes, the trip that a driver gave back in his history, the average that is calculated and never stored, and the columns that a version of before can live with.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether the numbers of the invoices begin again each year or have a sign before them: `Team`, before PLAN-26. The default: one row of numbers from 1 on;
   - what else an invoice has to say, for example for the tax administration: `Team`, before PLAN-26. The default: what F-10/BR-7 lists;
   - whether a person gets a field of its own for the first name: `Team`, before PLAN-33. The default: no, the rule of this plan;
   - whether staff may issue a new code that is not locked, and with the permission that also reads one: `Team`, before PLAN-32. The default: yes to both;
   - how long the comment of a rating is kept, and whether staff may take one away: `Team`, before PLAN-40. The default: as long as the trip, and nobody does;
   - what a driver sees of a trip that he gave back: `Team`, before PLAN-30. The default: its number, both moments and the service type, and no place.

   Leave `Q-08` and `Q-32` open with their defaults, and write at both what PLAN-20 built on them. Write at `Q-131` that the kept answer of a completion now also holds the first name of the rider, at `Q-126` that the number of an invoice says as much as the number of a trip, and at `Q-43` that the apps show the name of the company beside the invoice. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-20-x.

### P-19 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-20-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan of the job `secrets` over the commits of this branch: the version that `ci.yml` names, checked by its hash, from the folder of this plan and never installed. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and that a host needs `setup` for the new command.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
7. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-20 Final report and merge

1. Write `reports/plan20-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test, and that no SMS reached a phone;
   - what exists: the codes, the attempts with the lock, the SMS, the two acts of staff, the first names, the new members of a trip, the invoice, the history, the rating with the average, the guards of the database, the trial with its command, and the tests by kind;
   - the table AC-20-a … AC-20-z with Pass or Fail, and its evidence;
   - the criteria of C-05, F-10 and F-11, and those of F-05, F-08, F-09, F-12, F-16, C-10, C-14, C-15 and C-16 that this plan touches, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-20 §7, each in one line, with their numbers in the register;
   - where you left PLAN-20 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-20 §2 was wrong;
   - the times: an acceptance with and without 1,000 open trips, from an acceptance to its SMS, a hundred completions at one moment, a part of the history among a million trips, and the average of a driver;
   - **the host of the owner:** that nothing went there before this file, what P-21 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the ports and the time of the stage `server`: before the plan and at its end;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now, how it is removed, and what became of the folder of PLAN-19;
   - what a later plan must know: for PLAN-21, that the final fare must stand before the trip is completed, and that an ended trip never changes; for PLAN-22 and PLAN-40, where a first name, a comment and a code stand, and what the guard refuses; for PLAN-25, the members `code`, `driver`, `rating` and `ratingOpenUntil`, `TripCodeRenewed`, `RateTrip`, and that `trips.already_rated` after a lost answer means that the rating is there; for PLAN-26, `ListTrips`, `GetInvoice` and the name of the company; for PLAN-29, `codeEntry`, `trips.code_wrong` and `trips.code_locked`; for PLAN-30, a trip that was given back; for PLAN-31 and PLAN-32, the note of a locked code on the trip, the two acts, the five states of the SMS, and where a rating stands; for PLAN-33 and PLAN-36, the average with the number of its ratings; for PLAN-37, what `ISmsSender` says and what a second provider changes at a code; for PLAN-52, PLAN-53 and PLAN-63, which add something to what a rider pays, that the invoice is a view of its trip and that an ended trip takes no change; for PLAN-65, the row that names who rated;
   - readiness for PLAN-21 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, and the folder of this plan outside the repository. When you may not remove the folder, put the command into your final reply.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-20-y.

### P-21 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار». Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of PLAN-20 §3.16 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. Otherwise this part ends, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, and then `trip`. The last one is the proof of this plan there: one whole trip, from its request to the rating, with the code from the page of the team. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended.
8. How long was the server away? The release before took it away for 76.5 seconds, and D-483 expects about 40 from now on. Write down what the command says and the seconds of each of the seven steps. When it is above a minute again, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, and the differences of the neighbour in numbers. No address, no name and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-20-z.

## 6. Done means

- AC-20-a … AC-20-z of PLAN-20 §5 all pass, each with its evidence in the final report. AC-20-t and AC-20-w may fail only as section 4 says, and AC-20-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, the trial of a whole trip passes, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-21.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No code stands where rule 7 forbids it, and the driver never got one from the server.
- No step of a trip waits for an SMS, and no handler of an event fails because of a new reason.
- Every completed trip has one invoice, and the numbers have no gap. An ended trip never changes.
- No screen of an app changed, no page of the panel, no permission and no role, no state and no way between two states. The description of the interface has three new operations, and the one of the channel one new event.
- No page that shows a code, no measured distance, no real SMS and no rating by a driver was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <رمز الرحلة برسالته وقفله، والفاتورة المرقّمة، وسجل الرحلات، والتقييم ومتوسط السائق، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، ونتيجة تجربة الرحلة الكاملة على حاسوبك>
- ما لا يعمل بعد خارج الاختبارات: <لا شاشات قبل PLAN-25 و PLAN-26 و PLAN-29 و PLAN-30، ولا صفحة للموظف قبل PLAN-32، ولا رسالة نصية فعلية قبل PLAN-37، والأجرة بالمسافة المخططة حتى PLAN-21>
- الأزمنة: <قبول السائق مع ألف رحلة مفتوحة، ومن القبول إلى خروج الرسالة، ومئة فاتورة في لحظة واحدة>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير C-05 و F-10 و F-11 وغيرها: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-08 و Q-32>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة تجربة الرحلة الكاملة عليه، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»، وما جرى لمجلد الخطة 19>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-21 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan20-final-report.md
```
