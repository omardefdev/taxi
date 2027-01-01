# PLAN-25 agent prompt — The rider: the trip with a driver, the cancellation, the cash payment and the rating

You are the implementation agent for **PLAN-25** of the taxi system. Execute this prompt completely in this session.

This plan shows a rider the trip from the acceptance to its end. The place of the trip gets the driver, the vehicle, the trip code, the vehicle on the map with its arrival time, the call to the driver, the cancellation with a reason, the final fare that the rider pays in cash, and the rating. At the server each party of a trip reads the phone number of the other one while a driver holds the trip, and the rider app receives one setting. It builds no history, no invoice page and no screen of the driver. After the merge you bring the test environment of the owner to this state and run the trials there.

## 1. Situation

- `main` equals `origin/main` at `6e59075`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has eleven plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, the notifications, the trip code with the invoice and the rating, the actual distance with the archive of the tracks, the registration of a rider, the main map with the search and the saved addresses, and the request of a trip with the wait for a driver. Gate G0 is open by the decision D-259 of the owner.
- **After a driver accepted, a rider sees the state of the trip in words and nothing else.** The server knows where the driver is, the trip code, the final fare and the rating, and no screen shows them. No answer has a phone number, so nobody can call.
- GitHub gives machines. The request of PLAN-24 was merged with green checks at its first run. The job `server` has three parts: `checks`, `ar-SA` and `en-US`. The pipeline stops each after 20 minutes. Do not raise that limit.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. It runs `6e590755fe5d`, the merge of PLAN-24. The message that started the agent of that plan did not name the environment, so the owner had to ask for the release afterwards. **You bring it to the merge of this plan in P-18, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- Four questions stand before this plan, and all are open: `Q-36` of the company, and `Q-109`, `Q-187` and `Q-190` of the team. PLAN-25 §3.16 says what this plan does with each. Do not wait for an answer.
- Later plans stand on this one: the history and the notifications (PLAN-26), the trip of the driver (PLAN-29), the trips in the panel (PLAN-32), the load (PLAN-43), the field trial (PLAN-44) and the licensing file (PLAN-45). You build none of them.
- This plan adds no operation, no table, no column and no permission. It gives the answer of a trip two members, the rider app one setting, S-R-09, S-R-10 and both parts of S-R-11, and the tools one trial.
- On the owner's computer, a Windows 11 computer with Docker, `python tools/ci.py all` passed at its first run in PLAN-24, in 1,376 seconds. The tool gives the tests of the server 8 processors by itself. One of four runs of the stage `server` failed there in one test of PLAN-04, which missed a limit of 2 seconds while another project started, and it passed in every later run. Windows has 16,384 ports for connections that leave the computer, and 15,141 were free after the stage.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stand there too: a safety check of your program refuses their removal, and nobody goes around it. Leave all of it.
- The first run of the pipeline for PLAN-24 used about 40 minutes of the owner's account. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-25-rider-tracking-payment.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5, with the rules of the apps. In section 6 an app on an emulator or on a phone, the test apps, and a request on a device. In section 7 a setting, a setting that an app reads, an endpoint, an error code, the first name of a person from another module, a step of a trip in the module Trips, the code of a trip, an invoice with the history and a rating, what another module hears and asks of a trip, where a driver is, an event of the realtime channel, a screen of an app, a map on a screen, a screen with a map and a sheet, a live value on a screen, the estimate and the request on a screen, the open trip of the rider, the time of the server, a number on a screen, a text of an app, a call of the server, and a trial that drives the state of an app. Sections 8 and 9. Section 11, whole.
3. `reports/plan24-final-report.md`, whole. In `reports/plan20-final-report.md`, `reports/plan17-final-report.md` and `reports/plan21-final-report.md` what each tells the screens of a rider. For P-18: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «دورة حياة الرحلة», «الإسناد والتتبع اللحظي» and «تطبيقا Flutter». In `docs/plans/ROADMAP.md`: the rows that PLAN-25 §2 names. `docs/plans/PLAN-24-rider-service-request.md`, `docs/plans/PLAN-20-trip-code-invoice-rating.md` and `docs/plans/PLAN-17-location-ingest-presence.md`: section 3 of each, whole.
5. `docs/spec/features/F-07-live-tracking.md`, `F-09-cash-payment.md` and `F-11-driver-rating.md`, whole. `docs/spec/capabilities/C-05-trip-code.md` and `C-15-final-fare.md`, whole. `docs/spec/05-trip-lifecycle.md`, whole. In F-05 and F-08, and in the capabilities C-01 and C-12, every line about a cancellation of a rider, about what a rider sees of a trip, about a number on a screen and about a setting that an app reads.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 7, 10, 11, 15 and 17. `04-roles-permissions.md`: RL-1 to RL-9. `06-settings.md` with its rules and its limits. In `07-notifications.md` the rows of a rider. `08-screens.md`: the screens of the rider, and what PLAN-22 to PLAN-24 built of them. In `09-non-functional.md` N-08 and N-36 to N-39. In `10-compliance.md` R-07 and R-21.
7. In `docs/spec/11-open-questions.md`: `Q-36`, `Q-109`, `Q-187` and `Q-190`.
8. In `docs/DECISIONS.md`: D-037, D-259, D-480, D-482, D-552 to D-554, and D-581 to D-607.
9. The code of the server. `src/Taxi.Modules.Trips`, whole. In `src/Taxi.Modules.Tracking`: the settings, the newest place of a driver, and what tells a rider of a place. In `src/Taxi.Modules.Identity`: how another module gets the first name and the number of an account. `src/Taxi.Shared`, whole. In `src/Taxi.Host`: the errors, the settings for an app, and the check of a caller.
10. `apps/rider`, `packages/core`, `packages/ui` and `packages/maps`, whole, with their tests. In `apps/driver` what it shares with the rider app.
11. The tests in `tests/Taxi.IntegrationTests/Trips`, `Tracking`, `Identity`, `Settings`, `OpenApi`, `Logs` and `Realtime`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`.
12. `tools/live_trial.py`, `tools/deploy_trial.py`, `apps/rider/tool` and `packages/core/tool`. `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/ci.py`, `tools/app_rules.py`, `tools/texts.py`, `tools/pictures.py`, and the tests in `tools/tests`. `.github/workflows/ci.yml`. For P-18: `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-25, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-25 §6 lists what waits for later plans. At the server you work in the module `Trips` for the number and in the module `Tracking` for the setting, and in `Identity` and `src/Taxi.Shared` only where the number needs them. In the apps you work in the rider app, in `packages/core` and in `packages/ui`, and in `packages/maps` only as PLAN-25 §4 says. In the tools you add the trial, and nothing else. The driver app shows nothing new. No operation, no table, no column, no page of the panel, no permission, no role, no state of a trip, no way between two states and no reason is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and its parts are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-25)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No phone showed a screen of this plan. No vehicle drove: every place of a test is made up, and the trial plays the driver through `packages/core`. Nobody called anybody: a test plays the phone app. Nobody paid, and nobody rated a real driver. The time that the route service names knows no traffic. A test plays the server, the channel, the map and the location, and in a picture of a test a plain area stands where the map is. What the trial shows holds for one rider and one played driver at one server, and what P-18 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. `Q-36` is a question of the company, and its default is no answer of the company: no file says that it is.
6. **Names.** The names of PLAN-25 §3.20 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one. The amount at the end is «الأجرة النهائية» and "Final fare", the amount before the trip is «السعر التقديري» and "Estimated fare", and a reason and a criterion have the words of the lifecycle and of the glossary.
7. **A number, a code and a place are a person's.** No phone number, no trip code, no place of a driver or of a trip and no comment of a rating stands in a log, in the text of an error, in an event, in an audit entry or in a kept answer. A message of the channel has a place only where its description says so, and never a number or a code. The module Trips stores no number. On the phone none of them is in a store or in the log of an app. A type with one of them is a class and no record. The numbers, the places and the names of a test are invented, and no number of a real person goes into a test, a trial or an environment.
8. **The number only while a driver holds the trip.** One place at the server decides what a party sees of a trip in a state, and the number has its line there, with the same rule for both directions. No other answer gets a number. The app shows no number that the newest answer does not have, and calls with none.
9. **The server decides, and the screen follows.** The state of a trip, its code, its fares and the place of its driver come from the server alone. The app shows nothing as cancelled, as paid or as rated before the server said so, and the rider confirms no payment. An older place never replaces a newer one, and a moment of the server is compared with the time of the server.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no history of the trips, no invoice page, no screen of the notifications, no button and no screen of the driver app, no page of staff, no fee of a cancellation, no tip, no chat, no link that shares a trip, no line of the driven way, no exception for an old app version, and no new operation. A part that a test plays lives in the tests alone: no line of a test is compiled into the server or into an app.
11. **Real tests, with a clock.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real seconds: this holds for the age of a place, for the pause between two questions of a route, for the time of a rating and for the pause between two readings. A widget test asks the played parts and nothing real. Every new rule and every new check is seen to fail once, in a scratch copy. A test of an earlier plan changes only where this plan changes its rule by a decision, as it does for the place of the trip with a driver and for the cancellation in the search, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, a number has the same digits in both, and the word after a number has its Arabic form for that number. Every screen is tried in both languages, from right to left and from left to right. A code, a plate and a phone number stand in their own direction inside an Arabic line.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. No transaction spans two modules, and none stays open while another module or a service is asked. A screen asks the server through `packages/core` alone. The map asks for no location and shows none by itself.
14. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust a fact of PLAN-25 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or the fingerprint of a key into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-18 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-18 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports and not what sends the computer to sleep. Stop no container and no program that you did not start. With this prompt he allows you to pull the images that the repository pins, and to start the containers of development, of the stages and of the trials, and the map services. A port that you open listens on the loopback of the computer alone. **Put every copy and every scratch file of this plan into one folder inside the repository, `build/plan25`, which git ignores, and remove it at the end.** When the computer slept or was started anew in the middle of a stage or of a trial, that run has no result: run it once more, and write both into the progress log. At the end nothing that you started still runs, and the report says what the plan left on the disk.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, the archive of the scanner that `ci.yml` names, and GitHub. In P-18 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-25-rider-tracking-payment`, created from the newest `origin/main`. Commit after every step with the message `plan-25: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the checks of the request and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-25 §3 and §7, and record the decision. Do not ask him for a phone, for a driver or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- The map services do not start on this computer, for a cause that this plan did not make. The trials `maps`, `trip`, `waiting` and `ride` fall away in P-13, the other trials run, and you say so in the first line of your final reply. AC-25-u fails then, and P-18 leaves the trial `ride` out: a trial that never passed on this computer runs in no environment.
- The stage `server` fails on this computer by a test of an earlier plan that missed a limit of real time. Run the failed part once more. When the same test fails twice, it is a fault: find its cause, and repair it in a commit of its own, without expecting less than before. When another test fails each time, write the names, the free memory and what else ran in Docker into the progress log, stop nothing that is not yours, and run the part a third time with the variable `DOTNET_PROCESSOR_COUNT` at 4. When it still fails, go on with the plan and say so in the first line of your final reply. AC-25-w fails then in that point, and the parts of the job `server` on GitHub are the proof.
- This computer cannot run the stage `apk` any more. Write exactly what is missing, install nothing, and say it in the first line of your final reply. AC-25-v then fails in that point, and the run on `main` shows the permissions of the apps.
- P-16 counts fewer free ports than AC-25-v asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-16 gets no machine from GitHub. Section 9 of the guide and D-552 say what holds then: without the word of the owner for it in the message that started you, the request stays open, P-17 writes the report into the branch and merges nothing, and P-18 falls away. The first line of your final reply asks him for his word. AC-25-y and AC-25-z are "not yet" then.
- P-18 meets a stop of PLAN-25 §3.18, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-25-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan25-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the server, the events, the sheet, the played parts and the tools really do, in the progress log |
| P-3 | The ground: the setting of a lost signal | a setting that the rider app receives |
| P-4 | The number of the other party | two members of the answer of a trip, with their rule |
| P-5 | The descriptions, the client, the core and the played parts | a played trip with a driver |
| P-6 | The app: the events and the place of the driver | one reading for a change, and none for a place |
| P-7 | The app: the trip with a driver | S-R-09 with the code, the driver, the vehicle and the call |
| P-8 | The app: the vehicle on the map, the arrival time and a lost signal | the map of a trip with a driver |
| P-9 | The app: the cancellation with a reason | S-R-10 |
| P-10 | The app: the payment | the first part of S-R-11 |
| P-11 | The app: the completed trip and the rating | the second part of S-R-11 |
| P-12 | The app: leaks, pictures and rules | the played screens, the stages of the apps |
| P-13 | The trial | a whole trip of the state of the rider app at a running server |
| P-14 | What must not have changed | the comparisons |
| P-15 | Guide, specification, decisions, questions | the documents of PLAN-25 §4 |
| P-16 | Pipeline, request and checks | every job green |
| P-17 | Final report and merge | `reports/plan25-final-report.md`, the merge |
| P-18 | The test environment of the owner | the merge runs there with its trials, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan25-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-25` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-25`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-25 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-36`, `Q-109`, `Q-187` or `Q-190`. With an answer "no" to `Q-36` the server gives no number, P-4 falls away with its criteria, and the place of the trip has no button that calls.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `6e59075` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop. When the run waits for a machine for more than 20 minutes, write that down and go on.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Write into the progress log how much memory is free, and that other containers run there, without their names.
7. Run `python tools/ci.py all`. It must pass before you change anything. When one test alone fails and passes at a second run of its part, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. Run `python tools/ci.py apk`. This computer built both apps in PLAN-24. When it cannot any more, section 4 says what holds.
9. Read the last entries of `build/deploy/test-releases.md`: which version runs in the test environment, and what the last step left there. Write both into the progress log, without an address and without a name. No command goes to the host.
10. Create `reports/plan25-progress.md` with the start time, what you found for AC-25-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-25-rider-tracking-payment`.
2. Commit `docs/plans/PLAN-25-rider-tracking-payment.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-25 plan and prompt`. Record its hash for AC-25-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder (AC-25-b). Every container, file and database of this step ends with the step.

