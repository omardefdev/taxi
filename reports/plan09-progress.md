# PLAN-09 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 20:43, Damascus time |
| Branch | `plan-09-driver-location`, from `db19b55` |
| Input commit (AC-09-b) | `717a5f8` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 to P-5 | Done |
| P-6 to P-8 | Done, in one commit, because the recording, the queue, the sending and the states depend on each other |
| P-9 | Done, with the commit of P-6 to P-8 |
| P-10, P-11 | Done, in one commit, because the driver app uses the Android part through its home |
| P-12 | Done |
| P-13 | In work |

## P-0 Preflight (AC-09-a)

- `main` equals `origin/main` at `db19b55`, the merge of the request that brought the trial of PLAN-08. `4563bac` is its ancestor. `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-09`, here or on the host.
- The run of `db19b55` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51396183791>.
- Python 3.15.3, .NET SDK 10.0.405, `gh` signed in. `flutter --version` shows the pinned 3.50.3 with Dart 3.14.3.
- Docker 29.9.3 runs, and the pinned image `postgis/postgis:18-3.7` is there with its digest.
- `flutter devices`, before the emulator: Windows, Chrome and Edge. No phone. `flutter emulators`: `Medium_Phone`, which the owner made.
- The device is the emulator `Medium_Phone`, started without a window and with `-read-only`. Android had started in it after 43 s. `flutter devices` then shows `sdk gphone16k x86 64 (mobile) • emulator-5554 • android-x64 • Android 17 (API 37) (emulator)`.
- The stages of `python tools/ci.py all` passed. They share nothing, so they ran at the same time: `spec` 1 s, `server` 161 s, `apps` 106 s.

## P-1 Branch and input commit

- `717a5f8` holds the two input files, unmodified.
- The commit of the local branch `plan-08-device-trial` (`9c7510f`) is in `main` already, through request 10. `git cherry` shows nothing that `main` lacks, so there was nothing to bring along.

## P-2 First try on the device

A scratch app outside the repository, with `geolocator` 14.2.0 and `geolocator_android` 5.3.1. The pinned Flutter sets `targetSdk` 36 and `compileSdk` 36.

**The sending lives.** Hidden, with the screen off, 35 locations arrived in 180 seconds at one per 5 seconds. The service stayed in the foreground with the type location.

What the pages of Android say for `targetSdk` 36 beyond PLAN-09 section 2:

- A service of the type location has no limit of time. It needs the location switched on and a granted permission when it starts.
- The precise and the approximate permission are asked for together. A second question offers the change to the precise one. A change down to the approximate one ends the process.
- "Stop" in the list of active apps (Android 13 and later) ends the whole app, and the app hears nothing of it.

What the package and Android do:

| Question | What was seen |
| --- | --- |
| What the package adds to the manifest | The service `com.baseflow.geolocator.GeolocatorLocationService` with the type location, and no permission. PLAN-09 section 2 expected `FOREGROUND_SERVICE_LOCATION` from it, as its page says |
| How the processor stays awake | A partial wake lock of the service, when the setting `enableWakeLock` asks for it. It needs `WAKE_LOCK` |
| One stream while the pace changes | The pace of a stream is fixed. The app takes fewer locations from the same stream |
| One stream ends and another begins while hidden | Android refuses the service with `ForegroundServiceStartNotAllowedException`. Dart gets no error in the stream |
| A start in front after such a refusal | Locations arrive, but **the service is not in the foreground**, because the package believes that it is. Only a new process repairs it. So the app must never start the request while it is hidden |
| The location switched off and on while hidden, with Google Play services | An error in the stream, then silence, then the same stream goes on by itself |
| The same with the location manager of Android | An error in the stream, then silence for good. A new request in front works |
| A start in the first moment of the program | Lost without an error: the service is not bound yet. A second start works |
| The app removed from the recent apps | The program and the service end. Opening the app begins a new program |
| The back button on the only screen | Flutter ends the program, and the service with it |
| The permission taken away while hidden | Android ends the process |
| A forced deep sleep | 19 locations in 20 seconds. The network was not tried here |
| The time of a location | The time of the measurement in UTC, 10 to 30 ms before Dart had it |
| A mock location | `isMocked` was true for a test provider, and false for the places that the emulator is fed with |
| The notification | Title, text, name of the channel and icon come from Dart, and the icon by its name in the resources. They are fixed for the life of a stream. A tap brings the app to the front. Without its permission the notification is missing and the service runs |
| Google Play services or the location manager | The package takes Google Play services when they are there. `forceLocationManager` takes the location manager of Android |

## P-3, P-4 The server and the client

- `POST /api/v1/driver/locations`, the table `tracking.location_pings` with the key of driver and time, five settings, and `Taxi.Host location-report`. The tests of the module passed, 42 of 42.
- Seen to fail once: the leak search with the values of the parameters switched on in the log, and the order of two settings when it was removed.
- The description of the interface gave times no type. The generated client needs one, so every time now says `string` beside its format.
- The stages `server` and `apps` passed after the step.

## P-5 The member

- APP-1 was seen to fail in its three ways: the rider app names the member, the core names the package of the location, `taxi_ui` names the package of the queue.

## P-6 to P-9 The sending

- The tests of the member play the phone, the clock and the server. None waits for real.
- The statements of the queue stand in the file `queue.sql` of the member. APP-3 may not change, and it takes a statement in Dart for a text of a person.
- Two errors of the first version, found by the tests: a quick off and on let the last try of the "off" stop the new sending, and a switch-on right after a queue that could not be emptied was lost.
- The pause before the app asks again for a silent request is counted in paces (2, then up to 12). A fixed time was as long as the pace, and raced with the first location.
- The channel stays open while the app is hidden and the sending is on, and closes as before otherwise (AC-09-n).

## P-10 Android

- The stage `apk` passed in 107 s. The permissions of the driver app are the eight of PLAN-09 section 3.9. The package brought none.
- `tools/apk_check.py` now compares the types of the foreground services. On the built apps it was seen to fail with a list without `WAKE_LOCK`, with the service of the driver app without its type, and with a foreground service in the rider app.
- The APK holds no library of the package that the tests use for SQLite.

## P-11 The part of the home

- 83 tests of the driver app, each screen in both languages at 130 percent on 360 by 640. The new parts are the switch off, on, and the three blocks.
- The words stand above the first question. Android asks about the location first and about the notification after it, and not at all when the location was refused.
- One release was built once: it keeps the icon of the notification and has the same eight permissions.

## P-12 The search for leaks

- The driver app: a whole session with the sending, a loss of the network, the app hidden and a sign-out. No coordinate is in the log or in a store, and the queue is empty. Every other played screen of the app is searched for the coordinates too.
- The member: a whole session with the real file of the queue. The latitude is in the file while the points wait, and no byte of it after the sign-out.
- Seen to fail once: a coordinate planted in the log and in a store, inside the test itself; the member writes the latitude with `print` (2 tests of the app and 47 of the member fail); the queue is not emptied (1 and 10).
- The first version of the member's own search missed a `print`. It now collects those lines as well.
