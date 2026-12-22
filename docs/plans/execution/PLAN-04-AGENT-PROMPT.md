# PLAN-04 agent prompt — Server base

You are the implementation agent for **PLAN-04** of the taxi system. Execute this prompt completely in this session.

This plan gives the server its base: a database with one schema per module, events through an outbox, one error model, a described interface, logs without personal data, and the settings and feature flags of C-12 as the one real slice that proves the base.

## 1. Situation

- `main` equals `origin/main` at `4d67891`, the merge of PLAN-03, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- The server is a skeleton: `Taxi.Host` with `GET /health`, `Taxi.Shared`, nine empty modules, three test projects with 75 tests under two cultures, and the rules ARCH-1 to ARCH-7.
- `tools/ci.py` is the pipeline, and `docs/dev/README.md` is the guide. Read both before you change anything.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. Everything in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-04-server-base.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md` and `reports/plan03-final-report.md`.
3. `docs/spec/02-conventions.md`, all of it.
4. `docs/spec/capabilities/C-12-remote-config.md` and `docs/spec/06-settings.md`.
5. `docs/reference/BUILD-PLAN.md`: «القرارات التقنية», «وحدات الخادم», «نموذج البيانات», «البنية التشغيلية والنشر», «خطة الاختبار».
6. `Q-34` and `Q-35` in `docs/spec/11-open-questions.md`, and N-31 and N-32 in `docs/spec/09-non-functional.md`.
7. The code: `src/`, `tests/`, `tools/ci.py`, `.github/workflows/ci.yml`.

**Precedence:** this prompt and PLAN-04, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-04, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time, and one slice.** PLAN-04 §6 lists what waits for later plans. The only tables of this plan are those of the schema `admin`, and the only path of the interface is `app-config`.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-04)`. You never mark an item approved, and you never sign for anyone.
5. **Names.** Error codes, setting keys, event names, module names and the words of the interface come from the specification. Do not coin a second name for a thing that has one.
6. **Real tests, and guards that can fail.** No test without an assertion. Every changed or new architecture rule and every check that compares the code with a file is seen to fail once, in a scratch copy outside the repository: the error codes against the conventions, the defaults against the settings file, `api/openapi.v1.json`, and `db/admin.sql`.
7. **Two cultures.** The server tests pass under `ar-SA` and `en-US`. Nothing formats, parses or compares with the culture of the machine. The language of a request chooses texts and nothing else.
8. **Borders.** Work inside the architecture rules. The only changes of rules are those of PLAN-04 §3.1. No test endpoint, test table or test setting is compiled into `Taxi.Host`, `Taxi.Shared`, `Taxi.Persistence` or a module: the tests add what they need to the host that they start.
9. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library. Create and change files with your file tools.
10. **Secrets.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The one exception is the password of the local development database: it is marked as such where it stands, and nothing reads it outside `Development`.
11. **Network.** The package registries of .NET and Dart, the registry of the container image, and GitHub. Nothing else. Install no tool on the owner's computer without his word. A .NET tool that the repository pins in its own manifest is not such a tool.
12. **Git.** Work on the branch `plan-04-server-base`, created from the newest `origin/main`. Commit after every step with the message `plan-04: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
13. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-04 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- Docker does not run, or the database image cannot be pulled. Give the exact message;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than the two input files of this plan and your own progress log. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight and resume | `reports/plan04-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | `Taxi.Persistence` and the rules | the project, and ARCH-1, 2, 5, 8, 9, 10 as tests |
| P-3 | Database | conventions, the first context, migrations, `migrate`, bootstrap, the local database, the test container, `/health/ready` |
| P-4 | Errors, request context, JSON, primitives | PLAN-04 §3.5 to §3.7 |
| P-5 | Logs | PLAN-04 §3.9 |
| P-6 | Events | outbox, inbox, dispatcher, and the tests of the guarantees |
| P-7 | Settings and feature flags | PLAN-04 §3.10, with `app-config` and the minimum version |
| P-8 | Interface description | `api/openapi.v1.json` and its test |
| P-9 | Pipeline and CI | `tools/ci.py`, the CI file, one migration per module |
| P-10 | Guide, specification, decisions, questions | the documents of PLAN-04 §4 |
| P-11 | Request and green checks | every job green |
| P-12 | Final report and merge | `reports/plan04-final-report.md`, the merge on the host |

### P-0 Preflight and resume

