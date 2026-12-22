# PLAN-03 — Repository, solution and CI

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-01. It starts from `main` after the merge of PLAN-02 (`e16cdc2`) |
| Unblocks | PLAN-04 (server base), PLAN-07 (Flutter base), PLAN-10 (map tiles) |
| Form | Build-phase (light): a code skeleton, real tests, one pipeline. The proof is a green CI run on the Git host |
| Written | 2026-12-22 |
| Execution prompt | `docs/plans/execution/PLAN-03-AGENT-PROMPT.md` |

## 1. Goal

One repository that holds the server and both apps, builds and tests itself on every change, and refuses a change that breaks a module border.

After this plan every later plan works the same way: a branch, a request to `main`, green checks, then the merge.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | The technical decisions, the nine modules, the project tree of the server, the layout of the apps, the test levels, the rules of deployment |
| `docs/DECISIONS.md` | D-001 (.NET 10 LTS), D-002 (one application with isolated modules), D-003, D-009 (two Flutter projects over shared packages), D-016, D-017 |
| `docs/spec/09-non-functional.md` | N-31 (every merge is tested) and N-32 (module borders hold). Both name this plan |
| `docs/spec/02-conventions.md` | Paths and names that the skeleton must not contradict |
| `reports/plan01-final-report.md`, `reports/plan02-final-report.md` | The state of the repository and the toolchain found |

**Facts**

- `main` holds the merges of PLAN-01 and PLAN-02. The working tree also holds a follow-up of PLAN-02 that is not committed yet: the questions `Q-68` and `Q-69`, in these seven files: `docs/DECISIONS.md`, `docs/licensing/README.md`, `docs/spec/09-non-functional.md`, `docs/spec/11-open-questions.md`, `docs/spec/capabilities/C-10-retention-privacy.md`, `docs/spec/features/F-12-notifications-account-deletion.md`, `reports/plan02-final-report.md`. The checker passes with them, 24 of 24.
- There is no remote. The owner creates an empty private repository on GitHub or on GitLab and gives its address. His other project is on GitHub and uses its command-line tool.
- The owner's computer, as PLAN-01 found it: Windows 11, git 2.56, Python 3.15 (command `python3`), .NET SDK 10.0.400 and 11.0.101, Flutter 3.50.3 with Dart 3.14.3, Docker 29.9. Java on the path is 1.8. The owner also works on Linux.
- CI runs on Linux.
- The repository holds the company's specification and the draft of its licensing file. It must be private.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Layout

```
.
├── README.md  .editorconfig  .gitattributes  .gitignore
├── global.json  Directory.Build.props  Directory.Packages.props
├── Taxi solution file
├── src/
│   ├── Taxi.Host/
│   ├── Taxi.Shared/
│   └── Taxi.Modules.<Name>/        nine projects
├── tests/
│   ├── Taxi.UnitTests/
│   ├── Taxi.IntegrationTests/
│   └── Taxi.ArchitectureTests/
├── apps/
│   ├── rider/
│   └── driver/
├── packages/
│   ├── core/  ui/  maps/
├── tools/
│   ├── spec_check.py
│   └── ci.py
├── docs/        with docs/dev/README.md
├── reports/
└── the CI file of the Git host
```

`Taxi.LoadSim` of BUILD-PLAN is not created here. PLAN-43 creates it.

### 3.2 Server projects

The target is `net10.0`. `global.json` pins the SDK to the 10.0 line, because SDK 11 is also installed.

| Project | Kind | May reference |
| --- | --- | --- |
| `Taxi.Shared` | Class library: contracts, events, primitives, the module contract | No project of the solution |
| `Taxi.Modules.Identity`, `Catalog`, `Trips`, `Dispatch`, `Tracking`, `Payments`, `Messaging`, `Support`, `Admin` | Class libraries on the ASP.NET Core shared framework | `Taxi.Shared` only |
| `Taxi.Host` | Web application: the composition root | `Taxi.Shared` and the nine modules |
| `Taxi.UnitTests` | Tests | Any source project |
| `Taxi.IntegrationTests` | Tests that start the host in memory | `Taxi.Host` |
| `Taxi.ArchitectureTests` | Tests of the rules of §3.4 | Any source project |

Build rules for every project: nullable reference types on, warnings are errors, code style enforced in the build, package versions in one central file, lock files committed and restored in locked mode. The tests pass under the cultures `ar-SA` and `en-US`, because the owner's computers and the users are Arabic and CI is not.

### 3.3 The module contract

