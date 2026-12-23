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
| P-3 | In work |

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
