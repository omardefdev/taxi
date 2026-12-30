# PLAN-21 — The actual distance and the archive of the tracks

| | |
| --- | --- |
| Wave | 1 (The first release). Its eighth plan |
| Depends on | PLAN-11 (the route service), PLAN-16 (the trip with its states) and PLAN-17 (the points of the drivers). It takes the fares of PLAN-15, the alerts of PLAN-19 and the ended trip of PLAN-20 as they are. It starts from `main` at `dff791e`, the merge of PLAN-20 |
| Unblocks | PLAN-25 and PLAN-26 (the final fare on the screens is a measured one), PLAN-29 (the driver app ends a ride with the moment of the press), PLAN-32 (the trip page with the route, the method and the difference), PLAN-40 (the jobs and the page of the retention), PLAN-42 (the disk of production), PLAN-44 (the field trial corrects the limits) and PLAN-62 (stops) |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and a trial that drives one trip at the real route service. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-30 |
| Execution prompt | `docs/plans/execution/PLAN-21-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-20 a trip goes its whole way at the server, and its final fare counts the metres that were planned before it began. With this plan the fare counts the way that was really driven.

At the end of a ride the server takes the points that the phone of the driver sent, cleans them, and lets the route service match them to the roads. When that match is weak, or the service does not answer in time, the distance between the cleaned points counts. A driver may end a ride without a connection, and the ride then ends at the moment of his press. Staff hear when a final fare differs much from its estimate, and when a ride had no point that counts.

The second half is the archive. The table of the points is split by month. A month that is old enough is compacted into tracks, one for a driver and an hour. The tracks are compared with the points, and only then the raw month is removed. The route of a ride reads the same before and after, and the database refuses to delete a track that is younger than a year.

No screen of an app and no page of the panel is built here: PLAN-25, PLAN-26, PLAN-29 and PLAN-32 do that. Nothing removes an old track yet, and nobody is alerted about a compaction: PLAN-40 builds that job, its page and its alert.

After the merge the agent brings the test environment of the owner to this state (§3.18) and drives one trip there, so that the owner runs no command. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «نموذج البيانات» with `Trip`, `LocationPing` and `LocationTrack`, «دورة حياة الرحلة», «الإسناد والتتبع اللحظي» with the size of the points and the distance of the fare, the row of the route service in «الخرائط المفتوحة المصدر», and the row of the regulator's requirement for the data of the location |
| `docs/plans/ROADMAP.md` | The row of PLAN-21, and the rows of PLAN-25, PLAN-26, PLAN-29, PLAN-32, PLAN-40, PLAN-42, PLAN-44 and PLAN-62 |
| `docs/spec/capabilities/C-15-final-fare.md`, `docs/spec/capabilities/C-10-retention-privacy.md` | The two that name this plan: the final fare, and of the retention the part C-10.1 |
| `docs/spec/features/F-07-live-tracking.md`, `docs/spec/05-trip-lifecycle.md` | The point with its checks and its moment that counts. T-06 and T-07, the help from staff, the timeouts, and section 8 with what is still to come |
| `F-04`, `F-08`, `F-09` and `F-10`, and the capability C-08 | The lines that wait for a measured distance |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md`, `09-non-functional.md`, `10-compliance.md`, `11-open-questions.md` | Sections 1, 2, 4, 5, 13 and 17 of the conventions. `perm.tracking.track.view`. The rows `cfg.fare.*` and `cfg.retention.*`. The row `ntf.trip_needs_attention_staff`. N-02, N-04 and N-25. R-05. `Q-42`, `Q-59`, `Q-38`, `Q-134` and `Q-139` |
| `docs/DECISIONS.md` | D-150, D-195, D-197, D-259, D-296, D-329, D-354, D-369 to D-411, D-480, D-483, and D-484 to D-510 |
| `docs/dev/README.md`, `reports/plan20-final-report.md`, `reports/plan17-final-report.md`, `reports/plan16-final-report.md` | Sections 4 to 11 of the guide. What each of the three plans tells this one |
| `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Catalog`, `src/Taxi.Modules.Messaging`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The end of a ride with its fare, the points with their checks and their writer, the route service with its limit of time and its pause, the alerts with their words, the rounds, and the migrations that are written by hand |
| `maps/compose.yaml`, `deploy/compose.yaml`, `tools/maps.py`, `tools/live_trial.py`, `packages/core/tool` | How the route service starts, and the trial of a whole trip |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `dff791e`, the merge of PLAN-20. Its tree is clean. Gate G0 is open.
- `TripRide.EndAsync` gives the planned metres of the estimate to `IFares`, and `Trip.End` stores them with the method `Planned`, the only value of `DistanceMethod`. The seconds are the whole seconds from the start to the arrival of the request.
- `POST /trips/{id}/end` has no body and no `Idempotency-Key`. A second end answers `trips.invalid_transition`, and the app reads the trip.
- The minutes after which staff hear of a payment that nobody confirmed count from the end of the ride that the trip keeps.
- A trip in `AwaitingPayment` still changes. The database refuses every change of a trip in `Completed`, `Cancelled` or `NoDriverFound` (D-501). So everything of a final fare has to stand in the trip when the ride ends.
- `tracking.location_pings` is one table. Its key is the driver with the measured time, so a point is stored once, also when two batches meet (D-150). One statement writes a group of up to 5,000 points and skips what is known. A partial index serves the newest accepted point of a driver. A point has no trip.
- A point keeps its measured time, the times of its sending and of its arrival, the moment that counts, and its verdict. Only a point with `Accepted` counts for anything. With a wrong clock of the phone the measured time is far from the moment that counts.
- The check of the speed looks at most 20 seconds back. So a false point after a pause is `Accepted`, and for 20 seconds after it the true points are refused.
- In a trip the driver app measures a point every `cfg.tracking.interval_in_trip_s` seconds, 5 by default. A ride of half an hour has about 360.
- `IRoutes` gives a route through 2 to 5 places, and travel times. A question waits at most 3 seconds, and after five failures in a row the service has a pause of 10 seconds (D-195). Nothing asks the service to match a trace.
- The route service is OSRM 26.11.0, started with `--algorithm mld --max-table-size 101` in `maps/compose.yaml` and in `deploy/compose.yaml`. The guide of the tool says for its versions 26.5 and 26.6: one question to `match` takes 100 places unless `--max-matching-size` names another number. The moments of the places are whole seconds that grow. A radius is the accuracy of a place. A pause of more than 60 seconds splits a trace unless `gaps=ignore` stands in the question. A place that fits nowhere is left out. Each matched piece has a confidence from 0 to 1. A failure comes with the status 400 and a code. P-2 confirms it on the pinned version.
- `trips.trip.attention_needed.v1` has four reasons and `TripNeedsAttention` five. The handler of the module `Messaging` fails on a reason that it does not know, and a handler that fails holds back every later event of its trip.
- `cfg.fare.match_confidence_min_pct`, `cfg.fare.difference_alert_pct`, `cfg.retention.ping_compaction_days` and `cfg.retention.track_days` have rows in `06-settings.md`, with 50, 30, 30 and 365. No code declares one of them.
- `perm.tracking.track.view` exists. Four of the five roles hold it: all but the accountant. No code asks for it.
- `LocationTrack` is a word of the glossary and of BUILD-PLAN, and no table. BUILD-PLAN estimates 5.2 million points a day with 300 drivers, about 130 bytes for a raw point and 6 for a compacted one: 246 GB a year as raw points, and about 11 after the compaction (N-25).
- A unique key of a partitioned table of PostgreSQL has to hold the column that splits the table.
- A way back of a release keeps the database as it is, so the version of before must work with the new tables. It reads the method of a trip as a text, and knows `Planned` alone.
- The tests of earlier plans end their rides without a point after the start. Many of them send one place for the arrival, and their clock stands still until the ride starts.
- `Q-42` belongs to the company and comes before this plan: whether the rider always pays the final fare. It is open, with the default yes and an alert above 30 percent. `Q-59`, with the confidence of 50 percent, is open too.
- The trial `trip` of PLAN-20 runs a whole trip in which the driver sends one place. A live build of the maps is on the owner's computer.
- The test environment runs `dff791e260cc` since 2026-12-30. All seven containers of ours are healthy, and the neighbour was as before after each step. The server was away for 31.0 seconds in that release, which had two migrations. Its table of the points holds what the trials sent in December 2026.
- The stage `server` runs 2,488 tests for each culture, and took 823 to 836 seconds on the owner's computer. In the request of PLAN-20 its two jobs took between 11:12 and 14:13, the job `deploy` 4:06 and the job `apps` 2:40. A run of the stage left at least 15,393 of the 16,384 ports of Windows free. The pipeline stops a job `server` after 20 minutes.
- The job `secrets` reads the whole history (D-482).

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The end of a ride

