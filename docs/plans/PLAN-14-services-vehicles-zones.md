# PLAN-14 — Service types, vehicles and zones

| | |
| --- | --- |
| Wave | 1 (The first release). Its first plan |
| Depends on | PLAN-06 (the panel), PLAN-11 (the places table) and PLAN-12 (the map of the panel). It starts from `main` after the merge of PLAN-13 (`525a74d`) |
| Unblocks | PLAN-15 (a fare rule of a service type and a zone), PLAN-16 (a trip asks for its service type and for the service area), PLAN-18 (the dispatch mode of a type), PLAN-24 (the list of the types in the rider app), PLAN-31 (the shell of the panel takes these pages) and PLAN-33 (a driver gets a vehicle) |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and a trial in a browser of that computer. No host and no phone take part |
| Written | 2026-12-25 |
| Execution prompt | `docs/plans/execution/PLAN-14-AGENT-PROMPT.md` |

## 1. Goal

Staff of the company set up what a trip is made of: the service types with their capacity, their order and their dispatch mode, the vehicle types and the vehicles, and the zones, which they draw on the map of the panel. The page of the company's own places, which PLAN-11 left to this plan, comes too. With them come the first lists and the first forms of a record in the panel, and every later page follows their pattern.

The module `Catalog` then answers what the next plans ask: which service types are active, which zone covers a point, whether a point lies in the service area, and which vehicle has how many seats.

No rider and no driver sees any of it yet. A fare rule comes with PLAN-15, the request of a trip with PLAN-16, and the driver with his vehicle with PLAN-33.

