# PLAN-19 agent prompt — The notifications

You are the implementation agent for **PLAN-19** of the taxi system. Execute this prompt completely in this session.

This plan tells people what happens: a list of notifications for each rider and each driver, a message on the channel, a push on the phone when no app has received it, an SMS for the kinds that the company wants, alerts for the staff who assign trips, and texts in both languages that staff can change. It builds no screen of an app, no trip code and no real provider of SMS. After the merge you bring the test environment of the owner to this state.

## 1. Situation

- `main` equals `origin/main` at `afc0e41`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has five plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, and the dispatch. Gate G0 is open by the decision D-259 of the owner.
- The trips and the dispatch tell events, and nobody hears them for a person. The module `Messaging` has the channel, the SMS with a test provider, and one text. `cfg.feature.push` exists, and nothing on the server reads it.
- **No project at Google exists, and no app has the library for a push.** You build the part of the server and try it against a played service. No push of this plan reaches a phone, and no file says that one did.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. Since 2026-12-28 it runs the merge of PLAN-18. **You bring it to the merge of this plan in P-23, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- Three questions stand beside this plan and are open: `Q-20` of the authority, `Q-22` of the company and `Q-72` of the team. This plan builds on their defaults. Do not wait for an answer.
- Later plans stand on this one: the trip code (PLAN-20), the lists on a screen with the first real push (PLAN-26), the offer for a hidden driver app (PLAN-28), the pages of staff (PLAN-31 and PLAN-32) and the provider of SMS (PLAN-37). You build none of them.
- This plan adds six operations for the apps, two events of the channel, one page of the panel, one command of `tools/deploy.py`, and a way out through the proxy for two questions.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-18 one run of the stage `server`, with its two cultures, left 13,982 of them free.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it, except the four folders that P-0 names.
- Each run of the pipeline on a request uses about 24 minutes of the owner's account. Its longest job took 7:18 in PLAN-18, and the pipeline stops a job `server` after 20 minutes. Do not raise that limit. Say the real number of minutes at the end. The two rehearsals take 19 and 13 minutes on this computer. Run each once, and once more only after a repair.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-19-notifications.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5. In section 7 a table and its migration, an event and its handler, an event of the realtime channel, the first event of a connection, an error code, a setting, a path for riders or for drivers, a page of the panel, a kind of record with its list and its forms, a moment, a day and an amount on a page, what another module hears and asks of a trip, an offer and its results, an acceptance across two modules, work that runs by itself, a permission, an audit entry, an SMS, an endpoint, a call to another service, a public path, and a setting or a secret of an environment. Sections 8 and 9. Section 11, whole.
3. `reports/plan18-final-report.md`, whole. In `reports/plan16-final-report.md` and `reports/plan08-final-report.md` what each tells PLAN-19. For P-23: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «القرارات التقنية», «وحدات الخادم», «نموذج البيانات» and «المخاطر ومعالجتها». In `docs/plans/ROADMAP.md`: the rows of PLAN-19, PLAN-20, PLAN-22, PLAN-26, PLAN-28, PLAN-31, PLAN-32 and PLAN-37.
5. `docs/spec/07-notifications.md`, whole. `docs/spec/features/F-12-notifications-account-deletion.md` in F-12.1, and `docs/spec/capabilities/C-16-sms-delivery.md`, whole. In F-05, F-06, F-08, F-09 and F-16, and in the capabilities C-02 and C-05, every line with a key of a notification.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 6, 9, 12 to 14 and 18. `04-roles-permissions.md`. `06-settings.md` with its rules and its limits. In `08-screens.md` S-A-24, S-R-15 and S-D-14. In `09-non-functional.md` N-08, N-10 and N-30. In `10-compliance.md` R-01, R-08 and R-12.
7. In `docs/spec/11-open-questions.md`: `Q-20`, `Q-22`, `Q-72` and `Q-125`.
8. In `docs/DECISIONS.md`: D-013, D-014, D-038, D-080, D-088, D-132 to D-148, D-232, D-240, D-242, D-259, D-355, D-357, D-403 to D-405 and D-412 to D-440.
9. The code. `src/Taxi.Modules.Messaging`, whole. In `src/Taxi.Modules.Identity`: the devices, the sessions and the accounts. In `src/Taxi.Modules.Dispatch`: the offers with their card, the watch of the searches with its signal, and the handlers of the events. In `src/Taxi.Modules.Trips`: what tells the events. In `src/Taxi.Modules.Catalog`: the calls to the map services, and the removal of old estimates. In `src/Taxi.Modules.Admin`: `Api/Panel`, and one kind of record. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the secrets that come as files, and the commands.
10. `deploy/compose.yaml`, `deploy/proxy/Caddyfile`, `deploy/environments/test.env`, `deploy/host/host.py`, `deploy/host/environment.py` and `deploy/host/release.py`. In `tools/deploy.py` and `tools/deploy_host.py` the command `certificate` and the words of `state`. For P-23: `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.
11. The tests in `tests/Taxi.IntegrationTests/Messaging`, `Realtime`, `Dispatch`, `Trips`, `Identity`, `Settings`, `Panel`, `Staff`, `Events`, `Logs`, `Deployment` and `Support`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`. `deploy/tests` and `tools/tests`. `tools/live_trial.py`, `tools/deploy_trial.py`, `tools/deploy_rehearsal.py` with its shared part, and `packages/core/tool`. `tools/api.py`, `tools/client.py`, `tools/db.py` and `tools/ci.py`.

