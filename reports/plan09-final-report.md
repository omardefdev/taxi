# PLAN-09 — Final report

## 1. Summary

1. The driver app records its location and sends it to the server, also while it is hidden and the screen is off. A foreground service with a permanent notification keeps it alive.
2. Every point is written into a queue on the phone first and leaves it only after the yes of the server. The queue belongs to one session and is emptied with it.
3. The server has the path of the batches with a first receiver. It stores each point once and judges none. PLAN-17 completes it.
4. On an emulator with Android 17, all five parts of the trial passed: 97 to 100 percent of the points arrived, hidden and with the screen off, and the points of three minutes without a network came afterwards.
5. No real phone and no iOS has run it yet. When the driver removes the app from the recent apps, the sending ends until the app is opened again.

## 2. What exists

| What | Content |
| --- | --- |
| Path | `POST /api/v1/driver/locations`, the operation `SendLocations`: 1 to 500 points and at most 256 KiB. The answer is `newPoints` and `knownPoints` |
| Table | `tracking.location_pings`, with the key of driver and time |
| Settings | `cfg.tracking.interval_in_trip_s` 5, `interval_idle_min_s` 15, `interval_idle_max_s` 30, `batch_max_points` 100, `queue_max_h` 24. Only the driver app gets them |
| Command | `location-report <phone number> <from> <to> [<seconds>]`, or `last <minutes>`. Refused in `Production` |
| Member `packages/driver_location` | `LocationSending` with its states, `Recording`, `PointQueue`, `BatchSender`; `PhoneLocationSource` and `SqlitePointStore`, the two classes that name a package |
| `taxi_core` | `worksInBackground`, `isInFront`, one step before a sign-out, `GrowingPauses` for the channel and the batches, the five settings, events of the log without a coordinate |
| `taxi_ui`, driver app | The texts in both languages, `AppParts.services`, the part on the temporary home, a few lines in `MainActivity.kt` |
| Tools | `tools/device_trial.py`, a second half of `tools/live_trial.py`, and `tools/apk_check.py` compares the types of the services |
| Tests of the server | 806 under each culture, before 763 |
| Tests of the apps | `taxi_driver_location` 72 (new), `taxi_core` 137 (133), `taxi_ui` 59 (59), rider 63 (63), driver 84 (53), `taxi_maps` 1 (1). Tools 30 (27) |
| Decisions, questions | 17 (D-149 to D-165), 3 (Q-87 to Q-89) |

## 3. Acceptance criteria of PLAN-09

