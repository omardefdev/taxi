# PLAN-24 agent prompt — The rider: the service, the estimated fare, the request and the wait for a driver

You are the implementation agent for **PLAN-24** of the taxi system. Execute this prompt completely in this session.

This plan lets a rider request a trip from the app. With both points chosen, the home shows the service types with their estimated fares, and one button requests the trip. The app then shows the wait for a driver, with the way to cancel it, and leads back to a new estimate when no driver is found. The core learns the time of the server, so that the clock of a phone decides nothing. No line of the code of the server changes, and no screen after the acceptance is built. After the merge you bring the test environment of the owner to this state and run the trials there.

## 1. Situation

- `main` equals `origin/main` at `f7718fb`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has ten plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, the notifications, the trip code with the invoice and the rating, the actual distance with the archive of the tracks, the registration of a rider, and the main map with the search and the saved addresses. Gate G0 is open by the decision D-259 of the owner.
- **A rider cannot request a trip from the app today.** The home shows the two points of a trip, and nothing follows from them. The server estimates, takes a request, searches and notifies, and no screen uses any of it.
- GitHub gives machines. The request of PLAN-23 was merged with green checks, after two runs in which the part `ar-SA` of the job `server` was red by a test of an earlier plan. Both tests are repaired. The job `server` has three parts: `checks`, `ar-SA` and `en-US`. The pipeline stops each after 20 minutes. Do not raise that limit.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. It runs `f7718fbdf388`, the merge of PLAN-23, which the agent of that plan released there on 2026-12-31. **You bring it to the merge of this plan in P-20, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- Three questions of the team stand before this plan, and all are open: `Q-126`, `Q-133` and `Q-179`. PLAN-24 §3.19 says what this plan does with each. Do not wait for an answer.
- Later plans stand on this one: the screens of a trip with a driver (PLAN-25), the history and the notifications (PLAN-26), the offer card of the driver (PLAN-28), the exception for an old app version (PLAN-41), the load (PLAN-43) and the field trial (PLAN-44). You build none of them.
- This plan adds no operation, no table, no setting and no permission. It gives the core the time of the server, `packages/ui` the forms of the numbers, the rider app S-R-07, S-R-08, the place of the trip and the link on its home, the tests of the server one test, and the tools one trial and a cap for the stage `server`.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-23 a run of the stage `server` left 14,917 of them free, and its three parts took 74, 645 and 444 seconds.
- **That computer has 32 processors and ran 32 classes of tests at one time, beside other projects of the owner in the same Docker. In PLAN-23 seven runs of the stage `server` failed or were cut off there:** tests of earlier plans missed their limits of real time. With the variable `DOTNET_PROCESSOR_COUNT` at 8 for the command every test passed. P-3 builds that into the tool, and until then you set it yourself. The computer went to sleep once in the middle of a trial, and was started anew twice in the middle of a stage: rule 17 says what holds then.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stand there too: a safety check of your program refuses their removal, and nobody goes around it. Leave all of it.
- The first two runs of the pipeline for PLAN-23 used about 73 minutes of the owner's account. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-24-rider-service-request.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5, with the rules of the apps. In section 6 an app on an emulator or on a phone, and the test apps. In section 7 a screen of an app, a map on a screen, a screen with a map and a sheet, the location of the phone on a screen, the search on a screen, the trip points, a live value on a screen, a request that is sent twice, a setting that an app reads, a text of an app and a call of the server. Sections 8 and 9. Section 11, whole.
3. `reports/plan23-final-report.md`, whole, and in `reports/plan23-progress.md` what the stage `server` did on this computer. `reports/plan08-final-report.md` with the live value. In `reports/plan15-final-report.md`, `reports/plan16-final-report.md` and `reports/plan18-final-report.md` what each tells the screens of a rider. For P-20: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «دورة حياة الرحلة», «الإسناد والتتبع اللحظي» and «تطبيقا Flutter». In `docs/plans/ROADMAP.md`: the rows that PLAN-24 §2 names. `docs/plans/PLAN-23-rider-map-search-addresses.md` and `docs/plans/PLAN-08-realtime-channel.md`: section 3 of each, whole.
5. `docs/spec/features/F-02-service-types.md`, `F-04-fare-estimate.md` and `F-05-trip-request.md`, whole. `docs/spec/05-trip-lifecycle.md`, whole. In the capabilities C-01, C-02 and C-12 every line about a number on a screen, about what a rider learns of a search, and about a setting that an app reads.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 7, 10, 11 and 15. `06-settings.md` with its rules and its limits. In `07-notifications.md` the rows of a rider. `08-screens.md`: the screens of the rider, and what PLAN-22 and PLAN-23 built of them. In `09-non-functional.md` N-08 and N-36 to N-39.
7. In `docs/spec/11-open-questions.md`: `Q-126`, `Q-133` and `Q-179`.
8. In `docs/DECISIONS.md`: D-259, D-480, D-482, D-552 to D-554, and D-555 to D-580.
9. The code of the server, to read and not to change: in `src/Taxi.Modules.Trips` the request, the reading, the cancellation, how a trip sets its moments, and what it tells the channel. In `src/Taxi.Modules.Catalog` the estimate with its refusals. In `src/Taxi.Host` the errors and the check of the version of an app.
10. `apps/rider`, `packages/core`, `packages/ui` and `packages/maps`, whole, with their tests. In `apps/driver` what it shares with the rider app.
11. The tests in `tests/Taxi.IntegrationTests/Trips`, `Catalog` and `Realtime`, with the servers that they start.
12. `tools/live_trial.py`, `tools/deploy_trial.py` and `packages/core/tool`. `tools/ci.py`, `tools/app_rules.py`, `tools/apk_check.py`, `tools/texts.py`, `tools/pictures.py`, and the tests in `tools/tests`. `.github/workflows/ci.yml`. For P-20: `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-24, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, everything under `src/`, the two descriptions of the interface under `api/` with the client that is written from them, and everything under `docs/client/` and `docs/licensing/`. A repair of `main` in a request of its own, as P-0 and section 4 allow it, is no part of this plan.

## 3. Standing rules

1. **One plan at a time.** PLAN-24 §6 lists what waits for later plans. In the apps you work in the rider app, in `packages/core` and in `packages/ui`, and in `packages/maps` only as PLAN-24 §4 says. At the server you add the test of PLAN-24 §3.16, and no line under `src/` changes. In the tools you change what PLAN-24 §4 names, and nothing else. The driver app shows nothing new. No operation, no member of an answer, no setting, no page of the panel, no permission, no role, no state of a trip and no way between two states is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and its estimate are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-24)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No phone showed a screen of this plan, and no person requested a trip. No driver app has a screen of a trip, so no real driver took one: the trial plays the driver through `packages/core`. A test plays the server, the channel, the map and the location, and in a picture of a test a plain area stands where the map is. The time of the server was tried with a played clock, and on no phone whose clock is wrong. What the trial shows holds for one rider and one driver at one server, and what P-20 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-24 §3.23 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one. The amount before a trip is «السعر التقديري» and "Estimated fare" on every screen, and nothing else.
7. **A place is a person's.** No place of a trip, no line of a route, no text of a search and no location of a phone stands in a log, in the text of an error, in an event, in a message of the channel, in an audit entry or in a kept answer. On the phone none of them is in a store or in the log of an app, and neither is an estimate, a trip or the key of a request. A type with a place is a class and no record. The places of a test are invented, and no address of a real person goes into a test, a trial or an environment.
8. **The rider confirms what he sees.** No request goes out with an estimate that the sheet does not show or that has ended, and none goes out by itself: not after a new estimate, not after a refusal, not after "no driver found". One press sends one request, and a new try of that press sends the same key.
9. **The server decides, and the screen follows.** The state of a trip comes from the server alone. The app shows no state that it guessed, shows nothing as cancelled before the server said so, and never goes back to an older state. A moment of the server is compared with the time of the server, and never with the clock of the phone alone.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no driver, no vehicle, no trip code, no vehicle on the map, no arrival time, no way to call, no choice of a reason, no button that cancels after the acceptance, no payment, no rating, no history, no screen of the notifications, no exception for an old app version, no end of the search on the screen, and no page of staff. A part that a test plays lives in the tests alone: no line of a test is compiled into the server or into an app.
11. **Real tests, with a clock.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real seconds: this holds for the end of an estimate, for the count of a limit, for the time of a search and for the pause between two readings. A widget test asks the played parts and nothing real. Every new rule and every new check is seen to fail once, in a scratch copy. A test of an earlier plan changes only where this plan changes its rule by a decision, as it does for the home with both points, and the progress log names each such test.
12. **Two cultures, two languages.** The test of the server passes under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, a number has the same digits in both, and the word after a number has its Arabic form for that number. Every screen is tried in both languages, from right to left and from left to right.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. A screen asks the server through `packages/core` alone. The map asks for no location and shows none by itself. The forms of the numbers and every text that both apps can use live in `packages/ui`, and what only a rider does lives in the rider app.
14. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust a fact of PLAN-24 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or the fingerprint of a key into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-20 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-20 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports and not what sends the computer to sleep. Stop no container and no program that you did not start. With this prompt he allows you to pull the images that the repository pins, and to start the containers of development, of the stages and of the trials, and the map services. A port that you open listens on the loopback of the computer alone. **Put every copy and every scratch file of this plan into one folder inside the repository, `build/plan24`, which git ignores, and remove it at the end.** When the computer slept or was started anew in the middle of a stage or of a trial, that run has no result: run it once more, and write both into the progress log. At the end nothing that you started still runs, and the report says what the plan left on the disk.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, the archive of the scanner that `ci.yml` names, and GitHub. In P-20 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-24-rider-service-request`, created from the newest `origin/main`. Commit after every step with the message `plan-24: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the checks of the request and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-24 §3 and §7, and record the decision. Do not ask him for a phone, for a driver or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- The map services do not start on this computer, for a cause that this plan did not make. The trials `maps`, `trip` and `waiting` fall away in P-15, the other trials run, and you say so in the first line of your final reply. AC-24-v fails then, and P-20 leaves the trial `waiting` out: a trial that never passed on this computer runs in no environment.
- The stage `server` fails on this computer although the cap of P-3 holds. Run the failed part once more. When the same test fails twice, it is a fault: find its cause, and repair it in a commit of its own, without expecting less than before. A fault in the code of the server itself goes through a small request of its own, `fix-main-<what>`, and this branch takes `main` in afterwards. When another test of an earlier plan fails each time, write the names, the free memory and what else ran in Docker into the progress log, stop nothing that is not yours, and run the part a third time with the variable at 4. When it still fails, go on with the plan and say so in the first line of your final reply. AC-24-u fails then, and the parts of the job `server` on GitHub are the proof.
- This computer cannot run the stage `apk` any more. Write exactly what is missing, install nothing, and say it in the first line of your final reply. AC-24-w then fails in that point, and the run on `main` shows the permissions of the apps.
- P-18 counts fewer free ports than AC-24-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-18 gets no machine from GitHub. Section 9 of the guide and D-552 say what holds then: without the word of the owner for it in the message that started you, the request stays open, P-19 writes the report into the branch and merges nothing, and P-20 falls away. The first line of your final reply asks him for his word. AC-24-y and AC-24-z are "not yet" then.
- P-20 meets a stop of PLAN-24 §3.21, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-24-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan24-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the server, the header, the sheet, the played parts and the tools really do, in the progress log |
| P-3 | The ground: the stage `server` and the guard at the server | a stage that passes here, and the test of the two moments |
| P-4 | The time of the server | the core measures it from the answers |
| P-5 | The numbers on a screen | an amount, a distance, a duration and a capacity in both languages |
| P-6 | The codes and the played parts | the played server with the estimate, the request and the trips |
| P-7 | The app: the estimate on the home | S-R-07 with the types and the line |
| P-8 | The app: the end of an estimate, and what stands in its way | each state of the sheet |
| P-9 | The app: the request | one press, one key, one trip |
| P-10 | The app: the open trip and the wait | the place of the trip with S-R-08 |
| P-11 | The app: the cancellation, and the new request | the two ways out of a search |
| P-12 | The app: a trip that has a driver | the seam to PLAN-25 |
| P-13 | The app: the home with an open trip | the link |
| P-14 | The app: places, leaks, pictures and rules | the navigation, the played screens, the stages of the apps |
| P-15 | The trial | a request, a wait and a cancellation at a running server |
| P-16 | What must not have changed | the comparisons |
| P-17 | Guide, specification, decisions, questions | the documents of PLAN-24 §4 |
| P-18 | Pipeline, request and checks | every job green |
| P-19 | Final report and merge | `reports/plan24-final-report.md`, the merge |
| P-20 | The test environment of the owner | the merge runs there with its trials, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan24-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-24` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-24`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-24 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-126`, `Q-133` or `Q-179`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `f7718fb` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop. When the run waits for a machine for more than 20 minutes, write that down and go on.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Write into the progress log how much memory is free, and that other containers run there, without their names.
7. Run `python tools/ci.py all`, with the variable `DOTNET_PROCESSOR_COUNT` set to 8 for that command. It must pass before you change anything. When one test alone fails and passes at a second run of its part, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. Run `python tools/ci.py apk`. This computer built both apps in PLAN-23. When it cannot any more, section 4 says what holds.
9. Read the last entries of `build/deploy/test-releases.md`: which version runs in the test environment, and what the last step left there. Write both into the progress log, without an address and without a name. No command goes to the host.
10. Create `reports/plan24-progress.md` with the start time, what you found for AC-24-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-24-rider-service-request`.
2. Commit `docs/plans/PLAN-24-rider-service-request.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-24 plan and prompt`. Record its hash for AC-24-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder (AC-24-b). Every container, file and database of this step ends with the step.

1. **The scratch folder.** Put a copy of the repository into `build/plan24`. PLAN-23 found that no stage reads such a folder and that your program lets you remove it (D-579). Look once whether that still holds.
2. **The stage `server` here.** Take the seconds of each part from the run of P-0, and do not run the stage again for this. What does the test program take from the variable? Try one class of tests with it and without it. What does `tools/ci.py` need to set it by itself? A machine of the pipeline has 4 processors: does anything change there?
3. **The header.** Start the server as a trial does, and read the header `Date` of its answers: of a success, of a refusal, of an answer with the status 204, and of the settings for an app. Which form does it have? What does the proxy of an environment do with that header, by its settings under `deploy/`? What do the servers of the integration tests send? Where does the core read an answer, and what does it have of its headers there? What reads the form of the header without a new package?
4. **A wrong clock in a test.** A test of the core and a widget test in which the played server says another time than the moved clock of the phone, an hour ahead and an hour behind. What does `Countdown` need, so that it ends at a moment of the server?
5. **The estimate at a running server.** With the records of the trial `trip`: the answer for two points, with the form of an amount, the line and `endsAt`. Each refusal as the server writes it, with its status, its code, its words in both languages and its headers: a pickup point outside every zone, no route, two points closer than 50 metres, the limit of the questions, and the route service stopped. When does an answer have no item?
6. **The request at a running server.** The answer 201. The same key twice. A second key while a trip is open. An estimate that was used, and one that ended, with the life of an estimate shortened in the settings of this server alone. A type that was switched off. The limit of an hour. What does each refusal say, and in which order do they come?
7. **The two moments.** Read `moments.requestedAt` and `moments.searchingAt` of a real trip at its first search, and after a driver took it and gave it back. Which test of the trips can hold them, and how does it see the fail when a scratch copy of the server sets another moment?
8. **The trip as the channel tells it.** Which events come to the rider for a request, an acceptance, a trip that is given back, the end of a search and a cancellation, and which `sequence` has each? What do `GET /trips/{id}` and `GET /trips/current` answer after each? What does a live value do with them?
9. **The sheet.** The home with both points, three service types with long names, the numbers of the route, cash, the sentence and the button, at 130 percent on 360 by 640 in both languages. What fits into 60 percent of the screen, what scrolls, and how does `MapWithSheet` keep one button in sight?
10. **The map.** The line of an estimate between the two markers, and the whole of it above a sheet that changes its height. What does the played map tell a test of the line? Does `packages/maps` lack anything for it?
11. **The numbers.** An amount as the server writes it, whole and with decimals, with 18 digits, in groups of three, without a float. The word after a number in Arabic for 1, 2, 3, 11 and 100 passengers and minutes: what do the ARB files and `python tools/texts.py check` need for such forms?
12. **The played parts.** What does the played server need for the estimate, the request with its key, the open trips, the reading and the cancellation, with every answer of PLAN-24 §3.6 and §3.8? How does a test move a trip to its next state and tell the event, so that the `sequence` is right?
13. **The home of today.** Which tests of PLAN-23 say that the home with both points shows no route, no fare and no button? List them: they change by a decision of this plan.
14. **A trial in the rider app.** An empty file of a trial in `apps/rider/tool` that holds the state of the app with a real core, outside a screen. What do `tools/live_trial.py`, the support of the trials in `packages/core`, the analysis and `python tools/app_rules.py` need for it? Run the stage `apps` with it.
15. **The search time of a trial.** Give the server of a trial a row of `cfg.dispatch.search_timeout_s` with 30, as the trial `apps` gives its server another limit of the messages. Does a search end after it? How long does the trial wait for its first estimate?
16. **The reading of the open trips.** What does `GET /trips/current` answer for a rider who is registering, and what does the home do with a refusal of it?
17. Write all of it into the progress log: what each try showed, and which fact of PLAN-24 §2 was wrong. Remove the containers, the databases and the scratch files.

### P-3 The ground: the stage `server` and the guard at the server

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. The cap of the stage `server` in `tools/ci.py` (PLAN-24 §7 item 17), as PLAN-24 §3.16 says, with tests in `tools/tests`: a computer with 32 processors, one with 8, one with 4, and a variable that somebody set. The command that the tool prints names the variable.
3. The test of the server for the two moments (PLAN-24 §7 item 17), where P-2 found its place: a first search, and a search after a driver gave the trip back. See it fail in a scratch copy whose server sets another moment. No line under `src/` changes.
4. Run the stage `server` whole, without setting the variable yourself. Write the seconds of each part into the progress log, and count the free ports at its end, as the guide says. This begins AC-24-u and AC-24-m.

### P-4 The time of the server

1. The time of the server in `packages/core` (PLAN-24 §7 item 1), as PLAN-24 §3.1 says: measured where an answer arrives, and told to whoever compares a moment of the server with now.
2. The played server gets a clock of its own (PLAN-24 §7 item 15), which a test sets apart from the clock of the phone.
3. Tests of the core: the newest answer counts. A success and a refusal both count. An answer without the header, one with a header that cannot be read, and an answer that is not the server's, as the page of a proxy, change nothing. Before the first answer the difference is zero. A phone whose clock jumps is right again after the next answer. Nothing of it is stored, and nothing of it is in the log. This begins AC-24-c.

### P-5 The numbers on a screen

1. The forms of PLAN-24 §3.2 in `packages/ui` (PLAN-24 §7 item 2), with the words that they need in both ARB files, as the guide says for a text of an app.
2. Tests, in both languages: a whole amount, one with decimals, one of 18 digits, one below zero, and a currency without a name. A distance below a kilometre, at one, and above it. A duration below a minute, and of an hour and more. A capacity of 1, 2, 3, 11 and 60. Every number has Western digits. This is AC-24-d.

### P-6 The codes and the played parts

1. The codes of the errors that the app decides by, in the core: those of PLAN-24 §3.6, of §3.8 and of §3.11.
2. The played server learns the estimate, the request with its key, the open trips, the reading of a trip and the cancellation (PLAN-24 §7 item 15), with every answer of PLAN-24 §3.6 and §3.8. A test moves a trip from state to state, and the played channel tells it as the real one does.
3. Tests in `packages/core`: each method of the client that this plan uses against the played server, with each refusal, the same key twice, and a trip through each state. This is AC-24-t.
4. Run the stage `apps`.

### P-7 The app: the estimate on the home

1. The state of the estimate in the rider app (PLAN-24 §7 item 3): it asks with both points, again when a point or the language changes, and shows the answer for the two points of now alone.
2. S-R-07 in the sheet of the home (PLAN-24 §7 item 4), as PLAN-24 §3.3 and §3.4 say, with the line on the map. The tests of P-2 item 13 say from now on what the home shows.
3. Widget tests with the played parts, in both languages: the list in the order of the answer, the first type selected, and a tap on another one. The name, the capacity and the estimated fare of each, with the name of the amount in both languages and no other word for it. The distance, the duration, cash and the sentence. The line and both markers, whole. A changed point, with an answer for the points of before that comes last. A change of the language. A new answer with the selected type, and one without it. The sheet with three types at 130 percent. This is AC-24-e and AC-24-f.

### P-8 The app: the end of an estimate, and what stands in its way

1. The end of an estimate (PLAN-24 §7 item 5), in the time of the server.
2. Each row of the table in PLAN-24 §3.6 (PLAN-24 §7 item 6).
3. Widget tests with a moved clock, in both languages: an estimate that ends while the sheet shows it, with the button off, no question by itself, and a new estimate after the press. The same with a phone an hour ahead and an hour behind. Each row of the table, with the points that can still be changed, the map without a line and the button off. The limit with its time counted down, and no question before its end. This is AC-24-g and AC-24-h, and it ends AC-24-c.

### P-9 The app: the request

1. The request (PLAN-24 §7 item 7), as PLAN-24 §3.7 says.
2. Each row of the table in PLAN-24 §3.8.
3. Widget tests that read what the played server got: one press with its body and its key. Two presses. A request without an answer and a new try, with the same key, and one trip. A request whose answer was lost although the trip exists: the new try shows that trip. A changed selection after a failure, with a new key. Each refusal of the table: the new estimate that requests nothing, the list that is loaded again, the open trip that is found, and the limit. No way of this step sends a request without a press. This is AC-24-i and AC-24-j.

### P-10 The app: the open trip and the wait

1. The open trip that the app follows (PLAN-24 §7 item 8), as PLAN-24 §3.9 says: found with `GET /trips/current`, held as a live value, and let go when the rider saw its end.
2. The place of the trip with S-R-08 (PLAN-24 §7 item 9), as PLAN-24 §3.10 says.
3. Widget tests with the played channel and a moved clock, in both languages: the place after a request, with everything that PLAN-24 §3.10 lists and nothing that it excludes. The time of the search from second to second, on a phone with a right clock and on one that is an hour off. An event that changes the state. The channel away, with a change that shows after the pause of the setting, and the notice. A reading that is older than the state. The app hidden and back. A search after a driver gave the trip back: on the place, and after a start of the app. A first search that is never told so. Each row of the table of states. This is AC-24-k and AC-24-l, and it ends AC-24-m.

### P-11 The app: the cancellation, and the new request

1. The cancellation in the search (PLAN-24 §7 item 10), as PLAN-24 §3.11 says.
2. "No driver found" and the way to a new request (PLAN-24 §7 item 11), as PLAN-24 §3.12 says.
3. Widget tests, in both languages: the question with "no" and with "yes". The body of the cancellation. The home after 204, with its points. `trips.invalid_transition`, after which the place shows the trip as it is. No answer, with the trip as it was. The end of a search on the place, with both ways. To request again: the home with the places of the trip, the type selected when the new estimate has it and the first one otherwise, and no request before the press. The same after a start of the app, with places that the memory has no name for. This is AC-24-n and AC-24-o.

### P-12 The app: a trip that has a driver

1. What the place shows from `Accepted` on (PLAN-24 §7 item 12), as PLAN-24 §3.13 says. Nothing of rule 10.
2. Widget tests, in both languages: each of the four states, a completed trip, a trip that the administration cancelled, and one that another phone of the rider cancelled, each with what the table says and without a driver, a vehicle, a code, a button that cancels, a payment or a rating. This is AC-24-p.

### P-13 The app: the home with an open trip

1. The link on the home (PLAN-24 §7 item 13), as PLAN-24 §3.14 says.
2. Widget tests, in both languages: a start of the app with an open trip, with the home that can be used before the answer and the link after it. A start without one. The channel that connects again, after a loss and when the app comes back to the front. An event for a trip that the app does not follow. The link in each state, and after an end that nobody saw. The sheet without the pin, the search and the button while a trip is followed. That the app asks for the open trips at the moments of PLAN-24 §3.9 and at no other. This is AC-24-q.

### P-14 The app: places, leaks, pictures and rules

1. The place of the trip in the navigation, with its line in `places_test.dart` and the cases of `navigation_test.dart`: without a trip, for somebody who is registering, and for a blocked account.
2. Every new screen and state is in `playedScreens`. The words of every screen (PLAN-24 §7 item 14) are in both ARB files.
3. The tests of the leaks: nothing new in a store of the phone, and no place, no line of a route, no estimate, no trip and no key in the log of an app.
4. Run `python tools/texts.py check`, `python tools/app_rules.py` and `python tools/pictures.py`. Look at each new picture in both languages, and repair what a person would not accept: a text that is cut, a button below the edge, a number in the wrong direction, a sheet that hides a marker.
5. Run the stage `apps`. This is AC-24-r and AC-24-s.

### P-15 The trial

1. The trial `waiting` in `tools/live_trial.py`, with its file (PLAN-24 §7 item 16), as PLAN-24 §3.20 says, and with what the tests of the tool need. It prints no place, no code, no number and no token. When P-2 showed that its file cannot stand in the rider app, it stands in `packages/core`, drives the client and a live value, and the report says so.
2. Run `python tools/maps.py start`, unless the services ran before you came. Run `python tools/live_trial.py waiting` twice. Then the trials `maps` and `trip`, then `python tools/maps.py stop` unless the services ran before, and then `python tools/live_trial.py`, which runs `apps`, `sending` and `notifications`. Write the time of each into the progress log. This is AC-24-v.

### P-16 What must not have changed

1. Look at `git diff --stat` against `main`: no file under `src/`, neither file under `api/`, no page of the panel, neither the list of the permissions nor the roles, no state of a trip and no way between two states, and nothing that the driver app shows.
2. Run `python tools/ci.py apk`: both apps build, and each has the permissions that `apps/permissions.json` says, without a new one.
3. Run the tests of the tools. With P-18 this is AC-24-w.

### P-17 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 the trial `waiting`, with what it needs and how long it takes. In section 3 the new files. In section 6 a request on a device: how to try it on a phone against the test environment, and that nobody did. In section 7: the time of the server and who must use it, a number on a screen, the estimate and the request on a screen with the key of a press, the open trip that an app follows with the place into which PLAN-25 builds, and a trial that drives the state of an app. In section 8 the stage `server` on a computer with many processors, a computer that slept in the middle of a stage, and the messages of the new checks. In section 11 the trial `waiting` at an environment.
2. **`docs/spec/`:** F-02, F-04 and F-05 as they are built in the app, with the criteria that this plan completes on the screen. In `05-trip-lifecycle.md` the sentence about the two moments of a search. In `02-conventions.md`, in section 15, the time of the server, the key of a press, and what the phone does not keep of a trip. In `08-screens.md` what S-R-05, S-R-07 and S-R-08 show now, where the file says what is built. The words of PLAN-24 §3.23 in `01-glossary.md`. In `09-non-functional.md`, at N-08, what this plan built, without a change of a status. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-24 §7, with the limits that moved (PLAN-24 §7 item 18), and these points of PLAN-24 §3: the time of the server from the header, and the clock of the phone that decides nothing; the forms of the numbers; the estimate that is asked with both points, and its one name; cash that is said and not chosen; the end of an estimate without a question by itself; the rider who confirms what he sees; one key for a press; the refusal of an open trip that leads to that trip; one open trip that the app follows until the rider saw its end; the place of the trip without an identifier in its address; the time of a search without its end; a new search that is known from the two moments, with the test of the server; the cancellation in the search with one reason and one question; the way from "no driver found" to a new estimate; what the place shows from `Accepted` on; the link on the home in place of the trip points; the exception for an old app version in PLAN-41; the stage `server` with 8 at one time; and the scratch folder. Say at D-568 which decision of this plan takes its place.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether the waiting screen shows how long a search may still take: `Team`, before PLAN-44. The default: no, it shows how long the search has run, and the total search time is sent to no app;
   - whether the app asks for a new estimate by itself when one has ended: `Team`, before PLAN-44. The default: no, the rider presses;
   - whether a rider who cancels in the search is asked for a reason: `Team`, before PLAN-25. The default: yes, with the choice of S-R-10, and until then every such cancellation carries `rider_changed_mind`;
   - whether the rider app follows more than one open trip: `Team`, before PLAN-44. The default: no, it follows the newest one, and the setting stays at 1;
   - whether the app opens the place of an open trip by itself when it starts: `Team`, before PLAN-44. The default: no, the home shows the link;
   - how an amount is written for a rider, with its groups and the name of its currency: `Team`, before PLAN-25. The default: what the decision for PLAN-24 §7 item 2 says;
   - where the time of the server comes from when the rider app runs in a browser: `Team`, before PLAN-72. The default: from the same header, which the server opens to the browser;
   - what tells an app that a search is a new one, when a booking becomes a request: `Team`, before PLAN-60. The default: a sign of its own in the answer of a trip, which that plan adds.

   Leave `Q-126` and `Q-179` open with their defaults, and write at each what PLAN-24 built on it. Leave `Q-133` open, write at it what PLAN-24 §3.19 says, and move its line "Needed before" to PLAN-41. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-24-x.

### P-18 Pipeline, request and checks

1. Run `python tools/ci.py all` on this computer until it passes, without setting the variable yourself. Write the times of the stages into the progress log. Section 4 says what holds when the stage `server` fails by a test of an earlier plan.
2. Count the free ports after the stage `server`, as the guide says. Write the number of P-3 and the number now into the progress log. This ends AC-24-u and AC-24-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan for secrets over the commits of this branch, as PLAN-23 did it: the archive that `ci.yml` names, checked by the hash that `ci.yml` has, in a container of an image that the repository pins, without a network. Pull no image of the scanner. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and that no line of the server and no permission changed.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the three parts of `server`, `apps`, `secrets` and `deploy` are all green. A job that is red is never merged over. A job that the pipeline stopped at its limit is started anew once, and its two times go into the report. A test of an earlier plan that fails there by chance is repaired in a commit of its own, without expecting less than before.
7. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-19 Final report and merge

1. Write `reports/plan24-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test: that a rider with a driver sees the state alone until PLAN-25, that no phone showed a screen of this plan, and that no person requested a trip;
   - what exists: the time of the server, the forms of the numbers, S-R-07 with the request, the open trip, the place of the trip with S-R-08, the cancellation, the way to a new request, the link on the home, the trial, the cap of the stage, and the tests by kind;
   - the table AC-24-a … AC-24-z with Pass, Fail or "not yet", and its evidence;
   - the criteria of F-02, F-04 and F-05, one line each: built at the server before, completed on the screen here, or the plan that completes it. N-08 with what was built, and with the status that it had;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-24 §7, each in one line, with their numbers in the register;
   - where you left PLAN-24 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-24 §2 was wrong. What the header really has behind the proxy, and what the server answers for each refusal;
   - the screens: each new one with its states, and where its pictures are;
   - **the host of the owner:** that nothing went there before this file, what P-20 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the stage `server` on this computer: the seconds of each part in P-0, in P-3 and at the end, the free ports in P-3 and at the end, how many runs failed, and by which tests;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now: where the scratch folder stood and that it is gone, and the folders of earlier plans that stay;
   - what a later plan must know: for PLAN-25, the place of the trip and the state that it watches, where the driver, the vehicle, the code, the reasons, the payment and the rating go, the cancellation that carries one reason until then, the forms of an amount and of a time, and the time of the server for the age of a place; for PLAN-26, the notifications of a search that have no screen yet; for PLAN-28, how the wait of a rider looks from the other side, and the time of the server for a deadline; for PLAN-41, the exception of `Q-133` with every path of an open trip; for PLAN-43, how many questions and readings one request makes; for PLAN-44, a request on a real phone and a phone with a wrong clock; for PLAN-60, the two moments of a search; for PLAN-72, the header in a browser;
   - readiness for PLAN-25 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, and the scratch folder of this plan. When you may not remove the folder, leave it and say so in one line of your final reply.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`. When section 4 leaves the merge to the owner, merge nothing and go to the final reply.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-24-y.

### P-20 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار», and only after the merge. Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before: it should be the merge of PLAN-23.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of D-480 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. A restart of the whole host is no such release: D-553 says when you may accept one, and without the word of the owner for it this part ends. In every other case this part ends too, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, then `trip`, and then `waiting`, when it passed on this computer. The trial `waiting` is the proof of this plan there: a rider requests, waits while a driver takes the trip and gives it back, sees the end of the search, requests again and cancels. It waits there for the whole search time of that environment, so it takes some minutes. The trial `apps` waits there up to 10 minutes for the limit of the messages. The trials of earlier plans left invented trips there: leave them. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip` or `waiting` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended.
8. How long was the server away? The last release took it away for 24.0 seconds, with two migrations, and this one has none. Write down what the command says. When it is above a minute, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, the result of each trial, and the differences of the neighbour in numbers with what was accepted. No address, no name, no place, no number and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-24-z.

