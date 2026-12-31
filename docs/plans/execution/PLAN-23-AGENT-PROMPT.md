# PLAN-23 agent prompt — The rider: the main map, the search and the saved addresses

You are the implementation agent for **PLAN-23** of the taxi system. Execute this prompt completely in this session.

This plan makes the main map the home of the rider app. A pin sets the pickup point, the rider finds the destination by typing, by the pin or by a saved address, and the home shows both points. The server keeps the saved addresses of a rider for their owner alone, and the database removes them with the account. The app may read where the phone is, when the rider allows it. It builds no service type, no estimate and no request, and no page of the panel. After the merge you bring the test environment of the owner to this state and run the trials there.

## 1. Situation

- `main` equals `origin/main` at `5df693c`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has nine plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, the notifications, the trip code with the invoice and the rating, the actual distance with the archive of the tracks, and the registration of a rider with the documents and the deletion of the account. Gate G0 is open by the decision D-259 of the owner.
- **The home of the rider app is a temporary one today.** The server finds places and names points, both apps can show a map, and nothing joins them. No saved address exists, and the rider app may not know where its phone is.
- GitHub gives machines again, and the request of PLAN-22 was merged with green checks. The job `server` has three parts: `checks`, `ar-SA` and `en-US`. The pipeline stops each after 20 minutes. Do not raise that limit.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. It runs `1eb3a2394da2`, the merge of PLAN-21: PLAN-22 was not released there, because the message that started its agent did not name the environment. **You bring it to the merge of this plan in P-20, the last step, when the message that started you names the test environment.** That release brings PLAN-22 too. Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- Three questions of the team come before this plan or stand below it, and all are open: `Q-01`, which gives the saved addresses to the module `Identity`, `Q-10` with the three types, and `Q-95` with the measure of the first letters of a search. This plan builds on their defaults. Do not wait for an answer.
- Later plans stand on this one: the service, the estimate and the request (PLAN-24), the other screens of the rider (PLAN-25 and PLAN-26), the home of the driver (PLAN-27), the riders in the panel (PLAN-34), the load (PLAN-43), the field trial (PLAN-44) and the licensing file (PLAN-45). You build none of them.
- This plan adds four operations for the apps. It gives the module `Identity` one table, one setting and two codes of an error, the workspace of the apps one member, and the rider app two permissions of Android, its real home and three screens.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-22 a run of the stage `server`, with its two cultures, left at least 15,352 of them free, and took 983 to 1,041 seconds. That computer built both apps in the stage `apk`, in 127 seconds.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stand there too: a safety check of your program refuses their removal, and nobody goes around it. Leave all of it.
- A run of the pipeline on the request of PLAN-22 used 33 to 45 minutes of the owner's account. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-23-rider-map-search-addresses.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5, with the rules of the apps. In section 6 an app on an emulator or on a phone, the test apps, the sending of the location on a device and the map on a device. In section 7 a table and its migration, a table that the database keeps from a change, an error code, a setting, a path for riders or for drivers, a request that is sent twice, what a module keeps of a rider, an endpoint, a screen of an app, a map on a screen, a text of an app, a call of the server, a setting that an app reads, the sending of the location, what a project for iOS needs, and a permission of an app. Sections 8 and 9. Section 11, whole.
3. `reports/plan22-final-report.md`, `reports/plan12-final-report.md` and `reports/plan07-final-report.md`, whole. In `reports/plan11-final-report.md` what the search answers and what it tells PLAN-23, and in `reports/plan09-final-report.md` what the package of the location does on a phone and what it brings into an app. For P-20: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «نموذج البيانات», «تطبيقا Flutter», «الخرائط المفتوحة المصدر», and «الأمان والامتثال لشروط الترخيص». In `docs/plans/ROADMAP.md`: the rows that PLAN-23 §2 names. `docs/plans/PLAN-12-maps-in-clients.md` and `docs/plans/PLAN-07-flutter-base.md`: section 3 of each, whole.
5. `docs/spec/features/F-03-address-search.md`, whole. In F-01, F-05 and F-12, and in the capabilities C-01, C-06, C-10, C-11 and C-12, every line about the main map, a saved address, a pickup point, a permission of an app, a language on a screen or a setting that an app reads.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 6, 15, 16 and 17. `04-roles-permissions.md`: RL-1 to RL-8. `06-settings.md` with its rules and its limits. `08-screens.md`: the screens of the rider, and what PLAN-22 built of them. In `09-non-functional.md` N-15, N-30 and N-36 to N-39. In `10-compliance.md` R-08 and R-10.
7. In `docs/spec/11-open-questions.md`: `Q-01`, `Q-10` and `Q-95`.
8. In `docs/DECISIONS.md`: D-114 to D-132, D-184 to D-208, D-259, D-480, D-482, D-514, and D-536 to D-554.
9. The code. `src/Taxi.Modules.Identity`, whole. In `src/Taxi.Modules.Catalog`: the two paths of the search, their settings, and how a setting names the app that receives it. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the errors, the settings for an app, and the check of a caller.
10. `apps/rider`, `packages/core`, `packages/ui` and `packages/maps`, whole, with their tests. `packages/driver_location`: how it reads the phone, and its played source. In `apps/driver` what it shares with the rider app.
11. The tests in `tests/Taxi.IntegrationTests/Identity`, `Catalog`, `Database`, `OpenApi`, `Logs` and `Settings`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`.
12. `tools/live_trial.py` and `packages/core/tool`. `tools/app_rules.py` with its tests, `tools/ci.py`, `tools/apk_check.py`, `apps/permissions.json`, and the manifests of both apps. `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/texts.py` and `tools/pictures.py`. `.github/workflows/ci.yml`. For P-20: `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-23, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-23 §6 lists what waits for later plans. At the server you work in the module `Identity` alone. In the apps you work in the rider app, in the new member, and in `packages/core`, `packages/ui` and `packages/maps` where PLAN-23 §4 names them. In the tools you add what PLAN-23 §4 names, and nothing else. The search of the server stays as it is. The driver app shows nothing new. No page of the panel, no permission of staff, no role, no state of a trip and no way between two states is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and its parts are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-23)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No phone read a location, and no phone showed a screen of this plan. No person searched for a place or saved an address. A test plays the server, the map and the location, and in a picture of a test a plain area stands where the map is. So nobody has seen the main map on a phone, nobody has measured the time of N-38, and the limits of the location are defaults that a phone corrects. The search at the server is the one of PLAN-11, and this plan measured nothing of it. What the trial shows holds for one account at one server, and what P-20 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-23 §3.22 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **A place is a person's.** No place, no text of a search, no result, no description of a saved address and no location of a phone stands in a log, in the text of an error, in an event, in a message of the channel, in an audit entry or in a kept answer. At the server a saved address stands in its row and in the answers to its owner. On the phone none of them is in a store or in the log of an app. A type with a place or a description is a class and no record. The places of a test are invented, and no address of a real person goes into a test, a trial or an environment.
8. **The home waits for nothing.** The main map can be used before a location, a name or a saved address has come, and no screen of this plan fails because the phone gives no location or the server gives no answer. The pin always sets a point. The app asks the phone for the location only after the rider pressed the button for it.
9. **One module, one transaction.** No transaction spans two modules, and none stays open while another module or a service is asked. What two servers may do at one moment is decided by the database, and a test lets them meet.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no service type, no estimate, no route, no distance, no fare, no button for a request, no state "outside the service area", no link to an open trip, no list of last places, no vehicle on the map, no location in the background, and no page of staff. A part that a test plays lives in the tests alone: no line of a test is compiled into the server or into an app.
11. **Real tests, with a clock.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real seconds: this holds for the pause of the search and for the rest of the map. A widget test asks the played parts and nothing real. Every new rule and every new check is seen to fail once, in a scratch copy. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, and a number has the same digits in both. Every screen is tried in both languages, from right to left and from left to right, and a place travels in one form whatever the culture is.
13. **Borders.** ARCH-1 to ARCH-14 do not change. APP-1 changes only as PLAN-23 §3.8 says, and APP-2 to APP-5 stay as they are. Only `taxi_own_location` names the package of the location for the rider app, and only one file of it imports that package. The map asks for no location and shows none by itself. A screen asks the server through `packages/core` alone. At the server only the module `Identity` reads and writes a saved address.
14. **Tools of others.** This plan needs no new package, no new library and no new image. The package of the location is the one that the workspace has already, in the same version. Do not trust a fact of PLAN-23 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or the fingerprint of a key into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-20 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-20 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database for P-2, the containers of the stage and the map services for the trials. A port that you open listens on the loopback of the computer alone. **Put every copy and every scratch file of this plan into one folder inside the repository, `build/plan23`, which git ignores, and remove it at the end:** there your program lets you remove it. P-2 looks first whether a stage reads that folder. At the end nothing that you started still runs, and the report says what the plan left on the disk.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, the archive of the scanner that `ci.yml` names, and GitHub. In P-20 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-23-rider-map-search-addresses`, created from the newest `origin/main`. Commit after every step with the message `plan-23: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the checks of the request and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-23 §3 and §7, and record the decision. Do not ask him for a phone, for an address or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- The map services do not start on this computer, for a cause that this plan did not make. The trials `maps` and `trip` fall away in P-15, the other trials run, and you say so in the first line of your final reply.
- This computer cannot run the stage `apk` any more. Write exactly what is missing, install nothing, and say it in the first line of your final reply. AC-23-m then fails, and the run on `main` is the first build of the apps with their new permissions.
- P-18 counts fewer free ports than AC-23-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-18 gets no machine from GitHub. Section 9 of the guide and D-552 say what holds then: without the word of the owner for it in the message that started you, the request stays open, P-19 writes the report into the branch and merges nothing, and P-20 falls away. The first line of your final reply asks him for his word. AC-23-y and AC-23-z are "not yet" then.
- P-20 meets a stop of PLAN-23 §3.20, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-23-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan23-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the database, the package of the location, the map and the tools really do, in the progress log |
| P-3 | The ground: the codes, the setting, the table | what every later step takes |
| P-4 | The saved addresses at the server | the four paths with their rules |
| P-5 | The deletion, the races and the leaks | no address outlives its account, and none reaches a log |
| P-6 | The descriptions, the client and the core | four operations, a setting, and the played server |
| P-7 | The member for the location | the states, the played source, and APP-1 |
| P-8 | The permissions | the manifest, the reasons, and the built apps |
| P-9 | The marker of the own location | one more kind in the map |
| P-10 | The app: the main map | S-R-05 with the pin, its name and the location |
| P-11 | The app: the search and the pin | S-R-06 |
| P-12 | The app: the trip points | both points on the home |
| P-13 | The app: the saved addresses | S-R-13 |
| P-14 | The app: places, leaks, pictures and rules | the navigation, the played screens, the stages of the apps |
| P-15 | The trial | saved addresses at a running server |
| P-16 | What must not have changed | the comparisons |
| P-17 | Guide, specification, decisions, questions | the documents of PLAN-23 §4 |
| P-18 | Pipeline, request and checks | every job green |
| P-19 | Final report and merge | `reports/plan23-final-report.md`, the merge |
| P-20 | The test environment of the owner | the merge runs there with its trials, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan23-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-23` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-23`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-23 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-01`, `Q-10` or `Q-95`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `5df693c` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop. When the run waits for a machine for more than 20 minutes, write that down and go on.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything. When one test alone fails and passes at a second run of its stage, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. Run `python tools/ci.py apk`. This computer built both apps in PLAN-22. When it cannot any more, section 4 says what holds.
9. Read the last entries of `build/deploy/test-releases.md`: which version runs in the test environment, and what the last step left there. Write both into the progress log, without an address and without a name. No command goes to the host.
10. Create `reports/plan23-progress.md` with the start time, what you found for AC-23-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-23-rider-map-search-addresses`.
2. Commit `docs/plans/PLAN-23-rider-map-search-addresses.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-23 plan and prompt`. Record its hash for AC-23-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder (AC-23-b). Every container, file and database of this step ends with the step.

