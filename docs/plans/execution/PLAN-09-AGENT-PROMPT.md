# PLAN-09 agent prompt — Driver location in the background

You are the implementation agent for **PLAN-09** of the taxi system. Execute this prompt completely in this session.

This plan builds the sending of the driver's location: the part of the driver app that records points, keeps them in a queue and sends them in batches, the foreground service of Android that keeps it alive in the background, and a first receiver on the server. It builds no presence, no check of a point, and no switch between online and offline.

## 1. Situation

- `main` equals `origin/main` at `4563bac`, the merge of PLAN-08, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- A local branch `plan-08-device-trial` holds one commit that the host does not have: the report of the trial of PLAN-08 on an emulator. P-1 brings it along.
- The server has the sign-in of the apps, the panel, the outbox and the three hubs. The module `Tracking` is empty, and no path takes a location.
- Both apps sign in and hold the realtime channel while they are in front. The driver app has the temporary home and knows nothing of a location. The rules APP-1 to APP-5 and the generated files are checked in the stage `apps`, and the permissions of the built apps in the stage `apk`.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- Every CI run uses minutes of the owner's account, and the job `server` alone takes about 10 of them.
- This plan cannot be proven without an Android device. The owner made an emulator with Android 17, and rule 15 says what you may do with it.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts of the apps are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-09-driver-location.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, and the section "For the later plans" of `reports/plan07-final-report.md` and `reports/plan08-final-report.md`. Both expect a service with a core of its own. PLAN-09 §3.2 decides otherwise.
3. `docs/spec/features/F-06-driver-availability.md` and `F-07-live-tracking.md`. In `docs/spec/capabilities/`: BR-2 of `C-10-retention-privacy.md`, and BR-8 and BR-11 of `C-11-security-controls.md`.
4. `docs/spec/02-conventions.md`: sections 4, 7, 11, 13 and 15.
5. The settings `cfg.tracking.*` in `docs/spec/06-settings.md`. S-D-03 and S-D-04 in `08-screens.md`. N-04, N-09, N-11 and N-36 in `09-non-functional.md`. R-05 and R-08 in `10-compliance.md`. `Q-14`, `Q-18`, `Q-20`, `Q-45`, `Q-59` and `Q-82` in `11-open-questions.md`.
6. D-012, D-053, D-074, D-082, D-085, D-117, D-126, D-127, D-128, D-145 and D-148 in `docs/DECISIONS.md`.
7. `docs/reference/BUILD-PLAN.md`: «الإسناد والتتبع اللحظي» and «تطبيقا Flutter». The rows of PLAN-09, PLAN-13, PLAN-17 and PLAN-27 in `docs/plans/ROADMAP.md`.
8. The code of the server: the module `Tracking`, a path of drivers in the module `Identity`, the place, the settings and the caller in `src/Taxi.Shared`, and the commands of `Taxi.Host`.
9. The code of the apps: `packages/core` with `TaxiCore`, the session, the settings and the log; `packages/ui` with the start and the temporary home; `apps/driver` with its Android files; `apps/permissions.json`; `tools/app_rules.py`, `tools/apk_check.py`, `tools/client.py`, `tools/ci.py`, `tools/live_trial.py` and `tools/pictures.py`.