**Precedence:** this prompt and PLAN-19, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-19 §6 lists what waits for later plans. You work in the module `Messaging`. In the modules `Identity`, `Dispatch`, `Trips` and `Admin` you add what PLAN-19 §3 and PLAN-19 §4 name, and nothing else. Of the apps, only the client that is written from the descriptions and the trial of `packages/core` change. No screen, no permission and no role is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare in a text is data of the system and is not meant.
4. **Status.** Your decisions are `Proposed (PLAN-19)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No push of this plan reached a phone. A played service proves that we do what the documentation of Google says, and neither that Google does, nor that a phone in Syria gets anything. The test provider sends nothing. A rehearsal in a box proves the tools, and not the host of the owner. What P-23 shows holds for that one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-19 §3.19 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** A notification says what a person does and when. No text of one, no push token, no name and no phone number stands in a log, in the text of an error, in an event, in a message of the channel or in an audit entry. Two things are allowed: the text of an alert for staff in its message, because it holds nothing of a person, and the texts of staff in their audit entry. A push holds no name, no phone number, no place and no code. A text with a code is stored nowhere. A type that holds one of these is a class and no record. The data of a test are invented.
8. **No trip waits for a notification.** A handler that fails holds back every later event of its trip, for every module. So what is missing is left out, a question that fails is one without an answer, and nothing of the push service, of the SMS or of a text of staff can make a handler fail. The same holds the other way round: nothing that this plan notes stands in the way of an acceptance.
9. **One module, one transaction.** No transaction spans two modules, and none stays open while somebody outside is asked. What two servers may do at one moment is decided by the database, and a test lets them meet.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no trip code, no kind of a later plan, no page with alerts, no library in an app, no real SMS. A part that a test plays lives in the tests alone: no line of a test is compiled into the server.
11. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. Only the trial of P-17 waits, because it asks a running server. A server of the tests starts no round by itself, and a test runs it. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, or where P-3 names it, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, and a number has the same digits in both. A number and a moment travel in one form whatever the culture is.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. The Domain of a module knows no database, no store and no web. A module knows another one only through `Taxi.Shared`. Only `Messaging` hands over an SMS or a push, and every other module sends an SMS through `ISmsSender` alone.
14. **Tools of others.** This plan needs no new package, no new library and no new image. Do not trust what you remember of FCM: the documentation of the day counts, and P-2 reads it. Do not trust a fact of PLAN-19 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or the key of a service account, not even a made-up one. The only credentials in the repository stay those of local development. A test, a trial, a rehearsal and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-23 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. The boxes of the rehearsal are yours. In P-23 only `python tools/deploy.py`, and the trial that goes through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, you make no account and no project at Google, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database for P-2, the containers of the stage and the boxes of the rehearsal, and to remove the four folders of P-0. A port that you open listens on the loopback of the computer alone. Put every copy and every scratch file of this plan into one folder outside the repository. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, and GitHub. In P-2 the public documentation at `firebase.google.com` and `developers.google.com`, to read it. In P-23 the host of the owner, as rule 16 says. Nothing else, and above all no service of Google: neither `fcm.googleapis.com` nor `oauth2.googleapis.com` gets a question from this computer, from a test or from a box.
20. **Git.** Work on the branch `plan-19-notifications`, created from the newest `origin/main`. Commit after every step with the message `plan-19: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run, the trial and the rehearsals. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-19 §3 and §7, and record the decision. Do not ask him for a phone, for a project at Google or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder;
- a secret was pushed.

Each of these ends one part and never the run:

