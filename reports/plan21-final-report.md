# PLAN-21 — Final report

## 1. Summary

1. A final fare counts the way that was really driven. The points of the ride are cleaned, the route service finds their way on the roads, and the metres of that way count when its confidence is 50 percent or more. Otherwise the way between the cleaned points counts.
2. A ride ends at the press of the driver, also when the end arrives minutes later and the clock of the phone is wrong. No end waits longer than 3 seconds for the route service, and none fails because of it.
3. Staff hear of a final fare that is far from its estimate, and of a ride without a usable point. One act gives them the trace of a ride.
4. The points stand in one partition for each month. After 30 days a month becomes tracks, every point is compared, and only then the raw month goes. The database refuses to remove a track that is younger than 365 days.
5. **What does not work yet outside a test: no vehicle drove a ride of this plan.** Every trace is made up, so the limits are defaults. No app sends a press before PLAN-29 or shows the parts before PLAN-25 and PLAN-26, no page shows a trace before PLAN-32, and no compaction ran in an environment.

## 2. What exists

| What | Content |
| --- | --- |
| The end with its press | `POST /trips/{id}/end` takes `pressedAt` and `sentAt`, or no body. The trip keeps the end of the ride and the arrival. The minutes of a late payment count from the arrival |
| The trace and the cleaning | The accepted points of the driver after the start and up to the end. The longest row in which a vehicle reaches each point from the one before it, and then the steps of more than 20 metres and of more than the accuracy |
| The match | `IRoutes.MatchAsync`, with 500 places in one question. A longer trace goes in even parts, side by side. The lowest confidence of all pieces counts |
| The gaps | More than 60 seconds between two neighbours, and what the match left out. The five longest get a route, and the others their straight line |
| The three methods | `Matched`, `CleanedPoints` and `Planned`, in the final fare and in the invoice |
| What the trip keeps | Both distances, the confidence, the numbers of the points, the bridged gaps and the arrival, in eight new columns. No app reads the inner ones |
| The two alerts | `FareDifference` above 30 percent in either direction, and `NoUsablePoints`, once each and with the end |
| The split table | `tracking.location_pings` by month of the measured time, `location_pings_elsewhere` for every other month, and a round that keeps two months ahead |
| The tracks and the compaction | One row for a driver and an hour. Four steps, each of which a new run can go on from. One server works. `tracking.compaction_runs` has the results `Compacted`, `Differs` and `Failed` |
| The guard | The database refuses to remove a young track and to empty the table |
| The act of staff | `IStaffTrips.OpenTraceAsync` with `perm.tracking.track.view`, the same before and after a compaction |
| The trial | `python tools/live_trial.py trip` drives the planned line for two minutes |
| The tests | 190 new cases under each of two cultures, 2,678 in all: 37 for the cleaning and the form of a track without a server, and the others for the press, the match, the methods, the alerts, the months, the compaction with a stop after each step, 100 races of each pair, forbidden SQL, the trace of staff, and one that looks for a place in every log and table |

## 3. Acceptance criteria of PLAN-21

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-21-a | Pass | `eba0d26`. `ci.py all` passed at the first run before any change |
| AC-21-b | Pass | Progress log, P-2 |
| AC-21-c | Pass | `SettingTests`, `TraceTests`, `MeasuredRideTests`, `CompactionTests` |
| AC-21-d | Pass | `TripGuardTests`, `MeasuredRideTests` |
| AC-21-e to AC-21-h | Pass | `CleanedTraceTests`, `TraceTests`, `MatchTests`, `MeasuredRideTests` |
| AC-21-i | Pass | `MatchTests`, `TraceTests`, `MeasuredRideTests`. The median: section 9 |
| AC-21-j, AC-21-k | Pass | `TraceTests`, `MeasuredRideTests` |
| AC-21-l | Pass | `TripGuardTests`, `MeasuredRideTests`, `StaffAlertTests` |
| AC-21-m | Pass | `MeasuredRideTests`, `InvoiceTests`, `TripTableTests` |
| AC-21-n | Pass, with a limit that moved | `PointMonthTests`, `PointsFromBeforeTests`. The newest point of a driver: D-535 and section 9 |
| AC-21-o, AC-21-p | Pass | `LocationTrackTests`, `CompactionTests` |
| AC-21-q, AC-21-r | Pass | `CompactionStopTests`, `RideEndRaceTests`, `StaffTraceTests` |
| AC-21-s | Pass | `CompactionTests`, and the progress log, P-14 |
| AC-21-t | Pass | Progress log, P-13 |
| AC-21-u | Pass | `TraceLeakTests`, `PlaceLeakTests` |
| AC-21-v | Pass | `DescriptionTests`, `RealtimeDescriptionTests`, `taxi_client_test.dart`, the stage `apps` |
| AC-21-w | Pass | Progress log, P-14 and P-17. Section 11 |
| AC-21-x | Pass | 24 of 24, job `spec` |
| AC-21-y | **Not as written** | The request is merged without a check of GitHub, by the word of the owner: section 5. The state of the tree comes after this file, and is in the answer to him |
| AC-21-z | Pass, after the merge | Section 10. The driven trip passed there with the repaired trial of the request after #37 |

