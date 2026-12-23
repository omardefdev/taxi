# PLAN-08 agent prompt — Realtime channel

You are the implementation agent for **PLAN-08** of the taxi system. Execute this prompt completely in this session.

This plan builds the realtime channel: three SignalR hubs on the server, one way for a module to send a message, the client of both apps with its reconnection, and the fallback that reads through REST while the channel is lost. It builds no event of a trip, an offer or a notification.

## 1. Situation

- `main` equals `origin/main` at `b18c210`, the second merge of PLAN-07, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The server has the sign-in of the apps, the session of the panel, and the outbox with its dispatcher. It has no hub. The module `Messaging` has no table.
- Both apps sign in on the base of PLAN-07: `taxi_core` with the generated client and the session, `taxi_ui` with the screens. The rules APP-1 to APP-5 and the generated files are checked in the stage `apps`.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- Every CI run uses minutes of the owner's account, and the job `server` alone takes 8 of them.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts of the apps are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-08-realtime-channel.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, and the section "For the later plans" of `reports/plan05-final-report.md`, `reports/plan06-final-report.md` and `reports/plan07-final-report.md`.
3. `docs/spec/02-conventions.md`: sections 2 and 3, and what sections 1, 5 and 14 say about a caller, an error and a page of the panel.
4. In `docs/spec/features/`: section 4 and BR-1 of `F-07-live-tracking.md`, BR-1 and BR-3 of `F-12-notifications-account-deletion.md`, section 4 of `F-14-admin-overview.md`.
5. `cfg.app.poll_interval_s` in `docs/spec/06-settings.md`, N-08 in `09-non-functional.md`, and `Q-72` and `Q-76` in `11-open-questions.md`.
6. D-004, D-006, D-064, D-065, D-080, D-084, D-085, D-101, D-102 and D-108 in `docs/DECISIONS.md`.
7. `docs/reference/BUILD-PLAN.md`: «الإسناد والتتبع اللحظي» and «البنية التشغيلية والنشر».
8. The code of the server: the events, the audit log and the requests in `src/Taxi.Shared`, the outbox and the dispatcher in `src/Taxi.Persistence`, the steps of `Taxi.Host` for a caller and for the panel, the sessions of the module `Identity`, the module `Messaging`.
9. The code of the apps: `packages/core` with `TaxiCore` and `Session`, `packages/ui`, `tools/client.py`, `tools/app_rules.py`, `tools/live_trial.py` and `tools/pictures.py`.

