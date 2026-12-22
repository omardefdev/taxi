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
- The compaction needs a finished day of location points (PLAN-21).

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

## 6. Data

- `LocationPing`, `LocationTrack`: driver, hour, compacted track.
- `Rider`, `Trip`, `TripEvent`, `Payment`, `CashHandover`, `Complaint`, `AuditLog`, `OtpCode`.

## 7. Interfaces

- `POST /rider/account/deletion` (F-12)
- `/admin/retention` shows the last run and the result of each job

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

- `Q-38` confirms the periods. `Q-17` asks where backups may be kept, and `Q-68` how long.
- `Q-69` asks the authority whether a deleted account may become anonymous.