- P-2 cannot read the documentation of FCM from this computer. Build on PLAN-19 §2, and say in the final report that nobody compared it on that day.
- P-19 meets a rehearsal that fails for a cause that this plan did not make, and that you cannot repair inside rule 1. Write exactly what failed, go on with the plan, and say it in the first line of your final reply. AC-19-t then fails, and the owner decides.
- P-21 counts fewer free ports than AC-19-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-23 meets a stop of PLAN-19 §3.17, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-19-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan19-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the tools and the documentation really say, in the progress log |
| P-3 | The ground: two steady tests, the settings, the kinds, the questions, the tables | what every later step takes |
| P-4 | The texts | values, parts that are left out, numbers with nouns, reasons |
| P-5 | What begins a notification | the handlers of nine kinds, and no trip that waits |
| P-6 | The two lists | four operations, `NotificationCreated`, what an app received |
| P-7 | The push token | two operations, one device, the end of a session |
| P-8 | The round and the push | the second step, the test provider and its page |
| P-9 | An offer, and a driver who fell silent | the note beside an offer, two pushes that hurry |
| P-10 | The client of FCM | a signed request, a played service, each answer |
| P-11 | The SMS as the third step | the setting with the kinds, one SMS at most |
| P-12 | The alerts for staff | `TripNeedsAttention` |
| P-13 | The page of the texts | the list, the form with its examples, the way back |
| P-14 | The removal, restarts and two servers | nothing lost, nothing twice |
| P-15 | The way out of an environment, and its key | the proxy, and `push-key` |
| P-16 | The descriptions and the client | the files that are written anew |
| P-17 | The trial of the notifications | the whole way at a running server |
| P-18 | Logs, and what must not have changed | the test of AC-19-u, the comparisons |
| P-19 | The tools and the rehearsals | the stage `deploy`, and both rehearsals from nothing |
| P-20 | Guide, specification, decisions, questions | the documents of PLAN-19 §4 |
| P-21 | Pipeline, request and green checks | every job green, and the ports |
| P-22 | Final report and merge | `reports/plan19-final-report.md`, the merge |
| P-23 | The test environment of the owner | the merge runs there, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan19-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-19` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-19`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-19 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-20`, `Q-22` or `Q-72`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `afc0e41` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. Every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything. The two older tests of PLAN-19 §2 may fail by chance: when nothing else failed, run the stage `server` once more. P-3 repairs them.
8. PLAN-18 left four copies of the repository, which its report calls useless: `C:\taxi-faults-0`, `C:\taxi-faults-1`, `C:\taxi-faults-2` and `C:\taxi-rehearsal-18`. Remove each one that is there, after you saw that it is a copy of this repository and that nobody changed it since that plan. Touch no other folder. When you may not remove them, leave them, and put the command into your final reply.
9. Create `reports/plan19-progress.md` with the start time, what you found for AC-19-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-19-notifications`.
2. Commit `docs/plans/PLAN-19-notifications.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-19 plan and prompt`. Record its hash for AC-19-a.

### P-2 First try

Before anything is built on them, try these in scratch folders outside the repository (AC-19-b). Every container, file and database of this step ends with the step.

1. **The ports.** Read in the guide how the ports of the tests are counted. Run the stage `server` and count the free ports at its end. This is the number before the plan.
2. **A handler that fails.** In a server of the tests, one more handler of `trips.trip.accepted.v1` that always throws. Then two more steps of the same trip. What do the modules `Dispatch` and `Payments` hear of them, and when? This is what PLAN-19 §3.2 keeps away.
3. **The events.** Read the fields of the ten events of a trip and of the three of the dispatch. Does each name what its kind needs? At the moment of `trips.trip.accepted.v1` the module `Dispatch` may not have noted the acceptance yet: which row tells the arrival time then, also for an offer of staff and for a trip that searched twice?
4. **The inbox of `Messaging`.** The module has the outbox alone. What does the mapping with an inbox add, and does its migration only add? Read what a transaction holds while a handler asks another module, and how the handlers of `Dispatch` do it.
5. **Rows that are due, with somebody outside.** Read `SearchWatch`, its signal and how a round takes its turn. In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback: 1,000 rows that are due, two workers, and a played service that needs 50 milliseconds. Each row goes out once, and no connection waits for the service. What happens to a row whose worker stopped after it took the row?
6. **The list.** In the same database a million notifications of 10,000 persons: the newest 20 of one, the next 20 after a cursor, the number of the unread ones, and the removal of the old ones. The plans and the times, and the indexes that they need.
7. **The note beside an offer.** Read the guard of `dispatch.trip_offers`. A driver reads his card 5 times at the moment in which he accepts, 1,000 times: does an acceptance ever fail, wait or get another answer because of the note?
8. **The texts.** As a scratch function: a value, a part in square brackets with its value and without it, a bracket without its pair, and a bracket in a bracket. How many SMS does each text of PLAN-19 §3.3 need with its longest values? One sign outside the small alphabet of the SMS makes the whole message shorter: 70 signs for one, 67 for each of several.
9. **The documentation of FCM on this day.** Read what it says of a message to one installation, of `android`, of the answers, of the limits, and of the sign-in with the key of a service account. Is `fid` still the field for an installation, and what does it say of `token` and of `android_v2`? Compare all of it with PLAN-19 §2. Where they differ, the documentation of that day wins, and a decision says so.
10. **The signature.** Make an RSA key, write it as the file of a service account would hold it, read it back, sign the request for an access token with what the platform has, and check it with the public half. The file has the line breaks of the key as two signs, `\n`.
11. **A played push service.** Read how the tests play the map services. Play both questions of FCM, each answer of the documentation, a token that ends, and a service that does not answer.
12. **The page `/dev/sms`.** Read the three places that find a code on it: `packages/core/lib/src/testing/live_server.dart`, `code_on` in `tools/live_trial.py`, and `sign_in` in `deploy/tests/stage.py`. Which second part of the page changes nothing for them, also when a push has a number with six digits?
13. **The way out.** With the pinned image of the proxy in scratch containers: an address on the inner network alone that passes two questions on to a played service outside over TLS, and refuses everything else. How does a test put a played name in the place of the real one, and whom does the proxy trust then? What does it write into its log?
14. **A setting with a list.** Read `Setting`, the store of the settings, `SettingDeclarationTests` and the way of a setting to an app. What does a list need as text, in the code and in `06-settings.md`?
15. **The descriptions and the client.** In a scratch copy of the repository: a `GET` with `limit` and `cursor`, a `PUT` with a body that answers 204, a `DELETE`, an event for both apps, and an event for the panel alone that holds a text in two languages. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes in the files.
16. **The page of the texts.** Read `RecordPages`, `PanelPages` and one page with several lines in a field. Which parts fit a kind that nobody adds or deletes, with a preview and without a script?
17. Write all of it into the progress log: what each try showed, and which fact of PLAN-19 §2 was wrong. Remove the containers, the database and the scratch folders.

