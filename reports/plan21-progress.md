# PLAN-21 progress log

One line for each step, with what a later step or a second session needs. Start: 2026-12-30, 15:55 Damascus time.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | none |
| P-1 Branch and input commit | Done | `eba0d26` |
| P-2 First try | Done | `d179b94` |
| P-3 The ground | Done | `a3bc303` |
| P-4 The points, by month | Done | `a433f5a` |
| P-5 The match of a trace | Done | `186341a` |
| P-6 The cleaning and the measured distance | Done | `e227abe` |
| P-7 The end of a ride | Done | `25bf9e7` |
| P-8 The two alerts | Done | `aa7651c` |
| P-9 The tracks and the compaction | Done | `99312f1` |
| P-10 The trace for staff | Done | `20ceb8a` |
| P-11 At one moment, restarts and two servers | Done | `4b60764` |
| P-12 Descriptions and client | Done | `8a61a3f` |
| P-13 The trial of a driven trip | Done | `2017634` |
| P-14 Logs, the version of before, what must not change | Done | `248ac9e` |
| P-15 The tools, the stage `deploy` and the rehearsal | Done | `a9ec8d7` |
| P-16 Guide, specification, decisions, questions | Done, before P-15 | `ba7951c` |
| P-17 Pipeline, request and green checks | Done on this computer. No check of GitHub ran | `3755942` |
| P-18 Final report and merge | Merged without checks, by the word of the owner | `1eb3a23` |
| P-19 The test environment | Done, by the word of the owner | with this line |

## P-0 Preflight (AC-21-a)

- `main` = `origin/main` = `dff791e260cc20224d55e9370b58d24e34d97cb0`. The tree held the two input files and nothing else. The last run on `main` is 52605695307: green, with the job `apk`.
- `gh` is signed in. Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3.
- `C:\taxi-plan19` and `C:\taxi-plan20` were gone already, so nothing had to be removed.
- `python tools/ci.py all` passed at the first run in 17 min 51 s: `spec` 1 s, `server` 835 s with 2,488 tests for each culture, `apps` 102 s, `deploy` 134 s. No test failed by chance, so P-3 begins with no repair.
- Ports right after the stage `server`: 892 of the 16,384 in use, 15,492 free.
- The first commit of the branch, `eba0d26`, holds the two input files, unmodified.

## P-2 First try (AC-21-b)

Everything ran in `C:\taxi-plan21`, with invented points along routes of the live map. No vehicle drove anything here.

**1. Before the plan.** 100 ends of a ride, one after the other: median 18.2 ms, 95 percent below 27.9 ms, worst 142.5 ms.

**2. The route service, OSRM 26.11.0.** The limit is `--max-matching-size`, 100 by default, and `--max-matching-radius` has none by default.

| Places | Limit 100 | A higher limit |
| --- | --- | --- |
| 50 | 14 ms, answer 16 kB | |
| 100 | 47 ms, address 3.5 kB, answer 33 kB | |
| 101, 360 | Status 400, `TooBig` | 9 ms, 34 ms, one piece |
| 500 | | 29 to 278 ms, address 17 kB, answer 106 kB. 501 is `TooBig` with a limit of 500 |
| 1,000, 2,000 | The connection ends without an answer, because the address is too long | 57 ms for 2,000, address 68 kB |

An answer has `matchings` with `distance` and `confidence`, and `tracepoints` with `matchings_index` for each place, or `null` for a place that was left out.

**3. Hard traces.**

| Trace | Answer |
| --- | --- |
| One place | 400 `InvalidOptions` |
| All places on one spot | `Ok`, 0 m, confidence 0 |
| Two places of one second | `Ok`, two places left out |
| A second that goes back | 400 `InvalidValue` |
| A pause of 5 minutes | Two pieces. With `gaps=ignore` one piece, and the confidence can fall to 3 percent although the metres are right |
| A false place 30 km away | One or two places left out, the metres within 1 percent |
| Far from every road | 400 `NoSegment` |
| Radius 0 | 400, no answer that helps |
| Radius 30, 40, 50 with 500 places | 278, 676, 1,476 ms |
| Radius 100 and 1,000 with 95 places | 3 s, and no answer in 60 s |
| `tidy=true` | No better metres. It leaves places out, which cannot be told from a place that fits nowhere |

