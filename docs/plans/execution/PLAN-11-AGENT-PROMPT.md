# PLAN-11 agent prompt — Maps: routes and search

You are the implementation agent for **PLAN-11** of the taxi system. Execute this prompt completely in this session.

This plan gives the server routes and a search: the route data with OSRM and the search data with Photon as two more parts of a map build, the two services, the exchange of all parts together, the part of the server that calls them, the places table of the company, and three paths for the apps. It builds no screen, no page of the panel, no fare, no dispatch and no matching of a driven trace.

## 1. Situation

- `main` equals `origin/main` at `0365f22`, the merge of PLAN-10, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The repository has the map of PLAN-10: the folder `maps/`, the tool `tools/maps.py`, and the map service. It has no route and no search. The module `Catalog` is empty, and the server has never called another service.
- On the owner's computer, outside git, stand two builds of the tiles with their extracts. The map service is stopped, or it runs.
- This plan changes the tool of the maps and the server. In the apps it changes only the Dart client that is written from the description of the interface.
- It needs the image of OSRM, one image with Java, the program of Photon, and the search data of the country, once. Rule 14 says what the owner allows.
- The owner's computer runs Windows with Docker. CI runs on Linux, builds no map data, and starts neither of the two services.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- Every CI run uses about 14 minutes of the owner's account, and the job `server` alone more than 8 of its 20.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. Everything in the repository is in English, except the Arabic words that PLAN-11 names and the Arabic texts of its tests and lists.

## 2. Read first, in this order

