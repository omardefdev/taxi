# PLAN-14 — Final report

## 1. Summary

1. The panel has its first lists and forms: service types, vehicle types, vehicles, zones, and the company's own places.
2. A zone is drawn on the map of the panel, or typed as corners. The server alone decides whether its border is right, and says where it crosses itself.
3. A place in the active zones is the service area, and the first view of every map follows them. Six interfaces give all of it to later plans.
4. 212 new tests under each of two cultures, and a trial in a browser that draws in Arabic and in English.
5. **Gate G0 is open.** This plan started on the word of the owner (D-259) and changed no condition of the gate.

## 2. What exists

| What | Content |
| --- | --- |
| Records | `catalog.service_types`, `vehicle_types`, `vehicles` and `zones`: three migrations, four tables, no old table changed. Every change has the lock of the catalog, a row version and an entry in the audit log |
| Interfaces | `src/Taxi.Shared/Catalog/`: `IServiceTypes`, `IVehicleTypes`, `IVehicles`, `IZones`, `IServiceArea`, `ICatalogUse`. `GeoPolygon`, `ListPage` and `PageRequest` beside them |
| Settings and codes | `cfg.admin.page_size` and `cfg.maps.service_area_required`. Six codes of PLAN-14 section 3.8 |
| Pages | `/admin/service-types`, `/admin/vehicle-types`, `/admin/vehicles`, `/admin/zones`, `/admin/places`: 20 pages and 18 forms. The home page links to those that a person may open |
| The map | Two abilities. `Areas`: polygons with a name and one of three looks. `Draw`: one polygon that a person changes with the mouse, the keyboard, the buttons or the field |
| Tests | Server: 1,302 under each culture, 212 more than before. Of the 240 without a server, four new classes hold the borders, the names, the plates and the words. New classes with the database: the polygon, the four records, the use by others, the service area. New classes of the pages: one for each kind, one for what all kinds share, one for the text of the corners, one for the log |
| Trial | `tools/browser_records.py`, a part of `tools/browser_trial.py` |
| Documents | Guide, conventions 5, 9, 14 and 16, glossary, settings, screens, F-15, F-02, F-03, C-02, C-03, R-19. D-259 to D-282, Q-108 to Q-113 |

No package, no library and no image is new.

## 3. Acceptance criteria of PLAN-14

| ID | Result | Evidence |
| --- | --- | --- |
| AC-14-a | Pass | Progress log, P-0 |
| AC-14-b | Pass | `3ae696c`. The read-only files have no difference to it |
| AC-14-c | Pass | D-259, and section 6 of `reports/gate-g0.md`. Its three conditions still say `Not proven` |
| AC-14-d | Pass | Progress log, P-2 |
| AC-14-e | Pass | `Database/PolygonTests` |
| AC-14-f | Pass | `ServiceTypeTests`, `ServiceTypePageTests` |
| AC-14-g | Pass | `VehicleTests`, `VehiclePageTests` |
| AC-14-h | Pass | `ZoneBorderTests`, `ZoneTests`. A side has one more limit, section 8 |
| AC-14-i | Pass | `ServiceAreaTests`, `MapPageTests` |
| AC-14-j | Pass | `RecordUseTests`, with a played module |
| AC-14-k | Pass | `RecordUseTests`: each pair of changes 30 times, and a wait that is seen in `pg_locks`. Three tests fail without the lock |
| AC-14-l | Pass | `ZoneTests` and the tests of each record. The largest entry has at most 30,000 signs of 65,536 bytes |
| AC-14-m, AC-14-n | Pass | `ServiceTypePageTests`, `VehiclePageTests`, `ZonePageTests`, `PlacePageTests`, `RecordPageTests` |
| AC-14-o | Pass | `RecordPageTests`, ARCH-11 and ARCH-12 |
| AC-14-p | Pass | `MapPageTests`, `ServiceTypePageTests`. That the drawing works is no test: AC-14-t |
| AC-14-q | Pass | `ZonePageTests` |
| AC-14-r | Pass | `PlacePageTests` |
| AC-14-s | Pass | `PanelBaseTests`, and the tests of the pages in both languages |
| AC-14-t | Pass, by a trial and by no test | Section 10 |
| AC-14-u | Pass | `RecordLeakTests` |
| AC-14-v | Pass | No difference to `main` in `api/`, `apps/`, `packages/`, `deploy/`, `maps/` and `.github/`, nor in the permissions and roles. Stage `deploy` |
| AC-14-w | Pass | `tools/db.py check` in the stage `server` |
| AC-14-x | Pass | 24 of 24, job `spec` |
| AC-14-y | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