| ID | Result | Evidence |
| --- | --- | --- |
| AC-09-a | Pass | Progress log, P-0 |
| AC-09-b | Pass | `717a5f8`. The commit of `plan-08-device-trial` was in `main` already. `git diff 717a5f8 -- docs/plans docs/reference docs/client docs/licensing` is empty |
| AC-09-c | Pass | `LocationTests`: the first part |
| AC-09-d | Pass | `LocationTests`: who may call, and what is refused |
| AC-09-e | Pass | `SettingDeclarationTests`, `SettingTests`, and the comparison of the defaults in `taxi_core` |
| AC-09-f | Pass | Stages `server` and `apps`, `tools/tests/test_client.py` |
| AC-09-g | Pass | `LocationReportTests` |
| AC-09-h | Pass | `tools/app_rules.py`. Seen to fail in the three ways. No other rule changed |
| AC-09-i | Pass | `recording_test.dart` |
| AC-09-j | Pass | `sqlite_point_store_test.dart` with the real SQL, here and in the job `apps` on Linux |
| AC-09-k | Pass | `sending_test.dart` |
| AC-09-l | Pass | `session_test.dart` |
| AC-09-m | Pass | `states_test.dart` |
| AC-09-n | Pass | `taxi_core`, the tests of the channel in the background |
| AC-09-o | Pass | `location_part_test.dart` and `screens_test.dart` of the driver app, the pictures |
| AC-09-p | Pass | Stage `apk`. Seen to fail with a list that lacks `WAKE_LOCK`, a service without its type, and a service in the rider app |
| AC-09-q | Pass | Section 9 |
| AC-09-r | Pass | Section 8 |
| AC-09-s | Pass, on an emulator | Section 8. No real phone was connected |
| AC-09-t | Pass, on an emulator | Section 8 |
| AC-09-u | Pass | `phone_location_source_test.dart` plays iOS. The [guide](../docs/dev/README.md) has the list. Nothing was built or tried on iOS |
| AC-09-v | Pass | Section 5 |
| AC-09-w | Pass | Checker 24 of 24, job `spec` |
| AC-09-x | Pass | Section 4. The job `secrets` reads the history |
| AC-09-y | The merge and the run on `main` come after this commit | Pages of the [request](https://github.com/omardefdev/taxi/pull/11) and of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. Request and CI

Request: <https://github.com/omardefdev/taxi/pull/11>

| Job | [First run of the request](https://github.com/omardefdev/taxi/actions/runs/51417739708) | [Last run on `main` before](https://github.com/omardefdev/taxi/actions/runs/51396183791) | On this computer |
| --- | --- | --- | --- |
| `spec` | Green, 7 s | 4 s | 1 s |
| `server` | Green, 621 s | 435 s | 191 s, before 137 s |
| `apps` | Green, 221 s | 141 s | 80 s, before 58 s |
| `secrets` | Green, 7 s | 6 s | |
| `apk` | Skipped, it runs on `main` or by hand | 422 s | 43 s, before 131 s |

`server` stays below the 12 minutes at which a later plan has to divide it, by less than two minutes. The times on this computer compare badly with those before: `ci.py all` ran whole in a fresh clone, beside the trial and with a low priority, and `apk` with a warm Gradle. After the first run came the check of the tool, the repair of one test and this report. Their run and the one of the merge are on the page of the [CI runs](https://github.com/omardefdev/taxi/actions).

## 5. Packages and permissions

Read on pub.dev on 2026-12-23. None speaks to a server.

| Package | Version | Licence | Publisher | Platforms | Android manifest |
| --- | --- | --- | --- | --- | --- |
| `geolocator` | 14.2.0, of 2026-12-07 | MIT | baseflow.com | Android, iOS, Windows, Linux, macOS, web | Through the next one |
| `geolocator_android` | 5.3.1, of 2026-12-16 | MIT | baseflow.com | Android | The service `GeolocatorLocationService` with the type location, and no permission. It uses `play-services-location` 21.2.0 |
| `geolocator_apple` | 2.5.0, of 2026-12-07 | MIT | baseflow.com | iOS, macOS | Nothing |
| `sqflite` | 2.4.8, of 2026-12-18 | BSD-2 | tekartik.com | Android, iOS, macOS | Nothing |
| `sqflite_common_ffi`, for tests only | 2.4.8, of 2026-12-11 | BSD-2 | tekartik.com | Windows, Linux, macOS | Not in the app |

`geolocator_platform_interface` 4.5.0 (MIT) comes with the first one, and `sqlite3` 3.9.4 (MIT) with the last one, for tests only.

| App | Permissions before | Permissions now |
| --- | --- | --- |
| Rider | `INTERNET` and the one that a library declares for the app alone | The same |
| Driver | The same two | And `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION`, `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_LOCATION`, `WAKE_LOCK`, `POST_NOTIFICATIONS` |

## 6. Choices of PLAN-09 section 7

1. `geolocator` 14.2.0 with its own service and wake lock. Nothing was replaced, but the app makes a silent request anew when it is in front (D-153, D-158).
2. `sqflite`, `location_queue.db` in the private folder, one table for the points and one for the wish and the mode (D-154).
3. `sentAt`, `points` with `measuredAt`, `place` and four facts, `newPoints`, `knownPoints`, `SendLocations` (D-149).
4. `location_pings` with the key of driver and time, 256 KiB (D-150).
5. From 1.0 metre in a second on, or without a speed more than 50 metres away from the last point (D-156).
6. The pauses of the channel, 1 to 30 seconds and shortened by up to a half. A sign-out waits for 5 seconds (D-157, D-155).
7. `LocationSource`, `PointStore`, and `LocationSending` with five calls and a status (D-159).
8. A provider of the driver app makes it at the start. The core has one step before a sign-out (D-159).
9. `TaxiCore.worksInBackground` (D-160).
10. A few lines in `MainActivity.kt` and no package (D-162).
11. One part with the words above the switch. The back button shows the app that was there before (D-163).
12. A number, two times or `last <minutes>`, an interval. Seven lines without a coordinate (D-164).
13. A Python program that drives `adb` in five parts and compares the app with the server (D-165).
14. The list `MEMBERS` of `tools/app_rules.py` (D-152).

Beside them: the order of two settings (D-151) and the permissions (D-161).

## 7. Where section 3 was left, and conflicts

Section 3 was not left. In these points it needed a reading, or something else changed with it:

- The package declares no permission. PLAN-09 section 2 expected `FOREGROUND_SERVICE_LOCATION` from it, as its page says. The app declares it, so the list of section 3.9 holds.
- A blocked sending begins by itself while the app is hidden only with Google Play services. With the location manager of Android the request is dead after the location was switched off, and the app makes a new one when it is in front. Section 3.10 allows both.
- Each time in `api/openapi.v1.json` now has the type `string` beside its format, because the generated client needs it. It touches the description of older paths, and no answer.
- The statements of the queue are in the file `queue.sql`. APP-3 may not change, and it takes a statement in Dart for a text of a person.
- `tools/db.py check` could fail on a fresh checkout, since PLAN-04: several `dotnet ef` copied the same files at one moment. A fresh clone showed it here, before CI did. Now one module goes ahead. The old version failed in 2 of 2 tries on an empty folder, the new one in none of 3.
- `ChannelLeakTests` of PLAN-08 could fail on a slow computer: two servers of the test shared the events of one database (D-141). It failed once here. Only the test is repaired, and the failure was provoked before and after.

Conflicts between the inputs: ROADMAP gives this plan the phone only, and PLAN-09 also builds the first receiver. The conventions let no request other than a `GET` be repeated, and PLAN-09 repeats the batch. PLAN-09 was followed in both, and the conventions say it now.

## 8. The trials

**First try (P-2)**, a scratch app with the package, before anything was built on it: 35 of 36 locations in three minutes, hidden and with the screen off, so the plan could go on. It showed four things that the app now handles: a start of the service while the app is hidden is refused without a word and spoils the next one, a request in the first moment of the program is lost, a request to the location manager is dead after the location was switched off, and the back button on the only screen ends the program.

**Live trial, 110 s with both halves.** The code of the member with a played source against a real server: 12 points arrive. The server stops, 36 points wait, the server starts, and all 48 are there, each once. The driver signs in on a second phone, and the first sending ends after 2.9 s with an empty queue. `location-report` says 48 of 48. No token and no coordinate is in a log.

**Device: an emulator with Android 17**, the one that the owner made, without a window and read-only. `tools/device_trial.py` with the debug build and a server on this computer. The made-up places move 10 metres in a second.

| Part | Result | Arrived of expected | Share | Longest gap | Delay for half, at most |
| --- | --- | --- | --- | --- | --- |
| 1 `asks` | Pass | The words, both questions, the service and the notification, seen in pictures | | | |
| 2 `trip`, 10 minutes | Pass | 119 of 120 | 99.2 % | None above 7.5 s | 0.4 s, 1.0 s |
| 3 `offline`, 3 minutes | Pass | 35 of 36, all there 22 s after the network | 97.2 % | None above 7.5 s | 116.7 s, 203.1 s |
| 4 `path`, 5 minutes | Pass | 20 of 20 | 100.0 % | None above 22.5 s | 0.4 s, 0.4 s |
| 5 `manager`, 5 minutes | Pass | 60 of 61 | 98.4 % | None above 7.5 s | 0.4 s, 1.6 s |

After every part the numbers of the app and of the server were equal: every recorded point arrived, each once. No part has a gap, so the one missing point of parts 2, 3 and 5 is the edge of the span, which does not begin on a point. In part 5 the app asks the location manager, which takes the places from Google Play services on this emulator. So the next table also tries the app without them.

| Fact (AC-09-t) | What was seen | For |
| --- | --- | --- |
| A forced deep sleep, with the network, 60 s | 13 points of 12 expected, after 0.4 s for half and 0.8 s at most. The network works too, because a foreground service runs. The sleep was forced, and a real night was not tried | PLAN-44 |
| The location switched off for 20 s and on again, hidden, with Google Play services | Nothing arrives while it is off, and the service stays. After it is on, 6 of 6 points, still hidden | None |
| The same with the location manager | Nothing arrives after it is on again, while the app is hidden. When the app comes to the front, it asks anew by itself, and 6 of 6 points arrive, then hidden again too | PLAN-27, PLAN-44 |
| The location switched off while the app is in front | The app says so, and begins by itself when the location is on | PLAN-27 |
| The app removed from the recent apps | The program, the service and the sending end, and nothing arrives for 30 s. When the app is opened, it begins by itself: 8 of 8 points | PLAN-27, `Q-88` |
| A restart of the phone | The app does not run. When it is opened, it begins by itself: 8 of 8 points | PLAN-27, `Q-87` |
| The precise location taken away in the settings | Android ends the program. When the app is opened, it names the reason, and it begins by itself when the precise location is back | PLAN-27 |
| Google Play services switched off, the plain app, hidden, 60 s | The app takes the location manager, and Android's own provider gives the places: 13 points of 12 expected | PLAN-44 |
| Android older than 12 | Not tried. The only emulator has Android 17, and installing another system image is not allowed without the owner | PLAN-44 |
| A real phone | Not tried. None was connected | PLAN-44 |

## 9. The searches for leaks

| Search | Covers | Found |
| --- | --- | --- |
| `LocationLeakTests`, server | Good batches and every refused one, at the finest level of the log | No coordinate and no body |
| `leak_test.dart`, driver app | Every played screen, and a session with the sending, a loss of the network, the app hidden and a sign-out. The log and every store | Nothing. The queue is empty |
| `queue_file_test.dart`, member | The same with the real file of the queue | The points are in the file while they wait, and no byte of them after the sign-out |
| The two trials | The live one: the log of the member and of the server. The one on the device: the log of the app | Nothing |

The first three were seen to fail: with the values of the parameters in the log of the server, with a coordinate in the log of the phone and in a store, and with a queue that is not emptied.

## 10. For the later plans

| Plan | What it must know |
| --- | --- |
| PLAN-13 | `--dart-define=TAXI_SERVER_URL=https://…` builds the app for the test environment, and a release build refuses an address without TLS. The proxy passes a body of 256 KiB on `/api/v1/driver/locations` and the header `Retry-After`, and writes no body to its log. `location-report` works there, because only `Production` refuses it. `tools/device_trial.py` starts its own server and needs the cable, so for a road install the app by hand, sign in, drive, and run the report on the server |
| PLAN-17 | The receiver has no check of accuracy, speed, age or mark, no last location, no presence, no write in groups. A point carries `measuredAt`, `sentAt` and `receivedAt`: the first two are of the phone, the last one of the server (`Q-89`). A batch can hold old points after a loss of the network, so the newest `measuredAt` decides, and not the last arrival. A vehicle that stands sends every 30 s, half of the 60 s of `cfg.tracking.presence_ttl_s`. A pause between two tries of the sending can be 30 s too, so a short loss of the network can already end the presence. The table may be built anew |
| PLAN-27 | `switchSendingOn(ref)` and `switchOff()`, in front only. The words come before the question. The facts of section 8 for S-D-03. `Q-87`, `Q-88` |
| PLAN-28 | The channel stays open while the sending is on, hidden too. The program of the app is alive then, so an offer can be shown from Dart |
| PLAN-29 | `setMode(SendingMode.inTrip)`, also while the app is hidden |
| PLAN-41 | Nothing limits the batches of a driver. A phone sends about 12 in a minute in a trip, and after a loss one batch after the other without a pause. It waits for `Retry-After` after 429 |
| PLAN-44 | Not measured: the battery, the phones of other makers with their battery saving, a real road, tunnels, a whole day |
| PLAN-45 | `apps/permissions.json` has each permission with its reason. Three of the driver app are asked for: the location, precise and approximate in one question, and the notifications. `Q-20`, `Q-82` |

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-10 | Yes | None in the register |
| PLAN-11 | After PLAN-10 | Q-01 |
| PLAN-12 | After PLAN-10 | None in the register |
| PLAN-13 | After PLAN-10 to PLAN-12 | Q-73, Q-74, Q-83, Q-86 |

## 11. Timing

- Start 2026-12-23 20:43, request opened 22:21, its first checks green 22:32, trials finished 22:46, Damascus time.
- Waiting for the owner: none.
- CI minutes until this commit: 14.3 in one run, or 17 when every job is rounded up to a minute. The run of this commit and the one on `main` with `apk` come after it.
