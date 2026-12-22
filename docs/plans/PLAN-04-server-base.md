# PLAN-04 — Server base

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-03, merged into `main` in `4d67891` |
| Unblocks | PLAN-05 and PLAN-06 (identity), PLAN-11 (routes and search), PLAN-17, and every plan that stores data |
| Form | Build-phase (light): code with unit and integration tests. The proof is the pipeline on the owner's computer and a green CI run |
| Written | 2026-12-22 |
| Execution prompt | `docs/plans/execution/PLAN-04-AGENT-PROMPT.md` |

## 1. Goal

Give every later plan the same ground to build on: a database with one schema per module, events that are never lost, one error model, a described interface, logs without personal data, and settings that the company changes without a new app version.

The base proves itself on one real slice: the settings and feature flags of C-12, in the module `Admin`.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «القرارات التقنية», «وحدات الخادم», «نموذج البيانات», «الخرائط المفتوحة المصدر», «البنية التشغيلية والنشر», «خطة الاختبار» |
| `docs/spec/02-conventions.md` | §3 to §13: the outbox, formats, errors, localization, concurrency, app versions, logs |
| `docs/spec/capabilities/C-12-remote-config.md` and `docs/spec/06-settings.md` | The slice of this plan |
| `docs/spec/09-non-functional.md` | N-31 and N-32 |
| `docs/dev/README.md`, `reports/plan03-final-report.md` | The repository as PLAN-03 left it |

**Facts**

- `main` equals `origin/main` at `4d67891`, on GitHub in the private repository `omardefdev/taxi`. `main` is not protected by the host: the merge flow holds by discipline.
- The server is a skeleton: `Taxi.Host`, `Taxi.Shared`, nine empty modules, 75 tests under two cultures, the architecture rules ARCH-1 to ARCH-7.
- Docker is installed on the owner's computer and was not running. This plan needs it.
- `Q-34` (owners of entities) and `Q-35` (interface conventions) are open and due before this plan. The plan builds on their proposed defaults, with one change that §3.4 names.
- ROADMAP names for this plan: PostgreSQL and PostGIS with a schema per module, the outbox, the error model, OpenAPI, and logs. PLAN-01 added the server part of C-12.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 A new project, and the architecture rules

`Taxi.Shared` must stay free of EF Core (ARCH-6), and every module needs the same database code. So there is one more source project:

| Project | Holds | May reference |
| --- | --- | --- |
| `Taxi.Persistence` | What the `Infrastructure` layer of a module uses to store data: the conventions of the database contexts, the storage and the dispatcher of the outbox, the inbox, the migrations. Later plans add Redis here | `Taxi.Shared` only |

| ID | Rule | Change |
| --- | --- | --- |
| ARCH-1 | A module project references `Taxi.Shared` and `Taxi.Persistence`, and no other project of the solution | changed |
| ARCH-2 | `Taxi.Shared` references no project. `Taxi.Persistence` references `Taxi.Shared` only. Only test projects reference `Taxi.Host` | changed |
| ARCH-5 | `Domain` uses no type of ASP.NET Core, EF Core, Npgsql, Redis or `Taxi.Persistence` | changed |
| ARCH-8 | In a module, only `Infrastructure` and the entry type use EF Core, Npgsql or `Taxi.Persistence` | new |
| ARCH-9 | A module has at most one database context. Every table that it maps is in the module's own schema, and the schema is named as the module, in lower case. This is the database side of N-32 | new |
| ARCH-10 | No source project reads the clock directly. The time comes from `TimeProvider` | new |

ARCH-3, ARCH-4, ARCH-6 and ARCH-7 stay as they are.

What modules know of each other and of the base goes to `Taxi.Shared`: the error type, the event contracts, the settings interface, the request context, the primitives. What renders or enforces them for the whole server goes to `Taxi.Host`.

### 3.2 Database

- One PostgreSQL database with PostGIS. One schema per module: `identity`, `catalog`, `trips`, `dispatch`, `tracking`, `payments`, `messaging`, `support`, `admin`.
- One database context per module, in its `Infrastructure` layer. A module registers its context with `Taxi.Persistence`, so the migrations and the dispatcher know it without scanning.
- Names in the database are `snake_case`, and tables are plural.
- A key is a `uuid`, a UUID v7 that the application creates.
- A time is `timestamptz` in UTC.
- An amount is `numeric(18,2)` beside a currency code.
- A place is `geography(Point,4326)`.
- A table that people edit has a row version. A stale update becomes the error `common.version_conflict`.
- The application and its migrations run as a database role that is not a superuser. Only `db/bootstrap.sql` needs an administrator.