30 rules were broken on purpose in a copy outside the repository, and the tests noticed each one. For one of them `TraceLeakTests` first looked at points without a partition, and it looks at a month now.

**Not proven:** the places of a real phone on a real road, a compaction in an environment, and the route service under the load of a city.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| C-15/AC-1, AC-2, AC-4, AC-6, AC-7 | Built here |
| C-15/AC-3, AC-5 | Built here at the server. PLAN-25 and PLAN-26 show the fare and both amounts |
| C-15/AC-8 | Built here at the server. PLAN-29 sends the press |
| C-10/AC-1 | Built here without its page. PLAN-32 draws the route |
| C-10/AC-2 | The partition stays, and the log says so. PLAN-40 alerts staff |
| C-10/BR-2, BR-3, BR-4 | Built here. C-10/AC-3 is PLAN-40 |
| F-04/BR-1 to BR-3 | The final fare uses the same calculation with the measured distance |
| F-07 | The points of before stand in the split table, and every answer is as before |
| F-08.2 | The end with its press, at the server. PLAN-29 builds the screen |
| F-09/AC-5 | The minutes count from the arrival of the end |
| F-10/AC-5, BR-7 | The invoice has the metres that counted. PLAN-26 shows it, and Q-165 asks for the driven line |
| C-08/AC-3 | The measured fare uses the version of the request, also when a new one began during the ride |
| N-25 | The compaction is built. 6.2 bytes for a point with the table, from made-up points. PLAN-42 measures it in an environment |
| R-05 | The tracks and the guard are built. PLAN-40 builds the refused setting. Its status did not change |

## 5. Pipeline

