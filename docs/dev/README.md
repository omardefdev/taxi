# Developer guide

How to build, test and change the system. The rules come from [PLAN-03](../plans/PLAN-03-repository-solution-ci.md), and what the system does is in the [specification](../spec/00-overview.md).

## 1. What to install

| Tool | Version | Where the version is written |
| --- | --- | --- |
| .NET SDK | 10.0, at least 10.0.405. SDK 11 may be installed beside it and is not used | [global.json](../../global.json) |
| Flutter, with its Dart | Exactly the version in the file. `flutter pub get` refuses another one | `environment` in the root [pubspec.yaml](../../pubspec.yaml), and nowhere else |
| Python | 3.8 or later, standard library only | [tools/ci.py](../../tools/ci.py) |
| Java, only for an APK | 17 or later. The one of Android Studio is enough. CI uses 21 | [ci.yml](../../.github/workflows/ci.yml) |
| Android SDK, only for an APK | The platform and the NDK that Flutter asks for. Gradle downloads what is missing | the Flutter version |

`flutter doctor -v` shows which Java Flutter uses. The Java on the path does not matter when Flutter has its own: `flutter config --jdk-dir=<folder>`.

Windows and Linux both work. Every file has LF line endings, which `.gitattributes` and `.editorconfig` set. Where this guide writes `python`, use the name of Python 3 on your computer.

## 2. Commands

Run them in the root folder.

| Purpose | Command |
| --- | --- |
| Everything that a request must pass | `python tools/ci.py all` |
| Only the documents, the server, or the apps | `python tools/ci.py spec`, `server`, `apps` |
| A debug APK of each app | `python tools/ci.py apk`, then `apps/<app>/build/app/outputs/flutter-apk/app-debug.apk` |
| Start the server | `dotnet run --project src/Taxi.Host`, then open `http://localhost:5135/health` |
| Build the server | `dotnet build Taxi.slnx` |
| All tests of the server | `dotnet test --solution Taxi.slnx` |
| One test project | `dotnet test --project tests/Taxi.UnitTests` |
| Tests under a culture | `dotnet test --solution Taxi.slnx --culture ar-SA` |
| Repair the format of the server | `dotnet format Taxi.slnx` |
| Get the Dart packages | `flutter pub get` |
| Analyse the apps and packages | `flutter analyze` |
| Repair the format of the apps and packages | `dart format apps packages` |
| Test one app or package | `flutter test` in its folder |
| Start an app | `flutter run` in `apps/rider` or `apps/driver` |

`tools/ci.py` prints every command before it runs, so a failed step can be repeated alone.

## 3. Map of the repository

| Path | What it holds |
| --- | --- |
| `Taxi.slnx` | The solution: every project of `src/` and `tests/` |
| `src/Taxi.Host` | The web application. It lists the modules, starts them, and answers `GET /health` |
| `src/Taxi.Shared` | What modules may know of each other: contracts, events, primitives, `IModule` and the names of the modules |
| `src/Taxi.Modules.<Name>` | One module. There are nine |
| `tests/Taxi.UnitTests` | Logic without a host |
| `tests/Taxi.IntegrationTests` | Tests that start the host in memory |
| `tests/Taxi.ArchitectureTests` | The rules of section 5 |
| `tests/Common` | Tests that every test project runs: the culture of the run |
| `apps/rider`, `apps/driver` | The two apps, Android only for now |
| `packages/core`, `packages/ui`, `packages/maps` | The packages that the apps share |
| `tools/ci.py`, `tools/spec_check.py` | The pipeline, and the checker of the documents |
| `.github/` | The CI jobs, and how CI installs Flutter |
| `docs/`, `reports/` | Specification, plans, decisions and reports. See the [documentation map](../README.md) |

### Build rules of the server

- `Directory.Build.props` holds the rules for every project: `net10.0`, nullable reference types, warnings are errors, code style in the build. A project file repeats none of them.
- `Directory.Packages.props` holds every package version. A project names a package without a version.
- After a change of a package, run `dotnet restore Taxi.slnx` and commit the changed `packages.lock.json` files. CI restores in locked mode and fails when they do not match.
- Nothing formats, parses or compares with the culture of the machine. The analyzers refuse a call without a culture, and the tests run under `ar-SA` and `en-US`.

### Dart workspace

- The root `pubspec.yaml` lists the five members. There is one `pubspec.lock` and one `analysis_options.yaml`, both in the root.
- After a change of a dependency, run `flutter pub get` and commit `pubspec.lock`.
- An app imports packages and never the other app. A package never imports an app. The analysis refuses an import that the `pubspec.yaml` of the member does not name.
- A new package gets `resolution: workspace`, a line in the root `pubspec.yaml`, and a line in `PACKAGES` of `tools/ci.py`.

## 4. The module contract