1. **The scratch folder.** Put a copy of the repository into `build/plan25`. Earlier plans found that no stage reads such a folder and that your program lets you remove it (D-579, D-606). Look once whether that still holds.
2. **The number at the server.** Where is decided what a party sees of a trip in a state, and where does the module Trips ask for the first name of a rider and for the number of an SMS? Can it ask the module Identity for the number of a driver and of a rider outside a transaction on every way that answers with a trip: the reading, the list of the open trips, the request, and each step of the driver? What does the type of a number write into a log line that names it?
3. **Every answer with a trip.** List every path and every message that answers with a trip or with a part of one, for a rider, for a driver and for staff. Which of them is kept for a key, and in which state? Which may have a number by PLAN-25 §3.1, and which must never have one?
4. **The setting.** `cfg.tracking.signal_lost_s` in the module Tracking, with the rider app as its receiver: what do the tests of the settings, the settings file and the settings for an app ask of it? Does a declared setting need a row of the database or a migration?
5. **The descriptions and the client.** In a scratch copy, the two members of PLAN-25 §3.1. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes. Does the client of `main` read an answer that has the new members?
6. **The events of a trip at a running server.** With the records of the trial `trip`: which events come to a rider from the acceptance to the completed trip, with which `sequence`, and how many readings does the app of `main` make for them? How often does a place come, and what does the answer of a trip have of it?
7. **A place and its direction.** What do the events have as a direction for a driver who stands and for one who drives? What does the marker of a vehicle need, and what does the played map tell a test of a marker that moves?
8. **The route for the arrival time.** `GET /maps/route` from the place of a driver to a pickup point: its time, what it answers for two places that are the same or a few metres apart, what it answers while the route service is stopped, and whether a limit of the server or of the proxy meets a rider who asks four times a minute.
9. **The sheet with a driver.** The state, the time, the code, the driver, the vehicle and three buttons at 130 percent on 360 by 640, in both languages: what fits, what scrolls, and what stays in sight?
10. **The code, the plate and the call.** A code of 4 and of 8 digits in large digits inside an Arabic line. A plate as the server writes it. The button that calls with played links: a phone app that opens, and none.
11. **The cancellation at a running server.** Each reason of a rider in the search and with a driver, `rider_other` with a text at each edge, a cancellation after the start of the ride, and what each refusal says in both languages.
12. **The payment and the rating at a running server.** The answer of a trip in `AwaitingPayment` and in `Completed` as its rider reads it: the final fare with its parts, a part that is zero, a rounding below zero, and the collected cash when the driver received less. A rating with each criterion, one without a star, a comment at each edge, a second rating, and one after its time, with the time of a rating shortened in the settings of this server alone. Does a rating change the `sequence` of its trip?
13. **The played parts.** What does the played trip need for the driver, the vehicle, the code, the number, the place with its event, the final fare, the cash and the rating with its refusals?
14. **The place of today.** Which tests of PLAN-24 say what the place of the trip shows from the acceptance on, and that the cancellation in the search asks one question? List them: they change by a decision of this plan.
15. **The trial.** What can a second trial share with `apps/rider/tool/live_trial_waiting.dart`, and what do `tools/live_trial.py` and its tests need for the name `ride`?
16. Write all of it into the progress log: what each try showed, and which fact of PLAN-25 §2 was wrong. Remove the containers, the databases and the scratch files.

