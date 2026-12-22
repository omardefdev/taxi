# Decision register

- `Approved`: decided by the owner. PLAN-01 only copies such a decision from BUILD-PLAN.
- `Proposed`: chosen by a plan and used in the specs. The owner approves it or changes it.
- `Pending`: an open question. The default in [spec/11-open-questions.md](spec/11-open-questions.md) is used until the answer.

Nobody except the owner changes a status to `Approved`. A decision that is replaced stays in the table and names its successor.

## 1. Technical decisions

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-001 | Server platform | ASP.NET Core on .NET 10 LTS | Long-term support until November 2028 | Approved (BUILD-PLAN, 2026-12-19) |
| D-002 | Form of the server | One application with isolated modules | A small team deploys and watches one service | Approved (BUILD-PLAN, 2026-12-19) |
| D-003 | Interface of the apps | REST with JSON, described by OpenAPI | Simple, and the Dart models are generated from it | Approved (BUILD-PLAN, 2026-12-19) |
| D-004 | Realtime channel | SignalR, with `signalr_netcore` in Flutter behind an interface | Official client for the panel. The Flutter client is tested early and can be replaced | Approved (BUILD-PLAN, 2026-12-19) |
| D-005 | Database | PostgreSQL with PostGIS through EF Core | Transactions for money, and queries on zones | Approved (BUILD-PLAN, 2026-12-19) |
| D-006 | Realtime state | Redis | Driver locations, SignalR on several instances, offer locks, code counters | Approved (BUILD-PLAN, 2026-12-19) |
| D-007 | Background jobs | Hosted Services and Hangfire | Timers in seconds, and scheduled jobs | Approved (BUILD-PLAN, 2026-12-19) |
| D-008 | Admin panel | ASP.NET Core MVC, Razor and Identity | Tables and forms are built fast. Live map with MapLibre GL JS and SignalR | Approved (BUILD-PLAN, 2026-12-19) |
| D-009 | Apps | Flutter: two projects, one for the rider and one for the driver, over shared packages | One code base for Android, iOS and the web | Approved (BUILD-PLAN, 2026-12-19) |
| D-010 | Map in the apps | `maplibre_gl` | Open license, no key, works on Android, iOS and the web | Approved (BUILD-PLAN, 2026-12-19) |
| D-011 | Map servers | Planetiler, Martin, OSRM and Photon on own servers | Tiles, routes and search without a fee per request | Approved (BUILD-PLAN, 2026-12-19) |
| D-012 | Driver location in the background | `geolocator` with a foreground service | Free. The paid package is the alternative if the field trial shows gaps | Approved (BUILD-PLAN, 2026-12-19) |
| D-013 | Notifications | SignalR, then FCM, then SMS | An offer does not depend on one outside service | Approved (BUILD-PLAN, 2026-12-19) |
| D-014 | Verification code | The interface `ISmsSender` and a local provider | The licensing rules ask for a Syrian number and SMS | Approved (BUILD-PLAN, 2026-12-19) |
| D-015 | Payment | The interface `IPaymentGateway`, cash first | A local gateway is added without a change of the trip logic | Approved (BUILD-PLAN, 2026-12-19) |
| D-016 | Deployment | Docker Compose on Linux | The containers can move between hosting providers | Approved (BUILD-PLAN, 2026-12-19) |
| D-017 | Rust | The team writes no Rust code | The load of the launch is far below the limits of .NET | Approved (BUILD-PLAN, 2026-12-19) |

## 2. Scope decisions

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-018 | Functional parity in three releases | The 35 features of the matrix are built in three releases: 17, 7 and 11 | The matrix is the reference for the acceptance | Approved (BUILD-PLAN, 2026-12-19) |
| D-019 | Outside parity | No fleet add-on, no direct payouts to drivers, no full list of gateways and languages | Separate product, employed drivers, and only what the company needs | Approved (BUILD-PLAN, 2026-12-19) |
| D-020 | Above parity | Automatic dispatch, employee drivers with the cash handover, and what the licensing rules require | Needed by this company | Approved (BUILD-PLAN, 2026-12-19) |
| D-021 | Original work | Original code, screens and identity. No source code, text or design of the reference product is used | Parity is about functions only | Approved (BUILD-PLAN, 2026-12-19) |

## 3. Decisions taken in PLAN-01