### P-3 The ground: two steady tests, the settings, the kinds, the questions, the tables

1. **First, in a commit of its own, the two older tests of PLAN-19 §2.** `StopTests.On_the_signal…` gets a limit of time on its second client, so that a question without an answer is asked again. `VehiclePageTests.A_vehicle_type_is_added_changed_and_deleted` makes the record that it expects. Neither expects less than before. Run each 20 times in a row. This is a part of AC-19-w.
2. The form of a setting that holds a list of known names (PLAN-19 §7 item 13), and the three settings of PLAN-19 §3.15 with their limits, as the guide says for a setting. The row of `cfg.messaging.sms_events` gets the text of its default.
3. **The kinds, in one place of the code:** each with its key, who reads it, its ways, and its values. A value says whether the kind can do without it and whether it names a person. The handlers, the texts, the page, the setting and the test against `07-notifications.md` all read this one place.
4. The questions between the modules of PLAN-19 §3.15 in the shape that you choose now (PLAN-19 §7 item 5): an account, its push tokens, the arrival time of an acceptance, whether an offer still waits, and the number of a trip. The module that owns a thing answers. An unknown one is an answer, and no exception. The types with a name, a phone number or a push token are classes.
5. The two messages, registered as the guide says for an event of the realtime channel (PLAN-19 §7 item 14).
6. The tables of the module (PLAN-19 §7 item 1), as the guide says for a table: one notification for an event, a person and a kind, with what became of its steps, and one text of staff for a kind. The mapping with the inbox. The migration and its script.
7. Tests: each limit of the settings at its edge, and each list that PLAN-19 §3.12 refuses. The kinds in the code against the rows of the specification: the key, who reads it and the ways. A second notification for one event, person and kind is refused by the database. With P-4 this is AC-19-c.

### P-4 The texts

1. The reader of a text with its braces and its brackets, in the `Domain`, without a server (PLAN-19 §7 item 2).
2. The values with their forms, as PLAN-19 §3.3 says. The noun of a number in Arabic: one, two, 3 to 10, and from 11 on again the single form. From 100 on the last two digits decide, and 100, 101 and 102 take the single form.
3. The words of each reason for the one who reads it, beside the names that stand in `CancellationReasons`, and the words of the four reasons for staff (PLAN-19 §7 item 3). Nothing is said for "another reason".
4. The defaults of PLAN-19 §3.3 in the code and in `07-notifications.md`, with the rule of the brackets and of the nouns there. The rows of later plans get the same two rules.
5. `SmsSender` takes its text from the same place: the text of staff when there is one that counts, and the default otherwise. The verification code goes out as before.
6. How many SMS a text needs, with its longest values.
7. Tests without a server: 1, 2, 3, 10, 11, 100 and 103 minutes in both languages. An arrival of 1 second, of 60 and of 61. An amount that is whole, and one that is not. Each text of this plan with all of its values, and without each value that may be missing: no double space, no sign that hangs in the air. Each reason that reaches somebody else, for each reader. The same results under both cultures. This is AC-19-f, and it ends AC-19-c.

### P-5 What begins a notification

1. The handlers of the eight events of a trip that begin the first nine kinds of PLAN-19 §3.1, each with an inbox. A cancellation can tell two persons.
2. What a text needs is asked as P-2 found it best. **A question that fails is one without an answer:** the part is left out, and the log gets one warning with the kind of the failure and nothing else. A text of staff that does not count is passed over in the same way.
3. The notification with both of its texts, the moment at which its second step is due, and `NotificationCreated`, all with one save.
4. Tests of who is told, each with a rider, a driver and a third account. A rider who cancels tells the driver and not himself. Staff who cancel tell both, each with the reason in his own words (F-16/AC-11). A cancellation while the trip searched tells no driver. A driver who gives the trip back tells the rider (F-08/AC-6), and the next acceptance begins another notification. An arrival tells the rider (F-08/AC-4), and so does a search without a driver (F-05/AC-4). An event that comes twice begins one. With P-9 this is AC-19-d.
5. Tests of what is missing: a driver without a name that somebody can ask, an acceptance without an arrival time, and each question that throws. Every time the notification begins, its text has no hole, and two later events of the same trip are handled at once by every module that hears them. With P-13 this is AC-19-e.

### P-6 The two lists

