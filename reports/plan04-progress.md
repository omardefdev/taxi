# PLAN-04 — Progress log

| | |
| --- | --- |
| Start | 2026-12-22T22:24+03:00 |
| Branch | `plan-04-server-base` |
| Input commit (P-1) | `3a7c4a5` |

## Versions found

| Tool | Version |
| --- | --- |
| git | 2.56.1.windows.1 |
| Python | 3.15.3, as `python` |
| .NET SDK | 10.0.405. 11.0.101 is installed beside it and is not used |
| Flutter, Dart | 3.50.3, 3.14.3 |
| `gh` | 2.108.0, signed in |
| Docker | Desktop 4.99.0, client 29.9.3. The engine was not running at the start |
| Database image | `postgis/postgis:18-3.7`: PostgreSQL 18.7, PostGIS 3.7.0 |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done |
| P-4 | Done |
| P-5 | Done |
| P-6 | Done |
| P-7 | Done |
| P-8 | Done |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Report written. The merge comes after this commit |

## P-0 Preflight

- Item 3: `main` equals `origin/main` at `4d67891`. `git status` shows only the two input files.
- Item 4: the run on `main` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51143686857>
- Item 5: the engine does not answer. The message of `docker version`:

  ```
  failed to connect to the docker API at npipe:////./pipe/dockerDesktopLinuxEngine; check if the path is correct and if the daemon is running: open //./pipe/dockerDesktopLinuxEngine: The system cannot find the file specified.
  ```

  The work stopped here at 22:27, as section 4 of the prompt asks. The owner answered: start it and go on. Docker Desktop was started for him and the engine answered after 51 s. This also started the containers of another project of the owner. They were left alone.

  Image pulled in 121 s: `postgis/postgis:18-3.7@sha256:5444531ee802df86c55f9c9b36f95b1c56b99768278c48105e9e927fe8359a7a`.
- Item 6: the three stages of `all` pass with nothing changed, 22:24 to 22:25. They were started as three commands at the same time, not as one `all`: `spec` 24 of 24, `server` 75 tests under each culture in 26 s, `apps` clean in 17 s.

## P-2 Violations, each alone in a copy outside of the repository

| Rule | Violation | Failing test |
| --- | --- | --- |
| ARCH-1 | Trips references Catalog | `ARCH_1_a_module_project_references_only_Shared_and_Persistence` |
| ARCH-2 | `Taxi.Persistence` references another source project | `ARCH_2_Persistence_references_only_Shared` |
| ARCH-2 | A source project references the host | `ARCH_2_no_source_project_references_the_host` |
| ARCH-5 | `Domain` of Trips uses `Taxi.Persistence` | `ARCH_5_the_domain_uses_no_web_database_or_cache_library_and_no_Persistence` |
| ARCH-8 | `Application` of Trips uses `DbContext`. `Api` of Trips uses `Taxi.Persistence` | `ARCH_8_only_Infrastructure_and_the_entry_type_store_data` |
| ARCH-10 | `Infrastructure` of Trips reads `DateTimeOffset.UtcNow` in an async method. `Taxi.Shared` calls `Guid.CreateVersion7()` without a time. The host names `TimeProvider.System` a second time | `ARCH_10_no_source_project_reads_the_clock` |

The sample module of the architecture tests also breaks ARCH-5, ARCH-8 and ARCH-10 for good, and `TypeRulesTests` expects each violation.

ARCH-9 needs a context, so it was tried in P-3 on the one of Admin:

| Rule | Violation | Failing test |
| --- | --- | --- |
| ARCH-9 | A second context in Admin | `ARCH_9_a_module_has_at_most_one_context_and_registers_it` |
| ARCH-9 | Admin registers its context for Trips | The same |
| ARCH-9 | A table of Admin in the schema `trips` | `ARCH_9_every_table_is_in_the_schema_of_the_module` |
| ARCH-9 | The context of Admin names the module Trips | The same |

## P-3 Database

- The local database listens on port 5442. Port 5432 was taken by another project of the owner.
- The stage `server` was not extended yet. The integration tests take 13 s here with the container.

## P-5 Logs

- A filter on the category of the framework that writes the query string was not enough: a setting of one log output overrules it. The test found it. The entry now stops in the formatter, which is the only way out.

## P-6 Events

- The analyzer refuses a type name that ends in `EventHandler`. The contract is `IHandles<T>`, and the rule stays.
- The dispatcher asks for the contexts at the start. A server without a connection string does not start, and it says why. Before that it started and stopped by itself a moment later.
- Three test classes, each with its own database, run at the same time: 23 s became 17 s for the integration tests.

Four violations of the guarantees were tried in copies: no order per key, no lock on the row, no inbox, no look without a signal. The test with two servers did not see the missing lock, because its handler was protected by the inbox. It now uses a handler without an inbox, and it sees it.

## P-7 Settings and feature flags

Seen to fail, each in its own copy of the repository:

| Violation | Test or check |
| --- | --- |
| Another default in `06-settings.md` | `Every_declared_setting_is_in_the_specification_with_its_default_and_its_scope` |
| Other limits in `06-settings.md` | `The_limits_of_the_specification_are_those_of_the_declared_settings` |
| A new flag in `06-settings.md` | `Every_feature_flag_of_the_specification_is_declared` |
| A `common.` code only in `02-conventions.md` | `The_common_codes_are_exactly_those_of_the_conventions` |
| A `common.` code only in the server | the same, and `Every_code_of_a_module_is_in_the_conventions_with_its_status` |
| A changed line in `db/admin.sql` | `tools/db.py check` |
| A new column without a migration | `tools/db.py check` |

The empty migration of P-3 was replaced by one with all tables. It was never pushed.

## P-8 Interface description

`api/openapi.v1.json` was seen to fail twice in copies: a changed line in the file, and a new property in the server.

## P-9 Pipeline and CI

- `python tools/ci.py all` passes: `spec` 1 s, `server` 59 s, `apps` 21 s, together 81 s. Before this plan the whole run took 73 s.
- `server` now restores the pinned tool, checks `db/`, and runs 357 tests under each of the two cultures. The check of the format and the check of `db/` run at the same time. The two cultures run one after the other, because some tests measure time.
- The first run failed: `An_event_that_a_stopped_server_did_not_finish_is_delivered_after_the_restart`. It was no matter of the culture. While the server stops, a second worker could take the event that the first one gave back, and call the handler once more. Nothing was lost, but the call was useless. The dispatcher now looks before each handler. Nine more runs of the event tests, three at a time, passed.
- The CI file did not need a change. The runner has Docker.

## P-10 Guide, specification, decisions, questions

- Fourteen decisions, D-059 to D-072. One new question, Q-72. The checker passes with 24 of 24.
- The guide was followed once from the start: the schema `admin` of the local database was dropped, then `dotnet run` migrated and answered `/health/ready`, `app-config` and the description. A phone number in the query string of a call was in no line of the output.

## P-11 Request and green checks

Request <https://github.com/omardefdev/taxi/pull/2>. The first run was green at once: <https://github.com/omardefdev/taxi/actions/runs/51161673340>. `server` took 185 s in CI.
