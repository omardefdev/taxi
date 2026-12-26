# PLAN-15 agent prompt — Fare rules and the estimate of a fare

You are the implementation agent for **PLAN-15** of the taxi system. Execute this prompt completely in this session.

This plan gives the company its fare rules, as versions with a start and an approval reference that are published and never changed, one calculation of a fare, and the estimate that a rider gets before a request. It builds no trip, no final fare, no price page and no screen of an app.

## 1. Situation

- `main` equals `origin/main` at `3245ae8`, the merge of PLAN-14, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has its first plan: the service types, the vehicles and the zones, with the first lists and forms of the panel. Gate G0 is open by the decision D-259 of the owner. This plan checks no condition of it, uses no host and no phone, and starts no emulator.
- The module `Catalog` knows no fare yet. One seam, `IFareRulesInForce`, answers "none", so the page of the service types says for every active type that riders do not see it.
- Two questions of the company are open, `Q-05` and `Q-06`. This plan builds on their defaults: the code `SYP` with a rounding that every version names itself, and a fare that may differ by zone and not by the time of the day. Do not wait for an answer.
- This plan adds one path for riders. Nothing at the proxy changes: a path under `/api/v1/` needs nothing there.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. One run of the stage `server`, with its two cultures, ends with 11,740 of them in use. P-3 brings that down before a step adds a test that starts a server.
- A browser stands on that computer that an earlier trial drove. Images, pictures and networks of earlier plans may stand there too. Leave them.
- Each run of the pipeline uses about 30 minutes of the owner's account. Expect about 120 minutes in all, and say the real number at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-15-fare-rules-estimate.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 7 a table and its migration, an error code, a setting, a path for riders or for drivers, a page of the panel, a kind of record with its list and its forms, a record of the catalog, a record of the catalog that your module uses, a question about a zone, a permission, an audit entry, an endpoint, a route from another module, and a call of the server. Sections 8 and 9.
3. `reports/plan14-final-report.md`, whole, and in `reports/plan14-progress.md` what it says about the ports of the tests.
4. `docs/reference/BUILD-PLAN.md`: «نموذج البيانات», and what it says about the fare and its governance. In `docs/plans/ROADMAP.md`: the rows of PLAN-15, PLAN-16, PLAN-21, PLAN-24, PLAN-39 and PLAN-53.
5. `docs/spec/features/F-04-fare-estimate.md` and `F-02-service-types.md`, whole. In `F-15-admin-catalog.md`: F-15.2 with BR-3 to BR-5, BR-7, and F-15/AC-4 to F-15/AC-6 and F-15/AC-9. `docs/spec/capabilities/C-08-fare-governance.md`, whole, and `C-15-final-fare.md`. In `C-07-public-pages.md` the price page. In `05-trip-lifecycle.md` T-01, and `F-05-trip-request.md`.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1, 4, 5, 9, 10, 13, 14 and 17. `04-roles-permissions.md`. `06-settings.md` with its rules and its limits. `08-screens.md`: its rules, S-A-13 and S-R-07.
7. In `docs/spec/11-open-questions.md`: `Q-05`, `Q-06` and `Q-110`, on whose defaults this plan builds.
8. D-259 to D-282 in `docs/DECISIONS.md`.
9. The code. `src/Taxi.Modules.Catalog`, whole. In `src/Taxi.Shared`: the folders `Catalog`, `Api`, `Settings`, `Audit`, `Errors` and `Primitives`, and `Maps/IRoutes.cs`. In `src/Taxi.Persistence`: `GeoPolygons.cs`, `ModelConventions.cs`, and the folder `Events` for work that runs in loops. In `src/Taxi.Modules.Admin`: `Api/Panel` and `Api/Catalog`, whole. In the module `Identity`: how the code requests of a number are counted.
10. The tests in `tests/Taxi.IntegrationTests/Catalog`, `Panel`, `Identity` and `Settings`, with the servers that they start. `tools/api.py`, `tools/client.py`, `tools/browser_trial.py`, `tools/browser_records.py`, `tools/db.py` and `tools/ci.py`.

