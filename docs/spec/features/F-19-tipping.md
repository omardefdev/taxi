# F-19 — Tipping

| Field | Value |
| --- | --- |
| ID | F-19 |
| Arabic name | الإكرامية |
| Release | 2 |
| Surfaces | R |
| Modules | Payments |
| Plans | 52 |
| Parity basis | Row 19 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

After a completed trip the rider can add a tip for the driver and pay it electronically. The tip is recorded for the driver, apart from the fare.

## 2. Actors and preconditions

- Rider of a trip in `Completed`, inside the tip window.
- `cfg.feature.tipping` is on, and the rider can pay from the wallet or through the gateway (F-18).

## 3. Main flow

1. The rating screen and the trip page offer a tip.
2. The rider chooses a suggested amount or types one, and a payment method.
3. The payment succeeds, and the server records the tip for the driver.
4. The driver gets `ntf.tip_received_driver`.

## 4. Alternate and failure flows

- The payment fails: no tip exists, and the rider can try again.
- The tip window has ended: the answer is `payments.tip_closed`, and the button is gone.
- The rider gives the tip in cash: the system does not record it, and it is not part of the cash handover.

## 5. Business rules

- **BR-1** — A tip is added after the trip and never changes the fare or the invoice total.
- **BR-2** [proposed] — A trip has at most one tip, within `cfg.payments.tip_window_h` after its completion.
- **BR-3** [proposed] — A tip is above zero and at most `cfg.payments.tip_max_pct` of the final fare.
- **BR-4** [proposed] — The suggested amounts are 5, 10 and 15 percent of the final fare, rounded like the fare.
- **BR-5** [proposed] — The driver receives `cfg.payments.tip_driver_share_pct` of the tip. The company takes no commission from it.
- **BR-6** — The tip is a balanced entry from the rider's payment to the driver's account.
- **BR-7** [proposed] — The driver sees the amount and the trip, and not a comment or a name.
- **BR-8** [proposed] — A tip is not refundable in the app. Staff can reverse it after a complaint.

## 6. Data

- `Payment`: trip, method, amount, marked as a tip.
- `LedgerEntry`: from the wallet or the gateway to the driver's account.

## 7. Interfaces

- `POST /trips/{id}/tip` with an idempotency key

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.payments.ledger.view`, and `perm.payments.refund.create` to reverse a tip.

## 9. Settings

- `cfg.feature.tipping`, `cfg.payments.tip_window_h`, `cfg.payments.tip_max_pct`, `cfg.payments.tip_driver_share_pct`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-19/AC-1** — Given a completed trip with a fare of 380 and a wallet balance of 100, when the rider adds a tip of 40, then the balance is 60 and the driver's account has 40 more.
- **F-19/AC-2** — Given a completed trip, when a tip is added, then the invoice total stays 380 and the tip is shown apart from it.
- **F-19/AC-3** — Given a trip that was completed 73 hours ago, when the rider adds a tip, then the answer is `payments.tip_closed`.
- **F-19/AC-4** — Given a fare of 380, when the rider types a tip of 381, then it is refused and the app shows the highest amount of 380.
- **F-19/AC-5** — Given a trip of another rider, when a rider adds a tip to it, then the answer is `common.not_found`.
- **F-19/AC-6** — Given the same tip request is sent twice with one idempotency key, when both arrive, then one tip exists.

## 11. Out of scope

- Tips in cash and tips before or during the trip.
- The view of tips in the driver's earnings, which F-22 defines.

## 12. Open questions

- `Q-47` confirms that the whole tip goes to the driver.
