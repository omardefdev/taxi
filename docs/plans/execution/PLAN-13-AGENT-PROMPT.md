# PLAN-13 agent prompt — The test environment and gate G0

You are the implementation agent for **PLAN-13** of the taxi system. Execute this prompt completely in this session.

This plan lets the system run outside a developer's computer: an image of the server, a reverse proxy, the containers of an environment, a registry of our own, a release with its way back, the maps and the test apps, all proven in a rehearsal on the owner's computer. With a host and a phone of the owner it also brings up the test environment and checks gate G0 there. It builds no feature of a trip, no production, no monitoring, no backup, no real SMS and no Redis.

## 1. Situation

- `main` equals `origin/main` at `58e3fd4`, the merge of the owner's answers before this plan, in the private GitHub repository `omardefdev/taxi`. The host of the repository does not protect `main`, so the merge flow holds by discipline.
- Wave 0 is built up to PLAN-12: the server with its sign-in, its panel and its realtime channel, both apps with the sending of the location, and the maps with their three services. Everything runs on a developer's computer alone. The repository has no image of the server, no proxy and no file for a host.
- This plan changes the server in a few places, adds the folder `deploy/` and the tool `tools/deploy.py`, and extends the pipeline, the trials and the build of both apps.
- **What only the owner has:** a host, the decision about a certificate, and a phone. The message that starts you may hold lines like these, in any wording:

```
الخادم: <اسم SSH يعمل من هذا الحاسوب دون سؤال>
الاسم العام: <الاسم الذي يشير إلى الخادم>
الشهادة: <جهة عامة قرأتُ شروطها ووافقتُ عليها، مع عنوان دليل ACME وبريد التواصل> أو <ملفان أحضرتهما: مسار الشهادة ومسار مفتاحها>
الهاتف: <موصول بالكابل وفيه شريحة بيانات>
```

- What his message does not name is "not yet". You do not stop to ask for it: you build, you rehearse, and you leave the gate open, as PLAN-13 §3.15 says.
- On the owner's computer, a Windows 11 computer with Docker, stand two whole builds of the map outside git. The three services of the maps are stopped. The owner made an emulator with Android 17. Rule 18 and rule 19 say what you may do with it and with a browser of his computer.
- Each run of the pipeline uses about 40 minutes of the owner's account, and this plan adds jobs. Expect about 250 minutes in all, and say the real number at the end.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts for people are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-13-test-environment-gate-g0.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, above all its sections 2, 6, 8, 9 and 10. In the final reports of PLAN-05 to PLAN-12, the lines that tell PLAN-13 what it must know, and section 4 of `reports/plan12-final-report.md` about the job `server`.
3. `docs/reference/BUILD-PLAN.md`: «البنية التشغيلية والنشر», «خطة الاختبار», and the package «الأساس» in «خطة العمل». In `docs/plans/ROADMAP.md`: the sentence about gate G0, the row of PLAN-13, and «طريقة العمل».
4. `docs/spec/09-non-functional.md`: N-16, N-33 and N-34, and N-09, N-14, N-15, N-29, N-30 and N-41. `docs/spec/02-conventions.md`: sections 5, 10, 13, 14, 15, 16 and 17. `docs/spec/00-overview.md`.
5. In `docs/spec/11-open-questions.md`: the closed `Q-73`, `Q-74`, `Q-83`, `Q-86`, `Q-98` and `Q-99`, and the open `Q-70`, `Q-71`, `Q-75`, `Q-78`, `Q-79` and `Q-84`.
6. D-016, D-102, D-125, D-128, D-133, D-135, D-164, D-195 and D-228 to D-234 in `docs/DECISIONS.md`.
7. The code of the server: `src/Taxi.Host` with its start, its commands, its steps for a request, its log and its two paths of health; the page of the codes and the test provider in the module `Messaging`; the keys in the module `Identity`; the hubs with the check of the site; and the tests that name `Staging`.
8. `compose.dev.yaml`, the folder `maps/`, `db/bootstrap.sql`, `tools/ci.py`, `tools/maps.py` with its parts, `tools/live_trial.py`, `tools/device_trial.py`, `tools/map_trial.py`, `tools/browser_trial.py`, `tools/apk_check.py`, and `.github/` with the workflow and its action.
9. The Android folders of both apps, `packages/core/lib/src/server_address.dart`, and the Dart files of the trials under `packages/core/tool` and `packages/driver_location/tool`.
10. The pages of the tools of others, by rule 11. For the proxy: its releases, its pages about a reverse proxy, TLS, the log, the password of a site, its own answers to an error and the size of a body, and the page and the code of its module for the limits. The pages of Docker about networks without a way out, about a container that says when it is ready, and about secrets as files. The pages of the registry. The pages of the images of .NET. The pages of ASP.NET Core 10 about forwarded headers and host names. The page of Martin about a reverse proxy. The pages of GitHub Actions about secrets, variables, runs on demand and runs that must not overlap. The page of OpenSSH about the options of a key in an account. The page of Flutter about flavours.