### P-3 The ground: the setting of a lost signal

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. The setting `cfg.tracking.signal_lost_s` (PLAN-25 §7 item 2), as the guide says for a setting, with its limits in `docs/spec/06-settings.md`.
3. Tests: the setting at each of its limits and beside them. The rider app receives it, the driver app does not, and a changed value is in the next answer of the settings. This begins AC-25-e.

### P-4 The number of the other party

1. The number in the answer of a trip (PLAN-25 §7 item 1), as PLAN-25 §3.1 says: one line where the sight of a party is decided, for both directions, and the question to the module Identity outside every transaction.
2. Tests, under both cultures: a rider and a driver read the trip in each of its states, on every path that P-2 listed. The number of each is there in the four states in which a driver holds the trip, and in no other. A trip that was given back, a cancelled trip and a completed trip. The list of the past trips, the invoice, an offer and a notification. An account whose number cannot be read. This is AC-25-c.
3. A test plants a number for a driver and for a rider, lets both read a trip in every state and make every step of it, and then reads the log of the server at its finest level, the bodies of the events and of the messages of the channel, the kept answers, the audit entries and every column of the tables of the module Trips, as rule 7 says. This is AC-25-d.
4. Run `python tools/db.py check`: this plan has no migration.

### P-5 The descriptions, the client, the core and the played parts

