# PLAN-22 agent prompt — The rider: registration, terms, profile and account deletion

You are the implementation agent for **PLAN-22** of the taxi system. Execute this prompt completely in this session.

This plan lets a new rider read and accept the terms and the privacy policy before the account is active, with marked sample texts where the texts of the company are not there yet. It lets a rider delete the account from the app with a code by SMS, so that the name and the number go and the trips stay. And it builds the first screens of the rider app for release 1: the acceptance of the terms, and the profile with the language, the sign-out and the deletion. It builds no page of the panel. After the merge you bring the test environment of the owner to this state and run the trials there.

## 1. Situation

- `main` equals `origin/main` at `b693283`, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 1 has eight plans: the catalog, the fares with the estimate, the trip with its states, the locations with the presence, the dispatch, the notifications, the trip code with the invoice and the rating, and the actual distance with the archive of the tracks. Gate G0 is open by the decision D-259 of the owner.
- **A rider is registered with a name alone today.** No document and no acceptance exists, an account cannot be deleted, and the rider app has the screens of PLAN-07.
- **The last two requests were merged without a check of GitHub,** by the word of the owner: the runs of PLAN-21 got no machine for an hour, twice, and the small request that repaired its trial followed within minutes. Nobody has seen a stage on Linux since then, and nobody has seen the build of the two apps. P-0 looks whether GitHub runs again, and PLAN-22 §3.17 says what holds when it does not.
- A test environment stands on a host of the owner, beside another system of his, the neighbour. Its pipeline is not connected, so a merge releases nothing there. Since 2026-12-30 it runs `1eb3a2394da2`, the merge of PLAN-21: the commit after it changed a trial and no line of the server. Before that release the whole host had started again by itself, and the owner accepted that one change. **You bring it to the merge of this plan in P-20, the last step, when the message that started you names the test environment.** Until then no command goes to a host. The owner runs none of these commands himself.
- This plan uses no phone, no emulator and no browser of a person, and it checks no condition of the gate. The file `deploy/test.local.json`, which git ignores, describes the host of the owner. The tool reads it, and you do not.
- One question of the authority comes before this plan and is open: `Q-69`, whether a deleted account may become anonymous while its trips and financial records stay. `Q-44` of the company, with the texts of the documents, is open too. This plan builds on their defaults. Do not wait for an answer.
- Later plans stand on this one: the home of the rider (PLAN-23), the notification screen (PLAN-26), the riders in the panel (PLAN-34), the reports (PLAN-36), the real SMS provider (PLAN-37), the versions of the documents with the acceptance of a driver (PLAN-39), the retention (PLAN-40), the hardening (PLAN-41), production (PLAN-42) and the licensing file (PLAN-45). You build none of them.
- This plan adds seven operations for the apps. It gives the module `Identity` four tables, the account of a rider the moment of its deletion, and a code its purpose. It gives the module `Messaging` one SMS kind and one handler, and the rider app the acceptance of the terms, the profile and the deletion.
- On the owner's computer, a Windows 11 computer with Docker, Windows has 16,384 ports for connections that leave the computer. At the end of PLAN-21 one run of the stage `server`, with its two cultures, left 15,468 of them free.
- Images, pictures, networks and a box of earlier plans may stand on that computer, and another project of the owner runs containers there. Leave all of it, except what P-0 names.
- The stage `server` took 961 seconds on that computer at the end of PLAN-21, and the pipeline stops a job `server` after 20 minutes. Nobody has seen its jobs on GitHub since PLAN-20, where the longest took 14:13 and a run on a request used about 37 minutes of the owner's account. Do not raise that limit. Say the real number of minutes at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-22-rider-registration-account.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`: sections 3, 4 and 5, with the rules of the apps. In section 6 the first sign-in of an app, the test apps, the signing key and the keys of the panel. In section 7 a table and its migration, a table that the database keeps from a change, an event and its handler, an error code, a setting, a path for riders or for drivers, a request that is sent twice, the code of a trip, the first name of a person from another module, work that runs by itself, a kind of notification, the text of a notification, an SMS, an endpoint, a screen of an app, a text of an app, a call of the server, a setting that an app reads, a public path, a limit of the proxy, and a setting or a secret of an environment. Sections 8 and 9. Section 11, whole.
3. `reports/plan21-final-report.md`, `reports/plan07-final-report.md` and `reports/plan05-final-report.md`, whole. In `reports/plan06-final-report.md`, `reports/plan19-final-report.md` and `reports/plan20-final-report.md` what each says of the keys, of the notification list and of what a trip keeps of a person. For P-20: in `docs/plans/PLAN-13A-shared-host.md` what is ours on a shared host, the guard and the fence, in `reports/gate-g0.md` section 8, and `build/deploy/test-releases.md`, which git ignores.
4. `docs/reference/BUILD-PLAN.md`: «نموذج البيانات», «تطبيقا Flutter», and «الأمان والامتثال لشروط الترخيص». In `docs/plans/ROADMAP.md`: the rows that PLAN-22 §2 names. `docs/plans/PLAN-07-flutter-base.md`: its section 3, whole.
5. `docs/spec/features/F-01-phone-sign-in.md`, `docs/spec/features/F-12-notifications-account-deletion.md`, `docs/spec/capabilities/C-06-consent.md` and `docs/spec/capabilities/C-10-retention-privacy.md`, whole. In C-01, C-07, C-11, C-12 and C-16, and in F-16, every line about a language on a screen, a document, a code, a limit, a blocked rider or an SMS.
6. `docs/spec/01-glossary.md`. `02-conventions.md`: sections 1 to 6, 15 and 18. `04-roles-permissions.md`: RL-1 to RL-8, and the permissions of the module `Identity`. `06-settings.md` with its rules and its limits. `07-notifications.md` with its rules. `08-screens.md`: the screens of the rider, and S-D-02 and S-P-04. In `10-compliance.md` R-04, R-08, R-09 and R-10.
7. In `docs/spec/11-open-questions.md`: `Q-38`, `Q-44` and `Q-69`.
8. In `docs/DECISIONS.md`: D-074, D-075 to D-090, D-114 to D-132, D-259, D-441 to D-483, D-501, and D-511 to D-535.
9. The code. `src/Taxi.Modules.Identity`, whole. In `src/Taxi.Modules.Messaging`: the notification list with its store, the kinds, the texts, the SMS with its played provider, and the handlers of events. In `src/Taxi.Modules.Trips`: what answers `IOpenTrips`, and how the code of a trip is protected. `src/Taxi.Shared` and `src/Taxi.Persistence`, whole. In `src/Taxi.Host`: the commands, the errors, the start of the server, and the check of a caller.
10. `apps/rider`, `packages/core` and `packages/ui`, whole, with their tests. In `apps/driver` what it shares with them.
11. The tests in `tests/Taxi.IntegrationTests/Identity`, `Messaging`, `Trips`, `Database`, `OpenApi`, `Logs` and `Support`, with the servers that they start, `tests/Taxi.UnitTests` and `tests/Taxi.ArchitectureTests`.
12. `tools/live_trial.py` and `packages/core/tool`. `tools/browser_trial.py`, `tools/deploy_rehearsal.py` and `deploy/tests/stage.py` where they register a rider. `deploy/proxy/Caddyfile` at its limits, and `deploy/tests/test_proxy.py`. `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/texts.py`, `tools/app_rules.py`, `tools/pictures.py` and `tools/ci.py`. `.github/workflows/ci.yml`. For P-20: `deploy/host/release.py`, `deploy/host/guard.py` and `deploy/host/facts.py`. Never `deploy/test.local.json`.

