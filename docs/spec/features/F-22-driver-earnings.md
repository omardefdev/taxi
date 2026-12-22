# F-22 — Driver earnings dashboard and payout history

| Field | Value |
| --- | --- |
| ID | F-22 |
| Arabic name | لوحة أرباح السائق وسجل مدفوعاته |
| Release | 2 |
| Surfaces | D |
| Modules | Payments |
| Plans | 57 |
| Parity basis | Row 22 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-22.1 Earnings dashboard: the driver sees what the trips of a period brought: fares, driver's share, tips and the cash that is still to be handed over.
- F-22.2 Payout history: the driver sees the settlements and what the company paid in each.

The drivers are employees. "Earnings" are the driver's share and the tips, and not the fares. The salary is outside this system.

## 2. Actors and preconditions

- Driver, signed in. `cfg.feature.driver_earnings` is on.
- The driver account of the ledger exists (F-23).

## 3. Main flow

1. The driver opens the earnings screen. It shows the current day.
2. The driver changes to a week or a month.
3. The screen shows the number of trips, the fares, the driver's share, the tips and the open cash.
4. The driver opens the payout history and a settlement with its lines.

## 4. Alternate and failure flows

- No trips in the period: all amounts are zero, with a short text.
- No connection: the last loaded figures are shown with their time.
- A corrected amount: the correction appears as its own line with its date, and older lines do not change.

## 5. Business rules

- **BR-1** (F-22.1) [proposed] — The driver's share of a trip is the final fare × (100 − `cfg.payments.commission_pct`) / 100. With the default of 100 it is zero.
- **BR-2** (F-22.1) [proposed] — Earnings of a period = driver's shares + tips + corrections.
- **BR-3** (F-22.1) [proposed] — Open cash = cash collected in all trips − cash handed over, including shortages of earlier days (C-04/BR-6). It is shown apart from the earnings and never mixed with them.
- **BR-4** (F-22.1) — All figures come from the ledger. The app calculates nothing by itself.
- **BR-5** (F-22.1) [proposed] — A trip belongs to the day on which it was completed, in Damascus time.
- **BR-6** (F-22.2) — A payout is a closed settlement (F-23). The history shows its period, lines, balance, and the date and reference of the payment.
- **BR-7** (F-22.2) [proposed] — An open settlement is not in the history.
- **BR-8** (F-22.2) — A driver sees only their own figures (`RL-2`).

## 6. Data

- `LedgerAccount`, `LedgerEntry` of the driver.
- `CashHandover`: expected, received. The settlement is a new entity.

## 7. Interfaces

- `GET /driver/earnings` with a period, `GET /driver/settlements`, `GET /driver/settlements/{id}`

## 8. Permissions

- Driver: `RL-2`.

## 9. Settings

- `cfg.feature.driver_earnings`, `cfg.payments.commission_pct`, `cfg.payments.settlement_period`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-22/AC-1** (F-22.1) — Given a commission of 90 percent and 3 completed trips of 100 today, when the driver opens the day, then it shows 3 trips, fares of 300 and a driver's share of 30.
- **F-22/AC-2** (F-22.1) — Given a commission of 100 percent and a tip of 40, when the driver opens the day, then the earnings are 40.
- **F-22/AC-3** (F-22.1) — Given 300 collected in cash and 200 handed over, when the driver opens the screen, then the open cash is 100 and the earnings do not include it.
- **F-22/AC-4** (F-22.1) — Given a trip completed at 23:59 Damascus time, when the driver opens the next day, then the trip is not in it.
- **F-22/AC-5** (F-22.2) — Given a settlement of the last month that was closed with 70, when the driver opens the history, then it shows the period, 70 and the payment reference.
- **F-22/AC-6** (F-22.2) — Given an open settlement, when the driver opens the history, then it is not in the list.
- **F-22/AC-7** (F-22.2) — Given a settlement of another driver, when a driver requests it, then the answer is `common.not_found`.

## 11. Out of scope

- Salaries, bonuses and working hours.
- Statistics such as acceptance rate, which F-32 adds.
- Withdrawal of money by the driver.

## 12. Open questions

- `Q-07` decides what earnings, commission and settlements mean for employees.