- `POST /trips/{id}/end` may get a body with two moments by the clock of the phone: `pressedAt`, when the driver confirmed the end, and `sentAt`, when the app sent this request. Without a body the path works as before, and the ride ends when the request arrives.
- **The age of a press is `sentAt` less `pressedAt`, and the ride ended that long before the request arrived** (C-15/AC-8). Both moments come from one clock, so a wrong clock of the phone changes nothing. An age below zero is none.
- A press that would lie before the start of the ride is not believed `[proposed]`: the arrival counts.
- A body with one of the two members alone, or with a text that is no moment, is `common.validation_failed`.
- An end by staff has no press: the ride ends at the moment of the act.
- The trip keeps the end of the ride, and every reader gets it as `moments.endedAt`. The seconds of the ride are the whole seconds from its start to that moment. The trip event keeps the arrival, so the events of a trip stay in their order.
- The minutes after which staff hear of a payment that nobody confirmed count from the arrival, and not from the press.
- The checks keep their order, and the state is asked before anything is measured. A second end answers `trips.invalid_transition`, as before.
- **The server waits for no point.** The driver app sends what waits in its queue, waits for the answer, and then ends the ride (PLAN-29). What arrives after the end changes no fare (C-15/BR-7).

### 3.2 The trace of a ride

- **The trace is every point of the driver who holds the trip that has the verdict `Accepted` and a moment that counts after the start of the ride and not after its end,** in the order of the measured times. A point of the very moment of the start is no part of it: the vehicle stood, and the code was just typed.
- A mock location, and every other point that was refused, is no part of it (C-15/BR-9).
- A point gets no trip. The driver and the two moments find the points of a ride, in the raw points and in the tracks alike. One reader does it, for the fare and for staff.
- The fare counts the points that are stored when the end reads them. One that arrives later belongs to the trace that staff read (§3.14), and changes no fare.

