# PLAN-07 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 10:44, Damascus time |
| Branch | `plan-07-flutter-base`, from `1f085ea` |
| Input commit (AC-07-b) | `c89a8e6` |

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

## P-0 Preflight (AC-07-a)

- Item 3: no branch `owner-decisions-before-plan-07`, here or on the host. The plan builds on the defaults of `Q-14`, `Q-15` and `Q-43`.
- Item 4: `main` equals `origin/main` at `1f085ea`, and `git status` showed only the two input files.
- Item 5: the run of `1f085ea` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51208375051>.
- Item 6: Docker 29.9.3 runs, the pinned image `postgis/postgis:18-3.7` is there with its digest, and `flutter --version` shows the pinned 3.50.3 with Dart 3.14.3.
- Item 6, `flutter devices`: Windows, Chrome and Edge. No phone and no running emulator. `flutter emulators` lists one that the owner made before, `Medium_Phone`, with Android 17.
- Item 7: `python tools/ci.py all` passed: `spec` 0 s, `server` 109 s with 677 tests under each culture, `apps` 49 s after a long pause of the computer. PLAN-06 measured 17 s for `apps`.

## P-2 Packages (AC-07-r)

Read on pub.dev on 2026-12-23. The table is in the final report. What was looked up before the choice:

- The pinned Flutter marks `package:flutter/material.dart` as deprecated: Material has moved to `material_ui`, from the same publisher `flutter.dev`. The templates of this Flutter use it. So the components come from `material_ui`, and `flutter_riverpod` and `go_router` need it too.
- `flutter_secure_storage` 11 wants Android 7.0 or later. `resetOnError` is on by default: what cannot be decrypted is removed, which is the "empty store" of PLAN-07 section 3.4.
- `shared_preferences` has a newer interface, `SharedPreferencesAsync`, without a cache of its own. A second isolate, as in PLAN-09, reads the same values.

## P-3 The generator (PLAN-07 section 7, item 1)

`swagger_parser` 2.5.0 was tried in a scratch folder on `api/openapi.v1.json`, with its client for dio. It made 52 files with 2000 lines. The analysis of the workspace found 445 issues in them, 51 of them against `always_use_package_imports` and 6 against the strict modes. It has no way to say which operation needs a session. So the client comes from a tool of this repository, `tools/client.py`, with Python and the formatter of Dart.

## P-4 to P-6 The base, the session, the settings

- The three parts need each other, so they were written together. `packages/core` has 86 tests. All of them run with a clock of their own, against the server that the test plays (`package:taxi_core/testing.dart`) below dio.
- A `GET` is repeated after 0.5 s and 1.5 s. The refresh inside of it is a `POST`, so a refresh without an answer is not repeated.
- The refresh first reads the store again: a service in the background (PLAN-09) may have refreshed the same session, and an old refresh token ends the session (D-082).
- The words of the played refusals are compared with the C# sources of the server.

## Checks that were seen to fail

Each in a scratch copy outside the repository, with one violation at a time.

| Check | Violation | Result |
| --- | --- | --- |
| APP-1 | `apps/rider` names `taxi_driver` | Failed: `apps/rider may not name the package taxi_driver` |
| APP-1 | `packages/ui` names `dio` | Failed: `packages/ui may not name the package dio` |
| Client, AC-07-d | A new property in `CodeSent` of the description | Failed, and named the command `python tools/client.py write` |
| APP-5 | `print(signedIn.tokens.accessToken)` in the session | Failed, and named the file and the line |
| Settings, AC-07-h | Another default of `cfg.app.config_refresh_min` in `06-settings.md` | Failed: `the values inside the app are the defaults of the specification` |
| Codes of the errors | `identity.code_wrong` renamed in the table of the conventions | Failed: `every code of the apps is in the table of the conventions` |
| Words of the played server | Another title in `IdentityErrors.cs` | Failed: `the played server says the words of the real one` |
