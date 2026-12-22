# F-23 — Revenue and commission settings; driver settlements

| Field | Value |
| --- | --- |
| ID | F-23 |
| Arabic name | إعدادات الإيراد والعمولة، وتسويات السائقين |
| Release | 2 |
| Surfaces | A |
| Modules | Payments, Admin |
| Plans | 55, 56 |
| Parity basis | Row 23 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-23.1 Revenue and commission settings: staff set the company's share of the fare per service type.
- F-23.2 Settlements: staff close the account of a driver for a period and record the payment by hand.

The drivers are employees. By default the whole fare is revenue of the company, and the driver's account holds collected cash, handovers, tips and corrections.

## 2. Actors and preconditions

- Staff with `perm.payments.commission.manage` or `perm.payments.settlement.manage`.
- The ledger exists (PLAN-46), and cash handovers are recorded (C-04).

## 3. Main flow

**Settlement**

1. The accountant opens a settlement session for a period and chooses the drivers.
2. The system calculates for each driver: shares and tips in favour of the driver, open cash in favour of the company, and the balance.
3. The accountant checks the lines and enters corrections with a note.
4. The accountant pays or receives the balance outside the system and enters the date and the reference.
5. The accountant closes the settlement. The driver gets `ntf.settlement_closed_driver`.

## 4. Alternate and failure flows

- The driver has cash that was not handed over: the page warns, and the open cash is part of the balance.
- A trip of the period is still open: it moves to the next settlement.
- A mistake is found after closing: the correction is an entry in the next settlement. The closed one does not change.
- Two people close the same settlement: the second one gets `common.version_conflict`.

## 5. Business rules

- **BR-1** (F-23.1) [proposed] — `cfg.payments.commission_pct` is the company's share of the final fare, per service type, from 0 to 100. The default is 100.
- **BR-2** (F-23.1) [proposed] — A new percentage applies to trips that are requested after the change.
- **BR-3** (F-23.1) — Each completed trip writes balanced entries: cash or electronic payment, revenue of the company, share of the driver.
- **BR-4** (F-23.1) — The share is written for cash trips as well. For a cash trip the driver owes the company the collected cash.
- **BR-5** (F-23.2) — A settlement is a manual record. The system pays nobody.
- **BR-6** (F-23.2) [proposed] — The normal period is `cfg.payments.settlement_period`. Periods of one driver never overlap.
- **BR-7** (F-23.2) — A closed settlement and its entries are never edited.
- **BR-8** (F-23.2) [proposed] — A driver who leaves the company gets a last settlement before the account is closed.
- **BR-9** (F-23.2) — The settlement list and each settlement can be exported to CSV.

## 6. Data

- `LedgerAccount`: receivable of the driver, revenue of the company. `LedgerEntry`.
- `CashHandover`: expected, received, variance. The settlement is a new entity.

## 7. Interfaces

- `/admin/finance/commission`, `/admin/finance/settlements`, with the CSV export

## 8. Permissions

- `perm.payments.commission.manage`, `perm.payments.settlement.view`, `perm.payments.settlement.manage`, `perm.payments.ledger.view`

## 9. Settings

- `cfg.payments.commission_pct`, `cfg.payments.settlement_period`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-23/AC-1** (F-23.1) — Given a commission of 90 percent, when a cash trip of 380 is completed, then the revenue of the company grows by 342 and the share of the driver by 38.
- **F-23/AC-2** (F-23.1) — Given the default of 100 percent, when a trip of 380 is completed, then the revenue grows by 380 and the share of the driver is 0.
- **F-23/AC-3** (F-23.1) — Given a trip that was requested under 90 percent, when the percentage changes to 80 before it ends, then the trip still uses 90.
- **F-23/AC-4** (F-23.1) — Given a supervisor without the permission, when they send a new percentage, then it is refused and nothing changes.
- **F-23/AC-5** (F-23.2) — Given a share of 38, tips of 40 and open cash of 8, when the accountant opens the settlement, then the balance is 70 in favour of the driver.
- **F-23/AC-6** (F-23.2) — Given a closed settlement, when an accountant tries to edit a line, then it is refused and the page offers a correction in the next one.
- **F-23/AC-7** (F-23.2) — Given a settlement for one month, when a second one with an overlapping period is opened for the same driver, then it is refused.
- **F-23/AC-8** (F-23.2) — Given 20 closed settlements, when the accountant exports the list, then the CSV has 20 rows whose balances equal the ledger.

## 11. Out of scope

- Automatic bank transfers to drivers.
- Salaries.

## 12. Open questions

- `Q-07` decides the company's share, the period, and whether drivers get a share at all.