1. Run `python tools/api.py write` and `python tools/client.py write`. Read the differences: two members, and nothing else. The description of the channel has no difference.
2. A test reads the answers of this server with the client of `main`, in the form that P-2 found.
3. The setting in `packages/core`, as the guide says for a setting that an app reads, and the two codes of a rating that the app decides by.
4. The played server learns a trip with a driver (PLAN-25 §7 item 16): the driver, the vehicle, the code with a new one, the number, the place with its event, the final fare, the collected cash, and the rating with its refusals.
5. Tests in `packages/core`: each method of the client that this plan uses against the played server, with each refusal, and a trip with a driver through each state.
6. Run the stage `apps`. This ends AC-25-e, and it is AC-25-t.

### P-6 The app: the events and the place of the driver

1. What an event means for the trip that the app follows (PLAN-25 §7 item 3), as the table in PLAN-25 §3.3 says.
2. The place of the driver (PLAN-25 §7 item 4), as PLAN-25 §3.4 says, in the memory alone.
3. Tests, with the played channel: a trip with twenty places, for which the played server got no reading. One reading for a change of the state, and one for a new code. A notification that reads nothing. A place of an event that is newer than the one of a reading, and the other way round. An older place that comes late. A place in a state that has none. The direction of an event, a place without one after a move, and one before any move. This is AC-25-f and AC-25-g.

