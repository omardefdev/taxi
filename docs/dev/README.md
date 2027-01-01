# Developer guide

How to build, test and change the system. The rules come from [PLAN-03](../plans/PLAN-03-repository-solution-ci.md), [PLAN-04](../plans/PLAN-04-server-base.md), [PLAN-05](../plans/PLAN-05-identity-code-sessions.md), for the apps [PLAN-07](../plans/PLAN-07-flutter-base.md), for the maps [PLAN-10](../plans/PLAN-10-map-tiles-style.md), for the maps in the apps and in the panel [PLAN-12](../plans/PLAN-12-maps-in-clients.md), and for the environments [PLAN-13](../plans/PLAN-13-test-environment-gate-g0.md), and what the system does is in the [specification](../spec/00-overview.md).

## 1. What to install

| Tool | Version | Where the version is written |
| --- | --- | --- |
| .NET SDK | 10.0, at least 10.0.405. SDK 11 may be installed beside it and is not used | [global.json](../../global.json) |
| Flutter, with its Dart | Exactly the version in the file. `flutter pub get` refuses another one | `environment` in the root [pubspec.yaml](../../pubspec.yaml), and nowhere else |
| Docker, running | Any version with Compose | The images, with their digests: [compose.dev.yaml](../../compose.dev.yaml) for the database and the fast store, [maps/compose.yaml](../../maps/compose.yaml) for the maps, [deploy/](../../deploy/compose.yaml) for an environment |
| `ssh`, only for a host | The one of the system | |
| Python | 3.8 or later, standard library only | [tools/ci.py](../../tools/ci.py) |
| Java, only for an APK | 21 or later, because the map library asks for it. The one of Android Studio is enough | [ci.yml](../../.github/workflows/ci.yml) |
| Android SDK, only for an APK | The platform and the NDK that Flutter asks for. Gradle downloads what is missing | the Flutter version |

`flutter doctor -v` shows which Java Flutter uses. The Java on the path does not matter when Flutter has its own: `flutter config --jdk-dir=<folder>`.

Windows and Linux both work. Every file has LF line endings, which `.gitattributes` and `.editorconfig` set. Where this guide writes `python`, use the name of Python 3 on your computer.

## 2. Commands

Run them in the root folder.

| Purpose | Command |
| --- | --- |
| Everything that a request must pass | `python tools/ci.py all` |
| Only the documents, the server, or the apps | `python tools/ci.py spec`, `server`, `apps` |
| Our images and the containers of an environment together. Docker must run | `python tools/ci.py deploy` |
| A debug APK of each app | `python tools/ci.py apk`, then `apps/<app>/build/app/outputs/flutter-apk/app-debug.apk` |
| The environments: a host, a release and the way back, the maps, the team, the rehearsal | `python tools/deploy.py`, which prints its commands. See section 11 |
| Bring the key of the push service to a host, or take it away with `none` in place of the file | `python tools/deploy.py push-key <name> <file>`. See section 11 |
| Everything that a host gets, and that a shared host gets, in a box on this computer, in half an hour | `python tools/deploy.py rehearse` |
| Try the apps or the panel against an environment | `python tools/live_trial.py --environment <name>`, and the same with `browser_trial.py`, `device_trial.py` and `map_trial.py` |
| Start the local database and the local fast store | `docker compose -f compose.dev.yaml up -d --wait` |
| Start the server | `dotnet run --project src/Taxi.Host`, then open `http://localhost:5135/health/ready` |
| Apply the migrations and end | `dotnet run --project src/Taxi.Host -- migrate` |
| Say how many migrations are pending, wait for a line with `go`, and apply them then. A release does it | `dotnet run --project src/Taxi.Host -- migrate-when-told` |
| Create the account of a driver. Refused in `Production` | `dotnet run --project src/Taxi.Host -- add-driver 0944123456 "Samer Haddad"` |
| Give a driver his vehicle, or take it away with `none` in place of the plate. The vehicle stands in the panel first. Refused in `Production` | `dotnet run --project src/Taxi.Host -- set-vehicle 0944123456 "123456"` |
| Make the records that one whole trip needs, when they are missing, and give the vehicle of them to a driver: a zone around the place when none covers it, a vehicle type, a service type, a vehicle, and a fare rule. The answer says from when on the rule counts. `trial-catalog off` switches the service type, the vehicle and the zone off again. Refused in `Production` | `dotnet run --project src/Taxi.Host -- trial-catalog 0944123456 33.5138 36.2765`, or `trial-catalog off` |
| Create the account of a staff member, and print the setup link once | `dotnet run --project src/Taxi.Host -- add-staff sara SystemAdmin "Sara Haddad"` |
| Send the event of a test to a rider or a driver whose app is open. Refused in `Production` | `dotnet run --no-build --project src/Taxi.Host -- send-test-event driver 0944123456 "a note"`, beside the running server |
| See which points of a driver arrived in a span of time: number, share of the expected ones, gaps, delay, and how many counted or failed which check. No coordinate. Refused in `Production` | `dotnet run --no-build --project src/Taxi.Host -- location-report 0944123456 last 10`, or two times in place of `last 10`: `2026-12-23T18:00:00Z 2026-12-23T18:10:00Z`. A last number is the expected interval in seconds |
| A new migration of a module | `python tools/db.py add <Module> <Name>` |
| Write or check `db/<schema>.sql` | `python tools/db.py script`, `check` |
| Write or check `api/openapi.v1.json` and `api/realtime.v1.json` | `python tools/api.py write`, `check` |
| Build the server | `dotnet build Taxi.slnx` |
| All tests of the server. Docker must run | `dotnet test --solution Taxi.slnx` |
| One test project | `dotnet test --project tests/Taxi.UnitTests` |
| Tests under a culture | `dotnet test --solution Taxi.slnx --culture ar-SA` |
| Repair the format of the server | `dotnet format Taxi.slnx` |
| Get the Dart packages | `flutter pub get` |
| Analyse the apps and packages | `flutter analyze` |
| Repair the format of the apps and packages | `dart format apps packages` |
| Test one app or package | `flutter test` in its folder |
| Start an app | `flutter run` in `apps/rider` or `apps/driver`. See section 6 |
| Write or check the Dart client of the interface and the Dart types of the events | `python tools/client.py write`, `check` |
| Write or check the class of the texts of the apps | `python tools/texts.py write`, `check` |
| Check the rules APP-1 to APP-5 | `python tools/app_rules.py` |
| A picture of every screen, in both languages | `python tools/pictures.py`, with larger texts `python tools/pictures.py 130`. Then look into `build/pictures` |
| Try the code of the apps against a real server: the registration with both documents, two saved addresses with a refused second home, and the deletion of the account with an empty list after it, the sign-in, the realtime channel and the sending of the location while the server stops and starts, and the way of a notification to its list and its push | `python tools/live_trial.py`, or one part with `apps`, `sending` or `notifications`. The last one takes a minute, because a driver has to fall silent. Docker must run |
| Build the maps, look at them, exchange them | `python tools/maps.py`, which prints its commands. See section 10 |
| Run a list of addresses or of trips against the running map services | `python tools/maps.py cases [<file>]` |
| Try places, addresses and routes through a real server, beside the running map services | `python tools/live_trial.py maps` |
| Try one whole trip through the code of both apps, from the estimate to the rating and the history, beside the running map services. The driver drives the planned line, and the way on the roads counts for the fare. It takes four minutes, because a new fare rule has to begin and the ride lasts two minutes | `python tools/live_trial.py trip` |
| Try the request of a trip and the wait for a driver through the state of the rider app, without its screens, beside the running map services: an answer that gets lost, a trip that a driver gives back, the end of a search, a new request and its cancellation. Its server searches for 30 seconds only. It takes two to three minutes | `python tools/live_trial.py waiting` |
| Try a trip with a driver through the state of the rider app, without its screens, beside the running map services: the number, the vehicle and the code of the driver, his places without a reading of the trip, a cancellation with a reason, and a whole second trip with its payment and its rating. It takes up to three minutes, because a new fare rule has to begin | `python tools/live_trial.py ride` |
| Add places of the company, list them, remove one | `dotnet run --project src/Taxi.Host -- add-places <file>`, `list-places`, `remove-place <identifier>`. See section 7 |
| Check the letters, the styles with the order of their names, the pins, the lists and the credit of the maps, and that no output of them is in git | `python tools/maps.py check` |
| Try the sending of the location on an emulator or on a phone with a cable, for half an hour | `python tools/device_trial.py`. See section 6 |
| Try the map of the driver app on an emulator or on a phone with a cable | `python tools/map_trial.py`. See section 6. The rider app has its map on its home, and the trial does not know the way there (`Q-184`) |
| Try the maps, the lists and the forms of the panel in a browser of this computer, in three minutes | `python tools/browser_trial.py`. See section 6 |

`tools/ci.py` prints every command before it runs, so a failed step can be repeated alone.

## 3. Map of the repository

| Path | What it holds |
| --- | --- |
| `Taxi.slnx` | The solution: every project of `src/` and `tests/` |
| `src/Taxi.Host` | The web application. It lists the modules, starts them, and does once what holds for every request: context, caller, errors, logs, the check of the panel, the description of the interface, health |
| `src/Taxi.Shared` | What modules may know of each other: contracts, events, errors, settings, primitives, `IModule` and the names of the modules |
| `src/Taxi.Persistence` | What the `Infrastructure` of every module uses to store data: conventions, migrations, outbox, inbox and dispatcher. `Store/` has the one connection to the fast store |
| `src/Taxi.Modules.<Name>` | One module. There are nine |
| `src/Taxi.Modules.Admin/Api/` | The pages of the panel. `Panel/` has the layout, the texts and what all pages share, and each other folder has the pages for the work of one module. `Catalog/` has the service types, the vehicles, the zones, the fare rules and the places, and `Messaging/` the texts of the notifications |
| `src/Taxi.Shared/Catalog` | What another module may ask the module `Catalog`: about a service type, a vehicle, a zone and the service area, about a fare by a version, and about the estimate of a rider. It also has how a module says that it uses a record |
| `src/Taxi.Modules.Catalog` | Beside the maps and the places: the records of the catalog. Their rules are in `Domain/`, their services with the one lock in `Application/Records/`, their tables in `Infrastructure/Records/` |
| `src/Taxi.Modules.Catalog/Domain/FareCalculation.cs` | The one calculation of a fare. The versions of the fare rules are in `Application/Fares/` and `Infrastructure/Fares/`, the estimates of the riders in the folders `Estimates/` beside them |
| `src/Taxi.Shared/Trips` | What another module may ask of a trip, what it hears of one, the states, and the reasons with their texts |
| `src/Taxi.Shared/Tracking` | What another module may ask about the places and the presence of drivers, and the message with a place for the rider |
| `src/Taxi.Modules.Tracking` | The locations of the drivers. The clock of a phone and the verdicts are in `Domain/`, the writer in groups and the questions in `Application/`, the keys of the fast store in `Infrastructure/NewestPoints.cs` |
| `src/Taxi.Modules.Tracking`, the way of a ride | `Domain/CleanedTrace.cs` cleans a trace, `Application/TraceMeasurement.cs` measures it, and `Infrastructure/TraceStore.cs` is the one reader of a trace, from the points and from the tracks |
| `src/Taxi.Modules.Tracking`, the months | `Domain/PointMonth.cs` names a partition, and `Application/MonthsAhead.cs` makes the next ones. `Domain/LocationTrack.cs` and `TrackForm.cs` are a track and its bytes. `Application/Compaction.cs` has the steps of a compaction, and `Infrastructure/CompactionStore.cs` what each does in the database |
| `src/Taxi.Modules.Dispatch` | Finds the driver of a trip. `Application/SearchRound.cs` leads the searches, `Candidates.cs` chooses who is asked, `Offers.cs` sends and ends the offers, `OfferAnswers.cs` has the acceptance, `StaffDispatch.cs` the offer of staff, and `SearchesOfTrips.cs` hears of the trips. `DriverWork.cs` says who is available, and `PresenceRound.cs` who went silent. `Domain/` has the numbers of a search, the states of an offer and the order of the candidates |
| `src/Taxi.Shared/Dispatch` | The wish of a driver, the messages for his app, the three events of the dispatch, and `IStaffDispatch` for a page of staff |
| `src/Taxi.Modules.Trips` | The trip. The one function that moves it is in `Domain/Trip.cs`, and who may take which step stands in `TripRules.cs` beside it. `Application/TripSteps.cs` is its only caller, and says in which order the locks are taken. The code of a trip is in `TripCodes.cs` with its table in `Infrastructure/TripCodeStore.cs`, its SMS in `CodeMessages.cs`, the rating in `TripRatings.cs`, the history and the invoice in `TripHistory.cs`, and what each party sees in `Domain/TripSight.cs`. `Domain/EndPress.cs` finds the end of a ride from the press of the driver. The paths are in `Api/` |
| `src/Taxi.Modules.Messaging` | What people hear: the channel, the SMS, the notifications and their pushes. `Domain/NotificationKinds.cs` has every kind with its texts, `Domain/KindText.cs` reads a text. In `Application/Notifications/` are the handlers of the events, the lists, the round with its steps and the texts of staff. `Infrastructure/Fcm/` is the client of FCM |
| `src/Taxi.Shared/Messaging` | `ISmsSender`, the two messages about notifications and alerts, and the texts for the page of staff |
| `src/Taxi.Modules.Identity/Application/PushTokens.cs` | The push token of a device. What another module may ask of an account is in `AccountContacts.cs` and `FirstNames.cs` beside it, and the rule of a first name in `Domain/FirstName.cs` |
| `src/Taxi.Modules.Identity`, the registration and the deletion of a rider | `Domain/Document.cs` says which version is in force. In `Application/`, `SampleDocuments.cs` has the sample texts, `Consents.cs` the acceptance and the one place that makes an account active, `CodeRequests.cs` and `CodeUse.cs` the codes with their purpose, `AccountDeletion.cs` the one step of a deletion, and `NumberFingerprints.cs` what stays of a number. `Infrastructure/NumberKeys.cs` has the number key, and `FirstRows.cs` what a server writes at its start |
| `src/Taxi.Modules.Identity`, the saved addresses | `Domain/SavedAddress.cs` with its types, its order and the rules of a description, `Application/SavedAddresses.cs` with the steps, `Application/AddressSettings.cs` with the limit, and `Api/SavedAddressEndpoints.cs`. The triggers are in the migration `SavedAddressesGoWithTheAccount` |
| `apps/rider/lib/screens` | The main map, the trip, the search, the pin, the saved addresses with their form, the registration, a document, the profile and the deletion. What they know is in `lib/state` beside it, and what several of them show in `lib/components`. `lib/rider_places.dart` has the places behind the home |
| `apps/rider/lib/state`, the request of a trip | `trip_points.dart`, `trip_estimate.dart`, `trip_request.dart` and `open_trip.dart`, in the order in which a rider meets them. `components/service_choice.dart` and `components/trip_words.dart` show them |
| `apps/rider/lib/state`, a trip with a driver | `driver_place.dart` has the newest place of the driver and whether the signal is lost, `driver_way.dart` the way to the next point with its time, and `map_lead.dart` whether the app still leads the map |
| `apps/rider/lib/components`, a trip with a driver | `driver_card.dart`, `driver_signal.dart`, `trip_code.dart` with the button that calls, `final_fare.dart` and `rating_form.dart`: the parts of `screens/trip_screen.dart`, one file for each. The cancellation is a screen of its own, `screens/cancellation_screen.dart` |
| `packages/ui/lib/src/components/call_button.dart`, `packages/ui/lib/src/theme/vehicle_colours.dart` | The button that opens the phone app, for both apps, and the dot for the name of a colour |
| `packages/core/lib/src/testing/played_trips.dart` | The played trips of the server: a driver who takes one, drives, arrives, starts, ends and is paid, a new code, and a rating |
| `apps/rider/tool` | The pictures of the app, the trials `waiting` and `ride`, and `rider_of_trial.dart` with what both trials share |
| `src/Taxi.Modules.Payments` | One payment for each trip that was completed. The module makes it from the event |
| `src/Taxi.Shared/Requests`, `src/Taxi.Host/Requests`, `src/Taxi.Persistence/Requests` | A request that is sent twice: the interface, the check before the endpoint, and the kept answers with their removal |
| `src/Taxi.Shared/Api/CursorList.cs` | The part of a list that an app asks for, and its cursor |
| `src/Taxi.Shared/Primitives/DamascusTime.cs` | The one place that turns a moment into a day and a time in Damascus, and back |
| `src/Taxi.Modules.Admin/Api/Panel/MapLibre` | The files of MapLibre GL JS as its project publishes them, with their licence, and `files.json` with the version and the hashes |
| `tests/Taxi.UnitTests` | Logic without a host |
| `tests/Taxi.IntegrationTests` | Tests that start the host in memory, with a real database in a container, and with a real fast store when a test asks for one |
| `tests/Taxi.ArchitectureTests` | The rules of section 5 |
| `tests/Taxi.IntegrationTests/Trips` | The tests of a trip. `TripHost` starts a server with a played route service and plays the dispatch. `TripRows` makes trips without a request, `ChosenDigits` chooses the codes, `PlayedSms` is a provider that fails or waits, and `Races` lets two sides meet a hundred times. `DriveAsync` of `TripHost` sends the points of a drive, and `PlayedRoads` beside the tests of the catalog plays the match and the routes |
| `tests/Taxi.IntegrationTests/Tracking` | The tests of the points and the tracks. `PointHost` has a clock in the year 2031, away from the partitions of the real months, and `WatchedCompactionStore` stands between the steps of a compaction |
| `tests/Taxi.IntegrationTests/Dispatch` | The tests of the dispatch. `SearchHost` starts a server that looks for drivers, and `SearchRows` makes searches and offers without the module `Trips` |
| `tests/Taxi.IntegrationTests/Messaging` | The tests of the notifications. `NoticeHost` starts a server whose round and whose events run only when the test asks for them, with a played push service and questions that a test lets fail. `PlayedFcm` plays the two servers of Google |
| `tests/Common` | Tests that every test project runs, such as the culture of the run, and the way to a file of the repository |
| `apps/rider`, `apps/driver` | The two apps, Android only for now |
| `packages/core` | `taxi_core`: the client of the interface, the time of the server, the realtime channel, the session, the settings, the errors, the log of the phone. No screen |
| `packages/ui` | `taxi_ui`: the theme, the components, the texts of both apps with the forms of their numbers, the screens that both share, the start and the navigation |
| `packages/driver_location` | `taxi_driver_location`: records the location of the driver, keeps the points on the phone and sends them, also while the app is hidden. Only the driver app names it. No screen |
| `packages/own_location` | `taxi_own_location`: where the phone of the rider is, only while a screen shows it. It keeps nothing. Only the rider app names it. No screen |
| `packages/maps` | `taxi_maps`: the map of both apps with markers, a line, a pin and its credit line. One file of it, `lib/src/library/maplibre.dart`, names the map library |
| `maps/` | The sources of the maps: the area, the list of the downloads, the source of the styles, the layers that a build has, the version of the search program and its data, the two lists of cases, the configuration of the service and the compose file of all three. `maps/out/` holds what the tool makes, and git ignores it |
| `apps/permissions.json` | Every permission of each app, with its reason |
| `db/` | `bootstrap.sql` prepares an empty database. `<schema>.sql` is what the migrations of a module do, for the review |
| `api/openapi.v1.json` | The description of `/api/v1`, as the server gives it |
| `api/realtime.v1.json` | The description of the hubs and of their events, as the server gives it |
| `compose.dev.yaml` | The database and the fast store of a developer |
| `store/` | How the fast store runs, for a developer, the tests and an environment: `valkey.conf`. `users.dev.acl` has the hash of the password of local development |
| `deploy/` | The environments. `server/` and `proxy/` build our two images. `compose.yaml` has the containers, `environments/` the tracked settings of each environment, `registry/` the registry of a host, `host/` what runs on a host, `box/` the host of the rehearsal, `tests/` the tests of the stage `deploy`. `deploy/<name>.local.json` describes a host, and git ignores it |
| `tools/ci.py`, `tools/spec_check.py` | The pipeline, and the checker of the documents |
| `tools/db.py`, `tools/api.py` | The files of `db/` and `api/` |
| `tools/client.py`, `tools/texts.py` | The files that a tool writes for the apps: the client, the types of the events, the class of the texts |
| `tools/app_rules.py`, `tools/apk_check.py` | The rules of the apps, and the check of the built apps |
| `tools/deploy.py` | The environments. `deploy_images.py`, `deploy_proxy.py`, `deploy_host.py`, `deploy_box.py`, `deploy_neighbour.py`, `deploy_scan.py`, `deploy_trial.py`, `deploy_rehearsal.py` and `deploy_rehearsal_shared.py` are its parts |
| `tools/maps.py` | The maps. `map_sources.py`, `map_tiles.py`, `map_fonts.py`, `map_style.py`, `map_services.py` and `map_cases.py` are its parts |
| `src/Taxi.Host/TrialCatalog.cs` | The records that the trial of a whole trip needs. They are made through the services of the panel |
| `tools/pictures.py`, `tools/live_trial.py`, `tools/device_trial.py`, `tools/map_trial.py`, `tools/browser_trial.py` | Five trials that no stage runs. `browser_records.py` is a part of the last one |
| `.github/` | The CI jobs, and how CI installs Flutter |
| `docs/`, `reports/` | Specification, plans, decisions and reports. See the [documentation map](../README.md) |

### Build rules of the server

- `Directory.Build.props` holds the rules for every project: `net10.0`, nullable reference types, warnings are errors, code style in the build. A project file repeats none of them.
- `Directory.Packages.props` holds every package version. A project names a package without a version.
- After a change of a package, run `dotnet restore Taxi.slnx` and commit the changed `packages.lock.json` files. CI restores in locked mode and fails when they do not match.
- Nothing formats, parses or compares with the culture of the machine. The analyzers refuse a call without a culture, and the tests run under `ar-SA` and `en-US`.

### Dart workspace

- The root `pubspec.yaml` lists the seven members, two apps and five packages. There is one `pubspec.lock` and one `analysis_options.yaml`, both in the root.
- After a change of a dependency, run `flutter pub get` and commit `pubspec.lock`.
- An app imports packages and never the other app. A package never imports an app. The analysis refuses an import that the `pubspec.yaml` of the member does not name.
- **A package of others:** first look at its page. It must be maintained, free for commercial use, and work on Android and iOS, and it must speak to no other service. Then add it to its member, and to the list `MEMBERS` in `tools/app_rules.py`. The stage `apk` shows whether it brings a permission along.
- `flutter test` in a member uses a server that the test plays, `PlayedServer`, and a clock that the test moves. No test needs a network or waits for real seconds. The helpers are in `package:taxi_core/testing.dart` and `package:taxi_ui/testing.dart`, which no app may import.
- A new member gets `resolution: workspace`, a line in the root `pubspec.yaml`, a line in `PACKAGES` of `tools/ci.py`, and one in `MEMBERS` of `tools/app_rules.py`.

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

They are tests, so a change that breaks a module border fails the job `server`. The name of a test begins with its rule: `ARCH_4_…`. ARCH-1 to ARCH-10, ARCH-13 and ARCH-14 are in `tests/Taxi.ArchitectureTests`. ARCH-11 and ARCH-12 are in `tests/Taxi.IntegrationTests/Panel/PanelRuleTests.cs`, because they ask the running server for its pages.

