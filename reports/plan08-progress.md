# PLAN-08 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 14:15, Damascus time |
| Branch | `plan-08-realtime`, from `b18c210` |
| Input commit (AC-08-b) | `8d44376` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |

## P-0 Preflight (AC-08-a)

- `main` equals `origin/main` at `b18c210`, and `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-08`, here or on the host.
- The run of `b18c210` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51309892806>.
- Python 3.15.3, .NET SDK 10.0.405, `gh` signed in. `flutter --version` shows the pinned 3.50.3 with Dart 3.14.3.
- Docker 29.9.3 runs, and the pinned image `postgis/postgis:18-3.7` is there with its digest.
- `flutter devices`: Windows, Chrome and Edge. No phone and no running emulator. `flutter emulators` lists one that the owner made before, `Medium_Phone`, and it does not run.
- The stages of `python tools/ci.py all` passed. They share nothing, so they ran at the same time: `spec` 0 s, `server` 119 s with 677 tests under each culture, `apps` 145 s beside it.

## P-2 Contracts

- ARCH-13 was seen to fail (AC-08-g). A hub in the module `Catalog`, in a copy outside the repository, gave: `ARCH_13_only_Messaging_and_the_host_use_a_type_of_SignalR(project: "Taxi.Modules.Catalog")`, `Collection: ["Microsoft.AspNetCore.SignalR.Hub"]`.
- The sample module of the architecture tests names SignalR on purpose, so the rule cannot go silent.
