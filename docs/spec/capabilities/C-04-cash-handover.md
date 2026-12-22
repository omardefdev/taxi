# C-04 — Cash collected and the daily cash handover

| Field | Value |
| --- | --- |
| ID | C-04 |
| Arabic name | النقد المحصَّل وتسليم النقد اليومي لكل سائق |
| Release | 1 |
| Surfaces | D, A |
| Modules | Payments, Admin |
| Plans | 30, 35 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on scope, the data model and the admin panel |
| Status | Proposed |

## 1. Summary

The driver collects cash for the company. The system adds up what each driver collected in a day, staff record what the driver hands over, and a report shows the differences.

## 2. Actors and preconditions

- Driver with confirmed cash payments (F-09).
- Staff with `perm.payments.handover.record` or `perm.payments.handover.view`.

## 3. Main flow

1. Every confirmed cash payment is added to the open cash of the driver.
2. The driver app shows the open cash and the trips behind it.
3. The driver brings the cash to the office.
4. The accountant opens the driver, sees the expected amount, counts the cash and enters the received amount.
5. The server records the handover with the variance. The driver gets `ntf.handover_recorded_driver`.
6. The accountant opens the report of the day.

## 4. Alternate and failure flows

- The received amount differs from the expected one: a note is required, and the variance stays visible.
- The driver has an open trip with a cash payment: the page warns that its amount is not included yet.
- The driver did not come: after `cfg.cash.handover_overdue_h` the day is marked as overdue.
- A wrong amount was recorded: a correction is a new record that points to the old one.
- Two accountants record the same day: the second one gets `common.version_conflict`.

## 5. Business rules

- **BR-1** — Expected amount = the open cash of the driver = all cash that the driver confirmed − all cash that was handed over. Uncollected amounts are not in it.
- **BR-2** — Variance = received amount − expected amount.
- **BR-3** — A handover has driver, day, expected amount, received amount, variance and the staff member who received it.
- **BR-4** [proposed] — A day starts at `cfg.cash.day_start` in Damascus time.
- **BR-5** [proposed] — A driver has one handover per day. It closes the day: cash that is confirmed later belongs to the next day.
- **BR-6** [proposed] — Cash that was not handed over moves to the next day and never disappears. A shortage is therefore part of the next expected amount, and a surplus lowers it. The variances of several days are never added up: the open cash is the only figure for what is still missing.
- **BR-7** — A handover is never edited or deleted. A correction is a new record with a reason. It replaces the figures of the old record for the same day and is not a second handover.
- **BR-8** [proposed] — A variance changes nothing by itself. The company decides what follows.
- **BR-9** [proposed] — An open or overdue handover does not stop the driver from working.
- **BR-10** — The report shows for a period: driver, day, amount carried over, expected, received, variance and receiver, with totals for received and for the open cash at the end. It can be exported to CSV.

## 6. Data

- `CashHandover`: driver, day, expected, received, variance, receiving staff member. The note is a field that BUILD-PLAN does not list.
- `Payment`: trip, method, amount, status.

## 7. Interfaces

- `GET /driver/cash` returns the open cash, the trips behind it and the past handovers
- `/admin/cash`, `/admin/cash/{driverId}`, `/admin/reports/cash` with the CSV export

## 8. Permissions

- Driver: `RL-2`.
- Staff: `perm.payments.handover.view`, `perm.payments.handover.record`, `perm.admin.report.export`.

## 9. Settings

- `cfg.cash.day_start`, `cfg.cash.handover_overdue_h`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **C-04/AC-1** — Given 3 cash trips of 380, 150 and 270 today, when the driver opens the cash screen, then the open cash is 800 with these 3 trips.
- **C-04/AC-2** — Given an expected amount of 800, when the accountant records 800, then the variance is 0 and the open cash of the driver is 0.
- **C-04/AC-3** — Given an expected amount of 800, when the accountant records 750 without a note, then it is refused with `common.validation_failed`.
- **C-04/AC-4** — Given a trip with a fare of 380 and 300 collected, when the expected amount is calculated, then this trip adds 300.
- **C-04/AC-5** — Given a handover that was recorded at 18:00, when the driver confirms 200 at 19:00, then the 200 are in the expected amount of the next day.
- **C-04/AC-6** — Given a supervisor without the permission to record, when they send a handover, then it is refused.
- **C-04/AC-7** — Given a day that ended more than 24 hours ago with open cash, when the accountant opens the page, then this driver is marked as overdue.
- **C-04/AC-8** — Given 10 drivers with handovers on one day, when the accountant exports the report, then the CSV has 10 rows and its totals equal the page.
- **C-04/AC-9** — Given the cash screen of the driver app, when a driver requests the cash of another driver, then the answer is `common.not_found`.
- **C-04/AC-10** — Given an expected amount of 800, when the accountant records 750 with a note, then it is saved with a variance of −50 and the open cash is 50.
- **C-04/AC-11** — Given a shortage of 50 from yesterday and 300 collected today, when the accountant opens the driver, then the expected amount is 350, of which 50 is carried over.

## 11. Out of scope

- Deposits of the company at a bank.
- Deductions from a salary.
- The driver's share and the settlements, which F-23 adds.

## 12. Open questions

- `Q-31` decides the start of the day and who receives the cash. `Q-30` decides who carries an amount that the rider did not pay.