| Rule | Says | How it is tested |
| --- | --- | --- |
| ARCH-1 | A module project references `Taxi.Shared` and `Taxi.Persistence`, and no other project | The project files are read |
| ARCH-2 | `Taxi.Shared` references no project, `Taxi.Persistence` only `Taxi.Shared`, and only tests reference `Taxi.Host` | The project files are read |
| ARCH-3 | A module assembly references no other module and not the host | The references of the built assembly |
| ARCH-4 | Every type is the entry type or in a layer, and a layer uses only what the table above allows | The types of the built assembly, with the code inside the methods |
| ARCH-5 | `Domain` uses no type of ASP.NET Core, EF Core, Npgsql, Redis or `Taxi.Persistence` | The same |
| ARCH-6 | `Taxi.Shared` uses no type of EF Core, Npgsql or Redis | The same |
| ARCH-7 | A module has one entry type with its own name, and the host lists the nine modules once each | The built assemblies, and the project files |
| ARCH-8 | In a module, only `Infrastructure` and the entry type use EF Core, Npgsql or `Taxi.Persistence` | The types of the built assembly |
| ARCH-9 | A module has at most one database context, and every table of it is in the schema of the module | The assemblies, and the models of the contexts |
| ARCH-10 | No source project reads the clock of the computer. The time comes from `TimeProvider` | The code inside the methods. The one line that names the clock is in `Program.cs` |
| ARCH-11 | Every page and every action of the panel names a permission that exists, or is in one of the two lists of `PanelRules` | The endpoints of the server |
| ARCH-12 | Every page and every action of the panel names its HTTP method, and nothing switches the check of the token off for a `POST` | The same, and a request without the token to every action |
| ARCH-13 | Only `Messaging` and the host use a type of SignalR. Every other module sends through `IRealtimeSender` | The types that the built assembly names, also inside the methods |
| ARCH-14 | Only `Taxi.Persistence`, the host, the `Infrastructure` of a module and `Messaging` use a type of the client of the fast store | The same, with the attributes and the types of a catch clause |

- The tests find the module projects on the disk. A new one is checked without a change of the tests.
- `tests/Taxi.ArchitectureTests/Sample` breaks the rules about types on purpose. `TypeRulesTests` expects each violation there, so the rules cannot go silent.
- One more rule has no number, because it belongs to one module: `Only_one_function_sets_the_state_of_a_trip`. It reads the code of every project and names each method that sets the state of a trip, also through EF Core or through SQL. `Trip.Take` is the only one.
- When a rule of the server fails, the message names both types: `Taxi.Modules.Trips.Domain.Trip uses Taxi.Modules.Trips.Infrastructure.Store`. Move the type or put an interface between them. Do not change the rule: it changes only through a decision in the [register](../DECISIONS.md).


### Rules of the apps

`tools/app_rules.py` checks them in the stage `apps`. The message begins with the rule and names the file and the line. `tools/tests/test_app_rules.py` breaks each of them on purpose.

| Rule | Says | Exception |
| --- | --- | --- |
| APP-1 | A member names only the packages of its line in `MEMBERS`. Only `taxi_core` names a package of the network or of the storage. Only `taxi_driver_location` and `taxi_own_location` name the package of the location, and only the first one names the package of a queue. Only the driver app names `taxi_driver_location`, and only the rider app names `taxi_own_location`. Only `taxi_maps` names the map library, and only its file `lib/src/library/maplibre.dart` imports it. An app never names the other app, and nobody imports `testing.dart` or the inside of another member. Nothing loads a picture or a font from another site | None |
| APP-2 | No side has a fixed name, so every screen turns with its language: `start` and `end`, never `left` and `right` | None |
| APP-3 | No text for a person stands in the code. Both ARB files have the same keys and the same placeholders | The credit line of the map in `taxi_maps`, which its licence fixes |
| APP-4 | A colour, a text style and a font size stand only in `packages/ui/lib/src/theme/` | None |
| APP-5 | Only `packages/core/lib/src/log/app_log.dart` writes to the log of the phone. No `print`, no `debugPrint`, no log of a package | One file that Flutter writes and git ignores |

A rule changes only through a decision in the [register](../DECISIONS.md).

## 6. The first start, and the database

1. `docker compose -f compose.dev.yaml up -d --wait` starts PostgreSQL with PostGIS on `127.0.0.1:5442` and the fast store on `127.0.0.1:5443`. The first time the database runs `db/bootstrap.sql`.
2. `dotnet run --project src/Taxi.Host` applies the migrations and starts the server.
3. `http://localhost:5135/health/ready` answers 200, and `http://localhost:5135/openapi/v1.json` shows the interface.

To begin again with an empty database: `docker compose -f compose.dev.yaml down --volumes`.

**The fast store** is Valkey, which speaks the protocol of Redis. It holds the newest place of each driver, and the messages of the realtime channel pass through it. Everything in it is in its memory alone, so it begins empty after each start, and the server builds it again. A server works without it: it answers from the tables, says 503 at `/health/ready`, and has no realtime channel until the store is back. To look into the store of your computer: `docker compose -f compose.dev.yaml exec store valkey-cli`, then `AUTH server local-dev`. The keys begin with `taxi-dev:`.

- One database, one schema per module, one context per module. The schema is the name of the module in lower case.
- The base gives every table its form: names in `snake_case`, `timestamptz` in UTC, `numeric(18,2)` with a currency for `Money`, `geography(Point,4326)` for `GeoPoint`. Do not repeat it in a module.
- An entity that people edit implements `IRowVersioned`. A stale save becomes `common.version_conflict` by itself.
- The server and the migrations run as the role `taxi_app`, which is not a superuser. Only `db/bootstrap.sql` needs an administrator. It reads the password of the role from the environment variable `TAXI_DB_APP_PASSWORD`.
- Only in the environment `Development` the server migrates by itself. Elsewhere `Taxi.Host migrate` runs before the new version starts.
- The server needs settings from outside, and does not start without them: `ConnectionStrings:Taxi`. Outside `Development` also `ConnectionStrings:Store` with `Store:Prefix`, which is the first part of every key and of every channel, the signing key and the key of the panel, both below, `Public:Address` and `Public:Proxy`, and the four settings `Maps:…` of section 10.
- **Credentials in the repository** are those of the local database and of the local fast store, in `compose.dev.yaml`, `store/users.dev.acl` and `src/Taxi.Host/appsettings.Development.json`. They open nothing else. No other password enters the repository.

### The first sign-in of an app

1. Start the database and the server as above. For the driver app, create the driver first with `add-driver`. A rider needs nothing.
2. Start the app: see the next part. Type the number.
3. Read the code at `http://localhost:5135/dev/sms`. Nothing is sent. The page exists in `Development`, and in the test environment behind the password of the team.

A number receives three codes in ten minutes. The help button stays hidden until `cfg.app.support_phone` has a number.

### An app on an emulator or on a phone

The address of the server is the build value `TAXI_SERVER_URL`. Only a debug build may leave it out or use an address without TLS. Every other build needs `https://…`, or it shows what is missing.

| Where the app runs | The server | The app, in `apps/rider` or `apps/driver` |
| --- | --- | --- |
| Emulator of Android | `dotnet run --project src/Taxi.Host` | `flutter run`. The emulator reaches this computer at `10.0.2.2`, and a debug build knows that |
| Phone with a cable | The same | `adb reverse tcp:5135 tcp:5135`, then `flutter run --dart-define=TAXI_SERVER_URL=http://localhost:5135` |
| Phone in the same network | `dotnet run --project src/Taxi.Host -- --urls http://0.0.0.0:5135`. Allow it in the firewall for private networks only | `flutter run --dart-define=TAXI_SERVER_URL=http://<address of this computer>:5135` |

- In the third case everybody in the network reaches the server, and also `/dev/sms` with the codes. Use a network that you trust, and prefer the cable.
- **The map** comes from the map service and not from the server. Start it with `python tools/maps.py start`, and run `adb reverse tcp:3200 tcp:3200` for an emulator and for a phone on a cable: the style carries the address `http://localhost:3200`. A phone in the same network without a cable has no map.
- `adb` is in the folder `platform-tools` of the Android SDK. The phone needs the developer options with USB debugging. The oldest Android is 8.0.
- `python tools/live_trial.py serve` starts a server with an empty database of its own and a known driver, for the emulator. Everything is gone after Ctrl+C.

### The test apps

A test app is the same code with the address of the test environment inside. It stands beside the other build on one phone: its identifier ends with `.test`, its name is «تكسي الزبون تجريبي» or «تكسي السائق تجريبي», and its icon is a flask.

```
flutter build apk --release --android-project-arg=testApp=true --dart-define=TAXI_SERVER_URL=https://<public name>
```

- Only a release build becomes one, and it takes an address with TLS alone. The Gradle property `testApp` adds the ending and the folder `android/app/src/testApp/res`.
- Until PLAN-44 the key of a debug build signs it. Each computer has another one, so remove an app of another computer before you install yours.
- `TAXI_TEST_NAME=<public name> python tools/ci.py apk` builds both apps, with the port behind the name where it is not 443, into `build/test_apps` and checks them. The pipeline does it on `main` when the test environment exists.

### The sending of the location on a device

`python tools/device_trial.py` tries it with one emulator, or with one phone on a cable. It starts a server of its own, installs the debug build of the driver app, signs the driver of the trial in and answers the questions of Android. Then it hides the app, switches the screen off, waits, and prints what `location-report` says.

| Part | What happens | Minutes |
| --- | --- | --- |
| `asks` | The words, the two questions, the notification. Every run begins with it | 1 |
| `trip` | In a trip, with the app hidden and the screen off | 10 |
| `offline` | The same without a network. All points of these minutes arrive afterwards | 3 |
| `path` | Outside a trip, while the vehicle moves | 5 |
| `manager` | In a trip, with the location manager of Android, which the app takes on a phone without Google Play services. On a phone that has them, the manager can still take the places from them | 5 |

- Name the parts that you want: `python tools/device_trial.py trip offline`. `--quick` waits one minute for each: it tries the tool, and its numbers do not count.
- **Emulator:** start one first. The tool feeds it with made-up places.
- **Phone:** connect it with a cable, allow USB debugging, and stay near it, because it can ask you to unlock it. It measures by itself, so nothing is fed. Take the computer along and drive for `path`: a phone that stands still sends only one point in 30 seconds there. The connection goes through the cable. `--environment <name>` takes the test app to an environment instead, over the mobile network: see "The gate G0" in section 11.
- The tool removes the app at the end and changes nothing else on a phone. Its pictures are in `build/device_trial`.

By hand: start the server and the driver app as above, sign in, switch "إرسال الموقع" on, hide the app, and run `location-report` for the number of the driver.

### The map on a device

By hand: start the server, the map services and an app as above, and sign in. The home of the rider app is the map. In the driver app press "الخريطة" on the home, move the map, and set the start and the end under the pin.

`python tools/map_trial.py` does it for the driver app in both languages, with a server of its own. **It does not know the rider app any more,** whose temporary screen is gone since PLAN-23. Look at the main map by hand, as the next part says (`Q-184`).

- It takes pictures of the first view, of a street and of a route, into `build/map_trial`. **Look at each:** the Arabic names are joined and run from right to left, the line lies below the names, and both markers and the credit are there.
- It counts what the app asks of the map service, and reads from Android how many bytes of the app left the device by a way of their own. That number has to be 0.
- It stops the map service and starts it, and exchanges the build and goes back. So the trial needs two builds, and nobody else may use the map services meanwhile.
- `--environment <name>` takes the test apps to an environment: the sign-in, the first view and a street. See section 11.
- **Emulator:** start it with `-gpu host`. With the drawing by software, which an emulator without a window takes by itself, the map has no names.

### The location of a rider on a device

**Nobody has tried it yet:** the tests play the phone. PLAN-44 has a phone. By hand, with the rider app as above:

1. Sign in. The home says what the location is for. Before the press of «السماح بالموقع» Android asks nothing.
2. Press it, and allow the precise location. The own mark comes, the map goes there, and the pickup point has a name.
3. Do it again with the approximate location, with "deny", and with "deny" twice. The home shows another sentence each time, and the pin works in all of them. `adb shell pm reset-permissions` or a new installation begins anew.
4. Switch the location of the phone off and on while the app is open.
5. Hide the app, and look at `adb shell dumpsys location`: no request of `dev.taxi.rider` is left. The same holds on the profile.
6. An emulator takes its place from its own window, "Extended controls", "Location".

What only a phone can show: how long the first location takes without Google Play services, whether it is accurate to 100 metres inside a house, what the questions of an older Android look like, and the 4 seconds of N-38.

### A request on a device

**Nobody has tried it yet:** the tests play the phone, and the trial `waiting` has no screen. PLAN-44 has a phone. By hand, with the rider app on a phone or an emulator, against a server as above with the map services, or with the rider test app against the test environment:

1. The server needs records for a trip: `trial-catalog <phone of a driver> <latitude> <longitude>`, as in section 11. Its fare rule begins with the next full minute.
2. Sign in, put the pin near that place, and choose a destination. The sheet shows the service types with their fares, and the map the line.
3. Press «طلب الرحلة». The app goes to the place of the trip, and the time of the search runs. Go back, and use the link on the home.
4. Cancel, and request again. Then wait for the whole search time without a driver: «لا يوجد سائق متاح الآن», and «الطلب من جديد» leads to the home with both points.
5. Set the clock of the phone an hour ahead and an hour behind, with the app open. The estimate ends after the same time, and the search counts on.
6. Take the phone off the network before the press, and try again with it. There is one trip.
7. Switch the records off at the end: `trial-catalog off`.

What only a phone can show: whether the sheet leaves enough of the map on a small screen, what happens to the channel while the phone sleeps, and how the time of a search looks after it woke up.

### A trip with a driver on a device

**Nobody has tried it yet:** the tests play the phone, and the trial `ride` has no screen. No phone has shown the place of a driver, called a number or sent a rating. PLAN-44 has phones and a vehicle.

The driver app has no screen for an offer and for the steps of a trip before PLAN-28 and PLAN-29. Until then a person plays the driver with requests, as `live_trial_ride.dart` does through `packages/core`. By hand, with the rider test app on a phone against the test environment:

1. Make an invented driver with `add-driver` and the records with `trial-catalog`, both as in section 11. Wait for the next full minute.
2. Sign the driver in with `POST /auth/otp/request` and `POST /auth/otp/verify`. The code stands at `/dev/sms`. Then `POST /driver/online`, and `POST /driver/locations` with a place beside the pickup point. Repeat the place at least once in 30 seconds.
3. Request the trip on the phone. Read `GET /driver/offers/current`, and take the offer with `POST /driver/offers/{id}/accept`. The phone shows the driver, the vehicle and the code. Compare the code with the SMS at `/dev/sms`.
4. Send places along a road. The vehicle moves, and the arrival time changes at most once in 15 seconds. Stop for longer than `cfg.tracking.signal_lost_s`: the sheet says that the signal is lost, and since when. Move the map with a finger: it stays where you put it.
5. Press «اتصال بالسائق». The phone app opens with the invented number. **Do not call it.**
6. `POST /trips/{id}/arrive` within the radius of the pickup point, `/start` with the code, `/end`, and `/cash-payment` with the amount of the final fare. Look at the phone after each.
7. Rate the trip on the phone. Then request another one, take it, and cancel it with «تأخر السائق».
8. Take the phone off the network in the middle of a trip, and bring it back. Lock it for some minutes, and unlock it.
9. Switch the records off at the end: `trial-catalog off`.

What only a phone can show: how a vehicle looks that moves in steps, whether the code and the button are easy to find at the kerb, how large the sheet is beside the map, and what a place says after the phone slept.

### The map of the panel in a browser

`python tools/browser_trial.py` takes Chrome, Edge or Chromium of this computer, without a window and with a profile of its own that is gone afterwards. It needs the running map services. Two staff members of the trial set their accounts up, sign in, and do this in both languages:

- opens `/admin/map` and the trial page, and picks a place;
- adds a service type, a vehicle type and a vehicle, after a wrong field and after a vehicle with too few seats;
- draws a zone with six clicks, drags a corner, adds one in the middle of a side, removes one, saves, and finds the same corners again;
- draws a border that crosses itself, and finds the mark at the crossing, first from the script and then from the server;
- picks a place of the company, saves it, changes it and removes it;
- types the corners of a zone while no script runs;
- prepares a fare rule as an accountant, after an amount with three decimals, and finds no way to publish it. In a browser of their own an administrator publishes it, not without a reference, makes a second version from it, publishes that one and withdraws it.

The tool lists every request, stops at a breach of the content policy or when a map does not fill its area, and puts the pictures into `build/browser_trial`. **Look at each.** It is no test: a change of the drawing needs a run by hand.

By hand: sign in to the panel. The home page has a link to each page that you may open. The addresses are `/admin/map`, `/admin/service-types`, `/admin/vehicle-types`, `/admin/vehicles`, `/admin/zones`, `/admin/fare-rules` and `/admin/places`. Without the map services all of them work, and a map stays empty. To see every ability of the map, open `http://localhost:5135/admin/map/trial`, which exists in `Development` only. Its query shows each ability: `?place=33.51,36.28&zoom=13&marker=start,33.51,36.28,Here&line=<line of a route>`.

`python tools/browser_trial.py --environment <name>` opens the panel of an environment, with a staff member of its own. It looks at `/admin/map` alone there. The trial page does not exist in an environment, and a zone would change where every trip of it can start. With `--slow` every request takes the time of a bad line, and `deploy.py rehearse shared` does it so.

A security program can put a script of its own into every page of a browser of its computer, and widen the content policy for it. The trial lists such requests apart.

### The first sign-in to the panel

You need an authenticator app on your phone, such as Google Authenticator or Microsoft Authenticator.

1. Start the database, then create an administrator. The command also applies the migrations in `Development`:
   `dotnet run --project src/Taxi.Host -- add-staff sara SystemAdmin "Sara Haddad"`. It prints a link, once.
2. Start the server with `dotnet run --project src/Taxi.Host` and open the link. Choose a password of 12 characters or more, scan the picture with the app, and type its code. **Keep the recovery codes:** they are shown once.
3. Open `http://localhost:5135/admin` and sign in with the user name, the password and the code of the app.

- Use the name `localhost`. The cookies travel only over TLS, and a browser makes an exception for this name. With the address of the computer in the network the sign-in begins again and again.
- The code depends on the time. When a right code is refused, compare the clocks of the phone and the computer.
- Another role: `OperationsSupervisor`, `Accountant`, `CustomerService` or `Auditor`. Several with commas and no space.
- The command works in every environment. Outside `Development` the link has the public address of the environment. It is also the way back when no administrator can sign in any more.
- The link was lost or is over: until PLAN-34 there is no page that makes a new one. Create another account with another user name.

### The signing key

One key signs the access tokens and protects the stored codes. Whoever has it can sign in as anybody.

- In `Development` the first start creates it in the folder of the user, outside the repository: `%LOCALAPPDATA%\taxi-development\signing-key`, on Linux `~/.local/share/taxi-development/signing-key`. Delete the file for a new one.
- Elsewhere it is the setting `Identity:SigningKeys:Current`, as an environment variable `Identity__SigningKeys__Current`: base64 of at least 32 random bytes, from `openssl rand -base64 32`. It never enters a file of the repository, a log or a message.
- **To change it:** set `Identity:SigningKeys:Previous` to the old key and `Current` to a new one, on every server, and start them again. After one hour remove `Previous`. No session ends. With several servers, first give all of them the new key as `Previous`, so that each one accepts what another one has signed already.
- **When it was stolen:** set a new `Current` and no `Previous`. The apps refresh their sessions by themselves, and the open codes end.

### The keys of the panel

The framework makes the keys that protect the cookies and the forms of the panel, the secrets of the second step of staff with their recovery codes, and the codes of the open trips. They are in `identity.panel_keys`, so every server has them and a restart loses nothing. In the table they are encrypted with one more key, which only the configuration has: a copy of the database alone opens nothing.

- In `Development` the first start creates that key beside the signing key, in the file `panel-key` of the same folder. **It belongs to the database:** without it the server refuses the rows of `identity.panel_keys`. Delete the file only together with the database.
- Elsewhere it is the setting `Identity:PanelKeys:Current`, as an environment variable `Identity__PanelKeys__Current`: base64 of at least 32 random bytes, from `openssl rand -base64 32`. Keep a copy where the copies of the database are not. When it is lost, every staff member needs a new second step, and no code of an open trip can be read any more. Such a trip counts as one with a locked code: its driver reads `trips.code_locked`, staff hear of it at the first try, and issue a new code. No other trip is touched.
- **To change it:**
  1. With several servers, first give every one of them the new key as `Identity:PanelKeys:Previous`, and start them again.
  2. Set `Current` to the new key and `Previous` to the old one, on every server, and start them again. At its start a server writes the entries of the table again with the new key.
  3. Remove `Previous` on every server and start them again. Nobody has to sign in again, and no second step is lost.
- When step 3 came too early, the panel answers with an error, and the log says that no key opens the entries. Set `Previous` again. Nothing is lost.
- The signing key above has nothing to do with staff. Its change ends nothing in the panel.

### The number key

When a rider deletes the account, the server keeps a fingerprint of the number: for a block by staff, and for the limit of the messages. The number key makes the fingerprint, so that nobody can try all numbers with a copy of the database.

- A server makes it once, at its first start, in `identity.number_keys`. Nobody sets it, and no configuration has it. The keys of the panel protect it, so the three steps above keep it as it is.
- **When it cannot be read,** the log has an error with `The number key cannot be read`. Riders sign in and register as before. A block of a deleted account is not seen, and nobody can delete an account: `common.temporarily_unavailable`. Bring the key of the panel back.
- When the key of the panel is lost for good, every fingerprint is worth nothing. Nothing replaces the number key by itself, and there is no command for it yet (`Q-172`).

## 7. How to add something

The module `Admin` is the example for every list.

### A table and its migration

1. Write the entity in `src/Taxi.Modules.<Name>/Domain/`. Its key is `Guid.CreateVersion7(clock.GetUtcNow())`.
2. The first table of a module: write `Infrastructure/<Name>DbContext.cs` from `ModuleDbContext`, and call `services.AddModuleDbContext<…>(Name)` in the entry type.
3. Add a `DbSet` with a plural name, and the indexes in `ConfigureModel`.
4. Run `python tools/db.py add <Name> <WhatChanges>`. Read the new part of `db/<schema>.sql`: that is what happens to the data.
5. Commit the migration and the file together.

### A table that the database keeps from a change

A trip event and a payment are never changed, and a trip is never deleted. The audit log is the same. The migration `TripsAndTheirEventsStay` in the module `Trips` is the example.

1. Make the table with one migration, and an empty second one with `python tools/db.py add <Module> <WhatStays>`. Write the SQL into it by hand, with the way back in `Down`.
2. **A trigger** `BEFORE UPDATE OR DELETE OR TRUNCATE … FOR EACH STATEMENT` calls a function that raises an error with `insufficient_privilege`. The role of the application owns the table and could give itself every right again, and the trigger refuses it all the same.
3. **`REVOKE`** the same rights from `CURRENT_USER`. It never gives a new right to anybody.
4. Run `python tools/db.py script`, and look for the trigger in `db/<schema>.sql`.
5. A test sends the forbidden SQL twice: as the application is, and after a `GRANT`. See `TripTableTests`.

When only some rows stay as they are, the trigger is `FOR EACH ROW WHEN (…)` and nothing is revoked. `EndedTripsStay` in the module `Trips` is the example: a trip changes until it has ended.

### An event and its handler