**Precedence:** this prompt and PLAN-08, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-08, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-08 §6 lists what waits for later plans. The only event is `ChannelTested`. The only new table is the outbox of the schema `messaging`.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-08)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them.
5. **Names.** The hubs, the fields of the envelope, the setting and the error codes come from PLAN-08 §3 and the specification. The Arabic words come from PLAN-08 §3.10 and the glossary. Do not coin a second name for a thing that has one.
6. **Privacy comes before convenience.** A token is never in a log, in a table, or in an address that a log shows. The `data` of an event is never in a log, on the server or on the phone. A secret never goes through the outbox. No test, no setting and no environment switches a check off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own and never waits for real seconds. Every new rule, and every check that compares the code with a file, is seen to fail once, in a scratch copy outside the repository.
8. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every test of a screen runs in Arabic from right to left and in English from left to right.
9. **Borders.** ARCH-13 of PLAN-08 §3.12 is new. ARCH-1 to ARCH-12 and APP-1 to APP-5 do not change. A module calls another one only through an interface or an event of `Taxi.Shared`. The client of .NET for SignalR is named in a test project only. No test hub, test table or test setting is compiled into a source project.
10. **Packages.** Before you use a package, read its current page: the version that the pinned Flutter accepts, the licence, the publisher, the platforms, the date of the last release, and what it adds to the Android manifest. Do not trust what you remember of its interface: read the documentation and, where it is silent, the code of that version. Take the fewest packages that do the work.
11. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, or Dart where it needs the code of the apps. Create and change files with your file tools.
12. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The only credentials in the repository stay those of the local development database.
13. **Network.** The package registries of .NET and Dart, the registry of the container image, and GitHub. Nothing else. Install no tool on the owner's computer without his word: no emulator, no system image, no part of an SDK.
14. **Git.** Work on the branch `plan-08-realtime`, created from the newest `origin/main`. Commit after every step with the message `plan-08: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
15. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run. Push only what passed `tools/ci.py all` on this computer, because every run uses minutes of the owner's account. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-08 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one. Do not change the pin;
- Docker does not run, or the database image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, resume | `reports/plan08-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | Contracts in `Taxi.Shared` | the interface, the envelope, `ChannelTested`, the setting, ARCH-13 |
| P-3 | Hubs of the apps | DriverHub and RiderHub, who may connect, the life of a connection |
| P-4 | AdminHub | the hub under `/admin`, the session of the panel, the permissions |
| P-5 | Sending | with a change and at once, the delivery in `Messaging` |
| P-6 | Description, command, setting | `api/realtime.v1.json` with its check, `send-test-event`, `cfg.app.poll_interval_s` |
| P-7 | Client of the apps | the package, the generated types, the interface, the reconnection |
| P-8 | Live value | the fallback through REST |
| P-9 | Notice and home | the texts, the notice, the pictures |
| P-10 | Search for leaks | AC-08-n |
| P-11 | Trials | the live trial, and a device if one is there |
| P-12 | Guide, specification, decisions, questions | the documents of PLAN-08 §4 |
| P-13 | Pipeline, request and green checks | every job green |
| P-14 | Final report and merge | `reports/plan08-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, resume

1. If `reports/plan08-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-08` exists, go on.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-08`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words. Where it decides something that PLAN-08 leaves to you or to a default, his text wins: write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `b18c210` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, that the pinned database image is there, and that `flutter --version` shows the pinned version. Write the output of `flutter devices` into the progress log: P-11 needs it.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan08-progress.md` with the start time, what you found for AC-08-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-08-realtime`.
2. Commit `docs/plans/PLAN-08-realtime-channel.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-08 plan and prompt`. Record its hash for AC-08-b.

### P-2 Contracts in `Taxi.Shared`

1. The interface of PLAN-08 §3.4 with its two ways of sending and its three kinds of receiver, the envelope, and the event `ChannelTested` (PLAN-08 §7 item 1). Look at `IAuditLog` first: it carries a record through the outbox of the module that changes, and this interface does the same for a message.
2. Declare `cfg.app.poll_interval_s` with the limits of PLAN-08 §3.7, for both apps, and add its limits to `06-settings.md`.
3. ARCH-13 as a test (PLAN-08 §7 item 11). See it fail once with a module that names a type of SignalR (AC-08-g).

### P-3 Hubs of the apps

Build the rows of DriverHub and RiderHub of PLAN-08 §3.2, and §3.3, in the module `Messaging`.

1. Before you write the check of a caller, read how the host does it for a path: the marks of PLAN-05 give an endpoint its rule, and a hub is an endpoint. Use the steps that exist where they fit, so that a hub and a path can never differ in who may call (PLAN-08 §7 item 2).
2. WebSockets only. No method that a client calls. The smallest limits for what a client may send.
3. The open connections, the limit per session, and the end within 30 seconds (PLAN-08 §7 item 3). The module `Identity` answers which sessions are alive, through `Taxi.Shared`, for many sessions in one question. Every timer takes its time from `TimeProvider`.
4. The times of a dead connection (PLAN-08 §7 item 4).
5. Test what AC-08-c and AC-08-d say about the apps, with the client of .NET in the test project and a clock that the test moves.

### P-4 AdminHub

Build the row of the AdminHub of PLAN-08 §3.2.

1. The path is under `/admin`, so the step of the panel stands before it and checks the session. Add the hub to the list of what any session may open, so that ARCH-11 still holds.
2. The session is read without moving its idle time. The module `Identity` offers that reading through `Taxi.Shared`.
3. A connection is one `GET` without the first `POST` of the protocol, so no form is involved. A browser of another site does not send the cookie (D-102). Refuse a foreign origin as well.
4. A connection receives by its permissions, and a changed permission reaches it within 30 seconds (PLAN-08 §7 item 10).
5. Test what AC-08-c and AC-08-d say about the panel. The browser client is PLAN-31: the tests use the client of .NET with the cookie of a signed-in staff member.

