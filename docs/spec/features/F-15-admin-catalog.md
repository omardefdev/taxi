# F-15 — Setup of services, pricing, zones and vehicle types

| Field | Value |
| --- | --- |
| ID | F-15 |
| Arabic name | إعداد الخدمات والتسعير والمناطق وأنواع المركبات |
| Release | 1 |
| Surfaces | A |
| Modules | Catalog, Admin |
| Plans | 14, 15 |
| Parity basis | Row 15 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-15.1 Service types: staff create, order and switch service types, and set their dispatch mode.
- F-15.2 Pricing: staff prepare and publish fare rules with an effective date.
- F-15.3 Zones: staff draw zones on the map.
- F-15.4 Vehicle types and vehicles: staff keep the list of vehicle types and the vehicles of the company.

## 2. Actors and preconditions

- Staff with the permissions of section 8.

## 3. Main flow

1. The supervisor draws the zones of the service area.
2. The supervisor creates a service type with both names, a capacity, an order and a dispatch mode.
3. The accountant prepares a fare rule for the type. The administrator publishes it with an effective date (C-08).
4. The supervisor adds the vehicle types and the vehicles, and gives each vehicle a service type.
5. The type appears to riders when it is active and its fare rule is in force (F-02).

## 4. Alternate and failure flows

- A zone whose border crosses itself: the map refuses it and marks the place.
- A type without a fare rule is activated: the panel warns that riders cannot see it yet.
- Two staff members edit the same record: the second save gets `common.version_conflict` with the newer values.
- A record that trips already use cannot be deleted. The panel offers to switch it off.

## 5. Business rules

- **BR-1** (F-15.1) — A service type needs an Arabic name, an English name, a capacity and an order. [proposed] The capacity lies between 1 and 60 passengers and the order between 1 and 999. A name has at most 60 signs, and no other service type has it.
- **BR-2** (F-15.1) — Each service type has its own dispatch mode, `cfg.dispatch.mode` (C-02). [proposed] It is a field of the type.
- **BR-3** (F-15.2) — A fare rule has the fields of `FareRule`. A published version is never edited. A change is a new version.
- **BR-4** (F-15.2) [proposed] — No price is negative, and the rounding unit is above zero. A price is at most 100,000,000 and the rounding unit 0.01 to 1,000,000, each with at most two decimals.
- **BR-5** (F-15.2) [proposed] — The page calculates three sample trips with the new version beside the current one before it is published: 2 km in 6 minutes, 7 km in 18 minutes and 20 km in 40 minutes. The current one is the version of the series that is in force at the start of the new one.
- **BR-6** (F-15.3) — A zone is a polygon with a name, drawn on the map. [proposed] It has 3 to 500 corners and no hole. A side is 1 metre to 50 km long, the two farthest corners are at most 500 km apart, and the area is at least 1,000 square metres. The border neither crosses nor touches itself, and it belongs to the zone. The Arabic name has 1 to 100 signs, the English one may stay empty, and at most 200 zones exist.
- **BR-7** (F-15.3) [proposed] — Two active zones that carry a fare rule of one service type may not overlap, also when their prices are equal. A zone carries a type from the publication of a version for it on. The publication, the change of a border and the switch of a zone are refused, and the refusal names the zone that is in the way. The page of the zones names every other overlap, which is allowed.
- **BR-8** (F-15.3) [proposed] — The active zones together are the service area while `cfg.maps.service_area_required` is on.
- **BR-9** (F-15.4) — A vehicle has a plate, a model, a colour, a service type and a distinguishing mark. [proposed] A plate has 1 to 20 signs. The colour is one of a list: white, black, silver, grey, yellow, red, blue, green, brown, beige, orange or gold. The mark has at most 50 signs and may stay empty.
- **BR-10** (F-15.4) [proposed] — A vehicle type is a model with its number of seats. A vehicle can only get a service type whose capacity is not above its seats. The rule also holds when the capacity of a service type goes up and when the seats of a vehicle type go down. A vehicle type has 1 to 60 seats without the one of the driver, and a name in both languages.
- **BR-11** (F-15.4) [proposed] — A plate is unique among active vehicles. Spaces and signs in it do not count. A vehicle that is switched off keeps its plate, and comes back only when no active one has it.
- **BR-12** (F-15.1) — Every change is written to the audit log with the value before and after.
- **BR-13** [proposed] — A record that something uses is not deleted. A vehicle uses its service type and its vehicle type. A version of a fare rule uses its service type and its zone, in every state. A trip uses its service type and its vehicle, also when it has ended and when its driver gave it back (AC-3). Another module says itself what it uses.

## 6. Data

- `ServiceType`, `VehicleType`, `Vehicle` and `Zone` are tables of `catalog` since PLAN-14, and `FareRule` since PLAN-15, with one row for each version. Its fields are in C-08.

## 7. Interfaces

- `/admin/service-types`, `/admin/fare-rules`, `/admin/zones`, `/admin/vehicle-types`, `/admin/vehicles`

## 8. Permissions

- `perm.catalog.service_type.view`, `perm.catalog.service_type.manage`, `perm.catalog.vehicle.manage`, `perm.catalog.zone.manage`
- `perm.catalog.fare_rule.manage` to prepare a version, `perm.catalog.fare_rule.publish` to publish it

## 9. Settings

- `cfg.dispatch.mode`, `cfg.maps.service_area_required`

## 10. Acceptance criteria

- **F-15/AC-1** (F-15.1) — Given a supervisor, when they create an active type with a capacity of 4 and a fare rule in force, then riders see it in the list with 4 passengers.
- **F-15/AC-2** (F-15.1) — Given a form without an English name, when it is saved, then nothing is created and the field is marked.
- **F-15/AC-3** (F-15.1) — Given a type that past trips use, when a supervisor deletes it, then the deletion is refused and the panel offers to switch it off.
- **F-15/AC-4** (F-15.2) — Given a published version, when an accountant opens it, then it cannot be edited and the page offers a new version.
- **F-15/AC-5** (F-15.2) — Given a new version with an effective date of tomorrow, when it is published, then estimates of today still use the old version.
- **F-15/AC-6** (F-15.2) — Given an accountant without the permission to publish, when they press publish by a direct request, then the request is refused and the version stays a draft.
- **F-15/AC-7** (F-15.3) — Given a map in the panel, when a supervisor draws a polygon with 6 points and saves it with a name, then a point inside it belongs to that zone.
- **F-15/AC-8** (F-15.3) — Given a polygon whose lines cross, when it is saved, then it is refused with a message on the map.
- **F-15/AC-9** (F-15.3) — Given two zones with different rules for one type, when they overlap, then the save is refused and names the other zone.
- **F-15/AC-10** (F-15.4) — Given a vehicle type with 4 seats, when a supervisor gives such a vehicle a service type with a capacity of 7, then the save is refused.
- **F-15/AC-11** (F-15.4) — Given an active vehicle with a plate, when another vehicle is saved with the same plate, then the save is refused.
- **F-15/AC-12** (F-15.4) — Given an auditor, when they open the vehicles, then they see the list and no button that changes it.

## 11. Out of scope

- Ride preferences, which F-27 adds.
- The import of vehicles from a file.

## 12. Open questions

- `Q-05` and `Q-06` decide the open parts of a fare rule. `Q-12` confirms that a type has no parcel flow. `Q-29` confirms the service area. `Q-114` asks whether BR-7 holds for zones with equal prices, `Q-118` which sample trips fit, and `Q-120` how the prices of a zone end.
