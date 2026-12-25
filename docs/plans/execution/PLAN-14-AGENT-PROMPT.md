# PLAN-14 agent prompt — Service types, vehicles and zones

You are the implementation agent for **PLAN-14** of the taxi system. Execute this prompt completely in this session.

This plan gives the staff of the company the service types, the vehicle types, the vehicles and the zones, with their pages in the panel and a drawing on its map, and it brings the page of the company's own places. It builds no fare rule, no trip, nothing that a rider or a driver sees, and nothing of an environment. It starts while gate G0 is open, by a decision of the owner that you record and do not judge.

## 1. Situation

- `main` equals `origin/main` at `525a74d`, the merge of PLAN-13, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 0 is built: the server with its sign-in, its panel and its realtime channel, both apps with the sending of the location, the maps, and everything that an environment needs. PLAN-13 rehearsed an environment on the owner's computer. No host and no real phone took part, so gate G0 is open: `reports/gate-g0.md` gives each of its three conditions the word `Not proven`.
- **The decision of the owner.** On 2026-12-25 he said: «نريد تأجيل الخادم والهاتف الحقيقي الى وقت لاحق». Wave 1 starts with this plan while the gate stays open. PLAN-14 §3.1 has the text for the register, and P-1 records it. You do not check the gate, you use no host and no phone, and you start no emulator.
- The module `Catalog` has the places table and the paths of the maps, and nothing of a service type, a vehicle or a zone. The panel has no list and no form of a record. This plan builds the first ones, and every later page follows their pattern.
- Nothing at the proxy changes: a page under `/admin/` needs nothing there.
- On the owner's computer, a Windows 11 computer with Docker, stand two whole builds of the map outside git, with the three services of the maps stopped, and a browser that an earlier trial drove. Images and networks of earlier plans may stand there too. Leave them.
- Each run of the pipeline uses about 30 minutes of the owner's account. Expect about 120 minutes in all, and say the real number at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-14-services-vehicles-zones.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 6 the first sign-in to the panel and the map of the panel in a browser. In section 7 a table and its migration, an error code, a setting, a page of the panel, a page with a map, a script, a permission, an audit entry, and the places of the company. Sections 8 and 9. In the final reports of PLAN-06, PLAN-11, PLAN-12 and PLAN-13: the lines that tell PLAN-14, or a page of the panel, what it must know.
3. `reports/gate-g0.md`, whole.
4. `docs/reference/BUILD-PLAN.md`: «نموذج البيانات» and «لوحة الإدارة بـASP.NET Core MVC». In `docs/plans/ROADMAP.md`: the rows of PLAN-14, PLAN-15, PLAN-16, PLAN-18, PLAN-31 and PLAN-33.
5. `docs/spec/features/F-15-admin-catalog.md` and `F-02-service-types.md`, whole. In F-03 the places table. F-04 BR-4, F-05 BR-3, and C-08 BR-1 and BR-5. `docs/spec/capabilities/C-02-dispatch-modes.md` and `C-03-employee-drivers.md`. C-14 for the audit log.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 4, 5, 8, 9, 14 and 16. `04-roles-permissions.md`. `06-settings.md` with its rules. `08-screens.md`: its rules, and S-A-09, S-A-11, S-A-12 and S-A-14. `10-compliance.md`: R-19.
7. In `docs/spec/11-open-questions.md`: `Q-12`, `Q-29` and `Q-37`, on whose defaults this plan builds, and `Q-06` and `Q-27`, which it leaves open.
8. D-104 to D-109, D-199 to D-206, D-222 to D-225, D-229 and D-258 in `docs/DECISIONS.md`.
9. The code. `src/Taxi.Modules.Catalog`, whole. In `src/Taxi.Shared`: `Maps/IPlaces.cs`, `Maps/ClientMap.cs`, and the folders `Primitives`, `Settings`, `Audit`, `Staff` and `Panel`, and `Trips/IOpenTrips.cs` with the place that uses it. In `src/Taxi.Persistence`: `GeoPoints.cs` and `ModelConventions.cs`. In `src/Taxi.Modules.Admin`: the folder `Api/Panel`, whole, with `map.mjs`, `panel.css` and the views, the query of the settings of an app, and the reading of the first view. In the host: the step that writes the headers of the panel.
10. The tests in `tests/Taxi.IntegrationTests/Panel`, `Catalog` and `Settings`, with the two rules that read every page of the panel, and `tests/Taxi.ArchitectureTests`. `tools/browser_trial.py`, `tools/db.py` and `tools/ci.py`.
11. The pages of the tools of others, by rule 12: of PostGIS about the type `geography` and its functions, of the provider of Entity Framework about spatial types, and of MapLibre GL JS, in the version of this repository, about markers, sources, layers and the events of the mouse.