**4. The confidence.** Twenty traces. The matched metres are within 0.5 percent with a noise of 0 and 10 m, and up to 2.9 percent too long with 30 m. The confidence is 84 to 98. The cleaned points are between 2.7 percent too short and 7.1 percent too long. Beside a parallel road: 98, so the confidence does not see a wrong road. A short last part of a cut trace has a low confidence (14 to 72), and stretches of 3 to 5 places fall below 50 in one of twenty. This tells what the service does with made-up traces. It is no proof for the places of a phone.

**5. The cleaning.** Three ways to find a false point:

| Way | Fails |
| --- | --- |
| The last kept point must reach the next one | When the first point is false |
| Both neighbours must reach a point | With two false points side by side |
| The longest row of points in which each one reaches the next | Nowhere, but for a last point after a pause of 15 minutes and more, which a vehicle can really reach |

A step has to be farther than the accuracy of the last kept point and farther than 20 m. Then an hour on one spot with jumps of 10 m gives 0 m, and 2 km at 10 km/h are measured within 3.0 percent. With a floor of 0, 10 or 15 m the hour gives thousands of metres.

**6. A long trace.** One question for 2,000 places takes 43 to 61 ms, parts side by side 23 to 35 ms, and the metres differ by 0.2 percent at most. Chosen: the limit moves to 500 in both compose files, and a longer trace goes in even parts that share their border.

**7. The time of an end.** Five questions side by side against a service that hangs: all end after 3 s, with **five failures, so one end alone begins the pause for everybody**. Two rounds of questions to a service that answers after 2 s take 4 s. Chosen: the questions of one trace count as one call, and what follows gets the rest of the 3 s.

**8. The split table.** One million points of 300 drivers.

| What | One table | 6 partitions | 17 partitions |
| --- | --- | --- | --- |
| Write of 5,000 points | 49 to 59 ms | 52 ms | 47 ms |
| Newest point of one driver | 0.28 ms | 0.42 ms | 0.73 ms |
| Newest point of 100 drivers | 1.0 ms | 2.4 ms | 6.9 ms |
| Drivers near a point | 1.2 ms | 2.9 ms | 15.3 ms |
| Arrivals of a report | 0.5 ms | 0.5 ms | 0.4 ms |
| Trace of 30 minutes | 0.6 ms | 0.7 ms | 1.1 ms |

With the compaction the table has about six partitions. The write is no slower. **The newest point is more than a fifth slower**, by 0.14 ms for a driver: each partition is asked, and none can be left out, because a phone with a wrong clock has its newest point in any month. The limit of AC-21-n moves by a decision.

| Case | What the database says |
| --- | --- |
| A unique key without the measured time | Refused |
| Points of 2000 and 2099 | They go to `location_pings_elsewhere` |
| A new month while `location_pings_elsewhere` holds a point of it | Refused. It works in one transaction that moves the points first |
| A partition leaves with `CONCURRENTLY` | Refused, because the table has a default partition |
| A partition leaves without it, with a limit of 2 s | It gives up after 2.1 s while another connection holds the table, and takes 0.1 s otherwise |
| A writer every 100 ms meanwhile | No error, median 4 ms, **worst 1,992 ms** |

**9. The migration.** 100,000 points: 1.5 s. 1,000,000 points: 9.3 s. Every point is there, by a sum over all rows. The version of before passes 71 of its 73 point tests on the split table. The other two are no failure of it: my scratch migration had no way back, and the test of the leaks reads every table.