### P-5 Sending

Build PLAN-08 §3.4.

1. `Messaging` gets its context of the schema `messaging` with an outbox, and no other table.
2. With a change: the message is an event in the outbox of the module that sends, and the part of `Messaging` that receives it gives it to the hub. A handler that writes nothing needs no inbox (D-065). The `eventId` of the envelope is the same at every delivery.
3. At once: straight to the open connections, and nothing is stored.
4. A receiver without a connection is no failure, so the event is not tried again for it.
5. Send only in the ways that the distribution of SignalR over Redis also carries: to the connections of an account and to a group. Keep nothing in the memory of one server that a second server would have to know to deliver.
6. Test what AC-08-e and AC-08-f ask for.

### P-6 Description, command, setting

1. `api/realtime.v1.json` (PLAN-08 §7 item 5): a tool writes it from the code of the server, like `api/openapi.v1.json`, and the stage `server` compares it. See the check fail once (AC-08-h).
2. `Taxi.Host send-test-event` (PLAN-08 §7 item 9), as PLAN-08 §3.6 says. Test AC-08-i with the command as a process of its own.
3. Test what AC-08-j says about the server.

### P-7 Client of the apps

Build PLAN-08 §3.8 in `taxi_core`.

1. Read the page and the code of `signalr_netcore` by rule 10. Then try it before you build on it: the real client against the server of this computer. Connect with the token in the header, receive `ChannelTested`, stop the server, start it, and see what the client does. Write what you found into the progress log. It decides PLAN-08 §7 items 2 and 6.
2. `tools/client.py` writes the Dart types of the envelope and of the events from `api/realtime.v1.json`, and the stage `apps` compares them. See the check fail once (AC-08-h).
3. The interface of the channel, and the one implementation that names the package. It is thin: everything that can be wrong lives above it, where a test can play the channel. Add the package to the line of `taxi_core` in the check of APP-1.
4. Above the interface: the three conditions, the reconnection of your own with its pauses (PLAN-08 §7 item 7), the renewal after a refusal, the state, and the events without a repeated or an unknown one. Do not lean on a reconnection that the package brings.
5. `TaxiCore` joins the channel like its other parts. The setting of P-2 becomes a typed value of the apps, and the test of the values inside the app still passes (AC-08-j).
6. Test what AC-08-k asks for, with a played channel and a clock that the test moves.

### P-8 Live value

Build PLAN-08 §3.9 in `taxi_core` (PLAN-08 §7 item 8).

1. One form that a later screen fills with a reading through REST and with the events that belong to it.
2. One test for each of the five rules, and the test of N-08 (AC-08-l). The played server of PLAN-07 gives the readings, and its answers come from generated types.
3. Nothing of the apps uses a live value yet. Write its example into the guide in P-12, with the trip of PLAN-25 in mind.

### P-9 Notice and home

Build PLAN-08 §3.10.

1. The notice in `taxi_ui`, with the words of PLAN-08 §3.10 in both ARB files (PLAN-08 §7 item 12).
2. The temporary home shows it.
3. Test what AC-08-m asks for. Write the pictures of the home again with `tools/pictures.py`, with the notice and without it, and look at them.

### P-10 Search for leaks

Extend the searches of PLAN-06 and PLAN-07 (AC-08-n).

- Server: after connections, refusals and messages of both ways, search every log line and every table for the access token, for an address that holds it, and for the `data` of a message that was sent at once.
- Apps: after a session with the channel, search the log of the phone and both stores for the token and for the `data` of an event.
- See each new part fail once with a planted value.

### P-11 Trials

1. **Live trial (AC-08-o).** Extend `tools/live_trial.py`: a server in `Development` with a database of its own, and the real client of `taxi_core`. A rider and a driver connect. Each receives `ChannelTested` from the command. The hub of the other app refuses. The server stops and starts, and the client is connected again by itself. The driver signs in as a second phone, and the first connection closes and its session ends. Put the output into the progress log, without a token.
2. **A device (AC-08-p).** If `flutter devices` shows an emulator or a phone, run an app on it against the same server: stop the server and see the notice, start it and see the notice go. If none is there, create none, and write the sentence of AC-08-p into the report and into the final reply.
3. Repair what a trial shows, with a test that would have found it.