### P-7 The app: the trip with a driver

1. The sheet of S-R-09 in each state (PLAN-25 §7 item 5), as the table in PLAN-25 §3.5 says. The tests of P-2 item 14 say from now on what the place shows.
2. The trip code (PLAN-25 §7 item 6), as PLAN-25 §3.6 says.
3. The driver and the vehicle (PLAN-25 §7 item 7), and the call (PLAN-25 §7 item 8), as PLAN-25 §3.7 says.
4. Widget tests with the played parts, in both languages: each of the three states with what its row says. A driver with an average and one without. A vehicle with a mark and one without, in each of the twelve colours, and in a colour that the app does not know. The code in large digits, a new code after its event, the code of a second driver, and an answer without a code. No code and no button that cancels in the ride. The button that calls: with a number, without one, with a phone app and without one, and the number that is not on the screen. A trip that was given back, without a driver, a code and a number. The sheet at 130 percent. This is AC-25-h, AC-25-i, AC-25-j and AC-25-k.

### P-8 The app: the vehicle on the map, the arrival time and a lost signal

1. The map of a trip with a driver (PLAN-25 §7 item 9): the vehicle, the points and the line of each state.
2. The arrival time and the time that is left (PLAN-25 §7 item 10), as PLAN-25 §3.8 says.
3. A lost signal (PLAN-25 §7 item 11), as PLAN-25 §3.9 says.
4. Widget tests with a moved clock that read what the played server got: the first question after the acceptance, and no second one within 15 seconds. None for a vehicle that stands, none in `Arrived`, none while the app is hidden, and none from the home. The minutes and the line of an answer, in both languages. An answer for a place of before that comes last. A route that is refused, and a route service that is away: no time, no notice, and every button as before. A place that grows older than the setting: the sentence with its time, the vehicle where it was, and no question. A new place that ends it. The same on a phone an hour ahead and an hour behind. No place at all. This is AC-25-l and AC-25-m.