**10. A track.** A made-up day: 6.1, 5.0 and 4.7 bytes for a point in three forms. Chosen: the third one, which keeps of a moment and of a place the difference to what the last two points promise. A raw point takes 299 bytes with both indexes, and not the 130 of BUILD-PLAN. The times stand at P-9, measured with the real code.

**11. The compaction.** A stop after each of the four steps, with a batch in between and a second run: no point twice and none lost. Two sessions at one moment, 20 times: one works each time.

**12. The guard.** A trigger refuses `DELETE` and `TRUNCATE`, and `DROP TABLE` passes. So the way back of the migration works, and the tests lose nothing, because no test deletes a track.

**13. The press.** Every case of AC-21-d holds.

**14. The version of before with the method `Matched`.** `GET /trips/{id}`, `/trips/current`, the invoice and the cash answer 500. Only the history answers. So the old column keeps `Planned` for every trip, and a new column holds the method.

**15. An end that always alerts.** 1,764 tests, six failed. Two were timeouts while other tries ran, and both passed alone. Four are of the alert: two of `TripNewsTests` and one of `TripRaceTests` count the events of an end, and `TripLeakTests` finds the word `سائق` in the text of the alert. Chosen: these tests send a trace, and the words of the new reasons do not name the driver.

**16. The descriptions.** The body of `EndTrip` is not required, `distanceMethod` gets two values, and `TripNeedsAttention` two reasons. Nothing else changes. `tools/client.py` refuses a body that may be left out, so it has to learn that. The client reads a value that it does not know as `unknown`.

**17. The trial.** 111 to 131 places, one every second along the planned line of 6.4 km: each one passes the checks, all stay after the cleaning, and the real service matches 6,406 of 6,406 m with a confidence of 98.

**Facts of PLAN-21 §2 that were not right**

- A raw point takes 299 bytes, and not about 130.
- The moments of the places need not grow: two equal seconds pass, and a second that goes back does not.
- More than 100 places are not always `TooBig`: from about 1,000 places on, the service ends the connection.

Everything that P-2 started is gone: the map services, its database and its containers. The recorded answers of the match wait in `C:\taxi-plan21\answers` for P-5.

## P-3 The ground (AC-21-c)

- The two reasons stand in `Trips`, in the messages and in the words of `Messaging`, the three settings are declared with their limits, and `trips.trips` has eight new columns that may be empty.
- The old column `distance_method` keeps `Planned` for every trip, for the version of before. The new column `measured_method` holds the method.
- Tests of earlier plans that changed: `StaffAlertTests` has seven alerts instead of five, and `SettingTests` has the rows of the three settings.

## P-4 The points, by month (AC-21-n)

- The function `tracking.add_location_month` makes a partition and moves the points of its month. The migration and the round both call it, and it waits 2 s for a lock at most.
- The statements of `LocationStore` did not change. The times stand at P-2, number 8.
- Tests of earlier plans that changed: `PointsFromBeforeTests` got one more test, and `PlaceLeakTests` leaves out the partitions, as it left out the table.

## P-5 The match of a trace (begins AC-21-g and AC-21-i)

- `IRoutes.MatchAsync` takes places with a mark after a gap, and gives pieces with their metres and their confidence, or no road, or not available.
- `--max-matching-size` is 500 for all three starts of the route service. A tool test compares their options, and a server test compares the number with the code. 2,000 places go in five parts of 400 or 401.
- All questions of one trace have 3 seconds together and count as one call: one failure, one warning.
- `MapService` asks one question as a list of one now. No test of an earlier plan changed.

## P-6 The cleaning and the measured distance (AC-21-f and AC-21-j, begins AC-21-e, AC-21-h, AC-21-i and AC-21-k)