### 3.3 The cleaned points

The cleaned points are the trace without what is no movement of the vehicle:

| What goes | Why |
| --- | --- |
| A point that no vehicle reaches from its neighbours at `cfg.tracking.max_speed_kmh` | A false place. It goes wherever it stands: as the first point, in the middle, as the last one, and after a pause of any length. The check of PLAN-17 looks 20 seconds back, so such a point can be `Accepted` |
| A point that lies within the accuracy of the last kept one `[proposed]` | A vehicle that stands. The places of a phone jump by some metres, and each jump would add to the distance |

- **The distance of the cleaned points is the sum of the straight lines between neighbours,** on the ball of the earth as everywhere in the server.
- The cleaning is a function of the `Domain`: it knows no database, no clock and no service.
- One false point that is 30 km away leaves the distance of a trace of 10 km within 2 percent (C-15/AC-6). A vehicle that stands for an hour with jumps of up to 10 metres adds less than 50 metres `[proposed]`. A slow drive of 2 km at 10 km/h is measured within 5 percent `[proposed]`.

### 3.4 The matched distance

- The route service matches the cleaned points to the roads, and answers with the metres of the way on the roads and with a confidence. `IRoutes` gets one question for it. Its answer is matched, no road, or not available, and none of them is an exception.
- A place goes to the service with its moment and its accuracy. Nothing of a question stands in a log, as for a route.
- **A trace of any length gets an answer.** One question takes as many places as the service allows, 100 by default. A longer trace goes in parts, the parts share the point at their border, and the confidence of the whole is the lowest one of its parts `[proposed]`.
- What the service leaves out counts as a gap (§3.5): a place that it drops, and the way between two pieces that it matched apart.
- The confidence is a number from 0 to 100, the percent of what the service says. The service calculates it, and this plan builds no second judgment beside it.

### 3.5 A gap

- **A gap is a time of more than 60 seconds `[proposed]` between two neighbours of the trace.** A vehicle that stands is no gap: its points are in the trace, although the cleaning takes them out of the distance.
- **The way through a gap is the road distance between its two ends** (C-15 section 4), which the route service gives. When it gives none in time, the straight line counts.
- This holds in both methods that measure (§3.6). Where the match itself goes through a gap, nothing more is asked. Beside that, one end asks for at most five routes `[proposed]`, and every further gap counts with its straight line.
- Nothing is added before the first point of a trace and after its last one. Nobody knows where the vehicle was there, and no rider pays for a way that nobody measured.

### 3.6 Which distance counts

| What the ride has | The metres | The method |
| --- | --- | --- |
| No point in its trace | The planned metres of the estimate. Staff hear of it (§3.9) | `Planned` |
| A trace whose cleaned points stand on one place | 0. The route service is not asked | `CleanedPoints` |
| A match of the whole trace in time, with a confidence of at least `cfg.fare.match_confidence_min_pct` | The matched metres, with the gaps | `Matched` |
| Everything else: a weak match, no road, a service that is away, slow or unreadable | The distance of the cleaned points, with the gaps | `CleanedPoints` |

- A confidence that equals the limit is enough.
- The metres are whole and rounded up, as the metres of a route are.
- **The fare is asked once,** from `IFares`, with the version that the trip keeps from its request, the metres that count and the seconds of the ride (C-15/BR-1, C-15/BR-4 and C-15/BR-7). Nothing calculates a fare a second time, and no path changes a final fare.
- The rider pays the final fare, also when it is higher or lower than the estimate. This is the default of `Q-42`.

### 3.7 The time of an end

- **All questions of one end to the route service have 3 seconds together `[proposed]`.** What is not there by then does not count, and the cleaned points do (C-15/AC-3). The parts of a long trace are asked side by side.
- While the service has its pause after five failures in a row, no question goes out, and no end waits.
- **No end fails because of the route service.** A failure of the service is one warning with its kind, as for a route, and never a line with a place.
- With a trace of 360 points and a played service that answers at once, an end takes less than 300 ms in the median `[proposed]` (N-02).

### 3.8 What the trip keeps, and what an answer shows

- The trip keeps the method and the metres that counted, as before, and beside them what the measurement saw: the matched metres when the service gave them, the metres of the cleaned points, the confidence, how many points the trace and the cleaned points had, and how many gaps were bridged. These are numbers. No new place stands in a trip.
- They stand in the trip when the ride ends, because a completed trip takes no change (D-501).
- `finalFare.distanceMethod` gets the values `Matched` and `CleanedPoints` beside `Planned`, and `finalFare.distanceMetres` has the metres that counted. The invoice shows them, because it is a view of its trip.
- **No answer for an app gets a new member.** `plannedRoute` stays the planned line, and no app reads a trace, a confidence or the second distance. Staff read them through the act of §3.14.