**Precedence:** this prompt and PLAN-22, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of every plan, this one included, the reports of earlier plans, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-22 §6 lists what waits for later plans. You work in the module `Identity`, in the rider app, and in `packages/core` and `packages/ui`. In the module `Messaging`, in `Taxi.Shared`, in the proxy and in the tools you add what PLAN-22 §3 and PLAN-22 §4 name, and nothing else. Of the driver app only what it shares with the rider app changes, and it shows nothing new. No page of the panel, no permission, no role, no state of a trip and no way between two states is new.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices of the project** in any file: nothing about what the work takes, and nothing about what somebody pays for it. The fare of a trip and its parts are data of the system and are not meant.
4. **Status.** Your decisions are `Proposed (PLAN-22)`. You never mark an item approved, you never sign for anyone, you never close a question, and you never declare a gate.
5. **Truth about what is proven.** No person registered, and no person deleted an account: every account of a test and of a trial is invented. No phone showed a screen of this plan. A widget test and its picture are the proof, and nobody has seen the build of the apps for Android unless the stage `apk` ran. The sample texts are no texts of the company, and the acceptance of one is no consent of a person to its terms. The authority has not answered `Q-69`, and no file says that a deletion as this plan builds it meets its rules. What the trial shows holds for one account at one server, and what P-20 shows for one release. Gate G0 is open, and nothing of this plan changes a word of its record. The defaults of open questions are no answers of their owners, and no file says that they are.
6. **Names.** The names of PLAN-22 §3.20 are fixed, and so are the names of the glossary and of the specification. Do not coin a second name for a thing that has one.
7. **A number, a name and a code are a person's.** No number that is not masked, no name, no code, no number fingerprint and no key stands in a log, in the text of an error, in an event, in a message of the channel, in an audit entry or in a kept answer. A number stands in its account and in the rows of its codes, a name in its account, and neither anywhere else. The text of an SMS with a code is stored nowhere. A type with a number, a name or a fingerprint is a class and no record. In an app none of them is stored, and none reaches its log. The data of a test are invented, and no number and no name of a real person goes into a test, a trial or an environment.
8. **No sign-in waits for something new.** No sign-in and no registration fails because the number key cannot be read, because a fingerprint is missing, or because the module `Messaging` is behind. A handler that meets a deleted account must not fail, because it would hold back every later event of its key. The module `Messaging` knows the new SMS kind, and the setting names it, before the first request sends one.
9. **One module, one transaction.** No transaction spans two modules, and none stays open while another module or a service is asked. What two servers may do at one moment is decided by the database, and a test lets them meet.
10. **Seams stand on the safe side.** What a later plan builds, you do not build in a small form: no page for a document, no way to publish one, no gate for an account that is active, no acceptance of a driver, no public page, no act of staff on a rider, and no job of the retention. A sample is never in force in `Production`. Nothing replaces the number key by itself. A deletion has no way back and no time of waiting. A part that a test plays lives in the tests alone: no line of a test is compiled into the server or into an app.
11. **Real tests, with a clock.** No test without an assertion. A test that depends on time moves a clock of its own, and never waits for real minutes. A server of the tests starts no round by itself, and a test runs it. A widget test asks the played server and no real one. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository. A test of an earlier plan changes only where this plan changes its rule by a decision, and the progress log names each such test.
12. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text for a person is in Arabic and in English, and a number has the same digits in both. Every screen is tried in both languages, from right to left and from left to right.
13. **Borders.** ARCH-1 to ARCH-14 and APP-1 to APP-5 do not change. The Domain of a module knows no database and no web. A module knows another one only through `Taxi.Shared`. Only the module `Identity` reads and writes the accounts, the codes, the sessions, the documents, the acceptances and the number fingerprints. A screen of one app stands in that app, a screen of both in `packages/ui`, and a screen asks the server through `packages/core` alone.
14. **Tools of others.** This plan needs no new package, no new library and no new image, at the server and in the apps. The number key is protected by what the framework gives the panel already. Do not trust a fact of PLAN-22 §2 before P-2 confirmed it.
15. **Secrets.** Never write a token, a password, a key or the fingerprint of a key into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store, a signing file or a key, not even a made-up one, and nothing that looks like one: the job `secrets` reads the whole history. The only credentials in the repository stay those of local development. A test, a trial and a box make their own keys and passwords when they run. If a secret was pushed, stop and tell the owner.
16. **The host comes last, and no device at all.** Until P-20 no command goes to a host, nothing is released, and no command of `tools/deploy.py` gets the name `test`. In P-20 only `python tools/deploy.py`, and the trials that go through it, reach the host: no command of your own runs there, and you use no right of an administrator. You use the SSH access of the owner as it is: you ask for no password, type none, and open no private key. The neighbour is not ours: you stop, start, restart, change, enter and remove nothing of it, you read none of its logs, files and settings, and you ask none of its ports. You use no phone and no emulator, and you accept the terms of nobody in the owner's name. No address, no name and no account of a real host, and no name of the neighbour, stands in a tracked file, in the progress log or in a report.
17. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image, no part of an SDK and no runtime for scripts. Change no setting of Windows, also not the range of its ports. With this prompt he allows you to pull the images that the repository pins, to start the containers of development, one more database for P-2, the containers of the stage, the map services for the trial `trip` and the box of a rehearsal, and to remove what P-0 names. A port that you open listens on the loopback of the computer alone. Put every copy and every scratch file of this plan into one folder outside the repository, `C:\taxi-plan22`, and remove it at the end. At the end nothing that you started still runs, and the report says what the plan left on the disk.
18. **Files and platforms.** The owner works on Windows and on Linux, and the pipeline runs on Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later. Create and change files with your file tools. No sign that turns the direction of a text stands in a file without need.
19. **Network.** The package registries of .NET and of Dart, what Gradle downloads for a build, the registry of the images that the repository pins, the archive of the scanner that `ci.yml` names, and GitHub. In P-20 the host of the owner, as rule 16 says. Nothing else.
20. **Git.** Work on the branch `plan-22-rider-registration-account`, created from the newest `origin/main`. Commit after every step with the message `plan-22: P-n <what>`. Nothing reaches `main` except through a request with green checks, or as PLAN-22 §3.17 says when GitHub gives no machine. Never force-push, and never rewrite history that was pushed.
21. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the checks of the request and the trial. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there, and remove no test.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-22 §3 and §7, and record the decision. Do not ask him for a phone, for the text of a document or for an answer to an open question.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or a pinned image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work, or the work of another run in this folder: the session of PLAN-21 may still be open;
- a secret was pushed.