**Precedence:** this prompt and PLAN-13, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-13, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-13 §6 lists what waits for later plans. The server changes only as PLAN-13 §3.1, §3.3, §3.6 and §3.7 say. No path of the interface changes, and no table.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-13)`. D-228 to D-234 keep the words and the status that the owner gave them. You never mark an item approved, you never sign for anyone, and you never declare a gate.
5. **Truth about what is proven.** A rehearsal is not the test environment, an emulator is not a phone, and the code of the apps is not an app. Every line of a report says which of them it speaks of. `Proven` in the record of the gate comes from the test environment and a phone alone. "Not proven" is an honest end of a criterion that allows it.
6. **Names.** The names of the environments, the public paths, the folder `deploy/`, the tool `tools/deploy.py`, the beginning `TAXI_TEST_` and the words of PLAN-13 §3.17 are fixed. Do not coin a second name for a thing that has one.
7. **Privacy comes before convenience.** No coordinate, no text of a search, no place and no tile of a client is in a log: of the proxy, of the server, of a service, of a phone, of a trial. The test environment gets no number and no name of a real person. A request to the map service carries no token and nothing of a person. Nothing is asked of another site at run time. No test, no setting and no environment switches this off.
8. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own or shortens a window, and never waits for real minutes. A trial and the rehearsal are no tests, and they may wait. Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
9. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text that the proxy or a test app shows to a person is tested in Arabic and in English.
10. **Borders.** ARCH-1 to ARCH-13 and APP-1 to APP-5 do not change. Only the host project of the server knows that a proxy exists. No app gets a switch between environments. Nothing of the rehearsal is compiled into an app or into an image that a host runs: what lets a trial trust the certificate of the box exists in the trials alone.
11. **Tools of others.** Before you use a proxy, a module, a registry or an image, read its current pages: the newest stable version, the licence, who publishes it, and what it brings. Do not trust what you remember of an interface, and do not trust a fact of PLAN-13 §2 before P-2 confirmed it: read the documentation and, where it is silent, the code of that version. Take the fewest tools that do the work, and pin each by a digest or a hash.
12. **Secrets.** Never write a token, a password, a key or a fingerprint into a file of the repository, a commit message, the progress log or a report, and never print one. Never put credentials into the address of a remote. Never commit a key store or a signing file. The only credentials in the repository stay those of the local development database. The secrets of an environment are made on its host and stay there (PLAN-13 §3.7). A test or the rehearsal that needs a key, a certificate or a password makes it when it runs, and it ends with the run. If a secret was pushed, stop and tell the owner.
13. **Terms of others.** You accept the terms of nobody in the owner's name: not of a certificate authority, not of a registry, not of a store. You ask a public authority for a certificate only when the owner's message says that he accepted its terms himself.
14. **No real host in a tracked file.** No address, no name and no account of a host stands in the repository: not in a setting, not in the progress log, not in a report. A report says "the host of the owner" and "the public address". The same holds for the owner's address of contact and for the serial number of his phone. In the pipeline, what should not stand in the log of a run is a secret.
15. **The owner's computer.** Install no tool there without his word: no SSH server, no second operating system, no Java, no browser, no driver of a browser, no emulator, no system image and no part of an SDK. With this prompt he allows you to pull and to build images, to start containers, and to start the box of PLAN-13 §3.14 with the rights that an engine inside a container needs. A port that you open listens on the loopback of the computer alone. At the end nothing that you started still runs, and the report says what the plan left on the disk and how it is removed.
16. **The owner's host.** Use a host only if his message named it. You change it through `tools/deploy.py` alone, and you read it with plain commands that change nothing. You use his SSH access as it is: you never ask for a password, never type one, and never open a private key. What needs an administrator there, he does. The tools touch only what they made. If the host runs other work and his message did not say that ours may stand beside it, the part of the host ends (section 4).
17. **The settings of the repository at its host.** With this prompt the owner allows the variables and the secrets of PLAN-13 §3.13, set with `gh` in a way that shows no secret. Nothing else of those settings changes: not the visibility, not a protection, not a member.
18. **The device.** With this prompt the owner allows you to start the emulator that exists on his computer, without a window and with `-read-only`, to install the builds of this repository there, and to answer the questions of Android there. Use a real phone only if his message named it and `adb devices` shows it: install the builds of this repository on it, change no setting of it, and remove the builds at the end unless he asked to keep them. Stop the emulator that you started when no step needs it any more.
19. **The browser.** With this prompt the owner allows you to start a browser that is on his computer, with a folder of its own for its profile outside the repository, which you remove at the end. Never open or read his own profile.
20. **Files and platforms.** The owner works on Windows and on Linux, the pipeline runs on Linux, and a host runs Linux. Every file that you write is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, 3.8 or later, on a developer's side and on a host, or Dart where it needs the code of the apps. What a container or a host starts may be a file for a POSIX shell of a few lines. Create and change files with your file tools.
21. **Network.** The package registries of .NET, of Dart and of the language of the proxy, what Gradle downloads for a build, the registries of the container images, and GitHub. For reading only: the pages of rule 11. The host of the owner, when his message named it. Nothing else.
22. **Git.** Work on the branch `plan-13-test-environment`, created from the newest `origin/main`. Commit after every step with the message `plan-13: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed.
23. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer, the green run, the rehearsal and, where the owner gave them, the host and the phone. Push only what passed on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-13 §3 and §7, and record the decision. Do not stop to ask for a host, a certificate or a phone either.