1. The event is a record that implements `IDomainEvent`, with a name `<module>.<entity>.<past verb>.v<n>`. When another module handles it, it stands in `src/Taxi.Shared/`.
2. The first event of a module: call `modelBuilder.MapEvents()` in `ConfigureModel`, and add the migration.
3. Publish it with `IEventPublisher.PublishChange(…)` before the save of the change. The event is stored exactly when the change is.
4. The handler implements `IHandles<T>`. Register it in the entry type of its module: with `AddInboxEventHandler<TContext, TEvent, THandler>` when it writes to the database, and with `AddEventHandler<TEvent, THandler>` when it writes nothing.
5. A handler can be called twice, and an exception means "again later". It has 30 seconds. After 12 failures the event is parked, with a log line of the level `Error`.
6. A change that is more than a new optional property is a new event, `.v2`.

### An event of the realtime channel

The channel only makes a change arrive sooner. Whatever an event says can also be read through REST. `ChannelTested` in `src/Taxi.Shared/Realtime/` is the shortest example.

1. Add the name to the hubs in [02-conventions.md](../spec/02-conventions.md) section 2.
2. Write a record that implements `IRealtimeEvent`, in the module that sends it or in `src/Taxi.Shared/`. Its `EventType` names the module, the event, the version, the hubs, and `HoldsSecret: true` when the data has a secret such as a trip code. Register it with `services.AddRealtimeEvent<T>()` in the entry type of the module.
3. Send it with `IRealtimeSender`, in one of two ways:

| Way | For | What happens |
| --- | --- | --- |
| `SendWithChange(receiver, subject, data)`, before the save and in its scope | Every change that a person should see | It is stored with the change, and arrives at least once. The messages about one subject arrive in their order |
| `await SendNowAsync(receiver, subject, data, …)` | A value of which only the newest counts, such as a position. **Every secret** | It goes to the open connections, is stored nowhere, and may be lost |

4. The receiver is `RealtimeReceiver.Rider(id)`, `Driver(id)` or `StaffWith(permission)`. The subject is `RealtimeSubject.Trip(id, sequence)` or `Record(kind, id, sequence)`, and `sequence` is the row version after the change. An app drops what is older than its state.
5. The first event of a module needs `modelBuilder.MapEvents()`, as above, because a message with a change travels in the outbox of the module.
6. Run `python tools/api.py write` and `python tools/client.py write`. Read the change of `api/realtime.v1.json`, and commit it with `packages/core/lib/src/client/realtime_events.dart`.
7. A change that is more than a new optional property is a new `Version`. An app ignores a version that it does not know.

`RealtimeServer` and `ChannelClient` in `tests/Taxi.IntegrationTests/Realtime/` open connections of riders, drivers and staff. A page of the panel connects to `/admin/hub` with its cookie and receives by its permissions.

### The first event of a connection

`ChannelOpened` is the first event of every connection, on each of the three hubs. The server sends it when the connection has joined its groups. Before it a message can be missed, and after it none is.

- **An app** has nothing to do: `RealtimeChannel` says that it is connected when this event is there, and everything that reads after a reconnection waits for that. `PlayedPhone.channel` sends it by itself. With `joinsAtOnce = false` a test holds it back until `join()`.
- **A page of the panel** that opens its hub waits for this event and then reads its state. None does so before PLAN-31.
- **A test of the server** gets it from `ChannelClient`, which waits for it. `Events` leaves it out, and `All` has it.

In an environment the channel goes over the fast store, `Realtime:OverStore`. While the store is away the server closes every connection, and a new one gets 503. A message of `SendNowAsync` is lost then, and one of `SendWithChange` waits. You write nothing for it.

### The fast store, from a module

Take it for a value that is asked often and that a table can say too. It is never the only place of anything.

1. A class in the `Infrastructure` of your module takes `FastStore` and asks with `AskAsync(keys => …)`. The rest of the module sees an interface of its `Application`. ARCH-14 watches this border. `NewestPoints` in the module `Tracking` is the example.
2. Begin each key with the name of the module: `tracking:places`. The server puts the prefix of the environment before it. Touch no key of another module.
3. **No answer is null, and it is no error.** The store is away, full or slow. Decide what the module does then: ask the table, or say that it cannot know. Never answer with an empty list. Do not try again and write no line, because the base does both.
4. Write into the store only after the transaction that stored the value has ended.
5. What must hold together goes into one script of the store. Give each key an end, `EXPIRE`.
6. Write numbers and moments with `CultureInfo.InvariantCulture`, and read them so.
7. Place no secret there, and no name of a person.

In a test, take `TestStore` as a fixture and call `store.AddTo(builder)`. A server of the tests has no store without it. `await StoreSettings.UntilItIsThereAsync(host)` waits for the first look. A test that stops a store starts one of its own with `StoreContainer.StartAsync()`: it has `StopAsync`, `StartAgainAsync`, `HangAsync` and `GoOnAsync`. Test both ways, with the store and without it.

### An error code

1. Add the row to the table in [02-conventions.md](../spec/02-conventions.md) section 5.
2. Declare it as a static `ErrorCode` with its status and its texts in both languages: `common.` in `src/Taxi.Shared/Errors/CommonErrors.cs`, another one in its module.
3. Throw `new AppException(<code>)`. For wrong fields use `Validation`. A module never writes a status or a body.

The tests compare the codes with the table, and refuse a code without Arabic or English.

### A setting

1. Add the row to its table in [06-settings.md](../spec/06-settings.md), and the allowed values to the section "Limits".
2. Declare it once with `Setting.Number`, `Setting.Flag` or another form, and pass it to `services.AddSettings(…)` in the entry type of the module that uses it.
3. Name the app that receives it. Without a name no app does, which is right for a secret or an internal limit. Where one setting may never be above another one, pass their `SettingOrder` too.
4. Read it with `ISettings.GetAsync(…)` each time something begins. Do not keep the value.
5. `Setting.Names` is a list of names with a comma between two of them. It gets the names that may stand there and those that must, as `cfg.messaging.sms_events` does.
6. A feature flag stands in `src/Taxi.Shared/Settings/FeatureFlags.cs`. The endpoints of the feature get `.RequireFeature(…)`, and the server refuses them while the flag is off.

### A path for riders or for drivers

1. Every path under `/api/v1` needs a session, except `/public`, `/webhooks` and `/auth`. A new path is protected without a line of its own.
2. The path decides whose it is: `/rider` belongs to riders and `/driver` to drivers. For the others it does not exist, `common.not_found`. A path of another group is open to both. `.ForRiders()` or `.ForDrivers()` gives it to one.
3. Read the caller with `request.RequireCaller()` from `IRequestContext`: the account, its kind, the session and the device. Take the account from there, and never from the body or the address.
4. A record of somebody else is `common.not_found`: ask the store for the record **and** the account in one query.
5. A rider who has not finished the registration gets `identity.consent_required` before your code runs. Only a path that is part of the registration, and the deletion of the account, get `.OpenWhileRegistering()`. `ConsentTests` has the list of them.
6. A path of an open group that needs a session, like the sign-out, gets `.RequireSession()`.

The rules are in `src/Taxi.Shared/Api/CallerRules.cs`. To end every session of an account, use `Sessions.EndAllAsync` of the module Identity in the transaction that blocks the account.

### A request that is sent twice

An app that got no answer sends its request again. A trip must not be requested twice then, and cash not confirmed twice. The app sends the header `Idempotency-Key` with a UUID, and the server gives every repeat the first answer. `POST /trips` is the example.

1. The path gets `.RequireIdempotencyKey(ModuleNames.<Name>)`, and it needs a session. Its description names the header by itself.
2. The first such path of a module: call `modelBuilder.MapKeptAnswers()` in `ConfigureModel` of its context, and add the migration. The removal of old answers finds the table by itself.
3. The endpoint makes its change inside `IKeptAnswers`:

```csharp
return await answers.OnceAsync(
    request.RequireRepeatable(),
    async () => KeptAnswer.Of(StatusCodes.Status201Created, request.Show(await requests.CreateAsync(wish, cancellationToken))),
    cancellationToken);
```

4. Everything inside runs in one transaction with the stored answer. Ask another module before it, and send nothing at once inside it.
5. A refusal throws, as everywhere, and nothing is kept. The same request is checked again when it comes again.
6. The stored answer may hold places of a person. It is in no log, and it goes after `cfg.security.idempotency_ttl_h`.
7. Give the endpoint `.Produces<TAnswer>(status)`, because the description cannot see the body through a kept answer.

`RepeatedRequestTests` has a test for each rule, with a path of its own.

### A page of the panel

`Api/Panel/CommonPages.cs` in the module `Admin` is the shortest example.

1. The module that owns the data does the work in a service, behind an interface in `src/Taxi.Shared/`. The service gets the `Actor`, and its first line is `actor.Require(Permissions.….…)`.
2. The controller derives from `PanelPages`. It stands in `src/Taxi.Modules.Admin/Api/<Module>/`, with `[Area("<Module>")]`, and its views in the folder `Views` beside it.
3. Every action names its method with the whole address, `[HttpGet("/admin/…")]`, and its permission, `[NeedsPermission(Permissions.….…)]`. The same permission as in the service. Without a permission the page stays closed and ARCH-11 fails.
4. A change is a form with `method="post"` and `@Html.AntiForgeryToken()`. Read the fields with `Field("…")`, not as arguments of the action, because the framework writes those into its log. End with `SeeOther(…)`.
5. A view sets `Panel.Title` and takes its words from `Panel[PanelText.…]`. A new word goes into the enum `PanelText` and into both files, `PanelTexts.ar.resx` and `PanelTexts.en.resx`. No word stands in a view.
6. Let an `AppException` pass, except for wrong fields that the form shows again with 400. The host makes the page of the failure. A missing permission leads to the page `/admin/access-denied` and into the audit log by itself.
7. A sensitive field has `type="password"`, `autocomplete="off"`, `autocapitalize="off"`, `autocorrect="off"` and `spellcheck="false"`.

Test it with `PanelServer` and `Browser` in `tests/Taxi.IntegrationTests/Panel/`. `SignInAsync("Accountant")` gives somebody with this role and an open session.

### A kind of record with its list and its forms

`VehicleTypePages.cs` with `Views/VehicleTypes.cshtml` in `src/Taxi.Modules.Admin/Api/Catalog/` is the shortest example. `ServiceTypePages.cs` has a flag, and `VehiclePages.cs` has lists to choose from.

1. **The service** in the module that owns the record: a page of the list with `PageRequest` and `ListPage`, one record, add, change, delete, and a switch when the record has a flag. Each takes the `Actor` and asks for the permission in its first line. A change takes the row version that the form carried.
2. **The form object** stands beside the interface in `src/Taxi.Shared/`, with a method `Check(Validation)` for its limits. Its field names are the names in the page.
3. **The addresses** are one constant in `PanelRoutes`, and the ends come from `RecordRoutes`: `/new`, `/{id}`, `/{id}/active`, `/{id}/delete`.
4. **The controller** derives from `RecordPages<TRecord>`. It names its address, its permission, its fields, how a record becomes values, and how the typed values become the form object. Each action is one line with its method, its address and its permissions. `[NeedsPermission(a, b)]` opens a page for who has one of the two.
5. `RecordPages` does the rest: 400 and 409 with the form again, 303 after a change, the values as a text for who may only see, the question before a deletion, and the offer to switch off.
6. **The numbers** come from `TypedForm`, which takes both forms of the digits and is the same under every culture. Never read a number of a form with the culture of the server. `ThrowIfUnread` refuses fields that nobody can read, together with the limits. An amount, a day and a time of the day have a kind of field of their own, `PanelFieldKind.Amount`, `Day` and `Time`, and are read with `typed.Amount(…)`, `typed.Day(…)` and `typed.Time(…)`.
7. **The view of the list** writes its table between the parts `_ListTop` and `_ListEnd`, with `Model.Frame`. A name stands in `<bdi>`, and the flag comes from the part `_State`. The form has no view of its own.
8. Add the address to `HomeLinks`. The home page shows it to who may open it, and reads that from the marks of the page.
9. Add the kind to the list in `RecordPageTests`. The tests of who may open and change what, and of an empty list, then run for it. Its own rules, a stale save and a refused deletion need tests of their own, as in `VehiclePageTests`.

**A form without a list of records** derives from `FormPages`, which `RecordPages` stands on: the form with what was typed, the refusals and the stale save. `NotificationTextPages` in `Api/Messaging/` is the example. A long text has the kind of field `PanelFieldKind.Paragraph`, and `PanelForm.Tables` puts tables below the fields, for example with examples.

The page of a list has at most `cfg.admin.page_size` rows. The database filters and counts, with `ListPages.ReadAsync`. A page never reads all rows to show some.

### A record with states

A fare rule is a draft, then published or withdrawn. `FareRulePages.cs` is the example. Do what the section above says, and besides:

1. **`IsOpen(record)`** says whether somebody may still change the record. When it is not open, `RecordPages` shows it as a text to everybody, and gives back a change or a deletion that comes all the same with the refusal of the service. The service decides: it refuses with a code of its own before it compares the row version.
2. **`ShownAsync(record)`** gives what the text says, when that is more than the form.
3. **A step to another state** is a `RecordStep`: the end of its address, the words of its page, when it is possible, and the fields that it needs. `AskStepAsync` shows the page before it, and `TakeStepAsync` takes it. The two actions are one line each, with the permission of the step.
4. **`LinksOf(record)`** gives the links under a record for this reader. Show a step only to who may take it, and only while it is possible.
5. **`TableAsync(record)`** gives a small table under a record, as the comparison of a draft.
6. **`NoticeOf(done)`** gives the words of the list after a step.
7. What a state means at a moment, such as "in force", is calculated from the clock and never stored.
8. In the list of `RecordPageTests` give the kind a record in its open state. The steps and the closed states need tests of their own, as in `FareRulePageTests`, for each of the five roles.

### A moment, a day and an amount on a page

- **A moment** is stored in UTC. `DamascusTime.Write(moment)` gives the text of a page, and `DamascusTime.MomentOf(day, time)` the moment of a form. Do neither by yourself, and never ask the time zones of the computer: some of them still know the summer time that Syria gave up.
- **An amount** is `Money`, a decimal with its code. `PanelView.Write` gives its text, and the page puts it into `<bdi>`. No `double` takes part in a calculation, not in a test either.
- In an Arabic sentence of `PanelTexts.ar.resx` a day and an amount with its code stand between `&#x2066;` and `&#x2069;`. Without these two signs a browser shows `2027-03-01` from its end to its start.

### A page with a drawing

`ZonePages.cs` is the example. The drawing is one polygon.

1. Do what the next section says for a page with a map. Put `[ShowsMap]` on the actions with `POST` that show the form again, too. The form then keeps the policy of a map, and no other failure does.
2. Give the form a field of the kind `PanelFieldKind.Lines`, and read it with `CornerText.Read`. Its first wrong line becomes the words of the field.
3. Give `PanelMap` a `Draw` with the name of the field, its corners, and the place of the refusal, where the server found a crossing. `Areas` with the look `Beside` are the other polygons. A corner that is dropped within 12 points of one of theirs takes its place.
4. Check the border in the Domain of the module. The script shows a hint and decides nothing. `ZoneBorder` checks the one of a zone, with whole numbers, so no rounding changes the answer.
5. Look at it with `python tools/browser_trial.py`. No test of the server runs the script.

### A record of the catalog

1. The entity derives from `CatalogRecord`, or from `NamedRecord` when it has names. Its `Values` are what the audit log writes, each as one text.
2. Its store derives from `RecordStore`, and its service sends every change through `RecordChanges`. There is the one lock, the row version, the entry in the audit log, and the question who uses the record.
3. A rule that joins two records is asked inside the change, where the lock holds. An index of the database that is unique is the second guard for a name and a plate.

### A record of the catalog that your module uses

1. Take `IServiceTypes`, `IVehicles` or `IZones` of `Taxi.Shared/Catalog` in the constructor. The methods without an `Actor` are for modules.
2. Keep the identifier, and copy what must stay as it was. A record may change one second later. A trip keeps the names, the capacity and the mode of its type (F-02 BR-7).
3. **Implement `ICatalogUse` and register it.** Say yes for each identifier that one of your rows holds. Without it staff can delete a record that you need. Give it a `Reason`, one short sentence in both languages, and the page of the refusal shows it. `FareRuleUse` is the example.
4. The names come as `RecordNames`. `In(language)` gives the one to show, and the Arabic one when no English name exists.
5. `VehicleColours` has the names of the colours. Store the value of the list and never its name.

### A question about a zone or the service area

- **May a trip start here?** `IServiceArea.IsServedAsync`. It knows the setting. Do not ask the zones for that.
- **In which zones is a point?** `IZones.ListCoveringAsync`. Several zones can hold it, the oldest comes first. The border belongs to a zone.
- **Do two zones overlap?** `GeoPolygons.Overlap` in a question of the module `Catalog`. A shared side is no overlap.
- All three go to the database each time. Calculate none of them again: a flat calculation gives another answer near a border.
- Store no copy of a zone. The middle of the active zones for a first view is `IServiceArea.GetMiddleAsync`, and it is at most half a minute old.

### A fare, from another module

- **What did this trip cost?** `IFares.FindAsync(fareRuleId, distanceMetres, durationSeconds)` of `Taxi.Shared/Catalog` gives the fare with its five parts. They add up to it exactly. It also answers for a version that has ended, because a trip keeps the version of its request. Calculate no fare yourself.
- **What did the rider see before the request?** `IEstimates.GetAsync(riderId, estimateId)` gives both places, the route, the service type, the fare, and the version with its number. It throws `common.not_found`, `catalog.estimate_expired` or `catalog.service_type_unavailable`, and a request of a trip lets each of them pass. Copy what the trip needs: the estimate is deleted an hour after its end. Reading it does not use it up.
- **Which prices are published?** `IFareRules.ListPublishedAsync` gives the versions that are in force and those that start later.
- An estimate holds two places of a person. Write none of it into a log, into an event or into the text of an error.
- In a test, `EstimateHost` in `tests/Taxi.IntegrationTests/Catalog/` starts a server with a played route service, and gives types, fare rules and riders. `TripHost` builds on it for a trip.

### A step of a trip, in the module Trips

Every change of a state goes through `Trip.Take`. The table of the steps is in [05-trip-lifecycle.md](../spec/05-trip-lifecycle.md) section 7.

1. Change the table there first, then `TripRules`. A test reads the file and tries every state, step and actor against the code.
2. An act in `Domain/TripActs.cs` is the step with what its guard needs, such as `ArriveAct` with a place. It is a class and no record.
3. The service asks `steps.CheckAsync(…)` first, then the module that knows the fact, and at last `steps.TakeAsync(…)`:

```csharp
await steps.CheckAsync(tripId, TripStep.Arrive, driver, cancellationToken);
var place = await places.FindNewestAsync(driver.AccountId!.Value, cancellationToken);
return await steps.TakeAsync(tripId, new ArriveAct { Actor = driver, At = clock.GetUtcNow(), Place = place }, cancellationToken);
```

4. `TripSteps` saves the trip with its trip event, its event for the other modules, its message for the apps, and the entry of the audit log for staff. A new step gets its event in `TripNews`.
5. Never set the state in another place, and write no SQL that changes `trips.trips`. The rule `Only_one_function_sets_the_state_of_a_trip` finds it.
6. Of two callers at one moment one wins, and the other one gets `trips.invalid_transition`. `TripRaceTests` lets two sides meet a hundred times. Add a new pair there when a step can meet another one.
7. **The locks have one order:** the row of the trip, by its change or by `ITripStore.LockAsync`, then the rows of its codes, then the turn in which a code or the number of an invoice is chosen. A turn holds up every other trip, so nothing comes after it but the end of the transaction. The trip event is added after the row of the trip is saved: it takes the place of its version, and before the row it ends in a deadlock with a start of the same moment. `CodeRaceTests` asks the database that no deadlock happened.

### The end of a ride

`TripRide.EndAsync` ends a ride for its driver and for staff. It checks the state, finds the end, asks for the distance, asks for the fare, and takes the step. No transaction is open while it asks.

- **Two moments.** `EndedAt` is the end of the ride: so long before the arrival as `pressedAt` was before `sentAt`. `EndReceivedAt` is the arrival. The fare and the trace take the first one, and what waits for the payment the second one. `EndPress.EndOf` is the only place that knows the rule.
- **The method** stands in `MeasuredMethod`. The column `distance_method` says `Planned` for every trip, because the version of before reads it and fails at another word. **A column that the version of before reads gets no new value.** Make a new column, and let a later plan remove the old one.
- What the measurement saw stands in the trip too, for staff and for the field trial. No answer for an app has it.
- In a test, `host.DriveAsync(driver, metres: 8_000)` drives, and `PlayedRoads` says what the route service makes of it. A ride without a point is `Planned` and tells an alert.

### The code of a trip

A code lives in `trips.trip_codes`, one row for each. `ITripCodes` in the module Trips is the only way to it.

1. **It is made** with the acceptance, in its transaction, and by a staff member. `PrepareAsync` reads the codes that are taken before the transaction, and `MakeAsync` chooses one as the last thing in it. So two acceptances wait for each other for some milliseconds. A server keeps the codes that it has opened in its memory, because opening a thousand takes longer than the whole acceptance.
2. **It stands encrypted** with the keys of the panel (section 6), and the trip is a part of the purpose. `ICodeSeal` does it. No type that holds the digits is a record.
3. **It is compared** by `CompareAsync`, while the caller holds the row of the trip. A wrong code changes the row of the code, and the transaction is kept although the request is refused: `TripRide.StartAsync` throws after the commit. Never throw inside.
4. **It ends** with the start, with a cancellation, with a new code, and when the driver gives the trip back. `TripSteps` does it after each step. The digits of an ended trip are removed with it. A round at the start of a server does the same for what an older version left.
5. **Who reads it:** the rider in his trip, and staff through `IStaffTrips.OpenCodeAsync`. What a party sees in a state stands in `TripSight` and nowhere else. `TripLeakTests` reads every answer, message, event and table for a code.
6. In a test, `ChosenDigits` says which digits come next.

**A new code of staff** goes through `IStaffTrips.RenewCodeAsync`. It changes the version of the trip and not its state, so the apps hear `TripCodeRenewed` in place of `TripStatusChanged`.

### An invoice, the history and a rating

- **The number of an invoice** comes from the database: a trigger gives it with the step to `Completed`, the next one after the largest. No code sets it, so an older version of the server cannot forget it, and a refused or failed completion leaves no gap. The invoice is a view of its trip and has no table.
- **A trip that has ended never changes:** another trigger refuses every update of its row. What has to change later, such as a rating, gets a table of its own.
- **The history** of a rider has one source, his trips that have ended. The one of a driver has two: the trips that he held at their end, and the trip events that say he gave one back. Each source gives one item more than the part, and the newest of both make the part. Each has its own partial index.
- **A rating** is made in one statement with the unique index as the judge of two at one moment. The average is calculated when somebody asks. An index that holds the stars answers for a driver with thousands of ratings in milliseconds.

### A step of a trip, from another module