- Each module has exactly one public entry type, `<Name>Module`, in the namespace `Taxi.Modules.<Name>`. It implements `IModule` of `Taxi.Shared`.
- `IModule` has the module's name, one method that adds the module's services, and one method that maps its endpoints.
- The host owns the one list of the nine modules, in the order of BUILD-PLAN, and calls them. Nothing finds modules by scanning.
- The layers of a module are the namespaces `Domain`, `Application`, `Infrastructure` and `Api` under `Taxi.Modules.<Name>`. A layer's folder appears with its first type.
- In this plan a module adds no service and maps no endpoint. The host has one endpoint, `GET /health`, outside `/api/v1`.

### 3.4 Architecture rules

| ID | Rule | Checked on |
| --- | --- | --- |
| ARCH-1 | A module project references `Taxi.Shared` and no other project of the solution | project files |
| ARCH-2 | `Taxi.Shared` references no project of the solution. Only test projects reference `Taxi.Host` | project files |
| ARCH-3 | No module assembly references another module assembly or the host assembly | built assemblies |
| ARCH-4 | Inside a module: `Domain` uses no other layer. `Application` uses `Domain` only. `Infrastructure` and `Api` use `Application` and `Domain`, and not each other | built assemblies |
| ARCH-5 | `Domain` uses no type of ASP.NET Core, EF Core, Npgsql or Redis | built assemblies |
| ARCH-6 | `Taxi.Shared` uses no type of EF Core, Npgsql or Redis | built assemblies |
| ARCH-7 | Each module has exactly one type that implements `IModule`, with its own module name. The host's list holds the nine names of BUILD-PLAN, each once | built assemblies |

N-32 also has a database side: a module maps only its own schema. PLAN-04 adds that rule with the first schema.

### 3.5 Flutter workspace

| Path | Package name | Kind | Depends on |
| --- | --- | --- | --- |
| `apps/rider` | `taxi_rider` | App | `taxi_core`, `taxi_ui` |
| `apps/driver` | `taxi_driver` | App | `taxi_core`, `taxi_ui` |
| `packages/core` | `taxi_core` | Package: network, session, realtime, models (filled by PLAN-07 and PLAN-08) | No package of this repository |
| `packages/ui` | `taxi_ui` | Package: theme, components, languages (filled by PLAN-07) | No app |
| `packages/maps` | `taxi_maps` | Package: the map (filled by PLAN-12) | No app |

- Three shared packages. This settles the difference inside BUILD-PLAN, which names one package in one place and three in another.
- Platform: Android only for now. iOS is added when `Q-14` is answered, and the web version in PLAN-72.
- Provisional Android application identifiers: `dev.taxi.rider` and `dev.taxi.driver`. The final ones follow the name of the app (`Q-43`).
- No demo code. The counter page of the template and its test are replaced by a minimal root widget and one real test per app. Each package has one small library and one test.
- An app never imports the other app, and a package never imports an app.

### 3.6 The pipeline

One script, `tools/ci.py`, runs the same stages on a developer's computer and in CI. It uses the standard library only and works on Windows and Linux.

| Stage | Runs |
| --- | --- |
| `spec` | The checker of the documents, `tools/spec_check.py` |
| `server` | Restore in locked mode, build in Release, format check, then the unit, integration and architecture tests, under the cultures `ar-SA` and `en-US` |
| `apps` | Get packages, format check, analysis, then the tests of both apps and the three packages |
| `apk` | A debug APK of each app |
| `all` | `spec`, `server` and `apps` |

### 3.7 CI

| Job | When |
| --- | --- |
| `spec`, `server`, `apps` | On every request to `main` and on every push to `main` |
| `secrets`: a scan of the whole history for secrets | The same |
| `apk` | On every push to `main`, and on demand |

The jobs call `tools/ci.py`. The CI file holds no build logic of its own. Actions or images of third parties are pinned to an exact version.

| | GitHub | GitLab |
| --- | --- | --- |
| CI file | `.github/workflows/ci.yml` | `.gitlab-ci.yml` |
| Command-line tool | `gh` | `glab` |
| Request | Pull request | Merge request |
| Protection of `main` | Branch protection or a ruleset, when the account's plan allows it | Protected branch |

### 3.8 Branch and merge flow, from this plan on

