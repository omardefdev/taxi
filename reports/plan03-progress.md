# PLAN-03 — Progress log

| Field | Value |
| --- | --- |
| Start | 2026-12-22T20:10+03:00 |
| Python command | `python3` |
| Branch | `plan-03-repo` |
| Input commit (P-1) | `9ce7ff6` |
| Question to the owner | Sent at the start, in P-0: the address of an empty private repository, and a signed-in `gh` or `glab` |

## Preflight

- `e16cdc2` is an ancestor of `main`.
- The working tree held only the seven files of the PLAN-02 follow-up and the two input files of this plan.
- The checker passed with 24 of 24 before the follow-up was committed as `7865c5b`, and nothing else was in that commit.

## Toolchain

| Tool | Found |
| --- | --- |
| Operating system | Windows 11 Pro 10.0.26300 |
| git | 2.56.1.windows.1 |
| Python | 3.15.3, command `python3` |
| .NET SDK | 10.0.405 and 11.0.101. PLAN-03 §2 names 10.0.400: the computer was updated since PLAN-01 |
| Flutter | 3.50.3 stable, Dart 3.14.3 |
| Android toolchain | SDK found, platform `android-37.0`, build-tools `38.0.0-rc1`, all licences accepted |
| Java that Flutter uses | JetBrains Runtime 21.0.13.1, set in the configuration of Flutter |
| Java on the path | 1.8.0_251. Flutter does not use it |
| Docker | 29.9.3, not running |
| `gh`, `glab` | Not found at the start. `gh` 2.108.0 installed later from the winget source, on the owner's word (2026-12-22) |

## Steps

| Step | Status | Commit | Note |
| --- | --- | --- | --- |
| P-0 Preflight | Done | `7865c5b` | Follow-up of PLAN-02 committed on `main` |
| P-1 Input commit and branch | Done | `9ce7ff6` | Two input files, unmodified |
| P-2 Repository base | Done | this step | Also a `nuget.config`: this computer has a second package source, and central versions with two sources stop the restore |
| P-3 Server skeleton | Done | this step | Eleven source projects. `Taxi.slnx` is the format that the pinned SDK creates. CA1716 is off, because it refuses the name `Taxi.Shared` that BUILD-PLAN fixes |
| P-4 Unit and integration tests | Done | this step | Both cultures pass. The guard was seen to fail: `ar-SA` asked, `en-US` run, 3 failed tests |
| P-5 Architecture tests | Done | this step | 21 violations tried, each one in its own scratch copy. The list is below |
| P-6 Flutter workspace | Done | this step | A pub workspace: two apps, three packages, one lock file, one analysis file |
| P-7 Pipeline script | Done | this step | On this computer: `all` passes in 73 s (24 checks, 75 server tests under each culture, 6 Dart tests), and `apk` passes in 738 s with the first download of Gradle 9.5.0 and its libraries. The Java 1.8 of the path does no harm, because Flutter has its own Java 21 |
| P-8 CI file | Done | this step | Written for GitHub before the owner answered. His answer is GitHub, so the file stays |
| P-9 Guide, decisions, questions, checker | Done | this step | D-045 to D-057, Q-70 and Q-71 for the team. 24 of 24 |
| P-10 Remote, first push, request | Done | this step | The owner signed in to `gh` and asked for the repository to be created: `https://github.com/omardefdev/taxi`. Before the first push GitHub reported it as private, with no branch and no tag, and a search of the whole history found no secret. `main` was pushed at `9ce7ff6`. The Git host is D-058 |
| P-11 Green checks and protection | Done | this step | `spec`, `server`, `apps` and `secrets` were green in the first run: <https://github.com/omardefdev/taxi/actions/runs/51142603288>. The protection of `main` was tried, and GitHub answered 403: it needs GitHub Pro or a public repository. The rule holds by discipline |
| P-12 Final report and merge | Report done | this step | [plan03-final-report.md](plan03-final-report.md). The merge and the run on `main` come after this commit |

## Pipeline, seen to fail

Each case is one change in a copy of the repository outside of it. `tools/ci.py` ended with an exit code that is not 0.

| Change | Stage | Stopped by |
| --- | --- | --- |
| Another package version without the lock file | `server` | `NU1004` in the locked restore |
| Wrong spaces in a C# file | `server` | `IDE0055` in the build |
| `DateTime.ToString` without a culture | `server` | `CA1305` in the build |
| A test that expects the Gregorian year in the culture of the run | `server` | The tests under `ar-SA`. The same test is right under `en-US` |
| Another Flutter version in `pubspec.yaml` | `apps` | `flutter pub get` |
| A new Dart dependency without the lock file | `apps` | `flutter pub get --enforce-lockfile` |
| The rider app imports the driver app | `apps` | The analysis, `depend_on_referenced_packages` |
| Arabic from left to right | `apps` | The tests of `taxi_ui` and of both apps |
| A broken link in the developer guide | `spec` | K-14 |

## Architecture rules, seen to fail

One violation at a time, in a copy of the repository outside of it. The copy was built, and the named test failed. The tests of the other rules passed, except where two are named.

| Rule | Violation | Failing test |
| --- | --- | --- |
| ARCH-1 | Trips has a project reference to Catalog, unused | `ARCH_1_a_module_project_references_only_Shared` |
| ARCH-2 | `Taxi.Shared` references a new project | `ARCH_2_Shared_references_no_project` |
| ARCH-2 | A new source project references `Taxi.Host` | `ARCH_2_no_source_project_references_the_host` |
| ARCH-3 | Trips uses `CatalogModule` through a file reference, without a project reference | `ARCH_3_a_module_assembly_references_no_other_module_and_not_the_host` |
| ARCH-4 | Domain calls Infrastructure | `ARCH_4_a_layer_uses_only_the_layers_below_it` |
| ARCH-4 | Domain catches an exception type of Infrastructure | the same |
| ARCH-4 | Application calls Infrastructure | the same |
| ARCH-4 | Api takes a type of Infrastructure as a parameter | the same |
| ARCH-4 | Infrastructure uses Api inside an async method | the same |
| ARCH-4 | A type in the namespace `Helpers`, outside the four layers | `ARCH_4_every_type_is_the_entry_type_or_in_a_layer` |
| ARCH-5 | Domain has a `DbContext` of EF Core | `ARCH_5_the_domain_uses_no_web_database_or_cache_library` |
| ARCH-5 | Domain creates an `NpgsqlConnection` | the same |
| ARCH-5 | Domain has a property of a Redis type | the same |
| ARCH-5 | Domain reads an `HttpContext` | the same |
| ARCH-6 | `Taxi.Shared` has a `DbContext` of EF Core | `ARCH_6_Shared_uses_no_database_or_cache_library` |
| ARCH-6 | `Taxi.Shared` creates an `NpgsqlConnection` | the same |
| ARCH-7 | A second `IModule` in Trips | `ARCH_7_a_module_has_one_public_entry_type_with_its_own_name` |
| ARCH-7 | `TripsModule` returns the name of Catalog | the same, and `ARCH_7_the_host_lists_each_module_project_once` |
| ARCH-7 | The list of the host has no Trips | `ARCH_7_the_host_lists_each_module_project_once` |
| ARCH-7 | The list of the host has Trips twice | the same |
| ARCH-7 | A tenth module project that the host does not list | both tests of ARCH-7 |

The violation with the `catch` passed at first: ArchUnitNET does not report the type of a catch clause. The rules now read these types with Mono.Cecil, and the case is in the permanent sample. ARCH-4, ARCH-5 and ARCH-6 were then tried again, all twelve violations.
