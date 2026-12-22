# F-18 — Wallet, electronic payment, saved cards

| Field | Value |
| --- | --- |
| ID | F-18 |
| Arabic name | المحفظة والدفع الإلكتروني والبطاقات المحفوظة |
| Release | 2 |
| Surfaces | R |
| Modules | Payments, Trips |
| Plans | 46, 47, 48, 49, 50, 51 |
| Parity basis | Row 18 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-18.1 Wallet: the rider has a balance, fills it and pays trips from it.
- F-18.2 Electronic payment: the rider pays a trip through the local payment gateway. A failed payment falls back to cash.
- F-18.3 Saved cards: the rider keeps a card as a token at the gateway and pays with it later.

## 2. Actors and preconditions

- Rider, signed in, with `cfg.feature.electronic_payment` on.
- At least one gateway is active (F-24). The double-entry ledger exists (PLAN-46).

## 3. Main flow

1. The rider chooses the payment method with the trip request: cash, wallet or gateway.
2. The driver ends the trip (T-07), and the final fare is due.
3. Wallet: the server takes the fare from the balance and performs T-08.
4. Gateway: the server charges the saved card, or the app opens the payment page of the gateway. The confirmation of the gateway leads to T-08.
5. The rider gets `ntf.payment_succeeded_rider` or `ntf.payment_failed_rider`, the driver sees the result, and the invoice names the method.

**Top-up:** the rider enters an amount, pays through the gateway, and the balance grows when the gateway confirms (`ntf.wallet_topup_rider`).

## 4. Alternate and failure flows

- The balance is lower than the fare: the app offers the gateway or cash for the whole fare.
- The gateway refuses or does not answer within `cfg.payments.gateway_timeout_s`: the trip stays in `AwaitingPayment`, and the rider tries again or pays in cash.
- The confirmation arrives after the trip was paid in cash: the late amount goes to the wallet, and staff see the case.
- The confirmation arrives twice: the second one changes nothing.
- The driver sees `ntf.payment_changed_driver` and does not collect cash for a trip that is paid.
- The rider deletes the account with a balance: the app shows the balance and two ways. The rider asks support for a refund and deletes the account afterwards, or confirms that the balance is given up.

## 5. Business rules

- **BR-1** (F-18.1) — Every movement of money is a balanced double entry. An entry is never edited. A mistake gets a reversing entry.
- **BR-2** (F-18.1) — The balance is the sum of the entries of the wallet account and never goes below zero.
- **BR-3** (F-18.1) [proposed] — A top-up lies between `cfg.payments.topup_min` and `cfg.payments.topup_max`.
- **BR-4** (F-18.1) [proposed] — The balance pays for trips and tips. It cannot be paid out in cash by a driver.
- **BR-5** (F-18.2) — One trip is charged at most once, whatever number of requests or confirmations arrive.
- **BR-6** (F-18.2) [proposed] — A confirmation counts only when its signature is valid and its amount equals the amount due.
- **BR-7** (F-18.2) — A failed electronic payment can always change to cash.
- **BR-8** (F-18.2) [proposed] — A trip is paid with one method. A split between wallet and cash is not possible.
- **BR-9** (F-18.2) [proposed] — A refund goes back to the method that paid. If the gateway cannot refund, it goes to the wallet. The rider gets `ntf.refund_issued_rider`.
- **BR-10** (F-18.3) — The system stores only the token, the brand, the last four digits and the expiry month. The card number never reaches the server.
- **BR-11** (F-18.3) [proposed] — A rider keeps at most `cfg.payments.saved_cards_max` cards and can delete each of them at any time.
- **BR-12** (F-18.1) [proposed] — A balance never blocks the account deletion for good. A balance that the rider gives up is a balanced entry from the wallet to the revenue of the company.

## 6. Data

- `Payment`: trip, method, amount, status, gateway reference.
- `LedgerAccount`, `LedgerEntry`: wallets, receivables, revenue.
- The saved card with its token is a new entity.

## 7. Interfaces

- `GET /rider/wallet`, `GET /rider/wallet/entries`, `POST /rider/wallet/top-ups` with an `Idempotency-Key`
- `POST /trips/{id}/payments` with an `Idempotency-Key`, `PATCH /trips/{id}/payment-method`
- `GET /rider/cards`, `POST /rider/cards`, `DELETE /rider/cards/{id}`
- `POST /webhooks/payments/{gateway}`
- RiderHub `PaymentStatusChanged`

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.payments.wallet.view`, `perm.payments.wallet.adjust`, `perm.payments.refund.create`, `perm.payments.ledger.view`.

## 9. Settings

- `cfg.feature.electronic_payment`, `cfg.payments.gateway_timeout_s`, `cfg.payments.topup_min`, `cfg.payments.topup_max`, `cfg.payments.saved_cards_max`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-18/AC-1** (F-18.1) — Given a balance of 500 and a wallet trip with a final fare of 380, when the driver ends the trip, then the balance is 120 and the trip is in `Completed`.
- **F-18/AC-2** (F-18.1) — Given a balance of 300 and a final fare of 380, when the trip ends, then nothing is taken and the app offers the gateway or cash.
- **F-18/AC-3** (F-18.1) — Given any 1,000 wallet movements, when the ledger is checked, then debits equal credits and each balance equals the sum of its entries.
- **F-18/AC-4** (F-18.1) — Given the wallet of another rider, when a rider requests its entries, then the answer is `common.not_found`.
- **F-18/AC-5** (F-18.2) — Given a gateway trip, when the gateway confirms 380 with a valid signature, then the trip is in `Completed` and both parties are notified.
- **F-18/AC-6** (F-18.2) — Given the gateway sends the same confirmation 3 times, when all have arrived, then one payment of 380 exists.
- **F-18/AC-7** (F-18.2) — Given a gateway that gives no answer for 120 seconds, when the rider chooses cash, then the driver confirms the cash and the trip is completed.
- **F-18/AC-8** (F-18.2) — Given a confirmation with a wrong signature, when it arrives, then the trip stays in `AwaitingPayment` and the attempt is logged.
- **F-18/AC-9** (F-18.3) — Given a card that was saved in an earlier payment, when the rider pays a trip with it, then the card number is not asked again.
- **F-18/AC-10** (F-18.3) — Given a rider with 5 saved cards, when they save another one, then it is refused with a message about the limit.
- **F-18/AC-11** (F-18.3) — Given a full copy of the database and the logs, when they are searched for a test card number, then it is not found.
- **F-18/AC-12** (F-18.1) — Given a balance of 20, when the rider deletes the account and confirms that the balance is given up, then the account is anonymised and the wallet is at 0.

## 11. Out of scope

- Transfers between riders, and paying out a balance.
- More than one gateway at launch. The interface accepts more.
- Gift cards, which F-21 adds as another way to fill the wallet.

## 12. Open questions

- `Q-24` names the gateway. `Q-46` decides the limits of the wallet and the target of a refund.
