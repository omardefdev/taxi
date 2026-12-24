# PLAN-12 agent prompt — Maps in the clients

You are the implementation agent for **PLAN-12** of the taxi system. Execute this prompt completely in this session.

This plan puts the company's own map in front of people: a map package for both apps over `maplibre_gl`, a temporary map screen in each app, a map component for the panel over MapLibre GL JS with a first page, and the way in which a client learns where the map is. It builds no real screen of a rider or of a driver, no search, no zone and no live map, and it shows no position of a phone.

## 1. Situation

- `main` equals `origin/main` at `23dfcbb`, the merge of PLAN-11, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The repository has the map service with its two styles (PLAN-10), and routes and a search behind the server (PLAN-11). No app and no page shows a map. `packages/maps` holds the credit line alone.
- This plan changes the apps, the server and three tools. It brings the first view of the platform into the apps, and the first scripts into the panel.
- It cannot be proven without an Android device and without a browser. The owner made an emulator with Android 17. Rule 15 and rule 16 say what you may do with it and with a browser of his computer.
- On the owner's computer, outside git, stand two whole builds of the map. The three services of the maps are stopped.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- Every CI run uses about 15 minutes of the owner's account. The jobs `server` and `apps` take 9 and 4 minutes of their 20.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts of the apps and of the panel are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-12-maps-in-clients.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, above all its sections 5, 6, 7 and 10. Section 13 of `reports/plan11-final-report.md`, section 11 of `reports/plan10-final-report.md`, and what `reports/plan07-final-report.md` and `reports/plan09-final-report.md` say for the later plans.
3. `docs/reference/BUILD-PLAN.md`: «الخرائط المفتوحة المصدر», «تطبيقا Flutter» and «لوحة الإدارة بـASP.NET Core MVC». The sentence about gate G0 and the rows of PLAN-12 to PLAN-14, PLAN-23, PLAN-27, PLAN-29 and PLAN-31 in `docs/plans/ROADMAP.md`.
4. In `docs/spec/features/`: sections 3 to 5 of `F-03-address-search.md`, BR-4 and BR-5 of `F-07-live-tracking.md`, BR-1 to BR-3 of `F-08-driver-trip-control.md`. In `docs/spec/08-screens.md`: the rules, and S-R-05, S-R-06, S-D-04, S-A-03, S-A-12 and S-A-14.
5. `docs/spec/02-conventions.md`: sections 13, 15, 16 and 17. N-15, N-36 and N-38 in `09-non-functional.md`. `Q-14`, `Q-90`, `Q-92` and `Q-93` in `11-open-questions.md`.
6. D-010, D-106, D-107, D-116, D-119 to D-125, D-127, D-166, D-167, D-174 to D-178, D-196 and D-198 in `docs/DECISIONS.md`.
7. The code of the apps: `packages/maps`; in `packages/ui` the start with `AppParts`, the temporary home, the theme, the texts and `testing.dart`; in `packages/core` the settings, the address of the server, the client and the log; `apps/driver/lib/location` as the example of a part of one app; the Android files of both apps; `apps/permissions.json`.
8. The code of the server: the module `Admin` with the settings for the apps, the pages of the panel and its style sheet; `src/Taxi.Host/Panel`; `src/Taxi.Shared/Panel`; the tests of the panel in `tests/Taxi.IntegrationTests/Panel`.
9. `tools/app_rules.py` with its tests, `tools/apk_check.py`, `tools/pictures.py`, `tools/device_trial.py`, `tools/live_trial.py`, `tools/maps.py` with `tools/map_style.py`, and `tools/ci.py`.
10. The pages of the two libraries, by rule 10. For `maplibre_gl`: its page at pub.dev with the changelog, its guide with the pages about the start, the styles, the layers, the errors and the performance, and the reference of its classes. For MapLibre GL JS: its releases, the guide from version 5 to version 6, and its pages about the content policy and about text from right to left.

