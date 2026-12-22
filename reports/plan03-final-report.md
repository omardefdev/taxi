# PLAN-03 — Final report

## 1. Summary

1. The repository of documents is now the repository of the product: a server solution, a Flutter workspace, tests, one pipeline and CI on GitHub.
2. It is a skeleton. The nine modules are empty, the host has one endpoint, `GET /health`, and each app shows one line of text.
3. The seven architecture rules are tests. Each one was seen to fail, with 21 violations in all.
4. `main` is **not protected** by the host: GitHub refuses it for a private repository of this account. The rule "only through a request" holds by discipline.
5. This report is part of the request, so it is older than the merge. AC-03-l and AC-03-o are marked for that reason.

## 2. What exists

| What | Count |
| --- | --- |
| Source projects | 11: `Taxi.Host`, `Taxi.Shared`, nine modules |
| Test projects | 3 |
| Server tests | 75, under `ar-SA` and again under `en-US`: 5 unit, 7 integration, 63 architecture |
| Apps and packages | 2 (`rider`, `driver`) and 3 (`core`, `ui`, `maps`), Android only |
| Dart tests | 6: two in `ui`, one in each of the others |
| Stages of `tools/ci.py` | `spec`, `server`, `apps`, `apk`, `all` |
| CI jobs | 5: `spec`, `server`, `apps`, `secrets`, and `apk` on `main` |
| Decisions, questions | 14 (D-045 to D-058), 2 (Q-70, Q-71) |

## 3. Acceptance criteria of PLAN-03

| ID | Result | Evidence |
| --- | --- | --- |
| AC-03-a | Pass | `e16cdc2` was an ancestor of `main`. Follow-up of PLAN-02 in `7865c5b`. Checker 24 of 24 before the start |
| AC-03-b | Pass | `9ce7ff6`. `git diff 9ce7ff6 -- docs/plans docs/reference docs/client docs/licensing` is empty |
| AC-03-c | Pass | Stage `server`: 14 projects on `net10.0`, Release, warnings as errors, SDK 10.0.405 in `global.json` |
| AC-03-d | Pass | `ModuleNamesTests`, `HostTests`: nine names in the order of BUILD-PLAN, `/health` answers 200 |
| AC-03-e | Pass | Section 5 |
| AC-03-f | Pass | Stage `server`: restore in locked mode, `dotnet format --verify-no-changes`. A change without its lock file fails with `NU1004` |
| AC-03-g | Pass | Stage `apps`: format and analysis clean, the tests of all five pass, no counter page |
| AC-03-h | Pass | Stage `apk` on the owner's computer: `dev.taxi.rider` and `dev.taxi.driver`, both debug |
| AC-03-i | Pass | `python3 tools/ci.py all` on Windows 11 Pro 10.0.26300: exit code 0 |
| AC-03-j | Pass | `https://github.com/omardefdev/taxi`. GitHub reported `private`, no branch and no tag before the first push |
| AC-03-k | Pass | Section 4 |
| AC-03-l | Protection: Pass. Merge: after this commit | The refusal is in section 4. The merge commit is on the page of the request |
| AC-03-m | Pass | [docs/dev/README.md](../docs/dev/README.md), section 5 of the [decision register](../docs/DECISIONS.md), job `spec` |
| AC-03-n | Pass | Job `secrets`: the whole history with gitleaks 8.30.1. A search by patterns before the first push found nothing either |
| AC-03-o | After this commit | The run on `main` with `apk` is on the page of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. Request and CI

- Request: <https://github.com/omardefdev/taxi/pull/1>
- First run: <https://github.com/omardefdev/taxi/actions/runs/51142603288>

| Job | State in the first run | Time | What it showed |
| --- | --- | --- | --- |
| `spec` | Green | 10 s | 24 of 24 |
| `server` | Green | 60 s | 75 tests, twice, none skipped |
| `apps` | Green | 116 s | Analysis clean, 6 tests. Flutter was not yet in the cache |
| `secrets` | Green | 8 s | 40 commits read, all except the two merges, no leak |
| `apk` | Skipped | | Runs on `main` only |

The run of the last commit is on the page of the request.

**Protection of `main`.** Tried on 2026-12-22: changes only through a request, four required checks, no force-push. GitHub answered 403: "Upgrade to GitHub Pro or make this repository public to enable this feature." The repository must stay private, so nothing stops a direct push or a merge with a red check. Whoever merges looks at the four jobs first.

## 5. Architecture rules, seen to fail

Each violation was tried alone, in a copy outside of the repository. The full list with the names of the tests is in [plan03-progress.md](plan03-progress.md).