Stop the run only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter, Docker or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or an image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work;
- P-2 finds no proxy that does the duties of PLAN-13 §3.5 with a licence for commercial use. Say what each candidate lacked;
- the box of PLAN-13 §3.14 does not run on this computer in any way that P-2 tried. Say what you saw: the drills of N-33 and N-34 have no other place;
- a secret was pushed.

These end one part and never the run. Write "not proven" with the reason, and go on:

- the owner's message names no host, or the host cannot be reached without a question, lacks Docker with Compose, lacks Python, is not x86-64, has less memory or disk than PLAN-13 §3.2 asks, runs other work without his word, or needs an administrator for something. Change nothing there;
- his message names no way of a certificate, or the authority refuses one. The host then waits for a certificate, and the report says why;
- the computers of the pipeline cannot reach the host. Release from this computer with the same tool, and write that "by itself" of N-33 is open;
- his message names no phone, or `adb devices` does not show it;
- no browser of the computer can be driven;
- you have no means to start an independent agent for the review.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's lines, resume | `reports/plan13-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | First try of the tools of others | what they really do, in the progress log |
| P-3 | The pipeline: the job `server` in two | one job for each culture |
| P-4 | The server in an environment | the three environments, the version, the proxy |
| P-5 | The image of the server | the image, its check, the new stage |
| P-6 | The proxy | its image, its settings, its tests |
| P-7 | The containers of an environment | the compose file, the pins, the networks |
| P-8 | The host in a box: registry, images, secrets | the tool, the box, the setup |
| P-9 | Release, way back, record | the drill of N-33 |
| P-10 | The maps in an environment | a build as one thing, the exchange |
| P-11 | The team: codes, commands, reset | the door, the commands, the reset |
| P-12 | The test apps | both apps with `.test`, their check |
| P-13 | The trials against an environment | the code of the apps, a browser, the mode of a phone |
| P-14 | The rehearsal as one command | the logs, the secrets, the scan, the times |
| P-15 | The pipeline: images, release, map, test apps | the jobs of PLAN-13 §3.13 |
| P-16 | Guide, specification, decisions, questions | the documents of PLAN-13 §4 |
| P-17 | The independent review | `reports/gate-g0-review.md` |
| P-18 | Pipeline, request and green checks | every job green |
| P-19 | The host of the owner | the test environment, or "not proven" |
| P-20 | The phone and the gate | the three conditions, each with its word |
| P-21 | Record of the gate, final report and merge | `reports/gate-g0.md`, `reports/plan13-final-report.md`, the merge |

### P-0 Preflight, the owner's lines, resume