1. `docs/plans/PLAN-11-routes-search.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, above all its sections 4, 5, 7 and 10, and section 11 of `reports/plan10-final-report.md`.
3. `docs/reference/BUILD-PLAN.md`: «الخرائط المفتوحة المصدر» with «خطة التشغيل», the server of the maps in «البنية التشغيلية والنشر», and the two lines about routes and the search in the list of gate G0. The rows of PLAN-11 to PLAN-15, PLAN-18, PLAN-21, PLAN-23 and PLAN-29 in `docs/plans/ROADMAP.md`.
4. In `docs/spec/features/`: `F-03-address-search.md` whole; sections 3 to 5 of `F-04-fare-estimate.md`; BR-5 of `F-07-live-tracking.md`; BR-1, BR-2 and section 7 of `F-08-driver-trip-control.md`. In `docs/spec/capabilities/`: sections 3 and 4 of `C-02-dispatch-modes.md`.
5. `docs/spec/02-conventions.md`: sections 1, 4, 5, 13, 15 and 16. The rows `cfg.maps.*` and the section "Limits" in `06-settings.md`. The row of `perm.catalog.place.manage` in `04-roles-permissions.md`. S-A-14 in `08-screens.md`. N-12, N-13 and N-16 in `09-non-functional.md`. `Q-01`, `Q-29` and `Q-90` in `11-open-questions.md`.
6. D-011, D-024 and D-166 to D-183 in `docs/DECISIONS.md`.
7. The maps in the repository: `maps/`, `tools/maps.py` with `tools/map_sources.py` and its other parts, `tools/tests`, and `.gitignore`.
8. The code of the server: the module `Tracking` as the example of a module with a table, a path, settings and a command; the empty module `Catalog`; `src/Taxi.Shared` with the place, the settings, the errors, the audit log and the permissions; `src/Taxi.Host` with its commands and `appsettings.Development.json`; the test of the leaks of the locations in `tests/Taxi.IntegrationTests/Tracking`.
9. `tools/api.py`, `tools/client.py` with its tests, `tools/live_trial.py` and `tools/ci.py`.
10. The pages of the tools, by rule 10. For OSRM: its releases, its guide, the pages of its tools and of its HTTP interface, and its page about the service with the environment variables. For Photon: its releases, its guide, its pages about the usage and about the interface, and the announcement of its data files with the page of their host.

**Precedence:** this prompt and PLAN-11, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-11, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-11 §6 lists what waits for later plans. The only new paths are the three of PLAN-11 §3.11, the only new table is the one of the places, and the only new commands of the host are the three of PLAN-11 §3.9. No screen, no page of the panel, no fare, no zone, no dispatch, and no matching of a trace.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-11)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them. `Q-01` and `Q-29` stay open: you build on the default of `Q-01` and say so.
5. **Names.** The paths, the operations, the properties, the settings, the codes and the commands come from PLAN-11 §3 and the specification. The Arabic words come from PLAN-11 §3.15 and the glossary. Do not coin a second name for a thing that has one.
6. **Nothing of a request is kept.** No search text and no coordinate is in a log: of the server, of a service, of the tool, of a trial. No search text is stored anywhere. A played answer in a test holds public map data alone. No test, no setting and no environment switches this off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own and never waits for real seconds. The tests of the server play the two services, and the tests of the tool play Docker and the downloads. A trial is no test, and it may wait. Every new check is seen to fail once, in a scratch copy outside the repository.
8. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every rank of the search has a case in Arabic and one in English.
9. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. Only `Catalog` knows the two services, and another module reaches a route through the interface of `Taxi.Shared` alone. No member of the Dart workspace gets a package. In the apps only the Dart client changes that is written from the description of the interface. No played answer is compiled into a source project.
10. **Tools of others.** Before you use OSRM or Photon, read their current pages: the newest stable release, its licence, its commands and options, and its HTTP interface. Pin each image by its digest, and the program by its SHA-256. Do not trust what you remember of an option, a path or an answer, and do not trust a fact of PLAN-11 §2 before P-2 confirmed it: read the documentation and, where it is silent, ask the tool for its help. Before you take a package of .NET for the calls, read its current page, its licence and its publisher, and take none where the platform has what is needed.
11. **Nothing that is built or fetched enters the repository.** No route data, no search data, no archive, no program, no downloaded file and no extract is committed.
12. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every text file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library. The tests and the checks of the pipeline run under Python 3.12. A command that only a developer runs may need a newer Python, and then it says so. Create and change files with your file tools.
13. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The only credentials in the repository stay those of the local development database. The addresses of the two services are no secret, and nothing else joins them in the configuration.
14. **Network, and the owner's computer.** The package registries of .NET and Dart, the registry of the container image of the database, and GitHub with its registry of containers and its releases. For this plan also: Geofabrik, for the small extract of the first try, and the host of the data files of Photon. For reading only: the pages of rule 10. With this prompt the owner allows the image of OSRM, one image with Java, from the registry of the database image or from the one of GitHub, the program of Photon, a small file of search data for the first try, and the search data of the country up to 2 GB, once. Install nothing outside Docker. Remove the containers and the scratch folder of the first try. Keep the images, the program and the data: the build of every month needs them.
15. **Git.** Work on the branch `plan-11-routes-search`, created from the newest `origin/main`. Commit after every step with the message `plan-11: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
16. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green CI run and the trial through a real server. Push only what passed `tools/ci.py all` on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-11 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or an image cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- the disk has less than 15 GB free;
- the program of the search or the file of its data cannot be fetched after three tries. Name the file, its address, and the place where the owner can put it by hand;
- no published file of search data covers Syria, or the smallest one that does is larger than 2 GB. Give its size, and name the other way of PLAN-11 §6. The choice is the owner's;
- the first try of P-2 shows that a tool cannot do what PLAN-11 §3 fixes. Say what you saw;
- a search text or a coordinate stays in the log of a service, and nothing that you found stops it.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, the builds, resume | `reports/plan11-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try of the two tools | what they really do, in the progress log |
| P-3 | The tool: sources, pins, checks | the fetching with its checks |
| P-4 | The route data | the route data of the live build, with their record |
| P-5 | The search data | the archive of the live build, with its record |
| P-6 | The two lists | search cases and route cases, with their checks |
| P-7 | The two services | both running on the live build, and asked |
| P-8 | Builds and the exchange | two whole builds, the exchange, the way back |
| P-9 | The server: configuration and calls | the two addresses, the rules of a call |
| P-10 | The server: routes for the other modules | the interface with its tests |
| P-11 | The server: the places table | the table, the service, the three commands |
| P-12 | The server: the search and the address of a point | the form, the ranks, the answers |
| P-13 | The server: the three paths | paths, settings, code, description, Dart client |
| P-14 | The trial through a real server, and the measures | the trial as one command, the numbers |
| P-15 | Guide, specification, decisions, questions | the documents of PLAN-11 §4 |
| P-16 | Pipeline, request and green checks | every job green |
| P-17 | Final report and merge | `reports/plan11-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, the builds, resume

