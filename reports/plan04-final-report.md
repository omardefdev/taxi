# PLAN-04 — Final report

## 1. Summary

1. The server has its base: a database with one schema per module, events that survive a crash, one error format in two languages, and logs without personal data.
2. One real slice uses all of it: the settings and feature flags of C-12, with `GET /api/v1/public/app-config`, the minimum version of an app, and the gate of a feature.
3. The interface is described in `api/openapi.v1.json`, and the database in `db/admin.sql`. The pipeline refuses a change of either that is not committed.
4. 26 violations of rules and checks were tried in copies, and each one was seen to fail.
5. This report is part of the request, so it is older than the merge. AC-04-o and AC-04-r are marked for that reason.

## 2. What exists

| What | Count |
| --- | --- |
| Source projects | 12: `Taxi.Persistence` is new |
| Tables | 3 in the schema `admin`: `settings`, `outbox_events`, `inbox_events`, beside the history of the migrations |
| Paths | `GET /api/v1/public/app-config`. Operational: `/health`, `/health/ready` |
| Declared settings | 27: 8 of the apps and 19 flags |
| Error codes | 14 with `common.` |
| Server tests | 357 under `ar-SA` and again under `en-US`: 55 unit, 197 integration, 105 architecture. Before: 75 |
| Decisions, questions | 14 (D-059 to D-072), 1 (Q-72) |

## 3. Acceptance criteria of PLAN-04

| ID | Result | Evidence |
| --- | --- | --- |
| AC-04-a | Pass, after a stop | Docker did not run, and the owner said to start it. The three stages passed before the first change, started as three commands and not as one `ci.py all`. Progress log, P-0 |
| AC-04-b | Pass | `3a7c4a5`. `git diff 3a7c4a5 -- docs/plans docs/reference docs/client docs/licensing` is empty |
| AC-04-c | Pass | `ARCH_1_…` to `ARCH_10_…`. Section 5 |
| AC-04-d | Pass | `BootstrapTests`, with `The_application_role_is_no_superuser_…` and `The_script_prepares_an_empty_database_and_runs_twice_without_harm`. `The_distance_of_two_known_places_is_right_in_metres` |
| AC-04-e | Pass | `The_command_migrate_creates_the_schemas_and_a_second_run_changes_nothing`, `The_web_process_migrates_by_itself_only_in_development`. `tools/db.py check` in the stage `server` |
| AC-04-f | Pass | `A_transaction_that_fails_after_the_event_was_written_leaves_neither`, `A_change_that_the_database_refuses_leaves_no_event` |
| AC-04-g | Pass | Section 4 |
| AC-04-h | Pass | `A_code_is_a_problem_document_in_the_language_of_the_request` for 14 codes in 2 languages, `A_failure_that_nobody_expected_shows_nothing_of_the_inside`, `The_common_codes_are_exactly_those_of_the_conventions` |
| AC-04-i | Pass | `RequestContextTests`, `An_app_below_the_minimum_is_refused_on_the_paths_of_the_apps` |
| AC-04-j | Pass | `JsonTests`, `PrimitiveTests`, `Money_and_a_place_have_the_exact_types_of_the_build_plan`, `Money_and_a_place_come_back_as_they_were_stored` |
| AC-04-k | Pass | `The_file_in_the_repository_is_what_the_server_describes`, `The_description_holds_the_errors_the_headers_and_the_settings_of_the_app` |
| AC-04-l | Pass | `LogTests`, with `A_phone_number_in_the_query_string_is_in_no_line`. `MaskingTests` |
| AC-04-m | Pass | `SettingDeclarationTests`, `SettingTests`: AC-2, AC-4, AC-6 and AC-8 of C-12 on the side of the server |
| AC-04-n | Pass | `Health_answers_200_with_its_body`, `Ready_answers_200_with_the_database`, `Ready_answers_503_without_the_database` |
| AC-04-o | Pass on the computer and in the first run. Last commit: on the page of the request | `ci.py all`: exit code 0 on Windows 11. Section 6 |
| AC-04-p | Pass | Checker 24 of 24, job `spec` |
| AC-04-q | Pass | Job `secrets`. Section 9 |
| AC-04-r | After this commit | The merge is on the page of the request, the run on `main` on the page of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. The guarantees of the events

| Guarantee | Test |
| --- | --- |
| Nothing is lost | `An_event_that_a_stopped_server_did_not_finish_is_delivered_after_the_restart`, `A_crash_between_the_handler_and_its_mark_delivers_the_event_again_and_changes_nothing` |
| At least once | `An_event_that_comes_twice_changes_something_only_once`, `A_handler_that_fails_after_its_write_leaves_no_row_and_no_note` |
| Order per key | `Events_of_one_key_are_handled_in_the_order_of_their_sequence` |
| No blocking | `A_failing_event_is_tried_again_with_a_growing_pause_then_parked_and_holds_back_only_its_key` |
| Fast | `An_event_is_handled_within_two_seconds_of_its_commit`, `An_event_of_another_server_is_handled_within_two_seconds_too` |
| Two instances | `Two_servers_on_one_database_share_the_events_and_keep_the_order_of_each_key` |

## 5. Rules and checks that were seen to fail

Each violation was alone in a copy outside the repository.