**Precedence:** this prompt and PLAN-12, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-12, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-12 §6 lists what waits for later plans. The only new screen is the temporary one, the only new pages are the two of PLAN-12 §3.8, and the only change of an interface is the part `map` of the settings for the apps. No search, no address under the pin, no zone, no position of a phone.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-12)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them. `Q-93` stays open: you show the map as the style draws it, and say so.
5. **Names.** The properties of `map`, the addresses of the pages and the kinds of a marker come from PLAN-12 §3. The Arabic words come from PLAN-12 §3.11 and the glossary. Do not coin a second name for a thing that has one.
6. **Privacy comes before convenience.** No place is in a log: of a phone, of the server, of the panel, of a trial. The map shows no position of the phone and asks for no location. A request to the map service carries no token and nothing of a person. Nothing is asked of another site at run time. No test, no setting and no environment switches this off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own and never waits for real seconds. The tests play the map. A trial is no test, and it may wait. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
8. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every test of a screen runs in Arabic from right to left and in English from left to right, and every page of the panel is tested in both languages.
9. **Borders.** APP-1 changes as PLAN-12 §3.3 says, and in nothing else. APP-2 to APP-5 and ARCH-1 to ARCH-13 do not change. One file imports the map library. The content policy of the panel widens for a page with a map alone. No played map and no value of a trial is compiled into a release.
10. **Packages and libraries of others.** Before you use `maplibre_gl` or MapLibre GL JS, read their current pages: the newest stable version that the pinned Flutter accepts, the licence, the publisher, the platforms, and what the package adds to the Android manifest and to the build. Do not trust what you remember of an interface, and do not trust a fact of PLAN-12 §2 before P-2 confirmed it: read the documentation and, where it is silent, the code of that version. Take the fewest packages that do the work.
11. **Permissions.** Each app gets exactly the permissions of the table in PLAN-12 §3.3. The owner gave you this plan with that table, so you need no other word for them. Whatever the package brings beyond the table is removed in the manifest of the app, if the map works without it.
12. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. The files of the library of the panel stay byte for byte as they were published. Automation is Python with the standard library, or Dart where it needs the code of the apps. Create and change files with your file tools.
13. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The only credentials in the repository stay those of the local development database. The staff member of the browser trial lives in a database of the trial alone, and nothing of that account is printed.
14. **Network, and the owner's computer.** The package registries of .NET and Dart, what Gradle downloads for a build, the registry of the container images, and GitHub. For this plan also: the registry of npm or the releases at GitHub, for the files of MapLibre GL JS, once. For reading only: the pages of rule 10, developer.android.com and developer.mozilla.org. Install no tool on the owner's computer without his word: no Java, no browser, no driver of a browser, no emulator, no system image, and no part of an SDK.
15. **The device.** With this prompt the owner allows you to start the emulator that exists on his computer, without a window and with `-read-only`, so that nothing of a trial stays in it, to install the debug builds of this repository and of your scratch app there, and to answer the questions of Android there. Use a real phone only if the owner named it in his message: install the debug builds on it and change nothing else. Stop the emulator that you started when no step needs it any more.
16. **The browser.** With this prompt the owner allows you to start a browser that is on his computer, with a folder of its own for its profile outside the repository, which you remove at the end. Never open or read his own profile.
17. **Git.** Work on the branch `plan-12-maps-in-clients`, created from the newest `origin/main`. Commit after every step with the message `plan-12: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
18. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green CI run and the two trials. Push only what passed `tools/ci.py all` on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-12 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or an image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- the Java with which Flutter builds the apps is older than 21. Say which one it is. Installing a Java is the owner's decision;
- there is no Android device: the owner named no phone that is connected, and the emulator cannot be started. Give the exact message;
- the first try of P-2 fails on the device: the map does not draw there in any way of drawing that the package and the emulator offer, or its Arabic names are not joined. Say what you saw. What takes the place of D-010 is a decision of the owner;
- the package does not work without a permission that the table of PLAN-12 §3.3 lacks, without Google Play services, with the pinned Flutter, or with Android 8.0 as the oldest one. Name what it asks for;
- the library of the panel cannot be had as files whose licence lets them stand in the repository, or it needs a part of another site to draw Arabic;
- a part of the device trial still fails after your repair, and its cause is outside this repository, like the device itself. Say what you saw.

A browser that cannot be driven is no reason to stop: AC-12-r says what happens then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, the device, the browser, resume | `reports/plan12-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try of the two libraries | what they really do, in the progress log |
| P-3 | The server: where the map is, and how it opens | the two values, and `map` in the settings for the apps |
| P-4 | The core of the apps: the map of the settings | the address and the first view as the apps read them |
| P-5 | The map package: borders, the played map, the map itself | APP-1, the interface, the states, the credit |
| P-6 | The map package: markers, line, pin, view | the abilities with their tests |
| P-7 | The style and its clients | the order of the names, checked |
| P-8 | The temporary map screen | the part and the screen in both apps, with pictures |
| P-9 | The built apps | permissions, parts, sizes |
| P-10 | The device trial | pictures and numbers from the device |
| P-11 | The panel: the files of the library | the files, their check, their addresses |
| P-12 | The panel: the content policy | the mark and the two policies |
| P-13 | The panel: the component and its two pages | the component, `/admin/map`, the trial page |
| P-14 | The browser trial | pictures and the list of requests |
| P-15 | Guide, specification, decisions, questions | the documents of PLAN-12 §4 |
| P-16 | Pipeline, request and green checks | every job green |
| P-17 | Final report and merge | `reports/plan12-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, the device, the browser, resume

1. If `reports/plan12-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-12` exists, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-12`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-12 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for `Q-93`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `23dfcbb` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Read in `flutter doctor -v` which Java builds the apps. If it is older than 21, stop: section 4.
7. `python tools/maps.py list` must show a live build with its three parts. Start the services with `python tools/maps.py start`, and ask them with `python tools/maps.py ask`. They stay running for this plan, and P-17 stops them.
8. The device. If the owner named a phone and `adb devices` shows it, take it. Otherwise list the emulators and start the one that is there, as rule 15 says. Wait until it has started. Write its name and its Android into the progress log.
9. The browsers. Write into the progress log which browsers the computer has, with their versions. Start none yet.
10. Run `python tools/ci.py all`. It must pass before you change anything.
11. Create `reports/plan12-progress.md` with the start time, what you found for AC-12-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-12-maps-in-clients`.
2. Commit `docs/plans/PLAN-12-maps-in-clients.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-12 plan and prompt`. Record its hash for AC-12-b.

### P-2 First try of the two libraries

Before anything is built on them, try both in scratch folders outside the repository (AC-12-c).

1. Read the pages by rule 10. Choose the versions (PLAN-12 §7 item 1): the newest stable one of each that fits, on this day.
2. The device. Make a small app in a scratch folder with the package and with its property for a build without Google Play services. Run `adb reverse` for the port of the map service, and show the Arabic style of `Development`.
3. Does the map draw? Try the ways of drawing that the package and the emulator offer, and write down which work. Take pictures of the first view of PLAN-12 §3.2 and of a street, and look at them: are the Arabic names joined, and do they run from right to left? Show the English style once.
4. Add a line and a picture of your own, made at run time, below the first layer whose identifier begins with `name-`. Do the names stay above them?
5. Read the built app with `aapt2`: which permissions, which services and which other parts does the package bring, with its property and without it? What is the oldest Android that it accepts? How much larger is the app?
6. Read the log of the phone while the map moves and while the line is drawn. Does a place stand there, or an address with one? Find what bounds it (PLAN-12 §7 item 10). Look at what the library keeps on the phone, and how large that may grow.
7. How does the package say that the style is loaded, that the map is at rest, and that it failed? Stop the map service once and look.
8. The browser. Put the files of the library into a scratch folder, with a page that has no script inside, and serve the folder from this computer with the content policy of PLAN-12 §3.8. Begin with the fewest words and add one only when the browser refuses something. Write down the words that were needed.
9. Open the page in a browser of the computer, with a profile of its own (rule 16). Does the map draw the Arabic style, with joined names, without a part of another site? Does it draw without a window? Can you drive the browser without a new program: open a page, wait, read a value of the page, list its requests, take a picture (PLAN-12 §7 item 14)?
10. Write all of it into the progress log. Remove the scratch folders and the scratch app from the device. If something of section 4 holds, stop.

### P-3 The server: where the map is, and how it opens

Build the part of the server in PLAN-12 §3.2.

1. The two values of the configuration (PLAN-12 §7 item 2), with those of `Development` in `appsettings.Development.json`, and the refusal to start without them elsewhere. A wrong form of a value is refused too, with a message that names the value.
2. The part `map` in the answer of `GET /public/app-config`, with the three properties of PLAN-12 §3.2, the same for both apps.
3. `python tools/api.py write` and `python tools/client.py write`. Read what changed in `api/openapi.v1.json` and in the Dart client.
4. Test AC-12-d, under both cultures: a number of the first view is written the same under each.

### P-4 The core of the apps: the map of the settings

Build the part of the apps in PLAN-12 §3.2.

1. In `packages/core`: what the settings say about the map, as one value that a screen reads: the address of the style of a language, and the first view. A kept copy without `map` gives none.
2. The check of the address, as the address of the server is checked: whole, and with TLS unless the build is a debug build. A refused address writes an event into the log of the app, without the address.
3. Test AC-12-e.

### P-5 The map package: borders, the played map, the map itself

Build PLAN-12 §3.3 for the workspace, PLAN-12 §3.6, and the first, the sixth and the seventh row of the table in PLAN-12 §3.4.

1. `packages/maps` names the library and what it needs beside it (PLAN-12 §7 item 3). Both apps name `taxi_maps`. Change `MEMBERS` and the rule of APP-1 in `tools/app_rules.py`, with tests, and see the rule fail twice (AC-12-f).
2. The interface between the package and the library, and the one file that imports the library (PLAN-12 §7 item 4). The played map in the part of the package that only tests use.
3. The map: the style of the language from the value of P-4, the first view, the gestures of PLAN-12 §3.4, and the limits of the zoom (PLAN-12 §7 item 7). A change of the language brings the other style.
4. The states (PLAN-12 §7 item 8), with the words of PLAN-12 §3.11 in both files of the texts and a way to try again.
5. The credit above the map, from `mapCredit`, in the look of PLAN-12 §7 item 6. The line and the sign of the library itself do not show beside it.
6. Test the first half of AC-12-g, and AC-12-i.

### P-6 The map package: markers, line, pin, view

Build the other rows of the table in PLAN-12 §3.4.

1. The markers (PLAN-12 §7 item 5): the four kinds, drawn by the package from the colours of the theme, as one set that a screen gives and changes.
2. The line: the reading of the text with six decimals, and the line below the first layer of names. Take the sample from the tests of the server, so that both sides read one text alike (AC-12-h).
3. The pin, and the place under it at each rest.
4. The view: to a place, to the whole of a line or of some places with a margin, and with a covered part.
5. Everything that a screen gave is shown again after a new style.
6. Test the rest of AC-12-g.

### P-7 The style and its clients

Build PLAN-12 §3.5.

1. The check of the order in `tools/map_style.py`, with tests. See it fail with a layer of names that has another beginning, and with one that stands too early (AC-12-l).
2. `maps/style.json` passes it as it is. If it does not, repair the style, write both styles again with `python tools/maps.py use`, and say so in the report.

### P-8 The temporary map screen

Build PLAN-12 §3.7.

1. The part and the screen in `packages/maps` (PLAN-12 §7 item 9), and their place in the parts of both apps. The texts go into both files of the texts, and `python tools/texts.py write` writes their class.
2. The route: the app asks through `packages/core`, as every screen does. The two codes get their words, and the map stays as it was.
3. The tests in both apps, in both languages, with the played map and the played server. The tests that search the log of an app run over this screen too, with places that nothing else has (AC-12-t).
4. `python tools/pictures.py` writes a picture of the part and of the screen in each state. Look at them in both languages (AC-12-j).

### P-9 The built apps

Build the rest of PLAN-12 §3.3.

1. The property of Gradle in both apps. What the package brings beyond the table is removed in the manifest of the app, and each permission of the table has its reason in `apps/permissions.json` (rule 11).
2. `tools/apk_check.py` checks that the rider app holds no part of Google Play services. See the check fail once.
3. Run `python tools/ci.py apk`. Write the size of each app before and after into the progress log (AC-12-k).

### P-10 The device trial

Build the device trial of PLAN-12 §3.9 (PLAN-12 §7 item 13).

1. The trial of the map beside the trial of the location: a server of its own with the three running services behind it, both apps as debug builds, the sign-in of a rider and of a driver of the trial, and the temporary screen in Arabic and in English.
2. The pictures: the first view, a street, and a route between two places of the map. Look at every picture, and write into the progress log what you saw in each (AC-12-m).
3. The numbers. Count what each app asked of the map service, by kind. Prove that the app asked nothing but the server and the map service, by a means that sees every connection of the app. Stop the map service and start it. Exchange the build and go back. Measure the time until the map is shown. Search the log of the phone for the places of the route (AC-12-n).
4. Run `python tools/device_trial.py --quick trip`: the driver app still sends its location (AC-12-w).
5. Add the trial to the guide and to the table of the commands in P-15.

### P-11 The panel: the files of the library

Build the first two points of PLAN-12 §3.8.

1. Fetch the files of the version of P-2 from the place of PLAN-12 §7 item 1, and compare them with the hashes that this place publishes. Put them into the module `Admin` unchanged, with their licence, and write their version and their hashes into a file beside them.
2. A check of the pipeline compares the files with that file. See it fail with one changed byte.
3. The server gives the files under the addresses of PLAN-12 §7 item 11, with the type of each kind. A browser may keep them, and a page may not. Add their addresses to the list of `PanelRules` that fits them.
4. If the scan for secrets trips over a file of the library, give the scan the narrowest exception: this one file, by its path. Say so in the report.
5. Test AC-12-o.

### P-12 The panel: the content policy

Build the point about the content policy in PLAN-12 §3.8.

1. The mark of a page with a map, and the two policies in the step of the host that writes the headers. The wider one has the words that P-2 found, with the address of the map service from the configuration.
2. A test goes through every page of the panel that exists: without the mark it has the header of PLAN-06 word for word. A test reads every view: none holds the text of a script or of a style, or a handler of an event (AC-12-p).

### P-13 The panel: the component and its two pages

Build the rest of PLAN-12 §3.8.

1. The component (PLAN-12 §7 item 12): the part of a view with its attributes, and one script of our own as a module. Its texts go into both files of the texts of the panel.
2. The four abilities, the buttons on the side of the language, and the notice without scripts or without WebGL 2.
3. The page `/admin/map` for every signed-in staff member, and the trial page for `Development` alone.
4. Test AC-12-q with the helpers of the panel tests, in both languages.

### P-14 The browser trial

Build the browser trial of PLAN-12 §3.9 (PLAN-12 §7 item 14).

1. One command: a server with a database of its own, a staff member whom the trial makes with `add-staff` and who sets the account up and signs in through the pages, as a person does, and the browser of P-2 with a profile of its own.
2. `/admin/map` in Arabic and in English, and the trial page with two markers, the line of a route that the server gave, and a pick. Take a picture of each, and look at it.
3. List every request of the pages, and what the browser reported against the content policy. Read the two fields after the pick (AC-12-r).
4. If P-2 found no browser that can be driven: write the steps of this trial for the owner into the guide and into the report, and mark AC-12-r as not proven.

### P-15 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 5, APP-1 as it is now. In section 6, the map on an emulator and on a phone, with `adb reverse`, and the two trials with their commands. In section 7: how a screen shows a map, how a page of the panel shows one, how a script of the panel is added, how the library of the panel gets a new version, and what an iOS project needs for the map. Add the commands to their table, the new files to the map of the repository, and the messages of the new checks to the table of the failures.
2. **`docs/spec/`:** the words of PLAN-12 §3.11 in `01-glossary.md`. In `02-conventions.md`: section 15 says what an app asks of the map service beside the server; section 16 says where a client learns the address and the first view, and that the names of the style stand last; section 14 gets the scripts of the panel and its two content policies. In `09-non-functional.md`: N-15 says what the two lists prove, and that a public page with a map repeats them (AC-12-s). The header of a feature does not change.
3. **`docs/DECISIONS.md`:** every choice of PLAN-12 §7; the map address and the first view from the configuration of the server; the map without a position of the phone; the change of APP-1; the build without Google Play services; the order of the names; the temporary screen and the temporary page; the library of the panel inside the repository; the two content policies.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises, with the owner `Team`. At least these:
   - which place and which zoom a map opens with in the test environment and in production, before PLAN-13;
   - on which phone the map is shown at gate G0, because only an emulator has drawn it, before PLAN-13;
   - whether iOS 15.5 becomes the oldest iOS, because the map package asks for it and N-36 names iOS 15, before the plan that makes the iOS project.

   Leave `Q-93` as it is. Update the overview tables, the counts, and the pending table of the register.
5. Run the checker: 24 of 24 (AC-12-v).

### P-16 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass. Write the times of the stages into the progress log, beside the 147, the 58 and the 124 seconds of `server`, `apps` and `apk` in the report of PLAN-11.
2. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. Beside the files of the library, nothing that was fetched is in it.
3. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green.
5. If the job `server` or the job `apps` took more than 12 minutes in CI, say so in the final report: a later plan has to divide it before it reaches its limit.

### P-17 Final report and merge

1. Write `reports/plan12-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists: the part of the server, the package with its abilities, the temporary screen, the component with its pages, the checks, the two trials, tests by kind;
   - the table AC-12-a … AC-12-x with Pass, Fail or "not proven", and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the packages, the library and the files from outside (AC-12-u);
   - your choices of PLAN-12 §7, each in one line, with their numbers;
   - where you left PLAN-12 §3, and why;
   - the first try: what each library really did, and which fact of PLAN-12 §2 was wrong;
   - the device trial: the device, the pictures with what was seen in each, and the numbers of AC-12-n;
   - the browser trial: the browser, the pictures, the requests, and the content policy;
   - N-15: what the two lists prove, and what stays open;
   - the permissions and the sizes of both apps, before and after;
   - what is not proven: no real phone, no iOS, and whatever a trial left open;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-13, the two values of the server with the address that the styles carry, the port for `adb reverse`, the page `/admin/map`, and that the log of the proxy must not join the address of a client with the tiles that it asked; for PLAN-14, the pick and the markers of the component, and what a page with a drawing still needs; for PLAN-23 and PLAN-27, how a screen shows a map, and that a position of the phone on the map changes a rule of PLAN-09; for PLAN-29, the line and what a map that turns needs; for PLAN-31, the mark of a page with a map, the rules of a script, and what the realtime channel adds to the content policy; for PLAN-41, the two content policies and how the library gets a new version; for PLAN-45, the licences;
   - readiness for PLAN-13 and PLAN-14, with the questions that come before each;
   - timing: start, end, time spent waiting for the device, time spent waiting for the owner, and the CI minutes used.