**Precedence:** this prompt and PLAN-15, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-15, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-15 §6 lists what waits for later plans. The one new path is `POST /catalog/estimates`. Of the apps, only the client that is written from the description of the interface changes. No permission is new, and nothing under `deploy/` changes.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The amounts of a fare rule are data of the system and are not meant. Two fields have the names of the specification, "price per kilometre" and "price per minute".
4. **Status.** Your decisions are `Proposed (PLAN-15)`. You never mark an item approved, you never sign for anyone, and you never declare a gate.
5. **Truth about what is proven.** Gate G0 is open, and nothing of this plan changes a word of its record. A trial in a browser is no test. The approval reference is a text that a staff member types: nothing here checks an approval, and no file says that anybody approved a fare. An amount in a test or in a trial is invented and says nothing about what the company charges. "Not proven" is an honest end of a criterion that allows it.
6. **Names.** The names of PLAN-15 §3.16 are fixed, and so are the names of the glossary and of `08-screens.md`. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** No coordinate, no text of a search, no place and no tile of a client is in a log: of the server, of a service, of a browser, of a trial. An estimate holds two places of a person: none of them stands in a log, in the text of an error, in an event or in an audit entry. No value that a staff member types into a form is in a log either. Nothing is asked of another site at run time. The data of a test and of a trial are invented.
8. **Amounts are exact.** An amount and every step of the calculation are decimals. No binary fraction takes part, in the code, in a test or in a script of a page. An amount is read and written in the same way under every culture, and the code never rounds one but where PLAN-15 §3.6 says so.
9. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. A trial is no test, and it may wait. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
10. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every page is tested in Arabic, from right to left, and in English, from left to right.
11. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. The pages are in the module `Admin`. The module `Catalog` does the work behind the interfaces of `src/Taxi.Shared/Catalog/`, and its Domain knows no database and no web. No module reads the tables of another one, and only `Catalog` asks a map service.
12. **The panel.** Conventions section 14 holds word for word, with the pattern of PLAN-14: a kind of record takes its list and its forms from `RecordPages`. A `GET` changes nothing. A change is a form with the token against forged requests, and it ends with 303. A page without a map runs no script, and no new page of this plan has a map.
13. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust what you remember of an interface, and do not trust a fact of PLAN-15 §2 before P-2 confirmed it.
14. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of the local development database. A test or a trial that needs a key or a password makes it when it runs, and it ends with the run. If a secret was pushed, stop and tell the owner.
15. **No host and no device.** This plan uses no host, no phone and no emulator, and it accepts the terms of nobody in the owner's name. No address, no name and no account of a real host stands in a tracked file, in the progress log or in a report.
16. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the container of the development database, and to start one more database for P-2. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
17. **The browser.** With this prompt the owner allows you to start a browser that is on his computer, with a folder of its own for its profile outside the repository, which you remove at the end. Never open or read his own profile.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. Nothing else.
20. **Git.** Work on the branch `plan-15-fare-rules-estimate`, created from the newest `origin/main`. Commit after every step with the message `plan-15: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run, and the trial in a browser. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-15 §3 and §7, and record the decision. Do not ask him for a host, a phone, or an answer of the company.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- a secret was pushed.

These end one part and never the run:

- no browser of the computer can be driven. The trial of P-15 then ends "not proven", and the tests stay the proof of the pages;
- P-3 finds no way to the number of AC-15-d without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan15-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the tools really do, in the progress log |
| P-3 | The ports of the tests | fewer ports in use, with the numbers |
| P-4 | The ground: the time of Damascus, the settings, the codes, the fields of a form | what every later step takes |
| P-5 | The calculation | the fare and its parts |
| P-6 | The versions and their states | the record, its service, its entries in the audit log |
| P-7 | What is in force | the version of a moment and of a point, the seam, the question for the price page, `IFares` |
| P-8 | The overlap, and the use of a record | the rule on its three ways |
| P-9 | The estimate | the path, the stored estimate, its life, its limit |
| P-10 | What a trip asks | `IEstimates` |
| P-11 | The description and the client | the two files that are written anew |
| P-12 | The panel: the list, a draft, the comparison | the first pages of S-A-13 |
| P-13 | The panel: the publication, the withdrawal, and the other pages | the rest of S-A-13 |
| P-14 | Logs, and what must not have changed | the test of the log, the comparisons |
| P-15 | The trial in a browser | the pictures, or "not proven" |
| P-16 | Guide, specification, decisions, questions | the documents of PLAN-15 §4 |
| P-17 | Pipeline, request and green checks | every job green, and the ports |
| P-18 | Final report and merge | `reports/plan15-final-report.md`, the merge |

### P-0 Preflight, resume

1. If `reports/plan15-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-15` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-15`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-15 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-05` or to `Q-06`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `3245ae8` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. List the browsers of the computer with their versions, and start none yet.
7. Run `python tools/ci.py all`. It must pass before you change anything. If its second culture finds no free port, wait three minutes and run that stage again: P-3 is the repair.
8. Create `reports/plan15-progress.md` with the start time, what you found for AC-15-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-15-fare-rules-estimate`.
2. Commit `docs/plans/PLAN-15-fare-rules-estimate.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-15 plan and prompt`. Record its hash for AC-15-b.