| ID | Subject | Decision | Where | Status |
| --- | --- | --- | --- | --- |
| D-022 | Identifiers | The families F, C, R, T, N, S, Q, D, RL, BR and AC, and the keys `cfg.`, `perm.` and `ntf.` | [README.md](README.md) | Proposed (PLAN-01) |
| D-023 | Interface conventions | Paths, errors, idempotency, pages, event envelope, versions | [spec/02-conventions.md](spec/02-conventions.md), Q-35 | Proposed (PLAN-01) |
| D-024 | Owner of the map services | Catalog. `SavedAddress` belongs to Identity | Q-01 | Proposed (PLAN-01) |
| D-025 | Owners of the missing entities | The table in Q-34 | Q-34 | Proposed (PLAN-01) |
| D-026 | Cancellation | Who, in which state, with which reasons, without a fee. A no-show goes through staff | [spec/05-trip-lifecycle.md](spec/05-trip-lifecycle.md), Q-02, Q-03, Q-04 | Proposed (PLAN-01) |
| D-027 | Help from staff | A supervisor can end a trip or confirm its cash for a driver without a phone | Q-33 | Proposed (PLAN-01) |
| D-028 | Fare | Zone price, one version for estimate and final fare, minimum first and rounding last | F-04, C-08, C-15, Q-05, Q-06, Q-42 | Proposed (PLAN-01) |
| D-029 | Trip code | 4 digits, confirmed in `Arrived`, never sent to the driver app | C-05, Q-32 | Proposed (PLAN-01) |
| D-030 | Dispatch | `Broadcast` at the launch, radius 2, 4 and 8 km, 10 minutes for the manual mode | C-02, Q-27, Q-28 | Proposed (PLAN-01) |
| D-031 | Cash | The driver confirms the amount. A missing amount is recorded and not expected from the driver | F-09, C-04, Q-30, Q-31 | Proposed (PLAN-01) |
| D-032 | Money of employed drivers | The whole fare belongs to the company. Tips belong to the driver | F-22, F-23, Q-07, Q-47 | Proposed (PLAN-01) |
| D-033 | Driver accounts | Only staff create them, with one device and one vehicle at a time | C-03, F-01, Q-26, Q-37, Q-40 | Proposed (PLAN-01) |
| D-034 | Complaint form | In both apps | F-13, Q-25 | Proposed (PLAN-01) |
| D-035 | Roles | Five roles and 60 permissions, with a role `Auditor` that can only read | [spec/04-roles-permissions.md](spec/04-roles-permissions.md) | Proposed (PLAN-01) |
| D-036 | Settings | 129 settings with defaults, and flags that are off for later releases. The detailed plans add the limits | [spec/06-settings.md](spec/06-settings.md), C-12 | Proposed (PLAN-01) |
| D-037 | Phone numbers | Visible to both parties only during the trip | [spec/04-roles-permissions.md](spec/04-roles-permissions.md), Q-36 | Proposed (PLAN-01) |
| D-038 | SMS | Only for the verification code and the trip code | C-16 | Proposed (PLAN-01) |
| D-039 | Time and digits | Damascus time, Western digits in both languages | [spec/02-conventions.md](spec/02-conventions.md), C-01 | Proposed (PLAN-01) |
| D-040 | Chat, SOS and sharing | Text only, staff read a chat only with a reason, an alert is acknowledged by a person, a link shows no rider data | F-29, F-30, F-31, Q-13, Q-56, Q-57 | Proposed (PLAN-01) |

## 4. Decisions taken in PLAN-02

| ID | Subject | Decision | Where | Status |
| --- | --- | --- | --- | --- |
| D-041 | Structure of the licensing file | Eleven Arabic files with fixed titles and sections, and an internal README that traces every section | [licensing/README.md](licensing/README.md), Q-66 | Proposed (PLAN-02) |
| D-042 | Markers of the licensing file | Two markers, word for word in the README: one for a blank of the company, one for a pending decision. A blank is never filled with a likely value | [licensing/README.md](licensing/README.md) | Proposed (PLAN-02) |
| D-043 | Statuses of the requirements table | «مصمَّم» when the design covers the whole requirement, «قرار معلّق» when the answer waits for a decision, a text or a statement, «غير ملبّى» when the design does not cover it | [licensing/09-requirements-table.ar.md](licensing/09-requirements-table.ar.md) | Proposed (PLAN-02) |
| D-044 | Stage of the licensing file | It stays a design-stage draft until PLAN-45 rewrites it from what was built | [licensing/README.md](licensing/README.md) | Proposed (PLAN-02) |