1. If `reports/plan11-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-11` exists, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-11`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-11 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for `Q-01`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `0365f22` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Write into the progress log how much of the disk is free, where Docker keeps its data, and how much memory Docker may use. The builds of this plan want 6 GB of it: say so in the log if Docker has less.
7. `python tools/maps.py list` must show the two builds of PLAN-10, and their two extracts must lie in the folder of the sources. If they are gone, build them again as section 10 of the guide says, and write that into the log. If the map service runs, leave it running.
8. Run `python tools/ci.py all`. It must pass before you change anything.
9. Create `reports/plan11-progress.md` with the start time, what you found for AC-11-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-11-routes-search`.
2. Commit `docs/plans/PLAN-11-routes-search.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-11 plan and prompt`. Record its hash for AC-11-b.

### P-2 First try of the two tools

Before anything is built on them, try OSRM and Photon in a scratch folder outside the repository (AC-11-c).

1. Read the pages by rule 10. Choose the versions (PLAN-11 §7 item 1): the newest stable release of each on this day. Write the digests of the images and the SHA-256 of the program into the progress log. Look once more whether the project of Photon publishes an image of its own.
2. OSRM: build a small extract of Geofabrik, by the three steps of MLD with the car profile of the image. Write down the commands, the time and the memory of each step, the files that the service needs, and how the tool says that its data are whole.
3. Ask the service for: a route with its whole line in the form with six decimals; a route from a place that is farther from every road than the radius of the request; a table from several places to one, with durations and distances, once with a radius for the place of arrival that it cannot meet; and a route between two places that no road connects, if the extract has such a pair. If it has none, say so, and take the form of that answer from the documentation. Write down the status and the body of each kind of answer, and which `code` means what. An error has the status 400 here, also when the service works well.
4. Read the standard output of the service after these requests, without the switch of its guide and with it. Does a request stand there, with its coordinates?
5. Photon: find on the host of its data files the smallest file of JSON lines, and the smallest one that covers Syria (PLAN-11 §7 item 2). Try the address of a file for the country alone by the pattern of PLAN-11 §2 first, then the one of its region, then the one of its continent. Write down their names, their sizes, their days, and what stands beside them. If the smallest file that covers Syria is larger than 2 GB, stop: section 4.
6. Import the smallest file with the languages `ar` and `en`. Find the way to read a Zstandard file without a new program on this computer: Python has it from 3.14 on, and CI never runs this step. Write down the command, the time, the memory, and the size of the data folder.
7. Pack the data folder into one archive. In another container, unpack it into a place inside that container, and start the service there. Does it start, and does it answer? This decides PLAN-11 §7 item 3. If it does not, find the nearest way that keeps the search data of a build as one file that never changes, and write down why.
8. Ask the service for: a text; a text with one wrong letter; a text with a language that was not imported; a point; and its state. Write down the status and the body of each kind of answer, and which values say what a place is: its name, its street, its quarter, its town, its kind.
9. Read what the service wrote into its log after these requests. Does a text or a coordinate stand there? Find what stops it. If nothing does, stop: section 4.
10. How does each service tell that it is ready, and which data it has (PLAN-11 §7 item 8)?
11. Write all of it into the progress log. Remove the containers and the scratch folder. If a tool cannot do what PLAN-11 §3 fixes, stop: section 4.

### P-3 The tool: sources, pins, checks

Build PLAN-11 §3.2, and the rows of the pipeline in PLAN-11 §3.14 that belong to the tool.

1. The two images in `maps/compose.yaml`, pinned by their digests, and the version of the program of the search with its SHA-256 in a file of the folder of the maps.
2. The fetching: the program, checked against that hash, and the file of the data, checked against the MD5 of its host, both into the folder of the sources. The rules of PLAN-10 hold: a file is whole only after its check, a second run fetches nothing, and a file that a person put there is taken when its hash is right (AC-11-d). Test it with files that the test writes and a download that the test plays.
3. The checks of the pipeline: the pins with the hash of the program, and nothing that is built or fetched in git. See each one fail in a scratch copy: an image without its digest, a file of route data, and the program (AC-11-j).
4. Fetch the program and the data now. A slow download is no reason to stop. A failed one is tried three times.
5. The commands of the tool grow in the steps P-4 to P-8 (PLAN-11 §7 item 4). After each step every command and every test of PLAN-10 still works.

### P-4 The route data

Build PLAN-11 §3.3.

