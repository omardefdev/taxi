# PLAN-05 agent prompt — Identity: verification code and sessions

You are the implementation agent for **PLAN-05** of the taxi system. Execute this prompt completely in this session.

This plan builds the sign-in of riders and drivers on the server: the verification code by SMS, sessions with rotating tokens, devices, the accounts that a sign-in needs, and the answer to "who is calling" for every later plan. It builds no screen and no page of the panel.

## 1. Situation

- `main` equals `origin/main` at `1bb86ae`, the merge of PLAN-04, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The server has its base. `docs/dev/README.md` §6 and §7 say how to start it and how to add a table, an event, an error code, a setting and an endpoint. Follow them: this plan is the first one that uses the base for a module other than `Admin`.
- The owner recorded two decisions before this plan, D-073 and D-074. They may still be on the branch `owner-decisions-before-plan-05`. P-0 brings them to `main`.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. Everything in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-05-identity-code-sessions.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md` and `reports/plan04-final-report.md`.
3. `docs/spec/features/F-01-phone-sign-in.md` and `docs/spec/capabilities/C-11-security-controls.md`.
4. `docs/spec/capabilities/C-16-sms-delivery.md`, `C-03-employee-drivers.md` and `C-06-consent.md`, for what this plan uses of them and what it leaves.
5. `docs/spec/02-conventions.md`, the rules `RL-1` to `RL-9` in `04-roles-permissions.md`, the section "Sign-in and sessions" of `06-settings.md`, and `ntf.otp_code` in `07-notifications.md`.
6. D-073 and D-074 in `docs/DECISIONS.md`.
7. The code of the module `Admin`, as the example of the four layers, and `src/Taxi.Shared`.

**Precedence:** this prompt and PLAN-05, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-05, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-05 §6 lists what waits for later plans. The only new tables are those of the schema `identity`. The module `Messaging` gets code and no table.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-05)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them.
5. **Names.** Error codes, setting keys, event names, notification keys and the words of the interface come from the specification. Do not coin a second name for a thing that has one.
6. **Security comes before convenience.** A verification code, a token and a key are never written to a log, an event, an error text or a table, except as PLAN-05 §3.10 allows. Secrets are compared in constant time and created with a cryptographic random source. No test, no setting and no environment switches a check off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves the clock of the host and never waits for real minutes. Every check that compares the code with a file is still seen to fail when you extend it.
8. **Two cultures.** The server tests pass under `ar-SA` and `en-US`. The language of a request chooses texts and nothing else.
9. **Borders.** Work inside ARCH-1 to ARCH-10. No rule changes in this plan. A module calls another one only through an interface or an event of `Taxi.Shared`. No test endpoint, test table or test setting is compiled into a source project.
10. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library. Create and change files with your file tools.
11. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The signing key of `Development` is created outside the repository. The only credentials in the repository stay those of the local development database.
12. **Network.** The package registries of .NET and Dart, the registry of the container image, and GitHub. Nothing else. Install no tool on the owner's computer without his word.
13. **Git.** Work on the branch `plan-05-identity`, created from the newest `origin/main`. Commit after every step with the message `plan-05: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
14. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-05 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- Docker does not run, or the database image is not there and cannot be pulled. Give the exact message;
- the decisions D-073 and D-074 are neither on `main` nor in the state that P-0 describes;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, resume | `reports/plan05-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | Contracts in `Taxi.Shared` | phone number, SMS interface, caller, open trip, events, path helpers |
| P-3 | Data of `Identity` | accounts, codes, devices, sessions, settings, one migration |
| P-4 | `Messaging` | the text of the code, the test provider, `/dev/sms` |
| P-5 | Verification code | request and verify |
| P-6 | Sessions and tokens | issue, refresh, reuse, devices, sign-out, signing keys |
| P-7 | Who is calling | authentication, the caller, rider and driver paths, the gate of the registration, ended sessions |
| P-8 | Registration, profiles, `add-driver` | the remaining paths of PLAN-05 §3.7 |
| P-9 | Events and the search for leaks | PLAN-05 §3.8, and AC-05-l |
| P-10 | Files, guide, specification, decisions, questions | the documents of PLAN-05 §4 |
| P-11 | Pipeline, request and green checks | every job green |
| P-12 | Final report and merge | `reports/plan05-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, resume