## 5. Decisions taken in PLAN-03

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-045 | Layout of the repository | One repository: `src/` and `tests/` for the server, `apps/` and `packages/` for Flutter, `tools/` for the pipeline | One change can touch the server and an app together, and one run tests both | Proposed (PLAN-03) |
| D-046 | Pin of the .NET SDK | `global.json` asks for 10.0.405 and rolls forward inside 10.0 only. `net10.0` is the only target | SDK 11 is also installed. An update of Visual Studio replaces the SDK of the 10.0 line, and the build goes on | Proposed (PLAN-03) |
| D-047 | Format of the solution | `Taxi.slnx` | The pinned SDK creates this format by default, and it is short and readable in a review | Proposed (PLAN-03) |
| D-048 | Packages of the server | Versions in `Directory.Packages.props`, lock files in the repository, restore in locked mode, and nuget.org as the only source in `nuget.config` | The same packages on every computer. The owner's computer has a second source, and central versions with two sources stop the restore | Proposed (PLAN-03) |
| D-049 | Tests of the server | xUnit v3 on the Microsoft Testing Platform. Every run passes under `ar-SA` and `en-US`, and a test proves that the culture is really used | Maintained, Apache 2.0, and `dotnet test` of .NET 10 runs it without an adapter. The template of the SDK still creates xUnit v2 | Proposed (PLAN-03) |
| D-050 | Architecture rules | ARCH-1 to ARCH-7 of PLAN-03 as tests: project files are read as XML, and types with ArchUnitNET. Mono.Cecil adds the types of catch clauses. A sample module breaks the rules on purpose | Both are maintained or stable, with a permissive license, and see the code inside methods. ArchUnitNET alone does not see a catch clause | Proposed (PLAN-03) |
| D-051 | Module contract | One public entry type per module, `IModule` with a name, services and endpoints, and one list in the host. Every other type is in `Domain`, `Application`, `Infrastructure` or `Api` | Nothing is found by scanning, so the list says what runs. A type outside the layers would escape ARCH-4 | Proposed (PLAN-03) |
| D-052 | Dart workspace | A pub workspace of two apps and three packages, with one lock file and one analysis file: `flutter_lints` with the strict modes of the analyzer | BUILD-PLAN names one shared package in one place and three in another. `flutter_lints` is the set of the Flutter team | Proposed (PLAN-03) |
| D-053 | Platforms and identifiers of the apps | Android only for now, with the provisional identifiers `dev.taxi.rider` and `dev.taxi.driver` | iOS waits for Q-14, the web version for PLAN-72, and the final identifiers for Q-43 and Q-70 | Proposed (PLAN-03) |
| D-054 | Flutter version | Written once, in the root `pubspec.yaml`. CI reads it there and clones that tag of the official repository | `flutter pub get` refuses another version on every computer, and no action of a third party is needed | Proposed (PLAN-03) |
| D-055 | Pipeline and CI | `tools/ci.py` holds the logic, and the CI file calls it: `spec`, `server`, `apps` and `secrets` on every request and on `main`, and `apk` on `main`. The secret scan is the gitleaks program, checked by its hash | The same run on Windows, on Linux and on another Git host. The program has the MIT license, and only its ready-made action asks for a paid one | Proposed (PLAN-03) |
| D-056 | Merge flow | One branch per plan, a request to `main`, green checks, then a merge commit on the host. No direct push to `main`, and no rewriting of pushed history | `main` always works, and every plan stays visible as one merge | Proposed (PLAN-03) |
| D-057 | Operational paths | Outside `/api/v1`. The first one is `/health` | They serve the operation and do not change with a version of the interface. See [spec/02-conventions.md](spec/02-conventions.md) | Proposed (PLAN-03) |
| D-058 | Git host | GitHub: the private repository `omardefdev/taxi` in the owner's account | The owner's other project is on GitHub, and he chose it for this one too | Decided by the owner (2026-12-22) |