1. One plan, one branch: `plan-NN-<slug>`.
2. A request to `main`. Every job must be green.
3. The agent merges its own request with a merge commit when every check is green. The owner can change this rule.
4. Nobody pushes to `main` directly, and nobody rewrites history that was pushed. The one exception is the first push of `main` to the empty remote, in this plan.

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| Repository base | `.gitignore`, `.gitattributes` (with the Windows files that need CRLF and the binary types), `.editorconfig`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, a root `README.md` |
| Server skeleton | The solution with the eleven source projects and three test projects of §3.2, the module contract of §3.3, the host with `GET /health` |
| Tests | Unit tests of the module list; integration tests that start the host and call `/health`; architecture tests of ARCH-1 … ARCH-7 |
| Flutter workspace | The two apps and three packages of §3.5, one shared analysis file, a committed lock file |
| `tools/ci.py` | The stages of §3.6 |
| CI file | The jobs of §3.7 for the owner's host |
| Remote | `origin` set to the owner's repository, `main` and the plan's branch pushed, the request opened, checks green, the merge done on the host |
| `docs/dev/README.md` | The developer guide: prerequisites with versions, the commands, the map of the repository, the module contract, the architecture rules and how they are tested, the CI jobs, the merge flow |
| `docs/spec/02-conventions.md` | One proposed line for operational paths outside `/api/v1`, with `/health` |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | The decisions of this plan, and the questions it raises. A new question has the owner `Team` |
| `tools/spec_check.py` | K-14 also covers `docs/dev/` and the root `README.md` |
| `reports/plan03-progress.md`, `reports/plan03-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-03-a | Before the work starts, `main` holds the merges of PLAN-01 and PLAN-02, the follow-up of PLAN-02 is committed, and the checker passes with 24 of 24 | progress log |
| AC-03-b | The two input files of this plan are committed unmodified | commit hash; empty diff against it |
| AC-03-c | The solution builds in Release with warnings as errors: eleven source projects and three test projects on `net10.0`, with the SDK pinned | `server` stage |
| AC-03-d | Nine modules with the names of BUILD-PLAN, each with its one entry type. The host lists exactly these nine and answers `GET /health` with 200 | unit and integration tests |
| AC-03-e | ARCH-1 … ARCH-7 are tested and pass. Each rule was seen to fail once, on a scratch copy with one violation | test names; the list of violations tried |
| AC-03-f | The format check of the server passes, and the restore works in locked mode | `server` stage |
| AC-03-g | The workspace has the two apps and three packages of §3.5. Format check and analysis are clean, the tests of all five pass, and no demo code is left | `apps` stage |
| AC-03-h | Both apps build as a debug APK | `apk` stage, on the computer or in CI |
| AC-03-i | `tools/ci.py all` passes on the owner's computer | its output, with the operating system |
| AC-03-j | The remote is the owner's private repository. `main` and the branch are pushed | the address without credentials; the visibility as the host reports it |
| AC-03-k | CI ran on the request, and every job is green: `spec`, `server`, `apps`, `secrets` | links to the runs |
| AC-03-l | The request was merged on the host after the green checks. The protection of `main` was tried, and its result is recorded | link to the request; the result |
| AC-03-m | The developer guide exists; the decisions and questions are recorded; the checker passes in CI | `spec` job |
| AC-03-n | No secret, key store or credential is in the history | `secrets` job |
| AC-03-o | Final report written; local `main` equals `origin/main`; the working tree is clean; `apk` ran on `main` | `git status`, `git log`, link to the run |

## 6. Out of scope

- Any feature, any endpoint except `/health`, any database, any migration: PLAN-04 and later.
- Error model, OpenAPI, logging, the outbox: PLAN-04.
- Sign-in, theme, languages, the generated API client: PLAN-05 and PLAN-07.
- Containers, the test environment, deployment: PLAN-13 and PLAN-42.
- iOS, the web version, signing keys, store accounts.
- A dependency scan: PLAN-41. This plan adds only the secret scan, because a secret in the history cannot be taken back.
- A change of `docs/client/` or `docs/licensing/`.

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-03)` with its reason.

1. The solution file format that the pinned SDK creates by default.
2. The test framework, and the library or method for ARCH-3 … ARCH-7. It must be maintained, have a permissive licence, and work on .NET 10.
3. A pub workspace or path dependencies, by what the installed Flutter supports.
4. The lint set of the apps.
5. Where the Flutter version is written once, so that CI and the guide read the same value.
6. How the secret scan runs without a paid licence.
7. How Flutter is installed in CI, pinned to the version of the owner's computer.

## 8. Risks

| Risk | Handling |
| --- | --- |
| A rule that never fails gives false safety | Every architecture rule is seen to fail once on a scratch copy |
| The skeleton grows into features | The scope list of §6; a module adds no service and maps no endpoint |
| CI works only on one host or one operating system | The logic is in `tools/ci.py`; the CI file is thin |
| A secret reaches the history | The secret scan on every push, and the rule never to write a token into a file, a message or a report |
| The private repository is public by mistake | The agent reads the visibility from the host before the first push and stops when it is public |
| The local APK build fails on the old Java of the path | The APK is proved in CI when the computer cannot build it; the finding goes into the report |