| Rule or check | What was tried |
| --- | --- |
| ARCH-1, ARCH-2, ARCH-5 | A module references a module. `Taxi.Persistence` references another project. A project references the host. `Domain` uses `Taxi.Persistence` |
| ARCH-8 | `Application` uses `DbContext`. `Api` uses `Taxi.Persistence` |
| ARCH-9 | A second context. A table in another schema. A context with the name of another module. A registration for another module |
| ARCH-10 | `DateTimeOffset.UtcNow`. `Guid.CreateVersion7()` without a time. `TimeProvider.System` a second time |
| Error codes against the conventions | A code only in the file. A code only in the server |
| Settings against the settings file | Another default. Other limits. A new flag |
| `api/openapi.v1.json` | A changed line. A new property in the server |
| `db/admin.sql` | A changed line. A new column without a migration |
| Events, not asked for | No order, no lock, no inbox, no look without a signal. The test with two servers did not see the missing lock at first. It was changed and sees it now |

## 6. Request and CI

- Request: <https://github.com/omardefdev/taxi/pull/2>
- First run: <https://github.com/omardefdev/taxi/actions/runs/51161673340>

| Job | State in the first run | Time |
| --- | --- | --- |
| `spec` | Green | 6 s |
| `server` | Green, 357 tests under each culture | 185 s |
| `apps` | Green | 69 s |
| `secrets` | Green | 9 s |
| `apk` | Skipped, it runs on `main` only | |

| Time | Before | After |
| --- | --- | --- |
| Stage `server` on this computer | 26 s, at the same time as the two other stages | 59 s, alone |
| `ci.py all` on this computer | 73 s | 81 s |
| Job `server` in CI | 60 s on the request of PLAN-03, 73 s on `main` | 185 s |

The 185 s in CI: 27 s for the setup and its end, 11 s for the restore, 26 s for the build, 46 s for the format and the database scripts, 45 s and 34 s for the tests.

## 7. Versions

- Database: PostgreSQL 18.7 with PostGIS 3.7.0, `postgis/postgis:18-3.7@sha256:5444531ee802df86c55f9c9b36f95b1c56b99768278c48105e9e927fe8359a7a`.
- Packages of the server: EF Core 10.0.16, Npgsql for EF Core 10.0.4 with NetTopologySuite, EFCore.NamingConventions 10.0.1, Microsoft.AspNetCore.OpenApi 10.0.16.
- Packages of the tests: Testcontainers.PostgreSql 4.17.0. The others are as before.
- Tool of the repository: `dotnet-ef` 10.0.16, in `dotnet-tools.json`.

## 8. Choices of PLAN-04 section 7, and where section 3 was left

1. Database image: the versions above, pinned to the digest (D-060).
2. Names with EFCore.NamingConventions. The row version is a `bigint` that the server raises (D-061).
3. Testcontainers, one container per run and one database per test class (D-063).
4. Microsoft.AspNetCore.OpenApi, OpenAPI 3.0 (D-069).
5. The console logger of the framework with a formatter of our own (D-070).
6. Validation by hand with `Validation`. `errors` maps a field to a list of `code` and `message` (D-066).
7. Dispatcher: a lock on the row, 4 workers per module, a look every second, 30 seconds per handler, 12 attempts from 1 second to 10 minutes, about 27 minutes together. Handled events stay 7 days, the inbox 30 days (D-064).
8. Every server reads the settings again every 30 seconds (D-071).
9. A feature that is off: 403 with `common.feature_disabled` (D-072).

Section 3 was not left. Two points go further than it says: a server without a connection string does not start, and the headers of the app are needed on every path under `/api/v1` except `/public` and `/webhooks`.

## 9. Development credentials

Only `compose.dev.yaml` and `src/Taxi.Host/appsettings.Development.json`, both marked. They open the local container on `127.0.0.1:5442` and nothing else. The password of the test container is a constant in `tests/Taxi.IntegrationTests/Support/PostgresServer.cs` and lives as long as the run.

## 10. For the later plans

[docs/dev/README.md](../docs/dev/README.md) section 7 has the steps for a table, an event, an error code, a setting and an endpoint, and section 6 the first start.

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-05 | Yes. It adds the first tables of `identity` | Q-26, Q-40 |
| PLAN-06 | Yes. The audit log listens to `admin.setting.changed.v1`. The event has no author yet, because there are no staff accounts: add it as an optional property | Q-39 |
| PLAN-07 | Yes. The client is generated from `api/openapi.v1.json` | Q-14, Q-15, Q-43 |
| PLAN-10 | Yes. `GeoPoint` and the distance are there | None in the register |
| PLAN-11 | Yes | Q-01 |

- Q-34 and Q-35 are still open. This plan used their defaults, and changed the one of Q-34 for the place of the outbox.
- `cfg.app.support_phone` takes only the form E.164. A short service number would need a change.
- The exemption of an open trip from the minimum version is not built (C-12 BR-6). The plan of the trip paths adds it.
- `main` is still not protected by the host, as PLAN-03 reported.

## 11. Timing

- Start 2026-12-22 22:24, request opened 23:27, Damascus time.
- The work stopped at 22:27 for the owner's word about Docker. It went on before 22:37. The log does not hold the exact minute.
- CI minutes: 4.5 in the first run, or 8 when every job is rounded up to a minute. The runs of the last commit and of `main` come after this report.