## 6. Decisions taken in PLAN-04

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-059 | Base project for data | `Taxi.Persistence` holds what the `Infrastructure` of every module needs: conventions, migrations, outbox, inbox, dispatcher. ARCH-1, ARCH-2 and ARCH-5 changed for it, and ARCH-8 to ARCH-10 are new | `Taxi.Shared` stays free of EF Core, and no module writes the same database code again | Proposed (PLAN-04) |
| D-060 | Version of the database | PostgreSQL 18.7 with PostGIS 3.7.0, the image `postgis/postgis:18-3.7` pinned to its digest in `compose.dev.yaml`. The tests read the image from the same file | PostgreSQL 18 gets updates until November 2030, and the image has both in fixed versions. One line decides for computers and CI | Proposed (PLAN-04) |
| D-061 | Conventions of the database | Names in `snake_case` with EFCore.NamingConventions. Keys are UUID v7 made by the server. The row version is a `bigint` that the server raises, not `xmin`. A save without `await` is refused | The library is maintained and has the Apache 2.0 license. The number is the sequence of the events, and it survives a restore of a backup, which `xmin` does not | Proposed (PLAN-04) |
| D-062 | Migrations | One set per module with its own history table. `db/<schema>.sql` is written by the tool and compared in the pipeline. `Taxi.Host migrate` applies them, and the web process does so only in `Development`. The role `taxi_app` is no superuser | A reviewer reads SQL and not C#. Two servers that start together do not migrate against each other | Proposed (PLAN-04) |
| D-063 | Database of the tests | Testcontainers starts one container per run, and every test class gets its own database from a template | MIT license, and the same on a computer and in CI. A service of the CI host would not exist on a computer | Proposed (PLAN-04) |
| D-064 | Events | The contracts are in `Taxi.Shared`, the tables `outbox_events` and `inbox_events` in the schema of each module that needs them, and one dispatcher in `Taxi.Persistence`. It claims one event with a lock on its row, `FOR UPDATE SKIP LOCKED`, and skips an event whose key has an earlier one. 4 workers per module, a signal after the commit, and a look every second. A handler has 30 seconds. 12 attempts with pauses from 1 second, doubling up to 10 minutes, about 27 minutes together, then the event is parked. A handled event stays 7 days, a row of the inbox 30 days, a parked event until a person decides | An event is stored in the transaction of its change, which only a table of the same module allows. A crash ends the connection, and the database gives the event back at once. This replaces the place of the outbox in the first default of Q-34 | Proposed (PLAN-04) |
| D-065 | Handlers | A handler that writes is registered with the inbox: its writes and the note are one transaction. One that writes nothing is registered without | The author chooses with one word and writes no code for the second delivery | Proposed (PLAN-04) |
| D-066 | Errors | A module throws `AppException` with a code. One place in the host writes the problem document. `errors` maps a field to a list of `code` and `message`. The table of codes got `common.feature_disabled`, `common.method_not_allowed`, `common.payload_too_large`, `common.unsupported_media_type` and `common.unexpected_error` | No module can forget a part of the format, and nothing of the inside reaches an answer. No library for the validation: the rules are short, and the texts are in two languages | Proposed (PLAN-04) |
| D-067 | Request context | Every path under `/api/v1` needs the headers of the app, except the groups `/public` and `/webhooks`. A wrong header is a validation error that names it. The language is the best of `Accept-Language`, and else Arabic | A new endpoint is protected without a line of its own | Proposed (PLAN-04) |
| D-068 | Primitives and JSON | `Money` and `GeoPoint` refuse a value that the database could not hold. JSON is strict: a number as a text, a time without its zone or an unknown name is refused | A wrong value stops at the border and not in a report | Proposed (PLAN-04) |
| D-069 | Description of the interface | Microsoft.AspNetCore.OpenApi, OpenAPI 3.0. The file `api/openapi.v1.json` is compared by a test. The server shows the description only in `Development` | It is part of the framework. The generators for Dart support 3.0 best | Proposed (PLAN-04) |
| D-070 | Logs | The console logger of the framework with a formatter of our own: one JSON object per line. The line of the framework that holds the address with its query string is stopped in the formatter | No library is needed. A setting of the log can overrule a filter, but not the formatter | Proposed (PLAN-04) |
| D-071 | Settings | A module declares a setting in code: key, type, default, limits, and the app that receives it. The database holds only the values that a person changed, as text with the scope `global` or `platform:<name>`. Changes run one after the other. Every server keeps all values in memory and reads them again every 30 seconds, and at once after its own change | An app cannot receive a value that nobody declared for it. Reading again needs no second channel between the servers and is inside the minute of C-12 | Proposed (PLAN-04) |
| D-072 | A feature whose flag is off | 403 with `common.feature_disabled`, before anything of the endpoint runs. An endpoint gets the gate with `RequireFeature` | The app can tell it from a path that does not exist, and hide the feature | Proposed (PLAN-04) |

