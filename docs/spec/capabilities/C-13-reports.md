# C-13 — Reports of trips and revenue with CSV export

| Field | Value |
| --- | --- |
| ID | C-13 |
| Arabic name | تقارير الرحلات والإيراد حسب الفترة والسائق والخدمة، وتصدير CSV |
| Release | 1 |
| Surfaces | A |
| Modules | Admin, Trips, Payments |
| Plans | 36 |
| Parity basis | Above the matrix. BUILD-PLAN, section on the admin panel |
| Status | Proposed |

## 1. Summary

Staff see how many trips there were and what they brought, by period, driver and service type, and export the figures.

## 2. Actors and preconditions

- Staff with `perm.admin.report.view`, and `perm.admin.report.export` for the file.

## 3. Main flow

1. The staff member chooses the report of trips or of revenue.
2. They choose a period and a grouping: day, driver or service type.
3. The page shows the rows and the totals.
4. A click on a row opens the trips behind it.
5. The staff member exports the report as CSV or prints it.

## 4. Alternate and failure flows

- No trips in the period: an empty table with totals of zero.
- The file would be larger than `cfg.admin.export_max_rows`: the panel asks for a shorter period.
- A trip was still open when the report was made: it is counted as open and has no revenue.

## 5. Business rules

- **BR-1** [proposed] — The report of trips shows: requested, completed, cancelled by actor, without a driver, distance and duration.
- **BR-2** [proposed] — The report of revenue shows: completed trips, sum of final fares, collected cash, uncollected amounts, and average fare.
- **BR-3** [proposed] — A trip belongs to the day of its request in the report of trips, and to the day of its completion in the report of revenue. Days follow Damascus time.
- **BR-4** — Both reports can be grouped and filtered by period, driver and service type.
- **BR-5** [proposed] — The totals equal the sum of the payments and the trip pages behind them, to the last unit.
- **BR-6** [proposed] — A trip that several drivers accepted counts for the driver who completed it. The cancellation counts for the driver who cancelled.
- **BR-7** [proposed] — A CSV file is UTF-8, has headings in the language of the panel, and opens correctly in a spreadsheet program.
- **BR-8** [proposed] — Every export is in the audit log.

## 6. Data

- `Trip`: state, times, fares, distance, duration. `TripEvent`: actor of a cancellation. `Payment`: amount.

## 7. Interfaces

- `/admin/reports/trips`, `/admin/reports/revenue`, each with the CSV export and a print view

## 8. Permissions

- `perm.admin.report.view`, `perm.admin.report.export`, `perm.trips.trip.view` for the trips behind a row

## 9. Settings

- `cfg.admin.export_max_rows`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **C-13/AC-1** — Given 3 completed trips of 380, 150 and 270 today, when an accountant opens the revenue of today, then it shows 3 trips and 800.
- **C-13/AC-2** — Given a trip that was requested at 23:50 and completed at 00:20, when both reports are opened, then it is in the trips of the first day and in the revenue of the second.
- **C-13/AC-3** — Given 2 drivers with 5 and 7 completed trips, when the report is grouped by driver, then it has 2 rows with 5 and 7 and a total of 12.
- **C-13/AC-4** — Given a trip with a fare of 380 and 300 collected, when the revenue is opened, then it shows 380, 300 and 80 uncollected.
- **C-13/AC-5** — Given a report on the page, when it is exported, then the CSV has the same rows and totals, and its Arabic headings are readable in a spreadsheet program.
- **C-13/AC-6** — Given a member of customer service, when they open a report by its address, then access is refused.
- **C-13/AC-7** — Given a filter on one service type, when the report is shown, then no trip of another type is counted.

## 11. Out of scope

- Charts, which F-34 adds.
- The report of the cash handover, which is in C-04, and the reports for the authority, which are in C-09.

## 12. Open questions

- None. BUILD-PLAN names the two reports, their three groupings and the CSV export. The columns and the rules about days are proposed defaults.