### P-9 The app: the cancellation with a reason

1. S-R-10 (PLAN-25 §7 item 12), as PLAN-25 §3.10 says, in the search and with a driver. It takes the place of the question of PLAN-24.
2. Widget tests that read what the played server got, in both languages: three reasons in the search and five with a driver, with the words of the lifecycle. No reason at the beginning, and the button off. `rider_other` without a text, with one, and with one that the server refuses. The body of each cancellation. The home after 204, with its points. `trips.invalid_transition` after the ride began: the words, and the place with the ride. No answer: the trip as it was, and a second try. The way back without a cancellation. This is AC-25-n.

### P-10 The app: the payment

1. The place in `AwaitingPayment` (PLAN-25 §7 item 13), as PLAN-25 §3.11 says.
2. Widget tests, in both languages: the final fare with its name and the estimate beside it, when the final fare is higher, lower and the same. «ادفع للسائق نقداً» and "Pay the driver in cash". The parts that add up, with a minimum and a rounding that are zero, and a rounding below zero. The metres and the duration. No button for the payment, and no vehicle on the map. The buttons that call and ask for help. This is AC-25-o.

### P-11 The app: the completed trip and the rating

1. The place in `Completed` with the rating (PLAN-25 §7 item 14), as PLAN-25 §3.12 says.
2. Widget tests that read what the played server got, in both languages: the final fare, the received amount when it is lower and not when it is the same, and the number of the invoice. The form with the stars, the four criteria with their three answers, and the comment. The button off without a star. The body of a rating with all of it, and of one with a star alone. The state "rated". A try after a lost answer, which stores no second rating. A closed time. A comment that the server refuses. No answer, with the form as it was. «ليس الآن». A completed trip without `ratingOpenUntil`. That the app follows no trip after either way. This is AC-25-p and AC-25-q.
3. Go through the table in PLAN-25 §3.15 row by row, and add the test that a row still lacks. With P-8 and P-9 this is AC-25-r.

### P-12 The app: leaks, pictures and rules

1. Every new screen and state is in `playedScreens`. The words of every screen (PLAN-25 §7 item 15) are in both ARB files.
2. The tests of the leaks: nothing new in a store of the phone, and no number, no code, no place of a driver and no comment in the log of an app.
3. Run `python tools/texts.py check`, `python tools/app_rules.py` and `python tools/pictures.py`. Look at each new picture in both languages, and repair what a person would not accept: a text that is cut, a button below the edge, a code or a plate in the wrong direction, a sheet that hides the vehicle.
4. Run the stage `apps`. This is AC-25-s.

### P-13 The trial

1. The trial `ride` in `tools/live_trial.py`, with its file in the rider app (PLAN-25 §7 item 17), as PLAN-25 §3.17 says, and with what the tests of the tool need. It prints no place, no code, no number, no name and no token, and looks for them in the log of the app and of the server.
2. Run `python tools/maps.py start`, unless the services ran before you came. Run `python tools/live_trial.py ride` twice. Then the trials `waiting`, `trip` and `maps`, then `python tools/maps.py stop` unless the services ran before, and then `python tools/live_trial.py`, which runs `apps`, `sending` and `notifications`. Write the time of each into the progress log. This is AC-25-u.

### P-14 What must not have changed

1. Look at `git diff --stat` against `main`: no page of the panel, neither the list of the permissions nor the roles, no state of a trip, no way between two states and no reason, no migration, nothing in a module of the server but those of rule 1, and nothing that the driver app shows.
2. Run `python tools/db.py check`, and `python tools/ci.py apk`: both apps build, and each has the permissions that `apps/permissions.json` says, without a new one.
3. Run the tests of the tools. With P-16 this is AC-25-v.