- **The dispatch** takes `ITripDispatch` of `Taxi.Shared/Trips`: `FindSearchAsync` for what a search needs, `AcceptAsync` to give the trip its driver, and `EndSearchAsync` when nobody was found. The answers are values, and the caller makes codes of its own from them. `FindSearchAsync` answers only while the trip searches, with its version, both points and the drivers who gave it back. Whether the driver is online and near, and whether the vehicle fits, is the question of the dispatch.
- **A page of staff** takes `IStaffTrips`: cancel a trip, end a ride, confirm the cash, read the code, issue a new one. It asks for the permission itself and writes the entry of the audit log. The page gives the `Actor`, the reason and, for the cash, the amount.
- **A page with the way of a ride** takes `IStaffTrips.OpenTraceAsync`. It asks for `perm.tracking.track.view`, works once the ride has ended, and gives the points with their moments, both fares, the method and both distances. It writes no audit entry. The answer holds places, so it goes into the page and nowhere else.
- No other module changes a trip. When a plan needs one more act, it gets a method in one of the two interfaces and a step in the machine.

### What another module hears and asks of a trip

- **Is this account in a trip?** `IOpenTrips` for a rider or a driver. For a list of drivers ask once, with `FindHeldTripsAsync`. It says which trip each of them holds.
- **What happened?** The ten records in `Taxi.Shared/Trips/TripEvents.cs`, with a handler as in "An event and its handler". `CompletedTrips` in the module `Payments` is the example: it makes one payment, and an event that comes twice makes no second one. The events of one trip arrive in their order.
- **Why does a trip need a person?** `trips.trip.attention_needed.v1` has the reason: `RiderNoShow`, `PaymentNotConfirmed`, `SignalLost` for a driver who is silent, `CodeLocked`, `FareDifference` for a final fare that is far from its estimate, or `NoUsablePoints` for a ride without a location that counts. The last two come with the end of a ride, once each. A silence is told again after a location came in between, and a lock after a new code, so the same reason can come twice for a trip.
- An event holds identifiers, amounts and codes. It holds no place, no text of a person, no name and no trip code, and it never will. When a handler needs more, add a method to an interface in `Taxi.Shared/Trips`.
- **The apps** hear `TripStatusChanged` with the new state, and read the rest with `GET /trips/{id}`.
- `CancellationReasons` has the code, the texts and the actor of each reason.

### The distance of a ride, from another module

1. Take `IDriverTraces` of `Taxi.Shared/Tracking`. `MeasureAsync` takes the driver, the moment after which and the moment until which the points count. It answers with numbers and no place. `ReadAsync` gives the points themselves, for a page.
2. It never fails because of the route service, and takes 3 seconds of waiting at most. `IsMatched` and `TracePoints` say which distance counts, and whether there was a trace at all.
3. **The steps:** the trace is read, `CleanedTrace` takes out what is no movement, the route service matches the rest, the gaps get a route or their straight line, and the confidence decides between the two distances.
4. The three numbers of the cleaning are in `CleanedTrace`, the radius and the size of a part in `RouteService`, and the 3 seconds and the five routes in `TraceMeasurement`. PLAN-44 judges them with real phones.

### The way of a point

A batch of the driver app goes through `LocationIngest` in the module `Tracking`, in this order:

1. The form of the batch. Only this and a failed write refuse a batch.
2. The moment that counts, `PhoneClock.MomentOf`. **Take `counts_at` for every question about time**, and the measured time only for the order of the points of one driver.
3. The verdict, `PointRules`. Only a point with `Accepted` moves the place, keeps the presence, reaches the rider or belongs to a distance. Ask for it in every new query over `tracking.location_pings`.
4. The write. `LocationWriter` collects the batches of all drivers for `cfg.tracking.write_batch_s` seconds and writes them in one statement. The request waits for it.
5. The newest place in the fast store, and then the rider of the trip, `RiderNews`. Neither can fail the batch.

- A new source of locations calls `ILocationIngest` and no table.
- A new check is a new value of `PointVerdict` and a line in `PointRules`. Its limit is a setting, and `06-settings.md` has it.
- In a test, `Points.Batch(…)` makes batches and `SendAndCountAsync` gives the numbers of the answer. A server of the tests writes each batch at once. A test of the groups sets `LocationWriterOptions.Waits` and moves its clock.
- With the store the speed is judged between two batches too. Let a played driver need ten seconds for a hundred metres.

### A statement over the points

`tracking.location_pings` has one partition for each month of `measured_at`, by UTC.

- A statement that names a range of `measured_at` reads the partitions of that range alone. One over `counts_at` asks each partition, because a phone can name any year. So it needs the index of the driver and `counts_at`.
- `tracking.location_pings_elsewhere` holds the points of every month without a partition. It is a part of the table, so a statement over the table finds them.
- **After some weeks a month is not there any more.** Its points are in the tracks. A question about an old ride goes through `ITraceStore`, and never to the table.
- A new column of the points is lost with the compaction, unless a track keeps it. See "The tracks and their form".
- The key holds `driver_id` and `measured_at`, and every other unique key needs `measured_at` too.

### A new month

`MonthsAhead` keeps this month and the two after it ready, and looks once in an hour. Nobody has to do anything.

- `SELECT tracking.add_location_month('2027-05-01T00:00:00Z');` makes one by hand. It moves the points of that month out of `location_pings_elsewhere` in the same transaction, and answers false when the month is there already.
- When the round does not run, the points go to `location_pings_elsewhere`, and nothing fails.

### The tracks and their form

A row of `tracking.location_tracks` is one driver, one hour of the moments that count, one month of the measured times, and a part. Part 0 comes from the partition of the month, and every other one from a run over `location_pings_elsewhere`.

- `TrackForm` writes and reads the bytes. The first one is the version of the form. A new form gets a new version, and the reader keeps the old ones for a year and longer.
- A track keeps of a point: its number in the month, the moment that counts, the place with six decimals, the verdict, and the mark of a mock location. Everything else is gone with the raw point (`Q-161`).
- `LocationTrack.AreSame` compares points with tracks. What a track shall keep has to be compared there, or its loss is not seen.
- The database refuses to remove a track that is younger than 365 days. A test leaves its tracks where they are.

### The compaction

`Compaction.RunAsync` is one round, and `CompactionWatch` starts it once in an hour. Between 01:00 and 05:00 Damascus time it takes each month that ended more than `cfg.retention.ping_compaction_days` ago:

1. **Write** the tracks, one driver after the other.
2. **Leave:** the partition goes out of the table and stands under `tracking.location_pings_leaving`. This gives up after 2 seconds, because every write waits meanwhile.
3. **Compare** every point with the tracks. What differs is written once more.
4. **Remove** the partition, together with the end of the run in `tracking.compaction_runs`.

Then the due points of `location_pings_elsewhere` go the same way, each driver in one transaction. A round that stops anywhere is followed by one that goes on. `Failed` needs nobody: the next look tries again.

**After `Differs`** the partition stays outside the table, and no run touches it again. A person has to look:

1. The log has the line `The points of … differ from their tracks, so they stay`, and `tracking.compaction_runs` the numbers. The trace of these rides still comes from the raw points, so nobody misses anything.
2. Find out why: a new version of `TrackForm`, a trigger, or a damaged disk. Do not remove the partition, and write no track by hand.
3. When the cause is gone, remove the row of the run with `Differs`. The next round compares the month again, and writes what is wrong.

Nobody is alerted until PLAN-40. In a test, `PointHost.CompactAsync(day)` runs one round in the night before a day, and `StepWatch` stops it after a step.

### Where a driver is, and whether he is present

Four interfaces of `Taxi.Shared` answer. None of them tells it to a person.

| Question | Interface | While the store is away |
| --- | --- | --- |
| The present drivers near a point, the nearest first | `IDriverLocator.FindPresentAsync` | The same from the table, also for a minute after the store is back |
| Every driver with a place that is not older than a given time | `IDriverLocator.ListAsync` | Null |
| When each of these drivers was heard, and whether he is present | `IDriverPresence.FindAsync` | The same from the table |
| The newest place of a driver, at most 60 seconds old | `IDriverPlaces.FindNewestAsync` | The same from the table |
| His last place, however old, with its moment | `IDriverPlaces.FindLastAsync` | The same from the table |
| The rider who may see a driver now | `ITripFollowers.FindAsync` of `Taxi.Shared/Trips` | It asks the trips |

- **Null is no empty list.** `ListAsync` answers null when it cannot know. Wait and ask again then, or say that it is not known.
- After a start of the store a driver is in the answer of `ListAsync` again with his next point, within some thirty seconds.
- A class with a place is no record. Write a place into no log, no event, no audit entry and no text of an error. `PlaceLeakTests` looks for it.
- In a test, `TripHost.SendPlaceAsync` sends a place as the app of a driver does, with an age and as a mock when you want one.

### Whether a driver is available

`DriverWork` in the module `Dispatch` says it: online, present, and without a trip. It is the only place with this rule. `FindAvailableAsync(drivers)` gives those of a list who are available, and `FindObstacleAsync(driver)` the first thing that is in the way of one.

- **The wish** changes through `DriverWork` alone, in the turn of the driver, and each change leaves a row in `dispatch.wish_changes`. A new reason is a new value of `WishReason`.
- **The presence** ends by itself, and nothing runs for it. `PresenceRound` looks every five seconds, tells the driver, and publishes `dispatch.driver.presence_ended.v1` once for a silence.
- Another module hears that event as in "An event and its handler". It holds the driver and nothing else.
- `DispatchServer` and `DriverStateTests` show how a test makes a driver who is online, silent or in a trip.

### A search and its round

A search is one run of the dispatch for one trip, a row in `dispatch.searches`.

- **It begins and ends by events of the trip,** in `SearchesOfTrips`. The version of the trip says which run an event means, because one trip can search several times. Take that version for every new question about a search, and never the trip alone.
- **It keeps the values of its settings.** Read them from the search and not from `ISettings`.
- **It keeps no place.** Whoever needs the pickup point asks `ITripDispatch.FindSearchAsync`.
- **`due_at` is the only timer.** `SearchWatch` runs `SearchRound` every second, and at once after a commit that leaves a search due. When something happens that a search must look at now, call `Offers.FreeSlot` in the same transaction.
- **A step asks first and writes then.** `SearchSteps` asks the other modules without a transaction. After that it locks the search and writes only when the row version is still the one that it read. So two servers may run one search. Ask nothing over HTTP inside the transaction.
- **The locks have one order:** the turns of the drivers with `WaitForTurnsAsync`, then the search with `LockAsync`, then its offers. Another order blocks two servers.
- In a test, `SearchHost` runs a round only when the test says `RoundAsync`, and hands over the events with `DeliverAsync`. `GoOnAsync(seconds)` does both for each second. `StartAnother` starts a second server, and `Hooks` and `WhileAsking` let something happen in the middle of a call.

### An offer and its results

| Result | When |
| --- | --- |
| `Open` | The driver can answer, until the deadline |
| `Accepted` | The trip gave this driver the trip |
| `Rejected` | He said no |
| `Expired` | The time was over when somebody ended the offer |
| `Withdrawn` | The system ended it before its time |

- Send and end offers through `Offers` alone. It writes the row, the message for the app and the event in one transaction.
- **Only the trip changes a result that stands.** A round can end an offer in the moment in which its driver wins. `Offers.EndAsync` then notes `Accepted` for him.
- The database refuses a second open offer of a driver, the deletion of an offer, and a change of what it said.
- `OfferCreated` tells the app that there is an offer. The card with the two points comes from `GET /driver/offers/current`, and only while the offer is open and its trip searches. Put no place into a message.
- `DispatchLeakTests` looks for places and names in the log, the events, the messages, the audit log and the tables. A new way out of the module belongs into it.

### How the dispatch finds its candidates

`Candidates.FindAsync` asks in this order, and each question gets the whole list once:

1. The 500 nearest present drivers inside the radius: `IDriverLocator`.
2. Without those who refused this trip, let its offer end, or gave it back, and without those who have an open offer.
3. Who is available: `DriverWork.FindAvailableAsync`.
4. Whose vehicle is switched on and has the service type of the trip: `IDriverVehicles` and `IVehicles`.
5. The arrival time of the 100 nearest who are left: `IRoutes.FindTravelTimesAsync`.
6. The order, `CandidateOrder`: the time, the metres on the roads, the identifier. When the route service is away, the straight line orders them, and the offer notes `StraightLine`.

A new condition goes in before step 5, with a question for a list and never one for each driver. `CandidateTests.Each_condition_leaves_a_driver_out_alone` gets a driver who fails nothing else.

### An acceptance across two modules

`OfferAnswers.AcceptAsync` changes a trip in the module `Trips` and an offer in the module `Dispatch`. These are two transactions, and the server can stop between them.

1. The offer is in time, and the vehicle still fits.
2. `ITripTurns.InTurnAsync` lets the acceptances of one trip go one after the other. **It decides nothing.** Without the store, or after two seconds, everybody goes on.
3. `ITripDispatch.AcceptAsync` decides, with the condition on the row version of the trip.
4. One transaction notes the winner, ends the other offers and the search, and keeps the answer for a repeat.

When the server stops after step 3, `trips.trip.accepted.v1` does step 4 later, and the same request goes through as well: `HasWonAsync` sees that this driver holds the trip by this offer. It is asked after every refusal of the trip: of two equal requests at one moment the second one can hear that its driver holds another trip, and it is this one. **Give every such pair of changes both ways:** the first change decides, the second one can be repeated, and an event repeats it. `Whoever_comes_between_the_check_and_the_trip…` and `What_a_stopped_server_left_undone…` are the examples for the tests, and `AcceptanceRaceTests` has the 1,000 races.

### An act of staff on a search

`IStaffDispatch.OfferAsync(actor, trip, driver)` offers a trip to a chosen driver. It asks for `perm.dispatch.trip.assign` and writes the audit entry itself.

- A refusal is `dispatch.trip_not_searching`, or `dispatch.driver_not_available` with a sentence in both languages. **Show the sentence:** `AppException.Reason` has it.
- Everything happens in one transaction. When it refuses, the open offers of the trip are as they were.
- While the offer of the staff member is open, the search asks nobody else. It goes on after that.
- `dispatch.trip.assignment_needed.v1` says that a trip in the mode `Manual` waits for a person.

### A document and its acceptance

- `identity.documents` has a version in a row, with both texts, its start and `is_sample`. `DocumentVersion.InForce` is the one rule: the highest number whose start has come. Nobody changes a row. A correction is a new version with the next number.
- A server outside `Production` writes a sample of each document that has none. A test that starts a server gets them from `TaxiHost`. A test that needs another version adds a row with SQL.
- An acceptance names the number that was on the screen. Compare it with the version in force in the same transaction, and answer `common.version_conflict` for another one.
- An account becomes active in `Registration.FinishWhenComplete` and nowhere else. **Whatever a later plan adds to the registration goes there**, and the step that calls it holds the lock of the rider. The gate for an account that is active already is not there: PLAN-39 builds it.

### A code with a purpose

`CodePurpose` says what a verification code is for, and `CodeUse.TryAsync` takes one for one purpose alone. For a new purpose: a value, its column in the database takes it as text, a kind of SMS of its own whose text says what the code does, and a case in `CodeRequests.KindOf`. One number has one open code, and all of its messages count for one limit. The first of these three is the reason why a code that somebody gave away opens nothing else. The version of before reads the code of a new purpose as one of a sign-in, so think of the way back.

### What a module keeps of a rider

A rider can delete the account. Afterwards the row in `identity.riders` has neither a name nor a number, and everything else of the system names the identifier alone.

1. **Store no name and no number of a rider outside `Identity`.** Ask `IFirstNames` or `IAccountContacts` when you need one. Both know nobody after a deletion, and that is an answer and no failure.
2. What belongs to the person and not to a trip or to a financial record goes at `RiderDeleted`. Handle it with `AddInboxEventHandler`, as `DeletedRiders` in the module Messaging does. **In the module `Identity` itself the database does it,** as with the saved addresses: see the next part.
3. An event of a trip can come after the deletion. A handler that finds nobody does nothing, and never fails.
4. `The_name_and_the_number_stand_nowhere_any_more` in `DeletedRiderTests` searches every column of every table and the fast store. It finds a new table by itself, when the run of the test fills it. So let it do what your module stores.
5. `SearchHost`, `TripHost` and `NoticeHost` make riders through the interface. `AppUser.EnterAsync` registers one with the name and both acceptances.

### A saved address

- `identity.saved_addresses` has one row for an address. `SavedAddresses` in the `Application` is the only code that reads and writes it, and only for the rider of the session. No other module asks for an address, and no page of staff shows one.
- **The database removes the addresses with their account.** The trigger `riders_lose_saved_addresses` runs in the statement that gives the row of the account its deletion, and `saved_addresses_need_an_account` refuses an address after it. So a deletion needs no line for them, and an older version of the server removes them too. What a later plan keeps in `Identity` for a person goes the same way.
- A step that counts or adds locks the row of the rider first. Two new addresses then meet one after the other.
- The app makes the identifier. A second `POST` with it answers with what stands there, so it needs no `Idempotency-Key`, and no kept answer has a place in it.
- Never put a place or a description into a log, an exception, an event or a record. `SavedAddressLeakTests` looks into all of them.

### The first name of a person, from another module

`IFirstNames` of `Taxi.Shared/Identity` answers for a list of riders or drivers. It gives the first name alone, and an account without a name is not in the answer. The rule stands in `FirstName` of the module Identity: the first word. The second one belongs to it after «عبد», «أبو», «أم», `Abd`, `Abdul`, `Abdel` and `Abu`, and when it is «الدين» or «الله». Ask before a transaction and not inside it. The answer goes to the other party of a trip and into no log, no event and no table, except the trip, which keeps the name of its driver as it was at the acceptance.

### The number of the other party

While a driver holds a trip, each party reads the phone number of the other one in the answer of the trip: `driver.phone` and `rider.phone`, in the form E.164.

- **`TripSight` decides who sees it and when,** with one rule for both directions: `Accepted`, `Arrived`, `InProgress` and `AwaitingPayment`. Nothing else may. `TripReading` asks the module Identity for the number with `IAccountContacts.FindAsync`, only when the reader sees one, and never inside a transaction.
- **The module Trips keeps none:** no column, no event, no message, no kept answer, no audit entry and no log line. `PartyNumberLeakTests` plants both numbers and looks there after every step. A new answer about a trip gets its line in that test.
- Null is an answer: nobody has that account any more. The trip goes on without a button.
- No list, no invoice, no offer and no notification has a number. Staff get one through `perm.identity.contact.view` and not through a trip.
- **On a screen** use `CallButton` of `packages/ui` with the number of the newest answer. It opens the phone app, and shows no digits. Give the app no other place for a number, and write none into a log: `leaks.dart` looks for it in every played screen.

### The vehicle of a driver

It is a column of his account in the module `Identity`. `IDriverVehicles` of `Taxi.Shared/Identity` answers for a list of drivers and sets it, with the permission `perm.identity.driver.manage` and an audit entry. What a vehicle is says `IVehicles`. Before PLAN-33 only the command `set-vehicle` calls it. Nothing keeps two drivers from one vehicle until then. In a test, `SearchHost.DriverAsync` gives a driver his vehicle.

### Work that runs by itself

`EstimateRemover` in `src/Taxi.Modules.Catalog/Infrastructure/Estimates/` is the shortest example. It deletes old estimates once in a minute.

1. One round is a class of the `Application` with a method `RunAsync`. It takes the time from `TimeProvider`.
2. A `BackgroundService` repeats the round, each time in a scope of its own. It waits first. A failure writes one warning without any data, and the next round tries again.
3. Several servers may run the same round at one moment. Write it so that this harms nothing, or take a lock of the database.
4. When only one server may work, take a lock of the session, as `CompactionStore` does. It ends with the connection, also when the server dies. The whole work then runs on this one connection.
5. The time between two rounds is an option of the module and no setting of the staff. `TaxiHost` sets it to infinite, so no test meets a round that it did not ask for. A test runs `RunAsync` once, and one test gives the server a short time and sees that the work runs by itself.

### A page of the panel with a map

`Api/Panel/MapTrialPages.cs` with `Views/MapTrial.cshtml` in the module `Admin` shows every ability.

1. Put `[ShowsMap]` on the action. Only then the page gets the content policy with which a browser loads a map. An action without a map never has it. A test has the list of these addresses.
2. Give the view a `PanelMap`, and call the part from code: `await Html.RenderPartialAsync("_Map", map);`. The panel has no tag helpers, so `<partial>` stays a word in the page.
3. A `PanelMap` has the place and the zoom of its first view, or takes those of the configuration. `Markers` have a kind, a place and a text in the language of the page. `Line` is the text of a route as the server stores it.
4. **To pick a place**, put two inputs with the type `number` into a form of the page, and give their identifiers as `Pick`. A click fills them with six decimals. They take numbers by hand too, so the form works without the map. The server checks the numbers as every other field. `PlacePages.cs` is the example.
5. The page itself says that the map cannot be shown, and the script takes the words away. Write no words of your own for that.
6. `python tools/browser_trial.py` shows whether a browser still draws it.

### A script of the panel

The panel has one, `Api/Panel/map.mjs`. A second one follows the same rules:

1. It is a file of this server and a module, `<script type="module" src="…">`. No view holds the text of a script or of a style, a `style=` or a handler such as `onclick=`. A test reads every view, and the browser refuses them too.
2. It asks nothing of another site, and it has no address in its code. Values come through `data-` attributes of an element, and words through them from `PanelText`.
3. It writes nothing to the console, and no value of a person into an address.
4. Add it to `PanelFiles`, and embed it in the project file. Its address then carries its hash, so a browser may keep it and still gets the next one.
5. A page works without it as far as it can: a form can be sent, and the page says what is missing.
6. A page that needs more than its map takes, such as the realtime channel, needs words of its own in `PanelHeadersMiddleware` and a decision in the [register](../DECISIONS.md).

### A new version of the library of the panel

1. Take the newest version from the page of `maplibre-gl` at the registry of npm, and read its changes. It has to be maintained and under BSD-3-Clause as before.
2. Download the package from the address of the registry, and compare it with the `integrity` that the registry shows.
3. Copy the files that `files.json` names, unchanged, and write the new version, address, integrity, sizes and SHA-256 into it. A worker or a style with another name has to be named there.
4. Run the tests of the panel and `python tools/browser_trial.py`, and look at its pictures.

### A permission

1. Add the row to [04-roles-permissions.md](../spec/04-roles-permissions.md), and the constant to `src/Taxi.Shared/Staff/Permissions.cs`. A test compares the two.
2. `SystemAdmin` has it at once. The other roles of a running system belong to the company: only a migration that the owner agreed to gives it to them.

### An audit entry

1. The first event of a module needs `modelBuilder.MapEvents()`, as above, because the entry travels in the outbox of the module.
2. Before the save of the change, in the same scope: `audit.Record(actor, new AuditRecord("<module>.<entity>.<past verb>", "<kind of record>", id, …))` with `IAuditLog`.
3. Give every changed field with its value before and after: `AuditChange.Of`, `OfList` for several values, `OfPhone` for a phone number, and `Hidden` for a password, a key, a token or a code. Write nothing when nothing changed.
4. The staff member is the actor. For a command or a job it is `Actor.System`.

An entry is never changed or deleted, and the database refuses it. A wrong one is corrected with another entry.

### A kind of notification

A kind is a row of [07-notifications.md](../spec/07-notifications.md). One event makes one notification of a kind for one person. `ntf.driver_arrived_rider` is the shortest example.