**Precedence:** this prompt and PLAN-14, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-14, and everything under `docs/client/` and `docs/licensing/`. Of the reports of earlier plans you change one thing: the line of P-1 in `reports/gate-g0.md`.

## 3. Standing rules

1. **One plan at a time.** PLAN-14 §6 lists what waits for later plans. No path for a rider or a driver is added, no file of an app changes, no permission is new, and nothing under `deploy/` changes.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-14)`. The decision of the owner in PLAN-14 §3.1 keeps his words and his status: you write them down as they stand there. You mark no other item approved, you sign for nobody, and you declare no gate.
5. **Truth about what is proven.** Gate G0 is open, and nothing of this plan changes a word of its record. A trial in a browser is no test, and a test that runs no script proves nothing about the drawing. Every line of a report says which of them it speaks of. A field for the mark of a vehicle is no mark on a vehicle: the compliance file says what is built, and never that a requirement is met. "Not proven" is an honest end of a criterion that allows it.
6. **Names.** The names of PLAN-14 §3.15 are fixed, and so are the Arabic names of the screens in `08-screens.md`. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** No coordinate, no text of a search, no place and no tile of a client is in a log: of the server, of a service, of a browser, of a trial. No value that a staff member types into a form of this plan is in a log either. A request to the map service carries no token and nothing of a person. Nothing is asked of another site at run time. The data of a test and of a trial are invented: no plate, no name and no number of a real person or a real vehicle.
8. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own or shortens a window, and never waits for real minutes. A trial is no test, and it may wait. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
9. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. A number of a form is read and written in the same way under both. Every page is tested in Arabic, from right to left, and in English, from left to right.
10. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. The pages are in the module `Admin`. The module `Catalog` does the work behind the interfaces of `src/Taxi.Shared/Catalog/`, and its Domain knows no database and no web. No module reads the tables of another one.
11. **The panel.** Conventions section 14 holds word for word. A `GET` changes nothing. A change is a form with the token against forged requests, and it ends with 303. A page without a map runs no script. No view holds the text of a script or of a style, or a handler of an event. The content policy of a page with a map gets no new word. A page works without its script as far as it can, and says what is missing.
12. **Tools of others.** This plan needs no new package, no new library and no new image. If a choice of PLAN-14 §7 makes you take one, read its current pages first: the newest stable version, the licence and who publishes it. A library of the panel then enters the repository as D-222 took the library of the map, and the choice is a decision. Do not trust what you remember of an interface, and do not trust a fact of PLAN-14 §2 before P-2 confirmed it: read the documentation of the version that the repository pins and, where it is silent, try.
13. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of the local development database. A test or a trial that needs a key or a password makes it when it runs, and it ends with the run. If a secret was pushed, stop and tell the owner.
14. **No host and no device.** This plan uses no host, no phone and no emulator, and it accepts the terms of nobody in the owner's name. No address, no name and no account of a real host stands in a tracked file, in the progress log or in a report.
15. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. With this prompt he allows you to pull the images that the repository pins, to start the containers of the development database and of the maps, and to start one more database for P-2. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
16. **The browser.** With this prompt the owner allows you to start a browser that is on his computer, with a folder of its own for its profile outside the repository, which you remove at the end. Never open or read his own profile.
17. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools.
18. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. For reading only: the pages of rule 12. Nothing else.
19. **Git.** Work on the branch `plan-14-services-vehicles-zones`, created from the newest `origin/main`. Commit after every step with the message `plan-14: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
20. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run, and the trial in a browser. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-14 §3 and §7, and record the decision. Do not ask him for a host or a phone.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- P-2 finds no way in which the database answers the question of PLAN-14 §3.3 for a polygon. Say what you saw;
- a secret was pushed.

These end one part and never the run. Write "not proven" with the reason, and go on:

- no browser of the computer can be driven. The trial of P-13 then ends "not proven", and the tests stay the proof of the pages;
- the services of the maps do not start, or no whole build of the map is on the computer. The parts of the trial that need a map end "not proven".

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan14-progress.md` |
| P-1 | Branch, input commit, the decision of the owner | the two input files, the row of the register, the line of the gate record |
| P-2 | First try: the polygon in the database, the drawing in a browser | what the tools really do, in the progress log |
| P-3 | The ground of the catalog | the polygon, the pages of a list, two settings, the codes, the lock, the use by others |
| P-4 | Service types | the record, its service, its tests |
| P-5 | Vehicle types and vehicles | the two records, their services, their tests |
| P-6 | Zones, the service area, the first view | the record, the questions about a point, the first view |
| P-7 | The panel: lists and forms, with the service types | the pattern, and the first pages |
| P-8 | The panel: vehicle types and vehicles | the pages of S-A-09 |
| P-9 | The panel: the drawing of the map component | the two abilities |
| P-10 | The panel: the zones | the pages of S-A-12 |
| P-11 | The panel: the places, and the home page | the pages of S-A-14, the links |
| P-12 | Logs, and what must not have changed | the test of the log, the comparisons |
| P-13 | The trial in a browser | the pictures, or "not proven" |
| P-14 | Guide, specification, decisions, questions | the documents of PLAN-14 §4 |
| P-15 | Pipeline, request and green checks | every job green |
| P-16 | Final report and merge | `reports/plan14-final-report.md`, the merge |

### P-0 Preflight, resume

1. If `reports/plan14-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-14` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-14`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-14 leaves to you or to a default, his text wins: write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `525a74d` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. `python tools/maps.py list` must show a whole build that is live. The services stay stopped until a step needs them. List the browsers of the computer with their versions, and start none yet.
8. Run `python tools/ci.py all`. It must pass before you change anything.
9. Create `reports/plan14-progress.md` with the start time, what you found for AC-14-a, and one line per step. Update it after every step.

### P-1 Branch, input commit, the decision of the owner

1. `git switch -c plan-14-services-vehicles-zones`.
2. Commit `docs/plans/PLAN-14-services-vehicles-zones.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-14 plan and prompt`. Record its hash for AC-14-b.
3. In `docs/DECISIONS.md`, add a section for the decisions of the owner before PLAN-14, in front of the pending decisions. It has one row: the next free number, and the topic, the decision and the reason of PLAN-14 §3.1, word for word, with the status `Approved (owner, 2026-12-25)`. This status is his, and you only write it down. Rule 4 holds for everything else. If P-0 merged such a section of the owner already, add the row there. If his own text holds this decision already, add nothing, and use its number.
4. At the end of `reports/gate-g0.md`, add a short part for what happened since the record, with one line: the day, the number of that decision, and that the three conditions keep the word `Not proven`. Change no other line of the file.
5. Run the checker: 24 of 24. Commit as `plan-14: P-1 the decision of the owner about gate G0`. This is AC-14-c.

### P-2 First try: the polygon in the database, the drawing in a browser

Before anything is built on them, try the tools in scratch folders outside the repository (AC-14-d). Every container, file and profile of this step ends with the step.

1. Read the pages by rule 12.
2. **The database.** Start one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback. Make a table with a column `geography (polygon, 4326)`. Store a polygon of six corners around the middle of Aleppo twice, with its corners in the two directions. Ask for a point inside, a point outside, a corner itself, and points along a side. Are the answers the same for both directions, does a corner count, and what happens to a point that a flat calculation puts exactly on a side? Which function gives the answer of PLAN-14 §3.3?
3. Store a border that crosses itself. Does the database take it? What does it answer about a point then, and what does `ST_IsValidDetail` say about its flat form, with which place?
4. Store two zones that share one side exactly, and two that overlap a little. Find one question that says "more than a border" for the second pair alone.
5. Ask the area of a zone and the middle of several zones. Look at the plan of the question about a point when the column has an index, with many rows.
6. Take the largest polygon that PLAN-14 §3.3 allows, 500 km from side to side, and one of the size of a city. For points near a border, compare the answer of the database with a flat calculation. How far apart are they in metres? If the difference matters for a zone of the largest size, the limit moves (PLAN-14 §7 item 14).
7. **Entity Framework.** In a scratch project with the packages that the repository pins: a type of your own with a converter and that column type, a migration, a write and a read that are equal, and a function of the database that a query calls with the types of your own, as `GeoPoints` does for the distance. Run it under both cultures.
8. **The drawing.** Start the services of the maps as the guide says. Serve a scratch page with a few lines of Python: the files of the library from the repository, a script of your own, and the content policy of a page with a map as the server sends it today. In a browser of the computer, try each row of the second table of PLAN-14 §3.12: a click that adds a corner, a corner that is dragged while the map stays, a click after a drag that adds nothing, a corner in the middle of a side, a corner that goes, and a polygon below the names. Try it with 500 corners. Which way stays smooth, marks of the page or layers of the map?
9. Read what the browser refused under that policy. It must be nothing. A word that the drawing needs and the policy lacks is no reason to widen the policy: find another way to draw.
10. Drive the same page through the tools protocol of the browser, as `tools/browser_trial.py` does: press, move in steps, release, and a key. Then switch scripts off through that protocol and load the page again.
11. Write all of it into the progress log: what each tool really did, the versions, and which fact of PLAN-14 §2 was wrong. Stop the services, and remove the database, the scratch folders and the profile. If something of section 4 holds, stop.