- `CleanedTrace` takes the longest row of points in which each one reaches the next, then the steps. A trace of a day with a jump of 300 km is cleaned in less than 3 s, and one without a false point at once.
- The time between two points is the one of the clock of the phone. A trace names the moment that counts to the millisecond.
- `IDriverTraces.MeasureAsync` answers with numbers alone. The match keeps its own 3 s, so that a service that hangs has a failure and a warning. A route for a gap gets what is left of them, and is no failure when it comes late.
- Without an answer to the match no route is asked. Of a weak match the metres stay with the trip, and the gaps of the cleaned points get the routes.
- No test of an earlier plan changed.

## P-7 The end of a ride (AC-21-d and AC-21-m, ends AC-21-e, AC-21-g, AC-21-h and AC-21-i)

- `EndTripBody` has `pressedAt` and `sentAt`, both or none. `EndPress.EndOf` compares ages and no moments, so a phone can name any year.
- `EndAct` carries the arrival, the end of the ride and the measurement. A test gets one from `TripRows.End` or from `TripSample.End`, with a ride that was driven as it was planned.
- The median of an end with 360 points and a service that answers at once: 27.0 ms, worst 260 ms. Without the measurement it was 18.2 ms.
- Known limit: the points of a phone whose clock is ahead count from their arrival on, as PLAN-17 decided. When such a phone sends its queue only after the press, these points are no part of the ride. `Q-134` asks which clock stamps a point.
- Tests of earlier plans that changed: `TripGuardTests` ends its ride with 12 km, `TripReadingTests` reads the method `Matched`, and `StaffAlertTests`, `InvoiceTests` and `TripTableTests` take the end from the helper. None expects less than before.

## P-8 The two alerts (AC-21-k and AC-21-l)

- `Trip.IsFarFrom` compares the hundredfold and divides nothing. `Trip.AttentionAfter` names the reasons, and `TripNews` tells them with the end, in one transaction and after `TripEnded`.
- The words of the two reasons are those of P-3. The words of the earlier alerts did not change.
- Tests of earlier plans that changed: `TripNewsTests` and the race of two ends in `TripRaceTests` send the points of their ride, because a ride without one is told now. `TripLeakTests` stays: its planted word is not in the new texts. `StaffAlertTests` ends two real rides for the new reasons.

## P-9 The tracks and the compaction (AC-21-o and AC-21-p, begins AC-21-s)

- `TrackForm` writes the points of an hour as differences to what the last two points promise. `LocationTrack.AreSame` reads the tracks again and compares each point, so it also finds a mistake of the form.
- Two migrations: `LocationTracks` (the tracks, `tracking.compaction_runs`, and `location_pings_leaving`, under which a partition stands after it left the table) and `TracksStay` (the guard).
- The turn between two servers is a lock of the session, and all the work runs on this one connection.
- Points of `location_pings_elsewhere` that differ from their tracks stay, leave no track, and a later run tries again. Only a partition that differed is left to a person.
- Measured with a made-up month of 672,000 points of 20 drivers: 4.77 bytes a point in the tracks and 6.2 with the table and its index, against 297 for a raw point with its indexes. The whole run took 9.0 s, about 75,000 points a second.
- What this means for N-25, with its 5.2 million points a day: about 9 GB of tracks for a year, or 12 GB with the table. The raw points take about 1.5 GB a day until their month leaves, so 46 to 95 GB. A month of 156 million points needs about 35 minutes. All of it is a calculation from invented points, and no compaction ran in an environment.

## P-10 The trace for staff (AC-21-r)

- `IDriverTraces.ReadAsync` gives the points, and `IStaffTrips.OpenTraceAsync` the trace of a ride with what its trip keeps. `DistanceMethod` moved to `Taxi.Shared`, because staff read it there.
- `TraceStore` is the one reader, for a fare and for staff. It is one statement: the tracks of a month count when its partition is gone, and a partition cannot go while the statement holds it.
- Known limit: when points of one month come from the partition and from `location_pings_elsewhere`, the moments that count decide their order among each other, because a track keeps no measured time.

## P-11 At one moment, restarts and two servers (AC-21-q)