1. **The scratch folder.** Put a copy of the repository into `build/plan23`, with one C# file and one Dart file that do not build. Run the stage `spec`, the part `checks` of the stage `server`, and the checks of the stage `apps` without its tests. Does any of them read the folder? Can you remove the folder afterwards? When a stage reads it or you may not remove it, use a folder outside the repository for the rest of the plan, and say so in the report.
2. **The ports and the times.** Read in the guide how the ports of the tests are counted. Run the stage `server`, and count the free ports and the seconds at its end. These are the numbers before the plan.
3. **The table.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: a place as two numbers and as a point of the database, a key of the rider with the identifier, and what holds one home and one work for a rider. Two riders with the same identifier. Two homes of one rider at one moment, and two rows for the last free place: what decides, and what does the second request see?
4. **The trigger.** A trigger at the table of the riders that removes the saved addresses when a row gets its deletion, and what refuses a new row for such an account. Delete an account with the server of this branch and with the version at `5df693c` from a scratch copy: are the rows gone with both? What do the migrations of before, their way back and `python tools/db.py check` say to a trigger at an old table?
5. **The setting.** Can the module `Identity` declare a key that begins with `cfg.maps`, and what do the tests of the settings and the settings file ask of it?
6. **The search of the whole database.** Let the test of PLAN-22 that searches every column save addresses with a planted place and a planted description before its deletion: does it find the new table by itself, and in which forms does it look for a place?
7. **The package of the location.** Read `packages/driver_location` and the package itself in the version that the workspace has: how does it tell that nobody was asked yet, that a person refused, that the phone asks no more, that only the approximate location is allowed, and that the location is switched off? How does it give one location, and locations as long as somebody listens? What does it do when the app is hidden? No phone answers here: write down what you read and what no test of this plan can show.
8. **What the package brings into the rider app.** In a scratch copy, let the rider app name the package through an empty member, give its manifest the two permissions, and build it as the stage `apk` does. Which permissions and which services stand in the built app, and what does `tools/apk_check.py` say? What has to be removed, as the manifest removes what the package of the map brings?
9. **A new member.** An empty member `packages/own_location` in the scratch copy: what do the workspace, `tools/ci.py`, `tools/app_rules.py` with its tests, the analysis and the stage `apps` need for it? Break APP-1 on purpose in it, and see the rule fail.
10. **The map.** A marker of a new kind with its picture. A sheet that covers the lower part of the map and changes its height: where does the pin stand, and what does the map tell at its rest? The whole of two places. What does the played map tell a test of each?
11. **The pause of the search.** A widget test with a moved clock: a text below the letters of the setting, a text that grows letter by letter, and two answers that come in the wrong order. Can the client end a question that nobody waits for, or does the screen leave its answer alone?
12. **The name of a point.** The answer of `GET /maps/reverse` in both languages, for a place of the company, for a point without a name, and with the search service stopped. What does the screen do when the language changes?
13. **The size of a screen.** The home with the map, the pickup point and the way to the destination at 130 percent on 360 by 640, in both languages: what fits, and what has to scroll or to shrink?
14. **The played parts.** Does the played server know the two paths of the search? What does it need for the saved addresses, with the two refusals? What does a played location need, so that a test gives each state of PLAN-23 §3.7?
15. **The descriptions and the client.** In a scratch copy: the four operations of PLAN-23 §3.4, one that answers 204 and three with an identifier of the app or of the path. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes.
16. **The home of today.** Which tests of both apps stand on the temporary home, on the entrance to the profile and on the temporary screen of the map? What do they need when the rider app has its real home and the driver app keeps the temporary one?
17. Write all of it into the progress log: what each try showed, and which fact of PLAN-23 §2 was wrong. Remove the containers, the database and the scratch files.