The plan starts while gate G0 is open. That is a decision of the owner, and §3.1 says what it means.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «نموذج البيانات» with `ServiceType`, `Vehicle` and `Zone`, and «لوحة الإدارة بـASP.NET Core MVC» |
| `docs/plans/ROADMAP.md` | The row of PLAN-14, the rows of PLAN-15, PLAN-16, PLAN-18, PLAN-31 and PLAN-33, and the sentence that no wave starts before its gate |
| `docs/spec/features/F-15-admin-catalog.md`, `F-02-service-types.md`, `F-03` in its part about the places table | The rules and the criteria that this plan builds. F-15.2, the fare rules, is PLAN-15 |
| `docs/spec/capabilities/C-02-dispatch-modes.md`, `C-03-employee-drivers.md`, and F-04 BR-4, F-05 BR-3, C-08 BR-1 and BR-5 | What the plans after this one ask of a type, a vehicle and a zone |
| `docs/spec/02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `08-screens.md`, `10-compliance.md`, `11-open-questions.md` | Sections 4, 5, 8, 9 and 14 of the conventions. The permissions `perm.catalog.…`. The rows `cfg.dispatch.mode`, `cfg.maps.service_area_required` and `cfg.admin.page_size`. The screens S-A-09, S-A-11, S-A-12 and S-A-14. R-19. `Q-12`, `Q-29` and `Q-37` with their defaults, and `Q-06` and `Q-27`, which stay open |
| `docs/DECISIONS.md` | D-104 to D-109 (the panel), D-199 to D-206 (the places), D-222 to D-225 (the map of the panel), D-229 (the first view) and D-258 (the record of the gate) |
| `docs/dev/README.md`, and the final reports of PLAN-06, PLAN-11, PLAN-12 and PLAN-13 | Sections 4, 5 and 7 of the guide. What each report tells this plan |
| `reports/gate-g0.md` | The three conditions of the gate, all `Not proven` |
| `src/Taxi.Modules.Catalog`, `src/Taxi.Shared/Maps/IPlaces.cs`, `src/Taxi.Shared/Primitives/GeoPoint.cs`, `src/Taxi.Persistence/GeoPoints.cs` | The module as PLAN-11 left it, and the way a place is stored |
| `src/Taxi.Modules.Admin/Api/Panel` with `map.mjs`, `PanelMap.cs` and `Views/_Map.cshtml`, `src/Taxi.Shared/Panel`, `src/Taxi.Shared/Maps/ClientMap.cs` | The pages, the map component and the first view as PLAN-06 and PLAN-12 left them |
| `tests/Taxi.IntegrationTests/Panel`, `tests/Taxi.IntegrationTests/Catalog`, `tools/browser_trial.py`, `tools/db.py`, `tools/ci.py` | The helpers of the tests, the trial in a browser, and the pipeline |
| The pages of PostGIS, of the provider of Entity Framework for PostgreSQL, and of two drawing libraries for MapLibre, read on 2026-12-25 | The facts at the end of this section |

**Facts**

- `main` equals `origin/main` at `525a74d`, the merge of PLAN-13. Its tree is clean.
- PLAN-13 built everything that an environment needs and rehearsed it on the owner's computer. The owner named no host and no phone, so `reports/gate-g0.md` gives each of the three conditions of gate G0 the word `Not proven`. Its report says that the start of wave 1 with an open gate is the owner's decision.
- The same report tells this plan: a new page under `/admin/` and a new path under `/api/v1/` need nothing at the proxy. A path beside these, a body above 1 MiB and a new limit do.
- The module `Catalog` holds the places table with its commands and its memory, and the paths of the search, of the address of a point and of the route. It has one migration. Its tables have no service type, no vehicle and no zone.
- `IPlaces` lists, adds, changes and removes a place, each with `perm.catalog.place.manage`. The table has at most 2,000 rows. PLAN-11 left the page S-A-14 to this plan (D-200, D-206).
- Every permission of this plan exists in the code and in the roles since PLAN-06: `perm.catalog.service_type.view` in all five roles; `perm.catalog.service_type.manage`, `perm.catalog.vehicle.manage` and `perm.catalog.zone.manage` in `SystemAdmin` and `OperationsSupervisor`; `perm.catalog.place.manage` in these two and in `CustomerService`. The company may build other roles.
- `cfg.dispatch.mode`, `cfg.maps.service_area_required` and `cfg.admin.page_size` are rows of the settings file. The code declares none of them. A setting in the code is global or has one value for each platform of an app, and nothing else.
- C-02 says of `ServiceType`: the dispatch mode is a field that BUILD-PLAN does not list there. The glossary has the three modes.
- The panel has the pages of the sign-in, of the setup, the home page, the map at `/admin/map` and, in `Development` alone, a trial page of the map. It has no list and no form of a record. A page reads its fields by hand, and a change ends with 303.
- The map component shows a view, markers and the line of a route, and a click fills two fields with a place. Its script is `map.mjs`, the only script of the panel. Only a page with the mark of a map may run it. PLAN-12 found that a page with a drawing needs an ability of its own in that script, and no new word in the content policy.
- The library of the map in the panel is MapLibre GL JS 6.23.1, as files of this repository.
- A `GeoPoint` is stored as `geography (point, 4326)` through a converter in `Taxi.Persistence`, and the database answers the distance between two of them. The package that joins the provider with NetTopologySuite is pinned. The database image has PostGIS 3.7.
- The server reads the address of the map service and the first view, `Maps:FirstView`, from the configuration once, when it starts. Three places use the pair: the settings that an app gets, the map component of the panel, and the headers of the panel, which need the address alone. D-229: when the zones exist, the first view is the middle of the service area.
- An audit entry may be 64 KiB large. `IOpenTrips` shows how an interface waits for a module that does not exist yet: while nobody implements it, the answer is no.
- The tests: 1,090 of the server for each culture, 516 of the apps, 172 of the tools, and 40 of the stage `deploy`. In the request of PLAN-13 the two jobs of the server took 8:19 and 6:24.
- On the owner's computer stand Docker, two whole builds of the map with their three services stopped, and a browser that the trial of PLAN-12 drove. Images of earlier plans may stand there too.

These facts were read on the pages of the tools on 2026-12-25. P-2 confirms each one with the tool itself.

- **PostGIS.** These functions take the type `geography`: `ST_Covers`, `ST_CoveredBy`, `ST_Intersects`, `ST_DWithin`, `ST_Distance`, `ST_Area`, `ST_Perimeter`, `ST_Length`, `ST_Centroid`, `ST_Buffer`, `ST_Intersection`, `ST_Segmentize`, `ST_AsGeoJSON` and `ST_ClosestPoint`. Some of them do their work on a flat sheet and bring the result back. These do not take it: `ST_Contains`, `ST_Within`, `ST_IsValid`, `ST_IsValidDetail`, `ST_IsSimple`, `ST_Overlaps`, `ST_Touches`, `ST_Union` and `ST_MakeValid`.
- `ST_IsValidDetail` takes a `geometry` and gives three values: whether it is valid, the reason, and the place of the fault.
- **The provider of Entity Framework.** It stores a type of NetTopologySuite as `geometry` unless the column type of the property says `geography`. Its page says that `geography` knows only a small part of the operations, and does not say which member of the library works there.
- **Drawing libraries.** Terra Draw is under MIT and has an adapter for MapLibre GL JS. The pages that were seen name the versions 4 and 5 of MapLibre for it, and not 6. A talk of its plugin for MapLibre says that the older library `mapbox-gl-draw` is not maintained any more.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Wave 1 starts while gate G0 is open

- On 2026-12-25 the owner said: «نريد تأجيل الخادم والهاتف الحقيقي الى وقت لاحق».
- The register gets these words as a decision of the owner, in a section of its own before the decisions of this plan, with the next free number and the status `Approved (owner, 2026-12-25)`:

| Field | Text |
| --- | --- |
| Topic | Wave 1 before gate G0 |
| Decision | The host of the test environment and the real phone wait for a later time. Wave 1 starts with PLAN-14 while gate G0 stays open. Its three conditions keep the word `Not proven`, and nobody declares the gate. It is checked later with the prompt of PLAN-13 and the four lines of the owner |
| Reason | The owner said on 2026-12-25: «نريد تأجيل الخادم والهاتف الحقيقي الى وقت لاحق». The rule of the roadmap that no wave starts before the gate before it gives way here by his decision alone |

- `reports/gate-g0.md` gets one dated line at its end that names this decision. No other line of it changes.
- The roadmap stays as it is. This decision stands beside its rule and does not rewrite it.
- This plan checks no condition of the gate. It uses no host and no phone, and it starts no emulator.
- Until the gate is checked, two things stay unproven, and a report of wave 1 says so wherever it touches them: no host has run a release, and no real phone has signed in, shown the map, or sent a location while the driver app was hidden.

### 3.2 The four records of the catalog

Each is a table of the schema `catalog`. Each row has an identifier of the kind UUID v7, the time of its creation and of its last change, and a row version.

| Record | Table | Fields |
| --- | --- | --- |
| Service type | `catalog.service_types` | Arabic name, English name, capacity, order, active, dispatch mode |
| Vehicle type | `catalog.vehicle_types` | Arabic name, English name, seats |
| Vehicle | `catalog.vehicles` | Plate, vehicle type, colour, service type, distinguishing mark, active |
| Zone | `catalog.zones` | Arabic name, English name or none, polygon, active |

The limits are `[proposed]`:

| Value | Limit |
| --- | --- |
| A name of a service type or of a vehicle type | 1 to 60 signs, in each of the two languages |
| A name of a zone | In Arabic 1 to 100 signs. In English up to 100 signs, or none |
| The capacity of a service type | 1 to 60 passengers, without the driver |
| The order of a service type | 1 to 999. A list is ascending. Of two types with the same order the older one comes first |
| The seats of a vehicle type | 1 to 60, without the seat of the driver |
| A plate | 1 to 20 signs |
| A distinguishing mark | Up to 50 signs, or none |
| The zones together | At most 200 |

- A name is cleaned as the name of a place is, and it is plain text. Among the records of one kind a name stands once in each language, in its compared form.
- A plate is stored cleaned, with Western digits. Among the active vehicles a plate stands once, in its compared form (F-15 BR-11). A vehicle that is switched off keeps its plate and is in nobody's way. It cannot be switched on while an active vehicle has the same plate.
- The dispatch mode is `Broadcast`, `Sequential` or `Manual`, and it is a field of the service type. The row `cfg.dispatch.mode` of the settings file names this field: its default is the mode that the form of a new type offers. The store of the settings gets no row and no scope for it.
- A service type has no kind and no behaviour for a parcel. This is the default of `Q-12`.
- The colour of a vehicle is one of a fixed list in the code, with its name in both languages. It is no free text, because a rider looks for the vehicle by its colour, in his own language.
- The distinguishing mark may stay empty, and the list shows which vehicles have none. What the mark is, and whether a vehicle may work without one, is asked of the authority (R-19).
- A vehicle always has a vehicle type and a service type. The capacity of its service type is never above the seats of its vehicle type (F-15 BR-10). The rule holds on each of three ways: a vehicle is saved, the capacity of a service type goes up, and the seats of a vehicle type go down. The refusal says how many vehicles stand in the way.
- Nothing in these records says who drives a vehicle. Several drivers may have one, which is the default of `Q-37`, and PLAN-33 builds it.
- A service type that is switched off is offered to nobody, and its vehicles keep it. What a switched-off vehicle means for its driver belongs to PLAN-33.

### 3.3 The polygon of a zone

- A zone is one closed border without a hole: its corners in their order. The last corner joins the first one by itself, and no corner is written twice.
- The primitive `GeoPolygon` stands beside `GeoPoint` in `Taxi.Shared`, and `Taxi.Persistence` maps it as it maps a point. The column has the type `geography (polygon, 4326)` and an index for questions about places.

| Rule of a polygon | Limit, `[proposed]` |
| --- | --- |
| Corners | 3 to 500 |
| Two corners that follow each other | At least 1 metre apart |
| The two corners that are farthest from each other | At most 500 km apart |
| The area | At least 1,000 square metres |
| The border | It neither crosses itself nor touches itself |

- The server alone decides whether a polygon is right. For a border that crosses itself, the refusal names the place of the first crossing that the check finds.
- Whether a point lies in a zone is one question with one answer. The database gives it, on the earth and not on a flat sheet. The border belongs to the zone: a corner lies in it, and a point between two zones that share a side lies in at least one of them. No second calculation, in the code or in a script, decides it.
- Two zones overlap when they share more than a border. In this plan zones may overlap, and the page says which ones do. PLAN-15 refuses the overlap that F-15 BR-7 forbids, because only a fare rule makes an overlap wrong.
- In a form the corners are a text: one corner in a line, the latitude and then the longitude, each with up to six decimals. Between the two stands a comma, an Arabic comma or a space. Both forms of the digits are taken. The server reads and writes these numbers in the same way under every culture.

### 3.4 The service area, and the first view

- A point is covered when an active zone holds it.
- `cfg.maps.service_area_required` is declared now: a flag that is on by default.

| The setting | The zones | The point is served |
| --- | --- | --- |
| On | An active zone covers the point | Yes |
| On | No active zone covers it, or no zone is active at all | No |
| Off | Whatever they are | Yes |

- This is the default of `Q-29`: a trip starts inside an active zone and may end anywhere. PLAN-16 asks the question for the start of a trip, and answers `catalog.outside_service_area`.
- While the setting is on and no zone is active, no trip can start. The page of the zones says so in plain words.
- The first view of every map follows D-229. While a zone is active, its place is the middle of the active zones. Without one it is the view of the configuration, `Maps:FirstView`. Both apps get it with their settings, and the panel gets it with every map.
- A change of a zone or of the setting shows in every answer of the server within one minute. An app takes it when it reads its settings the next time.

### 3.5 What other modules ask

The interfaces stand in `src/Taxi.Shared/Catalog/`. The places keep `IPlaces` where it is.

| Interface | For staff, with the `Actor` | For other modules, without one |
| --- | --- | --- |
| `IServiceTypes` | List, read, add, change, delete | One type by its identifier. The active types in their order. Each with both names, the capacity and the dispatch mode |
| `IVehicleTypes` | List, read, add, change, delete | Nothing yet |
| `IVehicles` | List, read, add, change, delete | One vehicle by its identifier, with its plate, both names of its type, the seats, the colour, the mark and the service type. The active vehicles whose plate begins with a text |
| `IZones` | List, read, add, change, delete | The active zones that cover a point. They are several where zones overlap |
| `IServiceArea` | Nothing | Whether a point is served. The middle of the area, or nothing while no zone is active |
| `ICatalogUse` | Nothing | A module that keeps an identifier of the catalog implements it, and says whether it uses a record |

- A method for staff checks its permission of §3.11 in its first line.
- No path for a rider or a driver exists yet. No event leaves the module but the entries of the audit log.
- A record may change after another module read it. A module that needs a value later copies it when it takes it, as F-02 BR-7 says of a trip.

### 3.6 One change at a time, deletion, and use by others

- Every change of a service type, a vehicle type, a vehicle or a zone waits for one lock of the catalog. Two changes never run at the same moment, so no two of them break a rule of §3.2 together.
- A record that something uses is never deleted:

| Record | What can use it |
| --- | --- |
| Service type | A vehicle. Another module |
| Vehicle type | A vehicle |
| Vehicle | Another module |
| Zone | Another module. From PLAN-15 on a fare rule |

- Before a deletion the module `Catalog` asks itself and every implementation of `ICatalogUse`. In this plan no module implements it, and a test does. While nobody implements it, no other module uses a record.
- The refusal is `catalog.record_in_use`. The page says what uses the record: how many vehicles, or another part of the system. Where the record has the flag `active` and is on, the page offers to switch it off (F-15/AC-3).
- A free record leaves its table, and the audit entry keeps its last values.
- A place is removed as PLAN-11 built it.

### 3.7 The audit log

| Kind of record | Actions |
| --- | --- |
| `service_type` | `catalog.service_type.added`, `catalog.service_type.changed`, `catalog.service_type.removed` |
| `vehicle_type` | `catalog.vehicle_type.added`, `catalog.vehicle_type.changed`, `catalog.vehicle_type.removed` |
| `vehicle` | `catalog.vehicle.added`, `catalog.vehicle.changed`, `catalog.vehicle.removed` |
| `zone` | `catalog.zone.added`, `catalog.zone.changed`, `catalog.zone.removed` |

- An entry names every changed field with its value before and after (F-15 BR-12). A save that changes nothing writes nothing. A switch of the flag is a change of the field `active`.
- A polygon is one value of an entry. The entry of a zone with 500 corners, of which every one moved, passes the limit of the log, and a test proves it.
- The entries of a place stay as they are.

### 3.8 Errors

| Status | Code | When |
| --- | --- | --- |
| 409 | `catalog.name_taken` | Another record of the same kind has this name |
| 409 | `catalog.plate_taken` | An active vehicle has this plate |
| 409 | `catalog.capacity_above_seats` | A service type would take more passengers than a vehicle of it has seats |
| 409 | `catalog.record_in_use` | Something uses the record, so it is not deleted |
| 409 | `catalog.zone_limit_reached` | 200 zones exist already |
| 422 | `catalog.zone_border_crosses` | The border of a zone crosses or touches itself. `at` holds the place |

- A wrong field is `common.validation_failed` with the field codes of conventions section 5. A record that is not there is `common.not_found`, and a stale save is `common.version_conflict`.
- Every code has its texts in both languages, and the table of conventions section 5 gets these rows.

### 3.9 The lists of the panel

- `cfg.admin.page_size` is declared now: 25 rows, from 10 to 100 `[proposed]`.
- A list is a `GET`. Its page and its filters stand in the query, so the address of a list can be kept.
- The server pages and filters. A page never holds more rows than the setting says. The map of the zones is the one exception: it draws every zone.

| List | Filters | Order |
| --- | --- | --- |
| Service types | A text in a name. Active or not | By their order |
| Vehicle types | A text in a name | The newest first |
| Vehicles | A text in the plate or in the mark. The service type. The vehicle type. Active or not | The newest first |
| Zones | A text in a name. Active or not | The newest first |
| Places | A text in a name | By the Arabic name, as `IPlaces` lists them |

- The text of a filter is taken as itself: a sign that the database reads as a pattern has no power there.
- A list says how many records match and which page it shows, and it has links to the first, the previous, the next and the last page.
- A list knows three states. No record exists at all: it says so, with a link to the empty form for who may add. Nothing matches the filter: it says so, and the filter stays. A failure is the page of the panel for a failure. The state "loading" of `08-screens.md` has no page here, because the server sends a page whole.
- The order of a list is fixed, and no link changes it.
- The switch of the language brings a list back to itself, with its page and its filters.

### 3.10 The forms of the panel

| What | Method and address |
| --- | --- |
| The list | `GET /admin/<records>` |
| The empty form | `GET /admin/<records>/new` |
| Create | `POST /admin/<records>/new` |
| One record | `GET /admin/<records>/{id}` |
| Save | `POST /admin/<records>/{id}` |
| The flag `active` alone | `POST /admin/<records>/{id}/active` |
| The question before a deletion | `GET /admin/<records>/{id}/delete` |
| Delete | `POST /admin/<records>/{id}/delete` |

- `<records>` is `service-types`, `vehicle-types`, `vehicles`, `zones` or `places`. A vehicle type and a place have no flag, so they have no address for it.
- A wrong field: the answer is 400 with the form again. The field is marked with words in the language of the page, and every other value is still there (F-15/AC-2).
- A form carries the row version. A stale save: the answer is 409, the page says that somebody changed the record meanwhile and shows the newer values, and the next save from that page works (conventions section 8).
- After a change the browser is sent to the list with 303.
- A deletion asks on a page of its own, because a page without a map runs no script.
- A staff member who may see and may not change gets the values as a text, with no form and no button that changes something (F-15/AC-12).
- A number that a person types is taken in both forms of the digits, as conventions section 4 says, and no field refuses the Arabic-Indic form before the server sees it. The two fields of a picked place stay as PLAN-12 built them.
- The limits of §3.2 stand in the fields, and the server checks them again.
- A name that a person typed stands in an element that keeps its direction. A zone or a place without an English name shows its Arabic one.

### 3.11 The pages

| Page | Screen | Address | To see | To change | Map |
| --- | --- | --- | --- | --- | --- |
| «أنواع الخدمة» | S-A-11 | `/admin/service-types` | `perm.catalog.service_type.view`, or the permission to change | `perm.catalog.service_type.manage` | No |
| «أنواع المركبات» | S-A-09 | `/admin/vehicle-types` | `perm.catalog.service_type.view`, or the permission to change | `perm.catalog.vehicle.manage` | No |
| «المركبات» | S-A-09 | `/admin/vehicles` | `perm.catalog.service_type.view`, or the permission to change | `perm.catalog.vehicle.manage` | No |
| «المناطق» | S-A-12 | `/admin/zones` | `perm.catalog.service_type.view`, or the permission to change | `perm.catalog.zone.manage` | Yes |
| «الأماكن الخاصة» | S-A-14 | `/admin/places` | `perm.catalog.place.manage` | `perm.catalog.place.manage` | Yes |

- The pages are in the module `Admin`, in `src/Taxi.Modules.Admin/Api/Catalog/`, and exist in every environment. No permission is new, and no role changes.
- **Service types.** The list has the order, both names, the capacity, the mode in words of the page, the flag, and the number of vehicles. An active type without a fare rule in force carries the words that riders do not see it yet, which is the state "no fare rule" of S-A-11. Until PLAN-15 no type has a fare rule, so every active type carries them. The module asks through one seam, which PLAN-15 fills.
- **Vehicle types and vehicles.** The two lists of S-A-09 link to each other. A vehicle type shows how many vehicles have it. A vehicle shows its plate, its type with the seats, its colour, its service type, its mark or the words that it has none, and the flag.
- **Zones.** The page has a map with every zone and its name, where an active zone looks different from one that is switched off. Its list has for each zone the number of corners, the area in square kilometres and the names of the zones that overlap it, which is the state "overlap" of S-A-12. The warning of §3.4 stands above both. The form is §3.12.
- **Places.** The list has both names and the point. The form picks the point on the map, as PLAN-12 prepared it. Everything goes through `IPlaces`, and the commands of PLAN-11 stay.
- The home page lists those pages of this table that the signed-in staff member may open. PLAN-31 puts the shell in its place.

### 3.12 The drawing on the map

The component of PLAN-12 gets two abilities, and `PanelMap` gets a value for each:

| Ability | What it is |
| --- | --- |
| Areas | Polygons that the page gives. Each has a text and one of three looks: active, switched off, and beside the one that is drawn |
| Draw | One polygon that the staff member changes. Its corners stand in a field of a form on the same page, as the text of §3.3 |

| What a person does | What happens |
| --- | --- |
| A click on the map | A new corner after the last one |
| A corner is dragged | It moves |
| A click on the mark in the middle of a side | A new corner there |
| A corner is chosen, then a button of the page or the key Delete | The corner goes |
| The button that takes the last corner away | The newest corner goes |
| The button that starts again | No corner is left |

- The field and the drawing follow each other. What a person types into the field appears on the map, and what a person draws appears in the field.
- A corner that is dropped within 12 points of the screen of a corner of another zone takes its place exactly. So two zones share a border without a gap and without an overlap.
- A page with a drawing opens at the polygon that is drawn. Without one it opens at all zones, and without a zone at the first view.
- The script decides nothing. It may show a crossing while a person draws, as a hint that stops no form. When the server refuses a border, the page comes back with the form, the words of the refusal, and a mark at the place of the crossing (F-15/AC-8).
- Without scripts, or in a browser without WebGL 2, the page says that the map cannot be shown. The field takes the corners by hand, and the form works.
- A button of the drawing is on the page only while the script runs.
- A form with a map that comes back, with 400 or with 409, keeps the content policy of a map, or its drawing would be gone at the moment of a refusal. The page of a failure and a redirect never have that policy. This widens D-223, which gave it to an answer of 200 alone, and it is a decision of this plan.
- The content policy of a page with a map gets no new word. The script follows conventions section 14: values through attributes, nothing to the console, no address in its code. The colours of an area stand in `panel.css`, and an area lies below every name of the map.
- The drawing is made for a mouse and a keyboard. A touch screen is not promised.

### 3.13 The trial in a browser

`tools/browser_trial.py` gets parts for this plan. A trial is no test, and it does not run in the pipeline. It needs the map service of the computer, and its pictures go to `build/browser_trial`.

| Part | What it does, in Arabic and in English |
| --- | --- |
| The records | Through the pages it creates a service type, a vehicle type and a vehicle. It sends one form with a wrong field and one vehicle with a capacity above its seats, and takes a picture of each refusal |
| The drawing | It sets six corners with clicks, drags one, adds one in the middle of a side, takes one away, and saves. It opens the zone again and finds the same corners |
| The crossing | It draws a border that crosses itself and sends it. It finds the refusal and its mark at the crossing |
| The places | It picks a point, saves a place, changes it and removes it |
| Without scripts | With scripts switched off it opens the form of a zone, types three corners, and saves |

### 3.14 Checks

| Check | What it guards |
| --- | --- |
| Tests of the Domain | Every rule of §3.2 and §3.3, each limit at both of its ends |
| Tests with the database, under both cultures | §3.3 to §3.8: the polygon and its questions, the three ways of F-15 BR-10, the plate, the use by others, two changes at one moment, the entries of the audit log, the first view |
| Tests of the pages, in both languages | §3.9 to §3.12 for every row of §3.11: the list, the form, the refusals, who sees what, and that a form works while no script runs |
| ARCH-11 and ARCH-12 | Every new page names its permission and its method |
| The list of the pages with a map | The pages of the zones and of the places are in it, and no other new page |
| The comparisons that exist | The texts in both files, the error codes with their table, the settings with their file, the scripts of the database, and the description of the interface, which does not change |

Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.15 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Vehicle type, `VehicleType` | نوع المركبة | A model with its number of seats |
| Dispatch mode, `DispatchMode` | نمط الإسناد | How a trip of a service type looks for its driver: `Broadcast`, `Sequential` or `Manual` |
| Service area | منطقة الخدمة | The active zones together, while `cfg.maps.service_area_required` is on |
| Corner | نقطة | One point of the border of a zone |
| Covered | داخل منطقة | A point that an active zone holds |
| Served | داخل منطقة الخدمة | A point where a trip may start |

These names are fixed: the four tables of §3.2, `GeoPolygon`, `DispatchMode` with its three values, the folder and the six interfaces of §3.5, the actions and the kinds of §3.7, the codes of §3.8, the addresses of §3.10 and §3.11, the folder of the pages, and the name `corners` of the field with the corners.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Shared` | `GeoPolygon`. The folder `Catalog` with the interfaces of §3.5, `DispatchMode` and the list of the colours. What a list of pages needs |
| `src/Taxi.Persistence` | The mapping of a polygon, and the questions about it that the database answers |
| `src/Taxi.Modules.Catalog` | The four records with their rules, their services, the lock, the use by others, the service area, the settings, the error codes, and the migration with its script |
| `src/Taxi.Modules.Admin` | The pages of §3.11 with their views and texts, the two abilities of the map component, the links of the home page, `cfg.admin.page_size`, and the first view that follows the zones |
| `tests/` | The tests of §3.14 |
| `tools/browser_trial.py` | The parts of §3.13 |
| `docs/dev/README.md` | How to add a list, a form, a page with a drawing, a record that another module uses, and a question about a zone |
| `docs/spec/` | The glossary, the conventions, the settings, the screens, F-15, F-02, F-03, C-02, C-03 and R-19 as far as this plan builds them, and the new questions |
| `docs/DECISIONS.md` | The decision of the owner of §3.1, the decisions of this plan, and the pending table |
| `reports/` | `plan14-progress.md`, `plan14-final-report.md`, and the one line in `gate-g0.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-14-a | Before any change `main` equals `origin/main`, `525a74d` is its ancestor, its last run is green, and `python tools/ci.py all` passes | The progress log |
| AC-14-b | The first commit of the branch holds the two input files, unmodified | The hash of the commit |
| AC-14-c | The register has the decision of §3.1 with the words of the owner and his status. `reports/gate-g0.md` has its dated line, and its three conditions still say `Not proven`. Nothing declares the gate | The commit, and the two files |
| AC-14-d | P-2 confirmed or corrected every fact of §2 that is marked for it, before anything was built on it | The progress log |
| AC-14-e | A polygon is stored as `geography (polygon, 4326)` and read back equal, under both cultures. The database says the same for a point inside, outside and at a corner, whichever way round the corners were given | Tests with the database |
| AC-14-f | A service type keeps the rules of §3.2: both names, the limits of the capacity and of the order, a name once, the three modes with `Broadcast` as the offer of a new form, and the list of the active types in their order | Tests |
| AC-14-g | A vehicle type and a vehicle keep the rules of §3.2: F-15 BR-10 on each of its three ways, the plate once among the active vehicles in both forms of the digits, a switched-off vehicle that frees its plate, a colour of the list, and a mark that may be empty | Tests |
| AC-14-h | A zone keeps the rules of §3.3: every limit, a border that crosses itself is refused with the place of the crossing, a point inside a polygon of six corners belongs to its zone, a corner of it too, a point between two zones that share a side lies in at least one of them, and a zone that is switched off covers nothing | Tests |
| AC-14-i | The service area answers as the table of §3.4 says, in each of its three rows. The first view is the middle of the active zones and, without one, the view of the configuration. The settings that the server gives to both apps and the map of the panel carry it within one minute of a change | Tests |
| AC-14-j | A record that a vehicle or a played module uses is not deleted, and the answer is `catalog.record_in_use`. A free record is deleted, and its entry keeps the last values | Tests |
| AC-14-k | Two changes that are sent at the same moment do not break F-15 BR-10 or F-15 BR-11 together | A test with the database |
| AC-14-l | Every change of §3.7 writes one entry with each changed field before and after, a save without a change writes none, and the largest entry of a zone passes the limit of the log | Tests |
| AC-14-m | Every list of §3.9 is paged and filtered by the server, follows `cfg.admin.page_size` within one minute of its change, says so when no record exists and when nothing matches, and takes a pattern sign of a filter as itself | Tests of the pages |
| AC-14-n | Every form of §3.10 answers a wrong field with 400 and its mark, a stale save with 409 and the newer values, and a change with 303. A number is taken in both forms of the digits under both cultures | Tests of the pages |
| AC-14-o | Every page opens for the permissions of §3.11 and for no other. Who may only see gets no form and no button that changes something, and a `POST` of such a staff member is refused and stands in the audit log. ARCH-11 and ARCH-12 pass | Tests of the pages |
| AC-14-p | Only the pages of the zones and of the places carry the mark of a map, with the content policy that PLAN-12 fixed, word for word. A form with a map that comes back with 400 or 409 has that policy too, and the page of a failure at the same address does not. No other new page has a script, and no view has a script, a style or a handler inside. The form of a zone works while no script runs | Tests of the pages |
| AC-14-q | The page of the zones gives the map every zone with its look, names the zones that overlap, and shows the warning of §3.4. A refused border comes back with the form, the words and the place of the crossing | Tests of the pages |
| AC-14-r | The page of the places lists, adds with a picked point, changes and removes through `IPlaces`, and shows the limit of the table as a page of the panel. A new place is found by the search of PLAN-11 | Tests of the pages |
| AC-14-s | Every new text is in both files. Every page is right in Arabic from right to left and in English from left to right, with Western digits, and a typed name keeps its direction | Tests of the pages |
| AC-14-t | The trial of §3.13 ran in a browser of the owner's computer, in both languages, and its pictures were looked at. Or the report says "not proven" with the reason | The log of the trial, and its pictures |
| AC-14-u | No value of a form of this plan stands in a log of the server: no name, no plate, no corner and no place | A test that reads the log |
| AC-14-v | The description of the interface is equal to the one before. No file of an app, no permission, no role and nothing under `deploy/` changed, and the stage `deploy` passes | The comparison, and the stage |
| AC-14-w | Only the module `Catalog` got a migration. It adds tables and changes none, its script is renewed, and `python tools/db.py check` passes | The pipeline |
| AC-14-x | The guide, the specification, the register and the questions hold what §4 says, the header of no feature changed, and the checker passes with 24 of 24 | The checker |
| AC-14-y | Every job is green on the request and on `main`, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links to the runs, and the final report |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| Fare rules, the page S-A-13, F-15/AC-4 to F-15/AC-6, and the refusal of an overlap, F-15 BR-7 with F-15/AC-9 | PLAN-15 |
| The estimate of a fare, and the path `GET /catalog/service-types` | PLAN-15 and PLAN-24 |
| The first half of F-15/AC-1: that riders see a type | PLAN-15 and PLAN-24 |
| The request of a trip, with `catalog.service_type_unavailable` and `catalog.outside_service_area` | PLAN-16 |
| The use of the dispatch mode | PLAN-18 |
| The shell of the panel, its menu and the live map | PLAN-31 |
| The file of a driver, and who drives which vehicle | PLAN-33 |
| A page that changes a setting | A later plan of the panel |
| An import of vehicles or of zones from a file. A zone with a hole or in several parts. A drawing on a touch screen | No plan yet |
| Ride preferences, F-27 | Release 3 |
| A memory for the questions about a zone | PLAN-43 measures whether one is needed |
| Gate G0, a host, a phone, an emulator, and anything at the proxy | The prompt of PLAN-13, when the owner brings his four lines |
| Both apps | They do not change |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-14)`.

