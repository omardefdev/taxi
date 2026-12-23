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

## 8. Decisions taken in PLAN-05

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-075 | Accounts | Two tables, `riders` and `drivers`. A number is unique in each of them, so one number can be both, and nothing joins the two. A rider begins as `Registering` with the first right code and is `Active` after the registration. A driver exists only when staff or the command `add-driver` created the account | The two have different states, different rules and later different data. One table would need a condition in every query | Proposed (PLAN-05) |
| D-076 | Signing key | One key of at least 32 random bytes as base64, in `Identity:SigningKeys:Current`. HKDF-SHA256 makes a key of its own from it for each use. `Identity:SigningKeys:Previous` is accepted as well while a key is changed, and nothing is written with it. In `Development` the server creates the key in the folder of the user. Elsewhere it does not start without one | The operation keeps one secret and not four, and a weakness of one use gives nothing for another. An hour with both keys is enough: an access token lives for 60 minutes at most and a code for 10, and a refresh token is found by its hash | Proposed (PLAN-05) |
| D-077 | Access token | A JWT with HMAC-SHA256, written and read with Microsoft.IdentityModel.JsonWebTokens. It holds the account, its kind, the session, the device and two times. No other algorithm is accepted | Only this server reads the token, so a pair of keys would bring nothing. The library is maintained by Microsoft and has the MIT license | Proposed (PLAN-05) |
| D-078 | Verification code | Made by the random generator of the system. Stored as HMAC-SHA256 with the key and the identifier of the row. A new code ends the one before it | Six digits are a million values. Without the key, whoever has the table could try them all in a second | Proposed (PLAN-05) |
| D-079 | Count of the messages | The rows of the codes are the count, in PostgreSQL. A lock on the number holds the count and the new code together. The limit is one per number, for both apps together. This changes one line of D-006, the code counters | The count and the code change in one transaction, so two requests at one moment cannot both pass. Redis has no other use before the realtime channel | Proposed (PLAN-05) |
| D-080 | Way of the SMS | The message is sent inside the request, after the row is stored, through `ISmsSender` of `Taxi.Shared`. It never goes through the outbox | The outbox would store the code as text | Proposed (PLAN-05) |
| D-081 | Refresh token | The session, 32 secret bytes and a mark of the server, as one text. Stored as SHA-256. Every use replaces it. The next token is made of the old one, of a random value in the row and of the key | A plain hash is enough for 256 random bits. The mark tells an old token from an invented one, so nobody ends the session of another person by guessing. The lost answer can be given again without a token in the database | Proposed (PLAN-05) |
| D-082 | Repeated refresh | The last refresh can be repeated for 60 seconds, from the same device, and gives the same tokens. Any other old token ends its session. The newest token from a wrong device is refused, and the session goes on | An app on a weak connection repeats within seconds. Two tokens of one session in two hands are a theft, and nobody can tell which hand is the right one | Proposed (PLAN-05) |
| D-083 | Way of the token and of the device identifier | The access token in `Authorization: Bearer`. The refresh token and `deviceId` in the body | The header is the standard, and the generated client knows it. A field of the body is part of the described interface and is checked like every field | Proposed (PLAN-05) |
| D-084 | Who is calling | Every path under `/api/v1` needs a session, except `/public`, `/webhooks` and `/auth`. `/rider` and `/driver` belong to their app by their path, and others with `ForRiders()` or `ForDrivers()`. Every request reads its session once, by its key | A new endpoint is protected without a line of its own. With the read, every server refuses an ended session at once, and not within 30 seconds. It costs one short query, and nothing has to be sent between the servers | Proposed (PLAN-05) |
| D-085 | Second device of a driver | The sign-in on a second device ends the first session. With an open trip both stay, and the older one ends at its next refresh after the trip | The driver can finish the trip. The refresh comes within 15 minutes, so nothing has to listen for the end of a trip | Proposed (PLAN-05) |
| D-086 | New error codes | `identity.driver_not_registered` 403, `identity.driver_exists` 409, `identity.code_expired` 409, `identity.code_wrong` 422 with `attemptsLeft` | The app decides by the code: another number, a new code, or another try. An ended, a replaced and a used code have one answer, because the user does the same in each case | Proposed (PLAN-05) |
| D-087 | Settings of the sign-in | Both apps receive `cfg.auth.phone_prefix` and `cfg.auth.otp_length`, and no other one. The limits are in [06-settings.md](spec/06-settings.md). The prefix always begins with `+963` | The first screen checks the number and shows the fields of the code. The other values tell a stranger how often he can try | Proposed (PLAN-05) |
| D-088 | Test provider of SMS | It keeps the last 50 messages in memory. `/dev/sms` shows time, number, kind and text, in `Development` only. `Production` does not start with it | Enough for an afternoon of one developer, and never a list that grows | Proposed (PLAN-05) |
| D-089 | Wait for a new code | The answer says 0 seconds while the number may receive another message, and else the seconds until the oldest message leaves the window | The app shows a new code as possible exactly when the server gives one. A pause between two codes would be a new rule, and F-01 has none | Proposed (PLAN-05) |
| D-090 | Pinned library | `Microsoft.Bcl.Cryptography` 10.0.16 is named directly in the module Identity | The JWT library asks for 10.0.2, which has a known vulnerability. The line can go when the library asks for a newer one | Proposed (PLAN-05) |