1. The shared form of a list with a cursor (PLAN-19 §7 item 6), in `Taxi.Shared`: `limit` with its default and its bound from the conventions, `cursor`, `items` and `nextCursor`. A cursor that nobody can read is `common.validation_failed`.
2. The four operations of PLAN-19 §3.6, as the guide says for an endpoint and for a path of riders and of drivers.
3. **The reading marks what it gives as received** (PLAN-19 §3.5), in the same request, for those that had no mark. A reading that finds nothing new writes nothing.
4. Tests: a rider with 45 notifications reads three pages, each once and in their order, also when a new one comes between two pages. The same with a driver. The text follows `Accept-Language`. Reading up to one leaves a newer one unread. An unknown identifier, the one of another rider, and the one of a driver with the same phone number answer `common.not_found`. A rider, a driver, a staff member and nobody at each path. This begins AC-19-g.
5. A test with a server that runs by itself and an app that is connected: from the step of the trip to `NotificationCreated` at most 2 seconds, the message without a text, and then one new unread item in the list (F-12/AC-1 at the server). Write the measured time into the progress log, and beside it what the handlers of this plan add to an event of a trip. This is AC-19-h.

### P-7 The push token

1. In the module `Identity`: the push token of a device with the name of its service, where you decide (PLAN-19 §7 item 8), with its migration and its script.
2. The two operations of PLAN-19 §3.9. The device comes from the session. A token that is empty, too long or has a sign that no such value has is `common.validation_failed`.
3. Whoever brings a token takes it from every other device, in one transaction that two requests at one moment cannot break.
4. The step that ends a session takes the token of its device away, for each reason.
5. The answer to the question of `Messaging`: the push tokens of an account whose session lives, and the language of the account. The other question forgets a token that a push service calls gone, and only when it is still the same one.
6. Tests: a rider with two phones has two. A phone that a second account signs in on has the token of the second one alone. The five reasons of an end, each: a sign-out, a new sign-in on the same phone, another phone of a driver, a refresh token that was used twice, and a block. A session whose time is over. Two devices that bring one token at the same moment, 100 times. No answer of the interface has a token. This is AC-19-m.

### P-8 The round and the push

1. The round of PLAN-19 §3.4 (PLAN-19 §7 item 4): it takes what is due, asks for the push tokens, hands over, and notes what became of it. Nothing of the database stays open while a push service is asked. A server of the tests does not start it.
2. The interface of a push service inside the module, with the answers of PLAN-19 §3.8, and the push itself: the text without what names a person, its identifier, its kind, its trip or its offer, its channel, its name on the phone and its end.
3. The test provider with its last 50 pushes, and its part of the page `/dev/sms` below the SMS (PLAN-19 §7 item 16). It shows the time, the kind, the text, what stands beside the text, and for which kind of account it was. It shows no push token.
4. Tests, with a moved clock and a played push service. An app that reads its list after 4 seconds: no push. One that reads nothing: one push after 5 seconds, in the language of the account, and the list has the notification once (F-12/AC-2 and F-12/AC-4 at the server). A rider with two phones gets two pushes, and none when the app of one of them has read the list. A rider without a push token gets none. The same with the flag off, before the event and between the event and its delay. The start of a ride never becomes a push. A changed delay counts for the next notification. A busy service is asked again with growing pauses, and never after the end of the push. A token that is gone is forgotten, and the other phone still gets its push. Each of the five states of PLAN-19 §3.4 is reached. This is AC-19-i, and it begins AC-19-l.
5. A trial of each program that finds a code on the page, with a push that has a number with six digits: every one still finds the code of its number.

### P-9 An offer, and a driver who fell silent

1. In the module `Dispatch`: the note that a card was read, the first time alone (PLAN-19 §7 item 7), with its migration and its script. The row of the offer, its version and its guard do not change. When the note cannot be written, the driver gets his card all the same.
2. The handler of `dispatch.offer.sent.v1`, and a second step that asks whether the offer still waits and whether its card was read. Its push ends with the deadline, and it stands in no list.
3. The handler of `dispatch.driver.presence_ended.v1`: the notification without a message on the channel, and its push at once.
4. Tests of an offer, with a moved clock: the card is read after 2 seconds, and no push goes. Nobody reads it: after 5 seconds one push with the 10 seconds that are left (F-06/AC-4 at the server). An offer that ended after 3 seconds, by an acceptance of another driver, by a cancellation and by staff: no push. A delay that is longer than the time of the offer: no push. An offer by the straight line: the text without the minutes. An offer is in no list, and never becomes an SMS.
5. Tests of the note: 1,000 acceptances with a reading of the card at the same moment. Each gets the answer that it gets without one. Write the time of 1,000 with the reading and of 1,000 without it into the progress log. This is AC-19-j.
6. Tests of the silence, with a moved clock: 61 seconds without a place, then one unread notification in the list of the driver, one push at once and nothing on the channel (F-06/AC-6). He comes back and falls silent again: a second one. This is AC-19-k, and it ends AC-19-d.

### P-10 The client of FCM