1. If `reports/plan05-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then bring the owner's decisions to `main`.
   - If `docs/DECISIONS.md` on `origin/main` holds D-073 and D-074, they are there. Go on.
   - If the branch `owner-decisions-before-plan-05` holds them, committed or not, in the six files that PLAN-05 §2 names and in no other file: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-05 (D-073, D-074)`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words.
   - Anything else is a stop condition of §4.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `1bb86ae` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs and that the pinned database image is there.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan05-progress.md` with the start time, what you found, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-05-identity`.
2. Commit `docs/plans/PLAN-05-identity-code-sessions.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-05 plan and prompt`. Record its hash.

### P-2 Contracts in `Taxi.Shared`

What two modules, or a module and the host, must both know.

- `PhoneNumber`: the E.164 form, and the reading of digits in Arabic-Indic form. The local form with a leading zero and the check against `cfg.auth.phone_prefix` belong to `Identity`, because they depend on a setting.
- `ISmsSender`, with the kind of the message, the phone number, the values and the language.
- The caller in the request context: account, kind, session, device. And the helpers that give an endpoint to riders or to drivers.
- The interface that says whether an account has an open trip. With nobody behind it, the answer is no.
- The contracts of the events of PLAN-05 §3.8.

### P-3 Data of `Identity`

1. The entities of PLAN-05 §3.1, §3.3 and §3.5 in `Domain`: rider, driver, verification code, device, session. A rule that needs no database lives in the entity, for example whether a code can still be tried.
2. The context of the schema `identity` in `Infrastructure`, with the event tables, and one migration. A phone number is unique per kind of account.
3. Declare the eight settings of F-01 §9 with their defaults, and choose their limits (PLAN-05 §7 item 7). Add the limits to `06-settings.md`.
4. Write `db/identity.sql` with the tool, and read it: every column that holds a hash is a hash, and no column could hold a code or a token as text.

### P-4 `Messaging`

1. The text of `ntf.otp_code` in Arabic and in English, exactly as `07-notifications.md` gives it, and the code that fills its values. A test compares the texts with that file.
2. The test provider behind `ISmsSender`. It sends nothing and keeps the last messages in memory.
3. `/dev/sms` in `Development` only, outside `/api/v1`. The host refuses to start in `Production` with the test provider.
4. Test what AC-05-m asks for.

### P-5 Verification code

Build PLAN-05 §3.3 with `POST /auth/otp/request` and `POST /auth/otp/verify`, up to the point where a session is needed.

- The app of the request decides the kind of the account: the rider app speaks of riders, the driver app of drivers.
- The count of the messages and the write of the new code are one transaction, so that two requests at the same moment cannot both pass the limit. Test that race.
- The SMS is sent after the code row is stored, in the language of the request.
- Add the new `identity.` codes to `02-conventions.md` §5 with both texts (PLAN-05 §7 item 6).
- Test what AC-05-c, AC-05-d and the first half of AC-05-f ask for.

### P-6 Sessions and tokens

Build PLAN-05 §3.5.

1. The verification opens a session for the account on the device, and answers with the two tokens and the state of the account.
2. `POST /auth/token/refresh` with the rotation, the device, the reuse and the short time for a repeated refresh. `POST /auth/sign-out`.
3. The rule of the devices: several for a rider, one for a driver, with the question to the open-trip interface.
4. The signing keys: from the configuration, never from the repository, with a second key that is accepted for a time. The host refuses to start outside `Development` without a key.
5. The service that ends every session of an account, for the block of later plans.
6. Test what AC-05-h and AC-05-i ask for.

