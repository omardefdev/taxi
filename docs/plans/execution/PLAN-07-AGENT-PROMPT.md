# PLAN-07 agent prompt — Flutter base

You are the implementation agent for **PLAN-07** of the taxi system. Execute this prompt completely in this session.

This plan gives both apps their base: the generated client of the interface, the session, the settings from the server, the errors, two languages, one theme, and the sign-in with a phone number and a code. It builds no map, no trip and no realtime channel.

## 1. Situation

- `main` equals `origin/main` at `1f085ea`, the merge of PLAN-06, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The server is ready for the sign-in of riders and drivers: ten operations in `api/openapi.v1.json`, and `/dev/sms` in `Development` to read a code.
- The Dart workspace is a skeleton: two apps and three packages with a few lines and one test each. The stage `apps` gets the packages in locked mode, checks the format, analyses, and tests every member. The stage `apk` builds a debug APK of each app.
- The root `pubspec.yaml` pins Flutter. The pin does not change in this plan.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The texts of the apps are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-07-flutter-base.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md`, section 7 of `reports/plan05-final-report.md`, and section 7 of `reports/plan06-final-report.md`.
3. `docs/spec/features/F-01-phone-sign-in.md`, and the capabilities `C-01-arabic-first-ui.md`, `C-12-remote-config.md` and `C-11-security-controls.md`.
4. `docs/spec/02-conventions.md`: sections 1, 5, 6, 10 and 11.
5. In `docs/spec/`: the settings of `06-settings.md` that an app receives, the rules and the screens S-R-01 to S-R-03 and S-D-01 of `08-screens.md`, N-36, N-37 and N-39, R-02, R-08 and R-11, and the questions `Q-14`, `Q-15` and `Q-43`.
6. `api/openapi.v1.json`.
7. D-003, D-009, D-052 to D-055, D-069 and D-082 to D-089 in `docs/DECISIONS.md`.
8. `docs/reference/BUILD-PLAN.md`: «تطبيقا Flutter», and the rows of the apps in «القرارات التقنية».
9. The code: `apps/`, `packages/`, the root `pubspec.yaml`, `analysis_options.yaml`, `tools/ci.py`, `tools/api.py` and `.github/`. On the server: the endpoints of the module `Identity`, and `AppConfigEndpoints` of the module `Admin`.

**Precedence:** this prompt and PLAN-07, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-07, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-07 §6 lists what waits for later plans. The screens are those of PLAN-07 §3.9. `packages/maps` stays as it is. The server does not change, unless a defect of it blocks an app: then repair that defect alone, with its test, and say it in the final report.
2. **Original work.** Nothing is taken from the reference product, and no screen copies the look of one of its screens.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-07)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them.
5. **Names.** Paths, error codes and setting keys come from the specification. The Arabic words of the screens come from PLAN-07 §3.9 and the glossary. Do not coin a second name for a thing that has one.
6. **Privacy comes before convenience.** A token lives only in the secure store. A phone number, a code and a token are never written to the log of the phone, in any build. The apps speak to no other service than this server. No test, no build value and no environment switches a check off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves a clock of its own and never waits for real seconds. Every check of a rule, and every check that compares the code with a file, is seen to fail once, in a scratch copy outside the repository. A helper for tests may live in a package, in a library that no app imports.
8. **Two languages, two directions.** Every test of a screen runs in Arabic from right to left and in English from left to right.
9. **Borders.** APP-1 to APP-5 of PLAN-07 §3.11 are new. The architecture rules of the server do not change. The analysis file keeps its strict modes and its rules: add to it, and take nothing away.
10. **Packages.** Before you use a package, read its current page: the version that the pinned Flutter accepts, the licence, the publisher, the platforms, and what it adds to the Android manifest. Do not trust what you remember of its interface: read the documentation of that version. Take the fewest packages that do the work.
11. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library, or Dart where it needs the code of the apps. Create and change files with your file tools.
12. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. No key store and no signing file enters the repository. An address of a server in a build value is no secret, and still no real address is written into the code.
13. **Network.** The package registries of Dart and .NET, the registry of the container image, and GitHub. Nothing else. A font file comes from a repository on GitHub, with its licence file. Install no tool on the owner's computer without his word: no emulator, no system image, no part of an SDK.
14. **Git.** Work on the branch `plan-07-flutter-base`, created from the newest `origin/main`. Commit after every step with the message `plan-07: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
15. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-07 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- the installed Flutter is not the pinned one, or a package that PLAN-07 §3.1 names has no version for the pinned Flutter and no replacement either. Do not change the pin;
- Docker does not run, or the database image is not there and cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, resume | `reports/plan07-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | Members and packages | the packages with their versions, APP-1 |
| P-3 | Client of the interface | the command, the generated client, its check in the stage `apps` |
| P-4 | Network base | build values, headers, errors, repeats, the one place of the log |
| P-5 | Session | stores, device identifier, refresh, sign-out, start |
| P-6 | Settings from the server | reading, storing, the values inside the app, the minimum version |
| P-7 | Theme, languages, components | font, theme, ARB files, digits, APP-2 to APP-4 |
| P-8 | Screens and navigation | the screens of PLAN-07 §3.9 in both apps |
| P-9 | Pictures of the screens | the command, and what you repaired |
| P-10 | Android | `minSdk`, names, backup, TLS, the list of the permissions and its check |
| P-11 | Search for leaks | AC-07-n |
| P-12 | Trials | the live trial, and a device if one is there |
| P-13 | Guide, specification, decisions, questions | the documents of PLAN-07 §4 |
| P-14 | Pipeline, request and green checks | every job green |
| P-15 | Final report and merge | `reports/plan07-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, resume