1. The client of PLAN-19 §3.10 (PLAN-19 §7 items 9 and 10), by what P-2 read in the documentation: the signed request, the access token that is kept until shortly before its end, and the push with its fields. Both addresses are values of the configuration, with the ones of Google as their defaults. A server of the tests never has those: without a played service both lead to a place where nobody listens.
2. Each answer becomes one row of PLAN-19 §3.8. An access token that is refused is asked for once more, and once only. A refusal with 400 says in its details whether it means the message or the installation: only the second one forgets the push token.
3. Which service works: with a key FCM, without one the test provider in `Development` and `Staging`, and none in `Production`. The log says at the start which one it is, and nothing of the key. A key that nobody can read is one line of the level `Error`.
4. The client logs nothing of a question, uses no proxy of the computer, follows no other address, and has a limit of time and a pause, as the guide says for a call to another service.
5. Tests against a played service that checks the signature with the public half of a key that the test made: the fields of a push for a trip, for an offer and for a silent driver, and nothing beside them. Two pushes with one access token, and a new one before its end. Each answer of the documentation. 5 failures and the pause. No answer in time. A server of `Staging` and one of `Production` without a key, and one with a key that is broken. This is AC-19-n, and it ends AC-19-l.

### P-11 The SMS as the third step

1. The third step of PLAN-19 §3.4, in the same round, with the rules of PLAN-19 §3.12. The number and the language come from the account, and the text is the one of the list.
2. Tests: with the default no notification becomes an SMS. With `ntf.driver_arrived_rider` in the setting: a rider without a push token gets one SMS after the delay, and so does one whose push nobody took at the first try. One whose push was taken gets none, and one whose app was faster gets none. With the flag of the push off the SMS still goes. A setting that changes while a notification waits counts at its third step. A provider of SMS that fails holds nothing back, and the next round does not send a second one. The verification code goes out at once with its new text, in both languages. This is AC-19-o.

### P-12 The alerts for staff

1. The handlers of `trips.trip.attention_needed.v1` and of `dispatch.trip.assignment_needed.v1`, and `TripNeedsAttention` with what PLAN-19 §3.13 says. Nothing of it is stored but the message on its way.
2. Tests with a connected staff member of each of the five roles: the two with the permission hear it, and the other three do not. Each of the four reasons, with the number of the trip and the text in both languages. One event, one message, also when the event comes twice. A trip in the mode `Manual` (C-02/AC-6 at the message), and one whose cash nobody confirmed for 16 minutes (F-09/AC-5 at the message). A trip whose number nobody knows: the text without it. Riders and drivers hear nothing. This is AC-19-p.

### P-13 The page of the texts

1. The service in the module `Messaging`, with the permission in its first line, behind an interface of `Taxi.Shared`: the kinds with their texts, one kind, a change, and the way back to the default. The checks of the table in PLAN-19 §3.14 stand in one function, which the start of a notification uses too.
2. The page in the module `Admin`, as PLAN-19 §3.14 says (PLAN-19 §7 item 15), with a sentence for each event in both languages (PLAN-19 §7 item 3), and its line on the home page of who may open it. It needs no script.
3. The audit entry with both texts before and after, as the guide says. Nothing is written when nothing changed.
4. Tests: each of the five roles. The list with every kind in the order of the specification. Each refusal of the table, with what was typed still there. A stale save, and two first changes of one kind at the same moment. A text with signs of HTML is shown as it was typed, on the page and in the list of a rider. The next notification has the new text, and the one of before keeps the old one. The verification code with a changed text. Back to the default. A text that no longer passes, written into the table by the test: the default counts, the page says so, and the notification still begins. This is AC-19-q, and it ends AC-19-e.

### P-14 The removal, restarts and two servers

1. The removal of what is older than `cfg.messaging.inbox_days`, and of the rows of offers after a day `[proposed]`, as the guide says for work that runs by itself.
2. Tests, with a moved clock: at 90 days the notification is there, and a moment later it is gone, with its number of unread ones right. A shorter setting removes more in the next round. This ends AC-19-g.
3. Tests of a restart: a new server on the same database hands over what was due in between, and drops what had its end. Two servers run the round at the same moment, 100 times, and the played service gets each push once. A server that stops between the hand-over and the note: the next one does at most one more push, with the same name. A channel that carries nothing: the message waits, and the push goes. This is AC-19-r.

### P-15 The way out of an environment, and its key

1. The proxy: an address inside with two paths, as P-2 tried it (PLAN-19 §7 item 11). Each path takes one method and goes to one fixed name outside. It listens on the inner network alone. The server gets the two addresses in `deploy/compose.yaml`. The names outside stand in one place of the repository, and the tests put a played one there.
2. `push-key`, as PLAN-19 §3.11 says (PLAN-19 §7 item 12), in the way of the command `certificate`: the form is checked on the computer of the person, the text goes through the input and never through an argument, the host writes the file for the server, and the server starts again. `none` removes the file. `state` has one line about it. Nothing of the key, and not the name of its project, is printed.
3. A host that was set up before knows the command after its next `setup`. A release needs no `setup` for this plan. Look that this is true: no new secret is asked for in the first step of a release, and a server without a key starts.
4. Tests in the stage `deploy` with a played service outside: both questions arrive with their body and their header, and the answer comes back. Another method, another path, a longer path, a name of another service in the header, and the public port of the proxy: each is refused. The server and a client inside still reach nothing else outside. The log of the proxy has no line, no path and no token. Then the whole way once: a server with a made-up key, one push, and the played service has it.
5. Tests of the tools: a file that is no key, a key of another kind, a file that is missing, `none`, and that no output has a part of the key. This is AC-19-s.