Each of these ends one part and never the run:

- The map services do not start on this computer, for a cause that this plan did not make. The trial `trip` falls away in P-15, the other trials run, and you say so in the first line of your final reply.
- P-18 counts fewer free ports than AC-22-w asks, and you find no way to more without a weaker test. Weaken none. Write what each way brought, go on with the plan, and say it in the first line of your final reply. The criterion then fails, and the owner decides.
- P-18 gets no machine from GitHub, and the message that started you does not accept a merge without its checks (PLAN-22 §3.17). The request stays open. P-19 writes the report into the branch and merges nothing, and P-20 falls away. The first line of your final reply asks the owner for his word. AC-22-y and AC-22-z are "not yet" then.
- P-20 meets a stop of PLAN-22 §3.18, or the message that started you did not name the test environment. The merge stays. The first line of your final reply says what happened and what the owner has to decide. AC-22-z is "not yet" then.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, resume | `reports/plan22-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try | what the database, the keys, the code and the apps really do, in the progress log |
| P-3 | The ground: the SMS kind, the words, the tables, the event | what every later step takes |
| P-4 | The documents and the sample texts | the version in force, and its path |
| P-5 | The acceptance and the registration | an account that is active with a name and both acceptances |
| P-6 | The number key and the number fingerprint | the block and the limit that outlive an account |
| P-7 | The deletion code | a code with a purpose, and its two paths |
| P-8 | The deletion | both ways, what goes and what stays |
| P-9 | The other modules | nobody behind a deleted account, and the list that goes |
| P-10 | At one moment, restarts and two servers | nothing twice, nothing half |
| P-11 | The descriptions, the client and the core | seven operations, `Account` and the session |
| P-12 | The app: the registration with the terms | S-R-03 and S-R-04 |
| P-13 | The app: the profile, the deletion and the blocked account | S-R-16, and the navigation |
| P-14 | The app: leaks, pictures and rules | the played screens, the pictures, the stages of the apps |
| P-15 | The trial, and the tools that register a rider | a registration, a deletion and the same number again, at a running server |
| P-16 | Logs, the version of before, and what must not have changed | the test of AC-22-v, the version of before, the comparisons |
| P-17 | Guide, specification, decisions, questions | the documents of PLAN-22 §4 |
| P-18 | Pipeline, request and checks | every job green, or what PLAN-22 §3.17 says |
| P-19 | Final report and merge | `reports/plan22-final-report.md`, the merge |
| P-20 | The test environment of the owner | the merge runs there with its trials, or "not yet" |

### P-0 Preflight, resume

1. If `reports/plan22-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-22` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-22`. Push the branch if it is not pushed, and open a request unless one is open. Wait for its checks as P-18 says, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-22 leaves to you or to a default, his text wins: write the difference into the progress log. This holds above all for an answer to `Q-69` or `Q-44`.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `b693283` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`.
   - It ran: every job that ran must be green, with `apk`. The job `release` does not run without its variable, and the job `map` runs by hand alone. This is the first run on Linux since PLAN-21. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
   - It still waits for a machine, or GitHub shows no run for this commit: wait at most 20 minutes. Then write down that GitHub gave it no machine, and go on. Start no run yourself.
6. Check that Docker runs, and that `flutter --version` shows the pinned version.
7. Run `python tools/ci.py all`. It must pass before you change anything. When one test alone fails and passes at a second run of its stage, write its name into the progress log and repair it in P-3, in a commit of its own, without expecting less than before.
8. Look whether this computer can run `python tools/ci.py apk`: section 1 of the guide says what that stage needs. Only look. Install nothing, and write down what you found.
9. Read the last entries of `build/deploy/test-releases.md`: which version runs in the test environment, and what the last step left there. Write both into the progress log, without an address and without a name. No command goes to the host.
10. PLAN-21 left two things on this computer: the image `zricethezav/gitleaks`, which its scan pulled by mistake, and perhaps the folder `C:\taxi-plan21`. With this prompt the owner allows you to remove both: the image when no container uses it, and the folder when it holds nothing but scratch files of that plan. Try each once, without force. When you may not, leave it, and say so in one line of your final reply, without a command for the owner. Touch no other image and no other folder.
11. Create `reports/plan22-progress.md` with the start time, what you found for AC-22-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-22-rider-registration-account`.
2. Commit `docs/plans/PLAN-22-rider-registration-account.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-22 plan and prompt`. Record its hash for AC-22-a.