## 9. Decisions taken in PLAN-06

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-091 | Accounts of staff | `staff_accounts` has the user name, the name, the language, the state and the roles. The hash of the password, the secret of the second step, the recovery codes and the failed attempts are in a table of their own, `staff_credentials`. A user name has 3 to 32 Latin letters, digits, dots, hyphens and underscores, is unique without regard to case, and never changes | Whoever reads accounts for a list never loads a secret. A name that can be typed on every keyboard cannot look like another one | Proposed (PLAN-06) |
| D-092 | Roles and permissions | The permissions are a list in the code, compared with [04-roles-permissions.md](spec/04-roles-permissions.md) by a test. A role keeps its permissions as a list of names. A migration writes the five initial roles once, and later versions never overwrite them. `SystemAdmin` holds every permission by itself and does not change. `Auditor` can only receive permissions that read. A role that somebody holds cannot be deleted | The rule of F-17: a new permission belongs to the administrator at once. The company changes the other roles, and an update must not undo that | Proposed (PLAN-06) |
| D-093 | Own access and the last administrator | Nobody changes the own roles, and nobody disables or resets the own account. An administrator who can sign in always remains. One lock of the database puts these changes in a row | Without the lock two administrators could disable each other in one moment. A mistake would close the panel for good | Proposed (PLAN-06) |
| D-094 | Parts of ASP.NET Core Identity | Used as they are: `UserManager` with the hash of the password, the code of the authenticator app, and the making and use of the recovery codes. Own code: the store on the tables above, the lock, and the check of a new password | The lock of the library reads the clock of the computer and takes its limits once at the start. Its store keeps the secret of the second step and the recovery codes as plain text. The arithmetic stays with the library | Proposed (PLAN-06) |
| D-095 | Lock and idle time | Both read their settings at each use: the lock at each failure, and the idle time at each request. The table keeps the number of failures and the end of the lock, and for a session the time of its last request. So the next failure and the next request follow a changed setting, and a lock that has begun keeps its end. Attempts during a lock do not count. Before a lock, only a complete sign-in begins the count again | PLAN-06 asks for the values of that moment, and the library reads them once at the start. If attempts during a lock counted, a stranger could make it last for ever. If the right password alone began the count again, whoever knows it could try codes without an end | Proposed (PLAN-06) |
| D-096 | Answer of a wrong sign-in | One page and one status for an unknown name, a wrong password, a disabled, an unfinished and a locked account. The server computes a hash in every case. The lock has no message of its own: the general one says that repeated wrong attempts lock an account. The audit log has the true reason | A stranger learns neither from the text nor from the time whether an account exists. The staff member still learns what may have happened | Proposed (PLAN-06) |
| D-097 | Common passwords | The 10,000 most frequent passwords of 12 characters or more, from the list `xato-net-10-million-passwords-1000000` of SecLists (MIT license), 140 KB, in the server. Compared without regard to case. There is no rule about digits and signs | A shorter one is refused by its length, so the list has none. Rules about signs lead to passwords that are easy to guess, and NIST SP 800-63B advises against them | Proposed (PLAN-06) |
| D-098 | Setup link | The account and 32 random bytes in one text of 64 characters. The database has only its SHA-256. A new one ends the one before it. The secret of the second step appears only in the answer to the first form, as a QR picture and as text to type. The recovery codes appear once, in the answer to the last form | A program that follows links sees nothing and changes nothing. A phone that cannot scan is no obstacle | Proposed (PLAN-06) |
| D-099 | QR picture | `Net.Codecrete.QrCodeGenerator` 3.2.1, drawn as SVG inside the page | MIT license, no dependency, maintained. `QRCoder` brings `System.Drawing.Common`. A picture in the page needs no second request that would carry the secret | Proposed (PLAN-06) |
| D-100 | Keys of the panel | The Data Protection of ASP.NET Core with its keys in `identity.panel_keys`, encrypted with AES-256-GCM. The key for that comes with HKDF from `Identity:PanelKeys:Current`, at least 32 random bytes as base64. `Identity:PanelKeys:Previous` is accepted as well, and a server at its start writes the entries again with the current key. A wrong key is an error, and never the reason for a new set of keys. The steps of a change are in the [guide](dev/README.md) | Every server has the same keys, and a restart loses none. The key is another one than the signing key of D-076, whose change must cost nothing. A server that made new keys by itself would lose every second step without a word | Proposed (PLAN-06) |
| D-101 | Session of the panel | A row in `staff_sessions`. The cookie holds only its identifier, encrypted. Every request reads the row, the account and the roles, and writes the time of the request. A change of the password, a reset or a disabled account ends the sessions in the same transaction | A changed role is valid at the next request, and an ended session is refused by every server at once. It costs two short queries, and the panel has few users | Proposed (PLAN-06) |
| D-102 | Cookies of the panel | `taxi-panel` for the session, `taxi-panel-step` between two forms for 10 minutes at most, `taxi-panel-form` against forged requests, `taxi-panel-language`. All with the path `/admin`, `HttpOnly`, `Secure` and `SameSite=Strict`. The session ends with the browser. The prefix `__Host-` is not used | `Strict`, because no other site links into the panel. The prefix demands the path `/`, and then the cookie would travel to `/api` too | Proposed (PLAN-06) |
| D-103 | Pages in the module Admin | MVC with compiled Razor views in `Taxi.Modules.Admin`, in its layer `Api`. One folder per module whose work the pages show, which is also the area. One layout, one style file, and no script. The work is behind interfaces of `Taxi.Shared` | One module knows the layout, the texts and the check of the permission. ARCH-4 did not have to change, because the classes of the views have a namespace that is no layer | Proposed (PLAN-06) |
| D-104 | Texts of the panel | Two resx files, `PanelTexts.ar.resx` and `PanelTexts.en.resx`, and one list of names in the code. A missing text is an error, and never the text of the other language. A test compares the three | The usual way of .NET shows the default language when a text is missing, and nobody notices | Proposed (PLAN-06) |
| D-105 | Language of the panel | The account of the signed-in staff member, else the cookie of the switch, else Arabic. The switch stores the choice in both. The language of the browser is not asked | BUILD-PLAN makes Arabic the default, and a browser that was installed in English says nothing about its user | Proposed (PLAN-06) |
| D-106 | Permission of a page | The mark `[NeedsPermission]` on a page or an action. The pages without one are in two short lists in `PanelRules`. One step of the host checks the session, the token against forged requests and the permission, before the page runs. Whatever names nothing stays closed. The service that does the work checks again | The policies of ASP.NET Core are open when somebody forgets them. A refusal is one line in the audit log, wherever it happens | Proposed (PLAN-06) |
| D-107 | ARCH-11 and ARCH-12 | ARCH-11: every page of the panel names an existing permission or is in one of the two lists. ARCH-12: every page and action names its HTTP method, and nothing switches the check of the token off for a `POST`. Both read the running server | A forgotten permission is found by the pipeline and not by a visitor | Proposed (PLAN-06) |
| D-108 | Way of an audit record | `IAuditLog.Record` stores an event `<module>.audit.recorded.v1` in the outbox of the module that makes the change, with the same save. The module Support writes it into `support.audit_entries`. Every record has an ordering key of its own. The entry keeps the time of the change and not of its writing | This is the form of C-14 BR-2: the change and its record exist together or not at all, and no module writes into the schema of another one. A record that waits holds up no other one | Proposed (PLAN-06) |
| D-109 | Entries never change | A trigger refuses `UPDATE`, `DELETE` and `TRUNCATE` on the table of the log, and the role of the server gives up these rights on it. As the owner of the table this role could still take both back, see `Q-78` | Code of the server cannot break the rule by mistake, and a test sees the refusal | Proposed (PLAN-06) |
| D-110 | Content of an audit entry | The actor, the action, the kind and the identifier of the record, the changed fields with both values, the network address and the trace. A field is plain, a phone number, or hidden. A failed sign-in with an unknown name keeps no name, because people type passwords into that field. A changed setting is recorded by the service that changes it, with its author | A reader without `perm.identity.contact.view` can get phone numbers masked later. A secret has no form in which it could be stored | Proposed (PLAN-06) |
| D-111 | Limits of three settings | The allowed values are in [06-settings.md](spec/06-settings.md): 3 to 10 attempts, 5 to 1440 minutes of a lock, 5 to 120 minutes without a request | Fewer than 3 attempts lock honest people out, and more than 10 invite guessing. F-17 asks that a session without action ends, so the setting cannot switch it off | Proposed (PLAN-06) |
| D-112 | Command `add-staff` | `add-staff <user name> <role>[,<role>] <name>` creates an account in every environment and prints the setup link once. In `Development` it prints the whole address, elsewhere only the path, which its reader puts behind the address of the panel. The entries in the audit log name the system | It brings the first administrator, and the administration back when nobody can sign in. Whoever may run it has the database already. The server does not know its public address before PLAN-42 | Proposed (PLAN-06) |
| D-113 | New error codes of staff | `common.form_expired` 400, `identity.own_account` 403, and with 409 `identity.staff_exists`, `identity.role_exists`, `identity.role_in_use`, `identity.role_fixed`, `identity.role_read_only`, `identity.last_administrator` and `identity.setup_not_needed` | The pages of PLAN-34 show each one with its own text. A wrong sign-in has no code, because its page has one general text | Proposed (PLAN-06) |