### P-16 The descriptions and the client

1. Run `python tools/api.py write` and `python tools/client.py write`.
2. Read the differences. The description of the interface has six new operations with what they take and give, and no other change. The description of the channel has two new events. The client has their methods, and nothing that a screen needs is written by hand. If a tool cannot write one of them, teach the tool, with its tests.
3. Run the stage `apps`. This is AC-19-v.

### P-17 The trial of the notifications

1. One more trial in `tools/live_trial.py`, with its file in `packages/core/tool` (PLAN-19 §7 item 16), through the client of the apps: a driver signs in, brings a made-up push token, goes online, sends one place, and sends nothing more. When his presence has ended, his list has one unread notification, in Arabic and in English. The page of the team shows the push with its text, without his name and without his push token. He marks it as read, and nothing is unread. Then he takes the token back and goes offline.
2. It runs on this computer with a server of its own, and with `--environment` against an environment, with a number that this run made up. It prints no phone number, no code and no token, as the other trials do.
3. Run all trials here: `apps`, `sending` and the new one. Write the time of each into the progress log. This begins AC-19-t.

### P-18 Logs, and what must not have changed

1. A test runs every kind of PLAN-19 §3.1 with a name, a phone number, a push token, a text and a key that it can find again, with a push that is taken, one that is refused, one that is not answered, an SMS, and a change on the page. Then it reads the log of the server, the bodies of the events and of the stored messages, and the audit entries. None of them is there, except the text of an alert in its message and the texts of staff in their entry. Of the new columns one holds a push token, in the module `Identity`, and only the two texts of a notification can hold a name. This is AC-19-u.
2. Look at `git diff --stat` against `main`: no screen of an app, neither the list of the permissions nor the roles, no step of a trip, no table of the module `Trips`, and no change of a result of an offer. Run `python tools/db.py check`: the new migrations add. With P-3 and P-21 this is AC-19-w.

### P-19 The tools and the rehearsals

1. Run the stage `deploy`.
2. In a new copy of the repository, in the folder of this plan outside the repository, at the commit of this branch: `python tools/deploy.py rehearse`. Both rehearsals pass from nothing, the trial of P-17 passes in each, and `push-key` with a made-up key works in one of them, with a played service in the place of the two names outside. The played neighbour is as before and was never interrupted. Write the time of each into the progress log.
3. Remove the copy. This ends AC-19-t.

### P-20 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 the new trial and the new command. In section 3 the new files. In section 7: a new kind of a notification from its row to its test, a text with its values, a list with a cursor, a push and what may stand in it, the push token, and what an app reads and when. The part about an SMS as it is now. In section 8 the messages of the new checks. In section 11 the way out of an environment, the key with `push-key`, and what the page of the team shows.
2. **`docs/spec/`:** `07-notifications.md` with its rules and rows as they are built, and with the codes among what no list keeps. The words of PLAN-19 §3.19 in `01-glossary.md`. In `02-conventions.md`: section 1 with the paths and the group `/devices`, section 2 with what the two messages hold, section 9 with the form of a list, section 13 with the texts and the push token, and section 18 with the way out. In `06-settings.md` the limits. In `08-screens.md` which half of S-A-24 exists. In `10-compliance.md`, at R-01 and R-12, what this plan built, without a change of a status. In F-12, C-16, C-02, F-05, F-06, F-08, F-09 and F-16: the rules as they are built, the criteria that this plan closes or serves, and what the later plans of each complete. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-19 §7, with the limits that moved (PLAN-19 §7 item 17), and these points of PLAN-19 §3: the module that hears and is never called, the trip that never waits, the text that is kept in both languages, the parts that are left out, the reason in the words of its reader, what counts as received, the push without a name, the push token that goes with the session, an own client in place of a package, the way out through the proxy, the server that starts without a push service, the alerts that nobody keeps, and the new condition for a release of the neighbour.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - who makes the project at Google, and whether the company gets its own before production: `Team`, before PLAN-26. The default: one project of the team for both apps in the test environment, and one of the company before production;
   - what people get whose phone has no services of Google: `Team`, before PLAN-44. The default: no push. The list, the channel and an SMS for the kinds of the setting reach them;
   - whether the name of the driver may stand in a push: `Team`, before PLAN-26. The default: no;
   - whether the push for an offer goes at once: `Team`, before PLAN-28. The default: after the delay, as every other one;
   - whether a notification that one phone received still goes as a push to the other phones of the person: `Team`, before PLAN-26. The default: no;
   - which kinds beside the codes go by SMS: `Team`, before PLAN-37. The default: none;
   - whether an alert is kept until a staff member has seen it: `Team`, before PLAN-31. The default: no, until release 3;
   - whether a push through a service outside Syria needs the consent of the person: `Authority`, before PLAN-39. The default: the push holds nothing of a person, the privacy policy names the service, and `cfg.feature.push` can switch it off.

   Leave `Q-20`, `Q-22` and `Q-72` open with their defaults, and write at `Q-20` and `Q-72` what PLAN-19 built on them. `Q-125` stays open too: write there the condition of PLAN-19 §3.17. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-19-x.