- A test stands between the steps of a compaction (`WatchedCompactionStore`, in the tests alone). A run that dies after each of the four steps leaves the same tracks after the next run. A reader finds the same trace at every step.
- Of two servers one works, a hundred times: the first one waits in the middle of its work until the second one gave up.
- Four readers never stop while eight months are compacted, and each of their readings has every point once.
- An end by the driver meets one by staff, and an end meets a batch, a hundred times each. In the last run the batch came first in 95 of the 100.

## P-12 Descriptions and client (AC-21-v)

- The description of the interface has the body of `EndTrip`, which may be left out, and `Matched` and `CleanedPoints` as values of `distanceMethod`. The one of the channel has `FareDifference` and `NoUsablePoints`. Nothing else changed.
- `tools/client.py` learned a body that may be left out: an argument with a name, sent only when it is there. Another form of such a body ends the tool. No line of the client is written by hand, and no screen changed.

## P-13 The trial of a driven trip (AC-21-t)

- `DrivenLine` in `packages/core/lib/src/testing` reads the planned line and gives the place after a part of the way. No app has it.
- 125 places in 126 seconds along the planned line. The press comes 4 seconds before the sending.

| Trial | Passed in | What it showed |
| --- | --- | --- |
| `trip`, first run | 236 s | `Matched`, 6,407 m for a line of 6,401 m. The end took 155 ms |
| `trip`, second run | 214 s | `Matched`, 6,407 m for a line of 6,401 m. The end took 162 ms |
| `apps` | 66 s | As before |
| `sending` | 54 s | Each point once, on the split table |
| `notifications` | 114 s | As before |

The map services ran for this step alone, with the build `syria-2026-12-22`.

## P-14 Logs, the version of before, what must not change (ends AC-21-s, AC-21-u)

- `TraceLeakTests`: five rides with 121 places each or none, one with each method, one with a failing route service and one with an answer that nobody can read, both alerts, the act of staff before and after a compaction, a planted difference, and a compaction. No place is in the log at its finest level, in an answer, in a message beside `DriverLocationUpdated`, or in any table but the points and the tracks.
- **The version of before**, `dff791e`, on a database that this version left with three ended rides: both parties read each of them, in the trip, in the history and in the invoice with the measured metres. The method reads as `Planned`, because the old column says so. It confirmed the cash of the matched ride, and took a new trip from its request to its completion, with a point.
- Its own tests ran on the tables of this version too: 72 of its 73 tests of the points, and all 122 of its tests of a trip, an invoice, the history and the races. The one that failed is `PlaceLeakTests`: it reads every table but the one with the points, and finds the partitions.
- `git diff --stat` against `main`: no screen, no page of the panel, no permission, no role, no state and no way between two states.

## P-15 The tools, the stage `deploy` and the rehearsal

- The tests of the tools and the stage `deploy` passed. Both compose files start the route service with the same options.
- **The rehearsal of a shared host** passed in 14 min 59 s. Six changes of the played neighbour stopped the next step, the neighbour was as before after 18 comparisons, and none of 869 questions to it stayed without an answer.
- **The rehearsal of a host of its own** needed a second run. The first one ran beside the other rehearsal from a second copy on the same commit. So the images of both had one name, and the shared one took them away at its end, before the last three parts. The guide says "on two commits", and I had missed it. Nothing of the plan was wrong.
- The second run passed in 15 min 3 s, alone and at `ba7951c`. A release with a migration held the server away for 9.4 s, one without for 8.6 s, and a failing one that goes back for 17.2 s. The way back took 11.3 s without the copy of the database and 13.7 s with it. 15 secrets were searched for in 1,542 places, and none was found.
- The rehearsal cannot begin with points of the version of before: its first release has every migration. P-4 and P-14 are the proof for the migration.

## P-16 Guide, specification, decisions, questions (AC-21-x)

- Written while the rehearsal of P-15 ran, because neither needs the other.
- The decisions D-511 to D-535, and the questions Q-161 to Q-166. Q-161 belongs to the authority, and the others to the team. `Q-42` and `Q-59` stay open, with what was built on their defaults.
- The checker: 24 of 24.

