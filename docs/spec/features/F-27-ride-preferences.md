# F-27 — Paid and free ride preferences

| Field | Value |
| --- | --- |
| ID | F-27 |
| Arabic name | تفضيلات الرحلة المدفوعة والمجانية |
| Release | 3 |
| Surfaces | R, A |
| Modules | Catalog, Dispatch |
| Plans | 64 |
| Parity basis | Row 27 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-27.1 Choice: the rider adds preferences to a request, some free and some with a price.
- F-27.2 Setup: staff define the preferences, their price and the service types that offer them.

## 2. Actors and preconditions

- Rider with a chosen service type. Staff with `perm.catalog.preference.manage`.
- `cfg.feature.ride_preferences` is on.

## 3. Main flow

1. Staff create a preference with both names, a kind, a price and the service types.
2. Staff mark the vehicles or drivers that can fulfil a preference that needs equipment.
3. The rider opens the preferences on the request screen and chooses some. The estimate changes at once.
4. Dispatch offers the trip only to drivers who can fulfil the chosen equipment.
5. The driver sees the preferences in the offer and during the trip. The invoice lists the paid ones.

## 4. Alternate and failure flows

- No driver nearby has the equipment: the search ends with T-04, and the app suggests a request without the preference.
- A preference is switched off before the request: the request is refused with `catalog.preference_unavailable`, and the list is loaded again.
- The driver could not fulfil a paid preference: the rider sends a complaint, and staff correct the amount.

## 5. Business rules

- **BR-1** (F-27.1) [proposed] — A trip has at most `cfg.trip.max_preferences` preferences.
- **BR-2** (F-27.1) [proposed] — The prices of the chosen preferences are added after the minimum fare and before the rounding. They are fixed with the request.
- **BR-3** (F-27.1) — The estimate, the final fare and the invoice show each paid preference as its own line.
- **BR-4** (F-27.1) [proposed] — Preferences cannot be changed after a driver accepted.
- **BR-5** (F-27.2) — A preference is free when its price is zero, and paid otherwise.
- **BR-6** (F-27.2) [proposed] — There are two kinds. "Equipment" limits the candidates to vehicles that have it. "Wish" is only shown to the driver.
- **BR-7** (F-27.2) [proposed] — The first list is: child seat (مقعد أطفال), equipment; space for large luggage (مكان لأمتعة كبيرة), equipment; help with getting in (مساعدة على الصعود), wish; quiet ride (رحلة هادئة), wish.
- **BR-8** (F-27.2) [proposed] — A price has an effective date and an approval reference, like a fare rule (C-08), and appears on the public price page.
- **BR-9** (F-27.2) [proposed] — A preference that trips used is switched off and never deleted.

## 6. Data

- The preference (names, kind, price, service types, active) and the link to vehicles are new entities.
- `Trip`: the chosen preferences with their prices.

## 7. Interfaces

- The answer of `POST /catalog/estimates` has the preferences of each type
- `POST /catalog/estimates` and `POST /trips` with the chosen preferences
- `/admin/preferences`

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.catalog.preference.manage`, `perm.catalog.vehicle.manage` for the equipment of a vehicle, `perm.catalog.fare_rule.publish` to publish a price.

## 9. Settings

- `cfg.feature.ride_preferences`, `cfg.trip.max_preferences`

## 10. Acceptance criteria

The amounts are test values in currency units.

- **F-27/AC-1** (F-27.1) — Given an estimate of 380 and a child seat with a price of 50, when the rider chooses it, then the estimate is 430 with the child seat as its own line.
- **F-27/AC-2** (F-27.1) — Given 5 nearby drivers of whom 2 have a child seat, when a trip with a child seat is requested, then only these 2 get an offer.
- **F-27/AC-3** (F-27.1) — Given 3 chosen preferences, when the rider chooses a fourth, then the app refuses it and shows the limit.
- **F-27/AC-4** (F-27.1) — Given a trip with "quiet ride", when a driver gets the offer, then the card shows this wish and the fare is unchanged.
- **F-27/AC-5** (F-27.2) — Given a supervisor, when they create a free wish for one service type, then riders see it only with this type.
- **F-27/AC-6** (F-27.2) — Given a paid preference without an approval reference, when staff publish its price, then it is refused and the field is marked.
- **F-27/AC-7** (F-27.2) — Given an accountant, when they open the preferences by their address, then access is refused.

## 11. Out of scope

- Choosing the gender, age or origin of a driver.
- Prices that depend on the distance.

## 12. Open questions

- `Q-11` decides the list and the prices.
