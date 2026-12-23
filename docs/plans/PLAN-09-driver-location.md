# PLAN-09 — Driver location in the background

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-07, and PLAN-08 for the channel of the driver app. It starts from `main` after the merge of PLAN-08 (`4563bac`) |
| Unblocks | PLAN-13 (gate G0: a location that arrives from the background), PLAN-17 (receiving locations and presence), PLAN-27 (online and offline), PLAN-28 and PLAN-29 (the offer in the background, the trip) |
| Form | Build-phase (light): code with unit, integration and widget tests. The proof is the pipeline on the owner's computer, a green CI run, and a trial on an Android device |
| Written | 2026-12-23 |
| Execution prompt | `docs/plans/execution/PLAN-09-AGENT-PROMPT.md` |

## 1. Goal

The phone of a driver records where the vehicle is and brings every point to the server, also while the app is in the background, while the screen is off, and after the network was away for minutes.

This plan builds the part of the driver app that records, keeps and sends the points, the foreground service of Android that keeps it alive, and a first receiver on the server. It builds no presence, no check of a point, no map, and no switch between online and offline. Those come with PLAN-17 and PLAN-27.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/features/F-06-driver-availability.md`, `F-07-live-tracking.md` | F-06 §2, §4, BR-7, BR-11 and AC-9. F-07 §3, §4, BR-1 to BR-3, AC-1 and AC-2 |
| `docs/spec/capabilities/C-10-retention-privacy.md`, `C-11-security-controls.md` | C-10 BR-2. C-11 BR-8 and BR-11: the mock location, the permissions of the apps |
| `docs/spec/02-conventions.md` | §4: the formats. §7: a batch needs no key. §11: the versions. §13: no coordinate in a log. §15: the two apps |
| `docs/spec/06-settings.md`, `08-screens.md`, `09-non-functional.md`, `10-compliance.md` | The settings `cfg.tracking.*`. S-D-03 and S-D-04. N-04, N-09, N-11 and N-36. R-05 and R-08 |
| `docs/spec/11-open-questions.md` | `Q-45`, which is due before this plan. `Q-14`, `Q-18`, `Q-20`, `Q-59` and `Q-82` |
| `docs/DECISIONS.md` | D-012 and D-053. D-074, D-082 and D-085: the session of a driver. D-117, D-127 and D-128: the stores, the check of the built apps, the backup. D-126, D-145 and D-148: the repeats of a request, the pauses, the channel of a hidden app |
| `docs/reference/BUILD-PLAN.md`, `docs/plans/ROADMAP.md` | «الإسناد والتتبع اللحظي»: the way of a location. «تطبيقا Flutter»: the packages, and «عمل تطبيق السائق في الخلفية». The rows of PLAN-09, PLAN-13, PLAN-17 and PLAN-27 |
| `docs/dev/README.md`, and section "For the later plans" of the final reports of PLAN-07 and PLAN-08 | The repository as PLAN-08 left it, and what the two plans say to this one |

**Facts**

- `main` equals `origin/main` at `4563bac`, the merge of PLAN-08. The channel was seen on an emulator after that merge. The report of that trial is one commit on the local branch `plan-08-device-trial`, which is not in `main` yet.
- ROADMAP gives this plan the phone only. Gate G0 asks for a location that arrives from the background in the test environment, and the real receiver comes after the gate, with PLAN-17. So this plan also builds the path and a first receiver, which PLAN-17 completes.
- The module `Tracking` is empty. No path of the server takes a point, and no setting `cfg.tracking.*` is in the code.
- Both apps are for Android only (D-053), and nobody has a computer that builds for iOS. The driver app holds the permission of the network and one that a library declares for the app alone, and nothing that a person is asked for.
- D-012 names `geolocator` with a foreground service. On 2026-12-23 its page shows version 14.2.0 of a verified publisher under the licence MIT, and says that its Android part declares the permission `FOREGROUND_SERVICE_LOCATION` by itself. So every app that builds the package gets that permission.
- Android, as its documentation says on 2026-12-23: an app that runs a foreground service keeps its access to the location when it goes to the background or the screen goes off. From Android 12 on, an app in the background cannot start a foreground service. From Android 14 on, it cannot create one of the type location there with the permission that this plan asks for. So the service starts while the app is in front, and never ends and begins again in the background.
- `Q-45` is open. The plan builds on its default, Android phones, and does not depend on the models: PLAN-44 tries those.
- `Q-20` asks the authority whether the apps may ask for the notification permission, and is open. §3.9 builds on its default for the driver app.
- The server knows the account of a caller from the session. No app knows the identifier of its account, and no app stores a phone number (PLAN-07 §3.12).
- The owner made an emulator with Android 17. Nobody has run the apps on a real phone yet.
- The job `server` took 620 seconds on the request of PLAN-08, and its limit is 20 minutes.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 What the sending is, and what it is not

- This plan calls the whole of it the sending: while it is on, the driver app records points and brings them to the server in the order of their times, until the server has each one once.
- A point is what the phone measured. The app never invents one, never repeats one as new, and never judges one. Accuracy, speed and the mark of a mock location travel as facts, and the server decides (F-07 BR-2, C-11 BR-8).
- Points travel through REST only, and never on the realtime channel (F-07 BR-1).
- The sending is on or off on the phone. This plan switches it with a temporary switch. PLAN-27 lets the state of the driver decide: online and offline.
- It has two modes, outside a trip and in a trip. This plan sets them by hand. PLAN-29 sets the mode with the trip.

### 3.2 One member, one program

- A new member of the workspace holds the sending: the folder `packages/driver_location`, the package `taxi_driver_location`. Only the driver app names it. It names `taxi_core`, the package of the location (D-012) and the package of the queue, and no other package of others.
- The rider app does not build it. Its permissions, its manifest and its packages stay as they are.
- Everything runs in the one Dart program of the app. The foreground service keeps that program alive. The reports of PLAN-07 and PLAN-08 expected a second program with a core of its own. This plan needs none, and §8 says what that gives up.
- The same code runs on iOS in its background mode (§3.14).
- The rules of the recording, of the queue and of the sending know the phone only through small interfaces: a source of locations, a store of points, a clock. They are tested without a phone, and they do not know in which program they run. One thin class names the package of the location, and one the package of the queue.

### 3.3 Rule

| ID | Rule | Change |
| --- | --- | --- |
| APP-1 | As before, and: only `taxi_driver_location` names the package of the location and the package of the queue, and only the driver app names `taxi_driver_location` | changed |

APP-2 to APP-5 and ARCH-1 to ARCH-13 do not change.

### 3.4 The path and the first receiver

`POST /api/v1/driver/locations`, in the module `Tracking`.

- Only a driver with an open session may call it. The server takes the driver from the session, and never from the body.
- The body is a batch: the time at which the phone sends it, and 1 to 500 points. The app puts them in the order of their times, and the server does not depend on that order. A point has the time of its measurement, the place as `lat` and `lng`, the accuracy in metres, the speed and the direction when the phone knows them, and whether the phone calls it a mock location.
- The server stores every point once. A point of the same driver with the same time is known already, and is not stored again (conventions §7). The answer says how many points were new and how many were known. So a batch can be sent again without harm.
- Beside what the phone says, the server stores the time at which the batch arrived.
- The server checks the form and nothing else. Every well-formed point is stored, whatever its accuracy, its speed, its age and its mark. The checks of F-07 BR-2, the last location, the presence, the write in groups and the partitions come with PLAN-17 and PLAN-21. They may build the table anew: until gate G1 it holds only the points of trials.
- The limit of 500 is the upper limit of `cfg.tracking.batch_max_points` (§3.5), whatever the value of the setting is at that moment. So a changed setting never makes the server refuse what an app sent in good faith.
- More points, a wrong form, or a body that is too large is refused with a code that the base has already, and nothing of the batch is stored. There is no new error code.
- Nothing of a point is written to a log: no coordinate and no body (conventions §13).

### 3.5 Settings

| Key | Default | Allowed values | Who receives it |
| --- | --- | --- | --- |
| `cfg.tracking.interval_in_trip_s` | 5 | 2 to 15 | The driver app |
| `cfg.tracking.interval_idle_min_s` | 15 | 5 to 60 | The driver app |
| `cfg.tracking.interval_idle_max_s` | 30 | 10 to 120, and not below `cfg.tracking.interval_idle_min_s` | The driver app |
| `cfg.tracking.batch_max_points` | 100 | 10 to 500 | The driver app |
| `cfg.tracking.queue_max_h` | 24 | 1 to 72 | The driver app |

- `cfg.tracking.queue_max_h` is new: the hours for which the phone keeps a point that it could not send.
- The rider app receives none of them.
- A value that changes while the sending is on holds from the next start of the sending.

### 3.6 Recording

- One request to the phone lasts as long as the sending is on, with the best location that the phone has, at the pace that a trip needs. A change of the mode does not end it, because Android would not let the service begin again in the background (§2).
- In a trip the app records one point every `cfg.tracking.interval_in_trip_s`.
- Outside a trip it records one point every `cfg.tracking.interval_idle_min_s` while the vehicle moves, and one every `cfg.tracking.interval_idle_max_s` while it stands (F-06 BR-7). Whether it moves is read from what the phone reports, without another sensor and without another permission.
- No measurement, no point. A point carries the time of its own measurement, and no two points of the queue have the same time.
- The app records only values that a point can have. What the phone reports without a sense, like a speed below zero, is recorded as unknown.
- Where Google Play services are missing, the location comes from the location manager of Android. The app needs those services for nothing else.

### 3.7 The queue on the phone

- Every recorded point is written to a SQLite file in the private folder of the app before anything is sent (BUILD-PLAN). The file outlives the end of the app and a restart of the phone.
- A point leaves the queue when the server has answered that it took the batch, and not before.
- A point older than `cfg.tracking.queue_max_h` is deleted and counted.
- **The queue belongs to one session.** It is emptied when the session ends in any way, and a new sign-in begins with an empty queue. So a point of one driver is never sent in the session of another one, on a phone that two drivers share. The app needs no identifier of an account for this, and stores no phone number.
- A sign-out by the person: the sending stops, the app tries once to send what waits, for a few seconds, and deletes the rest.

### 3.8 Sending a batch

- A point is sent as soon as it waits and no other batch is on its way. A batch has the oldest points first, and at most `cfg.tracking.batch_max_points`.
- What the app does with an answer:

| Answer | The app |
| --- | --- |
| The server took the batch | Deletes these points, and sends the next ones at once |
| No answer, or a failure of the server | Keeps them and tries again, with pauses that grow up to 30 seconds and differ a little from phone to phone. A new point does not shorten a pause |
| Limited, with 429 | Waits for the time of `Retry-After` |
| `identity.session_expired` | The base renews the token once and repeats, as for every request |
| The session has ended, or the account is blocked | §3.7: the sending stops, and the queue is emptied |
| `common.app_update_required` | The sending stops. The points wait, inside the rules of §3.7 |
| Any other refusal | Keeps them and tries again as after a failure of the server, counts the refusal and writes an event to its log. The app never deletes a point because the server refused it: the points leave by their age (§3.7) |

- The batch is the one request other than a `GET` that the app sends again by itself. It may, because the server knows a point that it has (§3.4).
- The app asks nobody whether the phone is online. No answer is what a failed request says (PLAN-07 §3.5).

### 3.9 Android: the service, the permissions, and what a person is asked

- While the sending is on, a foreground service of the type location runs, with a permanent notification that says in the language of the app that the location is sent. A tap on it opens the app. The processor stays awake while the service runs.
- The service starts only while the app is in front: with the switch, or at the start of the app.
- The driver app holds these permissions, and no other. Each one stands in `apps/permissions.json` with its reason.

| Permission | Why | Is a person asked |
| --- | --- | --- |
| `INTERNET`, and the one that a library declares for the app alone | As before | No |
| `ACCESS_FINE_LOCATION`, `ACCESS_COARSE_LOCATION` | The location of the vehicle. Android asks for both together | Yes, for the time in which the app is used |
| `FOREGROUND_SERVICE`, `FOREGROUND_SERVICE_LOCATION` | The service that keeps the sending alive in the background | No |
| `WAKE_LOCK` | The processor stays awake while the sending is on | No |
| `POST_NOTIFICATIONS` | The permanent notification, from Android 13 on. Built on the default of `Q-20` | Yes |

- Before the question of Android about the location, the app says in its own words what happens: the location is sent to the company while the sending is on, also when the app is in the background and when the screen is off.
- The app needs the precise location. With the approximate one alone the sending does not start, and the app says why.
- A refused notification does not stop the sending. Android then shows the service in its own list of running apps.
- The app does not ask for the location all the time, for an exemption from the battery saving, or for a start with the phone. PLAN-27 decides about them with the results of this plan (S-D-03, F-06 BR-11).
- If the answer to `Q-20` is no, the question about the notification goes, and nothing else changes.

### 3.10 States, and what ends the sending

| State | Meaning |
| --- | --- |
| Off | Nobody wants the sending |
| On | The service runs, and points are recorded |
| Blocked | Somebody wants the sending, and it cannot run. The reason is one of three: the permission is missing, only the approximate location is allowed, or the location is switched off on the phone |

- A blocked sending begins by itself when its reason is gone, if Android allows that at the moment, and otherwise as soon as the app is in front again.
- The wish is whether the sending should be on. It is kept on the phone and outlives the end of the app: when the app starts and the wish is there, the sending begins again. After a restart of the phone, and after Android ended the app, it does not begin by itself: it begins when the driver opens the app.
- The end of the session, in any way, ends the sending and the wish. While an update is required the sending stops, and the wish stays.
- While the sending is on, the back button on the home does not end the app.

### 3.11 The channel in the background

- While the sending is on, the realtime channel of the driver app stays open when the app is hidden, and reconnects there as in front. PLAN-28 builds the offer in the background on it.
- With the sending off, and in the rider app, the channel closes when the app is hidden, as PLAN-08 built it (D-148).

### 3.12 What a person sees

- The temporary home of the driver app gets a part for the location: the words of §3.9 before the first question, a switch for the sending, the state with the reason of a block and a button to the settings of the phone, the mode, and three numbers: recorded, sent and waiting. It shows no coordinate.
- PLAN-27 replaces the part with the screens S-D-03 and S-D-04. The rider app shows nothing new.
- The texts use these words, and the glossary receives them:

| English | Arabic |
| --- | --- |
| Location sending | إرسال الموقع |
| Your location is being sent to the company | يُرسَل موقعك إلى الشركة |
| Location permission | إذن الموقع |
| Precise location | الموقع الدقيق |
| The location is switched off on the phone | الموقع مطفأ في الهاتف |

### 3.13 What is stored, and what is written to a log

| Value | On the phone | Log of the phone | On the server | Log of the server |
| --- | --- | --- | --- | --- |
| A point | In the queue until the server took it, at most `cfg.tracking.queue_max_h`, and never longer than its session | Never | In the table of the module `Tracking` | Never |
| The numbers of recorded, sent, waiting and dropped points | With the queue, or in memory | Allowed | Nowhere | The number of points of a batch is allowed |
| The wish and the mode | With the queue | Allowed | Nowhere | Nowhere |

The file of the queue is closed to the backup and to the copy to a new phone, like everything of the apps (D-128).

### 3.14 iOS

- The code of the member sets the background mode of iOS: updates in the background, no pause by the system, the mark of the system that the location is in use, and the activity of a vehicle.
- The guide lists what a project for iOS needs: the background mode `location`, and the texts of the two questions of iOS.
- Nothing is built or tried on iOS in this plan, and the report says so (D-053, `Q-14`).

### 3.15 Command

`Taxi.Host location-report` prints what arrived of one driver in a span of time: the number of points, the number that an interval lets expect, the share, the gaps, the delay between a measurement and its arrival, and the number of points with the mark of a mock location. It prints no coordinate. Developers, the trials and gate G0 use it. It is refused in `Production`, like `add-driver`.

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| Module `Tracking`, `Taxi.Shared`, `Taxi.Host` | The path of §3.4 with its first receiver and its table, the settings of §3.5, the command of §3.15 |
| `api/openapi.v1.json`, `db/tracking.sql` | Written by the tools, and committed |
| `packages/driver_location` | §3.6 to §3.8, §3.10 and §3.14: the source, the recording, the queue, the sending, the states |
| `packages/core` | The generated client with the new operation, the five settings, the channel in the background (§3.11), the new events of the log |
| `packages/ui`, `apps/driver` | The texts in both languages, the part on the temporary home, the Android files of §3.9 |
| `apps/permissions.json`, `tools/` | The permissions of §3.9. APP-1 as §3.3 changes it. The new member in the pipeline. The check of the built apps with the service of §3.9 |
| A tool for the trial on a device | It feeds a path to an emulator or follows a phone on a cable, hides the app, switches the screen and the network, and prints the report of §3.15. No stage runs it |
| Tests | §5 |
| `docs/dev/README.md` | The new member. How a later screen starts the sending, stops it and sets its mode. The trial on an emulator and on a phone. What a project for iOS needs. The command |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `06-settings.md`, `features/F-07-live-tracking.md` | The words of §3.12. In the conventions, the batch as §3.4 and §3.8 build it. The limits of §3.5, and the new setting in the settings file and in §9 of F-07 |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-09)`. New questions with the owner `Team` or `Authority`. `Q-20` and `Q-45` stay as their owners left them |
| `reports/plan09-progress.md`, `reports/plan09-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-09-a | Before the work: `main` equals `origin/main`, the merge of PLAN-08 is its ancestor, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, `tools/ci.py all` passes, and an Android device is ready: a phone on a cable or the emulator of the owner | progress log |
| AC-09-b | The two input files are the first commit of the branch, unmodified. If the local branch `plan-08-device-trial` held a commit that `main` lacks, it is the second commit, unchanged | commit hashes; empty diff |
| AC-09-c | The path of §3.4: a batch of an active driver is stored, each point once, with every fact of §3.4 and the time of its arrival. The same batch again stores nothing, and the answer counts its points as known. Two drivers with points of the same time both keep theirs | tests of the server |
| AC-09-d | Who may call, and what is refused: a rider gets `common.not_found`. No token, an ended token, a blocked account and a request without the headers of the app get the codes of the base. An empty batch, 501 points, a place outside the earth, a time without its zone and a body above the limit are refused, and nothing of them is stored. 500 points pass while the setting says 10 | tests of the server |
| AC-09-e | The five settings of §3.5 are declared with their defaults and limits. Only the driver app receives them. A change that puts the largest idle interval below the smallest one is refused. The values inside the app equal the settings file | tests of the server and of `taxi_core` |
| AC-09-f | `api/openapi.v1.json` has the operation, the Dart client has its method, and both checks pass. `tools/client.py` knows the form of a place, with a test | stages `server` and `apps` |
| AC-09-g | `location-report` gives the numbers of §3.15 for points that a test stored, with a gap and a late batch among them. It prints no coordinate, and is refused in `Production` | tests of the server |
| AC-09-h | The member of §3.2 exists and is in the pipeline. APP-1 passes as §3.3 changes it, and was seen to fail three times: the rider app names the member, another member names the package of the location, and `taxi_ui` names the package of the queue. APP-2 to APP-5 and ARCH-1 to ARCH-13 pass unchanged | stage `apps`; the violations tried |
| AC-09-i | Recording (§3.6), with a source that the test plays and a clock that the test moves: in a trip 12 points in a minute, give or take one (F-07/AC-1). Outside a trip one point every 15 seconds while the vehicle moves, and every 30 while it stands. No point while the source is silent. Never two points with one time. A change of the mode keeps the one request to the source. A changed setting holds from the next start | tests of the member |
| AC-09-j | Queue (§3.7), with the real SQL on Windows and on Linux: the points come out in the order of their times. They are there again after the file was closed and opened. A point leaves only after the yes of the server. A point older than `cfg.tracking.queue_max_h` is deleted and counted | tests of the member |
| AC-09-k | Sending (§3.8), against a server that the test plays: a point goes at once. A batch has the oldest points first and never more than the setting. Each row of the table of §3.8 has a test. After 3 minutes without an answer, all 36 points arrive in their order, and the played server holds each one once (F-07/AC-2, N-04) | tests of the member, with a clock that the test moves |
| AC-09-l | Session (§3.7, §3.10): the end of the session by the server and a blocked account stop the sending and empty the queue. A sign-out sends once what waits and empties the queue, also without a connection. A new sign-in begins with an empty queue. A required update stops the sending and keeps the wish. The wish is there again after the member was closed and opened, and is gone after the end of the session | tests of the member |
| AC-09-m | States (§3.10): each of the three reasons shows the state Blocked with its reason, and nothing is recorded meanwhile. The sending begins by itself when the permission is given and when the location is switched on | tests of the member, with a played source |
| AC-09-n | Channel (§3.11): with the sending on, the channel of the driver app stays open when the app is hidden, and reconnects there. With the sending off, and in the rider app, it closes as before | tests of `taxi_core` |
| AC-09-o | The part of §3.12: the words stand before the first question. The switch, the state, each reason with its button, the mode and the three numbers are shown, and no coordinate. The back button does not end the app while the sending is on. Tested in both languages and directions, at 130 percent on 360 by 640. The pictures were written and looked at | widget tests; `tools/pictures.py` |
| AC-09-p | The built driver app holds exactly the permissions of §3.9, and its service has the type location. The rider app holds what it held before, and declares no foreground service. The stage `apk` passes, and failed once with a permission that the list lacks | stage `apk` |
| AC-09-q | Leaks: after the requests of AC-09-c and AC-09-d, no coordinate and no body is in a log line of the server. After a session of the driver app with the sending, no coordinate is in the log of the phone or in a store, and the queue is empty after the sign-out. Each new part of the searches was seen to fail with a planted coordinate | stages `server` and `apps` |
| AC-09-r | Live trial without a phone: the real code of the member, with a played source, against a real server in `Development`. Points arrive. The server stops, 36 points are recorded, the server starts, and all of them arrive, each once. A sign-in of the driver as a second phone ends the first sending. `location-report` agrees with what was recorded | the output, in the report |
| AC-09-s | Trial on an Android device, with the tool of §4, the debug build of the driver app and a server on this computer. (1) The words, the two questions and the notification were seen in pictures of the screen. (2) Ten minutes in a trip with the app hidden and the screen off: at least 95 percent of the expected points arrived (N-09). (3) Three minutes without a network: every point of these minutes arrived afterwards, each once. (4) Five minutes outside a trip on a path that moves: at least 95 percent of the expected points. (5) Five minutes as in (2), with the location manager of Android in place of Google Play services | the output of the tool; the report |
| AC-09-t | The trial on the device also tried each of these, and the report says for each what was seen, or that it was not tried and why: a forced deep sleep of the phone; the location switched off and on while the app is hidden; the app removed from the list of recent apps, and what the app did when it was opened again; a restart of the phone; an Android older than 12; a real phone. Each one that went wrong has its line for the later plans | report |
| AC-09-u | iOS (§3.14): the code sets the four points for iOS, with a test that plays that platform. The guide has the list. The report and the final reply say that nothing was built or tried on iOS | tests; the guide; report |
| AC-09-v | Every new package is in the report with its version, licence, publisher, platforms, the date of its last release, and what it adds to the Android manifest. None speaks to another service than this server | report; stage `apk` |
| AC-09-w | The guide, the glossary, the conventions, the settings file, F-07, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-09-x | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-09-y | Final report written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The checks of a point, the last location, the presence, the write in groups, Redis | PLAN-17 |
| The partitions, the compacted tracks, and the year for which they are kept | PLAN-21, PLAN-40 |
| Online and offline, the screens S-D-03 and S-D-04, the questions about the battery saving and about the location all the time, a start with the phone | PLAN-27 |
| The offer in the background and its sound | PLAN-28 |
| The mode that follows a trip, and the trip of a point | PLAN-16, PLAN-29 |
| The location of a rider on the map | PLAN-23 |
| A limit of batches for one driver, and the mark of a mock location for staff | PLAN-41 |
| The test environment, and a location that reaches it from a road | PLAN-13 |
| The models of the drivers' phones, the battery of an hour online, two weeks in the field | PLAN-44 |
| The permissions of the driver app in the technical file | PLAN-45 |
| A build for iOS | `Q-14` |
| A device in the vehicle beside the phone | `Q-18` |
| A phone whose clock is wrong | A question for PLAN-17 and PLAN-27 |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-09)` with its reason. A package must be maintained, free for commercial use, and work on Android and iOS with the pinned Flutter.