## 10. Decisions taken in PLAN-07

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-114 | Client of the interface | `tools/client.py` of this repository writes it from `api/openapi.v1.json`: one method per operation, one type per schema. It is committed, and the stage `apps` compares it | The tool needs only Python and the formatter of Dart. `swagger_parser` 2.5.0 was tried: its result had 445 findings of the analysis, and it cannot say which operation needs a session | Proposed (PLAN-07) |
| D-115 | State, navigation and network of the apps | `flutter_riverpod` 3.5.0, `go_router` 18.2.1 and `dio` 5.11.1. The providers are written by hand, without generated code. A provider never repeats a request by itself | BUILD-PLAN names the three and leaves the form open. The few providers of the apps need no generator. The base of the network knows what may be repeated | Proposed (PLAN-07) |
| D-116 | Components of Material | From the package `material_ui`, not from `package:flutter/material.dart` | The pinned Flutter marks the old library as deprecated, and its own templates use the package | Proposed (PLAN-07) |
| D-117 | Stores of the phone | `flutter_secure_storage` 11.2.0 for the tokens and the device identifier, `shared_preferences` 2.5.6 for the rest. Both are behind an interface of `taxi_core`, with a closed list of keys | The first keeps its key in the key store of the phone. The second has an interface without a cache of its own, so the service of PLAN-09 reads the same values. What cannot be read counts as not there | Proposed (PLAN-07) |
| D-118 | Version and links of an app | `package_info_plus` 10.2.2 gives the installed version. `url_launcher` 6.3.3 opens the dialer and the browser | The version is the one that Android knows, and cannot differ from a number in the code. The dialer needs no permission | Proposed (PLAN-07) |
| D-119 | Font of the apps | IBM Plex Sans Arabic 1.005, regular and semi-bold, inside `taxi_ui`, from `github.com/IBM/plex`, licence OFL-1.1 | One family has Arabic and Latin letters of one design. The licence allows it in an app, and the list of licences of both apps names it | Proposed (PLAN-07) |
| D-120 | Neutral theme | One light theme of Material, from one blue-grey seed colour. Every colour, text style, distance and size is in `packages/ui/lib/src/theme/` | The brand of `Q-43` replaces one folder and no screen | Proposed (PLAN-07) |
| D-121 | Shared screens | The screens of the sign-in, the blocked account, the update and the temporary home are in `taxi_ui`. An app gives its parts in one object, `AppParts`: the first screen, the registration, the home and the screens behind it. The driver app gives no registration. One function without side effects decides from the state which place can be reached | Both apps sign in the same way, and a repair reaches both. No button and no address leads around the state | Proposed (PLAN-07) |
| D-122 | Texts of the apps | One pair of ARB files in `taxi_ui` for both apps, Arabic as the template. `flutter gen-l10n` makes the class, which is committed and compared. The stage `apps` fails on a missing key and names it | Both apps share most words. The generator of Flutter alone shows the other language when a text is missing, and nobody notices | Proposed (PLAN-07) |
| D-123 | Rules APP-1 to APP-5 | APP-1 which package a member may name, APP-2 no fixed side, APP-3 no text in the code, APP-4 no colour and no text style outside the theme, APP-5 one place that writes to the log. `tools/app_rules.py` reads the sources in the stage `apps`. Two exceptions: the credit line of the map in `taxi_maps` for APP-3, and one file that Flutter writes for APP-5 | A rule that nobody checks is forgotten with the third screen. The licence of the map data fixes the words of its credit line | Proposed (PLAN-07) |
| D-124 | Digits and direction of a number | No format of a language touches a number: the apps write Western digits themselves. A phone number and an address stand between the signs U+2066 and U+2069 inside a text. Input takes Western, Arabic-Indic and Persian digits | The formats for Arabic change their digits with the region. Without the two signs the plus of a number jumps to its other end | Proposed (PLAN-07) |
| D-125 | Address of the server in a build | The build value `TAXI_SERVER_URL`. A debug build without it uses `http://10.0.2.2:5135`, the computer of the developer as the emulator sees it. Every other build needs an address with `https://`, or shows what is missing | Dart has its own network code and does not follow the setting of Android for connections without TLS, so the app checks the address itself | Proposed (PLAN-07) |
| D-126 | Time limits and repeats | 10 seconds to connect, 15 to send, 20 to wait for the answer. A `GET` without an answer is repeated after 0.5 and after 1.5 seconds. A refresh inside of it is not repeated | Long enough for a weak mobile network, and short enough that a person still waits. A second refresh with the same token could come too late (D-082) | Proposed (PLAN-07) |
| D-127 | Check of the built apps | `apps/permissions.json` has every permission of each app with its reason. `tools/apk_check.py` compares it in the stage `apk` with the debug APK, which `aapt2` reads, and with the merged manifest of the release. It checks `minSdk`, the names, the backup, TLS and debugging too | A package can bring a permission along without a word. The manifest of the release comes from the same build and needs no release build | Proposed (PLAN-07) |
| D-128 | Backup of the apps | Off: `allowBackup` and `fullBackupContent` are false, and `dataExtractionRules` excludes everything from the cloud and from the copy to a new phone | Since Android 12 the first setting alone does not close the copy from phone to phone on every phone | Proposed (PLAN-07) |
| D-129 | Log of an app | A line has a closed form: the operation, the status, the time, the error code and the trace, or the name of an event. A failure that nobody expected is written with its type and place, and without its message. The tests of both apps search the log and the stores for every secret | A message of an exception may repeat what a person typed. A log without free text cannot leak | Proposed (PLAN-07) |
| D-130 | Tests of the apps | A server that the test plays stands below `dio`, so that the whole app runs above it. It is in `taxi_core/testing.dart`, and the whole played app in `taxi_ui/testing.dart`. No app may import either. `tools/live_trial.py` runs the same code against a real server with a database of its own, and `tools/pictures.py` writes a picture of every screen | Both apps and all packages share one played server. A test compares its words with the sources of the real one | Proposed (PLAN-07) |
| D-131 | Registration in PLAN-07 | The screen with the name is in this plan. PLAN-22 adds the terms and the deletion of the account to it | The roadmap puts the registration into PLAN-22. Without the name a new rider could not reach the home, and no plan before PLAN-22 could be tried with a new account | Proposed (PLAN-07) |
| D-132 | Whose language | The account holds the language. A choice before the sign-in goes to the account after it, a choice while signed in at once, and without a choice the app takes the language of the account. The phone keeps a copy. A sign-out forgets a choice that was not sent | The SMS and the notifications of the server need the language too. The next person on the same phone has an account with a language of its own | Proposed (PLAN-07) |