1. One command builds the route data of a build that has tiles. It reads the name of the extract from the record of the tiles, compares the MD5, and refuses another file (AC-11-e). The three steps run in the container, on the folder of the outputs (PLAN-11 §7 items 3 and 5).
2. The record of the part (PLAN-11 §7 item 6).
3. Build the route data of `syria-2026-12-22`. Write the time and the memory of each step, and the size of the data, into the progress log.
4. Tests with a played container: the command refuses an extract with another MD5, and a step that fails leaves no data that look whole.

### P-5 The search data

Build PLAN-11 §3.4.

1. One command builds the search data of a build: the import of the country alone with the two languages, in a container, then the archive with its record and its SHA-256 (AC-11-f). If the file of the data covers more than the country, the tool may keep the lines of the country as a file of the sources, so that the next import reads less.
2. The measure of the Arabic spellings. Write at least 15 Arabic texts that name places of the map in another spelling: with ا in place of أ, إ or آ, with ي in place of ى, with ه in place of ة, with the marks of the vowels, with the tatweel, and without ال. Give each the place that it means. Import once without the token filter and once with it, ask both indexes, and count. Keep the better index, and write both numbers into the progress log (PLAN-11 §7 item 5). The texts become cases of the list of P-6.
3. Build the search data of `syria-2026-12-22`. Write the time, the memory, the size of the archive and the number of its places into the progress log.
4. A test with a played container: an import that fails leaves no archive that looks whole.

### P-6 The two lists

Build PLAN-11 §3.13.

1. The two lists in the folder of the maps (PLAN-11 §7 item 14). Take every case from the map data of the build: a place or a road that the extract names, never one from memory alone. Give each case the name of its city, so that a person can read the list.
2. The run of a list against a part, as the check of its build. The run of any file of the same form against the running services, with a report of the shares.
3. The check of the pipeline for the form, the numbers and the kinds of the two lists (PLAN-11 §3.14).
4. Run both lists. Every case of a whole name must pass, and every route case. When one does not, find out whether the case is wrong or the data, and change a case only when the case is wrong. Write the share of each other kind into the list as its floor, and into the progress log, with the number of letters that the cases of the first letters needed (AC-11-g).
5. See a build fail twice: with a case whose place does not exist, and with a route case whose bound cannot hold.

### P-7 The two services

Build PLAN-11 §3.5.

1. The two services in `maps/compose.yaml` (PLAN-11 §7 item 7): each on the data of the build that the tool names, with one port for this computer alone, with the limit of the table for the route service, and with what P-2 found for the logs. The route service reads its data and cannot write them. The search service unpacks its archive as P-2 found.
2. The start and the stop of all three services are the two commands that exist. `docker compose -f compose.dev.yaml up -d --wait` still starts the database alone.
3. The command that asks the map service grows: it also asks the route service and the search service for what the server needs, and compares the data of each with the records.
4. The check of the logs: 100 requests to each of the two services, with digits and a text that nothing else has, and then a reading of both logs (AC-11-h).

### P-8 Builds and the exchange

Build PLAN-11 §3.6.

1. A whole build: the command of PLAN-10 that builds now makes all three parts, and the list of the builds shows which parts each one has.
2. The exchange takes a whole build alone, writes the styles as before, and starts the two services again on the data of that build. The rule of the two builds covers every part.
3. Give `syria-2026-12-21` its two parts, so that two whole builds stand.
4. The measure of the exchange grows. Requests to all three services run without a pause while you exchange and go back. Count them and the failed ones for the map service, and measure the longest time without an answer for each of the two other services (AC-11-i).
5. Tests with files that the test writes: a build without one of its parts cannot become live, a third build removes the parts of the first, and an exchange removes nothing.
6. Run the whole build once for real, from the extract that is there. It makes a third build with all its parts and removes the parts of the build that is not live. Write its time into the progress log.

### P-9 The server: configuration and calls

Build PLAN-11 §3.7. From here on the work is in `src/` and `tests/`.

1. The two values of the configuration (PLAN-11 §7 item 9), with the addresses of the compose file in `appsettings.Development.json`, and the refusal to start without them elsewhere (AC-11-k).
2. In `Catalog`, one place for each service that makes its calls: the limits of time, the kinds of a failure, the warning, and the pause after failures (PLAN-11 §7 item 10). The pause reads the time from `TimeProvider`, and its test moves the clock.
3. Switch off the log of the HTTP client for the two services. Keep the address out of every exception that leaves this place.
4. A number in an address has a point and Western digits under every culture. The tests run under `ar-SA`, where a number is written in another way.
5. The played services of the tests (PLAN-11 §7 item 15): answers that you recorded from the real services in the steps before, with public map data alone, in the test projects. An answer that no real service gave you is written by the documentation, and marked so. No test starts a container beyond the database. No test reads the addresses of `appsettings.Development.json`: a test that forgot its played service must fail, and must not reach a real service that happens to run.
6. Test AC-11-l.