1. How the server finds a border that crosses itself, and its place. Own code in the Domain of the module is favoured. The database or a library needs a reason.
2. The direction in which the corners of a polygon are stored, and the form of a polygon as one value of an audit entry.
3. The lock of §3.6: what it is, and how a test sees two changes wait for each other.
4. The compared form of a name and of a plate: what counts as the same.
5. The list of the colours. It starts with white, black, silver, grey, yellow, red, blue, green, brown, beige, orange and gold.
6. The shape of the interfaces of §3.5: their methods and what they return, the kinds that `ICatalogUse` knows, and what a list of pages is in the code.
7. The first view of §3.4: what the middle of several zones is, whether the zoom follows the size of the area, and how the answer stays at most one minute old.
8. What the scheme of §3.10 leaves open: the names of the fields and of the filters, the values that a new form offers, and what a page number above the last one shows.
9. How a page says that a change was saved, without a script and without a cookie that stays.
10. The drawing of §3.12: marks of the page or layers of the map, what the keyboard does beyond the key Delete, and how the hint of a crossing looks.
11. Whether the list of the places shows its rows on a map, and how its filter compares a name.
12. The seam through which the page of the service types learns about a fare rule, so that PLAN-15 fills it without a change of the page.
13. Whether the new parts of the trial run against an environment as well, with the option that PLAN-13 gave the trial.
14. A limit that is marked `[proposed]` in §3.2, §3.3 or §3.9 may move when P-2 or a test shows that it is wrong. The reason stands in the register.
15. The words of the pages in both languages, with the names of the screens as `08-screens.md` has them.
16. How many migrations the plan has, and their names.
17. How the server tells a form with a map that comes back from the page of a failure, so that the first one alone keeps the policy of a map (§3.12).