### P-3 The ground: the codes, the setting, the table

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. The two codes of an error with their words in both languages (PLAN-23 §7 item 4), as the guide says for an error code.
3. The setting (PLAN-23 §7 item 5), as the guide says for a setting.
4. The table with its key, its indexes, its trigger and what it refuses (PLAN-23 §7 item 1), as the guide says for a table and for a table that the database keeps from a change. No column of an old table changes.
5. Run `python tools/db.py script` and read what it writes: this migration adds a table, and gives the table of the riders a trigger.
6. Tests: a database with riders of before, and each of them after the migration. The forbidden SQL of PLAN-23 §3.17, as the application is and after a `GRANT`. The way back of the migration. The setting at each of its limits. This begins AC-23-e and AC-23-j.

### P-4 The saved addresses at the server

1. The address in the `Domain` of the module `Identity`, with the rules of its description (PLAN-23 §7 item 3), without a database.
2. The four paths (PLAN-23 §7 item 2), as the guide says for an endpoint and for a path for riders: the account comes from the caller, and never from the body or the address.
3. Tests: an address of each type. Each part of an address changed alone, and all together. A description that is empty, of the longest length, one character longer, with spaces at its ends, with a line break and with a control character. A place at each edge of the earth and outside it, and a type that nobody knows. The order of the list. A second home and a second work, at the making and at a change of a type, and a home that is changed. The limit at 20, with a changed setting, and with a setting below what the rider has. Another rider's identifier on each path, a driver, a rider who is registering, and nobody. The same `POST` twice, the same identifier of two riders, the same change twice, and a second `DELETE`. This is AC-23-c, AC-23-d, AC-23-f and AC-23-g, and it ends AC-23-e.