### P-10 The server: routes for the other modules

Build PLAN-11 §3.8.

1. The interface and its types in `src/Taxi.Shared`, and its one implementation in `Catalog`.
2. The route: the request with the radius of 1,000 metres for every place, and with the whole line in the form with six decimals. Read the `code` of the body: "no route" and "no road near a place" come with the status 400, and they are answers and no failures.
3. The travel times: one request for all places of departure, with durations and distances, and with the radius for the place of arrival alone. Do what P-2 showed for an arrival that is too far from a road.
4. The line and the distance as the crow flies in `src/Taxi.Shared`, with tests.
5. Test AC-11-m.

### P-11 The server: the places table

Build PLAN-11 §3.9.

1. The entity, the first database context of `Catalog`, the migration and `db/catalog.sql`, as section 7 of the guide says (PLAN-11 §7 item 11).
2. The interface of the places in `src/Taxi.Shared`, and the service in `Catalog`: the permission, the limits, the code of PLAN-11 §3.12, and the audit entries.
3. The three commands of the host. The file of `add-places` is one that a spreadsheet program can write, with or without the mark at its start.
4. Test AC-11-n.

### P-12 The server: the search and the address of a point

Build PLAN-11 §3.10.

1. The form of a text as one function, with a test for each row of its table.
2. The places in memory, the ranks and the order (PLAN-11 §7 item 12).
3. The call to the search service: the text in the form that P-5 decided, the language, the limit, the position, and the kinds of places. How a result becomes a name and a description (PLAN-11 §7 item 13).
4. The answer to a search: the places of the table first, no place twice, the cut, the short text, the long text, and `complete`.
5. The address of a point.
6. Test AC-11-o and AC-11-p.

### P-13 The server: the three paths

Build PLAN-11 §3.11 and PLAN-11 §3.12.

1. The two settings with their limits and their receivers, and the new code (AC-11-s).
2. The three paths, with the operations and the properties of PLAN-11 §3.11.
3. `python tools/api.py write` and `python tools/client.py write`. Read what changed in `api/openapi.v1.json` and in the Dart client. These are the first parameters of a query: add a test of the generator for an Arabic text and for a number, and repair the generator if it needs it (AC-11-q).
4. The test of the leaks, like the one of the locations: plant digits and a text, send every kind of request, answered and failed, and read the log at its finest level (AC-11-r).
5. Run the stages `server` and `apps`.

### P-14 The trial through a real server, and the measures

1. One more trial in `tools/live_trial.py` (PLAN-11 §7 item 16): a server with a database of its own, beside the three services of P-7 on the live build. A rider signs in through `packages/core` and asks the three paths with the cases of the two lists.
2. Stop the search service, ask, and start it. Stop the route service, ask, and start it. Ask both again (AC-11-t).
3. Read the logs of the server and of both services for the planted values.
4. Take the measures of AC-11-u, and write them into the progress log.

### P-15 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** section 10 with routes and search, for somebody who has never built them: the first build of the two parts, the build of every month, the exchange with its pause, the two lists and the run of a file of the company, what a server of the maps needs as you measured it, the tools and the sources with their licences, and how to remove what a build left on a computer. In section 7: how another module asks for a route, how a call to another service is added by the rules of PLAN-11 §3.7, and how places are added. Add the commands to their table, the new files to the map of the repository, and the messages of the new checks to the table of the failures.
2. **`docs/spec/`:** the words of PLAN-11 §3.15 in `01-glossary.md`. In `02-conventions.md`: the three paths, the form of a line, the answer that is not complete, the new code, and the rule that no search text and no coordinate is in a log of a service. In F-03: the failure flow of the search as PLAN-11 §3.10 has it. The header of a feature does not change, because the checker holds its plans to PLAN-01: that the page of the places comes with PLAN-14, and the route path of F-08 with this plan, stands in the register of the decisions and in the final report. In `06-settings.md`: the limits of the two settings. In `09-non-functional.md`: N-12 and N-13 name PLAN-11 for the measure and PLAN-44 for the lists of the company, and no longer PLAN-10.
3. **`docs/DECISIONS.md`:** every choice of PLAN-11 §7; one build with three parts; the published file as the source of the search data; the archive; the exchange with its pause; the rules of a call; the three answers of a route; the radius of 1,000 metres; the places in memory with their limit; the form of a text and the ranks; the three commands in place of the page.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises, with the owner `Team`. At least these:
   - who gets the 100 addresses and the 50 trips with real times from the company, and when, before PLAN-44;
   - which measure takes the place of F-03/AC-1, before PLAN-23. Give the numbers of P-6;
   - whether production may have the pause of the exchange, before PLAN-42. Give the seconds of P-8;
   - whether the search data stay the file that another project publishes every week, or are imported from the extract itself, before PLAN-42.

   Leave `Q-01` and `Q-29` as they are. Update the overview tables, the counts, and the pending table of the register.