### P-2 First try

Before anything is built on them, try these in scratch folders outside the repository (AC-15-c). Every container, file and profile of this step ends with the step.

1. **The time.** Ask this computer for the offset of `Asia/Damascus` on 15 January 2027 and on 15 July 2027. Ask the same inside a container of the image in which the server runs. Both must say three hours ahead of UTC. If one of them moves the clock, its data are old: decide then where `DamascusTime` gets its offset from (PLAN-15 §7 item 4).
2. **The decimals.** In a scratch program, calculate every row of the table in PLAN-15 §3.6, and the row with the fraction, with decimals. Calculate the same rows with a binary fraction, and find amounts and a distance at which the two differ. Keep that case: it shows why rule 8 stands. Try what `Money` says to an amount with three decimals.
3. **The database.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: a table like the one of the versions, with an index that lets a service type, a zone and a start stand once among the published rows. Do two rows without a zone and with the same start collide? Find the question that gives the version in force of every series at a moment, and the one for a service type at a point, with what `IZones.ListCoveringAsync` gives.
4. **Entity Framework.** A row with five amounts and one code: what do the conventions of the model for `Money` make of it, and what is the plainest table (PLAN-15 §7 item 1)?
5. **The form.** Read how `RecordPages` and the fields of a form take a new kind of field. Read an amount in both forms of the digits, with a point and with the Arabic decimal sign, under both cultures. Read a day and a time of the day.
6. **Work that runs by itself.** Read how the loops of the events start, how a test server keeps their number small, and how the clock of the server reaches them. Write a scratch one that does one round when a test asks for it.
7. **The ports.** Read in the progress log of PLAN-14 how the ports were counted. Run the stage `server` and count them at its end. Find which connections close, and why. Try the ways that weaken no test, each alone, and write what it brings: one store of connections for all test servers of a run, fewer loops, a server that the tests of a class share where they only read.
8. **The route in a test.** Read how the played map services give a route of chosen metres and seconds, "no road", and a service that is away.
9. **The path and the client.** In a scratch copy of the repository, add a `POST` with two places in its body and an amount in its answer. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in both files.
10. **The limit.** Read how the sign-in counts the code requests of a number, and how it finds the time to wait.
11. Write all of it into the progress log: what each try showed, and which fact of PLAN-15 §2 was wrong. Remove the database and the scratch folders.