### P-7 Who is calling

Build PLAN-05 §3.6.

1. Authentication in the request pipeline of the host. The module `Identity` owns the check of a token.
2. The caller in the request context, and the helpers of P-2 in use.
3. An ended session is refused at once on the same server, and within 30 seconds on another one (PLAN-05 §7 item 5). Test it with two hosts on one database.
4. The gate of the state `Registering`.
5. Test what AC-05-j and AC-05-k ask for. The tests add a rider path and a driver path of their own to the host that they start.

### P-8 Registration, profiles, `add-driver`

1. `POST /rider/registration`, the two profile paths of a rider, and the two of a driver.
2. The service that creates a driver account, and the command `Taxi.Host add-driver`, refused in `Production`.
3. Test what AC-05-e, the second half of AC-05-f, and AC-05-g ask for.

### P-9 Events and the search for leaks

1. Publish the events of PLAN-05 §3.8 with their changes. Test AC-05-n.
2. Write the tests of AC-05-l: after a full sign-in with a refresh and a sign-out, search every captured log line, every row of every table of `identity`, and every stored event for the code, the two tokens and the phone number in its full form. Only the phone number may be found, and only in the tables of the accounts and the codes.
3. See these tests fail once: a log line that holds the code, in a scratch copy.

### P-10 Files, guide, specification, decisions, questions

1. Write `api/openapi.v1.json` and `db/identity.sql` again with the tools. The description names how a session is sent.
2. **`docs/dev/README.md`:** how to give a path to riders or to drivers; how to read the caller; the first sign-in in `Development`, with `add-driver` and `/dev/sms`; the signing key and how to change it.
3. **`docs/spec/02-conventions.md` and `06-settings.md`** hold what P-3 and P-5 added, and how a token and the device identifier travel. Check that nothing else changed in them.
4. **`docs/DECISIONS.md`:** every choice of PLAN-05 §7, the counters in PostgreSQL as a change of one line of D-006, the SMS inside the request and not through the outbox, the model of accounts and sessions.
5. **`docs/spec/11-open-questions.md`:** the questions this plan raises, with the owner `Team`. At least these: a limit of code requests per address, before PLAN-13; how the team reads a code in the test environment before PLAN-37, before PLAN-13; who keeps the signing key of production, before PLAN-42. Update the overview tables, the counts, and the pending table of the register.
6. Run the checker: 24 of 24.

### P-11 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the time of the stage `server` into the progress log, beside the 59 seconds before this plan.
2. Push the branch and open a request to `main`, with a short description in English: what the plan adds, and how to verify it.
3. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green.

### P-12 Final report and merge

1. Write `reports/plan05-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - what exists: tables, paths, error codes, settings, events, tests by kind;
   - the table AC-05-a … AC-05-r with Pass or Fail and its evidence;
   - the links to the request and to the runs, and the state of each job;
   - your choices of PLAN-05 §7, each in one line, with their numbers;
   - where you left PLAN-05 §3, and why;
   - what the search of AC-05-l covered, and what it found;
   - what a later plan must know: how PLAN-06 adds staff beside riders and drivers, what PLAN-07 needs for the sign-in of the apps, what PLAN-16 must implement, what PLAN-39 adds to the gate;
   - readiness for PLAN-06, PLAN-07, PLAN-08, PLAN-10 and PLAN-11, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean.

## 6. Done means

- AC-05-a … AC-05-r of PLAN-05 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` passes on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The only new tables are those of the schema `identity`. No page of the panel and no screen of an app exists.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <الجداول والمسارات والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- كيف تجرّب الدخول على حاسوبك: <ثلاث خطوات: add-driver، طلب الرمز، قراءته من /dev/sms>
- جاهزية الخطط التالية: <PLAN-06 و PLAN-07 و PLAN-08 و PLAN-10 و PLAN-11، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan05-final-report.md
```