1. If `reports/plan04-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Check the stop conditions of §4: `main` equals `origin/main`, `4d67891` is its ancestor, and `git status` shows only the two input files of this plan.
4. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`, merge it after green checks, and note it in the progress log. Otherwise stop.
5. Check that Docker runs. Choose the database image of PLAN-04 §7 item 1 and pull it.
6. Run `python tools/ci.py all`. It must pass before you change anything.
7. Create `reports/plan04-progress.md` with the start time, the versions you found, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-04-server-base`.
2. Commit `docs/plans/PLAN-04-server-base.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-04 plan and prompt`. Record its hash.

### P-2 `Taxi.Persistence` and the rules

1. Create `src/Taxi.Persistence` and add it to the solution. The nine modules and the host reference it.
2. Change ARCH-1, ARCH-2 and ARCH-5, and add ARCH-8, ARCH-9 and ARCH-10, as PLAN-04 §3.1 gives them. Keep the way of PLAN-03: test names begin with the rule, and the sample module breaks the type rules on purpose.
3. The host registers `TimeProvider`. From now on no source project reads the clock in another way.
4. Prove each changed or new rule with one violation at a time in a scratch copy, and write the violations and the failing tests into the progress log. ARCH-9 needs a context to check: prove it in P-3, when the first one exists.

### P-3 Database

Build PLAN-04 §3.2, §3.3, §3.11 and §3.12.

1. **Conventions** in `Taxi.Persistence`, applied to every context of a module: the schema of the module, `snake_case`, UUID v7 keys from the application, UTC times, the mapping of `Money` and `GeoPoint` (their types come in P-4), and the row version with its error.
2. **Registration.** A module adds its context through one method of `Taxi.Persistence`. The migrations, the readiness check and the dispatcher learn of it there.
3. **The first context** is the one of `Admin`, in its `Infrastructure` layer. Its tables come in P-6 and P-7.
4. **Roles and bootstrap.** `db/bootstrap.sql` creates the extension and the application role, and can run twice. The application connects as that role in the tests too, so that nothing depends on a superuser.
5. **Migrations.** Pin the EF Core tool in the tool manifest of the repository. The host gets the command `migrate`. The web process migrates by itself only in `Development`. Write `db/admin.sql` with the tool.
6. **Local database.** `compose.dev.yaml` with the pinned image, and the connection setting for `Development`.
7. **Tests.** One container per test run, started by the tests, and a database per test class. Test what AC-04-d, AC-04-e and AC-04-n ask for.
8. **Readiness.** `GET /health/ready`.

### P-4 Errors, request context, JSON, primitives

1. **Errors** (PLAN-04 §3.5). The error type and the `common.` codes are in `Taxi.Shared`. The host renders every failure under `/api/v1` as a problem document, also an unknown path, a wrong method, a body that cannot be read, and an exception that nobody expected. Texts exist in Arabic and in English, and a test finds a code that lacks one of them.
2. Add the codes that the framework needs to the table of `02-conventions.md` §5 as proposed, and decide the form of field errors there (PLAN-04 §7 item 6).
3. A test reads the table of `02-conventions.md` and compares its `common.` rows with the codes of the code, in both directions.
4. **Request context** (PLAN-04 §3.6): the language and the three app headers, available to modules through an interface of `Taxi.Shared`. The minimum version follows in P-7.
5. **JSON and primitives** (PLAN-04 §3.7): the JSON rules of the host, `Money` and `GeoPoint`, with tests in the interface and in the database.

### P-5 Logs

Build PLAN-04 §3.9: JSON lines, the `traceId` on every line of a request and in its problem document, one line per request without body and query string, and the masking of `02-conventions.md` §13 in `Taxi.Shared`. Test what AC-04-l asks for, with a log writer that the test can read.

### P-6 Events

Build PLAN-04 §3.4.

1. The contracts in `Taxi.Shared`: how a module publishes an event, how a handler is written, the envelope, the name with its version.
2. The outbox and the inbox as tables of the module's schema, through the conventions of `Taxi.Persistence`. A module that never publishes and never handles has neither.
3. The dispatcher as a background service of the host.
4. One test or more for every guarantee of the table in PLAN-04 §3.4, and the atomic write of AC-04-f. The crash is a dispatcher that stops between the handler and its mark. The two instances are two dispatchers on one database. These tests may use a context of the test project, with a schema of its own.
5. Make your choices of PLAN-04 §7 item 7, and write down the numbers.

### P-7 Settings and feature flags

Build PLAN-04 §3.10 in the module `Admin`, layer by layer.

1. The declaration of a setting and the interface that reads one are in `Taxi.Shared`, so that every module can declare and read its own.
2. Declare the settings that this plan uses, the settings of C-12 §9, and every `cfg.feature.` flag, with the defaults of `06-settings.md`. Add the limits of these settings to that file, and the new settings of PLAN-04 §3.10, in the form that changes the file least and keeps the checker green.
3. A test reads `06-settings.md` and compares it with the declarations: each declared key is in the file with the same default, and each `cfg.feature.` row of the file is declared.
4. The service that changes a setting: limits, row version, the event `admin.setting.changed.v1`. Its handler refreshes the reader. This is the proof of the outbox from end to end.
5. `GET /api/v1/public/app-config`, and the refusal of an app below its minimum on app paths.
6. The gate of a feature flag, for the endpoints of later plans, with your choice of PLAN-04 §7 item 9 added to `02-conventions.md`.
7. Test what AC-04-i and AC-04-m ask for.

### P-8 Interface description

Build PLAN-04 §3.8. Write `api/openapi.v1.json` from the host, and add the test that compares them without regard to line endings. Serve the description only in `Development`. See the test fail once.

### P-9 Pipeline and CI

1. Nothing of this plan was deployed. Replace the migrations of each module by one, and write `db/admin.sql` again.
2. Extend the stage `server` of `tools/ci.py`: restore the pinned tools, and check `db/<schema>.sql` against the migrations, for every module that has a context.
3. Change the CI file only as far as the stage needs it. The jobs still call `tools/ci.py` and hold no logic.
4. Run `python tools/ci.py all` on this computer until it passes. Write the time of the stage `server` into the progress log, beside the 73 seconds of the whole run before this plan.

### P-10 Guide, specification, decisions, questions

1. **`docs/dev/README.md`.** The new sections of PLAN-04 §4. Each "how to add" is a short list of steps with the real paths: a table and its migration, an event and its handler, an error code, a setting, an endpoint. Update the map, the commands and the table of rules.
2. **`docs/spec/02-conventions.md` and `docs/spec/06-settings.md`** hold what P-4 and P-7 added. Check that nothing else changed in them.
3. **`docs/DECISIONS.md`:** the new project and the rules, the database conventions, migrations and bootstrap, the outbox with its numbers, the error rendering, the request context, the primitives, the interface file, the logs, the settings, and every choice of PLAN-04 §7.
4. **`docs/spec/11-open-questions.md`:** change the proposed default of `Q-34` for the outbox, as PLAN-04 §3.4 says. Add the questions this plan raises, with the owner `Team`. Update the overview tables, the counts, and the pending table of the register.
5. Add `api/` and `db/` to the map in `docs/README.md`.
6. Run the checker: 24 of 24.

### P-11 Request and green checks

1. Push the branch and open a request to `main`, with a short description in English: what the plan adds, and how to verify it.
2. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green.

### P-12 Final report and merge

1. Write `reports/plan04-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - what exists: projects, tables, tests by kind;
   - the table AC-04-a … AC-04-r with Pass or Fail and its evidence;
   - the links to the request and to the runs, and the state of each job;
   - the rules and the checks that were seen to fail, each with what was tried;
   - the pinned versions: the database image with its digest, the packages, the tools;
   - your choices of PLAN-04 §7, each in one line, with the numbers of the dispatcher;
   - where you left PLAN-04 §3, and why;
   - every file that holds the development credentials;
   - the time of the stage `server` on this computer and in CI, before and after;
   - what a later plan must know: where the guide tells it how to add a table, an event, an error code, a setting and an endpoint;
   - readiness for PLAN-05, PLAN-06, PLAN-07, PLAN-10 and PLAN-11, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean.

## 6. Done means

- AC-04-a … AC-04-r of PLAN-04 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` passes on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The only tables are those of the schema `admin`. The only path of the interface is `app-config`. The operational paths are `/health` and `/health/ready`.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <المشاريع والجداول والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة، وزمن مهمة الخادم قبل وبعد>
- قرارات اتخذتها: <أهم ثلاثة، ومنها إصدار قاعدة البيانات>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- جاهزية الخطط التالية: <PLAN-05 و PLAN-06 و PLAN-07 و PLAN-10 و PLAN-11، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan04-final-report.md
```