## 11. Decisions taken in PLAN-08

| ID | Subject | Decision | Reason | Status |
| --- | --- | --- | --- | --- |
| D-133 | Direction and way of the channel | The channel goes from the server to a client only, and no hub has a method that a client calls. WebSockets only: one `GET` opens a connection, and the address of the negotiation does not exist | An app acts through REST, where every check is. A second way would need the sticky sessions of a proxy, and the fallback through REST exists already | Proposed (PLAN-08) |
| D-134 | Path of the AdminHub | `/admin/hub` in place of `/hubs/admin`. This changes one line of the [conventions](spec/02-conventions.md) | The cookie of the panel travels only to `/admin` (D-102), and a wider cookie would reach the interface of the apps | Proposed (PLAN-08) |
| D-135 | Caller of a hub | A hub is an endpoint, and the steps of the host check its caller: the token of an app in the header `Authorization`, or the session of the panel. A token in the address is not read. A refusal is the answer of a path, and an account that was blocked gets `identity.account_blocked` on every path. The AdminHub also compares the site that starts the connection with its own scheme and host | One place decides who a caller is. `signalr_netcore` puts the token into the header, so no address and no log of a proxy can hold it | Proposed (PLAN-08) |
| D-136 | Life of a connection | A connection lives as long as its session. Each server keeps a list of its connections. It closes them at once when it handles the event `SessionEnded`, and looks at all their sessions every 10 seconds, for an end that another server saw, an idle or disabled account and a changed permission. At most 3 connections of a session in an app and 10 in the panel | An access token of 15 minutes would cut every connection four times in an hour. The look needs one query for the apps and one for the panel, however many connections there are, and 10 seconds stay far inside the 30 of the plan. An app needs one connection, and the others are the rest of a change of the network | Proposed (PLAN-08) |
| D-137 | Dead connections | Both sides send a sign of life every 5 seconds and end the connection after 15 seconds of silence. A message of a client has at most 256 bytes | A phone that changes its network gets no word of the end. A change can be late by 15 seconds in this one case, before the fallback begins. A client only sends the greeting and the signs of life | Proposed (PLAN-08) |
| D-138 | Sending on the channel | `IRealtimeSender` with a receiver, a subject and an event. `SendWithChange` stores `<module>.realtime_message.sent.v1` in the outbox of the module, and Messaging delivers it. `SendNowAsync` stores nothing. An event says whether it holds a secret, and then the first way refuses it | A module knows neither SignalR nor Messaging, as with the audit log (D-108). The refusal does not depend on anybody remembering the rule | Proposed (PLAN-08) |
| D-139 | Receivers in the panel | A connection of staff joins one group for each permission it has at that moment. When the permissions change, the connection closes, and the page opens another one | Nobody has to know which roles hold a permission. A list that changes under an open connection could miss a change | Proposed (PLAN-08) |
| D-140 | The channel is no activity | Opening or keeping a connection of the panel does not move the idle time of the session, and the end of the session closes it | A page that stays open would keep a session for ever, and F-17 asks for its end (`Q-76`) | Proposed (PLAN-08) |
| D-141 | One server until Redis | A message reaches the connections of the server that delivers it. The sending already names groups and no connection, as the distribution over Redis needs | The launch has one server of the application. `Q-85` decides when Redis joins | Proposed (PLAN-08) |
| D-142 | Description of the events | `api/realtime.v1.json`: the hubs, the times, the envelope, and each event with its version, its hubs and the schema of its data. `tools/api.py` writes both descriptions, and `tools/client.py` writes the Dart types of both. The stages `server` and `apps` compare them | OpenAPI has no form for a hub. The schemas have the form of the other description, so one tool reads both | Proposed (PLAN-08) |
| D-143 | ARCH-13 | Only `Messaging` and the host use a type of SignalR. The test reads the types that the built assemblies name, also inside the methods. In the apps, APP-1 allows `signalr_netcore` in `taxi_core` only | The next module would otherwise send through a hub of its own, past the outbox and the rule for secrets | Proposed (PLAN-08) |
| D-144 | SignalR in the apps | `signalr_netcore` 1.4.4, MIT, as D-004 says. One file names it. It gets no logger, and its own reconnection is off | It passed the tests and the live trial with the pinned Flutter, and brings no plugin and no permission. It has no verified publisher and its last release is of 2025-09-05, so it stays easy to replace. Its reconnection ends after four attempts, and its logger writes addresses | Proposed (PLAN-08) |
| D-145 | Reconnection of an app | Pauses of 1, 2, 4, 8, 16 and then 30 seconds, each shortened by up to a half at random. They begin again after a connection that heard a sign of life. An attempt ends after 10 seconds. After `401` one renewal of the token, and after another refusal a request through REST and then no attempt before the session changes | The phones do not all come back in the same second. The live trial showed that a longer condition for the short pauses keeps a phone away after the server was back | Proposed (PLAN-08) |
| D-146 | A live value | `TaxiCore.live(read:, sequenceOf:, change:)` gives a `LiveValue` with the newest value and the last failure. An event is unrelated, says the whole change, or makes the app read again. It reads at every interval while the channel is not connected, counted from the start of the last reading | The five rules of the fallback stand and are tested once, and a screen gives only what is its own. A slow answer does not add to the interval, so N-08 holds with the largest one | Proposed (PLAN-08) |
| D-147 | Command `send-test-event` | `send-test-event rider\|driver <phone number> [<note>]` stores `ChannelTested` in the outbox of Messaging, and the running server delivers it. Refused in `Production` | It goes the whole way of a message with a change. In `Production` nobody has a reason to send to a person by hand | Proposed (PLAN-08) |
| D-148 | Notice of the lost channel | It appears 5 seconds after the loss and goes by itself. It has no button. An app closes its channel when it is hidden, and not when it only loses the focus | Every phone has a short loss now and then, and nobody can do anything about it. A question of the phone, for example about the location, takes the focus for a moment | Proposed (PLAN-08) |