### P-3 The ground of the catalog

1. `GeoPolygon` in `Taxi.Shared`, beside `GeoPoint` (PLAN-14 §3.3): its corners, its form in JSON, and when two are equal. It knows what makes a polygon at all. The limits of a zone belong to the module.
2. Its mapping in `Taxi.Persistence`, beside the one of a point, with the questions that the database answers: whether a polygon covers a point, whether two share more than a border, the area, and the middle. Choose the direction of the corners in the table (PLAN-14 §7 item 2). Test the mapping and each question with the database, under both cultures. This is AC-14-e.
3. What a list of pages is in the code, and the shape of the interfaces of PLAN-14 §3.5 with the kinds of `ICatalogUse` (PLAN-14 §7 item 6). Write the interfaces now, so that every later step fills one.
4. Declare `cfg.admin.page_size` and `cfg.maps.service_area_required`, as the guide says for a setting, with their limits in `06-settings.md`.
5. The codes of PLAN-14 §3.8, as the guide says for an error code, with their texts in both languages and their rows in the table. `catalog.zone_border_crosses` carries its place.
6. `DispatchMode` and the list of the colours with their names in both languages (PLAN-14 §7 item 5).
7. The lock of PLAN-14 §3.6 (PLAN-14 §7 item 3), and the question to every implementation of `ICatalogUse`, with a played one in the tests.
8. The compared form of a name and of a plate (PLAN-14 §7 item 4), with tests of the Domain: the case, the spaces, the marks of the direction of a text, both forms of the digits, and the signs between the parts of a plate.

### P-4 Service types

1. The record with the rules of PLAN-14 §3.2, and `IServiceTypes` with its service: for staff the list with its filters and its pages, one type, add, change, the flag and delete, each with its permission in the first line. For other modules one type by its identifier, and the active types in their order.
2. The migration, as the guide says for a table, and its script.
3. The entries of PLAN-14 §3.7 for a service type.
4. Tests of the Domain and tests with the database: every limit at both of its ends, a form without an English name, a name that is there already, the three modes and the offer of a new form, a stale save, a save that changes nothing, and the order of the list. This is AC-14-f, and the part of AC-14-l for a service type.

### P-5 Vehicle types and vehicles

1. The two records with the rules of PLAN-14 §3.2, `IVehicleTypes` and `IVehicles` with their services, the migration and the entries of the audit log.
2. F-15 BR-10 on each of its three ways. Each refusal is `catalog.capacity_above_seats` and says how many vehicles stand in the way.
3. The plate: stored cleaned, once among the active vehicles in its compared form, free again when its vehicle is switched off, and a refusal when a vehicle is switched on while an active one has its plate.
4. What other modules ask of a vehicle, as PLAN-14 §3.5 says.
5. Deletion and use (PLAN-14 §3.6): a service type and a vehicle type that a vehicle has are not deleted, and neither is a record that the played module uses. A free record goes, and its entry keeps the last values. This is AC-14-j.
6. Two changes at the same moment, many times in a row: the capacity of a type goes up while a vehicle of fewer seats takes that type, and two vehicles take one plate. Neither pair may pass together. This is AC-14-k.
7. This step ends AC-14-g, and the part of AC-14-l for a vehicle type and a vehicle.

