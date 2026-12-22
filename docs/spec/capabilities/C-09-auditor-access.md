# C-09 — Read-only access for an auditor, and reports for the authority

| Field | Value |
| --- | --- |
| ID | C-09 |
| Arabic name | دور المدقق للقراءة فقط، ومخطط التقارير، وتقارير الهيئة |
| Release | 1 |
| Surfaces | A |
| Modules | Admin, Support, Identity |
| Plans | 36, 40 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the admin panel and compliance |
| Status | Proposed |

## 1. Summary

- C-09.1 Auditor role: a panel role that reads and changes nothing.
- C-09.2 Reporting schema: a read-only view of the data inside the database.
- C-09.3 Reports for the authority: printable and exportable reports about the service.

## 2. Actors and preconditions

- `Auditor`: a person whom the company names, for example the data-protection officer or a representative of the authority.
- `SystemAdmin` creates the access.

## 3. Main flow

1. The administrator creates a staff account with the role `Auditor`.
2. The auditor signs in with both steps and reads trips, payments, complaints, reports and the audit log.
3. For direct access, the operations team creates a database login that sees the reporting schema only.
4. The auditor or the administrator opens a report for the authority, chooses a period and exports it.

## 4. Alternate and failure flows

- The auditor sends a request that changes something: it is refused and written to the audit log.
- The access is no longer needed: the administrator disables the account, and all its sessions end.
- The database login tries to read another schema: the database refuses it.
- A long query from the reporting login: it is stopped after a time limit, so that the service does not slow down.

## 5. Business rules

- **BR-1** (C-09.1) — The role `Auditor` holds only permissions whose action is `view` or `export`.
- **BR-2** (C-09.1) — An auditor account uses two-step verification like every staff account.
- **BR-3** (C-09.1) [proposed] — Phone numbers are masked for the auditor. Full numbers need the permission for contacts, which the role does not hold.
- **BR-4** (C-09.2) — The reporting schema contains views and no tables, and its login has read rights only.
- **BR-5** (C-09.2) [proposed] — The views cover subscribers, drivers, vehicles, trips with their events, payments, cash handovers, complaints and tracks. Codes, tokens and passwords are in none of them.
- **BR-6** (C-09.2) [proposed] — The access is limited to named network addresses, and every sign-in is recorded.
- **BR-7** (C-09.3) [proposed] — The reports are: number of subscribers, trips by period and state, revenue of the app service, and complaints with their processing time. Outages are not in the panel: they come from the incident log of the operations team (N-23).
- **BR-8** (C-09.3) [proposed] — Costs do not arise in this system. The company adds them to the exported revenue report from its bookkeeping.
- **BR-9** (C-09.3) — Reports can be printed and exported to CSV. The final format follows the authority's answer.

## 6. Data

- `StaffUser`, `Role`, `AuditLog`. The views read `Rider`, `Driver`, `Vehicle`, `Trip`, `TripEvent`, `Payment`, `CashHandover`, `Complaint`, `LocationTrack`.

## 7. Interfaces

- `/admin/reports/authority`, and the panel pages that the role can open
- The database schema for reporting

## 8. Permissions

- `perm.admin.authority_report.view`, `perm.support.audit.view`, `perm.admin.report.view`, `perm.admin.report.export`, `perm.identity.staff.manage` to create the account

## 9. Settings

- None. The access is defined by the role and the database login.

## 10. Acceptance criteria

- **C-09/AC-1** (C-09.1) — Given an auditor, when they open the trips, the payments and the complaints, then all three can be read and no page has a button that changes data.
- **C-09/AC-2** (C-09.1) — Given an auditor's session, when a request that cancels a trip is sent with it, then it is refused and the trip is unchanged.
- **C-09/AC-3** (C-09.1) — Given the administrator, when they add `perm.trips.trip.cancel` to the role `Auditor`, then the panel refuses it.
- **C-09/AC-4** (C-09.2) — Given the reporting login, when it reads the view of trips, then it gets rows.
- **C-09/AC-5** (C-09.2) — Given the reporting login, when it sends an update or an insert, then the database refuses it.
- **C-09/AC-6** (C-09.2) — Given the reporting login, when it reads a table of the module Identity, then the database refuses it.
- **C-09/AC-7** (C-09.3) — Given one month with 200 trips and 5 complaints, when the auditor opens the reports of this month, then they show 200 and 5.
- **C-09/AC-8** (C-09.3) — Given a report, when it is exported, then the CSV has the same totals as the page and Arabic headings.
- **C-09/AC-9** (C-09.3) — Given a supervisor without the permission, when they open the reports for the authority by their address, then access is refused.

## 11. Out of scope

- Automatic delivery of data to the authority.
- Access for the authority to the source code or to the servers.

## 12. Open questions

- `Q-21` asks the authority for the format of the read access and of the reports.
