# C-08 — Fare rules with versions, effective date and approval reference

| Field | Value |
| --- | --- |
| ID | C-08 |
| Arabic name | قواعد الأجرة بإصدارات وتاريخ سريان ومرجع موافقة |
| Release | 1 |
| Surfaces | A, P |
| Modules | Catalog, Payments, Admin |
| Plans | 15, 39, 53 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the data model, the admin panel and compliance |
| Status | Proposed |

## 1. Summary

- C-08.1 Versions: a price never changes in place. Every change is a new version of the fare rule with a start date and the reference of its approval.
- C-08.2 Published prices: a published version appears on the public price page by itself.
- C-08.3 Approval of promotions (release 2): coupons and promotions carry an approval reference too.

## 2. Actors and preconditions

- `Accountant` with `perm.catalog.fare_rule.manage` prepares a version.
- `SystemAdmin` with `perm.catalog.fare_rule.publish` publishes it.
- The company has the approval in writing, with a number.

## 3. Main flow

1. The accountant copies the current version, changes the prices and enters the start date.
2. The page compares old and new prices for three sample trips.
3. The administrator checks the version, enters the approval reference and publishes it.
4. The price page shows the new version with its start date.
5. From the start date on, new estimates use the new version.

## 4. Alternate and failure flows

- No approval reference: the publication is refused.
- The start date is in the past: the publication is refused.
- A published version turns out to be wrong before its start: the administrator withdraws it with a reason.
- A version in force is wrong: a new version corrects it. Trips that used the old one keep it.
- Another published version of the same series starts at the same moment, or the zone overlaps another one that carries the same service type: the publication is refused.

## 5. Business rules

- **BR-1** (C-08.1) — A version has flag-fall, price per kilometre, price per minute, minimum, rounding, effective date and approval reference, for one service type and one zone or for all zones. All versions for the same type and the same zone are a series.
- **BR-2** (C-08.1) — A published version is never edited or deleted. [proposed] It gets the next number of its series at the publication, and keeps it also after a withdrawal.
- **BR-3** (C-08.1) — No version can be published without an approval reference.
- **BR-4** (C-08.1) [proposed] — The start lies in the future at the time of publication. It is a day and a time in Damascus, to the minute.
- **BR-5** (C-08.1) [proposed] — At one time, one version per service type and zone is in force. A new version ends the older one at its start. A withdrawn version never counts, so the older one goes on.
- **BR-6** (C-08.1) [proposed] — The person who prepares a version and the person who publishes it can be the same only if they hold both permissions. The audit log names both steps.
- **BR-7** (C-08.1) — A trip keeps the version that T-01 fixed, for the estimate and for the final fare.
- **BR-8** (C-08.2) — The price page shows the versions that are in force and the published ones that start later, and nothing else.
- **BR-9** (C-08.3) — A coupon or a promotion needs an approval reference before it is active (F-20).

## 6. Data

- `FareRule`: service type, zone, prices, minimum, rounding, effective date, approval reference. The state (draft, published, withdrawn) is a field that BUILD-PLAN does not list. The number, the currency, and the moments of the publication and of the withdrawal with its reason are others. PLAN-15 built the table with one row for each version.
- `Coupon`: approval reference.

## 7. Interfaces

- `/admin/fare-rules`, `/admin/fare-rules/{id}`, and the pages `/publish` and `/withdraw` of a version
- `IFareRules` gives the price page the versions in force and the published ones that start later
- `GET /public/prices`

## 8. Permissions

- `perm.catalog.service_type.view`, `perm.catalog.fare_rule.manage`, `perm.catalog.fare_rule.publish`
- `perm.payments.coupon.manage` for promotions in release 2

## 9. Settings

- `cfg.fare.currency`, `cfg.fare.rounding_unit`

## 10. Acceptance criteria

C-08.3 arrives with the coupons in release 2. Its criteria, the last three, are checked at PLAN-59 and not at PLAN-45.

- **C-08/AC-1** (C-08.1) — Given a draft with an approval reference and a start date of tomorrow, when the administrator publishes it, then it is published and today's estimates still use the old version.
- **C-08/AC-2** (C-08.1) — Given a draft without an approval reference, when it is published, then it is refused and the field is marked.
- **C-08/AC-3** (C-08.1) — Given a trip that was requested one minute before a new version starts, when it ends after the start, then its final fare uses the old version.
- **C-08/AC-4** (C-08.1) — Given a published version, when someone sends a change of its price per kilometre, then it is refused and the version is unchanged.
- **C-08/AC-5** (C-08.1) — Given an accountant with the permission to prepare only, when they publish, then it is refused.
- **C-08/AC-6** (C-08.2) — Given a version that was just published, when a visitor opens the price page, then the version is there with its start date.
- **C-08/AC-7** (C-08.2) — Given a published version that was withdrawn before its start, when the price page is opened, then the version is no longer on it.
- **C-08/AC-8** (C-08.2) — Given a draft, when the public interface is called, then the answer does not contain the draft.
- **C-08/AC-9** (C-08.3) — Given a coupon without an approval reference, when staff activate it, then it is refused.
- **C-08/AC-10** (C-08.3) — Given a coupon with an approval reference, when an auditor opens it, then the reference is shown.
- **C-08/AC-11** (C-08.3) — Given an active coupon, when staff remove its approval reference, then the change is refused.

PLAN-15 built C-08.1. PLAN-16 completed AC-3: a trip keeps the version of its request, and its final fare uses that one. Since PLAN-21 the final fare counts the measured distance with the same version (C-15). AC-6 to AC-8 are the price page of PLAN-39.

## 11. Out of scope

- Prices that change by themselves with the demand.
- Sending the request for approval to an outside body.

## 12. Open questions

- `Q-05` decides currency and rounding. `Q-06` decides whether zones or times of day have their own prices. `Q-115` asks whether a version must be published some time before its start, and `Q-119` what happens to the prices when the code of the currency changes.