1. The version of `geolocator`, how it is set for the service, the notification and the awake processor, and what replaces a part of it that did not hold in the first try.
2. The package of the queue, the place of its file, and the form of its tables.
3. The names and the forms of the fields of the batch and of its answer, inside conventions §4, and the name of the operation.
4. The table of the points in `Tracking` with its key, and the limit of the body.
5. How the app decides that the vehicle moves.
6. The pauses of the sending, how they differ from phone to phone, and how long a sign-out waits for the last batch.
7. The interfaces of the member: the source, the store, and what a later screen calls to start the sending, to stop it and to set its mode.
8. How the driver app joins the member with the core: who creates it, and how it learns of the end of a session, and of a sign-out before the tokens are gone.
9. How `TaxiCore` keeps the channel open in the background while the sending is on.
10. How the app asks for the notification permission, with the fewest new packages.
11. The form and the texts of the part on the temporary home, and how the back button is held.
12. The arguments and the output of `location-report`.
13. The form of the tool for the trial on a device.
14. How APP-1 is checked for the new member.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The sending lives in the program of the screen, so it ends when that program ends: the driver removes the app from the list of recent apps, or the maker of the phone saves battery | One program has one session, one channel, and one code for Android and iOS. AC-09-t records what happens on the device, the app begins again when it is opened, and a question goes to PLAN-27. A service with a program of its own, and the paid package of D-012, stay possible, because the rules of the sending do not know where they run (§3.2) |
| The service cannot begin again in the background | One request for the whole time of the sending (§3.6), and a start only in front (§3.9) |
| Outside a trip the phone measures as often as in a trip, and uses battery for it | Fewer points are recorded and sent there. PLAN-44 measures the battery of an hour online (N-11) |
| A package of the community changes or is given up | It stands behind an interface in one class, and the first try runs it on a device before anything is built on it |
| A point of one driver is sent as the point of another | The queue belongs to one session (§3.7) |
| The server refuses a batch again and again, and the points behind it wait | Nothing is deleted for a refusal, so a repaired server gets every point. The app records only values that a point can have (§3.6), the points leave by their age, and the setting of that age can be lowered from the server |
| A coordinate reaches a log | §3.13, and the searches for leaks look for a planted coordinate |
| The authority does not allow the notification permission | One place asks for it, and the sending does not depend on it (§3.9) |
| The first receiver is taken for the real one | §3.4 says what it lacks, and the report says it to PLAN-17 |
| Nobody tried a real phone or a road | AC-09-t says so plainly. The tool and the guide let the owner try a phone on a cable, and the road waits for the test environment of PLAN-13 |
| The plan is large for one session | The progress log, and steps that each leave a green stage |