| Rule | Violations tried |
| --- | --- |
| ARCH-1 | A module references another module |
| ARCH-2 | `Taxi.Shared` references a project. A source project references the host |
| ARCH-3 | A module uses another module through a file reference |
| ARCH-4 | `Domain` calls `Infrastructure`, and catches its exception. `Application` calls `Infrastructure`. `Api` takes a type of `Infrastructure`. `Infrastructure` uses `Api`. A type outside the four layers |
| ARCH-5 | `Domain` uses EF Core, Npgsql, Redis and `HttpContext` |
| ARCH-6 | `Taxi.Shared` uses EF Core and Npgsql |
| ARCH-7 | A second entry type. A wrong name. A module missing from the list of the host, listed twice, or not listed as a tenth |

The caught exception passed at first, because ArchUnitNET does not see the type of a catch clause. The rules now read it with Mono.Cecil, and the case is in the permanent sample.

## 6. Pinned versions

| What | Version | Written in |
| --- | --- | --- |
| .NET SDK | 10.0.405, rolls forward inside 10.0 | `global.json` |
| xUnit v3, ArchUnitNET, Mono.Cecil, Mvc.Testing | 4.0.4, 0.13.5, 0.11.6, 10.0.16 | `Directory.Packages.props`, and the lock files |
| Flutter, Dart | 3.50.3, 3.14.3 or later | root `pubspec.yaml`. CI reads it there |
| Gradle, Android plugin, Kotlin | 9.5.0, 9.3.1, 2.4.20 | `apps/*/android` |
| Java in CI | Temurin 21 | `.github/workflows/ci.yml` |
| Actions of GitHub | By commit, with the version beside it | `.github/` |
| gitleaks | 8.30.1, checked by its hash | `.github/workflows/ci.yml` |

## 7. Choices of PLAN-03 §7

1. Solution format: `Taxi.slnx` (D-047).
2. Tests: xUnit v3 on the Microsoft Testing Platform. Rules: ArchUnitNET with Mono.Cecil, and the project files as XML (D-049, D-050).
3. A pub workspace with one lock file (D-052).
4. `flutter_lints` with the strict modes of the analyzer (D-052).
5. The Flutter version is in the root `pubspec.yaml` (D-054).
6. The gitleaks program instead of its action, which asks for a license (D-055).
7. CI clones the tag of Flutter from its official repository (D-054).

## 8. Where the work left PLAN-03 §3

- **`nuget.config`** is not in the layout. The owner's computer has a second package source, and central versions with two sources stop the restore.
- **SDK 10.0.405** instead of 10.0.400 of §2: the computer was updated after the plan was written.
- **ARCH-4 is stricter:** a type of a module outside the four layers fails too. It would escape the rule otherwise.
- **CA1716 is off:** it refuses the name `Taxi.Shared`, which BUILD-PLAN fixes.
- **The repository was created by the agent,** at the request of the owner, after he signed in. §2 expected him to create it.

## 9. Found on the owner's computer

- **Java:** 1.8.0_251 is on the path. Flutter uses its own Java 21, so the build is not affected.
- **Android:** the SDK and its licences are complete. An APK builds.
- **Visual Studio:** `flutter doctor` reports an incomplete installation. It matters only for Windows apps.
- **Docker** is installed and was not running. PLAN-04 needs it.
- **Installed by this plan:** `gh` 2.108.0, on the owner's word. The first `dotnet` command also created the usual local HTTPS development certificate, which is not trusted.

## 10. For later plans

- **A type in a module:** put it in `Domain`, `Application`, `Infrastructure` or `Api` under the namespace of the module. What another module needs goes to `Taxi.Shared`. The table of the guide has an example of each.
- **A NuGet package:** version in `Directory.Packages.props`, name in the project, `dotnet restore Taxi.slnx`, then commit the lock files.
- **A Dart package:** folder in `packages/`, `resolution: workspace`, its path in the root `pubspec.yaml`, and a line in `PACKAGES` of `tools/ci.py`.
- **A stage of the pipeline:** a function in `tools/ci.py` and its entry in the list of stages, then a job that calls it.
- **Not seen to fail:** the job `secrets` was never tried with a planted secret.

| Plan | Ready | Before it starts |
| --- | --- | --- |
| PLAN-04 | Yes. Docker must run | Q-34, Q-35 (Team). It adds the rule on database schemas |
| PLAN-07 | The packages `core` and `ui` are there to be filled | Q-14, Q-15, Q-43 (Company, Team) |
| PLAN-10 | Yes. It needs only this plan | No question of the register is due before it |

## 11. Timing

| What | When |
| --- | --- |
| Start | 2026-12-22T20:10+03:00 |
| Waiting for the owner, for the address and the sign-in | From about 20:43 to 21:55, about 72 minutes |
| This report | 2026-12-22T22:02+03:00. The merge and the run on `main` follow |
| CI, first run | 194 s in four jobs. GitHub counts each job as whole minutes: 5 |