### P-15 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 the trial `ride`, with what it needs and how long it takes. In section 3 the new files. In section 6 a trip with a driver on a device: how to try it on a phone against the test environment, and that nobody did. In section 7: the number of the other party and who may ask for it, what an event means for a trip that an app follows, the place of the driver on a screen with its age, a route that a screen asks for again and again, and the place of the trip as PLAN-26 finds it, with the rating that the history offers again. In section 11 the trial `ride` at an environment.
2. **`docs/spec/`:** F-07, F-09, F-11, C-05 and C-15 as they are built in the app, with the criteria that this plan completes on the screen. In F-05 and in `05-trip-lifecycle.md` the reasons that the search offers. In `02-conventions.md`: section 1 with the two members, section 2 with what a rider app does at each event, and section 15 with the number, the code and the place that the phone does not keep. In `04-roles-permissions.md`, at RL-3 and RL-4, what is built. In `06-settings.md` the limits and the receiver of `cfg.tracking.signal_lost_s`. In `08-screens.md` what S-R-09, S-R-10 and S-R-11 show now, where the file says what is built. The words of PLAN-25 §3.20 in `01-glossary.md`. In `09-non-functional.md`, at N-08, and in `10-compliance.md`, at R-07 and R-21, what this plan built, without a change of a status. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-25 §7, with the limits that moved (PLAN-25 §7 item 18), and these points of PLAN-25 §3: the number of the other party in both directions, only while a driver holds the trip, and kept nowhere by the module Trips; the setting with its limits and its receiver; the events that read a trip and the one that does not; the place of the driver in the memory alone, with its direction from the move; the code as the answer has it; the number that is not written on the screen; the route that the app asks for, and when; the lost signal in the time of the server; the reasons that the search offers, and none chosen at the beginning; the rider who confirms no payment; the parts of the final fare on the screen; a rating that is sent once, and «ليس الآن»; the two members as the only change of the interface; and the scratch folder. Say at D-597 and at D-599 which decisions of this plan take their place.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether a rider reads the digits of the number of the driver on the screen: `Team`, before PLAN-44. The default: no, the button opens the phone app with it;
   - which reasons a rider is offered in the search: `Team`, before PLAN-44. The default: three, without the two that name a driver;
   - whether the app or the server asks the route service for the arrival time: `Team`, before PLAN-43. The default: the app, at most once in 15 seconds while the place of the trip is in front;
   - whether the rating opens by itself when a trip was completed while the app was closed: `Team`, before PLAN-26. The default: no, the history offers it;
   - whether a rider sees a fee before a cancellation: `Team`, before PLAN-46. The default: no fee exists in release 1, and the plan that brings one sends it to the app;
   - whether the trip code is kept out of a picture that the phone takes of its screen: `Team`, before PLAN-41. The default: no;
   - how long a vehicle stays on the map after its signal was lost: `Team`, before PLAN-44. The default: as long as the state lasts, with its age;
   - whether the place of the trip shows the parts of the final fare or the total alone: `Team`, before PLAN-26. The default: the parts, as the invoice has them.

   Leave `Q-36`, `Q-109`, `Q-187` and `Q-190` open with their defaults, and write at each what PLAN-25 built on it. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-25-x.

### P-16 Pipeline, request and checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the times of the stages into the progress log. Section 4 says what holds when the stage `server` fails by a test of an earlier plan.
2. Count the free ports after the stage `server`, as the guide says, and write the number into the progress log. This ends AC-25-v.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan for secrets over the commits of this branch, as PLAN-24 did it: the archive that `ci.yml` names, checked by the hash that `ci.yml` has, in a container of an image that the repository pins, without a network. Pull no image of the scanner. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and that both parties of a trip read the number of the other one while a driver holds the trip.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the three parts of `server`, `apps`, `secrets` and `deploy` are all green. A job that is red is never merged over. A job that the pipeline stopped at its limit is started anew once, and its two times go into the report. A test of an earlier plan that fails there by chance is repaired in a commit of its own, without expecting less than before.
7. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test. This is AC-25-w.

### P-17 Final report and merge

1. Write `reports/plan25-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test: that no phone showed a screen of this plan, that no vehicle drove and nobody called, paid or rated, and that the history and the notifications come with PLAN-26;
   - what exists: the number of the other party, the setting, what an event means, the place of the driver, S-R-09 with the code and the call, the arrival time, the lost signal, S-R-10, the payment, the rating, the trial, and the tests by kind;
   - the table AC-25-a … AC-25-z with Pass, Fail or "not yet", and its evidence;
   - the criteria of F-07, F-09, F-11, C-05 and C-15, one line each: built at the server before, completed on the screen here, or the plan that completes it. N-08, R-07 and R-21 with what was built, and with the status that each had;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-25 §7, each in one line, with their numbers in the register;
   - where you left PLAN-25 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-25 §2 was wrong. Every answer with a trip, with what it may have of a number. The events of a trip with their readings, before this plan and now;
   - the screens: each new one with its states, and where its pictures are;
   - **the host of the owner:** that nothing went there before this file, what P-18 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the stage `server` on this computer: the seconds of each part, the free ports at the end, how many runs failed, and by which tests;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now: where the scratch folder stood and that it is gone, and the folders of earlier plans that stay;
   - what a later plan must know: for PLAN-26, the place of a completed trip, the rating that was left out, the parts of the final fare for the invoice, and the notifications of a trip that still have no screen; for PLAN-29, the number of the rider in the answer of the driver, and what the rider sees of each step of the driver; for PLAN-32 and PLAN-34, that the numbers of staff follow RL-7 and not this plan; for PLAN-41, the paths of an open trip that this plan uses; for PLAN-43, how many readings and how many questions of a route one trip makes; for PLAN-44, a vehicle that really moves, a call from a real phone, and the limits that a phone corrects; for PLAN-45, R-21 as it is built;
   - readiness for PLAN-26 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, and the scratch folder of this plan. When you may not remove the folder, leave it and say so in one line of your final reply.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`. When section 4 leaves the merge to the owner, merge nothing and go to the final reply.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-25-y.