### P-2 First try

Before anything is built on them, try these in the scratch folder outside the repository (AC-22-b). Every container, file and database of this step ends with the step.

1. **The ports and the times.** Read in the guide how the ports of the tests are counted. Run the stage `server`, and count the free ports and the seconds at its end. These are the numbers before the plan.
2. **An account without a number.** In one more database from the image that `compose.dev.yaml` pins, on a free port of the loopback, with the version at `b693283` from a scratch copy: let the column of the number take an empty value, by hand, and empty the number and the name of one rider. What does that version do with the row at a sign-in with the old number, at a request with an old token, in `IAccountContacts`, `IFirstNames` and `IAccountSearch`, and in every statement that reads a rider? Which check of the database says best what PLAN-22 §3.14 says of an account?
3. **The sessions.** Can a session end with its event, and its row go with its device and its push token, in one transaction? What does the outbox need of a row that is gone, and does the connection of the channel close?
4. **The codes.** Where does a purpose stand so that the version of before still signs a rider in? What do the limit and the open code do with rows of two purposes? What does the sending do with a kind that `cfg.messaging.sms_events` does not name, and with a value of that setting that was stored before the kind existed? How long are the two texts of PLAN-22 §3.7 as one SMS, with a code and the minutes in them?
5. **The number key.** With the protection that the code of a trip uses: protect 32 random bytes, and read them after a restart, after a change of the signing key, and after each of the three steps of a change of the panel key. What comes back with another panel key? What do two servers do that start at one moment on an empty table? How long does the HMAC of a number take?
6. **The samples.** Two servers that start at one moment on an empty table. How do the tests start a server in `Staging` and in `Production`, and what else stops a start in `Production`?
7. **The registration.** In a scratch copy, let the registration need the two acceptances, and run the tests of the server once under one culture: which tests fail, and of which kinds? Decide where their helper accepts (PLAN-22 §7 item 17), so that each test still proves what it proved.
8. **Every place that holds something of a rider.** Search the models, the migrations and the code: every column with the identifier of a rider or of an account, every text and every body that can hold a number, a name or a first name, and every key of the fast store. For each one write down what it holds, for how long, and what a deletion has to do with it (PLAN-22 §7 item 11). After which time do the estimates, the kept answers and the messages that wait for a connection go by themselves?
9. **The search of AC-22-h.** A scratch function that searches every column of every table of every schema as a text, and every key and value of the fast store, for a number in each way of writing it and for a name. Plant both in an account, take it through a trip with its notifications and its codes, and look where they stand today. How long does the search take?
10. **The list of the module `Messaging`.** Remove the rows of an account while one of its notifications is on its way to a phone: what does the round do with a row that is gone?
11. **An event that the version of before does not know.** With the version at `b693283` and an event `identity.rider.deleted.v1` in the outbox: what does that version do with it, and does anything wait behind it?
12. **The descriptions and the client.** In a scratch copy: seven operations as PLAN-22 §3.11 names them, one with a type in its path and two that answer 204. Run `python tools/api.py write` and `python tools/client.py write`, and read what changes.
13. **The places of the app.** In a scratch copy: a session that is registering at the second step of the registration and at the deletion, a blocked account at the deletion, and a session that ends because its account was deleted. What do `Places` and the tests of the navigation need for them?
14. **A long text on a screen.** A text of 30,000 characters in Arabic and in English, at 130 percent on 360 by 640, in a widget test: how is it shown so that the screen builds quickly and scrolls, and how does a test know that the text is on the screen?
15. **The proxy.** Does the zone `codes` take a second path, and what do `deploy/tests/test_proxy.py` and section 18 of the conventions need for it?
16. **The trial.** Can the trial `apps` read a deletion code where it reads the code of a sign-in, on the computer and with `--environment`?
17. Write all of it into the progress log: what each try showed, and which fact of PLAN-22 §2 was wrong. Remove the containers, the database and the scratch files.

### P-3 The ground: the SMS kind, the words, the tables, the event

1. First, in a commit of its own, a test that P-0 found to fail by chance, when there was one.
2. **Then the module `Messaging`, before anything sends a deletion code:** the kind `ntf.account_deletion_code` with its row and both texts (PLAN-22 §7 item 5), as the guide says for an SMS. `cfg.messaging.sms_events` names it by its default and by its limit, and also where a value was stored before.
3. The words of `identity.open_trip_exists` in both languages, as the guide says for an error code.
4. The tables and the columns (PLAN-22 §7 item 1), with the guards of PLAN-22 §3.14, as the guide says for a table that the database keeps from a change. **Every new column of an old table has a default in the database or may be empty, and no old column gets a word that the version of before does not know.**
5. The event `RiderDeleted` in `Taxi.Shared`. Nothing tells it yet.
6. Run `python tools/db.py script` and read what it writes: these migrations add, and they let the number of a rider be empty.
7. Tests: a database with riders, codes and sessions of before, and each of them after the migrations. The forbidden SQL of PLAN-22 §3.14, as the application is and after a `GRANT`. The new kind with its texts in both languages and their length, and the setting at its limit. This begins AC-22-f and AC-22-p.