### P-12 Guide, specification, decisions, questions

1. Write `db/messaging.sql` and `db/identity.sql` again with the tools, and check `api/openapi.v1.json` and `api/realtime.v1.json`.
2. **`docs/dev/README.md`:** how to add an event of a hub, from the type of the server to the type in Dart; how a module sends it with a change and at once, and which way a secret takes; how a screen reads a live value; the command `send-test-event`; ARCH-13 in the table of the rules; the messages of the new checks in the table of the failures.
3. **`docs/spec/01-glossary.md`, `02-conventions.md` and `06-settings.md`:** the words of PLAN-08 §3.10; section 2 of the conventions as this plan builds it; the limits of PLAN-08 §3.7. Check that nothing else changed in them.
4. **`docs/DECISIONS.md`:** every choice of PLAN-08 §7; the AdminHub under `/admin`, which changes one line of the conventions; the channel from the server to a client only; WebSockets only; one server until Redis; a connection that lives as long as its session; the channel as no activity of staff.
5. **`docs/spec/11-open-questions.md`:** the questions this plan raises, with the owner `Team`. At least these:
   - whether Redis distributes the channel among several servers from PLAN-17 on, or only when a second server is planned, before PLAN-17;
   - a limit of new connections per address at the reverse proxy, before PLAN-13;
   - only if you found it so: that the token of an app travels in the address of the WebSocket, and what the reverse proxy must keep out of its log, before PLAN-13.

   Update the overview tables, the counts, and the pending table of the register.
6. Run the checker: 24 of 24 (AC-08-r).

### P-13 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass (AC-08-q for the permissions). Write the times of the stages `server` and `apps` into the progress log, beside the 134 and the 54 seconds before this plan.
2. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
3. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, run the stage again on this computer, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green (AC-08-s).
4. If the job `server` took more than 12 minutes in CI, say so in the final report: a later plan has to divide it before it reaches its limit.

### P-14 Final report and merge

1. Write `reports/plan08-final-report.md`, at most 170 lines:
   - a summary of five lines;
   - what exists: hubs, the interface, events, the table, the command, the setting, the parts of `taxi_core`, tests by kind;
   - the table AC-08-a … AC-08-t with Pass or Fail and its evidence;
   - the links to the request and to the runs, the state and the time of each job;
   - the table of the new packages (AC-08-q);
   - your choices of PLAN-08 §7, each in one line, with their numbers;
   - where you left PLAN-08 §3, and why;
   - the trials: what the first try of the package showed, what the live trial did, whether a device showed the notice;
   - what the searches of AC-08-n covered, and what they found;
   - what a later plan must know: for PLAN-09, what a service in the background needs to keep a connection; for PLAN-13, WebSockets and their times at the reverse proxy, the own origin behind it, what it keeps out of its log, and that one server runs; for PLAN-16 to PLAN-19, how an event is added and sent, and for PLAN-19 also how it learns whether an account has an open connection; for PLAN-17, where Redis joins; for PLAN-25 and PLAN-28, the live value; for PLAN-31, how a page connects; for PLAN-72, the token of a browser;
   - readiness for PLAN-09, PLAN-10, PLAN-11, PLAN-12 and PLAN-13, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-08-t).

## 6. Done means

- AC-08-a … AC-08-t of PLAN-08 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The only event is `ChannelTested`, and the only new table is the outbox of `messaging`. No hub has a method that a client calls.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <المحاور والعميل والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة وزمنها>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- ما جُرّب فعلاً: <التجربة الحية مع الخادم، وهل ظهر تنبيه انقطاع القناة على هاتف أو محاكٍ>
- كيف تجرّبها بنفسك: <ثلاث خطوات: تشغيل الخادم والتطبيق، إيقاف الخادم لرؤية التنبيه، الأمر send-test-event>
- دقائق CI المستهلكة: <الرقم>
- جاهزية الخطط التالية: <PLAN-09 إلى PLAN-13، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan08-final-report.md
```