2. Stop the emulator and the browser that you started, remove the profile of the browser and the builds of the trial from the device, and stop the three services of the maps.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
6. Check that local `main` equals `origin/main` and that the working tree is clean (AC-12-x).

## 6. Done means

- AC-12-a … AC-12-x of PLAN-12 §5 all pass, each with its evidence in the final report. Only AC-12-r may be "not proven", and only for the reason that it names.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No app has a permission beyond the table of PLAN-12 §3.3, and no page without a map has another content policy than before.
- The emulator and the browser that you started are stopped, the scratch folders and the profile of the browser are gone, and nothing was installed on the owner's computer.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <حزمة الخريطة في التطبيقين، والشاشة المؤقتة، ومكوّن خريطة اللوحة وصفحته، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- المكتبات: <إصدار maplibre_gl وإصدار MapLibre GL JS وترخيص كل منهما>
- الخريطة على الجهاز: <اسم الجهاز، وهل الأسماء العربية متصلة، وزمن ظهور الخريطة، وأين الصور>
- الخريطة في المتصفح: <اسم المتصفح، وهل نجحت التجربة أم بقيت خطوات عليك>
- ما يطلبه كل تطبيق من الشبكة: <الخادم وخدمة الخريطة فقط، مع الأعداد>
- الأذونات وحجم التطبيقين: <ما أضيف وما لم يُضف، والحجم قبل وبعد>
- ما لم يُثبت بعد: <لا هاتف حقيقي، ولا iOS، وما تركته تجربة>
- ما بقي على حاسوبك: <وكيف يُحذف>
- كيف تجرّب بنفسك: <ثلاث خطوات: تشغيل الخدمات والخادم، فتح «الخريطة» في التطبيق، فتح /admin/map>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-13 و PLAN-14، والأسئلة التي تسبق كلاً منهما>
- التقرير النهائي: reports/plan12-final-report.md
```