### P-3 The ports of the tests

Do this before any step adds a test that starts a server.

1. Take the way, or the ways, that P-2 found best (PLAN-15 §7 item 10). No test gets weaker, and none is removed. The tests of the delivery of events keep what they need.
2. Run the stage `server`, and count the ports in use at its end. Write the number before and after your change into the progress log. Then run the stage a second time at once, and write what happens.
3. Aim well below the number of AC-15-d, because this plan adds tests and the next plans add more. The number is measured again in P-17.

### P-4 The ground: the time of Damascus, the settings, the codes, the fields of a form

1. `DamascusTime` in `Taxi.Shared` (PLAN-15 §3.13, PLAN-15 §7 item 4): from a day and a time of the day to a moment, back, and the text of a moment for a page. Test a day of January and a day of July, the last minute of a day, and both cultures.
2. Declare the three settings of PLAN-15 §3.11, as the guide says for a setting, with their limits in `06-settings.md`.
3. The four codes of PLAN-15 §3.10, and the three that the table has already, as the guide says for an error code, with their texts in both languages. `catalog.zones_overlap` carries the name of the other zone.
4. Three new kinds of field for a form (PLAN-15 §7 item 5): an amount with at most two decimals, a day, and a time of the day. Each takes both forms of the digits and is the same under every culture. A third decimal, a sign that is no digit and a day that does not exist are refused with the field.
5. This is AC-15-n.

### P-5 The calculation

1. The calculation of PLAN-15 §3.6 in the Domain of the module `Catalog`: the fare, and its five parts.
2. Test every row of the table and the row with the fraction, the parts of each, and that they add up. Test the largest amounts that PLAN-15 §3.2 allows with the longest route that a whole number of metres can hold: nothing overflows, and nothing rounds early.
3. See the rule fail once: with the binary fraction of P-2, the test of the case that you kept fails.
4. This is AC-15-h.

### P-6 The versions and their states

1. The record of PLAN-15 §3.2 with its table (PLAN-15 §7 item 1), as the guide says for a record of the catalog: every change goes through the one place that has the lock, the row version and the entry in the audit log.
2. `IFareRules` for staff, with `IFares` and `IEstimates` in the shape that you choose now (PLAN-15 §7 item 3): the list with its filters and its pages, one version, a new draft, also from another version, a change, a deletion, the publication and the withdrawal. Each asks for its permission of PLAN-15 §3.3 in its first line.
3. The publication: the approval reference, the start in the future, no second published version with the same start, and the number (PLAN-15 §7 item 2). The rule of the zones comes in P-8.
4. The entries of PLAN-15 §3.14.
5. The migration and its script.
6. Tests, with a clock that the test moves: every limit at both of its ends, each cell of the table in PLAN-15 §3.3, a publication without the reference (C-08/AC-2 at the service), a start one second ago and one second ahead, a change that is sent to a published version (C-08/AC-4), a withdrawal one second before the start and one second after it, two publications of one series at the same moment, and the numbers of a series. This is AC-15-e and AC-15-r.

### P-7 What is in force

1. The two questions of PLAN-15 §3.4: the version in force of a series at a moment, and the rule of a service type at a point.
2. The seam `IFareRulesInForce` answers from the fare rules. The answer "none" that PLAN-14 left goes.
3. The question for the price page, for PLAN-39: the versions in force and the published ones that start later, each with its service type and its zone, and nothing else. This is AC-15-m.
4. `IFares`: the fare with its parts for a published version, also one that has ended. A draft and a withdrawn version are unknown to it.
5. Tests with a moved clock: every row of the two tables in PLAN-15 §3.4, a version of today and one of tomorrow (F-04/AC-4, C-08/AC-1), a type whose only version starts tomorrow (F-02/AC-3), a zone that is switched off, and a withdrawn version. This is AC-15-f.

