# F-09 — Cash payment

| Field | Value |
| --- | --- |
| ID | F-09 |
| Arabic name | الدفع نقداً |
| Release | 1 |
| Surfaces | R, D |
| Modules | Payments, Trips |
| Plans | 16, 25, 30 |
| Parity basis | Row 9 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

At the end of the trip both apps show the final fare. The rider pays the driver in cash, the driver confirms the amount, and the trip is completed with an invoice.

## 2. Actors and preconditions

- Rider and driver of a trip in `AwaitingPayment`.
- The final fare is calculated (C-15).

## 3. Main flow

1. After T-07 both apps show the final fare with its parts, and the rider gets `ntf.trip_ended_rider`.
2. The rider pays the driver.
3. The driver taps "Cash received". The app shows the amount again and asks for confirmation.
4. The server records the payment and performs T-08.
5. The rider gets the invoice (F-10) and the rating question (F-11). The amount enters the driver's cash of the day (C-04).

## 4. Alternate and failure flows

- The rider pays less than the fare or nothing: the driver enters the received amount and a reason. The trip is completed, and staff see the missing amount.
- The driver forgets to confirm: after `cfg.trip.attention_payment_min` staff get `ntf.trip_needs_attention_staff`.
- The connection is lost: the driver app keeps the confirmation and repeats it with the same idempotency key.
- The driver's phone is lost: staff confirm the cash on behalf of the driver (`perm.trips.trip.assist`).

## 5. Business rules

- **BR-1** — The driver confirms the cash, and the rider does not. T-08 follows the confirmation.
- **BR-2** — A trip has exactly one confirmed payment.
- **BR-3** [proposed] — The amount is filled in with the final fare. The driver can lower it only with a reason, and can never raise it.
- **BR-4** [proposed] — The difference between the final fare and the received amount is recorded as uncollected. It does not block the rider or the driver.
- **BR-5** [proposed] — The invoice shows the final fare and the received amount when they differ.
- **BR-6** — A confirmed payment is never edited. [proposed] A mistake is corrected at the cash handover, with a note (C-04).
- **BR-7** — Amounts have two decimals and the currency code.
- **BR-8** [proposed] — The driver gives change from their own cash. The system does not track change.
- **BR-9** [proposed] — The reason of a lower amount is a text of 1 to 200 characters. It stands in the trip event, and in the audit log when staff confirm. No answer and no event has it. A reason that comes with the full amount is not kept.

## 6. Data

- `Payment`: trip, method, amount, status. The reason for a lower amount is a field that BUILD-PLAN does not list. [proposed] It is a field of the trip event. A payment has three amounts: what was due, what was received and what is uncollected. The module Payments stores it when it hears that the trip is completed, once for each trip, and the database refuses every change of it.
- `Trip`: final fare, payment method.

## 7. Interfaces

- `POST /trips/{id}/cash-payment` with an idempotency key
- `GET /trips/{id}`
- `TripStatusChanged` on RiderHub and DriverHub
- For staff: `IStaffTrips` confirms the cash for a driver, with a reason
- PLAN-16 built the confirmation, the payment and the round that notes a payment which nobody confirms. This completes AC-1 to AC-4 and AC-6. AC-5 has its event, and since PLAN-19 the alert for the staff who assign trips, which PLAN-31 and PLAN-32 show. PLAN-20 built the invoice at the server, with the final fare and the received amount for BR-5. Since PLAN-21 the final fare counts the measured way, and the time of a late payment begins with the arrival of the end, not with an earlier press. PLAN-30 builds the screen of the driver, and PLAN-32 the page of staff.
- **In the rider app PLAN-25 built the payment,** the first part of S-R-11, which completes AC-7. In `AwaitingPayment` the place of the trip shows «ادفع للسائق نقداً», the final fare, the estimated fare below it, and the parts that add up to the final fare. The amount up to the minimum and the rounding appear only when they are not zero. It says that the driver confirms the payment, and has no button for it (BR-1). After T-08 it shows that the trip is paid, the number of the invoice, and the received amount when that is another one (BR-5)

## 8. Permissions

- Driver: `RL-2`, only the assigned driver confirms. Rider: `RL-1`, reads the amount.
- Staff: `perm.payments.payment.view`, `perm.trips.trip.assist`.

## 9. Settings

- `cfg.trip.attention_payment_min`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-09/AC-1** — Given a trip in `AwaitingPayment` with a final fare of 380, when the driver confirms 380, then the trip is in `Completed` with a cash payment of 380.
- **F-09/AC-2** — Given a final fare of 380, when the driver enters 300 with the reason "The rider had no more cash", then the trip is completed with 300 received and 80 uncollected.
- **F-09/AC-3** — Given a final fare of 380, when the driver enters 300 without a reason, then the confirmation is refused with `common.validation_failed`.
- **F-09/AC-4** — Given a confirmation that was sent twice with one idempotency key, when both arrive, then one payment exists.
- **F-09/AC-5** — Given a trip in `AwaitingPayment` for 16 minutes, when nobody has confirmed the payment, then staff got `ntf.trip_needs_attention_staff` once.
- **F-09/AC-6** — Given the rider of the trip, when they send the confirmation themselves, then the answer is `common.permission_denied` and the trip stays in `AwaitingPayment`.
- **F-09/AC-7** — Given the rider app in English, when the trip ends, then the screen shows the final fare with the currency and the text "Pay the driver in cash".

## 11. Out of scope

- Electronic payment (F-18), tips (F-19) and coupons (F-20).
- The daily handover of the cash, which C-04 defines.

## 12. Open questions

- `Q-30` decides what happens when the rider pays less than the fare. `Q-33` confirms the help from staff. `Q-130` asks whether the reason of a lower amount is a free text or one of a list. `Q-200` asks whether the rider sees the parts of the final fare or the total alone.