## 8. Risks

| Risk | What limits it |
| --- | --- |
| Wave 1 builds on a foundation that no host and no real phone has proven. A fault of the location in the background is found late | §3.1 keeps the gate open and says what is unproven. The owner can check the gate at any time with the prompt of PLAN-13 |
| The drawing is the first script of the panel that a person works with. No test of the pipeline runs a script | The server decides everything, the form works without the script, and the trial of §3.13 draws in a real browser |
| The check of a crossing and the answer of the database look at the border in two ways, flat and on the earth | The limits of §3.3 keep a zone small enough that both agree, and P-2 measures it |
| Zones that are drawn by hand overlap a little, and PLAN-15 then refuses their fare rules | A corner takes the place of a near corner, and the page names every overlap now |
| A wrong zone moves the first view of every map | The first view follows active zones alone, and the page of the zones shows where they are |
| Something begins to use a record at the moment of its deletion | A module copies what it needs (§3.5), so a late user loses a link and no value |
| A form with a map that comes back needs the policy of a map on an answer that is no 200 | Only the form of the page itself gets it. The page of a failure keeps the first policy, and tests hold both |
| A role of the company has a permission to change without the one to see | A page opens for either of the two (§3.11) |
| The list of the colours does not fit the fleet of the company | The list is short to change, and a question asks the company |
| The jobs of the server grow with the tests of the pages | The report gives their times, and says so when one passes 12 minutes |