### P-8 The overlap, and the use of a record

1. The rule of PLAN-15 §3.5 on its three ways, inside the lock: in the publication of a version, in a change of the border of a zone, and in the switch that turns a zone on. `GeoPolygons.Overlap` is the question.
2. Tests: each way with its refusal and the name of the other zone (F-15/AC-9), and what is no reason for a refusal: a shared side, a zone that is switched off, a draft, a withdrawn version, a version of another service type, and two zones of which only one carries the type. This is AC-15-g.
3. The use of PLAN-15 §3.7: where the catalog asks itself who uses a record, a version of any state answers for its service type and its zone. The words of the refusal name the fare rule.
4. Two publications at the same moment for two zones that overlap, many times in a row: never both pass. This is AC-15-i.

### P-9 The estimate

1. The stored estimate with its items (PLAN-15 §7 item 1).
2. The path of PLAN-15 §3.8, as the guide says for an endpoint and for a path of riders. Decide the names of its body and of its answer, and the name of its operation (PLAN-15 §7 item 11). The caller comes from the session, and never from the body.
3. Each step of the table in PLAN-15 §3.8, in its order, so that a rider who is outside the service area never makes the server ask for a route.
4. The limit of a rider (PLAN-15 §7 item 8), and the validity from its setting.
5. The work that removes old estimates (PLAN-15 §7 item 9), as P-2 found it. A test server does not start it by itself.
6. Tests of the path, with the played route service:
   - the test rule of F-04 with routes of 10 km in 16 minutes, 1 km in 2 minutes and 10.3 km in 15 minutes (F-04/AC-1 to F-04/AC-3);
   - two active types and one that is switched off, in their order, each with its capacity and with its name in Arabic and in English (F-15/AC-1, F-02/AC-1, F-02/AC-2, F-02/AC-4);
   - each failure of the table: a destination that is too near, a pickup point outside the service area, no road, and a route service that is away (the first half of F-04/AC-6);
   - an answer without items, where no type has a rule;
   - a driver, a rider who has not finished the registration, and nobody (F-02/AC-6).

   This is AC-15-j.
7. Tests with a moved clock: an estimate one second before its end and one second after it, a change of the setting, the limit of a rider with its time to wait, and the removal 60 minutes after the end, with one round of the work. This is AC-15-k.

### P-10 What a trip asks

1. `IEstimates` of PLAN-15 §3.9: one estimate for the rider who asked for it.
2. Tests: a rider's own valid estimate with every value, the estimate of another rider (F-04/AC-8), an estimate that was made 11 minutes ago (F-04/AC-5), an estimate whose service type was switched off since (F-02/AC-5), and an estimate after its removal. With the test of `IFares` in P-7 for a version that has ended (C-08/AC-3 at the service), this is AC-15-l.

### P-11 The description and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read both differences. The description has one new path with what it takes and gives, and no other change. The client has its method, and nothing that a screen needs is written by hand. If the tool cannot write this body or this answer, teach the tool, with its tests.
3. Run the stage `apps`. This is the first half of AC-15-u.

### P-12 The panel: the list, a draft, the comparison

1. The pages of PLAN-15 §3.12 in `src/Taxi.Modules.Admin/Api/Catalog/`, with `RecordPages` as far as it fits. What it lacks for a record with states, add where every later page can take it.
2. The list with its five words and its filters, in the order that you choose (PLAN-15 §7 item 6).
3. A draft: the form with the fields of P-4, a new draft from another version, the deletion, and the values as a text for who may only see.
4. The comparison with the three sample trips (PLAN-15 §7 item 7), through `IFareRules`. The page calculates nothing itself.
5. The words in both languages (PLAN-15 §7 item 14).
6. Tests with `PanelServer` and `Browser`, in both languages: the list with each word and each filter, a draft with amounts in both forms of the digits, a third decimal and a negative amount with their field, a stale save, a new draft from a published version, a published version without a form (F-15/AC-4), the comparison beside a version in force and without one, and the texts, the direction and the digits. This is AC-15-o, and it adds to AC-15-s.