### P-4 The documents and the sample texts

1. The version of a document in the `Domain`, and the version in force as a function of a moment, without a database.
2. The samples (PLAN-22 §7 item 3): what a server writes at its start, in which environment, and once.
3. `GET /public/documents/{type}` (PLAN-22 §7 item 2), as the guide says for an endpoint.
4. Tests, with a moved clock: a version 2 whose moment has not come, and the same one after it has. Both languages by the language of the request, and Arabic without one. A type that nobody knows, and no version at all. A server in each of the three environments, two servers at one start, and a second start. A sample in a database of `Production`. This is AC-22-c.

### P-5 The acceptance and the registration

1. The acceptance with its two paths (PLAN-22 §7 item 2), open to a rider who is registering.
2. The step that makes an account active (PLAN-22 §7 item 4), from the name and from the last acceptance alike.
3. The helper of the tests accepts as P-2 decided. The progress log names each test of an earlier plan that changed.
4. Tests: both orders. One acceptance alone, and the name alone. The same acceptance twice, and a hundred times at one moment. Another number than the version in force, a type that nobody knows, and a driver who asks. A version that comes into force between the reading and the acceptance. No version in force. Each path of the interface for a rider who is registering: open, or `identity.consent_required`. The event, once. An account that was active before. This is AC-22-d and AC-22-e.

### P-6 The number key and the number fingerprint

1. The number key (PLAN-22 §7 item 8): made once, protected, read, and kept in the memory of a server.
2. The fingerprint and its table (PLAN-22 §7 item 7), with the block, the moments of the limit, and the removal after a day. Nothing writes a row yet but a test.
3. The sign-in asks for a block when no rider has the number, and the request for a code counts the kept moments, as PLAN-22 §3.9 says. Neither fails when the key cannot be read.
4. Tests: one number twice, two numbers, and each form in which a person types one number. A restart, a new signing key, and the three steps of a new panel key. A second server with another panel key: a sign-in, a registration and a request for a code pass, the log has its error without a number, and the key in the table is as it was. Two servers at one start. A kept block and a kept moment at their edges, with a moved clock. This is AC-22-m, and it begins AC-22-k and AC-22-l.

### P-7 The deletion code

1. The purpose of a code, and the two paths that send a deletion code: with a session to the number of the account, and without one to a number that a person types.
2. The proxy counts the path without a session in its zone `codes`, as the guide says for a limit of the proxy.
3. Tests, with a moved clock and the played provider: the text in both languages. The limit with codes of both purposes, and its pause. A new code of either purpose ends the open one. A deletion code at the sign-in, and a sign-in code at the deletion. A number without a rider: the same answer, the row, and no message. A number that may not sign in. A driver who asks. This goes on with AC-22-f, AC-22-k and AC-22-l.

### P-8 The deletion

1. The step of PLAN-22 §3.6 (PLAN-22 §7 item 6), for both ways through one piece of code: the question for an open trip before the transaction, then the lock, the code, the fingerprint, the rows that go, the sessions that end, the account without its name and its number, and the event.
2. Tests: with a session and without one. The right code, a wrong one five times, an ended one, and a code of the other purpose. A trip in each open state, and the same account after the trip has ended. A rider who is registering, with a name and without one. A blocked rider, and the sign-in with his number afterwards. The same number again: a new account with nothing of before. Three messages in the window, and a request right after the deletion. Three completed trips with their events, ratings, invoices and payments, row for row before and after. This is AC-22-g, AC-22-i and AC-22-j, and it ends AC-22-f, AC-22-k and AC-22-l.

### P-9 The other modules

1. What `IAccountContacts`, `IFirstNames` and `IAccountSearch` say of a deleted account (PLAN-22 §7 item 9).
2. The handler of the module `Messaging` that removes the list (PLAN-22 §7 item 10), as the guide says for an event and its handler. It never fails for an account that it does not know.
3. What P-2 found elsewhere, each place as it was decided.
4. Tests: a notification for a deleted account, and the later events of its trip. The list before and after, and the same event twice. The search of P-2 as a test, for an account with a planted number and name that made a trip, got notifications and asked for codes. This is AC-22-h and AC-22-n.

### P-10 At one moment, restarts and two servers

1. Races in which both sides meet each time, a hundred of each pair that AC-22-o names. Each side gets the answer that fits the order in which the two came, and the rows say the same as the answers.
2. A server that stops between the transaction of the deletion and the handler of the module `Messaging`, and one that stops inside the handler. This is AC-22-o.

### P-11 The descriptions, the client and the core

1. Run `python tools/api.py write` and `python tools/client.py write`. Read the differences: seven operations, and no operation of before with another form. If a tool cannot write one of them, teach the tool, with its tests.
2. `Account` and the session in `packages/core` (PLAN-22 §7 item 15), with the codes of the errors that an app decides by, and the played server with every answer of PLAN-22 §3.11.
3. Tests in `packages/core`: each new method against the played server, the end of a session for a deleted account, and what the secure store holds afterwards.
4. Run the stage `apps`. This is AC-22-q.

### P-12 The app: the registration with the terms

1. The places, and how a registration finds the step that is missing (PLAN-22 §7 item 12).
2. S-R-04 as PLAN-22 §3.12 says (PLAN-22 §7 item 13), with S-R-03 as the step before it. Their texts (PLAN-22 §7 item 14), as the guide says for a text of an app.
3. Widget tests with the played server, in both languages: the whole way from the name to the home. A start with a name and no acceptance, and with one acceptance. The button before the text is there and after it. The switch of the language on the screen, with the text in the other language. `common.version_conflict`, after which the document is read again. No version in force. Loading, an error and no connection. The sign-out, and the way to the deletion. This is AC-22-r.