### P-5 The deletion, the races and the leaks

1. The step that deletes an account stays as it is, unless P-2 showed that it needs a line: the database removes the addresses.
2. Tests: an account with saved addresses is deleted with a session and with the number alone. The test of the whole database with a planted place and a planted description. The number that registers again. The version at `5df693c` on a database of this branch, as in P-2: it signs a rider in, and it deletes an account whose addresses go. This is AC-23-h.
3. Races in which both sides meet each time, a hundred of each pair that AC-23-i names. This is AC-23-i.
4. A test saves, changes and deletes addresses with a place and a description that it can find again, is refused by each rule, and deletes its account. Then it reads the log of the server at its finest level, the bodies of the events and of the stored messages, the kept answers and the audit entries, as rule 7 says. This ends AC-23-j.

### P-6 The descriptions, the client and the core

1. Run `python tools/api.py write` and `python tools/client.py write`. Read the differences: four operations, two codes, and no operation of before with another form. If a tool cannot write one of them, teach the tool, with its tests.
2. The setting of the search in `packages/core`, as the guide says for a setting that an app reads, and the codes of the errors that an app decides by.
3. The played server learns the saved addresses with their rules and their two refusals (PLAN-23 §7 item 17).
4. Tests in `packages/core`: each new method against the played server.
5. Run the stage `apps`. This is AC-23-k.