5. Run the checker: 24 of 24 (AC-11-w).

### P-16 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass. Write the times of the stages into the progress log, beside the 129, the 42 and the 45 seconds of `server`, `apps` and `apk` in the report of PLAN-10.
2. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. No file of rule 11 is in it.
3. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green.
5. If the job `server` took more than 12 minutes in CI, say so in the final report: a later plan has to divide it before it reaches its limit.

### P-17 Final report and merge

1. Write `reports/plan11-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists: the new commands of the tool, the two services, the code of the server by module, the three paths, the three commands, the trial, tests by kind;
   - the table AC-11-a … AC-11-x with Pass or Fail and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the images, of the program and of the sources (AC-11-v);
   - your choices of PLAN-11 §7, each in one line, with their numbers;
   - where you left PLAN-11 §3, and why;
   - the first try: what each tool really did, and which fact of PLAN-11 §2 was wrong;
   - the two parts of the first build: the days of the data, the times, the sizes, and the measure of the Arabic spellings;
   - the two lists: the share of each kind, the letters that were needed, and the route cases;
   - the exchange: the requests, the failed ones, and the pause of each service;
   - the trial through the server, and the measures of AC-11-u;
   - what is not proven: N-12 and N-13, with what the company must give;
   - what is on the owner's computer now: the images, the program, the data and the builds, with their sizes, where they are, and how they are removed;
   - what a later plan must know: for PLAN-12, the route path and the form of a line; for PLAN-13, that the two services need no port, which files and how much memory a server needs, the query that must stay out of the log of the proxy, and the lists for gate G0; for PLAN-14, the service of the places for its page; for PLAN-15 and PLAN-18, the interface of the routes with its three answers and its limit; for PLAN-21, where the matching of a trace joins the calls; for PLAN-23, the search path with `complete` and the setting; for PLAN-29, that a route has no turns yet; for PLAN-42, the build of every month with three parts and the pause; for PLAN-44, the lists of the company and the speeds;
   - readiness for PLAN-12, PLAN-13 and PLAN-15, with the questions that come before each;
   - timing: start, end, time spent waiting for a download, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-11-x).

## 6. Done means

- AC-11-a … AC-11-x of PLAN-11 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No member of the Dart workspace got a package, and in the apps only the written Dart client changed. Nothing that was built or fetched is in the repository.
- The containers and the scratch folder of the first try are gone, and nothing was installed outside Docker.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <بيانات المسارات وبيانات البحث، والخدمتان، وجزء الخادم ومساراته الثلاثة، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- الأدوات والبيانات: <إصدار OSRM وإصدار Photon، وملف بيانات البحث ويومه وحجمه>
- البحث بالعربية: <نسبة كل نوع من الحالات، وهل استُخدم مرشّح التهجئة>
- المسارات: <عدد الحالات الناجحة، وزمن الاستعلام>
- التبديل بين بناءين: <توقف كل خدمة بالثواني، وعدد ما فشل من طلبات البلاطات>
- التجربة عبر الخادم: <ماذا حدث عند إيقاف كل خدمة>
- ما لم يُثبت بعد: <N-12 و N-13، وما المطلوب من الشركة>
- ما نُزّل على حاسوبك: <الصور والبرنامج والبيانات بأحجامها ومكانها، وكيف تُحذف>
- كيف تجرّب بنفسك: <ثلاث خطوات: تشغيل الخدمات، أمر السؤال، أمر التجربة عبر الخادم>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-12 و PLAN-13 و PLAN-15، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan11-final-report.md
```