### 3.3 Migrations

- EF Core migrations, one set per module, with their history table in the module's schema.
- `db/bootstrap.sql` prepares an empty database once: the PostGIS extension and the application role. It can run twice without harm.
- `db/<schema>.sql` is the complete migration script of a module, written by the tool and committed. A reviewer reads the database change there (N-34). The pipeline fails when the file differs from what the migrations produce.
- `Taxi.Host migrate` applies the pending migrations of all modules and ends. The web process applies migrations by itself only in the environment `Development`.

### 3.4 Events: outbox and inbox

- A module publishes an event through an interface of `Taxi.Shared`. The event is stored in the outbox table of the module's own schema, in the same transaction as the change that caused it.
- This changes the proposed default of `Q-34`, which puts the outbox into `Taxi.Shared`: the contract is in `Taxi.Shared`, the tables are per module, and the mechanism is in `Taxi.Persistence`.
- An event has a name of the form `<module>.<entity>.<past verb>.v<n>`, and the envelope of `02-conventions.md` §2: identifier, type, version, time, an ordering key such as the trip, a sequence, and the body. An event that other modules may handle has its contract in `Taxi.Shared`.
- One dispatcher delivers stored events to the handlers inside the process.

| Guarantee | Meaning |
| --- | --- |
| Nothing is lost | An event that was committed is delivered, also after a crash and a restart |
| At least once | A handler can get an event twice. A handler that writes to the database records the event in the inbox of its own module, in the same transaction, so the second time changes nothing |
| Order per key | Events with the same ordering key are handled in the order of their sequence |
| No blocking | A handler that fails is tried again with a growing pause. It holds back only its own key. After a limit the event is parked, and a log line of level error says so |
| Fast | In the normal case an event is handled within two seconds of its commit |
| Two instances | Two hosts on one database do not handle the same event at the same time, and the order per key still holds |

### 3.5 Errors

- The format and the codes are those of `02-conventions.md` §5.
- A module never writes a status or a problem document. It returns an error with a code, and the host renders it.
- Every answer of the server under `/api/v1` that is not a success is a problem document with a `code` and a `traceId`. This includes an unknown path, a wrong method and a failure that nobody expected.
- The title and the detail of an error exist in Arabic and in English. The language follows §3.6.
- A failure that nobody expected shows nothing of the inside: no message of an exception, no stack, no SQL.
- Codes that the framework needs and the table of §5 lacks are added to that table as proposed.

### 3.6 Request context

- **Language.** `Accept-Language` with `ar` or `en`. A missing or unknown value means `ar`. It chooses texts only: nothing is formatted with it.
- **App.** `X-App`, `X-App-Version` and `X-App-Platform`, as `02-conventions.md` §11 says. They are required on the paths of the apps, and not on `/public`.
- **Minimum version.** An app below its minimum gets 403 with `common.app_update_required`, the minimum version and the download address. `/public` is never refused. A later plan adds the exemption for the paths of an open trip.

### 3.7 JSON and primitives

- JSON follows `02-conventions.md` §4: `camelCase`, enumerations as the strings of the glossary, times in UTC with `Z`.
- `Money` in `Taxi.Shared`: an amount and a currency code. In JSON the amount is a decimal string. In the database it is `numeric(18,2)` beside the code.
- `GeoPoint` in `Taxi.Shared`: `lat` and `lng` with six decimals. `Taxi.Persistence` maps it to `geography(Point,4326)`.

### 3.8 Interface description

- The host describes `/api/v1` in OpenAPI. The description is also a file, `api/openapi.v1.json`, and a test fails when the host describes something else. A change of the interface is then visible in the request, and PLAN-07 generates the Dart client from the file.
- The description holds the problem document, the common headers, and every path of this plan.
- The host serves the description only in `Development`.

### 3.9 Logs

- Logs follow `02-conventions.md` §13. They go to the standard output as one JSON object per line, and to no outside service.
- Every line of a request carries the `traceId`, the same one that the problem document of that request shows.
- One line per request: method, route template, status, duration, app, version, platform, language. Never the body, never the query string.
- `Taxi.Shared` has the masking of a phone number and of a name, exactly as §13 gives them.

