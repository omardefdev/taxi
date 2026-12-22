# F-21 — Gift cards; batch creation with CSV export

| Field | Value |
| --- | --- |
| ID | F-21 |
| Arabic name | بطاقات الهدايا، وإنشاؤها دفعةً مع تصدير CSV |
| Release | 2 |
| Surfaces | R, A |
| Modules | Payments |
| Plans | 54 |
| Parity basis | Row 21 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-21.1 Gift cards: staff create a card with a code and a value, and a rider adds the value to the wallet.
- F-21.2 Batch creation: staff create many cards at once and export their codes as a CSV file.

## 2. Actors and preconditions

- Staff with `perm.payments.gift_card.manage`, and `perm.payments.gift_card.export` for the file.
- Rider with a wallet (F-18). `cfg.feature.gift_cards` is on.

## 3. Main flow

1. Staff create one card, or a batch with a number of cards, a value and a validity.
2. For a batch, staff export the CSV file with codes, values and validity.
3. The company gives or sells the cards outside the system.
4. The rider types the code in the wallet, and the whole value is added to the balance.

## 4. Alternate and failure flows

- Unknown code: a general message. After `cfg.payments.gift_attempts_per_h` wrong codes the rider waits.
- Used, cancelled or expired card: the app says which one it is.
- Staff cancel a card that was not used: it can no longer be used. A used card cannot be cancelled.
- The creation of a batch fails in the middle: no card of the batch exists.

## 5. Business rules

- **BR-1** (F-21.1) — A gift card has a code, a value, a validity and an approval reference.
- **BR-2** (F-21.1) — A card is used once, for its whole value, and only to fill the wallet.
- **BR-3** (F-21.1) [proposed] — The code has `cfg.payments.gift_code_length` random characters without letters or digits that look alike.
- **BR-4** (F-21.1) [proposed] — The code is stored as a hash with its last four characters. The panel shows only these four.
- **BR-5** (F-21.1) [proposed] — A new card is valid for `cfg.payments.gift_validity_days` unless staff choose another period.
- **BR-6** (F-21.1) — Using a card is a balanced entry from the gift-card account to the wallet.
- **BR-7** (F-21.2) [proposed] — A batch has a name and at most `cfg.payments.gift_batch_max` cards of one value.
- **BR-8** (F-21.2) [proposed] — The full codes can be exported once, directly after the creation. Later exports show the last four characters and the state.
- **BR-9** (F-21.2) [proposed] — The creation, the export and the cancellation are written to the audit log, without the codes.

## 6. Data

- `GiftCard`: code, value, conditions, validity, approval reference.
- `LedgerEntry`: from the gift-card account to the wallet. The batch is a new entity.

## 7. Interfaces

- `POST /rider/wallet/gift-cards` with an idempotency key
- `/admin/gift-cards`, `/admin/gift-cards/batches`, with the CSV export

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.payments.gift_card.view`, `perm.payments.gift_card.manage`, `perm.payments.gift_card.export`.

## 9. Settings

- `cfg.feature.gift_cards`, `cfg.payments.gift_batch_max`, `cfg.payments.gift_code_length`, `cfg.payments.gift_validity_days`, `cfg.payments.gift_attempts_per_h`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-21/AC-1** (F-21.1) — Given an unused card of 200 and a balance of 50, when the rider types its code, then the balance is 250 and the card is used.
- **F-21/AC-2** (F-21.1) — Given a used card, when another rider types its code, then the balance does not change and the app says that the card is used.
- **F-21/AC-3** (F-21.1) — Given two riders who send the same code at the same moment, when both requests arrive, then exactly one balance grows.
- **F-21/AC-4** (F-21.1) — Given a rider with 5 wrong codes in the last hour, when they type a correct code, then the answer is `common.rate_limited`.
- **F-21/AC-5** (F-21.2) — Given a batch of 1,000 cards of 200, when an accountant creates it and exports the file, then the CSV has 1,000 rows with 1,000 different codes.
- **F-21/AC-6** (F-21.2) — Given a batch of 1,001 cards, when it is saved, then it is refused with the limit of 1,000.
- **F-21/AC-7** (F-21.2) — Given a batch whose codes were exported, when it is exported again, then the file shows only the last four characters of each code.
- **F-21/AC-8** (F-21.2) — Given a customer-service member, when they request the export by its address, then access is refused.
- **F-21/AC-9** (F-21.2) — Given the exported file, when it is opened in a spreadsheet program, then the Arabic headings are readable.

## 11. Out of scope

- Selling gift cards inside the app.
- Using a part of a card, or paying a trip directly with it.

## 12. Open questions

- `Q-49` decides the validity and how the company hands the cards out.
