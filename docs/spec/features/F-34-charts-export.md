# F-34 — Registration and service-activity charts; CSV export

| Field | Value |
| --- | --- |
| ID | F-34 |
| Arabic name | مخططات التسجيل ونشاط الخدمات، وتصدير CSV |
| Release | 3 |
| Surfaces | A |
| Modules | Admin |
| Plans | 71 |
| Parity basis | Row 34 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-34.1 Charts: the panel shows how registrations and the use of the services develop over time.
- F-34.2 CSV export: staff export the data of a chart and the main lists of the panel.

The reports of release 1 with their export are in C-13. This feature adds the charts and more lists.

## 2. Actors and preconditions

- Staff with `perm.admin.chart.view`, and `perm.admin.report.export` for the files.

## 3. Main flow

1. The staff member opens the charts and chooses a period and a step: day, week or month.
2. The page shows the registrations of riders and the trips per service type.
3. The staff member filters by service type or zone.
4. The staff member exports the data of the chart as CSV.
5. On the pages of trips, riders, drivers and complaints, the staff member exports the filtered list.

## 4. Alternate and failure flows

- No data in the period: the chart shows its axes and a short text.
- The export is larger than `cfg.admin.export_max_rows`: the panel asks for a shorter period and creates no file.
- The export takes long: it runs in the background, and the panel offers the file when it is ready.

## 5. Business rules

- **BR-1** (F-34.1) — The registration chart shows new rider accounts per step. [proposed] A second line shows riders with their first completed trip.
- **BR-2** (F-34.1) [proposed] — The activity chart shows trips per service type, split into completed, cancelled and without a driver.
- **BR-3** (F-34.1) [proposed] — A third chart shows trips by hour of the day, to plan the working hours.
- **BR-4** (F-34.1) — Days follow Damascus time. A chart and the report of the same period show the same totals.
- **BR-5** (F-34.1) [proposed] — Each chart has a table with the same numbers, so that nobody depends on colours.
- **BR-6** (F-34.2) — The export has the filter and the columns of the page.
- **BR-7** (F-34.2) [proposed] — The file is UTF-8 and opens correctly in a spreadsheet program, with headings in the language of the panel.
- **BR-8** (F-34.2) [proposed] — Phone numbers are masked in the file, unless the staff member holds `perm.identity.contact.view`.
- **BR-9** (F-34.2) — Every export is in the audit log with the filter and the number of rows.

## 6. Data

- `Rider`: registration time. `Trip`: state, service type, zone, times. `Complaint`, `Driver`.

## 7. Interfaces

- `/admin/charts`, with the CSV export
- The export button on `/admin/trips`, `/admin/riders`, `/admin/drivers`, `/admin/complaints`

## 8. Permissions

- `perm.admin.chart.view`, `perm.admin.report.export`, and the view permission of the exported list
- `perm.identity.contact.view` for full phone numbers

## 9. Settings

- `cfg.admin.export_max_rows`

## 10. Acceptance criteria

- **F-34/AC-1** (F-34.1) — Given 12 registrations on one day, when a supervisor opens the chart of that week, then that day shows 12.
- **F-34/AC-2** (F-34.1) — Given one month with 200 completed trips, when the chart and the report of the month are opened, then both show 200.
- **F-34/AC-3** (F-34.1) — Given a filter on one service type, when it is applied, then the chart and its table show only this type.
- **F-34/AC-4** (F-34.1) — Given a member of customer service, when they open the charts by their address, then access is refused.
- **F-34/AC-5** (F-34.2) — Given a filtered trip list with 340 rows on several pages, when it is exported, then the CSV has a heading and 340 rows.
- **F-34/AC-6** (F-34.2) — Given Arabic names in the list, when the file is opened in a spreadsheet program, then they are readable.
- **F-34/AC-7** (F-34.2) — Given a filter with 50,001 rows, when it is exported, then no file is created and the panel shows the limit of 50,000.
- **F-34/AC-8** (F-34.2) — Given an accountant, when they export the trip list, then all phone numbers in the file are masked.

## 11. Out of scope

- Charts that staff build themselves.
- Sending data to an external analysis service.

## 12. Open questions

- None. The charts come from the matrix, and their details are proposed defaults.