### 3.9 The two alerts

`trips.trip.attention_needed.v1` and `TripNeedsAttention` get two reasons:

| Reason | When |
| --- | --- |
| `FareDifference` | The final fare differs from the estimated fare by more than `cfg.fare.difference_alert_pct` percent of the estimated fare, in either direction (C-15/BR-6, C-15/AC-5) |
| `NoUsablePoints` | The ride had no point in its trace, and the planned metres count (§3.6) |

- A difference of exactly the percent is no alert. With an estimate of 300 and the default of 30 percent, a final fare of 390 is none and one of 400 is one.
- Both are told in the transaction of the end, once, and one ride can have both. The state does not change, and the rider and the driver hear nothing of it.
- **The module `Messaging` knows both reasons, with their words in both languages, before the first event has one.** A handler that meets a reason that it does not know fails, and holds back every later event of its trip.
- No page listens before PLAN-31, and PLAN-32 shows the difference with its numbers.

### 3.10 Who does what, and the settings

| Module | What it does here |
| --- | --- |
| `Catalog` | Asks the route service to match a trace, behind `IRoutes`. No other module asks a map service |
| `Tracking` | Owns the points and the tracks. It reads a trace, cleans it, asks `IRoutes`, bridges the gaps and says which distance counts. Two questions of `Taxi.Shared/Tracking` give the measured distance of a driver between two moments, and his trace |
| `Trips` | Asks for the distance when a ride ends, then for the fare, takes the step, keeps the numbers and tells the alerts |
| `Messaging` | Knows the two new reasons with their words |

- **No place leaves the module `Tracking`,** except toward `IRoutes` and in the trace for staff (§3.14). A type with a place is a class and no record.

| Setting | Default | Allowed `[proposed]` | When it is read |
| --- | --- | --- | --- |
| `cfg.fare.match_confidence_min_pct` | 50 | 0 to 100 | When a ride ends |
| `cfg.fare.difference_alert_pct` | 30 | 5 to 200 | When a ride ends |
| `cfg.retention.ping_compaction_days` | 30 | 7 to 90 | When the round of the compaction looks |

- No app receives one of them. `cfg.retention.track_days` and `cfg.retention.log_days` wait for PLAN-40, with the jobs that read them.
- The descriptions change in three places: the body of `EndTrip`, the two values of `distanceMethod`, and the two reasons. No operation, no event of the channel and no error code is new.

### 3.11 The points, by month

- **`tracking.location_pings` is split into one partition for each month of the measured time,** by the calendar of UTC: `location_pings_2026_12` and so on.
- Its key stays the driver with the measured time. So a point is stored once as before (D-150), also when two batches meet, and every statement of the version of before works on the split table.
- **A point whose measured time lies in no month of the table goes to the partition `location_pings_elsewhere`.** A phone with a wrong clock leads there. Such a point is stored, judged and used as every other one, so no write fails because a month has no partition.
- A round keeps the months ahead: at every moment the table has the partitions of the two months that have not begun `[proposed]`. A month gets its partition also when `location_pings_elsewhere` holds points of it already, and they move into it.
- The migration makes the table anew and keeps every point that was there. It makes a partition for each of the last twelve months that has a point `[proposed]`, for the month of the migration and for the two months after it. An older point stands in `location_pings_elsewhere`.
- Every question of PLAN-17 answers as before: the newest point of a driver, the drivers near a point while the fast store is away, and the arrivals of a report. P-2 measures them and the write of a group, before anything is built on the split table.

### 3.12 The location tracks

- **A row of `tracking.location_tracks` holds points of one driver in one hour.** The hour is the one of the moment that counts, by UTC. An hour of a driver can have more than one row, because its points can come from more than one partition.
- It keeps of every point the moment that counts to the millisecond, the place to six decimals, which is about 0.1 metres, the verdict, and whether the phone called it a mock location, in the order of the measured times.
- It drops the accuracy, the speed, the direction, the times of the sending and of the arrival, and the measured time itself.
- A refused point is kept as long as an accepted one. This is the default of `Q-139`.
- A point needs at most 12 bytes on average `[proposed]`. BUILD-PLAN estimates 6, and the report says what was measured and what that means for a year (N-25).
- **Nothing removes a track.** The database refuses to delete one that is younger than 365 days, and to empty the table (R-05). PLAN-40 builds the job for the older ones.

### 3.13 The compaction

- A month is due when its last day ended more than `cfg.retention.ping_compaction_days` days ago. Of `location_pings_elsewhere`, the points are due that arrived more than these days ago.
- One round does the work, one month in one run:

| Step | What happens |
| --- | --- |
| 1 | The tracks of the month are written, while its partition is still a part of the table |
| 2 | The partition leaves the table. From now on nothing can be added to it |
| 3 | Every point of the partition is compared with the tracks. What differs is written again, once, and compared again |
| 4 | The partition is removed, when every point was found |