## 4. Criteria of F-15 and F-02

| Criterion | State |
| --- | --- |
| F-15/AC-1 | The type is built. The fare rule comes with PLAN-15, the list of the rider with PLAN-24 |
| F-15/AC-2 | Built, and tested on the page |
| F-15/AC-3 | Built for a type that a vehicle has. PLAN-16 says that a trip uses one |
| F-15/AC-4, AC-5, AC-6 | PLAN-15 |
| F-15/AC-7 | Built. A test types the six corners, and the trial draws them |
| F-15/AC-8 | Built. A test finds the place in the page, and the trial finds the mark on the map |
| F-15/AC-9 | PLAN-15. The page names every overlap already |
| F-15/AC-10, AC-11, AC-12 | Built, and tested on the pages |
| F-02/AC-1, AC-2 | The active types in their order are built. The list of the app comes with PLAN-24 |
| F-02/AC-3 | PLAN-15 |
| F-02/AC-4 | Both names are built. PLAN-24 shows them |
| F-02/AC-5 | PLAN-16 |
| F-02/AC-6 | PLAN-24, with the path of the rider |

## 5. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/17>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

| Run | Commit | Result |
| --- | --- | --- |
| [51777855831](https://github.com/omardefdev/taxi/actions/runs/51777855831), request | `6914250` | **Green:** `spec` 6 s, `server` 9:05 under `ar-SA` and 5:22 under `en-US`, `apps` 4:49, `secrets` 6 s, `deploy` 5:09 |

No job took more than 12 minutes. On this computer `python tools/ci.py all` took 6:46: `server` 146 s for both cultures, `apps` 102 s, `deploy` 157 s.

## 6. Choices of PLAN-14 section 7

| Choice | Taken |
| --- | --- |
| 1, 2 | D-262 own code with whole numbers finds a crossing. D-263 the corners stay in their order and direction, and are one value of an entry |
| 3, 4 | D-265 one lock of the database that ends with its transaction. D-266 what counts as the same name and the same plate |
| 5, 6 | D-267 twelve colours in the code. D-268 the six interfaces. D-269 three kinds of use |
| 7 | D-270 the middle of the zones by their size, the zoom of the configuration, 30 seconds |
| 8, 9 | D-271 the list, D-272 the form, D-273 the words after a change stand in the address |
| 10, 11 | D-276 corners are marks of the page and areas are layers. D-278 the map of the places shows the rows of its page |
| 12, 13 | D-279 one seam, `IFareRulesInForce`. D-282 the new parts of the trial do not run against an environment |
| 14, 15 | D-261 a side is at most 50 km long. D-281 the names of `08-screens.md` |
| 16, 17 | D-280 three migrations. D-277 a page marks its own form that it shows again |

Beside them: D-260 the mode is a field of the type, D-264 a point lies in a zone up to 1 cm beside its border, D-274 one of several permissions opens a page, D-275 the links of the home page.

## 7. The decision of the owner, and the gate

D-259 holds his words of PLAN-14 section 3.1 and his status: wave 1 starts while gate G0 is open. The three conditions stand as before, each `Not proven`: `test-environment`, `driver-location` and `review`. Until a host and a phone exist, these stay unproven: a release on a host, the location of a phone in the background, the panel through a public name, and the new pages at an environment.

## 8. Where this plan left PLAN-14 section 3, and why

- **One more limit of a border (3.3).** A side is at most 50 km long. P-2 measured that the side of the database and the side on the map lie 39 m apart there, and 4 km on 500 km. Section 7 item 14 allows the change.
- **A point beside a zone (3.3).** `ST_Covers` loses points on a side that two zones share. The question takes 1 cm beside the border as inside, so the promise of section 3.3 holds.
- Nothing else. No conflict between the sources was left to settle, except the one that the plan names itself: D-277 widens D-223.

## 9. The first try

| Tool | What it really did |
| --- | --- |
| PostGIS 3.7 | Takes a border that crosses itself and answers for it. An overlap of 200 large zones takes 0.3 s with `ST_Relate`, and 33 s when `ST_Intersects` goes first |
| Entity Framework 10 | A type of our own on `geography (polygon, 4326)`, equal after a read, under both cultures |
| MapLibre 6.23 | 500 corners as marks of the page stay smooth. A click on a mark does not give it the focus, so the script does |
| The tool of ARCH-4 | Tells two type parameters apart by their name alone. A class and its interface with one name looked like a break of the rule |

No fact of PLAN-14 section 2 was wrong. Two were not enough: `ST_Covers` for a shared side, and the members of NetTopologySuite, which nothing needed.

Two things came to light late, in the first full run after the pages: the break above, and that two runs of the server tests in a row used every port that Windows has for connections. The test servers start fewer workers now, except where the delivery of events is tested. Two runs in a row use 11,740 of the 16,384 ports, so a later plan with many new tests that start a server has to look at this again.

## 10. The trial in a browser, which is no test

Chrome 159 on this computer, with the map of Syria: 98 s, 882 requests to this server and to the map service, no breach of the content policy. The agent looked at every picture.

| Drawn or done, in Arabic and in English | Refused, in Arabic and in English |
| --- | --- |
| A zone with six clicks, a dragged corner, a corner in the middle of a side, a removed corner. Opened again with the same corners | A border that crosses itself: first the hint, then the server. Both marks stand at the crossing |
| A service type, a vehicle type, a vehicle | A capacity of 99, and a vehicle with 3 seats for a type of 4 |
| A place that was picked, saved, changed and removed | |
| A zone of three typed corners, while no script runs | |

## 11. New questions

| Question | Owner, before |
| --- | --- |
| Q-108: which distinguishing mark does the regulation want, and may a vehicle work without one | Authority, PLAN-33 |
| Q-109: do the twelve colours fit | Team, PLAN-25 |
| Q-110: is a very small overlap of two zones an overlap | Team, PLAN-15 |
| Q-111: what happens to the driver of a vehicle that is switched off | Team, PLAN-33 |
| Q-112: who draws the first zones, and is an import needed | Team, PLAN-44 |
| Q-113: do the questions about zones need a memory under load | Team, PLAN-43 |

## 12. What is on the computer now

| What | How it goes |
| --- | --- |
| 39 pictures of the trial in `build/browser_trial/`, 12 MB, which git ignores | Delete the folder |
| The store of Docker for builds, which grew with three runs of the stage `deploy`. It also holds what other projects of the owner built | `docker builder prune` |

Nothing that the plan started still runs, and nothing was installed. The images of its own runs, the scratch copies, the profile of the browser and the database of P-2 are gone. The map services are stopped, as they were found. What earlier plans left is as it was: the pictures and test apps under `build/`, six images `taxi/…:38d8c99…` and two networks `taxi-stage-environment-…`.

## 13. What a later plan must know

- **PLAN-15:** put the fare rules behind `IFareRulesInForce`, and the page of the types changes its words by itself. `IZones.ListCoveringAsync` gives the zones of a point, several where they overlap, the oldest first. `GeoPolygons.Overlap` is the question for F-15 BR-7, to be asked inside the lock. A rule that names a zone or a type makes it used: say so where the catalog asks itself, and in the words of the refusal.
- **PLAN-16:** `IServiceArea.IsServedAsync` for the start of a trip, with the code `catalog.outside_service_area` that this plan did not declare. A trip copies the names, the capacity and the mode. The module implements `ICatalogUse` for a type, a vehicle and a zone that it keeps.
- **PLAN-18:** the mode of a type is in `ServiceTypeInfo`.
- **PLAN-24:** `IServiceTypes.ListActiveAsync` has the order. A type without a fare rule does not belong into the list.
- **PLAN-31:** `RecordPages` and the shared views are the pattern. `HomeLinks` is replaced by the menu.
- **PLAN-33:** `IVehicles.FindAsync` and `ListByPlateAsync`. A driver who keeps a vehicle needs `ICatalogUse`.
- **PLAN-41:** 18 forms with a token each, and `FormShownAgain`, the one way to the policy of a map at 400 and 409.
- **PLAN-43:** every question about a zone goes to the database, with an index. The page of the zones asks for all of them.

## 14. Readiness

**PLAN-15 can start.** Before it: Q-05, Q-06 and Q-110. The first two belong to the company.

Then PLAN-16: Q-02, Q-03, Q-04, Q-33. PLAN-17: Q-18, Q-59, Q-85, Q-89. PLAN-18: Q-27, Q-28. PLAN-19: Q-20. PLAN-20: Q-08, Q-32. PLAN-25: Q-36, Q-109. PLAN-33: Q-62, Q-108, Q-111. PLAN-43: Q-113. PLAN-44: Q-112 beside the ones it had.

Q-12, Q-29 and Q-37 stay open. This plan built their defaults: a type has any name and no flow for parcels, a trip starts in an active zone, and a vehicle does not say who drives it, so several drivers can share it. An answer of the company can change each of them.

## 15. Timing

Start 2026-12-25 12:24 Damascus time. This file: 14:37 on the same day. No time was spent waiting for the owner. The run above used 25 minutes of the pipeline, or 29 with each job rounded up. The whole number is in the answer to the owner.