**Precedence:** this prompt and PLAN-09, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-09, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-09 §6 lists what waits for later plans. The only new path is the batch of locations, the only new table is the one of the points, and the only new command is `location-report`. The server checks no point and keeps no presence.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-09)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them. `Q-20` and `Q-45` stay open: you build on their defaults and say so.
5. **Names.** The path, the settings and the error codes come from PLAN-09 §3 and the specification. The Arabic words come from PLAN-09 §3.12 and the glossary. Do not coin a second name for a thing that has one.
6. **Privacy comes before convenience.** A coordinate is never in a log, on the server or on the phone, and on the phone it is nowhere outside the queue. The queue never outlives its session. The app says what it does with the location before Android asks. No test, no setting and no environment switches a check off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own and never waits for real seconds. A trial is no test, and it may wait. Every new rule, and every check that compares the code with a file, is seen to fail once, in a scratch copy outside the repository.
8. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every test of a screen runs in Arabic from right to left and in English from left to right.
9. **Borders.** APP-1 changes as PLAN-09 §3.3 says, and in nothing else. APP-2 to APP-5 and ARCH-1 to ARCH-13 do not change. One class names the package of the location, and one the package of the queue. The rider app shows nothing new, and changes only where `taxi_core` or `taxi_ui` change for both apps. A module calls another one only through an interface or an event of `Taxi.Shared`. No played source and no test table is compiled into a source project or into an app, and a value that only a trial needs works in a debug build alone.
10. **Packages and Android.** Before you use a package, read its current page: the version that the pinned Flutter accepts, the licence, the publisher, the platforms, the date of the last release, and what it adds to the Android manifest. Before P-2, read the current pages of Android about foreground services of the type location and about the location permissions, for the `targetSdk` that the pinned Flutter sets. Do not trust what you remember of an interface or of a rule of Android: read the documentation and, where it is silent, the code of that version. Take the fewest packages that do the work.
11. **Permissions.** The driver app gets exactly the permissions of the table in PLAN-09 §3.9. The owner gave you this plan with that table, so you need no other word for them. A permission that a package brings beyond the table is removed in the manifest of the app, if the package works without it. The rider app gets none.
12. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, or Dart where it needs the code of the apps. Create and change files with your file tools.
13. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The only credentials in the repository stay those of the local development database.
14. **Network, and the owner's computer.** The package registries of .NET and Dart, what Gradle downloads for a build, the registry of the container image, and GitHub. For reading only: pub.dev and developer.android.com. Nothing else. Install no tool on the owner's computer without his word: no emulator, no system image, no part of an SDK.
15. **The device.** With this prompt the owner allows you to start the emulator that exists on his computer, without a window and with `-read-only`, so that nothing of a trial stays in it, to install the debug builds of this repository there, and to answer the questions of Android there. Use a real phone only if the owner named it in his message: install the debug builds on it, answer the questions of the two apps, and change nothing else. Stop the emulator that you started when no step needs it any more.
16. **Git.** Work on the branch `plan-09-driver-location`, created from the newest `origin/main`. Commit after every step with the message `plan-09: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
17. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green CI run and the trial on the device. Push only what passed `tools/ci.py all` on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-09 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or the database image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- there is no Android device: the owner named no phone that is connected, and the emulator cannot be started. Give the exact message;
- the first try of P-2 fails: on the device, the sending does not live through three minutes with the app hidden and the screen off. Say what you saw. What takes the place of D-012 is a decision of the owner;
- a package does not work without a permission that the table of PLAN-09 §3.9 lacks. Name the permission;
- a part of AC-09-s still fails after your repair, and its cause is outside this repository, like the device itself. Say what you saw.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, the device, resume | `reports/plan09-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try on the device | what the package and Android really do, in the progress log |
| P-3 | Path, receiver, settings | the module `Tracking` with its table |
| P-4 | Description, client, command | the operation in Dart, `location-report` |
| P-5 | The member and its borders | `packages/driver_location`, APP-1 |
| P-6 | Recording and states | the two modes, their paces, the three states |
| P-7 | Queue | the SQLite file and its rules |
| P-8 | Sending, and the session | the batches, the pauses, the end of a session |
| P-9 | Core | the channel in the background, the events of the log |
| P-10 | Android and iOS | the service, the permissions, the notification, the settings of iOS |
| P-11 | The part on the home | the texts, the switch, the pictures |
| P-12 | Search for leaks | AC-09-q |
| P-13 | Trials | the live trial, the tool, the device |
| P-14 | Guide, specification, decisions, questions | the documents of PLAN-09 §4 |
| P-15 | Pipeline, request and green checks | every job green |
| P-16 | Final report and merge | `reports/plan09-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, the device, resume

1. If `reports/plan09-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-09` exists, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-09`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-09 leaves to you or to a default, his text wins: write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `4563bac` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, that the pinned database image is there, and that `flutter --version` shows the pinned version.
7. The device, by rule 15. Write the output of `flutter devices` and of `flutter emulators` into the progress log. A phone that the owner named, and that is there, is the device. Otherwise start the emulator of the owner, and wait until Android has started in it: the one named `Medium_Phone`, which the trial of PLAN-08 used, or the one that is listed if that name is gone. If neither works, stop.
8. Run `python tools/ci.py all`. It must pass before you change anything.
9. Create `reports/plan09-progress.md` with the start time, what you found for AC-09-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-09-driver-location`.
2. Commit `docs/plans/PLAN-09-driver-location.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-09 plan and prompt`. Record its hash for AC-09-b.
3. If the local branch `plan-08-device-trial` has a commit that `origin/main` lacks, and that commit changes only files under `reports/`: bring it onto this branch with `git cherry-pick`, unchanged, as the second commit. It reaches `main` with the request of this plan. If it changes anything else, leave it alone and say so in the final reply. Do not delete that branch.

### P-2 First try on the device

Before anything is built on them, try the package of D-012 and the rules of Android that PLAN-09 §2 names. Use a scratch app outside the repository.

1. Read the pages by rule 10. Write into the progress log the `targetSdk` that the pinned Flutter sets, and what the pages say for it that PLAN-09 §2 does not say.
2. On the device: ask for the location, start the stream with its notification while the app is in front, hide the app, switch the screen off, and count the locations of three minutes.
3. Then find out each of these, and write down what you saw:
   - what the package adds to the manifest: permissions, the service and its type;
   - how the processor stays awake, and which permission that needs;
   - whether one stream can last while the pace of the recording changes, and what happens to the service when one stream ends and another begins in the background;
   - what the stream does when the location is switched off and on while the app is hidden;
   - what happens when the app is removed from the list of recent apps;
   - which time a location carries, and how the package says that a location is a mock one;
   - how the notification gets its texts and its icon, and what a tap on it does;
   - how the package chooses between Google Play services and the location manager, and how that choice can be set.
4. This decides PLAN-09 §7 item 1. If the count of step 2 shows that the sending does not live through the three minutes, stop: section 4.

### P-3 Path, receiver, settings

Build PLAN-09 §3.4 and §3.5 in the module `Tracking`.

1. The first table of the module: its context, the entity of a point and the migration, as the guide says (PLAN-09 §7 item 4). The database itself keeps a driver from having two points with one time.
2. The path, in the group of the drivers, with a name for the Dart client (PLAN-09 §7 item 3). The body is a class and no record. The driver is the caller of `IRequestContext`. Let the database skip what is known while it stores a batch, so that two batches at the same moment cannot store a point twice, and count both kinds for the answer.
3. The limits of the points and of the body. A refused batch stores nothing.
4. Declare the five settings with the limits of PLAN-09 §3.5, for the driver app only. Add the limits to `06-settings.md`, and the row of the new setting.
5. Test AC-09-c, AC-09-d, and what AC-09-e says about the server. Extend the search for leaks of the server now, with a planted coordinate, and see it fail once (AC-09-q).

### P-4 Description, client, command

1. `python tools/api.py write`. Read the change of `api/openapi.v1.json`.
2. `python tools/client.py write`. The tool meets a place for the first time: teach it the form, with a test (AC-09-f).
3. Teach the played server of `taxi_core` the new operation, so that it behaves like the receiver: it keeps each point once.
4. The five settings as typed values of the apps. The test of the values inside the app still passes (AC-09-e).
5. `Taxi.Host location-report` (PLAN-09 §3.15, §7 item 12). The module `Tracking` reads its own table behind an interface of `Taxi.Shared`, the module `Identity` finds the driver, and the host only prints. Test AC-09-g with the command as a process of its own, as `send-test-event` is tested.

### P-5 The member and its borders

1. Create `packages/driver_location` (PLAN-09 §3.2), as the guide says for a new member, and add it to the pipeline. Only the driver app names it.
2. Change APP-1 as PLAN-09 §3.3 says (PLAN-09 §7 item 14). See it fail in the three ways of AC-09-h.
3. The interfaces of PLAN-09 §7 item 7: the source of locations, the store of the points, and what a screen calls. The clock is the one of the package `clock`, as in `taxi_core`.
4. A source that a test plays and a store in memory, in a `testing.dart` of the member, which no app may import.

### P-6 Recording and states

Build PLAN-09 §3.6 and §3.10 above the interfaces.

1. One request to the source for the whole time of the sending. The mode decides which of its locations become points, and a change of the mode leaves the request alone.
2. The paces of both modes, and whether the vehicle moves (PLAN-09 §7 item 5). No point without a measurement, never two points with one time, and only values that a point can have.
3. The three states with their reasons, and what begins again by itself.
4. The wish and the mode, kept with the queue, and what ends them.
5. Test AC-09-i and AC-09-m.

### P-7 Queue

Build PLAN-09 §3.7.

1. Choose the package by rule 10 (PLAN-09 §7 item 2). The same SQL must run in the tests on Windows and on Linux with what the Dart packages bring. If a package needs a tool that the owner's computer lacks, take another one.
2. One class names the package. The store above it has the rules: the order, the deletion after the yes of the server, the age.
3. Test AC-09-j against a real file in a temporary folder.

### P-8 Sending, and the session

Build PLAN-09 §3.8, and what §3.7 and §3.10 say about the session.

1. The loop of the sending, with every row of the table of PLAN-09 §3.8. Take the pauses of the channel (D-145), unless you find a reason for others (PLAN-09 §7 item 6). No row deletes a point because the server refused it.
2. The base of the network never repeats a `POST`. The repeat of a batch is the work of this loop alone.
3. Join the member with the core (PLAN-09 §7 item 8). It follows the session and the settings, and it learns of a sign-out before the tokens are gone. Add to `taxi_core` only what that needs.
4. Test AC-09-k and AC-09-l with the played server and a clock that the test moves.

### P-9 Core

Build PLAN-09 §3.11 (PLAN-09 §7 item 9).

1. `TaxiCore` keeps the channel open while the app is hidden and the member says that the sending is on. Nothing else of PLAN-08 changes.
2. The new events of the log go into the closed list of `taxi_core`. An event has no value, so nothing of a point can reach the log.
3. Correct the comment of `TaxiCore` that expects a second core.
4. Test AC-09-n.

### P-10 Android and iOS

Build PLAN-09 §3.9 and §3.14.

1. The class that names `geolocator` (PLAN-09 §7 item 1), set as P-2 found: one stream, the precise location, the notification with texts that the caller gives, the awake processor.
2. The manifest of the driver app and `apps/permissions.json`, exactly as the table of PLAN-09 §3.9, by rule 11. A small icon of one colour for the notification.
3. Extend `tools/apk_check.py`: the service of the driver app has the type location, and the rider app declares no foreground service. See it fail once.
4. The question about the notification (PLAN-09 §7 item 10), in one place of the driver app.
5. The settings of iOS in the same class, with a test that plays that platform (AC-09-u).
6. Run `python tools/ci.py apk` (AC-09-p).

### P-11 The part on the home

Build PLAN-09 §3.12 (PLAN-09 §7 item 11).

1. The texts in both ARB files, with the words of PLAN-09 §3.12. The texts of the notification come from there too, and reach the member as arguments.
2. The part on the temporary home of the driver app. The home of the rider app does not change.
3. The back button, while the sending is on.
4. Add its states to the played screens, test AC-09-o, write the pictures with `tools/pictures.py`, and look at them.

### P-12 Search for leaks

Extend the searches of PLAN-07 and PLAN-08 for the apps (AC-09-q).

- After a session of the driver app with the sending, a loss of the network and a sign-out, search the log of the phone and both stores for a coordinate, and look into the file of the queue: it is empty.
- See each new part fail once with a planted coordinate.

### P-13 Trials

1. **Live trial (AC-09-r).** Extend `tools/live_trial.py`: a server in `Development` with a database of its own, and the real code of the member with a played source. Points arrive. The server stops, 36 points are recorded, the server starts, and all of them arrive, each once. The driver signs in as a second phone, and the first sending ends. Compare with `location-report`. Put the output into the progress log, without a token and without a coordinate.
2. **The tool (PLAN-09 §7 item 13).** A program of `tools/` that drives `adb`. It starts the server as `tools/live_trial.py serve` does, installs the debug build, signs the driver in, feeds a path of made-up places to an emulator, hides the app, switches the screen and the network, waits, and prints the table of `location-report` for each part. With a phone on a cable it feeds nothing, and reports what the phone measured. It prints no code and no token.
3. **The device (AC-09-s).** Run the five parts on the device of P-0. They wait for real minutes. A part that fails shows a defect: find its cause, repair it with a test that would have found it, and run the part again. If the cause is outside this repository, stop: section 4.
4. **The facts (AC-09-t).** Try each one on the device, and write down what you saw, not what you expected. Where the device cannot show one, write that it was not tried, and why.
5. Stop the emulator that you started.

### P-14 Guide, specification, decisions, questions

1. Write `db/tracking.sql` again with the tool, and check `api/openapi.v1.json` and the Dart client.
2. **`docs/dev/README.md`:** the new member in the map of the repository and among the members of the workspace; APP-1 as it is now; how a later screen starts the sending, stops it and sets its mode; the trial on an emulator and on a phone on a cable, with the tool; what a project for iOS needs; the command `location-report`; the messages of the new checks in the table of the failures.
3. **`docs/spec/`:** the words of PLAN-09 §3.12 in `01-glossary.md`. In `02-conventions.md`, sections 7 and 15 as this plan builds the batch: the one request that an app sends again by itself. In `06-settings.md`, the limits of PLAN-09 §3.5 and the new setting, which §9 of `features/F-07-live-tracking.md` names too. Check that nothing else changed in them.
4. **`docs/DECISIONS.md`:** every choice of PLAN-09 §7; the first receiver in this plan; one member and one program; the queue that belongs to one session; the permissions of the driver app, with the default of `Q-20`; no question about the location all the time; the channel in the background, which adds one sentence to D-148; APP-1.
5. **`docs/spec/11-open-questions.md`:** the questions this plan raises, with the owner `Team`. At least these:
   - whether the driver app asks for the location all the time and for the exemption from the battery saving, and whether the sending begins with the phone, before PLAN-27. Give what AC-09-t found as the reason;
   - what happens when a driver removes the app from the list of recent apps while the sending is on, before PLAN-27;
   - what the system does with a phone whose clock is wrong, before PLAN-17.

   Bring the facts of `Q-82` up to date with the permissions that nobody is asked for, and change neither its question nor its default. Leave `Q-20` and `Q-45` as they are. Update the overview tables, the counts, and the pending table of the register.
6. Run the checker: 24 of 24 (AC-09-w).

### P-15 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass. Write the times of the stages into the progress log, beside the 137, the 58 and the 131 seconds of `server`, `apps` and `apk` before this plan.
2. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
3. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green (AC-09-x).
4. If the job `server` took more than 12 minutes in CI, say so in the final report: a later plan has to divide it before it reaches its limit.

### P-16 Final report and merge

1. Write `reports/plan09-final-report.md`, at most 190 lines:
   - a summary of five lines;
   - what exists: the path, the table, the settings, the command, the member with its parts, the new parts of `taxi_core`, tests by kind;
   - the table AC-09-a … AC-09-y with Pass or Fail and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the new packages (AC-09-v), and the permissions of each built app before and after;
   - your choices of PLAN-09 §7, each in one line, with their numbers;
   - where you left PLAN-09 §3, and why;
   - the trials: what the first try of P-2 showed, what the live trial did, the five parts of AC-09-s with their numbers, and each fact of AC-09-t as seen or as not tried;
   - what the searches of AC-09-q covered, and what they found;
   - what a later plan must know: for PLAN-13, the build that speaks to the test environment, what the reverse proxy lets pass and keeps out of its log, and the tool for a phone on a road; for PLAN-17, the batch, what the first receiver lacks, the times that a point carries, and the idle interval beside the time of the presence; for PLAN-27, how the sending is started and stopped, the questions of S-D-03, and the facts of AC-09-t; for PLAN-28, the channel in the background; for PLAN-29, the mode of a trip; for PLAN-41, the limit of batches; for PLAN-44, what the trial could not measure; for PLAN-45, the permissions for the technical file;
   - readiness for PLAN-10, PLAN-11, PLAN-12 and PLAN-13, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-09-y).

## 6. Done means

- AC-09-a … AC-09-y of PLAN-09 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The only new path is `POST /api/v1/driver/locations`, the only new table is the one of the points, and the only new command is `location-report`. The rider app holds the permissions that it held before.
- The emulator that you started is stopped, and no tool was installed on the owner's computer.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <المسار والمستقبِل الأول، وحزمة موقع السائق، والخدمة الأمامية، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- ما جُرّب فعلاً: <التجربة الحية مع الخادم، وأجزاء التجربة الخمسة على المحاكي أو الهاتف بأرقامها>
- ما كشفته التجربة: <ماذا يحدث عند إزالة التطبيق من التطبيقات الأخيرة، وعند إطفاء الموقع، وفي السكون العميق>
- ما لم يُجرَّب: <هاتف حقيقي، أندرويد أقدم من 12، iOS، أو غير ذلك>
- أذونات تطبيق السائق الآن: <القائمة>
- كيف تجرّبها بنفسك: <ثلاث خطوات: تشغيل الأداة على المحاكي، أو وصل هاتف بالكابل، ثم قراءة location-report>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-10 إلى PLAN-13، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan09-final-report.md
```