The request is [omardefdev/taxi#37](https://github.com/omardefdev/taxi/pull/37). [Its first run](https://github.com/omardefdev/taxi/actions/runs/52804337912), at `a9ec8d7`, got no machine from GitHub for an hour, also after a new start. [The second one](https://github.com/omardefdev/taxi/actions/runs/52814272478), at `3755942`, waited in the same way. GitHub showed no fault, and the owner saw no limit in his account. **On 2026-12-30 he said to go on without the checks, so no job of the request ever ran, and it was merged on what passed here.**

On this computer `ci.py all` passed at its first run in 20 min 10 s: `spec` 1 s, `server` 961 s, `apps` 110 s, `deploy` 139 s. That was at `a9ec8d7`, and only the two reports changed after it. The scan of the job `secrets` found nothing in the commits of the branch. **Not seen anywhere:** the build of the two apps, which only the job `apk` on `main` makes, and any stage on Linux. This plan added 190 tests to each culture and about two minutes to the stage `server`.

## 6. Choices of PLAN-21 section 7

| Item | Decision, `Proposed (PLAN-21)` |
| --- | --- |
| 1 | D-513 and D-514: eight columns that may be empty, and the old one keeps `Planned`. D-525, D-526, D-530: four migrations in two modules |
| 2 | D-511 a body that may be left out, D-512 the two moments |
| 3 | D-516 the longest row, 20 metres, and no two places of one second |
| 4, 5 | D-517 the options and the radius of 5 to 30 metres, D-518 500 places and even parts |
| 6, 7 | D-519 the gaps, the longest first, D-521 the 3 seconds |
| 8 | D-524 the questions between the modules, D-533 the act of staff |
| 9 | D-522 the words, D-523 where each setting is declared |
| 10 | D-525 the partitions, one function for the migration and for the round |
| 11 | D-526 the form of a track |
| 12, 13 | D-527 the four steps and the hours, D-528 the points without a month, D-529 the comparison |
| 14 | D-530 the record of the runs |
| 15 | D-531 one statement reads both, and each point once |
| 16, 17 | D-532 the guard, D-534 the trial |
| 18 | D-535 the limit that moved |

Beside them: D-515 the trace of a ride, and D-520 which distance counts.

## 7. Where this plan left its prompt or PLAN-21 section 3

- **The newest point of a driver is more than a fifth slower** (AC-21-n): 0.28 ms before, and 0.42 ms with six partitions. Every partition has to be asked, because a phone with a wrong clock has its newest point in any month. The limit is 1 ms now (D-535).
- **A false last point is not always found** (section 3.3): after a pause of 15 minutes and more, a vehicle can really have reached a place 30 km away. The alert for a large difference tells it.
- **A step is longer than 20 metres**, and not only than the accuracy (section 3.3). With the accuracy alone, a vehicle that stands for an hour adds thousands of metres.
- **P-16 came before P-15**, because the rehearsal takes long and the documents do not need it.
- **The request was merged without green checks** (prompt, rule 20), by the word of the owner. The first run on `main` that gets a machine is the first one on Linux.
- The rehearsal ran in two copies at the same time, one for a host of its own and one for a shared host, as the guide allows.

## 8. The first try

Seventeen tries are in the progress log. Three facts of PLAN-21 section 2 were not right: a raw point takes 299 bytes and not 130, two equal seconds pass at the route service, and from about 1,000 places on it ends the connection in place of answering `TooBig`. What shaped the design:

| Try | Found |
| --- | --- |
| The time of an end | Five questions to a service that hangs were five failures, so one end began the pause for everybody. The questions of one match count as one call now |
| A trace on one spot | Without a floor of 20 metres an hour of standing gives thousands of metres |
| The version of before | With `Matched` in the old column it answers 500 for the trip, the invoice and the cash. A new column has the method |
| A partition that leaves | Only without `CONCURRENTLY`, because the table has a partition for every other month. It gives up after 2 seconds, and the worst write waited 1,992 ms |

The confidence of twenty traces was 84 to 98, also beside a parallel road. They are made up, and no places of a phone.

## 9. Times and sizes

| What | Before | Now |
| --- | --- | --- |
| An end with 360 points, in the middle, with a played service | 18.2 ms | 27.0 ms, worst 260 ms |
| An end with 125 points at the real route service, two trials | | 155 and 162 ms |
| The route service for 360 places, and for 2,000 in parts | | 34 ms, and 23 to 35 ms |
| The write of 5,000 points | 49 to 59 ms | 47 to 52 ms |
| The newest point of a driver | 0.28 ms | 0.42 ms with 6 partitions, 0.73 ms with 17 |
| The migration | | 1.5 s for 100,000 points, 9.3 s for a million |
| A compaction | | 672,000 points in 9.0 s, about 75,000 in a second |
| A point | 297 bytes raw, with its indexes | 4.8 bytes in a track, 6.2 with the table |

**For a year with 300 drivers,** 5.2 million points a day: about 12 GB of tracks with their table, and 46 to 95 GB of raw points at any time until their month goes. A month needs about 35 minutes of compaction. All of it is calculated from invented points.

## 10. The host of the owner

**Nothing went there before this file.** P-19 runs only when the message that starts the agent names the test environment beside this prompt, and this one did not. The first release of this version needs these commands, once and in this order, on the newest `main`:

`python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test server 100`. Then `python tools/live_trial.py --environment test apps sending notifications`, and `trip`.

- `release` makes the table of the points anew and starts the route service with room for 500 places. It says for how long the server was away. It was 31.0 seconds the last time.
- When `picture` shows a change of the other system, an agent accepts it only with the word of the owner, and only when every condition of PLAN-21 section 3.18 holds.
- **After the merge the owner asked for it**, on the same evening. `1eb3a2394da2` runs there since 22:03. The server was away for 21.3 s with four migrations, and the other system was as before after each step. The first `trip` failed in the trial itself: it waited for each answer before it measured the next place, and a slow answer gave several places one moment. The repaired one passed there: `Matched`, 6,407 m for a line of 6,401 m, and the end took 1,453 ms through the public address. Gate G0 is open, and this plan changes nothing of it.

## 11. The rehearsal, the ports and the stage `server`

The rehearsal of a release passed in both boxes. A release with a migration held the server away for 9.4 s, one that goes back for 17.2 s, and the way back took 11.3 s without the copy of the database. Its first release has every migration, so it could not begin with points of the version of before: P-4 and P-14 of the progress log are the proof for the migration. The half for a host of its own needed a second run, because the first one shared the names of its images with the other half.

Windows has 16,384 ports for connections, and keeps the one of a closed connection for two minutes.

| When | Free ports at the end of the stage | Time of the stage, both cultures |
| --- | --- | --- |
| Before the plan | 15,492 | 835 s, 2,488 tests each |
| At the end, two runs | 15,468 | 961 and 959 s, 2,678 tests each |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-161: does a track have to keep more of a point | Authority, PLAN-40 |
| Q-162: what staff do after a final fare that was measured wrongly | Team, PLAN-38 |
| Q-163: how old a press may be | Team, PLAN-29 |
| Q-164: in which hours a compaction may begin | Team, PLAN-42 |
| Q-165: does an app show the driven way in a past trip | Team, PLAN-26 |
| Q-166: do staff hear of a trace without its beginning or its end | Team, PLAN-32 |

This plan stands on the defaults of two open questions: **Q-42**, that the rider pays the final fare with an alert above 30 percent, and **Q-59**, the confidence of 50 percent. Q-38, Q-134 and Q-139 have a note about what it built. All stay open.

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| **The image `zricethezav/gitleaks`, 77 MB.** The scan for secrets fetched it by a mistake of the agent: this repository does not pin it, and the prompt allows only pinned images. A note of an earlier plan says that it stood there before without a tag, so it was not removed | `docker rmi zricethezav/gitleaks` |
| The store of Docker for builds, also of other projects | `docker builder prune` |

`C:\taxi-plan19` and `C:\taxi-plan20` were gone before the plan began. `C:\taxi-plan21` holds the scratch copies, scripts and logs, and goes at the end; the answer to the owner says so. Nothing that the plan started still runs, nothing was installed, and no setting of Windows changed.

## 14. What a later plan must know

- **PLAN-25, PLAN-26:** `finalFare.distanceMethod` has three values, and `distanceMetres` the metres that counted. `estimatedFare` stands beside it. `plannedRoute` stays the planned line.
- **PLAN-29:** send the queue, wait for the answer, and then end the ride with `pressedAt` and `sentAt`. What arrives later changes no fare. `trips.invalid_transition` after a lost answer means that the ride has ended: read the trip.
- **PLAN-31, PLAN-32:** the reasons `FareDifference` and `NoUsablePoints`. `OpenTraceAsync` gives `StaffTripTrace`: both moments, the points, both fares, the method, both distances, the confidence, and the numbers of points and gaps.
- **PLAN-40:** `tracking.compaction_runs` with its three results. After `Differs` the partition stands under `location_pings_leaving`, and no run takes it until its row is gone. The guard lets a track go after 365 days. `cfg.retention.track_days` and `cfg.retention.log_days` wait.
- **PLAN-42:** 297 and 6.2 bytes for a point, the time and the hours of a compaction, a write that can wait for 2 seconds in it, and 9.3 seconds of migration for a million points. The route service needs `--max-matching-size 500`.
- **PLAN-38, PLAN-43:** no path changes a final fare after the end of a ride (Q-162). An end asks up to eight parts and then up to five routes side by side, in 3 seconds together.
- **PLAN-44:** each trip keeps both distances, the confidence and the numbers of its points. The three limits of the cleaning, the gap and the match are in the code.
- **PLAN-62:** a wait inside a ride is a pause or a vehicle that stands. `CleanedTrace.Gaps` tells the first one.
- **Any plan with a new value in an old column:** the version of before has to read it, or it gets a new column (D-514).

## 15. Readiness and timing

**PLAN-22 can start:** Q-69 comes before it. PLAN-23: Q-10, Q-95. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-26: Q-43, Q-147, Q-149, Q-151, Q-155, Q-156, Q-165. PLAN-29: Q-64, Q-92, Q-128, Q-163. PLAN-32: Q-145, Q-158, Q-166. PLAN-38: Q-162. PLAN-40: Q-161. PLAN-42: Q-164.

**Timing:** start 2026-12-30 15:55 Damascus time, and the first form of this file 21:35 on the same day. The pipeline used no minute of the owner before the merge.