### 3.10 Settings and feature flags (C-12, server part)

- Tables of the schema `admin`: a setting has a key, a scope and a value. A scope is `global` or names what the setting varies by, for example a platform.
- A setting is declared in code by the module that uses it: key, type, default, limits, and whether an app receives it. The default equals `06-settings.md`.
- This plan declares the settings that it uses itself, the settings of C-12 §9, and every `cfg.feature.` flag. A later plan declares its own settings with its feature.
- Modules read a setting through an interface of `Taxi.Shared`. A change is used by every instance within one minute, and at once by the instance that made it.
- A change is validated against the limits, stored with its row version, and published as the event `admin.setting.changed.v1` with the value before and after. PLAN-06 writes the audit record of C-12 BR-8 from this event.
- `GET /api/v1/public/app-config` answers for the app, the version and the platform that the request names in its three headers: the minimum version, whether an update is required, the download address, and the settings and flags that this app receives. Without the headers it is a validation error. It is never refused for an old version, and it never holds a secret or an internal limit.
- A feature whose flag is off refuses its requests on the server too.
- New settings that C-12 needs and `06-settings.md` lacks are added there: the download address and the newest released version, per app and platform.
- Not in this plan: the pages `/admin/settings`. They need staff accounts and the shell of the panel. PLAN-31 builds them on the service of this plan.

### 3.11 Health

- `GET /health` stays as it is: the process answers.
- `GET /health/ready` answers 200 when the database can be reached, and 503 otherwise.

### 3.12 Local database, tests, pipeline