1. If `reports/plan07-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-07` exists, go on. The plan builds on the defaults of `Q-14`, `Q-15` and `Q-43`.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-07`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words.
   - If his text names another oldest Android version, use it for `minSdk`. If it gives names or colours, use them in place of the working ones. If it asks for iOS at the launch, this plan still builds for Android only: say so in the final reply.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `1f085ea` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs, that the pinned database image is there, and that `flutter --version` shows the pinned version. Write the output of `flutter devices` into the progress log: P-12 needs it.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan07-progress.md` with the start time, what you found for AC-07-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-07-flutter-base`.
2. Commit `docs/plans/PLAN-07-flutter-base.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-07 plan and prompt`. Record its hash for AC-07-b.

### P-2 Members and packages

1. Choose the packages of PLAN-07 §3.1 and of §7 items 2, 3 and 4, by rule 10. Write a table into the progress log: package, version, licence, publisher, platforms, what it adds to the manifest, why it is needed. The final report carries it (AC-07-r).
2. Name each package only in the member that PLAN-07 §3.1 allows. Run `flutter pub get` and commit `pubspec.lock`.
3. The check of APP-1 (PLAN-07 §7 item 9): the members and what they may name. See it fail once for an app that names the other app, and once for `taxi_ui` with a package of the network. AC-07-c collects the five checks.
4. The stage `apps` passes before you go on. This holds after every step.

### P-3 Client of the interface

Build PLAN-07 §3.3.

1. Choose the generator (PLAN-07 §7 item 1). A package is right when it meets every point of §3.3 without a new tool on a computer. Otherwise write a small tool of this repository, and test it.
2. One command writes the client, and the stage `apps` checks that it is current. See the check fail once with a changed description (AC-07-d).
3. Test that every `operationId` of the description has its method, that an unknown value of an enumeration and an unknown property do not fail, and that a missing property that the description requires does.
4. Write nothing of the client by hand. What the generator cannot say belongs to the base of P-4.

### P-4 Network base

Build PLAN-07 §3.2 and the handling of §3.5 that needs no screen.

1. The build values and the address of a debug build (PLAN-07 §7 item 11). A release build without an address, or without `https://`, does not start.
2. The four headers on every request, with the version of the installed app (PLAN-07 §7 item 4).
3. A problem document becomes one error type with its `code` and its fields. Test it with the content type that the server really sends: read it in the tests of the server, do not guess it.
4. The repeats of a `GET` and the time limits (PLAN-07 §7 item 12). No connection is what a failed request says.
5. The one place of the log, and the check of APP-5. See it fail once.
6. Test what AC-07-e asks for, and what AC-07-g asks of the base.