## P-17 Pipeline, request and green checks (ends AC-21-w)

- `python tools/ci.py all` passed at its first run in 20 min 10 s: `spec` 1 s, `server` 961 s with 2,678 tests for each culture, `apps` 110 s, `deploy` 139 s.
- Before it two tests of P-9 and P-11 had failed under `ar-SA`: they wrote a moment with the calendar of the culture. The server was right, and the tests write it without a culture now.
- The stage `server` once more: 959 s, and 916 of the 16,384 ports in use at its end, **15,468 free**. Before the plan 15,492 were free.
- The scan for secrets over the branch, with the version of `ci.yml`, checked by its hash: 17 commits, nothing found. A first scan of the whole history, 400 commits, found nothing either. **That first scan fetched the image `zricethezav/gitleaks` from its registry, which the repository does not pin.** It was a mistake: the command named the image without its digest. The binary of the pipeline ran in it both times. The second scan fetched nothing.
- The first run of the request got no machine for an hour, and the second one at `3755942` none for 20 minutes. GitHub showed no fault, a new start of the first run changed nothing, and the owner saw no limit in his account. Then he said to go on without the checks.
- The request: [omardefdev/taxi#37](https://github.com/omardefdev/taxi/pull/37), 125 files. The largest new file is the prompt.

## P-19 The test environment (AC-21-z)

- The owner asked for it after the merge. Before the first command the whole host had started again by itself, ours and the other system alike. He accepted this one change.
- `release` passed at the first try in 60 s, and **the server was away for 21.3 s**, with four migrations. All services are healthy, and the log has no warning, no place and no number of a phone.
- `apps`, `sending` and `notifications` passed in 397 s. 54 points arrived in the split table, each once.
- **The first `trip` failed during the ride, by a fault of the trial.** It waited for the answer to a batch before it measured the next place. An answer of two to three seconds gave three places nearly one moment, and the check of the speed refused them, as it should. The trial measures and sends apart from each other now, as the driver app does.
- Seen on the computer, behind a server that answers each batch 2.5 s late: the trial of before fails with refused places, and the repaired one passes. Without the delay it passes too.
- The repaired `trip` passed there in 258 s: `Matched`, 6,407 m for a line of 6,401 m. The end took 1,453 ms through the public address.

## Every new rule seen to fail once

In a scratch copy outside the repository each rule was broken, some of them in one build, and its own test failed. Afterwards the copy was as before.

| Broken | What failed |
| --- | --- |
| A false place stays, a step of any length, no gap after a pause | `CleanedTraceTests`, `TraceTests` |
| The limit of the confidence at its edge, no route for a gap, no 3 seconds together | `TraceTests`, `MeasuredRideTests` |
| Parts without a shared border, another number of places in one match | `MatchTests` |
| A press without its age, a press before the start, half a press, a payment that counts from the press | `TripGuardTests`, `MeasuredRideTests` |
| An alert at the edge, no alert without a point | `TripGuardTests`, `MeasuredRideTests` |
| Refused points in a trace, the trace for everybody | `TraceTests`, `StaffTraceTests` |
| The points of before stay in `location_pings_elsewhere`, the migration loses a point, one month less ahead | `PointMonthTests`, `PointsFromBeforeTests` |
| No comparison before the removal, a verdict that is not compared, a month that differed is due again | `CompactionTests`, `CompactionStopTests`, `LocationTrackTests` |
| A month too early, a compaction by day, two servers at one time, no limit for the wait of 2 seconds | `CompactionTests`, `CompactionStopTests` |
| A reader without the partitions that left, or with a track beside its raw points | `StaffTraceTests`, `CompactionStopTests`, `TraceLeakTests` |
| No guard of a young track | `CompactionTests` |
| A place in a line of the log | `TraceLeakTests` |