### P-7 The member for the location

1. The member `packages/own_location` with what the workspace and the tools need for it, as P-2 found. APP-1 gets its new line in `tools/app_rules.py`, with a test that breaks it.
2. Its interface, its states and its one file with the package (PLAN-23 §7 item 6). It asks the phone only when it is told to, gives locations only while somebody listens, and stops while the app is hidden. It stores nothing and writes nothing into the log.
3. Its played source, in its own library for tests, as the other members have one.
4. Tests of the member with the played source: each state of PLAN-23 §3.7 and each way from one to another, the first location, later ones, a listener that goes, and the app that is hidden and comes back. This is AC-23-l.

### P-8 The permissions

1. The two lines of the manifest of the rider app, and what P-2 found to remove. The reasons in `apps/permissions.json` (PLAN-23 §7 item 7). The driver app keeps what it has.
2. The guide says what a project for iOS needs for the location of a rider.
3. Run `python tools/ci.py apk`: both apps build, and each has the permissions that the file says. This begins AC-23-m.

### P-9 The marker of the own location

1. One more kind of a marker in `taxi_maps` with its picture (PLAN-23 §7 item 15), in the colours of the theme. The map still asks for no location.
2. Tests in `packages/maps`: the marker with the played map, and its picture in both modes of the theme.

### P-10 The app: the main map