### P-5 Session

Build PLAN-07 §3.4.

1. The stores (PLAN-07 §7 item 3), behind interfaces that a test can replace. A store that cannot be read is an empty one.
2. The device identifier, created once.
3. The refresh: once, shared by the requests of the same moment, with the new tokens stored before they are used. A refused refresh ends the session.
4. The sign-out, with and without a connection. The start by the stored state of the account.
5. Test what AC-07-f asks for, with a server that the test plays and a clock that the test moves. The answers of that server come from the generated types, so that they cannot drift from the description.

### P-6 Settings from the server

Build PLAN-07 §3.6 without its screens.

1. Reading at the start, by the time and at the return to the front. The stored copy.
2. The values inside the app, and the test that compares them with `06-settings.md`. See it fail once.
3. The typed place for settings and flags. An unknown key is ignored, and a value that cannot be read gives the default.
4. The comparison of the own version with the minimum.
5. Test what AC-07-h asks of the logic. Its screens follow in P-8.

### P-7 Theme, languages, components

Build PLAN-07 §3.7 and §3.8.

1. The font (PLAN-07 §7 item 5) with its licence file, and the neutral theme (PLAN-07 §7 item 6).
2. The ARB files (PLAN-07 §7 item 8) with the words of PLAN-07 §3.9. A missing key fails the stage `apps` and names the key: see it fail once.
3. The language of §3.7: the default, the copy on the phone, the switch that shows at once. What the account does with it follows in P-8.
4. Western digits in Arabic (PLAN-07 §7 item 10). The fields of a phone number and of a code: from left to right, Arabic-Indic digits accepted, and the properties of PLAN-07 §3.9.
5. The components of PLAN-07 §3.8, each with a test in both languages.
6. The checks of APP-2, APP-3 and APP-4 (PLAN-07 §7 item 9). See each fail once.

### P-8 Screens and navigation

Build PLAN-07 §3.9 in both apps.

1. The shared screens, and what each app sets (PLAN-07 §7 item 7). The navigation follows the state of the session: no session, registering, active, blocked, update needed.
2. The language and the account, as PLAN-07 §3.7 says under "Whose language".
3. Every state that `08-screens.md` names for S-R-01, S-R-02, S-R-03 and S-D-01.
4. Test what AC-07-i, AC-07-j, AC-07-k and AC-07-l ask for, and the screens of AC-07-g and AC-07-h. The flows of AC-07-k run through the whole app, from its start to the home, with a server that the test plays.

### P-9 Pictures of the screens

1. One command writes a picture of every screen of PLAN-07 §3.9, in both languages, with the bundled font, into a folder that git ignores (PLAN-07 §7 item 14). The usual run of the tests does not need these pictures.
2. Look at every picture yourself. Repair what is cut, what stands on the wrong side, a text that runs in the wrong direction, a number with the wrong digits, and a word that does not read as plain Arabic.
3. Write into the progress log what you repaired (AC-07-m).

### P-10 Android

Build PLAN-07 §3.10 in both apps.

1. `minSdk` 26, the working names in both languages, the permission of the network in every build.
2. The backup and the copy to a new phone are off. Newer Android versions rule the copy from phone to phone apart from the backup: close both.
3. A release build cannot speak without TLS. Only the debug manifest allows it.
4. What the dialer and the browser need, so that the help button and the update button work on a new Android version. They need no permission.
5. The list of the permissions with their reasons, and its check in the stage `apk` (PLAN-07 §7 item 13). See it fail once with a planted permission. A permission that the app declares for itself, and that no person is asked for, is listed with its reason too.
6. Run `python tools/ci.py apk` and test what AC-07-o asks for.

### P-11 Search for leaks

Write the tests of AC-07-n. Run the flows of AC-07-k in both apps and capture everything that reaches the log. Then search the log and both stores for the phone number, the code, and both tokens, each as it was sent and as it came back. See the search fail once with a planted line.

### P-12 Trials