### P-13 The app: the profile, the deletion and the blocked account

1. S-R-16 with its entrance in the temporary home: the name with its change, the language, and the sign-out.
2. The deletion, with a session and from the blocked screen with the number, as PLAN-22 §3.12 says. The sign-in says once that the account was deleted.
3. Widget tests with the played server, in both languages: a name that is too short and one that is right. The words before the code. The right code, a wrong one with the attempts that are left, an ended one with a new code and its pause, the limit, and an open trip. The end at the sign-in, with its notice once. The blocked screen of the rider app with its way to the deletion, and the one of the driver app without it. A case of `navigation_test.dart` for each state of PLAN-22 §3.13. This is AC-22-s and AC-22-t.

### P-14 The app: leaks, pictures and rules

1. Every new screen and state is in `playedScreens`.
2. The tests of the leaks: nothing new in the secure store and in any other store of the phone, and no number, no name, no code and no text of a document in the log of an app.
3. Run `python tools/texts.py check`, `python tools/app_rules.py` and `python tools/pictures.py`. Look at each new picture in both languages, and repair what a person would not accept: a text that is cut, a button below the edge, a word in the wrong direction.
4. Run the stage `apps`. When P-0 found that this computer can run it, run `python tools/ci.py apk` too. Otherwise write down that nobody has seen the build of the apps. This is AC-22-u.

### P-15 The trial, and the tools that register a rider

1. The trial `apps` in `tools/live_trial.py` and its file in `packages/core/tool` (PLAN-22 §7 item 16), as PLAN-22 §3.16 says. It prints no code, no number and no token.
2. `tools/browser_trial.py`, `tools/deploy_rehearsal.py` and `deploy/tests/stage.py` register their rider with the two acceptances.
3. Run `python tools/live_trial.py apps` twice, then `sending` and `notifications`. Then run `python tools/maps.py start`, the trial `trip`, and `python tools/maps.py stop`, unless the services ran before you came. Write the time of each into the progress log.
4. Run the tests of the tools and the stage `deploy`.
5. Run `python tools/deploy.py rehearse` once, in a new copy of the repository in the folder of this plan, and write its times down: this release has migrations, a server that writes rows at its start, and a proxy with one more path in a zone. This begins AC-22-w.

### P-16 Logs, the version of before, and what must not have changed

1. A test runs a registration with both acceptances, a deletion in both ways, a wrong code, a refusal for an open trip, a blocked number that signs in again, and a server whose number key cannot be read. Then it reads the log of the server at its finest level, the bodies of the events and of the stored messages, the kept answers and the audit entries, as rule 7 says. This is AC-22-v.
2. The version at `b693283` on a database of this branch, as in P-2, with deleted accounts, acceptances, fingerprints and a waiting event of a deletion in it: it signs a rider in, registers one, and takes a trip from its request to its completion. This ends AC-22-p.
3. Look at `git diff --stat` against `main`: no page of the panel, neither the list of the permissions nor the roles, no state of a trip and no way between two states, and nothing that the driver app shows. Run `python tools/db.py check`. With P-15 and P-18 this is AC-22-w.

### P-17 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** in section 2 what the trial `apps` does now. In section 3 the new files. In section 6 the number key beside the keys of the panel: where it stands, what protects it, and what its loss means. In section 7: a document and its acceptance, a code with a purpose, what a module does with what it keeps of a rider when the account is deleted, with the test that finds what was forgotten, and what a screen needs that the state of the account decides. In section 8 the messages of the new checks. In section 9 the merge while GitHub gives no machine, as PLAN-22 §3.17 says. In section 11 what a release of this plan writes at its start, and that an app of before cannot finish a registration.
2. **`docs/spec/`:** F-01 with F-01.2 as it is built. F-12 with the whole of F-12.2 as it is built: the two ways, the four paths, the code, what goes and what stays, the fingerprint, and what waits for PLAN-23, PLAN-26, PLAN-34 and PLAN-36. C-06 as far as it is built, with what PLAN-39 completes. Of C-10 the part C-10.2. In `02-conventions.md`: section 1 with the seven operations, section 5 with what `identity.account_blocked` means for a number whose account is gone, section 15 with what the phone forgets at a deletion, and section 18 with the path in the zone `codes`. In `06-settings.md` the default and the limit of `cfg.messaging.sms_events`. In `07-notifications.md` the row of the deletion code. In `08-screens.md` what S-R-04 and S-R-16 show now, where the file says what is built. The words of PLAN-22 §3.20 in `01-glossary.md`. In `10-compliance.md`, at R-04 and R-09, what this plan built, without a change of a status. In C-11 and C-16 every line that waited for this plan. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** a section for the decisions of this plan: every choice of PLAN-22 §7, with the limits that moved (PLAN-22 §7 item 18), and these points of PLAN-22 §3: the two documents with their version in force, the samples and where they never count, an acceptance that outlives its account, the account that is active with a name and both acceptances in either order, the accounts of before, the two ways of a deletion with their order, the refusal for an open trip after the right code alone, the code with a purpose and a kind of its own, the same answer for a number without a rider, what goes and what stays, the number fingerprint with its key under the keys of the panel, what happens when that key cannot be read, the event of a deleted account, the reason of a session that ends at a deletion, the number of an account that may be empty, the merge while GitHub gives no machine, and the restart of a host.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises. Their owner is `Team` or `Authority`, and never `Company`. At least these:
   - whether the acceptances of a deleted account stay: `Authority`, before PLAN-40. The default: yes, they hold no name and no number;
   - whether the comment of a rating stays in its trip when its rider deletes the account: `Authority`, before PLAN-40. The default: yes, it belongs to the trip;
   - how staff lift the block of a number whose account is gone: `Team`, before PLAN-34. The default: by the number, with `perm.identity.rider.block`;
   - how long a number fingerprint with a block is kept: `Authority`, before PLAN-40. The default: until staff lift the block;
   - whether a registration that nobody finished is removed with its number after a time: `Team`, before PLAN-40. The default: not before PLAN-40 decides it with the old codes;
   - how a new number key begins after the panel key was lost for good: `Team`, before PLAN-41. The default: a command of the server removes the key with every fingerprint;
   - what a restored backup does with an account that was deleted after it: `Team`, before PLAN-42. The default: nothing by itself, and the guide of the restore says so;
   - whether the SMS provider has to know the text of the deletion code beforehand: `Team`, before PLAN-37. The default: it is handed in with the other texts.

   Leave `Q-69` and `Q-44` open with their defaults, and write at both what PLAN-22 built on them. Write at `Q-38` that a deletion removes the codes of its number at once. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24. This is AC-22-x.