### P-13 The panel: the publication, the withdrawal, and the other pages

1. The page before a publication and the publication, the page before a withdrawal and the withdrawal.
2. Tests of who may what, for each of the five roles: who may only prepare gets no button to publish, and a `POST` of such a person is refused, stands in the audit log, and leaves the version a draft (F-15/AC-6, C-08/AC-5). A publication without the reference marks its field (C-08/AC-2). A change that is sent to a published version is refused and changes nothing (C-08/AC-4). An auditor sees everything and changes nothing. This is AC-15-p.
3. The link of the home page, and the kind in the list of the tests that run for every kind of record.
4. The page of the service types: a type with a version in force, one with a version that starts tomorrow, and one without a version. The forms of a zone: the refusal of PLAN-15 §3.5 with the name of the other zone, on a change of a border and on the switch. Decide whether the page of the zones says what a zone carries (PLAN-15 §7 item 12). This is AC-15-q, and with P-12 it ends AC-15-s.

### P-14 Logs, and what must not have changed

1. A test asks for estimates with coordinates that it can find again, once with success, once outside the service area, once without a road and once while the route service is away. It also sends the forms of this plan. Then it reads the log of the server. None of the coordinates and none of the values is there. This is AC-15-t.
2. Look at `git diff --stat` against `main`: of the apps and their packages only the client, nothing under `deploy/`, and neither the list of the permissions nor the roles. Run the stage `deploy` of the pipeline on this computer. With P-11 this is AC-15-u.
3. `python tools/db.py check` passes. Only the module `Catalog` has new migrations, and they add tables and change none (PLAN-15 §7 item 15). This is AC-15-v.

### P-15 The trial in a browser

1. Start the development database, as the guide says.
2. Give `tools/browser_records.py` a part for the fare rules (PLAN-15 §7 item 16): somebody with the role `Accountant` prepares a draft and sees the comparison, and finds no way to publish. Somebody with the role `SystemAdmin` publishes it with a reference, makes a second version from it, publishes that one, and withdraws it. A publication without a reference is refused. A step of the trial waits for what it needs on the page, and never for a fixed time alone.
3. Run it in Arabic and in English. Look at every picture yourself: the direction of the page, the words, the amounts with their code, the start in the time of Damascus, and the comparison.
4. Repair what a picture shows, run the stage that covers it, and run the trial again.
5. Remove the profile of the browser. Write into the progress log what ran and what you saw. This is AC-15-w. If section 4 ends this part, write "not proven" with the reason.

### P-16 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 7, how a module asks for a fare and for an estimate, how a page shows a moment, how a form reads an amount, a day and a time, how a record with states gets its pages, and how work that runs by itself is added and tested. In section 8, the ports of the tests and what keeps them low. The new files in the map of the repository, and the messages of the new checks in the table of the failures.
2. **`docs/spec/`:** the words of PLAN-15 §3.16 in `01-glossary.md`. In `02-conventions.md`: section 1 with the one path of the group, section 4 with the form of a moment on a page, section 5 with the new codes, section 10 with the limit of a rider, section 13 with the estimate, and the path with its answer where section 17 has the paths of the maps. In `06-settings.md`: the limits of the three settings. In `08-screens.md`: the addresses and the states of S-A-13 as they are built. In F-04, F-02, F-15, C-08 and C-15: the limits, the states, the parts of a fare, the one path, and what PLAN-16, PLAN-21, PLAN-24 and PLAN-39 complete. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-15 §7, with the limits that moved (PLAN-15 §7 item 13), and these points of PLAN-15 §3: a series and its versions, the start as a moment, the three states with the number, the rule of the zones as it is built, one path in the place of two, the life and the limit of an estimate, the five parts of a fare, and the one type for the time of Damascus.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether F-15 BR-7 holds for every two zones that carry one service type, as it is built, or only for zones with other amounts: `Team`, before PLAN-44. The default: as it is built;
   - whether a version must be published a least time before its start, so that a new fare is known before it counts: `Authority`, before PLAN-39. The default: any moment in the future;
   - whether one estimate may start more than one trip: `Team`, before PLAN-16. The default: a trip uses an estimate once;
   - how long an estimate is kept after its end, and how many a rider may ask for: `Team`, before PLAN-41. The default: 60 minutes, and 30 in 5 minutes;
   - which three sample trips fit the town of the company: `Team`, before PLAN-44. The default: the three of this plan;
   - what happens to the amounts when the code of the currency changes: `Team`, before PLAN-42. The default: a version keeps its code, and a new version has the new one;
   - how the series of a zone ends, so that the fare for all zones counts there again: `Team`, before PLAN-44. The default: it does not end, and staff draw a new zone that carries nothing.

   Leave `Q-05`, `Q-06` and `Q-110` open with their defaults, and write at each that PLAN-15 built on it. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-15-x.