1. Write the row of the table: the key, the event, the reader, the ways and both texts.
2. Add the kind to `NotificationKinds` in `src/Taxi.Modules.Messaging/Domain/`, at the same place in the order, and to its list `All`. `NotificationTextTests` compares every kind with its row. The page of the texts, the setting of the SMS and the list know the kind from here.
3. Handle its event in a class like `TripNotifications` in `Application/Notifications/`, with one call of `NotificationStart.BeginAsync`, and register the handler with `AddInboxEventHandler` in `MessagingModule`. The module that tells the event does nothing for it and knows nothing of it.
4. **A handler never fails because of what it does not know.** It holds back every later event of its trip, for every module. Ask another module through `Questions`, which gives an answer, none, or a failure after 3 seconds. A value that is missing is left out of the text. Never ask a push service or a provider of SMS there.
5. Tell nobody what he did himself. A reason is told with `CancellationReasons.ToldTo`, in the words of its reader.
6. Test who is told and who is not, the text in both languages, and the same event twice. `NoticeHost` starts a server for this, and `Faults` in the same file lets each question fail. `NotificationLeakTests` runs every kind that has a row, so the new one belongs there too.

An alert for staff is `TripNeedsAttention` with a reason of its own in `TripAlertReason` and its words in `AlertWords`. It has no row and nobody keeps it. **For a new reason the reader comes first:** give `TripAttention` and `TripAlertReason` the value and `AlertWords` both texts, and only then let the trip tell it. An event with a reason that the module Messaging does not know fails there, and holds back every later event of its trip. The version before does not know the new reason either, so such an event waits when a release goes back.

### The text of a notification

- A value stands in braces: `{minutes}`. A part in square brackets is left out when a value inside it is missing: `Your driver[ {driverName}] accepted your trip.` Nothing else is a sign of its own.
- Each value of a kind says in `NotificationKinds` whether it can be missing, whether it names a person, how it looks as an example, and what its longest form is. One that can be missing stands inside brackets or not at all.
- `TextForms` writes the values, the same under every culture. A number brings its noun, because Arabic has four forms of it. So no noun stands beside `{minutes}`.
- `KindText.Read` is the one check of a text: one line, at most 200 characters, only values that the kind has, and two SMS at most with the longest values. The page asks it before it stores a text, and a notification before it uses one.
- Staff change a text at `/admin/messages/texts`. A text that a new version no longer takes is passed over: the default counts, the page says so, and the log has a warning.

### A list with a cursor

An app reads a long list in parts. `NotificationEndpoints` and `NotificationStore.ListAsync` are the example, and `CursorList.cs` in `src/Taxi.Shared/Api/` has the parts.

1. Read `limit` and `cursor` with `CursorRequest.Read`. It refuses wrong ones with `common.validation_failed`.
2. Order the list by its identifier, which has to be a UUID v7 from `Guid.CreateVersion7`, the newest first. Take the items below `After`, and one more than `Limit`.
3. `PageOf` cuts the answer and makes `nextCursor`. The database needs an index over the owner and the identifier.
4. Ask for the owner in the same query, and answer `common.not_found` for the record of somebody else.

### A push, and what may stand in it

A push goes out when no app has received the notification within `cfg.messaging.push_delay_s`. `NotificationRound` does what is due, and `NotificationSteps` advances one notification. Each wait is a moment in the database, and what became of a push stands in its row:

| State | Meaning |
| --- | --- |
| `Waiting` | Nobody has received it, and no push went out |
| `Received` | An app was faster |
| `Taken` | A push service took it for at least one phone |
| `Impossible` | Push is off, there is no push service, or no phone of the person has a push token |
| `Failed` | No service took it before its end, one hour after the event or the deadline of the offer |

- **A push holds no name, no phone number, no place and no code.** It passes through a service outside Syria, and a locked phone shows it. Mark a value that names a person with `NamesPerson`, and the push goes without it.
- Beside the text it has the identifiers of the notification and of its trip or offer, the kind, and the channel of Android: `offers` for an offer and `messages` for everything else. The two apps make these channels in PLAN-26 and PLAN-28.
- A newer push with the same name takes the place of the older one on the phone. The name is the trip, the offer or the kind.
- When no push could be handed over at the first try and the kind stands in `cfg.messaging.sms_events`, one SMS goes out. It is noted before it is sent, so there is never a second one.
- `IPushService` hides the service. `FcmPushService` turns each documented answer of FCM into one of four results. `PlayedFcm` in the tests plays Google and checks the signature. **No test, no trial and no rehearsal asks Google.**

### The push token, and what an app reads

- An app brings its push token with `PUT /devices/current/push-token` after a sign-in and at each start, and takes it back with `DELETE`. With FCM it is the Firebase Installation ID, and not the older registration token.
- It belongs to the device of the session, and to one device alone. It goes with the session: `Sessions.EndAsync` takes it away in the same transaction. Whoever adds a way to end a session goes through that function.
- **An app reads its list when it hears `NotificationCreated`,** and after each reconnection. What it has read counts as received and gets no push. The card of an offer counts as received when the app has read it with `GET /driver/offers/current`.
- `unreadCount` stands in every answer. `POST /rider/notifications/read` takes the newest item that the screen showed, so one that came meanwhile stays unread.
- An app shows the text of a kind that it does not know.

### An SMS

1. Only a code goes out by SMS at once. It is a kind too: add the row, its key to `SmsKinds` in `src/Taxi.Shared/Messaging/`, and the kind to `NotificationKinds` with the way `Sms`, as above. `cfg.messaging.sms_events` has to name it.
2. Send it with `ISmsSender` and its values. The text comes from the same place as the one of a notification, so staff can change it. A code never goes through an event, because an event is stored. It gets no row and stands in no list.
   - **A verification code** goes out inside the request that makes it, because its person waits for it and has no other way.
   - **A trip code** goes out right after the transaction, from its own table: `CodeMessages` takes the next one that waits, notes `Sending`, asks for the number and the language of the rider, and notes the result. The driver who accepts waits for none of it. Ten go out side by side in a server, each has 10 seconds, and nobody tries again, because the rider has the code in his trip.
   - `SendAsync` says `false` when `cfg.messaging.sms_events` does not name the kind. A value that is missing or too long is left out with its brackets.
3. Every other kind goes by SMS by itself, as the third step of its notification.

### An endpoint

1. Write it in `src/Taxi.Modules.<Name>/Api/`, on `endpoints.MapApi()`, with the path as in the specification. Call it in `MapEndpoints` of the entry type.
2. Give it `WithName` and `WithSummary`. The Dart client gets its method from the name.
3. Return `TypedResults`, so that the description knows the body.
4. Nothing is needed for the language, the errors, the log line, or the headers of the app: every path under `/api/v1` has them. Only `/public` and `/webhooks` work without the headers. A path there that needs them gets `.RequireAppHeaders()`.
5. Take what the request says about itself from `IRequestContext`.
6. Run `python tools/api.py write`, read the change of `api/openapi.v1.json`, and commit it.

A log line never holds a phone number or a name. `Masking` in `src/Taxi.Shared/Privacy/` gives the one form that is allowed. It never holds a code, a token or a key in any form. A type that has one is a class and no record, because a record writes its values into every text that names it.

A test that depends on time moves `TestClock`. `IdentityServer` in `tests/Taxi.IntegrationTests/Identity/` starts a server with a clock of its own, and gives signed-in riders and drivers. `StaffServer` in `Staff/` does the same for staff.

### A route or travel times, from another module

1. Take `IRoutes` of `Taxi.Shared/Maps` in the constructor. No module but `Catalog` asks a map service.
2. `FindRouteAsync` takes 2 to 5 places in their order. `FindTravelTimesAsync` takes up to 100 places of departure and one of arrival, in one request.
3. The answer is found, no road, or not available, and none of them is an exception. Decide what your module does in each case: an estimate refuses, and an order of drivers can take the straight line, `GeoPoint.MetresTo`.
4. Store the `Line` as it is. `RouteLine.Read` makes places of it.
5. `MatchAsync` finds the way of a trace. It takes 2 places or more, each with its second, its accuracy and a mark when it comes after a gap. The answer has pieces with their metres and their confidence, and says which places each piece begins and ends with. What lies between two pieces is not matched, and the caller bridges it. A trace of any length is one call: the parts are asked side by side, in 3 seconds together, with one failure and one warning.
6. In a test, `PlayedMaps` in `tests/Taxi.IntegrationTests/Catalog/` plays both services. Without it every map service is away, as `TaxiHost` sets it.

### A call to another service

The server calls the map services and the push service. `MapService` in `src/Taxi.Modules.Catalog/Infrastructure/Maps/` is the example for a service inside the environment, and `FcmPushService` in `src/Taxi.Modules.Messaging/Infrastructure/Fcm/` for one outside.

1. The address is a value of the configuration. A server that lacks it does not start, and says which value is missing. `Development` has the address of the compose file.
2. Every call has a limit of time, and no second try. After 5 failures in a row the service gets a pause of 10 seconds, with `ServicePause` of `Taxi.Shared`. Both run on `TimeProvider`, so a test moves `TestClock` with `MovesPauses`.
3. Switch off the log of the HTTP client, as `MapServices.AddTo` does. A failure writes one warning with the service and the kind of the failure. Nothing of the request is in the log or in an exception.
4. A failure is an answer, and the caller decides. `/health/ready` does not ask the service.
5. A service outside gets no trace number and no other address than the one of the configuration. The server of an environment has no way out: the proxy takes the question. See "The push service" in section 11.
6. Test it with a played service on a free port, with recorded answers, with every kind of failure, and with planted values that must not be in the log. Never with the real one.

### Places of the company

The places table holds what the map does not know, or knows under another name. Its places come first in a search, and name a point within 50 metres. Staff add, change and remove them on `/admin/places`. For many places at once:

1. Write a file in a spreadsheet, with one place in a row: the Arabic name, the English name or nothing, the latitude, the longitude. No row with titles. Save it as CSV in UTF-8.
2. `add-places <file>` checks every line before it writes anything, and names each wrong line. A place that is there already, with the same Arabic name within 50 metres, is left out. So a corrected file can run again.
3. `list-places` shows every place with its identifier, and `remove-place <identifier>` removes one. To correct a place, use its page.

The table takes 2,000 places. A running server finds a new place after 30 seconds. The audit log has every change. A place is an address of the public and never the home of a customer.

### A screen of an app

`screens/phone_screen.dart` and `screens/temporary_home_screen.dart` in `packages/ui/lib/src/` are the examples.

1. A screen of both apps stands in `packages/ui/lib/src/screens/`, a screen of one app in `apps/<app>/lib/screens/`.
2. Build it with `ScreenFrame`. What it loads comes from a provider and goes through `LoadedPart`, which shows loading, offline and error by itself. A form uses the mixin `Sending`, and shows a failure with `FailureNotice`.
3. A screen behind the home goes into `routes` of `AppParts`, in `rider_app.dart` or `driver_app.dart`. A screen that the state of the account decides gets its place in `Places`, and `navigation_test.dart` gets its case. `Places.of` is the one function that says who may be where, and no button leads around it. When only the server knows what is missing, one place is enough and its screen asks, as `registration_screen.dart` in the rider app does. A place that not every app has gets a part in `AppParts`, as the deletion has. The places behind the home of the rider app are in `rider_places.dart`, and `places_test.dart` tries who reaches them. **No place has a point, a text or an identifier in it:** open such a screen with `Navigator.push` and give it what it needs.
4. Use `Gaps`, `Sizes` and the text styles of the theme. An icon that points somewhere is a `TurningIcon`.
5. Add each of its states to `playedScreens` in `packages/ui/lib/src/testing/played_screens.dart`. From then on the tests try it in both languages at 130 percent on 360 by 640 and search it for leaks.
6. Run `python tools/pictures.py` and look at it in both languages.

### A map on a screen

`apps/rider/lib/components/map_with_sheet.dart` is the example. `packages/maps/lib/src/temporary/map_screen.dart` stays for the driver app until PLAN-27.

1. Put `TaxiMap` where the map stands, and give it what it shows: `markers`, `line`, `hasPin`, and with `covered` the part that a sheet lies on. Give the whole set again when it changes. The map finds what is new, and a marker with the same `id` stays.
2. The line of the server becomes places with `readRouteLine`. Null means that the text is no line.
3. `onRest` gives the place in the middle each time that the map comes to rest, also the first time.
4. Move the map with a `TaxiMapController`: `show(MapView.place(…))` or `show(MapView.whole(…))`. Close it in `dispose`.
5. The style, its language, the credit, the loading and "تعذّر عرض الخريطة" belong to the map. The rest of the screen works without it.
6. The map asks for no location and shows none. A screen that knows a position gives it as a marker. A new permission needs a decision.
7. Never write a place into a log. The log of the library is off, because it names the tiles that it could not load (`MainActivity.kt`).
8. Test it with `PlayedMapApp` in `package:taxi_maps/testing.dart`. Its `map` tells what was asked, and sends loaded, at rest and failed. The pictures of `tools/pictures.py` have a plain area in its place.

A new version of `maplibre_gl` changes one line in `packages/maps/pubspec.yaml` and the version of the library of Android in both `build.gradle.kts`. Then run the stage `apk` and `python tools/map_trial.py`.

### A screen with a map and a sheet

`MapWithSheet` in the rider app puts a map, round buttons at its top and a sheet at its bottom together. The main map and the pin use it.

1. Give the parts of the sheet as `sheet`. It is as high as they are, 60 percent of the screen at most, and scrolls from there on. What must stay in sight, such as the button of a request with its amount, goes into `footer`: it stands below the part that scrolls, and counts for the 60 percent. The middle of the map, and with it the pin, is the middle of the part that stays free.
2. The sheet tells its height after the frame that built it. A view of several places that you show at the same moment is one for the old height. Show it again in `onCovered`, as the main map does with both trip points, and stop when the person moves the map.
3. Never write one side of the screen: the buttons turn with the language.
4. `isTyping` says that the keyboard is open. The sheet may take all that is left then, so that a person sees what is typed.
5. `line` is the route on the map. Give `topic` another value when the sheet begins to speak of something else, and the sheet begins at its top again.
6. A screen with a map can stand above another one. In a test `PlayedMapApp.map` speaks for the one in front.

### The location of the phone on a screen

1. Watch `ownLocationStateProvider` in the `build` of the screen. **The phone is read only while a screen that watches it is on top** and the app is in front. A screen that only listens uses `ref.listen(…, weak: true)`: a plain `listen` goes on below another screen, and the phone would be read there too.
2. The six states are classes without words of their own, so no place comes into a log through them. `OwnLocationFound.isPrecise` says whether the location is accurate to 100 metres.
3. Only `LocationNotice` lets the phone ask, after its words. Never call `ask()` from anything but a press.
4. Everything has to work without a location.
5. Test it with `PlayedRiderApp`, whose `location` is a `PlayedOwnLocationSource`: `find(…)` gives a place, and it plays each block and each answer to the question.

### The search on a screen

1. `placeSearchProvider` asks for a text. Call `type(text, position)` with each change. It waits 300 ms, asks once, and shows the answer to the newest text alone. The client cannot stop a question that is on its way.
2. `PlaceChoice` shows the way to the pin, the state of the search, the results and the saved addresses. A screen gives it what a tap does.
3. `PinNaming` asks for the name of the point under a pin, 400 ms after the map came to rest. A point without a name is a point all the same.
4. The words of a result come from the map and can have the other direction. Put them through `DirectionOfText.own(…)`, as `PointRow` does.
5. A test moves the clock: `app.rest()` waits for a name, and `app.giveUp()` until the app stops repeating a question without an answer.

### The trip points

`tripPointsProvider` in `apps/rider/lib/state/trip_points.dart` has the pickup point and the destination. Each is a `ChosenPlace`, whose class says where it came from and what the app knows of it. The main map holds the provider, so both go with it. **Never store them.** With both of them the app asks for the estimate: see the next part. A pickup point can be missing although a pin stands there, when the location is known only about.

### The estimate and the request on a screen

- `tripEstimateProvider` asks for an estimate by itself when both trip points are there, and when one of them or the language changes. Its value is one of four classes: `NoEstimate`, `EstimateAwaited`, `EstimateShown` with the answer, the line and the chosen type, and `EstimateFailed`. Only the answer for the points of now arrives there.
- **An estimate that has ended asks for nothing.** `askAgain()` belongs to a press. `EstimateShown.hasEnded` takes the amounts away, and `selected` is null then.
- `tripRequestProvider` sends the request. `send()` is called from one place, the press on the button, and answers whether the app follows a trip now. **It makes the key of the press and keeps it beside the estimate.** A try after a lost answer has the same key, and another estimate, another type or another point throws it away. Nobody else makes a key.
- `HeldBack` is a limit of the server with its end. It stays when the rider changes a point, because the server counts the rider and not the points. Give its `until` to `FailureNotice`.
- What a refusal leads to stands in `_learn` of `trip_request.dart`. A new code that the app decides by gets its case there, and a test in `request_test.dart`.

### The open trip of the rider

- `openTripProvider` has the trip that the app follows, one at most. It asks `GET /trips/current` at five moments, which stand in PLAN-24 section 3.9, and follows the newest one as a live value. Use `find()` for a sixth moment, and never ask that path from a screen.
- **Nothing on the phone changes the state of a trip.** `cancel()` lets the trip go only after the server said yes. `follow(…)` takes a trip that the server has just answered.
- A trip that has ended stays until `letGo()`, which the buttons of its place call.
- `isSearchingAgain` compares two moments of the trip. `TripReadingTests` holds the server to them.
- **`TripScreen` is the place of every state,** with one `switch` for the sheet, one for what stays in sight below it, and one for the map. A new part gets a file in `lib/components`.
- `cancel(reason)` answers false when the server says that it is too late, and the trip is read again then. `showCancellation(context)` opens the choice of a reason.
- `rate(…)` sends a rating once. After `trips.already_rated` it reads the trip, so a try after a lost answer shows the rating that counts.
- The way to a new request is `requestTripAgain(…)`. It sets the trip points, and requests nothing.

### What an event means for a trip that an app follows

The table is in [02-conventions.md](../spec/02-conventions.md) section 2. It stands in the code at one place, the `change` of the live value in `open_trip.dart`.

- **An event reads the trip only when it says less than the whole change.** A new state and a new code do. A place says all there is, and comes every few seconds: one reading for each would ask the server all the time.
- So name each event that reads, and let every other one be `Unrelated()`. An event that a later plan adds then asks nothing until somebody decides it.
- `DriverLocationUpdated` has a sequence of its own, its moment. Never compare it with the one of the trip.
- Without the channel each reading brings the newest place as `driverPlace`, so a screen needs no second way.
- A test counts the questions: `app.server.of(Operations.getTrip)`.

### The place of the driver on a screen

- `driverPlaceProvider` has the newest place with its moment and its direction. It takes places from the trip and from the events, drops an older one, and forgets all of them with the state, with the trip and with the driver.
- **Show a place with its age in mind.** `isSignalLostProvider` is true when it is older than `cfg.tracking.signal_lost_s`, in the time of the server. `LostSignalNotice` says since when. The vehicle stays on the map.
- A direction can be missing. Show the sign of a place then, and a vehicle as soon as one is known, as `TripScreen` does: a vehicle that is drawn always looks somewhere.
- It lives in the memory alone. The class has no words of its own, so no log gets a place through it.
- A map that follows something asks `MapLead` whether the app still leads it. Tell it `leadTo(…)` with each move of yours and `rest(…)` with each rest of the map. The library does not say who moved the map, and the next place arrives before the last movement has ended.

### A route that a screen asks for again and again

`driverWayProvider` in `driver_way.dart` is the example. Each question costs the route service, so four things hold it back:

1. **The pause.** One question in 15 seconds, also after a failure and also for a rider who leaves the place and comes back: `wayMemoryProvider` keeps the last question, and the main map holds it.
2. **The reason.** The vehicle moved by more than 50 metres, or the next point is another one.
3. **The screen.** It asks only while somebody sees the answer. Riverpod pauses the subscriptions of a covered screen, and the provider hears it in `onCancel` and `onResume`. **A plain `ref.listen` in a `build` is no such subscription and keeps the provider awake:** write `weak: true`. Nothing may be read through `ref` inside the two callbacks, so they leave the work to a microtask.
4. **The place.** No question with a lost signal. After the app was hidden it waits for a reading of the trip, because the place in the memory is old.

Only the answer to the newest question counts. A failure shows no time and no notice.

### The place of the trip, for the history

PLAN-26 finds this:

- The place of the trip shows the open trip alone. «ليس الآن» and «العودة إلى الخريطة» let it go, and nothing leads back to it. **The history offers the rating again** while the trip has `ratingOpenUntil`, and `GET /trips` says it with `canBeRated`.
- `RatingForm` with its `RatingDraft` belongs to no trip. Give it another way to send, and keep what `rate(…)` does with `trips.already_rated` and `trips.rating_closed`.
- `FinalFare` shows the parts of a fare and leaves out the two that are zero. The invoice has the same parts.
- A trip that was completed while the app was closed opens nothing by itself (`Q-196`).
- The app does nothing with `NotificationCreated`. What it means gets its line in `open_trip.dart` or a follower of its own.

### The time of the server

**Every moment in an answer is one of the server, and the clock of a phone can be wrong.** So no screen compares a moment of an answer with `clock.now()`.

1. `core.serverTime`, in a widget `ref.watch(serverTimeProvider)`, has the difference between the two clocks. The core measures it with the header `Date` of each answer. Nothing stores it, and before the first answer it is zero.
2. Two moments of the server need nothing of this. For the time of now take `serverTime.now`. For `Countdown` and `RunningTime`, which count by the phone, take `serverTime.onPhone(moment)`.
3. A length of time, such as `Retry-After` or `resendInSeconds`, has no moment. Count it from the arrival of the answer.
4. The difference is right to about two seconds. Where less than that matters, the server decides.
5. In a test `server.clockAhead` sets the two clocks apart. Try a new screen with an hour in both directions.

### A number on a screen

- `amountText(texts, money)` writes an amount with the name of its currency: groups of three with a comma, and two decimals only when there are some. It works on the text of the server. **Never turn an amount into a `double`.**
- `distanceText(texts, metres)` and `durationText(texts, seconds)` write a distance and a duration, `timeText` a time that runs, and `texts.passengers(number)` a capacity.
- A word that follows a number has forms. Write them into the ARB files as `{count, plural, =1{…} =2{…} few{…} many{…} other{…}}`. Arabic needs them all, and English `=1` and `other`. Both languages have the same placeholders, and a form may leave the number out. `number_texts_test.dart` has the cases.
- Digits are Western in both languages.

### A text of an app

1. Add the key to `texts_ar.arb` and `texts_en.arb` in `packages/ui/lib/src/l10n/`. A text with a placeholder also needs its `@` entry in the Arabic file. Take the word from the [glossary](../spec/01-glossary.md).
2. Run `python tools/texts.py write`, and commit the three files in `generated/` too.
3. Use it as `Texts.of(context).<key>`. Put a phone number, an address or a code inside a text through `DirectionOfText.leftToRight(…)`.

The words of an error come from the server, not from here.

### A call of the server

1. Build the endpoint, and run `python tools/api.py write`. Then run `python tools/client.py write` and commit both files.
2. Call the new method of `TaxiClient`, from a provider or from `send(…)` of a form: `ref.read(coreProvider).client`. The headers, the session, the refresh, the time limits and the repeats of a `GET` are there already.
3. A call throws only an `ApiFailure`: `NoAnswer`, `Refusal` with its code, `UnreadableAnswer` or `NotSignedIn`. Decide by the code and never by a text. A code that the app decides by goes into `ErrorCodes`, and a test compares it with the conventions.
4. Teach `PlayedServer` in `packages/core/lib/src/testing/` the answer, and test the screen with it. One other answer in one test: `server.instead[Operations.<name>] = …`.