1. S-R-05 as the home of the rider app (PLAN-23 §7 item 8): the map, the pin as the pickup point, and the ways to the search, to the saved addresses and to the profile. Its texts, as the guide says for a text of an app.
2. The name of the point under the pin (PLAN-23 §7 item 10).
3. The own location on the home (PLAN-23 §7 item 9): the words before the question, each state of PLAN-23 §3.7, the marker, the first location, and the button that brings the map back.
4. Widget tests with the three played parts, in both languages: the home after a sign-in and after a registration. The home before any answer has come, and with a server that answers late. The name after each rest of the map, the newest answer alone, a point without a name, `complete` false, a failure and no connection. Each state of the location, and that the phone is asked only after the button. A first location that is accurate, one that is approximate, and each of them after the rider moved the map. The map that cannot be shown. A change of the language. This is AC-23-n and AC-23-o.

### P-11 The app: the search and the pin

1. S-R-06 (PLAN-23 §7 item 11): the two fields, the question after the letters of the setting and the pause, the results, the saved addresses and the way to the pin.
2. The pin as PLAN-23 §3.12 says.
3. Widget tests with a moved clock, in both languages: a text below the letters of the setting. A text that grows, with one question after the pause. Two answers in the wrong order. The position that goes with a question, with a location and without one. A result with a description and one without. Each state of the table in PLAN-23 §3.11. A tap on a result, on a saved address and on the way to the pin. The pin where it opens, with a name, without one, and without a server. This is AC-23-p and AC-23-q.

### P-12 The app: the trip points

1. The trip points and a chosen place in the rider app (PLAN-23 §7 item 12), in its memory alone.
2. The home with both points: the two markers, the two names, the whole of both, and the ways to change each and to begin anew. Nothing of rule 10.
3. Widget tests: each of the four ways to a point, for the pickup point and for the destination. Both points on the home, a changed one, and a new beginning. The same place for both. A sign-out, after which nothing of them is there. This is AC-23-r.

### P-13 The app: the saved addresses

1. S-R-13 with the form of an address (PLAN-23 §7 item 13): the list, a new address from a chosen point, a change, and a deletion.
2. A place that was chosen in the search can be saved from there.
3. Widget tests, in both languages: the list with each type, and the empty one. A new home, a second home with the question and the change of the old one, and the answer "no". A description that the server refuses. The limit, with the words of the server. A deletion with its question. Loading, a failure and no connection. One tap in the search that fills a field. This is AC-23-s.

### P-14 The app: places, leaks, pictures and rules

1. The places of the app (PLAN-23 §7 item 14): the home, and the screens behind it. The tests that P-2 found to stand on the temporary home say the same as before, each for its app. The cases of `navigation_test.dart`.
2. Every new screen and state is in `playedScreens`. The words of every screen (PLAN-23 §7 item 16) are in both ARB files.
3. The tests of the leaks: nothing new in a store of the phone, and no place, no text of a search, no result, no description and no location in the log of an app.
4. Run `python tools/texts.py check`, `python tools/app_rules.py` and `python tools/pictures.py`. Look at each new picture in both languages, and repair what a person would not accept: a text that is cut, a button below the edge, a word in the wrong direction, a sheet that hides the pin.
5. Run the stage `apps`, and `python tools/ci.py apk` once more with everything in it. This is AC-23-t and AC-23-u, and it ends AC-23-m.

### P-15 The trial

1. The trial `apps` in `tools/live_trial.py` and its file in `packages/core/tool`, as PLAN-23 §3.19 says. It prints no place, no description, no code, no number and no token.
2. Run `python tools/live_trial.py apps` twice, then `sending` and `notifications`. Then run `python tools/maps.py start`, the trials `maps` and `trip`, and `python tools/maps.py stop`, unless the services ran before you came. Write the time of each into the progress log. This is AC-23-v.

### P-16 What must not have changed

1. Look at `git diff --stat` against `main`: no page of the panel, neither the list of the permissions nor the roles, no state of a trip and no way between two states, nothing in a module of the server but `Identity`, and nothing that the driver app shows.
2. Run `python tools/db.py check`, and the tests of the tools. With P-18 this is AC-23-w.