1. **Live trial (AC-07-p).** Start the server in `Development` with a database of its own, not the one of the developer. Create a driver with `add-driver`. With the tool of PLAN-07 §7 item 14, sign in a new rider and the driver through the code of `taxi_core`, reading the codes at `/dev/sms`: register the rider, read both profiles, refresh, sign out, and try a wrong code and an unknown driver. Put the output into the progress log, without a code and without a token.
2. **A device (AC-07-q).** If `flutter devices` shows an emulator or a phone, run both apps on it against the same server and sign in. If none is there, create none, and write the sentence of AC-07-q into the report and into the final reply.
3. Repair what a trial shows, with a test that would have found it.

### P-13 Guide, specification, decisions, questions

1. **`docs/dev/README.md`:** the map of the packages; APP-1 to APP-5 beside the architecture rules; how to add a screen, a text in both languages, a call of the server with a new client, and a setting that an app reads; how to run an app against the local server on an emulator and on a phone in the same network; the command of the pictures; the messages of the new checks in the table of the failures.
2. **`docs/spec/01-glossary.md` and `02-conventions.md`:** the new words of PLAN-07 §3.9, and what this plan adds to the rules of the apps. Check that nothing else changed in them.
3. **`docs/DECISIONS.md`:** every choice of PLAN-07 §7; Riverpod, go_router and dio as the choice that BUILD-PLAN left open; the rules APP-1 to APP-5; the screen with the name in this plan and not in PLAN-22; whose language wins.
4. **`docs/spec/11-open-questions.md`:** the questions this plan raises. At least these:
   - owner `Authority`: whether the limit of R-08 counts a permission that Android gives without asking, like the network, before PLAN-45;
   - owner `Team`: how a build gets the address of each environment, and whether the app of the test environment can stand beside the released one on a phone, before PLAN-13;
   - owner `Team`: whether the apps pin the certificate of the server, before PLAN-41.

   Do not close `Q-14`, `Q-15` and `Q-43`: only their owners do. Update the overview tables, the counts, and the pending table of the register.
5. Run the checker: 24 of 24 (AC-07-s).

### P-14 Pipeline, request and green checks

1. Run `python tools/ci.py all` and `python tools/ci.py apk` on this computer until they pass. Write the time of the stage `apps` into the progress log, beside the 17 seconds before this plan.
2. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
3. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green (AC-07-t).
4. If the stage `apk` could not run on this computer, start the workflow by hand on the branch and wait for its job `apk` before the merge.

### P-15 Final report and merge

1. Write `reports/plan07-final-report.md`, at most 170 lines:
   - a summary of five lines;
   - what exists: members, operations of the client, screens, checks, tests by kind;
   - the table AC-07-a … AC-07-u with Pass or Fail and its evidence;
   - the links to the request and to the runs, and the state of each job;
   - the table of the packages of P-2;
   - your choices of PLAN-07 §7, each in one line, with their numbers;
   - where you left PLAN-07 §3, and why;
   - the trials: what the live trial did, whether a device ran the apps, what the pictures showed;
   - what the search of AC-07-n covered, and what it found;
   - what a later plan must know: where PLAN-08 puts the realtime client and how it learns of a new token and of an ended session; what PLAN-09 needs so that a service in the background uses the same session; what PLAN-12 may import; what PLAN-13 must give to a build; how PLAN-22 adds the terms to the registration; how PLAN-23 and PLAN-27 replace the home;
   - readiness for PLAN-08, PLAN-09, PLAN-10, PLAN-11 and PLAN-12, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-07-u).

## 6. Done means

- AC-07-a … AC-07-u of PLAN-07 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` and `python tools/ci.py apk` pass on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The apps have the screens of PLAN-07 §3.9 and no other one. `packages/maps` is unchanged.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <الحزم والشاشات والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- ما جُرّب فعلاً: <التجربة الحية مع الخادم، وهل شُغّل التطبيقان على هاتف أو محاكٍ>
- كيف تجرّب الدخول بنفسك: <ثلاث خطوات: تشغيل الخادم، تشغيل التطبيق على محاكٍ أو هاتف، قراءة الرمز من /dev/sms>
- صور الشاشات: <الأمر والمجلد>
- جاهزية الخطط التالية: <PLAN-08 إلى PLAN-12، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan07-final-report.md
```