### P-21 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes, with its stage `deploy`. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-19-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, and what a host needs for `push-key`.
5. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green.
6. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-22 Final report and merge

1. Write `reports/plan19-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test, and that no push reached a phone;
   - what exists: the kinds, the texts, the lists, the push token, the round, the push services, the third step, the alerts, the page, the way out, the trial, and the tests by kind;
   - the table AC-19-a … AC-19-z with Pass or Fail, and its evidence;
   - the criteria of F-12.1 and C-16, and those of C-02, F-05, F-06, F-08, F-09 and F-16 that this plan touches, one line each: built here, or the plan that completes it;
   - the links to the request and to the runs, the state and the time of each job;
   - your choices of PLAN-19 §7, each in one line, with their numbers in the register;
   - where you left PLAN-19 §3, and why;
   - the first try: what each try showed, which fact of PLAN-19 §2 was wrong, and on which day the documentation of FCM was read;
   - the times: from a step of a trip to its message, the list with a million rows, and what a handler adds to an event of a trip;
   - the two older tests: what was changed in each, and their 20 runs;
   - **the host of the owner:** that nothing went there before this file, what P-23 runs there after the merge in its order, that its result is in the answer to the owner, and how the key of a project comes there one day: the owner makes the project and hands over the path of its file, and an agent runs `push-key`;
   - the ports: the number before the plan and at its end;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now, how it is removed, and what became of the four folders of PLAN-18;
   - what a later plan must know: for PLAN-20, how the trip code goes out through the SMS and the channel without a row, and how a kind is added; for PLAN-22, what the modules `Messaging` and `Identity` hold of an account; for PLAN-26, the six operations, when an app reads its list, what a push holds beside its text, the channel `messages`, that the app brings its installation identifier to the service `Fcm` and switches this way of registration on, and what the owner has to make at Google first; for PLAN-28, that reading a card counts as received, the push of an offer with the channel `offers`, and which words belong to the app; for PLAN-31 and PLAN-32, `TripNeedsAttention` with its fields; for PLAN-33, PLAN-35, PLAN-38 and PLAN-39, the way of a new kind; for PLAN-36 and PLAN-42, the five states of a push and where they stand; for PLAN-37, the third step, the way out through the proxy, and the other half of the page; for PLAN-44, the note that counts N-10;
   - readiness for PLAN-20 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the boxes and the folder of this plan outside the repository.
3. Commit and push. Wait until the checks of this last commit are green.
4. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-19-y.

### P-23 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار». Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of PLAN-19 §3.17 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. Otherwise this part ends, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, no key of a push service is there, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, the log names the test provider of the push, and no line holds a place, a text of a notification or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending`, and the trial of P-17 beside them. The last one is the proof of this plan there: a driver who fell silent finds his notification, and the page of the team shows the push. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password.
8. How long was the server away? The release before took 209 seconds, and the server was away for 162 of them, where the guide says about ten. When it is above a minute again, find out from the output and from `record test` which of the seven steps took it. Write it down, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, and the differences of the neighbour in numbers. No address, no name and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-19-z.

## 6. Done means

- AC-19-a … AC-19-z of PLAN-19 §5 all pass, each with its evidence in the final report. AC-19-t and AC-19-w may fail only as section 4 says, and AC-19-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer, with its stage `deploy`, the trials and both rehearsals pass, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, no key of a service account stands in the repository, and no command went to a host before P-23.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No event of a trip waits for a notification, and no acceptance waits for a note.
- No text of a notification, no push token, no name and no phone number stands in a log, in an event, in a message of the channel or in an audit entry, beside the two things that rule 7 allows. No push holds a name, a phone number, a place or a code.
- No screen of an app changed, no permission and no role, and no step of a trip. The description of the interface has six new operations, and the one of the channel two new events.
- Nobody asked a service of Google, and no file says that a push reached a phone.
- No trip code, no kind of a later plan, no page with alerts and no real SMS was built, and no line of a test is compiled into the server.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <قائمة إشعارات لكل زبون وسائق، وإشعار الهاتف، والرسالة النصية عند الحاجة، وتنبيه المشرفين، وصفحة النصوص، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها، وزمن كل بروفة>
- ما لا يعمل بعد خارج الاختبارات: <لم يصل أي إشعار إلى هاتف حقيقي قبل مشروع Firebase و PLAN-26، ولا شاشات قبل PLAN-26 و PLAN-28، ولا رمز رحلة قبل PLAN-20، ولا مزوّد رسائل فعلي قبل PLAN-37>
- الأزمنة: <من خطوة الرحلة إلى وصول الإشعار إلى التطبيق المفتوح>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-12 و C-16 وغيرها: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-20 و Q-22 و Q-72>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة تجربة الإشعارات عليه، ومدة توقف الخادم وسببها، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <وكيف يُحذف، أو «لا شيء»، وما جرى للمجلدات الأربعة من الخطة 18>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-20 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan19-final-report.md
```