### P-6 Zones, the service area, the first view

1. The rules of a polygon of PLAN-14 §3.3 in the Domain of the module, with the check of a crossing and its place (PLAN-14 §7 item 1). Test every limit at both of its ends, a border that crosses itself, one that touches itself, two corners at one place, and corners on one line.
2. The record, `IZones` with its service, the limit of 200 zones, the migration with its index, the area, and the names of the zones that overlap a zone.
3. The entries of the audit log for a zone, with the polygon as one value (PLAN-14 §7 item 2). Test the largest entry: 500 corners, of which every one moved. This ends AC-14-l.
4. The questions about a point: a polygon of six corners with a point inside it (F-15/AC-7), a corner of it, a point outside, many points along a side that two zones share, each of which lies in at least one of the two, a zone that is switched off, and two zones that overlap. This is AC-14-h.
5. `IServiceArea` with the three rows of the table in PLAN-14 §3.4, and with a change of the setting.
6. The first view (PLAN-14 §7 item 7). Find every reader of the view of the configuration: the settings of both apps, the map component, and the headers of the panel, which keep the address alone. The server still does not start without `Maps:FirstView`. Test: no zone, one zone, several zones, a zone that is switched off, and the answer within one minute with a clock that the test moves. This is AC-14-i.
7. If P-2 or a test of this step shows that a limit of PLAN-14 §3.3 is wrong, move it and write the reason (PLAN-14 §7 item 14).

### P-7 The panel: lists and forms, with the service types

1. Build the pattern of PLAN-14 §3.9 and §3.10 once, where every later page can take it: the parts of a list with its count, its links to the pages and its filter, the parts of a field with its mark, the row version, and the page that asks before a deletion. Keep it free of the layout: PLAN-31 replaces the layout, the look and the home page, and these pages must move into its shell without a change of their views.
2. Read how a page names its permission, in `PanelRules` and in the step of the host. A page of PLAN-14 §3.11 opens for one of two permissions. If the mark of a page cannot say that today, give it that with tests. ARCH-11 keeps its words.
3. The pages of the service types, in `src/Taxi.Modules.Admin/Api/Catalog/`: the list, the two forms, the flag, the deletion, and the values as a text for who may only see. Decide the names of the fields and of the filters, the offers of a new form, and a page number above the last one (PLAN-14 §7 item 8), how a page says that a change was saved (PLAN-14 §7 item 9), and the words in both languages (PLAN-14 §7 item 15).
4. The state "no fare rule", through a seam that PLAN-15 fills (PLAN-14 §7 item 12).
5. Tests with `PanelServer` and `Browser`, in both languages:
   - the list: its pages with a setting that the test changes, its filters, a pattern sign as itself, no record, and nothing that matches (AC-14-m);
   - the form: a wrong field (F-15/AC-2), a stale save with the newer values and a second save that works, the 303, and numbers in both forms of the digits under both cultures (AC-14-n);
   - who sees what: each of the five roles, a role with the permission to change alone, a `POST` of somebody who may only see, and its entry in the audit log (AC-14-o);
   - the deletion of a type that a vehicle has, with the offer to switch it off (F-15/AC-3);
   - the texts, the direction, the digits, and a typed name that keeps its direction (AC-14-s).
6. Add what `panel.css` needs for a table, a form and a mark. No view gets a style inside.

### P-8 The panel: vehicle types and vehicles

1. The pages of the two lists of S-A-09 with the pattern of P-7. A choice among records or colours is a plain list of the form, without a script.
2. The refusals as pages: a capacity above the seats (F-15/AC-10), a plate that an active vehicle has (F-15/AC-11), and a deletion of a type that vehicles have.
3. Somebody with the role `Auditor` sees both lists and no form and no button that changes something (F-15/AC-12).
4. The same tests as in P-7 for these pages. They add to AC-14-m, AC-14-n, AC-14-o and AC-14-s.

### P-9 The panel: the drawing of the map component