### P-18 Pipeline, request and checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the times of the stages into the progress log.
2. Run the stage `server` once more, and count the free ports at its end as in P-2. Write the number before the plan and the number now into the progress log. This ends AC-22-w.
3. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file.
4. **Before the first push** run the scan for secrets over the commits of this branch, as PLAN-22 §3.17 says: the archive that `ci.yml` names, checked by the hash that `ci.yml` has, in a container of an image that the repository pins, from the folder of this plan. Pull no image of the scanner. A finding that is no secret is written in another way, and the commits that nobody has seen yet are made anew. After a push only the word of the owner allows it.
5. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, how to verify it, what no test proves, what a release writes at its start, and that an app of before cannot finish a registration.
6. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and `deploy` are all green. A job that is red is never merged over.
7. When no job of the run has begun after 30 minutes, start the run anew, once, and wait 30 minutes more. When still none has begun, the checks count as not run, and PLAN-22 §3.17 decides. With the word of the owner in the message that started you, and with everything else that it asks, go on to P-19. Without it the request stays open, as section 4 says.
8. If a job took more than 14 minutes, say so in the final report, with what this plan added to it. If one took more than 17, make it faster before you merge, without a weaker test.

### P-19 Final report and merge

1. Write `reports/plan22-final-report.md`, at most 200 lines:
   - a summary of five lines, one of which says what does not work yet outside a test, that no person registered or deleted an account, and that no phone showed a screen;
   - what exists: the documents with their samples, the acceptance, the registration, the deletion code, the deletion in both ways, the number fingerprint with its key, what the other modules see, the screens, the trial, and the tests by kind;
   - the table AC-22-a … AC-22-z with Pass, Fail or "not yet", and its evidence;
   - the criteria of F-01, F-12, C-06 and C-10 that this plan touches, one line each: built here, or the plan that completes it. R-04 and R-09 with what was built, and with the status that they had;
   - the links to the request and to the runs, the state and the time of each job, and **what nobody has seen**: a stage on Linux, the build of the apps, or nothing;
   - your choices of PLAN-22 §7, each in one line, with their numbers in the register;
   - where you left PLAN-22 §3, and why;
   - the first try: what each try showed, and which fact of PLAN-22 §2 was wrong;
   - every place that holds something of a rider, in one table: what goes at once, what goes by itself and after which time, and what stays and why;
   - the screens: each new one with its states, and where its pictures are;
   - **the host of the owner:** that nothing went there before this file, what P-20 runs there after the merge in its order, and that its result is in the answer to the owner;
   - the ports and the time of the stage `server`: before the plan and at its end;
   - the new questions, each with its owner and its plan, and the open ones on whose defaults this plan stands;
   - what is on the owner's computer now, and what became of the image and of the folder of P-0;
   - what a later plan must know: for PLAN-23, that its home takes the entrance of S-R-16, and that the saved addresses go at the event of a deleted account; for PLAN-26, the list after a deletion; for PLAN-32 and PLAN-34, what the questions about an account say of a deleted one, what its row keeps, and the block of a number that has no account; for PLAN-36, the trips of a deleted account in a report; for PLAN-37, the kind and the text of the deletion code; for PLAN-39, the gate for an account that is active, the accounts without an acceptance, how a real version follows a sample, the acceptance of a driver, the state "new version" of S-R-04, and where the view of a document is; for PLAN-40, the codes, the old sessions, a registration that nobody finished, and the fingerprints; for PLAN-41, the number key and its loss; for PLAN-42, the backups, and that no sample counts in production; for PLAN-45, `Q-69` with R-04 and R-09;
   - readiness for PLAN-23 and the plans after it, with the questions that come before each;
   - timing: start, end, and the minutes of the pipeline.
2. Stop and remove what you started on the owner's computer: the containers, the map services unless they ran before, the box of the rehearsal, and the folder of this plan outside the repository. When you may not remove the folder, leave it and say so in one line of your final reply.
3. Commit and push. Wait for the checks of this last commit as P-18 says. When P-18 found that GitHub gives no machine, wait 10 minutes for a first job, and no longer.
4. Merge the request on the host of the repository with a merge commit: with green checks, or as PLAN-22 §3.17 says. Then `git switch main` and `git pull --ff-only`. When section 4 leaves the merge to the owner, merge nothing and go to the final reply.
5. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so. When it gets no machine within 20 minutes, write that down and go on.
6. Check that local `main` equals `origin/main` and that the working tree is clean. This is AC-22-y.

### P-20 The test environment of the owner

Do this step only when the message that started you names the test environment, as `test` or as «خادم الاختبار», and only after the merge. Otherwise write "not yet" and go to the final reply. Every command runs on the clean `main` after the merge, once and in this order. Read what each one says before the next one.

