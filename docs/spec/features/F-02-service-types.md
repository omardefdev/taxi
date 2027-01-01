# F-02 — Multiple service types with vehicle capacity

| Field | Value |
| --- | --- |
| ID | F-02 |
| Arabic name | أنواع خدمة متعددة مع سعة المركبة |
| Release | 1 |
| Surfaces | R |
| Modules | Catalog |
| Plans | 14, 24 |
| Parity basis | Row 2 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The rider chooses among the service types that the company offers at the pickup point. Each type shows its name, how many passengers it takes, and the estimated fare.

## 2. Actors and preconditions

- Rider: signed in, with a pickup point and a destination set.
- At least one service type is active and has a fare rule in force (F-15).

## 3. Main flow

1. The rider confirms the pickup point and the destination.
2. The app asks for the service types that are available at the pickup point, with the estimate of each (F-04).
3. The app lists them in the order that staff defined. The first one is selected.
4. The rider selects a type and continues to the request (F-05).

## 4. Alternate and failure flows

- No type is available at the pickup point: the app says that the service does not cover this point and lets the rider move it.
- A type is switched off while the list is open: the request is refused with `catalog.service_type_unavailable`, and the list is loaded again.
- The estimate of one type fails: that type is not listed.

## 5. Business rules

- **BR-1** — A service type has an Arabic name, an English name, a capacity, an order and an active flag.
- **BR-2** — Only active types are listed, in ascending order.
- **BR-3** [proposed] — A type is available at a point when a fare rule in force covers the zone of the point (F-04).
- **BR-4** [proposed] — The capacity is the number of passengers without the driver, and is shown beside the name. It lies between 1 and 60.
- **BR-5** [proposed] — The app does not ask for the number of passengers. The rider chooses a type that fits them.
- **BR-6** — A service type has no parcel behaviour. A type that the company names "delivery" works like every other type.
- **BR-7** [proposed] — A trip keeps the service type and capacity it was requested with, even if staff edit the type later.

## 6. Data

- `ServiceType`: name in Arabic and English, capacity, order, active. The dispatch mode is a field of the type too (C-02).
- PLAN-14 built the record. Other modules ask for one type or for the active ones in their order. PLAN-15 added the fare rule and the path of section 7. PLAN-16 refuses a type that was switched off since, which completes AC-5, and copies the names, the capacity and the mode to the trip for BR-7. PLAN-24 built the list of the rider app in the sheet of the main map (S-R-07), which completes AC-1, AC-4 and AC-5 on the screen: the order of staff with the first one selected, the capacity beside the name, the name in the language of the app, and the list that is loaded again after a type was switched off. AC-2, AC-3 and AC-6 hold at the server.
- `Vehicle`: service type.
- `FareRule`: service type, zone, effective date.

## 7. Interfaces

- `POST /catalog/estimates` with the pickup point and the destination in its body. It returns the available types in their order, each with its name, its capacity and its estimate (F-04). No other path lists the types, so the two never differ.

## 8. Permissions

- Every signed-in rider can read the list. Staff manage the types with `perm.catalog.service_type.manage` (F-15).

## 9. Settings

- None. The types are records and not settings.

## 10. Acceptance criteria

- **F-02/AC-1** — Given two active types with the orders 1 and 2 and capacities 4 and 7, when the rider confirms both points, then the app lists both in that order with "4" and "7" passengers.
- **F-02/AC-2** — Given a third type that is not active, when the list is loaded, then the third type is not in it.
- **F-02/AC-3** — Given a type whose fare rule starts tomorrow and has no older version, when the list is loaded today, then the type is not in it.
- **F-02/AC-4** — Given the app is in Arabic, when the list is shown, then each type has its Arabic name, and after a change to English it has its English name.
- **F-02/AC-5** — Given a type that staff switched off after the list was shown, when the rider requests a trip with it, then no trip is created and the answer is `catalog.service_type_unavailable`.
- **F-02/AC-6** — Given a request without a session, when it asks for the service types, then the answer is `identity.session_expired`.

## 11. Out of scope

- Parcel delivery as a separate flow.
- Paid and free options inside a service type, which F-27 adds.

## 12. Open questions

- `Q-12` confirms that there is no parcel flow. `Q-29` covers points outside the service area.