### P-17 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 what the trial `apps` does now. In section 3 the new member and the new files. In section 5 APP-1 as it stands. In section 6 the location of a rider on a device: how to try it on a phone, and what nobody tried. In section 7: a saved address and what goes with its account by the database, in place of the line that names the event for it, the location of the phone on a screen, a screen with a map and a sheet, the search on a screen with its pause, the trip points for the next plan, and what a project for iOS needs. In section 8 the messages of the new checks. In section 11 that a release of this plan brings PLAN-22 to an environment that lacks it.
2. **`docs/spec/`:** F-03 as it is built, with its interfaces, its data and the criteria that wait for a phone or for the owner of `Q-95`. In F-01, F-12 and C-06 every line that waited for the main map or for the saved addresses. In `02-conventions.md`: section 1 with the four operations, section 5 with the two codes, and section 15 with the location of the rider and with what the phone does not keep. In `06-settings.md` the limits of `cfg.maps.saved_addresses_max`. In `08-screens.md` what S-R-05, S-R-06 and S-R-13 show now, where the file says what is built. The words of PLAN-23 §3.22 in `01-glossary.md`. In `09-non-functional.md`, at N-38, and in `10-compliance.md`, at R-08, what this plan built, without a change of a status. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-23 §7, with the limits that moved (PLAN-23 §7 item 18), and these points of PLAN-23 §3: the saved address in the module `Identity`, its three parts, one home and one work, the limit, the identifier that the app makes, the owner alone, the database that removes the addresses with their account in place of the event, the location that is optional and read only while a screen with the map is in front, the accuracy that sets a pickup point, the new member with the change of APP-1, the two permissions, the home that waits for nothing, the pin as the pickup point, the name of a point, the search with its pause, the trip points in the memory alone, what the home does not show before PLAN-24, and the scratch folder inside the repository.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether the rider app may ask for the precise location, or for the approximate one alone: `Authority`, before PLAN-44. The default: the precise one, while the app is in use;
   - whether a saved address stays as long as its account lives: `Authority`, before PLAN-40. The default: yes, until its owner deletes it or the account;
   - whether staff may read a saved address of a rider for a complaint: `Team`, before PLAN-38. The default: no;
   - whether a saved address keeps the name that the map gave its point: `Team`, before PLAN-24. The default: no, the description of the rider names it;
   - whether the server limits the questions of a search for one rider: `Team`, before PLAN-43. The default: no, the app waits between two questions;
   - what the main map does with a location far from the map of the company: `Team`, before PLAN-44. The default: what the decision for PLAN-23 §7 item 9 says;
   - whether the home shows the last destinations of a rider: `Team`, before PLAN-44. The default: no, nothing of a search is kept;
   - whether the driver app reads its own location through the new member: `Team`, before PLAN-27. The default: no, it has its own.

   Leave `Q-01`, `Q-10` and `Q-95` open with their defaults, and write at each what PLAN-23 built on it. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-23-x.

### P-18 Pipeline, request and checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-23-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan for secrets over the commits of this branch, as PLAN-22 did it: the archive that `ci.yml` names, checked by the hash that `ci.yml` has, in a container of an image that the repository pins, without a network. Pull no image of the scanner. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and that the rider app has two new permissions.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the three parts of `server`, `apps`, `secrets` and `deploy` are all green. A job that is red is never merged over. A job that the pipeline stopped at its limit is started anew once, and its two times go into the report.
7. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-19 Final report and merge