- **A partition is removed only after the comparison found every one of its points in the tracks** (C-10/BR-3). When something still differs, the partition stays where it is, outside the table, the run is recorded as `Differs`, the log has one error without data, and no later run removes it: a person looks (C-10/AC-2). The months after it go on.
- **Points keep arriving.** No write fails because of a compaction. The step that takes a partition out of the table gives up after 2 seconds `[proposed]` when it cannot have the table, and the next look tries again.
- A point that arrives for a month whose partition has left goes to `location_pings_elsewhere`. The due points of that partition have a run of their own: they are written into tracks, compared in the same way, and removed as rows.
- While a month is compacted, a reader finds each of its points, and once: a point that stands in the table and in a track is read once.
- **A run that ends in the middle, at any step, and runs again leaves the same tracks:** no point twice, and none lost. Of two servers one works, by a lock of the database.
- The round looks once an hour `[proposed]`. It begins a compaction only between 01:00 and 05:00 Damascus time `[proposed]`.
- Each run is recorded: what it took, when it began and ended, the numbers of its points and of its tracks, the bytes of the tracks, and its result, `Compacted`, `Differs` or `Failed`. The record names no driver and holds no place. PLAN-40 shows it on `/admin/retention` and alerts staff from it.

### 3.14 The trace of a ride, for staff

`IStaffTrips` gets one act, with `perm.tracking.track.view`:

| What it gives | From where |
| --- | --- |
| The trace of the ride: each point with its place and its moment, in their order | The module `Tracking`, from the raw points and from the tracks alike |
| What the trip keeps of its measurement (§3.8), with the estimated and the final fare | The trip |

- It asks for the permission before it says whether the trip exists. It works for a trip whose ride has ended, in `AwaitingPayment` and in `Completed`. In every other state the answer is `trips.invalid_transition`.
- **A ride that is older than the compaction has the same trace as before it** (C-10/AC-1, C-10/BR-4): the same points in the same order, each moment to the millisecond and each place to six decimals.
- The trace can have points that arrived after the end of the ride. The fare did not count them.
- No page is built: PLAN-32 draws the trace on the trip page. The act writes no audit entry `[proposed]`.

### 3.15 What the database refuses, and the version of before

- The deletion of a track that is younger than 365 days, and the emptying of the table of the tracks, whoever asks for it.
- As before: every change of an ended trip, the deletion of a trip, and every change of a trip event and of a payment.
- **The version of before works on the new database.** It stores and reads points in the split table. It takes a trip through all of its steps. And it reads every trip that this version ended, whatever its method is.
- So a new column of an old table has a default in the database or may be empty, and **an old column never gets a value that the version of before cannot read.** The version of before reads the method of a trip as a text, and knows `Planned` alone.
- After a way back, an alert with a new reason that still waited is not handled by the version of before. It changes no trip.

### 3.16 At one moment, and when something is away

| What | What happens |
| --- | --- |
| Two ends of one ride, by the driver and by staff | One of them wins, and the other one gets `trips.invalid_transition`. Both may have asked the route service |
| An end while a batch of the driver arrives | The points that are stored when the end reads them count. The others change no fare |
| The route service is away, slow or unreadable | §3.7: the cleaned points count, and the end answers |
| The fast store is away | Nothing of this plan needs it |
| A compaction while points arrive | §3.13: no write fails |
| A server stops in the middle of a compaction | The next run goes on, and leaves the same tracks |
| Two servers begin a compaction | One works |
| A point for a month without a partition | It goes to `location_pings_elsewhere` |
| The round of the months did not run for a long time | New points go to `location_pings_elsewhere`, and nothing fails |

### 3.17 The trial of a driven trip

- `python tools/live_trial.py trip` gets a ride that is driven. Between the start and the end the driver sends places along the planned line, in real time, for about two minutes `[proposed]`. More than 100 of them stay after the cleaning, so the way of a long trace is tried at the real route service.
- The end names a press that lies some seconds before its sending.
- The trial expects the method `Matched`, metres within 10 percent `[proposed]` of the line that was driven, seconds that end at the press, a fare whose parts add up, and the same metres in the invoice.
- It needs the map services, as before, and runs on the computer and with `--environment` against an environment. It prints no place, as before.
- The trial `sending` still counts each of its points once, now on the split table.

### 3.18 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host, our images, and the release with its copy of the database, its migrations and its checks. The route service starts again with what `deploy/compose.yaml` says |
| `state`, `log`, and the trials `apps`, `sending`, `notifications` and `trip` | That the merge runs, that everything of ours is healthy, that the points arrive in the split table, and that one driven trip gets a matched distance there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). It is one when all of this holds: at least as many of its containers run as before, no more of them have ended than before, none is unhealthy, each one that stayed is in the state in which it was, no network, no volume and no port is gone, and nothing of ours was at work there since the last picture.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- The migration of the points makes their table anew there. The command says for how long the server was away. It was 31.0 seconds the last time.
- **No compaction is seen there.** The oldest points of the test environment are of December 2026, and with the default of 30 days that month is due at the end of January 2027.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.19 Checks