### P-18 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار», and only after the merge. Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before: it should be the merge of PLAN-24.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of D-480 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. A restart of the whole host is no such release: D-553 says when you may accept one, and without the word of the owner for it this part ends. In every other case this part ends too, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, then `trip`, then `waiting`, and then `ride`, when it passed on this computer. The trial `ride` is the proof of this plan there: the state of the rider app sees the driver with his number, his places and the code, cancels one trip with a reason, and pays and rates a second one. The trial `apps` waits there up to 10 minutes for the limit of the messages, and `waiting` for the whole search time. The trials of earlier plans left invented trips there: leave them. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip`, `waiting` or `ride` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended.
8. How long was the server away? The last release took it away for 17.9 seconds, without a migration. Write down what the command says. When it is above a minute, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, the result of each trial, and the differences of the neighbour in numbers with what was accepted. No address, no name, no place, no number and no secret stands in it.
10. Read the log of the server once more after the trials, from their start to their end: no warning, no place, no number of a phone, no code and no token. Then remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-25-z.

## 6. Done means

- AC-25-a … AC-25-z of PLAN-25 §5 all pass, each with its evidence in the final report. AC-25-u, AC-25-v and AC-25-w may fail only as section 4 says, and AC-25-y and AC-25-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` and the stage `apk` pass on the owner's computer, the trial passes, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-18.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- A party of a trip reads the number of the other one only while a driver holds the trip, in no other answer, and the module Trips keeps none.
- No number, no code, no place and no comment stands where rule 7 forbids it, and the phone stores nothing new.
- A place of the driver makes no reading of the trip, and its age is counted in the time of the server.
- Nothing is shown as cancelled, as paid or as rated before the server said so, and the rider confirms no payment.
- No history, no invoice page, no screen of the notifications and no screen of the driver was built, and no line of a test is compiled into the server or into an app.
- No operation, no table, no column and no permission is new. No page of the panel changed, no permission of staff, no role, no state of a trip, no way between two states and no reason.
- Nothing that you started still runs on the owner's computer, nothing was installed there, no setting of Windows changed, nothing of another project was stopped, and the scratch folder of this plan is gone.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <شاشة الرحلة بعد قبول السائق: السائق والمركبة والرمز والمركبة على الخريطة وزمن الوصول والاتصال، والإلغاء بسبب، والدفع نقداً، والتقييم، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، ونتيجة ci.py all وبناء apk والتجربة على حاسوبك>
- ما لا يعمل بعد خارج الاختبارات: <لم يعرض أي هاتف هذه الشاشات، ولم تتحرك مركبة ولم يتصل أحد ولم يدفع أو يقيّم، ولا سجل رحلات ولا شاشة إشعارات قبل PLAN-26، ولا تطبيق سائق>
- الشاشات: <الشاشات الجديدة وحالاتها، ومكان صورها>
- أرقام الهواتف: <متى يرى كل طرف رقم الآخر ومتى يختفي، وأن الخادم لا يخزنه مع الرحلة، وأن زر السائق يأتي في PLAN-29>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-07 و F-09 و F-11 و C-05 و C-15: <ما اكتمل منها على الشاشة هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-36 وهو سؤال للشركة، و Q-109 و Q-187 و Q-190>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة التجارب عليه ومنها تجربة الرحلة الكاملة، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- مرحلة server على حاسوبك: <زمن كل جزء، وعدد المرات التي فشلت فيها وبأي اختبارات، والمنافذ الحرة بعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <أو «لا شيء من هذه الخطة»، ومجلدا الخطتين 21 و 22 اللذان لم يُسمح بحذفهما>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-26 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan25-final-report.md
```