### P-17 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the ports at its end as in P-3. This is AC-15-d.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. No picture of a trial and no profile of a browser is in it.
4. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
5. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
6. If a job took more than 12 minutes, say so in the final report.

### P-18 Final report and merge

1. Write `reports/plan15-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists: the versions, the calculation, the estimate, the interfaces, the pages, and the tests by kind;
   - the table AC-15-a … AC-15-y with Pass, Fail or "not proven", and its evidence;
   - the criteria of F-04, C-08, F-15.2 and F-02, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-15 §7, each in one line, with their numbers in the register;
   - where you left PLAN-15 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-15 §2 was wrong;
   - the ports: the number before the plan, after P-3 and at the end, and what brought it down;
   - the trial: what it did and what was refused, in both languages;
   - the new questions, each with its owner and its plan, and the two questions of the company that are still open;
   - what is on the owner's computer now, and how it is removed;
   - what a later plan must know: for PLAN-16, `IEstimates` with its three refusals, the version and its number, that an estimate is not used up, and that the code for a point outside the service area is declared; for PLAN-20, the parts of a fare; for PLAN-21, `IFares` and the two settings that wait; for PLAN-24, the path with its answer and its failures, and the method of the client; for PLAN-39, the question for the price page; for PLAN-41, the limit and the life of an estimate; for PLAN-43, what one estimate asks of the route service and of the database;
   - readiness for PLAN-16 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the browser with its profile, and the scratch folders.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-15-y.

## 6. Done means

- AC-15-a … AC-15-y of PLAN-15 §5 all pass, each with its evidence in the final report. "Not proven" is allowed for AC-15-w alone. AC-15-d may fail only as section 4 says, and then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or holds a secret.
- No screen of an app changed, no permission, no role, and nothing under `deploy/`. The description of the interface has one new path.
- No amount and no step of the calculation is a binary fraction.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, and none of its conditions changed its word.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل جواب الشركة عن السؤالين Q-05 و Q-06 أو تجربة الصفحات، أو «لا شيء الآن»>

- ما أُنجز: <قواعد الأجرة بإصداراتها، وحساب الأجرة، وتقدير الأجرة للزبون، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-04 و C-08 و F-15: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- التجربة في المتصفح، وهي ليست اختباراً: <ما أُعدّ ونُشر وسُحب، بالعربية والإنجليزية، أو «لم تثبت» مع السبب>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها، وما الذي أنزله>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما لم يُثبت بعد: <ومنه ما ينتظر الخادم والهاتف الحقيقي>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»>
- كيف تجرّب بنفسك: <ثلاث خطوات: تشغيل الخادم، والدخول إلى اللوحة، وفتح /admin/fare-rules>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-16 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan15-final-report.md
```