**A path with a key**, such as `requestTrip`, asks for `idempotencyKey`. Make the UUID with `newIdentifier()` when the person presses the button, keep it with what the form says, and send the same one with every repeat. `TripRequester` in the rider app is the example. A new press makes a new one. The client never makes it, because only the screen knows which press it is.

An enumeration can have the value `unknown`, from a newer server. Never send it, and show it as "not supported".

### A live value on a screen

A state that changes while a person looks at it, such as a trip or an offer, is a `LiveValue`. It reads through REST at its start, follows the events, reads at every `cfg.app.poll_interval_s` while the channel is lost, and never goes back to an older state. A screen gives three functions:

```dart
final trip = core.live<TripAnswer>(
  read: () => core.client.getTrip(tripId),
  sequenceOf: (trip) => trip.sequence,
  change: (trip, event) => switch (event.data) {
    TripStatusChanged() when event.tripId == trip.id => const ReadAgain(),
    _ => const Unrelated(),
  },
);
```

1. `ReadAgain` fits a trip, because a new state brings more than its name: the vehicle, a moment, the final fare. When an event says the whole change, give `ChangedTo` with the new value.
2. Make it in a provider, listen to `trip.current`, and call `trip.close()` in `ref.onDispose`. `current.value.value` is the newest state, and `failure` says why the last reading failed.
3. Show `ConnectionNotice` while `ref.watch(isChannelLateProvider)` is true, as the temporary home does.
4. Test it with `PlayedPhone.channel`: `send(…)` sends an event, `drop()` ends the connections, and `isReachable = false` keeps the channel away while REST works. `packages/core/test/realtime/live_value_test.dart` has one test for each rule.

Never read `core.events` for a state that a screen shows. An event alone may be missing, late or repeated.

### A trial that drives the state of an app

`apps/rider/tool/live_trial_waiting.dart` and `live_trial_ride.dart` are the examples, and `rider_of_trial.dart` has what both use. Such a trial proves more than the client of `packages/core`: when the app asks, which key it sends, and what it does with a refusal.

1. Put the file into `tool/` of the app and its line into `TRIALS` of `tools/live_trial.py`. When it needs the records of a trip, add its name to `WITH_RECORDS`: the tool then asks for the map services, and switches the records off however the trial ended.
2. Make a `ProviderContainer` with `coreProvider` overridden by a real `TaxiCore` over `LiveServer.url`, and `listen` to every provider that the screens watch. What nobody listens to is gone at once.
3. Call what the buttons call, and nothing below it. Play the other app with its own `TaxiCore`.
4. `LossyConnection` is the real network with one answer that gets lost: set `losesNext` to an operation.
5. A setting that the trial needs at its own server goes into `SETTINGS_OF`. At an environment the trial waits for what stands there.
6. Print no place, no name, no number, no code and no token, and look for them in the log of the app and of the server at the end. Look for a trip code with `hasCode` and with the order `search-codes` in place of `search`: its few digits also stand in a moment or in a duration, so only a word of its own counts.

### A setting that an app reads

1. The setting names the app that receives it: see "A setting" above.
2. Add it to `Settings` in `packages/core/lib/src/settings/settings.dart`, with its key, its default from [06-settings.md](../spec/06-settings.md) and its form, and to the list `all`. A test compares the default with the file. A flag goes into `FeatureFlags` below it.
3. Read it where it is needed: `ref.watch(settingsProvider).of(Settings.<name>)`, or `.isOn(FeatureFlags.<name>)`. Do not keep the value.

### The sending of the location

`LocationSending` in `packages/driver_location` does all of it: the request to the phone, the points, the queue, the batches and the end with the session. The driver app makes one at its start, `locationSendingProvider` in `apps/driver/lib/location/location_providers.dart`, and it works whatever screen is shown. `location_part.dart` beside it is the example of a screen.

1. **Start it** with `switchSendingOn(ref)`. It asks for the location, then for the notification, and then calls `switchOn()`. Say before in the app's own words what happens with the location: `texts.locationSendingText`. Call it while the app is in front, because Android refuses the start of the service to a hidden app.
2. **Stop it** with `switchOff()`. What waits is tried once more. A sign-out and every other end of the session stop it by themselves and empty the queue.
3. **Set its mode** with `setMode(SendingMode.inTrip)` or `outsideTrip`. The request to the phone goes on, also in the background.
4. **Show it** with `ref.watch(sendingStatusProvider)`: whether the driver wants it, its state, the reason of a block, the mode and the numbers. `openSettings()` opens the page of the phone that lifts the block. The sending then begins by itself when the driver comes back.
5. Never show, log or store a coordinate. A point leaves the queue only for the server.
6. Test it with `PlayedDriverApp` in `apps/driver/test/`: its `source` plays the phone, and its `store` is the queue.

The program of the app and the sending end together. When the driver removes the app from the recent apps, or Android ends it, nothing is sent until the driver opens the app again. Then it begins by itself.

### A container of an environment

1. Add it to `deploy/compose.yaml` with `<<: [*container, *inside]`. So it reads its own files only, has no right of the system, no port and no way out. A container that needs more says why in a comment.
2. Give an image of others its version and its digest, and write `${TAXI_REGISTRY?}` before it. When another file of the repository has the same image, both name one digest: `python tools/deploy.py check` compares them.
3. Give it a check of its health with a program that the image has, and a bound of its memory in `deploy/environments/`. Together all of them stay below 4 GB.
4. Add its name to `SERVICES` in `deploy/host/environment.py`, and what a release asks of it to `check` in `deploy/host/release.py`. The release of before does not know the container, so ask `environment.has(version, "<name>")` before you name it.
5. Its memory and its share of the processor come from the others. Together they take the 3 cores and the 3.5 GB whole, so look at what the rehearsal says of each: `docker stats` in the box.
6. When it has a secret, a release must name the missing `setup` in its first step: `secret_problems` in `deploy/host/release.py`.
7. Run `python tools/ci.py deploy` and `python tools/deploy.py rehearse`. On each host run `python tools/deploy.py setup <name>` before the next release: it brings the new image. A release that comes first is refused, and nothing changes.

### A public path

A path of the server below `/api/v1`, `/hubs` or `/admin` is public by itself. Every other one is closed: add it to `@server` in `deploy/proxy/Caddyfile`, to the table in [02-conventions.md](../spec/02-conventions.md) section 18, and to `deploy/tests/test_proxy.py`. A service that is not the server gets a `handle` of its own, which names each of its paths. A path that nobody outside may see goes into `HIDDEN` of `tools/deploy_scan.py`.

The proxy compresses what lies below `/admin/files/`, and nothing else of the server (D-331). Put a file there only when every client gets the same bytes. A page stays whole, because its compressed length can tell what it says to one person.

### A limit of the proxy

Add a `zone` to `rate_limit` in `deploy/proxy/Caddyfile`, with its number and its window as `TAXI_LIMIT_<NAME>` and `TAXI_WINDOW_<NAME>`. Both go into `deploy/environments/` and into the container `proxy` of `deploy/compose.yaml`. The proxy answers 429 with `common.rate_limited` by itself. Add the row to section 18 of the conventions, and a test with a short window to `deploy/tests/test_proxy.py`. A limit per user or per phone number belongs into the server. The build changes one line of the module for the limits, and stops when a new version has another line there: `deploy/proxy/limits.sh` says why.

### A setting or a secret of an environment

- **A setting** that every host of an environment shares goes into `deploy/environments/<name>.env`, and into the container that needs it in `deploy/compose.yaml`. The next release brings it. What only one host knows is a key of its description, in `DEFAULTS` and `settings` of `tools/deploy_host.py`.
- **A secret** is never a setting. The host makes it: add it to `make_secrets` in `deploy/host/host.py`. The server reads a file of `secrets/server` with the name of its setting, `Identity__SigningKeys__Current` for example. No value of such a file is in a variable, in a message or in a log. Then run `python tools/deploy.py setup <name>`, which makes only the missing ones.
- **A secret that comes from outside**, such as the key of a provider, needs a command that reads it from a file, like `certificate` and `push-key`. Never give it as an argument: other programs of the computer see those.

### What a project for iOS needs

Nobody has built the apps for iOS (D-053, `Q-14`). The code of the member already asks iOS for updates in the background, without a pause by the system, with the mark that the location is in use, and for the movement of a vehicle. The project then needs, in `apps/driver/ios/Runner/Info.plist`:

- `UIBackgroundModes` with `location`;
- `NSLocationWhenInUseUsageDescription`, the text of the first question, in both languages;
- `NSLocationAlwaysAndWhenInUseUsageDescription`, the text of the second one, if the app asks for the location all the time. PLAN-27 decides that.

The question about notifications and the back button of `MainActivity.kt` have no part there.

For the map, in both apps:

- iOS 15.5 or newer as the oldest one, which `maplibre_gl` asks for (`Q-100`);
- a way to switch the log of the library off, as `MainActivity.kt` does it on Android, and a search of the log of the phone for a tile;
- `NSLocationWhenInUseUsageDescription` in `apps/rider/ios/Runner/Info.plist`, in both languages, because the rider app asks for its own location since PLAN-23. No `UIBackgroundModes` and no text for "always": the member tells the package that it reads nothing in the background. `NSLocationTemporaryUsageDescriptionDictionary` is not needed, because the app takes an approximate location as one;
- the pictures of `tools/map_trial.py` by hand, because the tool drives Android only.

### A permission of an app

1. R-08 allows location, phone and storage. Another one needs a decision of the owner first.
2. Add it to the manifest in `apps/<app>/android/app/src/main/`, and to `apps/permissions.json` with the reason. The stage `apk` compares the two, also when a package brought it.
3. Look at a release build as well: `flutter build apk --release` with an address, as in "The test apps". The stage `apk` builds debug, and only a release build shrinks the code. A class that you left out on purpose needs its line in `proguard-rules.pro`, as the parts of Google Play services in the rider app.

## 8. CI

[ci.yml](../../.github/workflows/ci.yml) sets up the tools and calls `tools/ci.py`. It holds no build logic.

| Job | When | Repeat it on your computer |
| --- | --- | --- |
| `spec` | Every request to `main`, and every push to `main` | `python tools/ci.py spec` |
| `server (checks)` | The same | `python tools/ci.py server checks`: the build, the format, and the scripts of the database |
| `server (ar-SA)`, `server (en-US)` | The same. Each one is stopped after 20 minutes | `python tools/ci.py server ar-SA`, and with `en-US`: the build and the tests. Without a part behind it, the stage runs all three |
| `apps` | The same | `python tools/ci.py apps` |
| `deploy` | The same. It builds our two images and looks into them, tries the proxy before played services, and starts the containers of an environment together | `python tools/ci.py deploy` |
| `secrets` | The same. It scans the whole history with gitleaks, so a finding stays after a push. When it is no secret, the owner may allow its one line in `.gitleaksignore` (D-482). When it is one, tell him at once | `gitleaks git --redact .`, when it is installed. Do it before the first push of a branch |
| `apk` | Every push to `main`, and on demand. It also checks the permissions, the oldest Android, the names, the backup and TLS, and that the rider app holds no part of Google Play services. The two debug APKs stay for 7 days as an artifact of the run. With a test environment the two test apps are built too, and stay as long | `python tools/ci.py apk` |
| `release` | On `main`, when every other job is green and the test environment is connected. It builds the images, brings them to the host and releases them. By hand for another commit | `python tools/deploy.py build`, `bring test`, `release test` |
| `map` | By hand. It builds a map from the newest data and brings it to the host. A person makes it live with `use-map` | Section 10, then `python tools/deploy.py bring-map test <build>` |

**By hand:** `gh workflow run CI --ref <branch> -f work=checks`, or `-f work=release -f commit=<whole hash>`, or `-f work=map`.

**The settings of the test environment** are five secrets and one variable of the repository. `python tools/deploy.py connect-pipeline test` sets them all, and prints no value.

| Name | What |
| --- | --- |
| `TAXI_TEST_SSH`, `TAXI_TEST_PORT`, `TAXI_TEST_NAME` | The account with the address of the host, the port of SSH, the public name or the public address with its port. They are secrets so that no log of a run shows them |
| `TAXI_TEST_KEY` | The private key of the pipeline. The host lets it ask for four things: which parts are missing, to bring parts, a release, and the record |
| `TAXI_TEST_KNOWN_HOSTS` | The key of the host. The pipeline never trusts another one |
| `TAXI_TEST_RELEASES` | The variable `yes`. Without it the job `release` does not run, and `map` keeps its build to itself |

- One release runs at a time and none is broken off. When a newer commit is on `main` already, the run of the older one releases nothing.
- **Whoever can change the workflow on a branch can use these secrets.** The key can release any image, and an image runs on the host. So give the right to write to the repository only to people who may change the test environment.
- When the computers of GitHub do not reach the host, a person releases with the same three commands.

### The stage `server` on a large computer

A test program of .NET runs as many classes at one time as it sees processors. With 32 of them the tests that measure real time missed their limits, again and again, and each time it was another one. So `tools/ci.py` gives the tests of the stage `server` the variable `DOTNET_PROCESSOR_COUNT` with 8 on a computer with more processors, and prints it with the command. The build takes all of them. A computer with 8 or fewer, as the machines of GitHub, runs as before.

- To try another number, set the variable yourself: the tool leaves it alone.
- **Let nothing heavy run beside the stage:** no second stage, no trial, no build of an app. A test with a limit of 2 seconds does not know that the computer is busy.
- One test that fails alone, with a limit of time in its message: run its part again, `python tools/ci.py server ar-SA`. When the same one fails again, it is a fault.
- **A computer that slept or was started anew in the middle of a stage or of a trial gives no result.** The containers stand still and the clock jumps, so what failed says nothing, and what passed neither. Run it again.

### The ports of the tests

A test talks to its database and to its servers through ports of the computer. Windows has 16,384 of them for this, and keeps the port of a closed connection for two minutes. A run of the stage `server` once left more than 10,000 closed connections, and the next run could fail with `Only one usage of each socket address…`.

- `DatabasePools` in `tests/Taxi.IntegrationTests/Support/` gives all servers and all queries of one test database the same pool. A server that a test starts closes no connection at its end. Take a connection from there or through `TestDatabase`, and never open one with a pool of its own.
- An idle connection stays open for 20 seconds, so the next test finds it. The pool ends with its database.
- The container of the tests allows 900 connections. When a test fails with `too many clients already`, look for a server that nobody closes, before you raise the number.
- To look at the ports of a computer: `netstat -ano -p tcp`. The lines with `TIME_WAIT` are the closed ones.

How to read a failure: open the failed job and go to the last line that begins with `ci.py:`. It names the command that failed, and its output is above it.