## 7. Decisions of the owner before PLAN-05

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-073 | Registration of drivers | A driver cannot register in the app. Staff create the account, and the driver signs in with the registered phone number | The drivers are employees. Closes Q-26 | Approved (owner, 2026-12-22) |
| D-074 | Session of the apps | A session lives for 30 days, and its token rotates. A rider can use several devices, a driver one | A long session saves SMS, and the rotation protects a lost phone. Closes Q-40 | Approved (owner, 2026-12-22) |

## 8. Pending decisions

One row per plan that needs an answer. The questions are in [spec/11-open-questions.md](spec/11-open-questions.md).

| Needed before | Questions | Owners | Status |
| --- | --- | --- | --- |
| PLAN-04 | Q-34, Q-35 | Team | Pending |
| PLAN-06 | Q-39 | Team | Pending |
| PLAN-07 | Q-14, Q-15, Q-43 | Company, Team | Pending |
| PLAN-09 | Q-45 | Company | Pending |
| PLAN-11 | Q-01 | Team | Pending |
| PLAN-14 | Q-12, Q-29, Q-37 | Company | Pending |
| PLAN-15 | Q-05, Q-06 | Company | Pending |
| PLAN-16 | Q-02, Q-03, Q-04, Q-33 | Company | Pending |
| PLAN-17 | Q-18, Q-59 | Team, Authority | Pending |
| PLAN-18 | Q-27, Q-28 | Company, Team | Pending |
| PLAN-19 | Q-20 | Authority | Pending |
| PLAN-20 | Q-08, Q-32 | Company | Pending |
| PLAN-21 | Q-42 | Company | Pending |
| PLAN-22 | Q-69 | Authority | Pending |
| PLAN-23 | Q-10 | Team | Pending |
| PLAN-25 | Q-36 | Company | Pending |
| PLAN-29 | Q-64 | Company | Pending |
| PLAN-30 | Q-30 | Company | Pending |
| PLAN-33 | Q-62 | Company | Pending |
| PLAN-35 | Q-31 | Company | Pending |
| PLAN-37 | Q-22 | Company | Pending |
| PLAN-38 | Q-09, Q-25, Q-41 | Company, Team | Pending |
| PLAN-39 | Q-44 | Company | Pending |
| PLAN-40 | Q-21, Q-38 | Team, Authority | Pending |
| PLAN-41 | Q-63, Q-67 | Team, Authority | Pending |
| PLAN-42 | Q-17, Q-19, Q-23, Q-68, Q-72 | Company, Team, Authority | Pending |
| PLAN-44 | Q-16, Q-70, Q-71 | Company, Team | Pending |
| PLAN-45 | Q-65, Q-66 | Authority | Pending |
| PLAN-47 | Q-46 | Company | Pending |
| PLAN-49 | Q-24 | Company | Pending |
| PLAN-52 | Q-47 | Company | Pending |
| PLAN-53 | Q-48 | Company | Pending |
| PLAN-54 | Q-49 | Company | Pending |
| PLAN-55 | Q-07 | Company | Pending |
| PLAN-60 | Q-50, Q-51 | Company, Team | Pending |
| PLAN-61 | Q-52 | Company | Pending |
| PLAN-62 | Q-53 | Company | Pending |
| PLAN-63 | Q-54 | Company | Pending |
| PLAN-64 | Q-11 | Company | Pending |
| PLAN-65 | Q-55 | Company | Pending |
| PLAN-66 | Q-13 | Team | Pending |
| PLAN-67 | Q-56 | Company | Pending |
| PLAN-68 | Q-57 | Company | Pending |
| PLAN-69 | Q-60 | Team | Pending |
| PLAN-70 | Q-61 | Company | Pending |
| PLAN-72 | Q-58 | Team | Pending |