- A module has one public entry type, `<Name>Module` in the namespace `Taxi.Modules.<Name>`. It implements `IModule`: a name, `AddServices` and `MapEndpoints`.
- The host calls the nine modules from one list, `src/Taxi.Host/HostModules.cs`. Nothing is found by scanning.
- Every other type of a module is in one of four layers. A layer is a namespace and a folder, and the folder appears with its first type.

| Layer | Holds | May use, in its own module |
| --- | --- | --- |
| `Domain` | Entities, values, rules | Nothing else |
| `Application` | Use cases, and the interfaces that they need | `Domain` |
| `Infrastructure` | Database, cache, outside services | `Application`, `Domain` |
| `Api` | Endpoints, hubs, pages | `Application`, `Domain` |

The entry type joins the layers, so it may use all of them, and no layer uses it.

Where a new type goes, with the trip as the example:

| Type | Place |
| --- | --- |
| The entity `Trip` | `src/Taxi.Modules.Trips/Domain/Trip.cs`, namespace `Taxi.Modules.Trips.Domain` |
| The use case that requests a trip, and the interface of its store | `src/Taxi.Modules.Trips/Application/` |
| The store that uses EF Core | `src/Taxi.Modules.Trips/Infrastructure/` |
| The endpoint `POST /api/v1/trips` | `src/Taxi.Modules.Trips/Api/`, mapped in `TripsModule.MapEndpoints` |
| An event or an interface that another module needs | `src/Taxi.Shared/` |

## 5. Architecture rules

They are tests, so a change that breaks a module border fails the job `server`. The name of a test begins with its rule: `ARCH_4_…`.

| Rule | Says | How it is tested |
| --- | --- | --- |
| ARCH-1 | A module project references `Taxi.Shared` and no other project | The project files are read |
| ARCH-2 | `Taxi.Shared` references no project, and only tests reference `Taxi.Host` | The project files are read |
| ARCH-3 | A module assembly references no other module and not the host | The references of the built assembly |
| ARCH-4 | Every type is the entry type or in a layer, and a layer uses only what the table above allows | The types of the built assembly, with the code inside the methods |
| ARCH-5 | `Domain` uses no type of ASP.NET Core, EF Core, Npgsql or Redis | The same |
| ARCH-6 | `Taxi.Shared` uses no type of EF Core, Npgsql or Redis | The same |
| ARCH-7 | A module has one entry type with its own name, and the host lists the nine modules once each | The built assemblies, and the project files |

- The tests find the module projects on the disk. A new one is checked without a change of the tests.
- `tests/Taxi.ArchitectureTests/Sample` breaks ARCH-4 and ARCH-5 on purpose. `TypeRulesTests` expects each violation there, so the rules cannot go silent.
- When a rule fails, the message names both types: `Taxi.Modules.Trips.Domain.Trip uses Taxi.Modules.Trips.Infrastructure.Store`. Move the type or put an interface between them. Do not change the rule: it changes only through a decision in the [register](../DECISIONS.md).

## 6. CI

[ci.yml](../../.github/workflows/ci.yml) sets up the tools and calls `tools/ci.py`. It holds no build logic.

| Job | When | Repeat it on your computer |
| --- | --- | --- |
| `spec` | Every request to `main`, and every push to `main` | `python tools/ci.py spec` |
| `server` | The same | `python tools/ci.py server` |
| `apps` | The same | `python tools/ci.py apps` |
| `secrets` | The same. It scans the whole history with gitleaks | `gitleaks git --redact .`, when it is installed |
| `apk` | Every push to `main`, and on demand. The two debug APKs stay for 7 days as an artifact of the run | `python tools/ci.py apk` |

How to read a failure: open the failed job and go to the last line that begins with `ci.py:`. It names the command that failed, and its output is above it.

| Message | Meaning |
| --- | --- |
| `NU1004` in the restore | A package changed without its lock file. Run `dotnet restore Taxi.slnx` and commit the lock files |
| `error CA…` or `error IDE…` in the build | A rule of the code. The number leads to its page in the documentation of .NET |
| Only `ar-SA` fails | The code or the test formats, parses or compares with the culture of the machine |
| `Unable to satisfy … pubspec.yaml using … pubspec.lock` | A dependency changed without the lock file. Run `flutter pub get` and commit `pubspec.lock` |
| `leaks found` in `secrets` | A secret is in a commit. **Do not push again.** Make the secret invalid first, then tell the owner: a new commit does not remove it from the history |

## 7. How a change reaches `main`

1. One plan, one branch: `plan-NN-<slug>`, from the newest `main`.
2. Run `python tools/ci.py all`, push the branch, and open a request to `main`.
3. The jobs `spec`, `server`, `apps` and `secrets` must be green.
4. The request is merged on the host with a merge commit.
5. The run on `main` must be green too, with the job `apk`.

Nobody pushes to `main` directly, and nobody rewrites history that was pushed. Secrets, key stores and signing files never enter the repository. `.gitignore` covers their usual names, and the job `secrets` looks for the rest.