| Check | What it guards |
| --- | --- |
| Tests of the press, with a moved clock and with clocks of a phone that are wrong | §3.1 |
| Tests of the trace: the verdicts, both edges, a second driver, a late point | §3.2 |
| Tests of the cleaning without a server, on traces that the test builds | §3.3 |
| Tests of the question to the route service, with recorded answers, every kind of failure, and planted places that must not be in the log | §3.4 and §3.7 |
| Tests of the gaps, of a long trace, and of each row of the table in §3.6 | §3.5 and §3.6 |
| Tests of the end of a ride with the amounts of C-15 | C-15/AC-1 to C-15/AC-8 |
| Tests of the two alerts at their edges, in both languages | §3.9 |
| Tests of the split table: the migration with points of before, the same batch twice, two batches at one moment, clocks in the years 2000 and 2099, a month that gets its partition | §3.11 |
| Tests of the compaction with a moved clock: every point in the tracks, a planted difference, a stop after each step, two servers, a write in the middle | §3.12 and §3.13 |
| A test that reads the trace of a ride before and after its compaction | §3.14 |
| Tests that send the forbidden SQL to the database, and the version of before on the new database | §3.15 |
| Races, a hundred of each pair | §3.16 |
| The trial of a driven trip | The whole way at a running server with the real route service, on the computer and in the test environment |
| A test that reads the log, the events, the messages, the kept answers, the audit entries and the record of the runs | No place and no line where none belongs |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
- **A test builds its trace itself,** from places that it chooses. A noise comes from a fixed seed, so no result hangs on chance.

### 3.20 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Trace | أثر الرحلة | The points of a ride that count, in the order in which they were measured |
| Cleaned points | النقاط المنقاة | The trace without false places and without the jumps of a vehicle that stands |
| Matched distance | المسافة المطابقة | The length of the way on the roads that the route service finds for a trace |
| Confidence | ثقة المطابقة | What the route service says of its match, from 0 to 100 |
| Gap | فجوة الأثر | A time of more than a minute between two neighbours of a trace |
| Moment of the press | لحظة الضغط | When the driver confirmed the end of a ride on his phone |
| Monthly partition | القسم الشهري | The part of the table of the points that holds one month |
| Compaction | ضغط المسارات | The work that writes the points of a month into tracks, compares them, and removes the raw month |
| Fare difference | فرق الأجرة | How far the final fare is from the estimated one, in percent of the estimate |

The glossary has «المسار المضغوط» for a location track already.

