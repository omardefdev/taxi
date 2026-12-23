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
| P-13 | Done |
| P-14 | Done |
| P-15 | Done |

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

## P-13 The live trial without a phone (AC-09-r)

`python tools/live_trial.py` starts a server in `Development` with an empty database of its own, and runs the real code of the apps against it. It has two halves, `apps` from PLAN-07 and PLAN-08 and `sending` from this plan. Both passed, in 110 s.

```
the phone: signed in, and the sending is on, in a trip
the phone: 12 points are sent, 66 ms later
the phone: the server stopped, and 36 points wait in the queue
the phone: 48 points are sent, 326 ms later
the phone: points    48
the phone: expected  48, one in 5.0 s
the phone: share     100.0 percent
the phone: mock      0
the phone: delay     971.1 s at least, 1086.1 s for half, 1190.4 s for 95 percent, 1200.3 s at most
the phone: gaps      0, longer than 7.5 s
the phone: the sending ended 2905 ms after the sign-in on the second phone
the phone: its queue is empty, and nothing is recorded any more
the second phone: 6 points are sent, 47 ms later
the second phone: the server has the 54 points of both phones, each once
the second phone: signed out, and its queue is empty
the phone: 35 lines of the log and the log of the server, without a token and without a coordinate
```

The played source gives the points of four minutes at once, with times that lie 20 minutes back. So the delay says nothing here.

## P-13 The trial on the emulator (AC-09-s)

`python tools/device_trial.py`, on the emulator `Medium_Phone` with Android 17, fed with made-up places that move 10 metres in a second. The app is the debug build, and the server runs on this computer. The delay is the time from the measurement to the arrival.

| Part | What happened | Points of the expected ones | Share | Gaps | Delay for half, at most |
| --- | --- | --- | --- | --- | --- |
| `asks` | The words, both questions and the notification were seen in pictures. A tap on the notification opened the app | | | | |
| `trip` | 10 minutes in a trip, hidden, the screen off | 119 of 120 | 99.2 percent | 0 | 0.4 s, 1.0 s |
| `offline` | 3 minutes without a network. All were there 22 s after it came back | 35 of 36 | 97.2 percent | 0 | 116.7 s, 203.1 s |
| `path` | 5 minutes outside a trip, moving, hidden | 20 of 20 | 100.0 percent | 0 | 0.4 s, 0.4 s |
| `manager` | 5 minutes in a trip with the location manager of Android, hidden | 60 of 61 | 98.4 percent | 0 | 0.4 s, 1.6 s |

- After every part the tool compared the app with the server: 126, 171, 194 and 66 points recorded, sent and stored, and none waiting. No coordinate of the path was in the log of the app.
- In the parts 1 to 4 the app asked Google Play services, and in part 5 the location manager itself, as `dumpsys location` shows. The location manager of this emulator takes the places from Google Play services. The tool now checks who asks.

## P-13 The facts of the device (AC-09-t)

A script outside the repository drove the same emulator with the functions of the tool. Each count is what `location-report` said of the span.

| Fact | What was seen | For |
| --- | --- | --- |
| A forced deep sleep, with the network, 60 s | 13 points of 12 expected, after 0.4 s for half and 0.8 s at most. The network works too, because a foreground service runs. The sleep was forced, and a real night was not tried | PLAN-44 |
| The location switched off for 20 s and on again, hidden, with Google Play services | Nothing arrives while it is off, and the service stays. After it is on, 6 of 6 points, still hidden | None |
| The same with the location manager | Nothing arrives after it is on again, while the app is hidden. When the app comes to the front, it asks anew by itself, and 6 of 6 points arrive, then hidden again too | PLAN-27, PLAN-44 |
| The location switched off while the app is in front | The app says so, and begins by itself when the location is on | PLAN-27 |
| The app removed from the recent apps | The program, the service and the sending end, and nothing arrives for 30 s. When the app is opened, it begins by itself: 8 of 8 points | PLAN-27, `Q-88` |
| A restart of the phone | The app does not run. When it is opened, it begins by itself: 8 of 8 points | PLAN-27, `Q-87` |
| The precise location taken away in the settings | Android ends the program. When the app is opened, it names the reason, and it begins by itself when the precise location is back | PLAN-27 |
| Google Play services switched off, the plain app, hidden, 60 s | The app takes the location manager, and Android's own provider gives the places: 13 points of 12 expected | PLAN-44 |
| An Android older than 12 | Not tried: the only emulator has Android 17, and no system image may be installed | PLAN-44 |
| A real phone | Not tried: none was connected | PLAN-44 |

The emulator was stopped at 22:46. It ran read-only, so nothing of the trials stays in it.

## P-14 Documents

- The guide: the member, the command, the trial on a device, how a screen uses the sending, what iOS needs, APP-1, the failures.
- The conventions (sections 7 and 15), five words of the glossary, `cfg.tracking.queue_max_h` in F-07. The settings file came with P-3.
- 17 decisions, D-149 to D-165, and one sentence for D-148. Three questions, Q-87 to Q-89, and the facts of Q-82.
- The checker: 24 of 24.

## P-15 Pipeline and request

- The stages ran while the trial used the emulator, with a low priority, and `server` in a fresh clone outside the repository, because the trial's server runs from the build folder here.
- **The clone showed an old defect.** `tools/db.py check` starts several `dotnet ef` at one moment, and on a fresh checkout each copies the same files into the folder of the host. It has been so since PLAN-04, and CI was lucky with the timing. One module now goes ahead of the others. On a folder without these files the old version failed in 2 of 2 tries, and the new one in none of 3.

- **The first whole run failed in one test of PLAN-08**, `ChannelLeakTests`: a connection was not closed within 10 seconds after a sign-out. The test connects to a server of its own, while the first server of its class delivers the events of the same database, and an event reaches only the connections of the server that handles it (D-141). The first server fails once before its tables exist and then pauses for 5 seconds, so a quick computer never saw it. Without that pause the old test failed in 3 of 3 runs. Now the first server delivers nothing there, and the same provocation passes in 3 of 3.
- A first idea for the repair, to stop the dispatcher, was wrong: .NET then stops the whole server. It was tried and taken back.

- `python tools/ci.py all`, whole, in the fresh clone at `3578e47`: `spec` 1 s, `server` 191 s with 806 tests under each culture, `apps` 80 s. `python tools/ci.py apk` here: 43 s. Before this plan it was 137, 58 and 131 s for `server`, `apps` and `apk`. These runs shared the computer with the trial.
- The request is <https://github.com/omardefdev/taxi/pull/11>. Its first run is green: `spec` 7 s, `secrets` 7 s, `apps` 221 s, `server` 621 s: <https://github.com/omardefdev/taxi/actions/runs/51417739708>.