## 6. Done means

- AC-24-a … AC-24-z of PLAN-24 §5 all pass, each with its evidence in the final report. AC-24-u, AC-24-v and AC-24-w may fail only as section 4 says, and AC-24-y and AC-24-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` and the stage `apk` pass on the owner's computer, the trial passes, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty. No line under `src/` and neither file under `api/` changed.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-20.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No request goes out without a press, and none with an estimate that the rider does not see or that has ended. One press makes one trip at most.
- The state of a trip comes from the server alone, and nothing is shown as cancelled before the server said so.
- A phone whose clock is an hour off ends an estimate and counts a search as every other phone.
- No place, no line of a route, no estimate, no trip and no key stands where rule 7 forbids it, and the phone stores nothing new.
- No driver, no vehicle, no trip code, no choice of a reason, no payment and no rating was built, and no line of a test is compiled into the server or into an app.
- No operation, no setting and no permission is new. No page of the panel changed, no permission of staff, no role, no state of a trip and no way between two states.
- Nothing that you started still runs on the owner's computer, nothing was installed there, no setting of Windows changed, nothing of another project was stopped, and the scratch folder of this plan is gone.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <اختيار الخدمة مع السعر التقديري، وطلب الرحلة، وانتظار السائق مع الإلغاء وإعادة الطلب، ووقت الخادم بدل ساعة الهاتف، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، ونتيجة ci.py all وبناء apk والتجربة على حاسوبك>
- ما لا يعمل بعد خارج الاختبارات: <بعد قبول السائق لا يرى الزبون إلا حالة الرحلة حتى PLAN-25، ولم يعرض أي هاتف شاشات هذه الخطة، ولم يطلب شخص رحلة، ولا يوجد تطبيق سائق يقبل>
- الشاشات: <الشاشات الجديدة وحالاتها، ومكان صورها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-02 و F-04 و F-05: <ما اكتمل منها على الشاشة هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-126 و Q-179، وأن استثناء الإصدار القديم في Q-133 انتقل إلى PLAN-41>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة التجارب عليه ومنها تجربة الانتظار، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- مرحلة server على حاسوبك: <زمن كل جزء، وعدد المرات التي فشلت فيها وبأي اختبارات، والمنافذ الحرة بعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <أو «لا شيء من هذه الخطة»، ومجلدا الخطتين 21 و 22 اللذان لم يُسمح بحذفهما>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-25 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan24-final-report.md
```
