# F-20 — Coupons and promotions

| Field | Value |
| --- | --- |
| ID | F-20 |
| Arabic name | الكوبونات والعروض |
| Release | 2 |
| Surfaces | R, A |
| Modules | Payments, Catalog |
| Plans | 53 |
| Parity basis | Row 20 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-20.1 Coupons: staff create a code with a value and conditions, and a rider uses it for a trip.
- F-20.2 Promotions: staff define a discount that applies by itself to every trip that meets its conditions.

## 2. Actors and preconditions

- Staff with `perm.payments.coupon.manage`. Rider, signed in.
- `cfg.feature.coupons` is on.

## 3. Main flow

1. Staff create a coupon or a promotion with its value, conditions, period and approval reference.
2. Staff activate it. For a coupon they can send `ntf.coupon_available_rider`.
3. The rider types the code before the request. The app shows the estimate with the discount.
4. T-01 reserves the coupon for the trip. T-07 calculates the discount on the final fare.
5. T-08 marks the coupon as used. The invoice shows the fare, the discount and the total.

## 4. Alternate and failure flows

- Unknown, expired or used code: the app says which of the three it is, and the request continues without a discount.
- The trip is cancelled or finds no driver: the coupon is free again.
- Staff stop a coupon: trips that already reserved it keep it.
- The final fare is below the minimum of the coupon: no discount, and the coupon is free again.

## 5. Business rules

- **BR-1** (F-20.1) — A coupon has a code, a value, conditions, a validity period and an approval reference.
- **BR-2** (F-20.1) [proposed] — The value is a percentage with a highest amount, or a fixed amount.
- **BR-3** (F-20.1) [proposed] — The conditions are: minimum fare, service types, zones, first trip only, total number of uses, and uses per rider.
- **BR-4** (F-20.1) [proposed] — A trip takes at most `cfg.payments.coupons_per_trip` coupon.
- **BR-5** (F-20.1) [proposed] — A discount never makes the total negative. The company carries the discount, and the driver's share is calculated on the fare before it.
- **BR-6** (F-20.2) [proposed] — A promotion is a coupon without a code. It applies when all its conditions are met.
- **BR-7** (F-20.2) [proposed] — A trip that meets several promotions gets the one with the highest discount. A coupon that the rider typed replaces a promotion.
- **BR-8** (F-20.2) — A coupon or promotion cannot be activated without an approval reference (C-08).
- **BR-9** (F-20.2) [proposed] — Only riders who accept promotional messages get them. The rider can change this in the profile.

## 6. Data

- `Coupon`: code, value, conditions, validity, approval reference.
- `Trip`, `Payment`: the discount is a separate amount beside the final fare.

## 7. Interfaces

- `POST /catalog/estimates` with a code, `POST /trips` with a code
- `/admin/coupons`, `/admin/promotions`

## 8. Permissions

- Staff: `perm.payments.coupon.view`, `perm.payments.coupon.manage`.
- Rider: `RL-1`. A rider sees only codes that they type or receive.

## 9. Settings

- `cfg.feature.coupons`, `cfg.payments.coupons_per_trip`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-20/AC-1** (F-20.1) — Given a coupon of 10 percent with a highest amount of 30 and a final fare of 380, when the trip is completed, then the discount is 30 and the total is 350.
- **F-20/AC-2** (F-20.1) — Given a coupon that ended yesterday, when the rider types it, then the app says that it has expired and the estimate has no discount.
- **F-20/AC-3** (F-20.1) — Given a coupon with one use per rider that was used, when the same rider types it again, then it is refused.
- **F-20/AC-4** (F-20.1) — Given a trip with a reserved coupon, when the trip ends in `NoDriverFound`, then the rider can use the coupon for the next trip.
- **F-20/AC-5** (F-20.1) — Given a coupon with 100 uses in total and 99 used, when two riders request with it at the same moment, then one gets the discount and the other is told that it is used up.
- **F-20/AC-6** (F-20.2) — Given an active promotion for one service type, when a rider asks for estimates, then only this type shows the discount, without a code.
- **F-20/AC-7** (F-20.2) — Given a promotion without an approval reference, when staff activate it, then the activation is refused and the field is marked.
- **F-20/AC-8** (F-20.2) — Given two promotions of 20 and 30 that both apply, when the trip is completed, then the discount is 30.
- **F-20/AC-9** (F-20.2) — Given a rider who switched promotional messages off, when staff send a coupon to all riders, then this rider gets no message.

## 11. Out of scope

- Points, levels and rewards for inviting friends.
- Gift cards, which F-21 defines.

## 12. Open questions

- `Q-48` decides who carries the discount and whether promotional messages are on by default.