1. `python tools/deploy.py state test`. When a release ended in the middle there, or something of ours does not run, this part ends. Note the version of before.
2. `python tools/deploy.py picture test`.
   - The neighbour is as the last step left it: go on.
   - Something differs: compare the last two pictures in `build/deploy/pictures/test`, and read `python tools/deploy.py record test`. When every condition of PLAN-22 §3.18 for a release of the neighbour's own holds, and the message that started you says that the releases of the other system are accepted, run `python tools/deploy.py picture test --accept`, once. When every condition of PLAN-22 §3.18 for a restart of the whole host holds, and the message that started you says that the restart of the host is accepted, do the same. Otherwise this part ends, and the numbers of the difference go to the owner.
   - The same holds for a difference that the tool finds before a later command. A difference that it finds during one of ours ends this part.
3. `python tools/deploy.py build`.
4. `python tools/deploy.py setup test`, then `python tools/deploy.py bring test`. When the connection ends in the middle of one of them, look at `state test` and run the same one once more: both go on where they ended.
5. `python tools/deploy.py release test`. When it fails, it goes back by itself. Look at `state test`, see which version runs, and end this part. Never start it a second time.
6. `python tools/deploy.py state test`: the version is the merge, every container of ours is healthy, and the neighbour is as before. `python tools/deploy.py log test server 100`: no warning comes again and again, and no line holds a place, a code, a name or a number of a phone.
7. `python tools/live_trial.py --environment test apps sending notifications`, and then `trip`. The trial `apps` is the proof of this plan there: a registration with the sample texts, a deletion, and the same number again. The trials of PLAN-21 left one invented trip in its ride there: leave it. When the public address does not answer from this computer, or the file with the password of the team is missing, leave the trials out and say so. Make no new password. When `trip` fails, run `python tools/deploy.py server test trial-catalog off` once, and say at which step it ended.
8. How long was the server away? The last release took it away for 21.3 seconds, with four migrations. Write down what the command says. When it is above a minute, say which step took it, and change nothing for it in this plan.
9. Write into `build/deploy/test-releases.md`, which git ignores, below what stands there: the day and the time, the version of before and the one of now, each command with its result, how long the server was away, the result of each trial, and the differences of the neighbour in numbers with what was accepted. No address, no name, no number and no secret stands in it.
10. Remove the images of this version from the owner's computer, and check that the working tree is clean. This is AC-22-z.

## 6. Done means

- AC-22-a … AC-22-z of PLAN-22 §5 all pass, each with its evidence in the final report. AC-22-w may fail only as section 4 says, and AC-22-y and AC-22-z may be "not yet" only as section 4 says. Then the first line of the final reply says so.
- `python tools/ci.py all` passes on the owner's computer and the trial passes. Every job is green on the request and on `main`, or PLAN-22 §3.17 was followed and the report says what nobody has seen.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or the neighbour or holds a secret, and no command went to a host before P-20.
- The test environment runs the merge, and the neighbour is as it was, or the first line of the final reply says why not.
- No number, no name, no code, no number fingerprint and no key stands where rule 7 forbids it, and the phone stores nothing new.
- No sign-in and no registration fails for something that this plan added, and no handler of an event fails because of a deleted account.
- After a deletion the number and the name stand nowhere in a readable form, and the trips and the financial records of the account are as they were. The version of before works on the new database.
- No sample is in force in `Production`, and no file calls a sample the text of the company, or its acceptance a consent to it.
- No page of the panel changed, no permission and no role, no state of a trip and no way between two states. The driver app shows nothing new.
- No page for a document, no way to publish one, no gate for an account that is active, no acceptance of a driver, no act of staff and no job of the retention was built, and no line of a test is compiled into the server or into an app.
- Nothing that you started still runs on the owner's computer, nothing was installed there, and no setting of Windows changed.
- The gate is not declared, none of its conditions changed its word, and no question was closed.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينتظرك أنت، مثل كلمتك في دمج لم تفحصه GitHub أو قرار في تغيّر ظهر على الخادم، أو «لا شيء الآن»>

- ما أُنجز: <التسجيل بقبول الشروط وسياسة الخصوصية، والملف واللغة، وحذف الحساب برمز SMS مع بقاء الرحلات، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها أو أن GitHub لم تشغّلها، ونتيجة ci.py all والتجربة على حاسوبك>
- ما لم يره أحد: <مثل أي مرحلة على Linux وبناء التطبيقين لأندرويد، أو «لا شيء»>
- ما لا يعمل بعد خارج الاختبارات: <لا نصوص للشركة ولا نشر نسخة جديدة ولا قبول للسائق قبل PLAN-39، ولا واجهة رئيسية حقيقية قبل PLAN-23، ولا رسائل SMS حقيقية قبل PLAN-37، ولم يسجّل أو يحذف حسابه أي شخص حقيقي>
- الشاشات: <الشاشات الجديدة وحالاتها، ومكان صورها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- معايير F-01 و F-12 و C-06 و C-10: <ما بُني منها هنا، وما ينتظر خطة لاحقة>
- ما بُني على افتراض لم يُجب عنه صاحبه: <Q-69 و Q-44>
- خادم الاختبار: <الإصدار الذي يعمل الآن، ونتيجة التجارب عليه، ومدة توقف الخادم، وهل بقي نظامك الآخر كما كان وما قُبل من تغيّره، أو لماذا لم يُنفَّذ الإصدار>
- منافذ الاختبارات على حاسوبك: <الرقم قبل الخطة وبعدها>
- الأسئلة الجديدة: <أرقامها، وصاحب كل سؤال، والخطة التي يسبقها>
- ما بقي على حاسوبك: <أو «لا شيء»، وما جرى لصورة الفاحص ولمجلدَي الخطتين 21 و 22>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-23 وما بعدها، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan22-final-report.md
```
