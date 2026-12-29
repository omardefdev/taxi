# C-14 — Audit log of every administrative action

| Field | Value |
| --- | --- |
| ID | C-14 |
| Arabic name | سجل التدقيق لكل فعل إداري بالقيمة قبل وبعد |
| Release | 1 |
| Surfaces | A |
| Modules | Support, Admin |
| Plans | 06, 34 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the data model and the admin panel |
| Status | Proposed |

## 1. Summary

The system writes down who changed what in the panel, when, and what the value was before and after. Nobody can change or delete an entry.

## 2. Actors and preconditions

- Every staff member creates entries by working. Staff with `perm.support.audit.view` read them.

## 3. Main flow

1. A staff member saves a change.
2. The server writes the change and the audit entry together.
3. The auditor opens the log and filters by staff member, action, record type and period.
4. The auditor opens an entry and sees the values before and after.

## 4. Alternate and failure flows

- The audit entry cannot be written: the change is not saved either.
- A job of the system changes something, for example a retention job: the entry names the system as the actor.
- A sensitive value changed, such as a key or a password: the entry says that it changed and does not show it.
- The staff account was disabled: its entries keep the name.

## 5. Business rules

- **BR-1** — Every action in the panel that changes data creates an entry with staff member, action, record, value before, value after and time.
- **BR-2** [proposed] — The entry and the change are written in one transaction.
- **BR-3** [proposed] — No interface, page or role can edit or delete an entry. The database user of the application has no right to do so.
- **BR-4** [proposed] — These readings are recorded too: opening a trip code, a full phone number, a chat (from release 3), and every export.
- **BR-5** [proposed] — Sign-ins, failed sign-ins, sign-outs and refused accesses of staff are recorded with the network address.
- **BR-6** [proposed] — Passwords, keys, tokens and codes never appear in an entry.
- **BR-7** [proposed] — Phone numbers in entries are masked for a reader without `perm.identity.contact.view`.
- **BR-8** [proposed] — Entries are kept like financial records and are never removed by a job.

## 6. Data

- `AuditLog`: user, action, record, value before and after, time. The network address is a field that BUILD-PLAN does not list.

## 7. Interfaces

- `/admin/audit`, and the tab "Changes" on the pages of drivers, riders, trips, fare rules and settings

PLAN-20 writes the first entries of BR-4: `trips.trip_code.opened` for each reading of a trip code, with `readable`, and `trips.trip_code.renewed` for a new one, with `was_locked`. Neither holds a code, and without its entry nobody gets the code. AC-5 needs the page of the log too.

## 8. Permissions

- `perm.support.audit.view`

## 9. Settings

- None. The log cannot be switched off.

## 10. Acceptance criteria

- **C-14/AC-1** — Given a supervisor who changes the capacity of a service type from 4 to 6, when the auditor opens the log, then an entry shows the supervisor, the type, 4, 6 and the time.
- **C-14/AC-2** — Given a change whose audit entry fails, when the staff member saves it, then the change is not saved and an error is shown.
- **C-14/AC-3** — Given the database user of the application, when it sends an update or a deletion of an audit entry, then the database refuses it.
- **C-14/AC-4** — Given a member of customer service, when they open the log by its address, then access is refused.
- **C-14/AC-5** — Given a staff member who opened a trip code, when the auditor filters by this action, then the entry is there without the code.
- **C-14/AC-6** — Given 100 entries of 5 staff members, when the auditor filters by one of them and one day, then only the entries of this person and day are shown.
- **C-14/AC-7** — Given a password reset, when the entry is opened, then it names the account and contains no password.

## 11. Out of scope

- A log of the actions of riders and drivers. Their trips and events are stored anyway, and C-03 has the activity log of a driver.
- Undoing a change from the log.

## 12. Open questions

- None. BUILD-PLAN fixes the content, and the additions are proposed defaults.