1. If `reports/plan13-progress.md` exists, read it. If PLAN-13 is not merged yet, continue from the first step that is not done. If it is merged, and the owner's message now names a host or a phone, this run is for the gate alone: do the checks of this step, with a clean tree and a new part in the progress log, skip P-1 to P-18, work on a new branch `gate-g0-host` from the newest `main`, do P-19, P-20 and P-21, and end with a small request that holds the record, a new part of the final report, and what a finding made you repair.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-13` exists, or it is merged already, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-13`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-13 leaves to you or to a default, his text wins: write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `58e3fd4` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, and that `flutter --version` shows the pinned version. Read in `flutter doctor -v` which Java builds the apps: it is 21 or newer since PLAN-12.
7. `python tools/maps.py list` must show two whole builds, one of them live. The services stay stopped until a step needs them.
8. Read the owner's message for the lines of section 1. Write into the progress log which of them he named, with yes or no, and nothing of their content (rule 14).
9. If he named a host, look at it once with commands that change nothing: whether you reach it without a question, Docker with its Compose, Python, the architecture, the memory, the free disk, the clock, and what runs there. Compare with PLAN-13 §3.2. If something of section 4 holds, the part of the host ends here.
10. If he named a phone, run `adb devices`. List the emulators and the browsers of the computer with their versions. Start none yet.
11. Run `python tools/ci.py all`. It must pass before you change anything.
12. Create `reports/plan13-progress.md` with the start time, what you found for AC-13-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-13-test-environment`.
2. Commit `docs/plans/PLAN-13-test-environment-gate-g0.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-13 plan and prompt`. Record its hash for AC-13-b.

### P-2 First try of the tools of others

Before anything is built on them, try each tool in scratch folders outside the repository (AC-13-c). Every container, network and volume of this step ends with the step.

1. Read the pages by rule 11. Choose the proxy and its version (PLAN-13 §7 item 1). Begin with Caddy and its module for the limits.
2. Build the proxy as an image of your own, with every part pinned by a hash. Give it a small configuration and two played services, which are Python programs of the standard library. Try each duty of PLAN-13 §3.5 once: a path that reaches a service, a path that is closed, a limit of five requests in ten seconds with its `Retry-After`, an answer of its own as a problem document, a user name with a password, a certificate of its own authority that a client of Python accepts with the root of that authority alone, the way from port 80 to port 443, and a WebSocket.
3. The log of the proxy. Send requests with planted values in the query, in a header and in a body. Stop a played service and send them again. Read every line of the log. Find the settings with which no line holds a planted value or the address of the client.
4. If the proxy fails a duty, or a part of it has no licence for commercial use, or its image cannot be built on this computer, try the next candidate of PLAN-13 §2 and write why. If none does the duties, stop (section 4).
5. The image of the server. Build it once in the simplest way. Start it beside a database from the image of `compose.dev.yaml`, as a user that is not root, with a file system that it cannot write, and without a capability. What does it have to write, and where? Ask a path in Arabic, and ask a search with an Arabic text: does the image below it have the culture data (PLAN-13 §7 item 2)? Send the signal of a stop and measure the time.
6. The forwarded headers. Read which list of ASP.NET Core 10 took the place of the obsolete one. Try in a scratch project that a header of a sender that is not listed is ignored.
7. Martin behind `/tiles`, with the proxy in front and a build of this computer. Does the description name the tiles with the public address? Which of the two ways of PLAN-13 §2 does it?
8. The box (PLAN-13 §7 item 13). Start one container with an engine and an SSH server of its own on this computer. Close its way to the outside and prove it: a pull of a public image from inside fails, and so does a request from a container of the inner engine. Start a registry on the loopback of the box, from an image that arrived through SSH.
9. Bring an image of this computer into that registry through SSH (PLAN-13 §7 item 9). Find one way that works on Windows, where the engine may not see a tunnel of the Windows side, and on a Linux computer of the pipeline. An SSH client that this computer lacks is no reason to install one: a container can hold it. Then bring an image of others that `maps/compose.yaml` pins, and compare its digest in the box with the pin: a list of images for several platforms can change the digest of a copy.
10. A test app. In a scratch copy of `apps/rider`, build a release with the identifier `dev.taxi.rider.test` by the mechanism that you favour (PLAN-13 §7 item 14), and read it with `aapt2`. Remember what PLAN-13 §2 says about a name that begins with `test`.
11. Write all of it into the progress log: what each tool really did, the versions, the sizes of the images, the memory of each container at rest, and which fact of PLAN-13 §2 was wrong. Remove the scratch folders and everything that this step started. If something of section 4 holds, stop.

### P-3 The pipeline: the job `server` in two

Do this before any step adds a test of the server.

1. Divide the job `server` of the workflow into one job for each culture (PLAN-13 §7 item 16). Decide where the build, the format check and the check of the database run, so that each job stays far below its limit, and say why.
2. `python tools/ci.py server` still runs everything on a developer's computer. Give the tool a way to run one culture alone.
3. Nothing else of the pipeline changes in this step. The first push of the branch shows the two jobs and their times, for AC-13-u.

### P-4 The server in an environment

Build the parts of the server in PLAN-13 §3.1, §3.3, §3.6 and §3.7.

1. The table of PLAN-13 §3.1. `/dev/sms` answers in `Staging` too. A test that holds the old rule for `Staging` changes with it, and its name says the new rule. For every other row, add the test that is missing.
2. The version (PLAN-13 §7 item 3): the build gives it to the server, the server writes it into its log at the start, and `/health` has it. A server that was started without one says so.
3. The proxy and the public name (PLAN-13 §7 item 4). The server takes the address, the scheme and the host from the proxy of its setting alone, from one hop, and answers under its public name alone. `Development` has neither setting and believes nobody. In another environment the server does not start without them, and its message names the missing one.
4. A secret as a file (PLAN-13 §7 item 5): the server reads a setting from a folder of files too, when its environment gives it one. A value from there is never in a message or in the log.
5. The stop: on the signal the server ends its open requests, and then itself, within its time.
6. Test AC-13-d under both cultures. See the test of the proxy fail once with a server that believes every sender. `python tools/api.py check` and `python tools/db.py check` still pass: no path and no table changed.

### P-5 The image of the server

Build the rest of PLAN-13 §3.3.

1. The file under `deploy/` that builds the image (PLAN-13 §7 item 2), and what keeps the rest of the repository out of the build. The images below it have digests. The packages come in locked mode. The version of P-4 goes in.
2. A check, as a part of `tools/deploy.py` with tests: it reads the files, the user and the settings of an image, and refuses a secret, a setting of `Development`, a source file, a test, and the user root. See it fail with a planted file.
3. The new stage of `tools/ci.py` begins here (PLAN-13 §7 item 16). It builds the image, runs the check, starts the image beside a database as P-2 did, asks it in Arabic, asks a search with an Arabic text, and stops it within its time.
4. One commit gives one version twice. A tree with a change gives a marked version.
5. Test AC-13-e.

### P-6 The proxy

Build PLAN-13 §3.5.

1. The image of the proxy under `deploy/`, with every part pinned and its licences beside it (PLAN-13 §7 item 1).
2. Its settings: one tracked source for every environment, and the values of one environment apart from it: the public name, the way of the certificate, the numbers of the limits, and whether the door of the team exists. `Production` has no such door.
3. The paths, what the server learns about the client, the bodies, the time limits, TLS, and the headers of the map (PLAN-13 §7 item 7).
4. The limits, counted per address of a connection in a window that slides. Their numbers are values of the settings, so that a test runs the real rules with short windows.
5. Its own answers (PLAN-13 §7 item 8). A tool writes them from the texts of the server, in both languages, and a check of the pipeline fails when they differ. A test of `taxi_core` reads each document as the apps do.
6. The log, with the settings that P-2 found. The interface that changes a running proxy is closed.
7. The tests of the new stage, against played services: AC-13-f, AC-13-g, AC-13-h and AC-13-i, and of AC-13-j the door of the team with the proxy of `Production` that has none. See each one fail once, as its criterion says.

### P-7 The containers of an environment

Build PLAN-13 §3.4.

1. One compose file under `deploy/` for an environment (PLAN-13 §7 item 6): the proxy, the server, the database, the three services of the maps, the two networks and the volumes. The registry gets a file of its own, because it outlives the environment.
2. Every image has a digest. Our own images get theirs from the release. A check with tests fails when two files of the repository name different digests for one image. See it fail.
3. The database: the image of `compose.dev.yaml`, its passwords as files, and `db/bootstrap.sql` as the one script that needs an administrator.
4. Every container says when it is ready, starts again by itself, has its bounds, and runs with the fewest rights. The services of the maps keep what `maps/compose.yaml` gives them today.
5. The tracked settings of the test environment: the name `Staging`, the first view of D-229, the limits and the bounds.
6. The new stage starts the proxy, the server and the database together, without the maps. A made-up rider asks for a code, the checker reads it through the door of the team, and the rider signs in. The stage checks which ports are open, and that a container of the inner network reaches no outside address. This is the first half of AC-13-l.

### P-8 The host in a box: registry, images, secrets

Build PLAN-13 §3.7 and §3.8, and the box of PLAN-13 §3.14.

1. `tools/deploy.py` (PLAN-13 §7 item 10), with its parts beside it, and tests in `tools/tests` for everything that needs no host. It prints every command of a host before it runs, and never a secret.
2. The box, as P-2 found it. A developer starts it and removes it with the tool.
3. The setup of a host. It checks PLAN-13 §3.2 and says what is missing. It makes the folder of the environment with its rights, and the secrets. It brings the image of the registry through SSH and starts the registry on the loopback. It writes what the host runs when the key of the pipeline asks, and the line of the account that limits that key. It needs no administrator. A second run changes nothing. Its counterpart takes an environment off a host again, and touches nothing else there.
4. The images of others: one command brings every pinned image of the environment into the registry and checks each digest on the host. See the check fail with another image under a pinned name.
5. Our images: one command builds them for a commit and brings them.
6. The password of the team goes into a file outside the repository, and the tool prints its path alone.
7. The cleaning of the registry.
8. Test the parts of AC-13-m and of AC-13-n that need no release.

### P-9 Release, way back, record

Build PLAN-13 §3.9 (PLAN-13 §7 item 11).

1. The release with its seven steps, one release at a time, and the record.
2. The release that goes back by itself when step 4, 5 or 6 fails.
3. The way back as one command, with and without the copy of the database.
4. What the key of the pipeline may ask, and nothing else.
5. One command shows the record and the state of the environment.
6. The drill, in the box: a first version; over it a second version with a migration that the first one lacks; a version whose server does not start; then the way back, with its time. The migration and the fault of the drill live in a scratch copy, and never enter the repository. This is AC-13-o and AC-13-p.

### P-10 The maps in an environment

Build PLAN-13 §3.10 (PLAN-13 §7 item 12).

1. A build of this computer becomes one thing with a hash in the registry of a host.
2. Live, exchange, way back, and at most two builds. The tool of the maps acts on an environment, and `python tools/maps.py` does on a developer's computer what it did before.
3. One setting gives the public address of the map service to the server and to the styles, and a check holds the two together.
4. Both lists of cases run through the server of the environment, as a rider asks.
5. In the box, with the two builds of this computer: AC-13-q. Measure the pause of the exchange.

### P-11 The team: codes, commands, reset

Build PLAN-13 §3.11.

1. The commands of the server through the tool, for the access of a person alone, and no other command.
2. `add-staff` shows its link once, with the public address in front, on the screen and nowhere else.
3. The last lines of a log, and the record.
4. The reset, with the name of what it empties and its refusal of `Production`.
5. In the box: the rest of AC-13-j.

### P-12 The test apps

Build PLAN-13 §3.12 (PLAN-13 §7 item 14).

1. The build of a test app, for both apps: the identifier, the names in both languages, the icon, the release mode. The names stand where the names of the apps stand today.
2. `tools/apk_check.py` knows both kinds, with tests. See it fail with a wrong identifier.
3. The stage `apk` builds and checks the test apps when it gets a public address. Without one it does what it did.
4. On the emulator, install a test app beside the build of a developer, and take a picture of the two icons with their names (AC-13-r).

### P-13 The trials against an environment

Build the trials of PLAN-13 §3.15 and §3.16 (PLAN-13 §7 item 15).

1. `tools/live_trial.py` runs its three trials against an environment too: there it starts no server, reads a code through the door of the team, and makes its driver through the tool.
2. `tools/browser_trial.py` runs against an environment too: the staff member comes from `add-staff` through the tool.
3. `tools/device_trial.py` and `tools/map_trial.py` get the mode of a phone at an environment, for P-20. They install the test apps, use no `adb reverse`, see whether the phone is on the mobile network, read a code through the door, and ask `location-report` through the tool. Their parts have tests. On the emulator, against a developer's server, the old modes still pass.
4. What lets a trial trust the certificate of the box stands in the trials alone (rule 10).
5. In the box: AC-13-s.
6. Run `python tools/live_trial.py` and `python tools/device_trial.py --quick trip` once in their old way: both still pass (AC-13-u).

### P-14 The rehearsal as one command

Build the rest of PLAN-13 §3.14.

1. One command of the tool does it all: the box, the setup, the images, a release, the maps, the trials of P-13, the drills of P-9, the exchange of P-10, the commands of P-11, the checks of this step, and the removal of the box.
2. The limit D-234 with its real minute, once (AC-13-g).
3. The logs. Send planted values through every door, stop one service once, and search every log. See the search fail once with a line for a request switched on in the proxy (AC-13-k).
4. The containers: the ports, the inner network, and a new start of the engine of the box, after which the environment is back by itself (AC-13-l).
5. The secrets, and the registry without the outside world: the rest of AC-13-m and of AC-13-n.
6. The scan (PLAN-13 §7 item 17): from a container beside the box, every port of the box over TCP, and the paths of AC-13-t through port 443.
7. Before the end of the rehearsal, the command that takes an environment off a host runs once: the box is then as it was before the setup.
8. Run the rehearsal from nothing after your last change of code. Write its times, and the memory of each container, into the progress log. It removes the box, and nothing of it stays (AC-13-t).

### P-15 The pipeline: images, release, map, test apps

Build the rest of PLAN-13 §3.13 (PLAN-13 §7 item 16).

1. The new stage as a job of every request and of `main`.
2. The release: on `main` with the settings of the test environment and after green jobs, and on demand for another commit. It knows the host by the key that a setting holds. One release at a time, and none is broken off. Without the settings of the test environment the job does not run.
3. A workflow that is not on `main` yet cannot be started on demand from a branch. Keep what P-19 needs in the workflow that exists, or find another honest way, and say which.
4. The build of a map on demand, which brings its build to the host (PLAN-13 §7 item 12). Run its build half once in the pipeline, to see that a computer of the pipeline can do it. It uses minutes, so once.
5. `apk` with the test apps when the public address is set.
6. Every action is pinned by its commit, as today, and no job gets a right that it does not need.

### P-16 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** a new section about the environments: what a host needs, the setup, the images, a release and the way back, the record, the maps, the team with its door and its commands, the reset, the rehearsal, the scan, and the gate. In section 7: how to add a container, a public path, a limit, a secret and a setting of an environment. In section 6: the test apps, and a trial against an environment. In sections 8 and 9: the jobs as they are now. Add the commands to their table, the new files to the map of the repository, and the messages of the new checks to the table of the failures.
2. **`docs/spec/`:** the words of PLAN-13 §3.17 in `01-glossary.md`. In `02-conventions.md`: a new section for the environments, the public paths, the limits at the proxy, what the proxy answers and what it logs, and who the client is; section 10 and section 13 name it; section 16 gets the public address of the map service and how long an answer is kept. In `00-overview.md`: the three environments. In `09-non-functional.md`: N-16, N-33 and N-34 say what the rehearsal proves, what the test environment proves, and what PLAN-42 repeats. The header of a feature does not change.
3. **`docs/DECISIONS.md`:** every choice of PLAN-13 §7; the three names of the environments; `/dev/sms` in `Staging`; the public paths; the registry on the loopback; the release with its way back; the build of a map as one thing; the test apps; the rehearsal in a box; the record of the gate.
4. **`docs/spec/11-open-questions.md`:** the questions that this plan raises, with the owner `Team`. At least these:
   - whether a migration must keep the version before it working, and whether a release may have a pause, before PLAN-42;
   - where the registry of the company stays once production exists, before PLAN-42;
   - which certificate authority serves production, and what happens when one refuses, before PLAN-42;
   - whether the security work needs a line of the proxy for a request, and in which form without a place, before PLAN-41;
   - how a test app reaches the phone of a driver, before PLAN-44;
   - only if it happened: how the pipeline reaches a host that its computers cannot reach.

   Leave D-228 to D-234 and the open questions of others as they are. Update the overview tables, the counts, and the pending table of the register.
5. `docs/licensing/` and `docs/client/` do not change.
6. Run the checker: 24 of 24 (AC-13-y).

### P-17 The independent review

Build the review of PLAN-13 §3.15 (PLAN-13 §7 item 18).

1. Write the brief into `reports/gate-g0-review-brief.md`. It tells the reviewer what PLAN-13 §3.15 says, and these bounds: it reads the plans, the reports and the repository; it may run every command of the guide; it changes no file but its own report; it reads no secret and prints none; it names at most twelve findings, the worst first; each finding has its evidence, says "before the gate" or "can wait", and names a plan. The brief repeats the standing rules of this prompt that bind everybody who works on the owner's computer: privacy, secrets, no real host in a file, the owner's computer, the owner's host and the network.
2. Start a new agent that gets the brief and nothing else of this session. If you have no means for that, say so in the report: the brief is then for the owner, and AC-13-x ends by its second way.
3. Do not touch the file of the review. Repair what it marks "before the gate", each in a commit of its own that names the finding, and run the stage that covers it. What you do not repair goes into the record of the gate, with your reason.
4. This is AC-13-x.

### P-18 Pipeline, request and green checks

1. Run `python tools/ci.py all`, the new stage and `python tools/ci.py apk` on this computer until they pass. Write the times of the stages into the progress log.
2. Look at what the request will hold: `git diff --stat` against `main`, and the largest new file. No image, no build of a map, no key and no certificate is in it.
3. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
4. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, the two jobs of `server`, `apps`, `secrets` and the job of the new stage are all green.
5. If a job took more than 12 minutes, say so in the final report.

### P-19 The host of the owner

Only if P-0 found a host that fits (rule 16). Otherwise AC-13-v is "not proven": go to P-20.

1. Run the setup from this computer. Give it the public name and the way of the certificate from the owner's message (rule 13). None of them enters a tracked file (rule 14).
2. Connect the pipeline (rule 17). Make a key for it outside the repository. Its public half reaches the account of the host through the setup. Its private half goes into the secret store with `gh`, read from its file. The other settings get the address of the host, the key of the host and the public address: what should not stand in the log of a run is a secret, the rest a variable.
3. Start the release of the head of this branch on demand in the pipeline. It brings the images of others and ours, and it releases. If the computers of the pipeline cannot reach the host, bring and release from this computer, and write that "by itself" is open.
4. The map: start the build of a map on demand in the pipeline, or bring a build of this computer when the pipeline cannot. Make it live.
5. The certificate, by the way of the owner. Check from this computer that a client trusts it without any help. If he named no way, or the authority refuses, this step ends here: the host waits for a certificate, and the report says why.
6. The checks from this computer, which stands outside: the public paths, the hidden paths, the door of the team, the scan in the calm way of PLAN-13 §7 item 17, and the trials of P-13 with the code of the apps and with a browser against the public address.
7. Read the record of the host and the memory of its containers. Write the numbers into the progress log.
8. This is AC-13-v.

### P-20 The phone and the gate

Only with the host of P-19, with its certificate, and with a phone that the owner's message named. Otherwise each condition of PLAN-13 §3.15 is `Not proven`: go to P-21.

1. First on the cable, as D-230 says: `python tools/map_trial.py` on the phone, with the builds of a developer and the services of this computer. Write the model, the Android and the memory of the phone into the progress log. If the phone is not as D-230 describes, the record says so, and whether it counts is the owner's decision.
2. The two test apps for the public address, from the run of the pipeline or built here. Install both.
3. The phone must be on the mobile network, with its Wi-Fi off. It is the owner's phone: if it is not so, ask him in one line to set it, and wait.
4. The first condition. The rider signs in with a code that the trial reads through the door of the team. The tool makes a driver with a made-up number, and the driver signs in the same way.
5. The second condition. Both apps open the map: the first view of D-229 and a street, in Arabic. Take pictures and look at each: Aleppo, names that are joined and run from right to left, and the credit.
6. The third condition. In the driver app: the sending on, the mode of a trip, the app hidden, the screen off, for 10 minutes. Then `location-report` through the tool, and the numbers of the app beside those of the server.
7. Write for each condition what was seen, with the names of the pictures. Remove the test apps from the phone unless the owner asked to keep them. Run the reset unless he asked to keep the accounts: it removes where the phone was.
8. This is the evidence of AC-13-w.

### P-21 Record of the gate, final report and merge

1. Write `reports/gate-g0.md` as PLAN-13 §3.15 says (PLAN-13 §7 item 18): the three conditions, each with its word, its evidence and its day; the state of N-16, N-33 and N-34; the findings of the review and what became of each; the questions that stand before PLAN-14 to PLAN-20; and what the owner has to bring when a condition is not `Proven`. Its last line asks the owner for his sentence. It declares nothing.
2. Write `reports/plan13-final-report.md`, at most 200 lines:
   - a summary of five lines;
   - what exists: the changes of the server, the two images, the containers, the tool with its commands, the jobs, the test apps, the trials, tests by kind;
   - the table AC-13-a … AC-13-z with Pass, Fail or "not proven", and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the tools and the images of others: name, version, digest or hash, size, licence, and from where;
   - your choices of PLAN-13 §7, each in one line, with their numbers;
   - where you left PLAN-13 §3, and why;
   - the first try: what each tool really did, and which fact of PLAN-13 §2 was wrong;
   - the rehearsal: its times, the pause of a release, the time of the way back, the pause of an exchange of the map, the memory of each container, and what the scan and the search of the logs found;
   - the host of the owner: what was done there and by whom, the pipeline or a person, without an address;
   - N-16, N-33 and N-34: what is proven, where, and what PLAN-42 repeats;
   - the review: its findings in one line each, and what became of each;
   - what is not proven, and what the owner has to bring for it;
   - what is on the owner's computer and on his host now, and how it is removed;
   - what a later plan must know: for PLAN-14, that a new page of the panel and a new path need nothing at the proxy, and what does; for PLAN-17, where Redis goes and what its container must have; for PLAN-37, that the server has no way to the outside yet; for PLAN-41, the limits, the log of the proxy and the open questions; for PLAN-42, everything that production adds and the questions before it; for PLAN-43 and PLAN-44, the test environment, its reset, the test apps and the mode of a phone;
   - readiness for PLAN-14 and the plans after it, with the questions that come before each;
   - timing: start, end, the time of the rehearsal, time spent waiting for the owner, and the minutes of the pipeline.
3. Stop and remove what you started on the owner's computer: the box, the containers, the emulator, the browser with its profile, the scratch folders.
4. Commit and push. Wait until the checks of this last commit are green.
5. Merge the request on the host of the repository with a merge commit. Then `git switch main` and `git pull --ff-only`.
6. Wait for the run on `main`, with the `apk` job. With the settings of the test environment it releases `main` by itself: read the record of the host, and ask the public address once more. Compare the tree of `main` with the commit that was released for P-19 and P-20: outside `reports/` they are equal when nothing else was merged. If the run fails, fix it through a second small request, and say so.
7. Check that local `main` equals `origin/main` and that the working tree is clean (AC-13-z).
8. If the owner declares the gate in this session after your reply, record his sentence as a decision with his name and the day, through a small request `gate-g0-declared`. Without his sentence, do nothing.

## 6. Done means

- AC-13-a … AC-13-z of PLAN-13 §5 all pass, each with its evidence in the final report. "Not proven" is allowed where a criterion itself names it: AC-13-v, AC-13-w, the part of AC-13-s with a browser, and the second way of AC-13-x.
- `python tools/ci.py all`, the new stage and `python tools/ci.py apk` pass on the owner's computer, and every job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- No tracked file names a real host or holds a secret, and the scan of the history is green.
- No app has a new permission, and no path of the interface changed.
- Nothing that you started still runs on the owner's computer, and nothing was installed there. On his host stands only what the tool made.
- The record of the gate declares nothing.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما ينقص البوابة G0، أو إعلانك عبورها إن اكتملت شروطها>

- ما أُنجز: <صورة الخادم، والوكيل العكسي، وحاويات البيئة، والسجل الخاص، والنشر والرجوع، في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة، ومنها الوكيل العكسي وإصداره>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- التجربة على حاسوبك، وهي ليست بيئة الاختبار: <النشر، والرجوع وزمنه، والنشر دون سجل خارجي، والفحص من الخارج، وزمن التجربة كلها>
- بيئة الاختبار: <قائمة على خادمك أم لا، ومن نشر الإصدار: خط البناء أم يدوياً، وحال الشهادة، دون ذكر عنوان>
- البوابة G0: <كل شرط من الثلاثة: Proven أو Not proven أو Failed، وبماذا>
- المراجعة المستقلة: <عدد الملاحظات، وما أُصلح منها، وما بقي>
- N-16 و N-33 و N-34: <ما ثبت وأين، وما يبقى للخطة 42>
- تطبيقا الاختبار: <المعرّف والاسم، وأين يوجدان>
- ما لم يُثبت بعد: <وما عليك إحضاره لكل بند>
- ما بقي على حاسوبك وعلى الخادم: <وكيف يُحذف>
- كيف تجرّب بنفسك: <ثلاث خطوات: أمر التجربة، وقراءة رمز من /dev/sms، وأمر الرجوع>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-14 وما بعدها، والأسئلة التي تسبق كلاً منها، وهل تبدأ الموجة الأولى والبوابة مفتوحة: قرارك>
- التقرير النهائي: reports/plan13-final-report.md، وسجل البوابة: reports/gate-g0.md
```