1. `PanelMap`, the view of the map and `map.mjs` get the two abilities of PLAN-14 §3.12, as P-2 found them best (PLAN-14 §7 item 10). The colours of an area stand in `panel.css`.
2. Give the trial page of `Development` both abilities, so that a developer sees them before a real page needs them.
3. The script decides nothing. Its hint of a crossing stops no form.
4. The policy of a form that comes back (PLAN-14 §3.12, PLAN-14 §7 item 17). Today the host gives the policy of a map to an answer of 200 alone. Give it also to a page with the mark that shows its own form again with 400 or 409, and to nothing else: not to the page of a failure, and not to a redirect.
5. Tests without a script: the attributes that the view writes for the areas and for the drawing, the words of the buttons in both languages, the address of the script with its new hash, and the content policy of a page with a map, equal to the one before, word for word. A probe page of the tests that shows its form again with 400 has that policy, and a failure and a redirect at the same address have the first one.
6. Look at it yourself in a browser, with the trial page, before a page of P-10 is built on it.

### P-10 The panel: the zones

1. The pages of S-A-12 with the pattern of P-7: the map with every zone above the list, the form with the drawing and the field `corners`, the flag, and the deletion.
2. The list names the zones that overlap each zone. The warning of PLAN-14 §3.4 stands above the map while the setting is on and no zone is active.
3. A refused border comes back with 400, the form with its values, the words of the refusal, and a mark at the place of the crossing (F-15/AC-8). The other limits mark the field.
4. Tests without a script: corners that are typed in every form that PLAN-14 §3.3 allows, under both cultures; a zone of six corners that is saved and then covers a point; what the map gets for every zone; the overlap; the warning; and who sees what. This is AC-14-q, and it adds to AC-14-n and AC-14-o.

### P-11 The panel: the places, and the home page

1. The pages of S-A-14 through `IPlaces` alone: the list with its filter and its pages, the form with the two fields that a click on the map fills, the change and the removal. Decide whether the list shows its rows on a map, and how its filter compares a name (PLAN-14 §7 item 11).
2. The limit of the table is a page of the panel with the words of its code. A place that a staff member added is found by the search of PLAN-11. This is AC-14-r.
3. The home page lists the pages of PLAN-14 §3.11 that the signed-in staff member may open, and no other.
4. The list of the pages with a map in the tests: the pages of the zones and of the places, and no other new page. Every other new page has no script. Read every new view for a script, a style and a handler inside. This is AC-14-p.

### P-12 Logs, and what must not have changed

1. A test sends every form of this plan with values that it can find again, a name, a plate, corners and a place, once with success and once with a refusal. Then it reads the log of the server. None of the values is there. This is AC-14-u.
2. Compare the description of the interface with the one of `main`: they are equal. Look at `git diff --stat` against `main`: no file of an app or of a package of the apps, nothing under `deploy/`, and neither the list of the permissions nor the roles. Run the stage `deploy` of the pipeline on this computer. This is AC-14-v.
3. `python tools/db.py check` passes. Only the module `Catalog` has a new migration, and it adds tables and changes none (PLAN-14 §7 item 16). This is AC-14-w.

### P-13 The trial in a browser

1. Start the development database and the services of the maps, as the guide says.
2. Give `tools/browser_trial.py` the parts of PLAN-14 §3.13. Decide whether they run against an environment too (PLAN-14 §7 item 13). A step of the trial waits for what it needs on the page, and never for a fixed time alone.
3. Run it in Arabic and in English. Look at every picture yourself: the direction of the page, the words, the corners, the areas below the names, the mark at the crossing, and the page without scripts.
4. Repair what a picture shows, run the stage that covers it, and run the trial again.
5. Stop the services and remove the profile of the browser. Write into the progress log what ran and what you saw. This is AC-14-t. If section 4 ends this part, write "not proven" with the reason.