1. Write `reports/plan23-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test, that no phone read a location or showed the main map, and that no person saved an address;
   - what exists: the saved addresses with their rules, the trigger, the member for the location, the two permissions, the main map, the search, the pin, the trip points, the screen of the saved addresses, the trial, and the tests by kind;
   - the table AC-23-a … AC-23-z with Pass, Fail or "not yet", and its evidence;
   - the criteria of F-03, and those of F-01, F-12 and C-06 that this plan touches, one line each: built here, or the plan that completes it. N-38 and R-08 with what was built, and with the status that they had;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-23 §7, each in one line, with their numbers in the register;
   - where you left PLAN-23 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-23 §2 was wrong. What the package of the location brings into the rider app, and what you read of it that no test showed;
   - the screens: each new one with its states, and where its pictures are;
   - **the host of the owner:** that nothing went there before this file, what P-20 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the ports and the time of the stage `server`: before the plan and at its end;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now: where the scratch folder stood and that it is gone, and the folders of earlier plans that stay;
   - what a later plan must know: for PLAN-24, where the trip points live and what a chosen place keeps, where the sheet of the services stands on the home, the state "outside the service area" and the link to an open trip that it adds, and the pickup point that came from a location; for PLAN-25 and PLAN-26, where a screen behind the home stands; for PLAN-27, the member for the location with APP-1, the marker of the own location, and the temporary home that goes with it; for PLAN-34 and PLAN-38, that staff have no path to a saved address; for PLAN-40, that the database removes the addresses with their account; for PLAN-43, how many questions a typed text makes; for PLAN-44, N-38, the location of a real phone, and the limits that a phone corrects; for PLAN-45, the two permissions with their reasons for the change file and for R-08;
   - readiness for PLAN-24 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, and the scratch folder of this plan. When you may not remove the folder, leave it and say so in one line of your final reply.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`. When section 4 leaves the merge to the owner, merge nothing and go to the final reply.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-23-y.

### P-20 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار», and only after the merge. Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before: when it is the merge of PLAN-21, this release brings PLAN-22 too.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of D-480 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. A restart of the whole host is no such release: D-553 says when you may accept one, and without the word of the owner for it this part ends. In every other case this part ends too, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, and then `trip`. The trial `apps` is the proof of this plan there, and the first registration with the documents of PLAN-22: a rider registers, saves addresses, deletes the account and registers the number again. It waits there up to 10 minutes for the limit of the messages. The trials of PLAN-21 left one invented trip in its ride there: leave it. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended.
8. How long was the server away? The last release took it away for 21.3 seconds, with four migrations. Write down what the command says. When it is above a minute, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, that PLAN-22 came with it, each command with its result, how long the server was away, the result of each trial, and the differences of the neighbour in numbers with what was accepted. No address, no name, no place, no number and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-23-z.

## 6. Done means

- AC-23-a … AC-23-z of PLAN-23 §5 all pass, each with its evidence in the final report. AC-23-m and AC-23-w may fail only as section 4 says, and AC-23-y and AC-23-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` and the stage `apk` pass on the owner's computer, the trial passes, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-20.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No place, no text of a search, no description of a saved address and no location stands where rule 7 forbids it, and the phone stores nothing new.
- Only its owner reads a saved address, and no address outlives its account, whatever version of the server deletes it.
- The home of the rider app can be used without a location and before any answer, and the app asks the phone only after the rider pressed the button.
- The rider app has two new permissions and no other one, and the driver app has what it had.
- No estimate, no route, no fare, no button for a request, no list of last places and no page of staff was built, and no line of a test is compiled into the server or into an app.
- No page of the panel changed, no permission of staff and no role, no state of a trip and no way between two states. No module of the server changed but `Identity`.
- Nothing that you started still runs on the owner's computer, nothing was installed there, no setting of Windows changed, and the scratch folder of this plan is gone.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <الخريطة الرئيسية بدبوس نقطة الانطلاق، والبحث عن الوجهة، والعناوين المحفوظة، وموقع الهاتف بإذن اختياري، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، ونتيجة ci.py all وبناء apk والتجربة على حاسوبك>
- ما لا يعمل بعد خارج الاختبارات: <لا خدمة ولا سعر تقديري ولا طلب قبل PLAN-24، ولم يقرأ أي هاتف موقعاً ولم يعرض الخريطة الرئيسية، ولم يُقَس زمن فتحها>
- الشاشات: <الشاشات الجديدة وحالاتها، ومكان صورها>
- الأذونات: <إذنا الموقع الجديدان في تطبيق الزبون وسبب كل منهما، وأن تطبيق السائق كما كان>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-03 وما يخص F-01 و F-12 و C-06: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-01 و Q-10 و Q-95>
- خادم الاختبار: <الإصدار الذي يعمل الآن، وأن الخطة 22 جاءت معه، ونتيجة التجارب عليه، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <أو «لا شيء من هذه الخطة»، ومجلدا الخطتين 21 و 22 اللذان لم يُسمح بحذفهما>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-24 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan23-final-report.md
```