| Message | Meaning |
| --- | --- |
| `NU1004` in the restore | A package changed without its lock file. Run `dotnet restore Taxi.slnx` and commit the lock files |
| `error CA…` or `error IDE…` in the build | A rule of the code. The number leads to its page in the documentation of .NET |
| `Docker is either not running or misconfigured` | The tests of the server start a database. Start Docker |
| `The setting Identity:SigningKeys:Current is missing` at the start | The server runs outside `Development` without a signing key. See section 6 |
| `The setting Identity:PanelKeys:Current is missing` at the start | The same for the key of the panel |
| `Identity:PanelKeys has no key that opens the entries of identity.panel_keys` | The key of the panel is not the one with which this database was written. See section 6. In `Development`, bring the file `panel-key` back, or begin again with an empty database |
| `db.py: db/ differs from the migrations` | Run `python tools/db.py script`, read the change and commit it |
| `Changes have been made to the model` | An entity changed without a migration. Run `python tools/db.py add <Module> <Name>` |
| `api/openapi.v1.json is not what the server describes` | The interface changed. Run `python tools/api.py write`, read the change and commit it |
| `api/realtime.v1.json is not what the server describes` | An event of a hub changed. Run `python tools/api.py write`, read the change and commit it |
| `… has a form of its own. Teach it to RealtimeDescription` | The data of an event has a type with a converter, such as `Money`. Add its schema to `RealtimeDescription` in the module Messaging, as the host has it for the other description |
| `… holds a secret, and an event is stored. Send it at once` | An event with a secret was sent with a change. Use `SendNowAsync` |
| `ARCH_13…` | A module names a type of SignalR. Send through `IRealtimeSender` |
| `ARCH_14…` | A type of the client of the fast store stands outside the `Infrastructure` of a module. Put an interface into the `Application`, see "The fast store, from a module" |
| `The setting ConnectionStrings:Store is missing` or `Store:Prefix` at the start | The server runs in `Production` or `Staging` without the address of its fast store. `deploy/compose.yaml` and the secrets of the host give both |
| `Realtime:OverStore needs ConnectionStrings:Store` at the start | The channel shall go over a store, and the server names none |
| `The fast store is away (…)` in the log, and later `The fast store is back` | The server works from the tables meanwhile, and the apps read through REST. The word says why: the connection failed, `NoAnswerInTime`, or `OOM` for a store that is full |
| 503 with `unavailable` at `/health/ready` | The database or the fast store does not answer. The log of the server names the one |
| `… points could not be written. The apps send them again` | The database refused a group of locations. The exception stands beside the line and has no place in it |
| `PlaceLeakTests` or `A coordinate is in …` | A location of a driver is in a log, an event, an answer of an error or another table. Look for a class that became a record, and for a text in an exception |
| `this host has no secret of the fast store yet` or `… is not in the registry of the host. Run first: …` | The host was set up before the version that you release. Nothing changed. Run the command of the message, then bring and release again |
| `A place of a trace is in …` from `TraceLeakTests` | A place of a ride is in a log, an event, a message, a kept answer, an audit entry or the record of the runs. Look for a class that became a record, for a text in an exception, and for a new table |
| `The points of location_pings_… differ from their tracks, so they stay` in the log | The compaction found a difference and removed nothing. A person has to look. See "The compaction" in section 7 |
| `The compaction of location_pings_… failed, and the next round goes on with it` in the log | The exception stands beside it. A limit of 2 seconds for a lock is no fault. When the line comes in every night, look at the database |
| `The next months of the points could not get their partitions` or `The compaction of the points could not begin` in the log | The round found no database, or another connection held the table for 2 seconds. It looks again in an hour, and the points are stored meanwhile |
| `A track stays for 365 days` | The database refuses it. A test leaves its tracks |
| `test_the_route_service_has_the_same_options_everywhere`, or `MatchTests` misses `--max-matching-size` | `maps/compose.yaml` starts the route service in two places and `deploy/compose.yaml` in one, all with the same options. `RouteService.MostMatchedPlaces` is the same number. Change all of them |
| `Expected: DistanceMethod.matched` or `The metres are not those of the line that was driven` from the trial `trip` | The route service did not answer, or it runs without the option for 500 places. Look at `python tools/maps.py ask` |
| `client.py: … has a body that may be left out, and is not null or one type` | The description of a body that may be missing has another form. Teach it to `read_body` in `tools/client.py`, with a test |
| `In the log: …` or `In <schema>.<table>: …` from `ChannelLeakTests` | A token or the data of an event is there. The message names it and never shows it |
| Only `ar-SA` fails | The code or the test formats, parses or compares with the culture of the machine |
| `client.py: … is not what api/openapi.v1.json describes` | The interface changed and the client did not. Run `python tools/client.py write`, read the change and commit it |
| `client.py: … is not what api/realtime.v1.json describes` | The same for the events of the hubs |
| `client.py: … Teach it to tools/client.py` | The description has a form that the tool does not know. Add it there, with a test |
| `texts.py: … does not follow from the ARB files` | Run `python tools/texts.py write` and commit the result |
| `APP-1 …` to `APP-5 …` | A rule of the apps, see section 5. The line names the file and the place |
| `APP-1 …: only packages/maps/lib/src/library/maplibre.dart may import …` | Take the map from `taxi_maps`. What it lacks goes into `MapLibrary`, so that the tests can play it |
| `Asked before a style`, `Twice: …`, `This was never added` or `No picture: …` in a test | `taxi_maps` asked the played map for something that a real map refuses |
| `APP-1 …: … may not name the package taxi_own_location` or `… geolocator` | The location of a rider belongs to the rider app and to `packages/own_location`, and the one of a driver to `packages/driver_location` |
| `Missing class com.google.android.gms…` in a release build | `apps/rider/android/app/proguard-rules.pro` is gone, or a package names one more part of Google Play services |
| `23505` with `ix_saved_addresses_home_and_work`, or `A deleted account has no saved address` | A step stored an address without the lock of its rider, or for an account that is gone |
| `APP-3 …: the text … is missing` | One of the two ARB files lacks the key |
| `In the log of the phone`, `In the plain store as …` | A test found a phone number, a code, a name, a token, a coordinate or the data of an event there. Never write one down |
| `apk_check.py: … the permission … is not in apps/permissions.json` | The app or a package asks for a new permission. See "A permission of an app" in section 7 |
| `apk_check.py: … the types of the foreground services are …` | The driver app has one, of the type `location`, and the rider app has none. A package brought another one, or its service is gone |
| `apk_check.py: … classes of Google Play services …` or `… the manifest names com.google.android.gms` | The rider app has a part of Google Play services. `maplibre_gl.playServicesLocation=false` in `gradle.properties` is gone, or another package brought it |
| `APP-3 packages/driver_location/…` for a statement of SQL | It belongs into `lib/src/queue.sql` of the member, under a name of its own |
| `Android refuses the service while the app is hidden` in a test | The code asks the phone for the location while the app is hidden. Wait until it is in front |
| `The search sees what is there` or `Expected: empty` in `queue_file_test.dart` | A point is still in the file of the queue after the sign-out |
| `maps.py: … has no glyph for …` | A font file changed, or the list of the needed letters did. The map would show a gap in a name |
| `maps.py: … nothing shows … at zoom …` | A change of `maps/style.json` hid something that PLAN-10 section 3.6 asks for |
| `maps.py: … shows … in place of …` | The text of a layer is not `$name`. No other field of the tiles is a name for a person |
| `maps.py: … reads the layer …` or `… reads the field …` | The tiles do not have it. `maps/layers.json` lists what they have |
| `maps.py: … the checks do not know the operator …` | Add it to `evaluate` in `tools/map_style.py`, with a test |
| `maps.py: … names an address outside the service` | A style leads a client to nobody else (N-15) |
| `maps.py: … writes a name, and does not begin with name-` or `… stands above …, which writes a name` | The layers that write a name stand last in `maps/style.json`, and their names begin with `name-`. The line of a route goes below the first of them |
| `maps.py: … is tracked, but …` | An output of the maps was added to git. Take it out with `git rm --cached <file>` before the commit |
| `maps.py: … has another credit than the tiles` | The line in `taxi_maps` and the one of the tiles must be the same |
| `maps.py: … does not pin the program of the search` or `… does not have its version …` | `maps/search.json` names a new program. Take the version, the address and the SHA-256 from its page together |
| `maps.py: search-cases.csv: …` or `route-cases.csv: …` | A list of cases lost its form, or has too few cases of a kind. The line says which |
| `maps.py: the list of cases does not pass, so the part is no part yet` | The new route data or search data are worse than the first ones. The lines below name the cases. The live build is untouched |
| `maps.py: … does not answer with the data of …` | A service runs, and has no data or another build. The command in the message shows its log |
| `The setting Maps:RouteService is missing` or `Maps:SearchService` at the start | The server runs outside `Development` without the address of a map service. See section 10 |
| `The search gave no answer in time after the start` | The server asked the search service for five minutes after its start, for practice (D-328). The service is down, no map is live yet, or it needs more than four seconds for an answer. A search of a person gives only the places of the company then |
| `The setting Maps:MapService is missing` or `Maps:FirstView` at the start | The same for the map of the apps and of the panel. See section 10 |
| `The_files_of_the_library_are_byte_for_byte_the_published_ones` | A file of MapLibre GL JS changed, or one came without its entry in `files.json`. Nobody changes such a file. See "A new version of the library of the panel" |
| `No_view_holds_a_script_or_a_style_or_a_handler` | See "A script of the panel" in section 7 |
| `Every_page_without_a_map_has_the_policy_of_before…` | A page got the content policy of a map without `[ShowsMap]`, or a new page has the mark. Then add it to the test |
| `… uses Taxi.Modules.….Infrastructure.…+<T…>` from ARCH-4, and no code does | Two generic types have a type parameter with the same name, and the tool of the rule takes one for the other. Give the one in `Infrastructure` another name |
| `EstimateLeakTests` names some digits | A part of a place or of a route of an estimate is in the log. Look for a class that became a record, and for an exception with the text of an answer |
| `Only_one_function_sets_the_state_of_a_trip` | The message names a method and its way: a setter, a field, EF Core or SQL. Take the step through `TripSteps` instead |
| `TripMachineTests` fails after a change of the lifecycle file | The table of section 7 and `TripRules` say different things. Change both, or neither |
| `TripLeakTests` names a part | This part of a place, of a line, of a trip code or of the text of a reason is where it must not be: in the log, in a refusal, in an event or in the audit log. Look for a class that became a record, and for a text in an exception |
| `DispatchLeakTests` names a part | A place, or the name or number of a rider or a driver, is in the log, a refusal, an event, a message, the audit log or a table of the dispatch. Look for a class that became a record, and for a text in an exception |
| `A search for a driver could not go on (…). The next round tries it again` in the log | A module or the database did not answer. The word is the kind of the failure. The search goes on by itself. When the line comes every second, look at the database |
| `The searches that are due could not be read (…)` in the log | The round found no database. It tries again every second |
| `An offer is never deleted` or `The result of an offer stays` | The database refuses it. Only the way of `Offers` changes an offer, and a test that needs an old one makes it with `SearchRows` |
| `AcceptanceRaceTests` counts two winners, or none | The condition on the row version of the trip is gone, or the acceptance asks the lock who won. The lock decides nothing |
| A search of a test sends no offer | No driver is ready. He needs a vehicle of the service type, a place not older than a minute, and the test must run `RoundAsync`. `SearchHost.DriverAsync` and `AdvanceAsync` do this |
| `NotificationLeakTests` names a part | A name, a number, a push token, a part of the key or the text of a notification is where it must not be: in the log, in an event, in a message, in the audit log or in another column. Two lists of kinds that differ say that a kind of `NotificationKinds` never ran there. Add it to the run |
| `The_kinds_are_rows_of_the_specification_…` | `NotificationKinds` and `07-notifications.md` say different things. Change both |
| `A notification goes on without …, because the question failed (…)` in the log | Another module or the database did not answer in 3 seconds. The notification went out without this part |
| `The push service failed, status …. Failures in a row: …` in the log | No answer, an answer of the kind 5xx, or one that nobody can read. The push is tried again until its end. From the fifth on the service has a pause of 10 seconds. In an environment look at the way out of the proxy |
| `The push service refuses the Key of a push …` | The key was withdrawn, or may not send for this project. Bring another one with `push-key` |
| `The push service refuses the Message of a push …` | A mistake of the program: a field of the message is wrong. No push token was forgotten for it |
| `No push goes out, because Push:ServiceAccount is not set` or `… is no key of a service account` at the start | The first one is no fault. The second one says that the file is damaged. Bring it again |
| `The text of staff for … does not count any more` | A new version changed the values of the kind. Open `/admin/messages/texts` and write the text again |
| `deploy.py: The file is no key of a service account` or `The key of the service account has no right …` | The file is not the one that Google gives, or a member of it is damaged. Nothing was sent |
| `The two sides did not meet.` from `TripRaceTests` | One of the two callers waited for no lock within the time. The lock of the rider or the condition on the row version is gone, or the computer is very slow |
| `A trip event is never changed or deleted`, `A trip is never deleted` or the same of a payment | The database refuses it. Correct a wrong record with another one |
| `trips.code_locked` for the right code, on a running server | Its attempts are over, or no key opens the code. The second one happens when the key of the panel changed without the way of section 6. Staff issue a new code |
| `CodeRaceTests`, `CodeReturnRaceTests` or `CompletionRaceTests` counts a deadlock | Two ways take the locks of a trip in two orders. See "A step of a trip, in the module Trips" in section 7 |
| `A trip that has ended is never changed` | The database refuses it. What comes after the end of a trip needs a table of its own |
| `InvoiceNumberTests` finds a gap or a number twice | The trigger lost its turn, or something sets the number beside it |
| `An SMS ntf.trip_code_rider ended as Failed (…). Nobody tries again` in the log | The provider failed or gave no answer in 10 seconds. The rider has the code in the trip. The word is the kind of the failure |
| `The trip codes that wait for their SMS could not be read (…)` in the log | The round found no database. It tries again every second |
| `TrialCatalogTests` or `trial-catalog` with a code of the catalog | A record of the trial meets one that somebody made. The code says which rule refused it |
| `The service type of the trial has no estimate` from the trial `waiting` or `ride` | As the next line says for the trial `trip` |
| `PartyNumberLeakTests` finds a number | An event, a message, a kept answer, an entry or a log line got the number of a party. It belongs into the answer of a trip alone. See "The number of the other party" in section 7 |
| `live_trial.py: the code of a trip is in …` | The server wrote a trip code into its log. The line stands in that file |
| `There is not an estimate of the service type of the trial after … s` from the trial `trip` | The fare rule of the trial did not begin, or no road leads between its two places. The answer of `trial-catalog` says from when on the rule counts |
| `client.py: the two descriptions differ in the schema …` | A type is in the interface and in an event, with two forms. Give the event a type with a name of its own, or make both the same |
| `RecordLeakTests` names a word | This planted name, plate, corner, place, amount or reference is in the log. A page or a service wrote it there, or gave it to an exception |
| `browser_trial.py: … the map does not fill its area` | The map took the size of its area at a moment when the area had none. Look at `map.mjs` and at the heights in `panel.css` |
| `browser_trial.py: … a request has no answer: […]` | The page waits for these paths since a minute. Ask the first of them yourself, and look at the log of the server and of the map service |
| `browser_trial.py: … got no tile, so its map is empty` | The picture was still and every request was over, and no tile came. Look at the style and at the description of the build, which name the address of the tiles |
| `browser_trial.py: … a form led to …` | The form came back or went elsewhere. The message has the words of the page |
| A map without names in the pictures of `map_trial.py` | The emulator draws by software. Start it with `-gpu host` |
| `browser_trial.py: the browser never showed the next page` | The browser held the form back, because a field that it needs is empty, or the server is gone. The message has the title of the page |
| `Nothing_of_a_deletion_is_where_it_does_not_belong` or `The_name_and_the_number_stand_nowhere_any_more` names a column or a line | A name, a number, a code, a fingerprint or the number key is where it must not be. Look for a class that became a record, for a text in an exception, and for a new table that stores something of a rider. See "What a module keeps of a rider" in section 7 |
| `The number key cannot be read` in the log | The key of the panel is not the one of this database. See section 6. Nobody can delete an account meanwhile |
| `The first rows of the module Identity are not written yet (…)` in the log | The server found no database at its start, or no tables. It tries again every 10 seconds. Until then a registration finds no document |
| `A version of a document is never changed or deleted` or `An acceptance is never changed or deleted` | The database refuses it. A correction is a new version |
| `ck_riders_deleted_at` in an error of the database | A step empties the number of a rider without the deletion, or leaves a name in a deleted account. Only `Rider.Delete` does this |
| `identity.consent_required` in a test or a trial that registers a rider | The name alone finishes no registration. Accept both documents, as `AppUser.EnterAsync` and `finishRegistration` in `live_server.dart` do |
| `Only one usage of each socket address…` or `too many clients already` in the tests of the server | See "The ports of the tests" above |
| `browser_trial.py: … a breach of the content policy` | The message has the word of the policy and the address. A script or a style asks for something that no page may load |
| `The map service … failed: …` in the log of the server | The service gave no answer, or one that nobody can read. The line has the kind and how many failures came in a row. From the fifth on the server leaves the service alone for 10 seconds |
| `Nothing was added. The file is wrong:` from `add-places` | The lines below name each wrong line of the file. Correct them and run it again |
| `live_trial.py: the map service … does not answer` | Run `python tools/maps.py start` first |
| `app_rules.py: … the text … has other placeholders` at a text with forms of a number | One form names a placeholder that the other language does not have. A form may leave the number out, and the text as a whole may not |
| `TripReadingTests.The_first_search_begins_at_the_request…` | The server sets `searchingAt` of a first search to another moment than `requestedAt`. The rider app would then say that a driver gave the trip back. See T-01 in [05-trip-lifecycle.md](../spec/05-trip-lifecycle.md) |
| `It did not happen within 960 seconds` from the trial `waiting` at an environment | The search did not end. `cfg.dispatch.search_timeout_s` is 900 at most, so look whether the dispatch runs |
| `apk_check.py: … the identifier is …` or `… the icon … is not the one of this kind of app` | A test app lost what tells it apart, or another build has it. See "The test apps" in section 6 |
| `apk_check.py: … does not know the address of the test environment` | The build got no `TAXI_SERVER_URL`, or another one |
| `deploy.py: … has another digest than in …` or `… has no digest` | Two files of the repository pin one image differently, or a file pins none. Take the digest from the page of the image, and change every file |
| `deploy.py: The proxy has other words than the server` | A text of an error changed in the server. Run `python tools/deploy.py answers`, read the change and commit it |
| `deploy.py: taxi/server:… is not right` | A file, a user or a setting is in an image and does not belong there. The lines below name it. `deploy/server/Dockerfile.dockerignore` keeps files out |
| `deploy.py: The host of … does not fit` | The lines below say what is missing. Nothing was changed there |
| `deploy.py: … changed since the last step` | Something beside ours changed on a shared host. See "The guard" in section 11 |
| `the fence refuses this release` | The compose file of the release reaches beyond ours, or `tools/map_style.py` changed. The lines below name it. See "The fence" in section 11 |
| `have to stay free` | The disk of a shared host is too full for this step. Nothing was written. Only the owner of the host frees it |
| `deploy.py: SSH does not reach the host of …` | Try `ssh` with the same account. The tool asks no question, so the key must be known on both sides |
| `The setting Public:Address is missing` or `Public:Proxy` at the start | The server runs outside `Development` without its public address or without the address of its proxy. `deploy/compose.yaml` gives both |
| 421 from the server | A request with another name than the one of `Public:Address`. The proxy refuses such names by itself |
| `deploy.py: The rehearsal FAILED` | The line names the part. The box stays, and `python tools/deploy.py rehearse <part>` tries it again |
| `getaddrinfo failed` in the rehearsal of a host of its own | Windows knows `taxi-box.localhost` only while the computer is in some network. Connect it and start the part again. The shared host has an address, and needs no name |
| `the values inside the app are the defaults of the specification` | A setting differs between `settings.dart` and `06-settings.md` |
| `Unable to satisfy … pubspec.yaml using … pubspec.lock` | A dependency changed without the lock file. Run `flutter pub get` and commit `pubspec.lock` |
| `leaks found` in `secrets` | A secret is in a commit. **Do not push again.** Make the secret invalid first, then tell the owner: a new commit does not remove it from the history |

## 9. How a change reaches `main`

1. One plan, one branch: `plan-NN-<slug>`, from the newest `main`.
2. Run `python tools/ci.py all`, push the branch, and open a request to `main`. After a change in `deploy/` or of `tools/deploy.py` run `python tools/deploy.py rehearse` too: no job does it.
3. The jobs `spec`, `server` in both cultures, `apps`, `deploy` and `secrets` must be green.
4. The request is merged on the host with a merge commit.
5. The run on `main` must be green too, with the job `apk`. With a test environment it ends with the job `release`.

**When GitHub gives no machine:** no job of a run has begun after 30 minutes. Start the run anew, once, and wait for 30 minutes more. Then the checks count as not run, and the owner decides (D-552). A merge needs the word of the owner, a `python tools/ci.py all` that passed at the commit of the request, a scan for secrets over the commits of the branch, and a report that says what nobody has seen: no stage ran on Linux, and `apk` only where somebody ran it. A red job is never merged over.

Nobody pushes to `main` directly, and nobody rewrites history that was pushed. Secrets, key stores and signing files never enter the repository. `.gitignore` covers their usual names, and the job `secrets` looks for the rest.

## 10. The maps

The maps are our own: tiles from public map data with two styles, routes, and a search. Three services give them, and `python tools/maps.py` does every step and prints each command of Docker before it runs. You need Python, Docker, 9 GB of free disk, and for the first build a network that carries 1.1 GB. The search data need Python 3.14 or later.

| Word | Meaning |
| --- | --- |
| Build | Three parts with one name, `syria-<day of the map data>`: the tiles in `maps/out/tiles`, the route data in `routes`, the search data in `search`. Beside each part is its record, with the same name and `.json` |
| Live build | The one that the two styles name, and that the two other services run on |
| Style | `taxi-ar` shows the Arabic names, `taxi-en` the English ones. Both show the name of the map data where theirs is missing |
| Map service | Martin, on port 3200. The apps and the panel ask it |
| Route service | OSRM, on port 3202. Only the server asks it |
| Search service | Photon, on port 3203. Only the server asks it |

### The first build

1. `python tools/maps.py fetch` downloads the map data of Syria, the search data, the program of the search and the other sources, 1.1 GB once. It compares each file with the MD5 of its host, and the program with the SHA-256 in `maps/search.json`. If it stops, run it again: it goes on where it was.
2. `python tools/maps.py build` makes the three parts, checks them and writes their records. It takes three minutes on a computer with 32 processors. Each new part of the routes and of the search runs for a moment beside the live one and must pass its list of cases.
3. `python tools/maps.py use syria-<day>` makes this build the live one. The line before tells you the name.
4. `python tools/maps.py start` starts the three services. Only this computer reaches them.
5. `python tools/maps.py ask` asks each service for everything that a client or the server needs, and stops at the first thing that is wrong. It also sends planted values and looks for them in the logs of the services.

A build of PLAN-10 has tiles only. `python tools/maps.py routes syria-<day>` and `python tools/maps.py search syria-<day>` give it the two other parts.

When the network does not carry a file, the message names its address and its place. Download it elsewhere, put it there together with a file `<name>.md5` that holds its MD5, and run `fetch` again.

### The server beside the maps

`src/Taxi.Host/appsettings.Development.json` has the addresses of the two services, so a server of a developer uses them as soon as they run. Without them it works too: a search has the places of the table alone, and a route is `common.temporarily_unavailable`.

`python tools/live_trial.py maps` proves the whole way in about two minutes: a server with a database of its own, a rider who signs in through `taxi_core`, both lists of cases through the three paths, the times, and what the rider gets while a service is stopped.

### Look at the map

- **In a browser:** open `http://localhost:3200/?tab=styles&style=taxi-ar#map=13/33.5138/36.2765`. The numbers are the zoom, the latitude and the longitude. After some seconds the map is in the middle. `taxi-en` in the address shows the other style.
- **As pictures:** `python tools/maps.py pictures` draws 13 views in both styles into `maps/out/pictures/<build>/`. A warning of the service fails the command. What a name lost to its neighbour only your eyes find, so look at each picture after a change of the style.
- **On an emulator or a phone with a cable:** `adb reverse tcp:3200 tcp:3200` lets the phone reach the service at the same address. See "The map on a device" in section 6.
- **In the panel:** `http://localhost:5135/admin/map`, for everybody who is signed in.

### Change the style

`maps/style.json` is the one source. It has the form of a style of MapLibre. A text that begins with `$` stands for an entry in `values`, and `$name` for the name in the language of the style. After a change run `python tools/maps.py check`, then `use <build>` with the same build, and reload the page. A new style with a name of its own needs `stop` and `start`.

### The build of every month, the exchange and the way back

1. `python tools/maps.py fetch newest`, then `python tools/maps.py build`. `newest` renews the map data and the search data. To renew another source, delete its file and its `.md5` file first. The new build stands beside the live one, and clients notice nothing. **The build before the live one is removed now.** So at most two are there.
2. Look at it: `python tools/maps.py pictures <new build>`. Read the shares of the two lists in the output.
3. `python tools/maps.py use <new build>` is the exchange. The next client that reads a style gets the new tiles, and an open map goes on with its own. **The route service and the search service start again, and give no answer for 5 and for 15 seconds.** The server answers meanwhile as for a service that is down.
   A phone draws the first map after the exchange from the style that it kept, and the second one from the new build. The build before the live one is still there, so both have their tiles.
4. The way back is `python tools/maps.py use <old build>`, with the same pause. `python tools/maps.py list` shows both names and their parts.

`python tools/maps.py trial <other build>` goes there and back, while clients ask without a pause. It counts the requests for tiles that fail, and measures the pause of the two services.

A build that fails a check stays in `maps/out/work` and does not reach a service. When it says that a layer or a field is new or gone, read what changed. If the change is wanted, `python tools/maps.py layers` writes `maps/layers.json` again. Commit it and build again.

### The two lists of cases, and a file of the company

`maps/search-cases.csv` has searches with the place that they must find, and `maps/route-cases.csv` trips with a bound for their length and their speed. Each new part runs its list before it is published. Every whole name must be found, and each other kind has a floor, `# floor <kind>: <share> %`, which is the share of the first build.

- `python tools/maps.py cases` runs both lists against the running services.
- `python tools/maps.py cases <file>` runs a file of the company in the same form, for N-12 and N-13. A spreadsheet writes it as CSV, with commas, semicolons or tabs. Its first row has the names of the columns.
  - Addresses: `kind,text,language,place,city,lat,lng,metres`. `metres` is how far a result may be from the place. `at_lat` and `at_lng` can hold the position of the person. The output has the share that was found, and the lines that missed. Each of those addresses goes into the places table.
  - Trips: `from,from_lat,from_lng,to,to_lat,to_lng,cities,at_most_km,slowest_kmh,fastest_kmh`, and `minutes` for the time that somebody measured. The output then has the median difference to the real times.
- A file with addresses of people does not belong into the repository.
- A place that a list names can disappear from the map data. Look it up on openstreetmap.org, and replace the case.

### What a server of the maps needs

Measured with the extract of 2026-12-22 on a computer with 32 processors. Section 11 has the host of an environment, and PLAN-42 decides about production.

| What | Tiles | Routes | Search |
| --- | --- | --- | --- |
| Memory of the service at rest | 45 MB | 448 MB | 444 MB |
| The same under requests | 85 MB at 1,100 requests in a second | 552 MB | 768 MB |
| Most memory of the build | 2.7 GB | 1.9 GB | 1.6 GB |
| Time of the build | 37 seconds, and 5 for the checks | 60 seconds | 42 seconds |
| Disk of one build | 118 MB | 498 MB | 20 MB |
| Image | 0.9 GB for the service and the build | 0.4 GB | 0.4 GB, and 0.1 GB for the program |

- The search service unpacks its archive into the memory of its container. That is part of the numbers above.
- The sources take 1.1 GB of disk.
- One request after the other, the services themselves answered within these times, and the server through the code of the apps within the others. The first ones have a new connection for each request, while the server keeps its connections:

| Question | Service: the middle one | 95 of 100 below | Through the server: the middle one | 95 of 100 below |
| --- | --- | --- | --- | --- |
| Search | 10.8 ms | 41.9 ms | 10.8 ms | 22.9 ms |
| Address of a point | 5.5 ms | 32.3 ms | 6.3 ms | 11.1 ms |
| Route | 4.5 ms | 30.6 ms | 5.5 ms | 10.1 ms |
| Travel times from 100 places | 14.4 ms | 41.5 ms | | |

- **For the way of a ride** the route service starts with `--max-matching-size 500`. Its default of 100 refuses a ride of ten minutes. 360 places took 34 ms, and 2,000 places in five parts 23 to 35 ms.
- The route service needs the folder `routes`, the search service the folder `search` and the program in `sources`. Both only read them, and neither needs a port that others reach. `Maps__RouteService` and `Maps__SearchService` give the server their addresses. A server outside `Development` does not start without them.
- The map service needs the folders `tiles` and `styles`, `maps/martin.yaml` and the two font files, and only reads them. `TAXI_MAPS_OUT` moves the outputs to another folder.
- Give the public address once: `python tools/maps.py use <build> https://<name>/<path>`. Later exchanges keep it.
- The apps and the panel learn the same address from the server: `Maps__MapService=https://<name>/<path>`, without a slash at its end. `Maps__FirstView=36.2021,37.1343,11` is how a map opens: latitude, longitude, zoom. This one is the middle of Aleppo (D-229). A server outside `Development` does not start without both.
- A page of the panel asks the map service from another address than its own. The service allows that, and a proxy before it has to leave this header, `Access-Control-Allow-Origin`, as it is.
- On Windows only a container may move a file into `tiles` or remove it, or the service does not see it. The tool does that. Do not do it by hand while the service runs.

### Sources, licences and credits

`maps/sources.json` and `maps/search.json` have the page of each source. This is no legal advice.

| What | From | Licence | Asks for |
| --- | --- | --- | --- |
| Map data of Syria, for the tiles and the routes | OpenStreetMap, as Geofabrik cuts it | ODbL 1.0 | `© OpenStreetMap contributors` on every map |
| Search data of Syria | OpenStreetMap, as GraphHopper publishes them for Photon | ODbL 1.0 | The same line |
| Areas of the sea | OpenStreetMap, as osmdata.openstreetmap.de prepares them | ODbL 1.0 | The same line |
| Middle lines of lakes | OpenStreetMap, through osm-lakelines | ODbL 1.0, and MIT for the tool | The same line |
| The world at the smallest scales | Natural Earth | Public domain | Nothing |
| Schema of the tiles | OpenMapTiles | CC-BY 4.0, and BSD for its code | `© OpenMapTiles` on every map |
| Planetiler, Martin | Their container images | Apache-2.0 | Nothing on the map |
| OSRM, with its profile for cars | Its container image | BSD-2-Clause | Nothing on the map |
| Photon | The release on its page at GitHub. `maps/search.json` has its SHA-256 | Apache-2.0 | Nothing on the map |
| Java for Photon | The image `eclipse-temurin` | GPL-2.0 with the Classpath Exception | Nothing on the map |
| `maplibre_gl`, in the apps | pub.dev | BSD-3-Clause | Its licence. Flutter puts it into the app |
| MapLibre Native for Android, in the apps | Maven Central, through Gradle | BSD-2-Clause, and Apache-2.0 for two of its parts | Its licence. Nothing puts it into the app yet: PLAN-45 needs it |
| MapLibre GL JS, in the panel | The registry of npm. `files.json` has its hashes | BSD-3-Clause | Its licence, which stands beside it |
| Font | IBM Plex Sans Arabic, in `packages/ui/fonts` | OFL 1.1 | Its licence, which the apps carry |

What the server uses for its fast store:

| What | From | Licence | Asks for |
| --- | --- | --- | --- |
| Valkey 9.2.2, the program of the store | The image `valkey/valkey`. The licence stands in `COPYING` of its release, and not in the image | BSD-3-Clause | Its licence, for who gives the program to others |
| `StackExchange.Redis` 3.6.0, the client, with `RESPite` and `System.IO.Hashing` | NuGet | MIT | Its licence |
| `Microsoft.AspNetCore.SignalR.StackExchangeRedis` 10.0.16, with `MessagePack` and `Microsoft.NET.StringTools` | NuGet | MIT | Its licence |