- `compose.dev.yaml` starts the database of a developer, and nothing else. The application itself gets containers in PLAN-13.
- The integration tests start their own PostgreSQL with PostGIS in a container, with the image pinned to an exact version. So the stage `server` needs Docker, on a computer and in CI.
- The only credentials in the repository are those of the local development database, marked as such. Nothing reads them outside `Development`.
- New parts of the stage `server`: the tool restore, the check of `db/<schema>.sql`, and the check of `api/openapi.v1.json`.

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `src/Taxi.Persistence` | §3.1 to §3.4 |
| Architecture tests | The changed and new rules of §3.1, each seen to fail |
| Database | `db/bootstrap.sql`, `db/admin.sql`, `compose.dev.yaml`, the command `migrate`, the test fixture with a container |
| Events | The contracts in `Taxi.Shared`; the outbox, the inbox and the dispatcher in `Taxi.Persistence`; the tests of the guarantees of §3.4 |
| Errors and request context | §3.5 and §3.6 in `Taxi.Shared` and `Taxi.Host`, with both languages |
| Primitives | `Money`, `GeoPoint`, the masking, the JSON rules |
| `api/openapi.v1.json` | §3.8 |
| Logs | §3.9 |
| Settings | §3.10 in the module `Admin`, with `GET /api/v1/public/app-config` |
| Health | §3.11 |
| `tools/ci.py`, `.github/workflows/ci.yml` | §3.12 |
| `docs/dev/README.md` | New sections: the database and a developer's first start; how to add a table and a migration, an event and a handler, an error code, a setting, an endpoint; the rules ARCH-8 to ARCH-10 |
| `docs/spec/02-conventions.md`, `docs/spec/06-settings.md` | What this plan adds: error codes, operational paths, the form of field errors, limits and new settings |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md`, `docs/README.md` | Decisions as `Proposed (PLAN-04)`; `Q-34` with the changed place of the outbox; new questions with the owner `Team`; the map with `api/` and `db/` |
| `reports/plan04-progress.md`, `reports/plan04-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-04-a | Before the work: `main` equals `origin/main` with the merge of PLAN-03, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, and `tools/ci.py all` passes | progress log |
| AC-04-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-04-c | `Taxi.Persistence` exists. ARCH-1, ARCH-2 and ARCH-5 are changed, ARCH-8 to ARCH-10 are tests, and each changed or new rule was seen to fail | test names; the violations tried |
| AC-04-d | The integration tests run against a real PostgreSQL with PostGIS, as a role that is not a superuser. `db/bootstrap.sql` runs twice without harm. A distance between two known points comes back right through `GeoPoint` | tests |
| AC-04-e | The schema `admin` comes from a migration. A second run changes nothing. `migrate` works, and the web process does not migrate outside `Development`. `db/admin.sql` is current, and the check was seen to fail | tests; stage `server` |
| AC-04-f | A change and its event are committed together or not at all | a test that fails the transaction after the event was written |
| AC-04-g | Every guarantee of §3.4 has a test: delivery after a restart, the inbox, the order per key, a failing handler that is retried and then parked without holding other keys, the two-second bound, two dispatchers on one database | test names |
| AC-04-h | Every `common.` code has a test of its status, media type, `code` and `traceId`, in Arabic and in English. An unexpected failure shows nothing of the inside. The codes in the code equal the table of `02-conventions.md`, and this check was seen to fail | tests |
| AC-04-i | The language defaults to Arabic. The app headers are required on app paths and not on `/public`. An app below the minimum gets 403 with the minimum version and the download address | tests |
| AC-04-j | JSON and the primitives behave as §3.7 says, in the interface and in the database | tests |
| AC-04-k | `api/openapi.v1.json` equals what the host describes, and holds the problem document, the common headers and `app-config`. The check was seen to fail | test; stage `server` |
| AC-04-l | A log line is one JSON object with the `traceId` of its request. A phone number that a test puts into a query string is in no captured line. The masking gives the examples of `02-conventions.md` §13 | tests |
| AC-04-m | Settings: the defaults in the code equal `06-settings.md`, and this check was seen to fail; a stored value wins; a value outside its limits is refused; a change reaches the reader at once and is published as an event; `app-config` holds only what an app may receive; a request of a feature whose flag is off is refused | tests, with C-12/AC-2, AC-4, AC-6 and AC-8 on the side of the server |
| AC-04-n | `/health` is unchanged. `/health/ready` answers 200 with the database and 503 without it | tests |
| AC-04-o | `tools/ci.py all` passes on the owner's computer. The jobs `spec`, `server`, `apps` and `secrets` are green on the request | output; links to the runs; the time of `server` |
| AC-04-p | The guide, the conventions, the settings file, the decisions, the questions and the map are updated. The checker passes with 24 of 24 | job `spec` |
| AC-04-q | No secret is in the history. The only credentials are those of the local development database | job `secrets`; the list of files that hold them |
| AC-04-r | Final report written. The request is merged after green checks, the run on `main` is green, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| Accounts, sign-in, sessions, tokens, authorization, the phone number type | PLAN-05, PLAN-06 |
| Redis: counters, locks, presence, the backplane of the realtime channel | PLAN-05, PLAN-08, PLAN-17 |
| Rate limits | PLAN-05, PLAN-41 |
| The `Idempotency-Key` mechanism | PLAN-16, with the first request that needs it |
| Cursor pages | The first list of an app |
| The audit log | PLAN-06 |
| The pages of the panel, among them `/admin/settings` | PLAN-31 |
| The Dart client and the use of `app-config` in the apps | PLAN-07 |
| Containers of the application, the test environment, backups | PLAN-13, PLAN-42 |
| The read-only reporting schema | PLAN-40 |
| Any table of a module other than `admin`, and every setting that belongs to a later feature | The plan of that feature |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-04)` with its reason. A library must be maintained, free for commercial use, and work on .NET 10.

1. The versions of PostgreSQL and PostGIS and their container image, pinned to a digest.
2. How names become `snake_case`, and how the row version is stored.
3. The library for the test container, or a service of the CI host with the same result on a computer.
4. The generator of the OpenAPI description.
5. The log writer: the one of the framework, or a library.
6. How a request is validated, and the form of the field errors in a problem document.
7. How the dispatcher claims events, how often it looks without a signal, how long a handled event stays, and the retry limit.
8. How a changed setting reaches the other instances within one minute.
9. The answer for a feature whose flag is off: its status and its code.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The base grows into features | The scope table of §6. One slice only: settings and flags |
| The outbox is right in a quiet test and wrong under load or after a crash | Each guarantee of §3.4 has its own test, with a crash, a failing handler and two dispatchers |
| Tests with a container are slow or unstable | One container per test run, a database per test class, and the time of the stage in the report |
| The image cannot be pulled on the owner's network | The preflight pulls it first, and stops with the exact message when it fails |
| The new project becomes a place for everything | ARCH-2 and ARCH-8: it references `Taxi.Shared` only, and only `Infrastructure` uses it |
| Development credentials leak into production habits | They are read in `Development` only, and the report lists every file that holds them |