## 12. Pending decisions

One row per plan that needs an answer. The questions are in [spec/11-open-questions.md](spec/11-open-questions.md).

| Needed before | Questions | Owners | Status |
| --- | --- | --- | --- |
| PLAN-04 | Q-34, Q-35 | Team | Pending |
| PLAN-06 | Q-39 | Team | Pending |
| PLAN-07 | Q-14, Q-15, Q-43 | Company, Team | Pending |
| PLAN-09 | Q-45 | Company | Pending |
| PLAN-11 | Q-01 | Team | Pending |
| PLAN-13 | Q-73, Q-74, Q-83, Q-86 | Team | Pending |
| PLAN-14 | Q-12, Q-29, Q-37 | Company | Pending |
| PLAN-15 | Q-05, Q-06 | Company | Pending |
| PLAN-16 | Q-02, Q-03, Q-04, Q-33 | Company | Pending |
| PLAN-17 | Q-18, Q-59, Q-85 | Team, Authority | Pending |
| PLAN-18 | Q-27, Q-28 | Company, Team | Pending |
| PLAN-19 | Q-20 | Authority | Pending |
| PLAN-20 | Q-08, Q-32 | Company | Pending |
| PLAN-21 | Q-42 | Company | Pending |
| PLAN-22 | Q-69 | Authority | Pending |
| PLAN-23 | Q-10 | Team | Pending |
| PLAN-25 | Q-36 | Company | Pending |
| PLAN-29 | Q-64 | Company | Pending |
| PLAN-30 | Q-30 | Company | Pending |
| PLAN-31 | Q-76 | Team | Pending |
| PLAN-33 | Q-62 | Company | Pending |
| PLAN-34 | Q-77, Q-81 | Team | Pending |
| PLAN-35 | Q-31 | Company | Pending |
| PLAN-37 | Q-22 | Company | Pending |
| PLAN-38 | Q-09, Q-25, Q-41 | Company, Team | Pending |
| PLAN-39 | Q-44 | Company | Pending |
| PLAN-40 | Q-21, Q-38 | Team, Authority | Pending |
| PLAN-41 | Q-63, Q-67, Q-78, Q-80, Q-84 | Team, Authority | Pending |
| PLAN-42 | Q-17, Q-19, Q-23, Q-68, Q-72, Q-75, Q-79 | Company, Team, Authority | Pending |
| PLAN-44 | Q-16, Q-70, Q-71 | Company, Team | Pending |
| PLAN-45 | Q-65, Q-66, Q-82 | Authority | Pending |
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
