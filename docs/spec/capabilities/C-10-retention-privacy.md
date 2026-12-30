# C-10 — Data retention, anonymisation and masked logs

| Field | Value |
| --- | --- |
| ID | C-10 |
| Arabic name | حفظ البيانات وتجهيل الحسابات المحذوفة وتقنيع السجلات |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Support, Tracking, Identity |
| Plans | 21, 40 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the data model, dispatch and tracking, and compliance |
| Status | Proposed |

## 1. Summary

- C-10.1 Retention: trips and financial records are never deleted, and location tracks are kept for at least one year.
- C-10.2 Privacy: a deleted account becomes anonymous, logs hide personal data, and no data goes to outside analytics.

## 2. Actors and preconditions

- System: runs the retention jobs. `Auditor`: reads their results.
- The compaction needs a month that is over, with its partition (PLAN-21).

## 3. Main flow

1. Raw location points are stored in monthly partitions.
2. After `cfg.retention.ping_compaction_days` a job packs them into tracks by driver and hour.
3. The job compares the tracks with the raw points and then removes the raw partition.
4. After `cfg.retention.track_days` a job removes old tracks.
5. When a rider deletes the account, the anonymisation of F-12 runs at once.

## 4. Alternate and failure flows

- The comparison of tracks and points fails: the raw partition stays, and staff are alerted.
- A track belongs to an open complaint: it stays until the complaint is closed.
- A job was not able to run: the next run catches up.
- Someone sets the retention of tracks below 365 days: the panel refuses it.

## 5. Business rules

- **BR-1** (C-10.1) — Trips, trip events, payments and handovers are never physically deleted. [proposed] The same holds for complaints and audit entries.
- **BR-2** (C-10.1) — Location data is kept for at least one year: as raw points first, as compacted tracks after that.
- **BR-3** (C-10.1) — Raw points are removed only after their track was written and compared.
- **BR-4** (C-10.1) [proposed] — A compacted track keeps the time and place of every point that the fare used. The route on the trip page looks the same.
- **BR-5** (C-10.1) [proposed] — Technical logs are kept for `cfg.retention.log_days`. Verification codes are removed one day after they end.
- **BR-6** (C-10.2) — The deletion of an account replaces name and phone number. The financial records stay for the time that the license demands.
- **BR-7** (C-10.2) — Phone numbers and names are masked in every technical log.
- **BR-8** (C-10.2) — No outside log service is used, and logs do not leave the systems of the service.
- **BR-9** (C-10.2) — The apps and pages contain no analytics or advertising package of another company.
- **BR-10** (C-10.2) [proposed] — An export of personal data from the panel is in the audit log.
- **BR-11** (C-10.1) [proposed] — The month of a point is the one of its measured time, by UTC. A point of a month without a partition is stored in `location_pings_elsewhere`, and goes into a track of its own later.
- **BR-12** (C-10.1) [proposed] — A track keeps of each point its moment to the millisecond, its place with six decimals, its verdict, the mark of a mock location and its order. It drops the accuracy, the speed, the direction, and the times of the measurement, of the sending and of the arrival. See `Q-161`.
- **BR-13** (C-10.1) [proposed] — The database refuses the removal of a track whose hour is younger than 365 days, whoever asks for it.

## 6. Data

- `LocationPing`, `LocationTrack`: driver, hour, compacted track. `LocationTrack` also has the month, a part, and the number of its points.
- The record of the compaction: the partition, both moments, the result `Compacted`, `Differs` or `Failed`, and the numbers of the points, the tracks and the bytes. It names no driver and no place.
- `Rider`, `Trip`, `TripEvent`, `Payment`, `CashHandover`, `Complaint`, `AuditLog`, `OtpCode`.

## 7. Interfaces

- `POST /rider/account/deletion` and `POST /auth/account-deletion` (F-12)
- `/admin/retention` shows the last run and the result of each job

PLAN-21 built steps 1 to 3 of section 3, as C-10.1 describes them:

- `tracking.location_pings` has one partition for each month. A round makes this month and the next two ahead. A point of any other month is stored too.
- Once in an hour a server looks whether a month is over for longer than `cfg.retention.ping_compaction_days`. A run begins between 01:00 and 05:00 Damascus time alone (`Q-164`), and of several servers one works.
- A run writes the tracks, takes the partition out of the table, compares every point with the tracks, and removes the partition. Whatever stops it, the next run finds out how far it came. The step that takes the partition out gives up after 2 seconds, so that no write waits longer.
- **A partition that differs from its tracks stays**, outside the table, and no later run touches it. The log has one error without a place, and the record has `Differs`. A person has to look.
- The trace of a ride is the same before and after the compaction, for staff and for the fare. It serves BR-4.

This completes BR-2, BR-3 and BR-4, AC-1 without its page, and the first half of AC-2. No compaction ran in an environment yet. PLAN-32 shows the route. PLAN-40 builds the alert of AC-2, the job of step 4 with `cfg.retention.track_days` and its refusal (AC-3), `cfg.retention.log_days`, the track that a complaint holds, and the page `/admin/retention`.

PLAN-22 built the deletion of C-10.2 as F-12 describes it. It serves BR-6, and AC-5 for every table and for the fast store: a test plants a name and a number, takes the account through trips and messages, deletes it, and searches every column. It finds what a later table forgets too. What the server keeps of the number is a fingerprint with a key, from which nobody reads it. A verification code goes at once with its account, and all others wait for PLAN-40 (BR-5). The other rules of C-10.2 hold for each new part: AC-6 has a test for a registration and for a deletion.

## 8. Permissions

- `perm.admin.setting.view` to see the jobs, `perm.admin.setting.manage` to change the periods, `perm.tracking.track.view` for the route of a trip.

## 9. Settings

- `cfg.retention.ping_compaction_days`, `cfg.retention.track_days`, `cfg.retention.log_days`

## 10. Acceptance criteria

- **C-10/AC-1** (C-10.1) — Given a trip that is 31 days old, when the compaction ran and staff open the trip, then its route is still on the map.
- **C-10/AC-2** (C-10.1) — Given a partition whose tracks differ from its points, when the job ends, then the raw partition is still there and staff are alerted.
- **C-10/AC-3** (C-10.1) — Given the setting for tracks, when the administrator enters 364 days, then it is refused.
- **C-10/AC-4** (C-10.1) — Given the database user of the application, when it sends a deletion of a completed trip or a payment, then the database refuses it.
- **C-10/AC-5** (C-10.2) — Given a rider who deleted the account, when the database is searched for the old phone number, then it is not found in readable form.
- **C-10/AC-6** (C-10.2) — Given a sign-in, a trip and a payment of one rider, when the logs of that hour are searched, then neither the full phone number nor the name is in them.
- **C-10/AC-7** (C-10.2) — Given the packages of both apps, when the list of dependencies is checked, then it has no analytics or advertising package.

## 11. Out of scope

- The backups and their lifetime, which are in [09-non-functional.md](../09-non-functional.md).
- An export of all personal data for a rider who asks for it. Staff handle such a request by hand.

## 12. Open questions

- `Q-38` confirms the periods. `Q-161` asks the authority whether a track has to keep more of a point. `Q-17` asks where backups may be kept, and `Q-68` how long.
- `Q-69` asks the authority whether a deleted account may become anonymous. `Q-167`, `Q-168` and `Q-170` ask it about what stays, and `Q-171` asks the team about a registration that nobody finished.