### Remove what the maps left on a computer

1. `python tools/maps.py stop`
2. Delete the folder `maps/out`. The next build then downloads 1.1 GB again. Each `fetch newest` leaves an older `syria-<yymmdd>.osm.pbf` of 85 MB and an older `photon-dump-syria-release-<yymmdd>.jsonl.zst` of 6 MB in `maps/out/sources`. You can delete each alone, together with its `.md5` file.
3. `docker image rm` with the images that `docker image ls` shows for `planetiler`, `martin`, `osrm-backend` and `eclipse-temurin`.

## 11. The environments

`Development` is the computer of a developer. The **test environment** has the name `Staging` in the system, and production the name `Production`. The two run the same containers on a host with Linux, and only a commit runs there. Production comes with PLAN-42.

`python tools/deploy.py` does every step and prints every command of the host before it runs. It needs Python, Docker, Git and the program `ssh` on your computer. What runs on the host is in `deploy/host/`, and needs Python alone.

| Word | Meaning |
| --- | --- |
| Host | A computer with Linux that the company rents or owns. An environment has one |
| Version | The first 12 signs of the hash of a commit. A tree with changes has a mark behind them, and no host takes it |
| Registry | The store of the images, on the host itself. Only the host reaches it. A release asks nobody else |
| Fast store | The container `store`: the newest places of the drivers and the messages of the channel, in its memory alone |
| Release | An exchange of the version that runs, in seven steps. It goes back by itself when one of them fails |
| Record | The file of the host with every release, way back, reset and exchange of the map |
| Door of the team | The page `/dev/sms` with the codes and the pushes of the test provider, behind a password |
| Way out | The address of the proxy on the network inside, where it takes two questions of the server to the push service |
| Box | A container of this computer that plays a host, for the rehearsal |
| Shared host | A host on which ours stands beside a neighbour: what runs there and is not ours. See "A shared host" |

### What a host needs

| What | Least |
| --- | --- |
| System | Linux on x86-64, with Docker Engine 28, Compose 2.24 and Python 3.8. The clock follows a time server |
| Computer | 2 cores, 4 GB of memory, 40 GB of disk. The setup wants 20 GB of it free |
| Account | One for the environment, with SSH by key. It reaches Docker without a password. **Such an account has all rights of the host.** So the host has no other work, unless its owner says that ours may stand beside it: see "A shared host" |
| Network | 80 and 443 are open to everybody, and the port of SSH to those who need it. Docker opens a port past the firewall of the system. Every other container of the environment has no port |
| Name | A public name whose DNS leads to the host, over IPv4, or the address of the host itself. Without an entry for IPv6: the limits count addresses, and over IPv6 all clients would be one |
| Certificate | One of three ways: `authority`, `files` or `own`. See below |

### The description of a host

It is no tracked file, because no address of a host stands in the repository. Write `deploy/test.local.json`, which git ignores:

```json
{
  "host": "<account>@<address of the host>",
  "publicName": "<public name>",
  "certificate": "authority",
  "contact": "<address of contact for the authority>"
}
```

| Key | What | Without it |
| --- | --- | --- |
| `port`, `key`, `knownHosts` | The port of SSH, the file of a key, the file with the keys of hosts | 22, and what your SSH takes by itself |
| `folder` | The folder of the environment in the home of the account. It is also the name of its containers | `taxi-test` |
| `httpPort`, `httpsPort`, `publicPort` | The ports of the host, and the one that clients use when a router stands before the host | 80, 443, and the one of the host. On a shared host none, 8443, and the one of the host |
| `registryPort` | The port of the registry on the loopback of the host | 5000 |
| `mayStandBeside` | `true` when the owner of the host says that ours may stand beside his other work. The host is then a shared one | `false` |
| `acceptedTerms` | `true` when the owner read and accepted the terms of the authority himself. The way `authority` needs it with an address and on a shared host | `false` |

- **`authority`** gets a certificate by itself and renews it. It begins with the first release. Whoever writes this word accepts the terms of the authority, so **only the owner decides it**. The authority is the one in `deploy/environments/test.env`.
- **`files`** takes a certificate that you have: `python tools/deploy.py certificate test <chain> <key>`, before the first release, and again before it ends.
- **`own`** makes one that no phone and no browser trusts. The rehearsal takes it, and nobody else should.

**A certificate for an address** is for an environment without a name: `publicName` is then the address of IPv4. The authority gives it for about six days, and the proxy renews it by itself, so a proxy that is down for a week has none. The proof comes over port 80, never over 443. The first release takes a certificate of the authority's directory for trials, which no app and no browser trusts. When that worked, ask the real one:

```
python tools/deploy.py ask-authority test real
```

The host counts these orders and refuses a fourth one within seven days. `state` shows from which directory the certificate came and when it ends, and says so loudly below two days. Then look at `log test proxy`.

SSH has to know the key of the host. Connect once with `ssh`, and compare the fingerprint with the one that the provider shows. The tool never accepts an unknown host.

### The first time

1. `python tools/deploy.py look test` shows in numbers what the host has and what it lacks. It changes nothing.
2. `python tools/deploy.py setup test` looks at the host first and changes nothing when something is missing. Then it makes the folder and the secrets, starts the registry, and brings the images of others, 0.5 GB. Run it again after a change of the description, of an image of others, of a secret or of `deploy/host/`. It keeps the secrets and the data, and makes what is missing.
3. `python tools/deploy.py build`, then `bring test`: our images of the commit that you have checked out.
4. `python tools/deploy.py password test` makes the password of the team. The tool writes it into a file of your home and shows the path, never the password. Hand it over by a safe way. The command makes a new one each time, and the old one ends at once.
5. `python tools/deploy.py release test`. The next part says what happens.
6. Bring a build of the map and make it live: see "The maps of an environment".
7. `python tools/deploy.py scan test`: only 80, 443 and the port of SSH answer, and the hidden paths are 404.
8. `python tools/deploy.py connect-pipeline test`, when the pipeline shall release `main` by itself. See section 8.

### A release

```
python tools/deploy.py build
python tools/deploy.py bring test
python tools/deploy.py release test
```

The three commands take the commit that you have checked out. `bring` sends only what the registry lacks. The seven steps run on the host, so a lost connection breaks none of them:

1. The images come out of the registry, by their digests. When one of them or a secret is missing, the release is refused here, and nothing has changed.
2. The program of the migrations starts and says how many are pending. It changes nothing before step 4. When it does not start, the release is refused here. Then a copy of the database, beside the last two.
3. The server stops. The clients see `common.temporarily_unavailable` now, and the apps try again.
4. The migrations, when some are pending. The new fast store, proxy and maps start beside them. The fast store begins empty.
5. The new server starts, as soon as the migrations and the fast store are there.
6. The checks: the fast store, the readiness of the server, the version and a search from inside. Through the proxy the settings of the app, the sign-in page of the panel, the door of the team and two hidden paths, and when a map is live a style and the tile of the first view.
7. The record.

- The server is away from step 3 to the end of step 6. The command says for how many seconds, and the record keeps it as `pauseSeconds`. In the box of the rehearsal it is 8 to 10 seconds, with a migration or without one. A host with a small share of a processor needs several times as long.
- **The database runs through a release.** Its container is made again only when `deploy/database/prepare.sh`, `db/bootstrap.sql`, its image or its part of `deploy/compose.yaml` changed. The host keeps those two files in `database/<hash>/`, one folder for all releases with the same ones. The first release after such a change, or after a change of the networks, takes longer, and so does the first one with this rule: the migrations start only after the stop.
- **When a step fails,** the host brings the version of before back, and the database too when migrations had begun. A release without a pending migration keeps the database as it is. The command ends with an error and says what happened, and the record has a line. When the way back fails too, `back` tries it again. A map that does not answer stops a release, and never a way back.
- **A release that makes the table of the locations anew** holds the server away for longer: 1.5 seconds for 100,000 points and 9.3 seconds for a million, on a computer with 32 processors. The release of PLAN-21 does it once. A way back without the copy keeps the split table, and the version of before works with it.
- **The release of PLAN-22** adds tables and columns to `identity`, and changes no row. At its first start the server writes the number key, and outside `Production` a sample of the terms and of the privacy policy. The rider app of before PLAN-22 cannot finish a registration there, because it shows no documents: install the new test app. A rider who was active goes on with either app. A way back keeps working with the new tables: the version of before registers a rider without an acceptance, and does not see the block of a deleted account.
- **The release of PLAN-23** adds the table of the saved addresses and two triggers to `identity`, and changes no row. An environment that lacks PLAN-22 gets it with this release: see the line before. The rider app of before goes on as it was. Install the new test app for the main map. A way back keeps the table, and the version of before removes the addresses of an account with it, because the database does it.
- **The release of PLAN-24** brings no migration and no change of the server. Install the new rider test app: with it a rider requests a trip and waits for a driver. What a rider sees from the acceptance on comes with PLAN-25.
- **The first compaction** of an environment comes when its oldest month ended more than `cfg.retention.ping_compaction_days` ago, by default 30 days. Points of December 2026 are due at the end of January 2027. `tracking.compaction_runs` says how it went.
- One release runs at a time. A second one is refused.
- **A change of `deploy/host/` needs `setup`** before the release, as above. A host with the older programs releases a newer version too, in the older way and with the longer pause.
- **When the host stopped in the middle,** `python tools/deploy.py state test` says so, and `back` repairs it.
- `python tools/deploy.py release test <version>` releases one that the registry still has. It keeps the five last ones.

### A host that was set up before the fast store

An environment has one more container since PLAN-17, with an image and a secret that only `setup` brings. Run these once, in this order, on the commit that you release:

```
python tools/deploy.py build
python tools/deploy.py setup test
python tools/deploy.py bring test
python tools/deploy.py release test
```

- **A release that comes before the setup is refused** in its first step. It names what is missing and the command, `python tools/deploy.py setup`. Nothing has changed then: the version of before runs on, and its containers were never stopped. The same holds for a release of the pipeline.
- The setup keeps the database, the secrets and the version that runs.
- On a shared host the neighbour has to be as the last picture shows him, as before every step.
- **The way back to a version from before PLAN-17 needs `back test --with-copy`.** That version does not know the new columns, so with the new tables it could store no location and no trip. What happened since the release is lost then. The way back takes the container `store` away. A release that fails by itself brings the database back too.

### The way back

`python tools/deploy.py back test` brings the version of before within a minute. **The database stays as it is,** so the old version must work with the new tables. When it does not, `back test --with-copy` also brings the copy that the release made. Everything that happened after that copy is lost then. Tell the people who use the environment first.

`python tools/deploy.py record test` shows what happened when, and by whom: a person or the pipeline. `state` shows what runs now, and `log test <container>` the last lines of `proxy`, `server`, `database`, `store`, `maps`, `routes` or `search`.

### The maps of an environment

1. Build one on your computer as in section 10, or by hand in the pipeline (section 8).
2. `python tools/deploy.py bring-map test syria-<day>` brings it into the registry of the host as one thing: the tiles, the route data, the search data and the program of the search.
3. `python tools/deploy.py use-map test syria-<day>` checks it and makes it live. The search gives no answer for up to half a minute, and for a minute and a half or more on a busy host. The server answers without it. The command shows the pause.
4. The way back is `use-map` with the build of before. The host keeps two.

An environment works without a map. The apps then say that the map cannot be shown.

### The push service

A push reaches a phone through FCM, a service of Google. **No project at Google exists yet, so no environment has a key and no push leaves one.** `Q-147` asks who makes the project. Without a key the test environment keeps the pushes in its test provider, and production sends none. The lists, the realtime channel and the SMS do not depend on it.

1. The owner makes the project and the key of a service account that may send with FCM, and reads and accepts the terms himself. Google gives the key once, as a file of JSON.
2. `python tools/deploy.py push-key test <file>` checks the form of the file on this computer and brings the five members that the server reads. No message has a part of the file or its name. The host keeps them as a secret and starts the server again, for some seconds.
3. `python tools/deploy.py state test` says `push: a key is there`.
4. Delete the file on this computer, or keep it where secrets are kept. It never stands in the repository.
5. `python tools/deploy.py push-key test none` takes the key away. Take it away at Google too when somebody else may have seen it.

- A host knows this command only after a `setup` with a version from PLAN-19 on.
- `cfg.feature.push` switches the pushes off without a release. One that waits does not go out then.

**The way out.** The server has no way to the internet. It asks the proxy at `http://<address inside>:8090`, and the proxy passes on `POST /token` and `POST /v1/projects/<project>/messages:send`, each to one fixed name outside. Everything else gets 404. Nobody outside reaches this address, and the proxy writes no line about a question. The names stand in `deploy/compose.yaml` as `TAXI_PUSH_SIGN_IN` and `TAXI_PUSH_SERVICE`. `deploy/tests/test_way_out.py` plays them with `outside.py`, and so does the rehearsal of a shared host. A next service outside, such as the provider of SMS, gets a part of its own there.

### The team

- **A code of a sign-in or of a trip:** open `https://<public name>/dev/sms` with the user name `team` and the password. No SMS is sent. The kind in the row tells them apart: `ntf.otp_code` and `ntf.trip_code_rider`. Below the messages the page shows the last 50 pushes while no key of a push service is there: the time, the app, the kind, the text, and the trip or the offer. It names no phone. `Production` has no such page: neither its proxy nor its server knows the path.
- **The commands of the server** run through the tool. Each has the form of section 2:

```
python tools/deploy.py server test add-driver 0955000201 "<made-up name>"
python tools/deploy.py server test set-vehicle 0955000201 "<plate>"
python tools/deploy.py server test trial-catalog 0955000201 33.5138 36.2765
python tools/deploy.py server test trial-catalog off
python tools/deploy.py server test add-staff sara SystemAdmin "<made-up name>"
python tools/deploy.py server test location-report 0955000201 last 10
python tools/deploy.py server test add-places <file>
```

- `add-staff` prints the setup link, once.
- `set-vehicle` gives a driver his vehicle, and `none` in place of the plate takes it away. Without a vehicle he gets no offer. A host knows this command only after a `setup` with a version from PLAN-18 on, because the list of the commands belongs to the program of the host. Until then it answers `only these commands of the server pass`.
- `trial-catalog` makes what the trial of a whole trip needs, and `off` takes it from the riders again. The trials `trip`, `waiting` and `ride` do both by themselves: `python tools/live_trial.py --environment test trip`. **Run one of the three at a time:** each switches the records off at its end. `ride` needs nothing more than `trip`, and takes about as long as on a computer. It leaves an invented rider and an invented driver with one cancelled and one completed trip. `waiting` waits there for the whole search time of the environment, 180 seconds by default, and leaves an invented rider with trips that ended. A host knows this command after a `setup` with a version from PLAN-20 on.
- **No real person is in the test environment:** no real name, and no number that somebody uses. Take numbers from `0955000100` on.
- `python tools/deploy.py reset test <public name>` empties the database and applies every migration again. The public name is there twice so that nobody empties the wrong one. The map, the certificate and the secrets stay.

### What must not be in a log

No coordinate, no text of a search or of a notification, no push token, no number and no address of a client is in a log of an environment. So the proxy writes no line for a request at all. It writes its start, its certificates, and whether a service behind it answers. `RUST_LOG` in `deploy/compose.yaml` does the same for the map service, which would name the tile of a request that fails. To find a fault, take the `traceId` of the answer and look for it in the log of the server.

### A shared host

Ours can stand on a host that has other work already, the **neighbour**. Then ours is a guest: it asks before it takes, and stops when something beside it changes.

**What the owner of the host does himself.** Nobody else can do these, and the tool asks for none of them:

- He says that ours may stand beside his work, and gives port 80 when the certificate shall come from an authority. He opens 8443 and 80 in the firewall of the provider.
- He reads and accepts the terms of the authority.
- He frees the disk when it is too small. Ours never removes a thing of the neighbour to make room.
- He judges a change of the neighbour that the guard found.

**The description** has some more words:

```json
{
  "host": "<account>@<address of the host>",
  "publicName": "<address of the host>",
  "mayStandBeside": true,
  "httpPort": 80,
  "acceptedTerms": true,
  "certificate": "authority",
  "contact": "<address of contact for the authority>"
}
```

Without the port 80 or without the terms, write `"certificate": "files"` and leave `httpPort` and `acceptedTerms` out. You need a certificate for the address then. With `"own"` the environment runs too, but no phone trusts it.

| What | How it is on a shared host |
| --- | --- |
| Address | `https://<address of the host>:8443`, everywhere: for the apps, the panel, the door of the team and the tiles. Port 443 is the neighbour's |
| Plain port | Port 80 answers the proof of the authority, and ends every other request without an answer. With `files` and `own` it is closed |
| What the look wants | 6 GB of memory that are available and 20 GB of disk that are free, beside what every host needs, and our ports |
| Limits | 3 cores and 3.5 GB of memory for the eight containers of ours together, the registry among them. A command of the server takes 0.5 GB more while it runs. The neighbour goes first when both want the processor, and one of ours ends first when the memory of the host is full |
| Disk | Ours takes at most 10 GB, and leaves 10 GB free. `bring`, `bring-map`, `use-map` and `release` refuse with the numbers before they write |

**The guard.** Before and after every step the host takes a picture of what is not ours: its containers with their state, its networks, its volumes and the ports that listen. A difference stops the work, and `record` shows it. A release that meets one goes back by itself.

1. `python tools/deploy.py picture test` says in numbers what differs. The names are in `build/deploy/pictures`, which git ignores.
2. Ask the owner whether the neighbour changed by itself, for example with a release of its own.
3. If so, `python tools/deploy.py picture test --accept`, and the work goes on. **This also holds for the pipeline:** its releases are refused until a person did this.

**The fence.** A commit says in `deploy/compose.yaml` what runs on the host. So the host reads that file before a release starts, and refuses what reaches beyond ours: more rights, a folder of the host, a port that the description does not name, a container without limits, a network or a volume of others, and everything that `deploy/host/fence.py` does not know. When you need a new key of Compose, add it there with a test in `deploy/tests/test_fence.py`, and run `setup` again before the release. The same holds for a change of `tools/map_style.py`, because it runs on the host outside a container. The key of the pipeline changes neither.

**The keys of the account.** `connect-pipeline` adds one line to the file of keys and leaves every other byte. While its connection stays open, the tool proves with a new one that your own access still works. If not, the old file comes back by itself. It wants a release by a person first.

**No scan.** `scan test` asks our two ports and no other one. What else listens is read from inside.

**A test app on a phone.** The jobs of the pipeline build both test apps with the address and the port of the environment. Take them from the run as `test-apks-<commit>`, or build them with `TAXI_TEST_NAME=<address>:8443 python tools/ci.py apk` into `build/test_apps`, and install them with `adb install <file>`. A new address of the host makes every installed test app useless.

`python tools/deploy.py take-off test <address>` removes all of ours. It compares the neighbour once more, and says so.

### The rehearsal

`python tools/deploy.py rehearse` does all of the above on your computer, in a box: first on a host of its own, then on a shared one. Together they take about half an hour, and `rehearse own` or `rehearse shared` does one of the two. It needs a build of the map from section 10, and a second one for the exchange. A new copy of the repository has none: `TAXI_MAPS_OUT` names the folder of another one. The box is a container with an engine and an SSH server of its own. It runs with the rights that an engine needs, its ports listen on this computer alone, and nothing inside reaches the outside.

| Part | What it proves |
| --- | --- |
| `setup`, `images`, `release` | A host from nothing, twice. A wrong image is refused. The first release |
| `maps`, `team` | A build of the map, the door, the commands, the reset |
| `trials` | The code of both apps, the sending of the location, a notification with its push, the search, and the panel in a browser |
| `limit`, `logs` | The limits, and that no log has one of the planted values |
| `drills` | A version with a migration, one that does not start, the ways back with their times, two releases at once, one that is killed, a new start of the engine, and the key of the pipeline |
| `exchange` | Another build of the map under requests, and the way back |
| `containers`, `secrets`, `scan`, `off` | The rights and the ports, no secret in an output, the scan from beside the box, and the removal |

On the shared host a played neighbour is there first: a small shop with a proxy on port 443, a database, and things that nobody uses. Two played authorities and a played push service stand beside the box. After every part the neighbour is compared with what it was, byte for byte, something asks it for a sale every second, and a watcher notes who starts a program inside its containers.

| Part of `rehearse shared` | What it proves |
| --- | --- |
| `look`, `setup`, `release` | A port that is taken and a small disk are refused, and nothing changes then. The first release |
| `authority` | A certificate for the address, first from the directory for trials and then from the real one. An order that fails goes back |
| `maps`, `outside`, `trials` | The map, the panel, the door and both apps through an address with a port |
| `push` | A made-up key reaches the host. The server signs in at a played service and hands a push over through the proxy, and no log has a part of it. Then the key goes |
| `limits`, `plain`, `keys` | A container that wants everything ends alone. The plain port says nothing. A broken change of the keys is put back |
| `guard`, `fence`, `pipeline` | Six changes of the neighbour stop the next step, and one takes a release back. 13 releases that reach beyond ours are refused |
| `scan`, `back`, `reset`, `off` | Our ports alone, the way back, an emptied database, and a host that is as before |

`python tools/deploy.py rehearse limit scan` runs these parts alone in a box that is there. `python tools/deploy.py box start` and `box stop` start and remove one by hand, and its name in every command is `box`. With `shared` behind each of these it is the other one, `box-shared`. The two boxes share no name and no port, so `rehearse own` and `rehearse shared` can run at the same time from two copies of the repository, on two commits. After a failure the box stays, so that you can look at it. The whole output is in `build/deploy/rehearsal.log`.

**A rehearsal is not the test environment.** It proves the tools, and says nothing about the network, the certificate, the disk and the neighbour of a real host.

### The gate G0

The gate has three conditions, all at the test environment and with a real phone that uses its mobile network. The record is `reports/gate-g0.md`, and the owner alone declares the gate.

1. Connect the phone with a cable, allow USB debugging, and switch its Wi-Fi off. The cable carries the questions of the tool alone.
2. `python tools/map_trial.py --environment test`: the driver test app, a sign-in with a code from the door of the team, and the map in Arabic. Look at the pictures in `build/map_trial`. The rider test app needs a person until the trial knows its main map (`Q-184`): sign in, and look at the home.
3. `python tools/device_trial.py --environment test`: the driver test app sends its location for ten minutes, hidden and with the screen off. `location-report` must show 95 percent or more.

`--keep` leaves the test apps on the phone. Without it the trials remove them. `--any-network` takes the network that is there, for example a Wi-Fi: it shows whether the apps work, and the result says that it proves nothing for the gate (D-332).

Stay beside the phone. A phone of Xiaomi asks before each installation, and after some seconds without an answer it refuses. It needs "USB debugging (Security settings)" as well. Close a video in a small window first: the picture would never stand still. Clear the notifications, because one picture shows them.

### Remove everything

- **From a host:** `python tools/deploy.py take-off test <public name>` removes the containers, the data, the images, the folder and the key of the pipeline. Nothing else on the host changes. Then remove the secrets `TAXI_TEST_…` and the variable `TAXI_TEST_RELEASES` in the settings of the repository.
- **From your computer:** delete `build/deploy`, and the images that `docker image ls` shows for `taxi/server`, `taxi/proxy` and `taxi/box`.