These names are fixed: the members `pressedAt` and `sentAt`, the methods `Matched`, `CleanedPoints` and `Planned`, the reasons `FareDifference` and `NoUsablePoints`, the table `tracking.location_tracks`, the partition `location_pings_elsewhere`, the form `location_pings_2026_12` for a month, the three results of a run in §3.13, the trial `trip`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Tracking` | The split table with its round, the cleaning, the measured distance, the tracks, the compaction with its record, the trace, two settings, and the guard of the tracks, with their migrations |
| `src/Taxi.Modules.Catalog` | The question that matches a trace, in the route service behind `IRoutes`. No table changes |
| `src/Taxi.Modules.Trips` | The end with the moment of the press, the measured distance in the final fare, what the trip keeps of it, the two alerts, one setting, and the act of staff, with their migration |
| `src/Taxi.Modules.Messaging` | The two reasons with their words. No table changes |
| `src/Taxi.Shared` | The question of `IRoutes`, the two questions of `Taxi.Shared/Tracking`, the two reasons, and the act in `IStaffTrips` |
| `maps/compose.yaml`, `deploy/compose.yaml` | The limit of the route service for the places of one match, when P-2 shows that it should move |
| `tools/live_trial.py`, `packages/core/tool` | The driven ride of the trial `trip` |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | The body of `EndTrip`, two values of `distanceMethod`, two reasons, and the client that is written from them |
| `tests/` | The tests of §3.19 |
| `docs/dev/README.md` | Sections 2, 3, 7, 8, 10 and 11: the end of a ride with its press, the distance of a ride from another module, the match of a trace, the split table and a new month, the tracks and the compaction, the trace for a page, a new reason of an alert, what the route service needs, and what a release does with the points |
| `docs/spec/`, `docs/DECISIONS.md` | C-15 and C-10 as they are built, the lifecycle, the conventions, the settings, the notifications, the glossary, F-04, F-07, F-08, F-09, F-10 and C-08 where a line waits for this plan, N-25 and R-05 with what this plan built, the decisions, and the new questions |
| `reports/` | `plan21-progress.md` and `plan21-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-21-a | Before any change `main` equals `origin/main`, `dff791e` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-21-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-21-c | The three settings of §3.10 are declared with their limits. A change of one counts for the next end of a ride, or for the next look of the round | Tests |
| AC-21-d | A ride whose end arrives 4 minutes after its press ends at the press, with a phone whose clock is right, 10 minutes behind and 10 minutes ahead (C-15/AC-8). Without a body, and for staff, it ends at the arrival. A press before the start is not believed, and half a body is refused. The minutes of a late payment count from the arrival | Tests, with a moved clock |
| AC-21-e | The trace of a ride has the accepted points of its driver after its start and up to its end, and no mock and no refused point (C-15/BR-9). A point of the moment of the start is no part of it, and one of the moment of the end is. A point of a driver who gave the trip back, one from before the start, and one that arrives after the end change no fare (C-15/BR-7) | Tests |
| AC-21-f | The cleaning holds the three numbers of §3.3. The false point is tried as the first, as a middle and as the last one of its trace, and after a pause of two minutes (C-15/AC-6) | Tests without a server |
| AC-21-g | With an estimate of 380, a matched way of 12 km and a ride of 20 minutes the final fare is 440, with the method `Matched` (C-15/AC-1). A rule version that came into force during the ride changes nothing (C-15/AC-4). A trace of 2,000 cleaned points gets its matched distance in parts, and the metres of the parts add up | Tests |
| AC-21-h | With a confidence of 40, a matched distance of 9 km and 8 km between the cleaned points the fare uses 8 km, and the trip stores `CleanedPoints` (C-15/AC-2). At 50 the matched distance counts, and at 49 it does not. A changed limit counts for the next end | Tests |
| AC-21-i | With a route service that is stopped the end answers with a final fare within 5 seconds (C-15/AC-3). With one that hangs it answers when the 3 seconds of §3.7 are over, and with one that says nonsense at once. During the pause of the service no question goes out. The method is `CleanedPoints` each time, and the log has one warning without a place. With a played service that answers at once, the median of an end with 360 points is below 300 ms `[proposed]` | Tests, with a moved clock. The median stands in the progress log |
| AC-21-j | A pause of 5 minutes inside a ride is bridged by the road distance between its two ends in both methods, and by the straight line without the service. Of six gaps five get a route. A vehicle that stands for 5 minutes is no gap. Nothing is added before the first and after the last point. A place that the service drops, and two pieces that it matched apart, are bridged in the same way | Tests |
| AC-21-k | A ride without a point in its trace gets the planned metres, the method `Planned` and one alert `NoUsablePoints`. A ride whose points stand on one place gets 0 metres, without a question to the route service and without that alert | Tests |
| AC-21-l | With an estimate of 380 and a final fare of 500 staff get one alert `FareDifference`, in both languages, and the answer of the trip has both amounts (C-15/AC-5). With an estimate of 300, 390 and 210 are no alert, and 400 and 200 are one. The later events of the trip are handled | Tests |
| AC-21-m | The final fare is calculated once: a second end is refused, no path changes it, and a completed trip takes no change (C-15/AC-7). Its five parts add up, and the invoice has the metres that counted. The trip keeps what §3.8 says for each of the three methods, and no answer for an app has a new member | Tests |
| AC-21-n | After the migration every point of before is in the split table, with the partitions of §3.11. The same batch twice, and two batches with the same points at one moment, a hundred times, store each point once. A point with a clock in the year 2000 and one in 2099 are stored and judged as before. A month gets its partition two months before it begins, also when `location_pings_elsewhere` holds points of it. The write of a group of 5,000 points and the newest point of a driver are at most a fifth slower than before `[proposed]` | Tests, and the times of P-2 |
| AC-21-o | After the compaction of a month every one of its points is in the tracks with what §3.12 keeps, in its order, and the partition is gone. The due points of `location_pings_elsewhere` go the same way. No point leaves the raw table before the days of the setting. A point needs at most 12 bytes on average `[proposed]`, and the report has the measured number with what it means for a year | Tests, with a moved clock, and the numbers of P-2 |
| AC-21-p | With a planted difference between a partition and its tracks the partition stays, the run is recorded as `Differs`, the log has one error without data, the next run does not remove it, and the month after it is compacted (C-10/AC-2, without the alert of PLAN-40). Each run stands in the record with what §3.13 says | Tests |
| AC-21-q | A run that stops after each of its steps and runs again leaves the same tracks, with no point twice and none lost. Of two servers that begin at one moment one works, a hundred times. A batch that arrives during a compaction is stored, and one for a month whose partition has left the table goes to `location_pings_elsewhere` and later into a track. The step that takes a partition out gives up while another connection holds the table, and a write in that time passes | Tests |
| AC-21-r | Staff read the trace of a ride as §3.14 says, with each of the five roles, in each state, and for a trip that nobody knows. A ride that is 31 days old has the same trace before and after its compaction (C-10/AC-1, C-10/BR-4) | Tests, with a moved clock |
| AC-21-s | The database refuses each point of §3.15, also for the owner of the table. The version at `dff791e` stores and reads points on the new database, takes a trip from its request to its completion, and reads a trip that this version ended with each of the three methods, as its party and in its history | Tests, and the progress log |
| AC-21-t | The trial of a driven trip passes twice on the computer, with what §3.17 expects, and the three usual trials pass after it | The trial with its times |
| AC-21-u | No place, no line and no trace stands in the log, in an event, in a message of the channel, in an audit entry, in a kept answer or in the record of the runs, beside the one place that `DriverLocationUpdated` holds. Nothing of a question to the route service is in the log | A test that reads them |
| AC-21-v | The descriptions have the body of `EndTrip`, two values of `distanceMethod` and two reasons, and no other change, and the client has them | The differences, and the stage `apps` |
| AC-21-w | No screen of an app changed, no page of the panel, no permission and no role, no state and no way between two states. The migration of the module `Trips` adds, and the one of the points keeps every point. After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, and the numbers in the progress log |
| AC-21-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-21-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-21-z | The test environment runs the merge of this plan, as §3.18 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trial of a driven trip passed there with a matched distance. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.18 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The screens with the final fare, its parts and both amounts | PLAN-25 and PLAN-26 |
| The driver app that sends its queue and then ends a ride with the moment of the press, also without a connection | PLAN-29 |
| The trip page with the route on a map, the method, the parts and the difference | PLAN-32 |
| The job that removes old tracks, `cfg.retention.track_days` with its refusal of 364 days, `cfg.retention.log_days`, the page `/admin/retention`, and the alert to staff about a compaction | PLAN-40 |
| A track that an open complaint holds back | PLAN-38 and PLAN-40 |
| The backups, the disk of production and the graph of its space | PLAN-42 |
| The load of a city on the route service and on the compaction | PLAN-43 |
| The limits as real phones on real roads need them: the confidence, the cleaning and the gap | PLAN-44, with `Q-59` |
| Speeds by the hour of the day, and a fare for traffic | Nowhere in this release: C-15 section 11 |
| Stops, waiting and the way back of a round trip in the distance | PLAN-61 to PLAN-63 |
| A change of a final fare after the end of a ride | Nowhere: C-15/BR-7 |
| A line of the driven way in an answer for an app | Nowhere yet. A new question asks for it |
| A device in a vehicle as a second source of points | Nowhere in this release: F-07 section 11 |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-21)`.

1. The tables and the columns: what the trip keeps of its measurement and of the arrival of an end, where the method stands so that the version of before reads every trip, the tracks, the record of the runs, their indexes and guards, and how many migrations there are.
2. The body of `EndTrip`: how a body that may be missing stands in the description and in the client, and what is checked of it.
3. The cleaning in detail: how a point is found that no vehicle reaches, also as the first one of a trace, how near a point is no step, and what becomes of two points of one second.
4. The question to the route service: its options, the radius of a place, what is read of the answer, and what each failure becomes.
5. A long trace: whether the limit of the service for the places of one match moves in the two compose files, the parts with their border, and how many are asked side by side.
6. The gaps: how the two ends of a gap are chosen, in which order the routes are asked, and what is bridged when the service matched in pieces.
7. The time of an end: how the 3 seconds are shared, and what becomes of an answer that comes late.
8. The questions between the modules: their names and forms in `IRoutes`, in `Taxi.Shared/Tracking` and in `IStaffTrips`, and what the act of staff answers.
9. Where each setting is declared, and the words of the two reasons in both languages.
10. The partitions: how the migration makes the table anew and goes back, the round that keeps the months ahead with its pause, how a month gets its partition when `location_pings_elsewhere` holds points of it, and the indexes.
11. The form of a track: how the points of an hour are written into one row, what makes a row one row, and how it is read again.
12. The compaction: the order inside its steps, how much one transaction takes, the comparison, the lock between two servers, how the step that takes a partition out waits, and the hours in which a compaction may begin.
13. How the due points of `location_pings_elsewhere` are compacted and removed, so that a second run changes nothing.
14. The record of the runs: its table, its fields, and what it says of a run that died.
15. How a trace is read from the raw points and from the tracks, and how a point that stands in both is read once.
16. The guard of the tracks: its trigger, and how a test lives with a table that takes no deletion.
17. The trial: its speed, its points, how it waits in real time, and what it accepts as the line that was driven.
18. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| The match adds a way that nobody drove, and a rider pays for it | The limit of the confidence, the cleaned points below it, and the alert above a difference of 30 percent. The trip keeps both distances and the confidence, so every ride can be judged later |
| The confidence of the service says little on real roads | It is a setting. The trip keeps what the measurement saw, and the field trial of PLAN-44 corrects the limit (`Q-59`) |
| An end hangs on the route service | One time for all questions of an end, the pause of the service, and the cleaned points |
| Points are missing at the end of a ride, and the fare is too low | The app sends its queue first (PLAN-29). No rider pays for a way that nobody measured, and staff hear of a large difference |
| A phone with a wrong clock | The age of a press needs no right clock. Its points go where the table has no month, and count as before. `Q-134` asks which clock stamps a point |
| The split table is slower | P-2 measures the write and the three questions before anything is built, and AC-21-n holds a limit |
| A month is removed although its tracks are wrong | Every point is compared before the removal, a test plants a difference, and no way removes a partition without the comparison |
| The compaction holds up the writes | The step that takes a partition out gives up after 2 seconds, the work begins at night, and a test writes in the middle |
| The release goes back, and the version of before meets the new database | §3.15, and AC-21-s |
| Every ride without a point alerts now, and tests of earlier plans end their rides without one | The prompt says how such a test changes, and the progress log names each one |
| The table of the points is made anew in an environment with many points, and the release takes long | Until gate G1 an environment holds the points of trials alone. The report says how long the migration took for how many points, and PLAN-42 plans it for production |
| The disk fills before the first compaction | With the default a raw point leaves after one to two months. The report has the bytes of a point in both forms, for PLAN-42 |
| The stage `server` grows | The time of each job stands in the report. Above 17 minutes it gets faster before the merge, without a weaker test |
| The release in the test environment meets a change of the neighbour | §3.18: only a release of the neighbour's own is accepted, and only with the word of the owner |