### P-14 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 7, how to add a list of the panel, a form of a record, a page with a drawing, a record of the catalog that another module uses, and a question about a zone, a service type or a vehicle from another module. In section 6, how a developer opens the new pages, and what the trial draws. The new folders in the map of the repository, and the messages of the new checks in the table of the failures.
2. **`docs/spec/`:** the words of PLAN-14 §3.15 in `01-glossary.md`. In `02-conventions.md`: section 5 with the new codes, section 9 with the number of a page and the limits of its size, and section 14 with the list, the form, the page before a deletion, the values for who may only see, the drawing, and the policy of a form with a map that comes back. In `06-settings.md`: the limits of the two settings, and at `cfg.dispatch.mode` that it is a field of the service type. In `08-screens.md`: the addresses and the states of S-A-09, S-A-11, S-A-12 and S-A-14 as they are built. In F-15, F-02, F-03, C-02 and C-03: the limits, the list of the colours, the rules of a polygon, and what PLAN-15 completes. In `10-compliance.md` at R-19: what is built, by rule 5. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan, after the one of P-1: every choice of PLAN-14 §7, and these points of PLAN-14 §3: the mode as a field, one lock for every change, the use by others, the first view that follows the zones, the fixed list of the colours, the pattern of a list and of a form, the drawing with the server as its judge, and the policy of a form with a map that comes back, which widens D-223.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - what the distinguishing mark is, and whether a vehicle may work without one: `Authority`, before PLAN-33. The default: a text that may stay empty, and nothing stops a vehicle without one;
   - whether the list of the colours fits the vehicles of the company, and how an app names a colour: `Team`, before PLAN-25. The default: the list of this plan, and each app gets a text for every colour;
   - how small an overlap of two zones may be before a fare rule is refused for it: `Team`, before PLAN-15. The default: every overlap that is more than a border counts;
   - what happens to the driver of a vehicle that is switched off: `Team`, before PLAN-33. The default: he cannot go online with it;
   - who draws the first zones of the company, and whether an import from a file is needed: `Team`, before PLAN-44. The default: staff of the company draw them in the panel, and no import is built;
   - whether the questions about a zone need a memory: `Team`, before PLAN-43. The default: none, and the database answers each time.

   Leave `Q-12`, `Q-29` and `Q-37` open with their defaults, and write at each that PLAN-14 built on it. Leave `Q-06` and `Q-27` as they are. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-14-x.

### P-15 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. No picture of a trial, no build of a map and no profile of a browser is in it.
3. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
5. If a job took more than 12 minutes, say so in the final report.

### P-16 Final report and merge

1. Write `reports/plan14-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists: the records, the interfaces, the pages, the two abilities of the map, and the tests by kind;
   - the table AC-14-a … AC-14-y with Pass, Fail or "not proven", and its evidence;
   - the criteria of F-15 and of F-02, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-14 §7, each in one line, with their numbers in the register;
   - where you left PLAN-14 §3, and why;
   - the first try: what each tool really did, and which fact of PLAN-14 §2 was wrong;
   - the decision of the owner with its number, the three conditions of the gate as they stand, and what stays unproven until a host and a phone exist;
   - the trial: what it drew and what was refused, in both languages;
   - the new questions, each with its owner and its plan;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-15, the seam of the fare rule, the question about the zones of a point, the overlap, and where a fare rule becomes a use of a zone; for PLAN-16, the service area, what a trip copies, and `ICatalogUse`; for PLAN-18, the mode of a type; for PLAN-24, the active types in their order; for PLAN-31, the pattern, and what moves into the shell; for PLAN-33, the questions about a vehicle and its use; for PLAN-41, the forms and the content policy; for PLAN-43, that every question about a zone goes to the database;
   - readiness for PLAN-15 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the browser with its profile, and the scratch folders.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-14-y.

## 6. Done means

- AC-14-a … AC-14-y of PLAN-14 §5 all pass, each with its evidence in the final report. "Not proven" is allowed for AC-14-t alone.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty. `reports/gate-g0.md` differs from `main` before this plan by the part of P-1 alone.
- No tracked file names a real host or holds a secret.
- No file of an app changed, no path of the interface, no permission, no role, and nothing under `deploy/`.
- Nothing that you started still runs on the owner's computer, and nothing was installed there.
- The gate is not declared, and none of its conditions changed its word.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل تجربة الصفحات أو جواب سؤال، أو «لا شيء الآن»>

- ما أُنجز: <أنواع الخدمة، وأنواع المركبات والمركبات، والمناطق ورسمها على الخريطة، وصفحة الأماكن الخاصة، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- قرارك عن البوابة G0: <رقمه في سجل القرارات، وأن شروطها الثلاثة ما زالت Not proven>
- التجربة في المتصفح، وهي ليست اختباراً: <ما رُسم وما رُفض، بالعربية والإنجليزية، أو «لم تثبت» مع السبب>
- معايير F-15 و F-02: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما لم يُثبت بعد: <ومنه ما ينتظر الخادم والهاتف الحقيقي>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»>
- كيف تجرّب بنفسك: <ثلاث خطوات: تشغيل الخادم والخرائط، والدخول إلى اللوحة، وفتح /admin/zones>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-15 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan14-final-report.md
```
