# PLAN-14 — Progress log

| | |
| --- | --- |
| Start | 2026-12-25 12:24, Damascus time |
| Branch | `plan-14-services-vehicles-zones`, from `525a74d` |
| Input commit (AC-14-b) | `3ae696c` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done |
| P-4 | Done |
| P-5 | Done |
| P-6 | Done |
| P-7 | Done |
| P-8 | Done |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Done |
| P-15 | Done |
| P-16 | Done |

## P-0 (AC-14-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-14` |
| `main` | Equals `origin/main` at `525a74d` |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/51701770944>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk` |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| Builds of the map | `syria-2026-12-22`, live, and `syria-2026-12-22-2`. Their three services are stopped |
| Browsers | Chrome 159.0.8154.113, Edge 159.0.4402.78 |
| `python tools/ci.py all` | Passed on the untouched tree: `spec` 0 s, `server` 131 s with 1,090 tests in each culture, `apps` 123 s, `deploy` 113 s |

Another project of the owner runs containers on this computer. They are not touched.

## P-1 (AC-14-c)

The decision of the owner is D-259. `reports/gate-g0.md` has a new section 6 with one line, and its three conditions still say `Not proven`. The checker passes with 24 of 24.

## P-2 First try (AC-14-d)

Everything was tried in scratch folders outside the repository and is removed: one database from the pinned image on the loopback, one project of .NET, one page with its server, and one profile of Chrome.

**Versions:** PostGIS 3.7.0 with GEOS 3.15.1 and PROJ 9.9.0 on PostgreSQL 18. The provider 10.0.4 with its part for NetTopologySuite, Entity Framework 10.0.16. MapLibre GL JS 6.23.1 in Chrome 159.0.8154.113.

### The database

| Question | What it does |
| --- | --- |
| Which functions take `geography` | The two lists of PLAN-14 section 2 are right. `ST_Relate`, `ST_Collect` and `ST_Extent` do not take it either |
| Six corners around Aleppo, in both directions | The same answers and the same area, 59.88 square kilometres. The stored text keeps the direction |
| A corner itself | Covered, by `ST_Covers`, `ST_Intersects` and `ST_DWithin` alike |
| A point that a flat calculation puts on a side of 6.3 km | On the northern side covered, on the southern side not: 0.57 m away. A side on the earth bends to the north |
| Points along a side that two zones share | **`ST_Covers` leaves a gap.** Of 102,000 points on 2,000 shared sides 18 lay in neither zone, and 2 of the same points with six decimals. The farthest was 0.0000037 m away. `ST_Intersects` and `ST_DWithin` with 0 say the same. `ST_DWithin` with 0.001 m or more: none |
| A border that crosses itself | The database takes it, answers for its two halves as if both were inside, and gives the area 0. `ST_IsValidDetail` says "Self-intersection" with the place of the crossing |
| More than a border | `ST_Relate(…, 'T********')` over the flat forms: no for a shared side, for a side on which one zone has one more corner, and for one common corner. Yes for an overlap of 0.4 m |
| The same with `ST_Intersects` of `geography` first | **33 s** for 200 zones of 500 corners against each other. `ST_Relate` alone takes 0.3 s |
| The middle | `ST_Centroid` takes `geography`, but only one value. For several zones they would be collected as flat forms first |
| The index | A question with `ST_DWithin` uses it: 0.1 ms with 20,000 rows |

How far a side on the earth lies from the flat one and from the line that the map draws, at its worst, near the latitude 36:

| Length of the side | 1 km | 10 km | 20 km | 50 km | 100 km | 500 km |
| --- | --- | --- | --- | --- | --- | --- |
| Metres | 0.02 | 1.5 | 6.2 | 39 | 156 | 4,068 |

It is the length of one side that matters, and not the size of the zone. So the 500 km between the two farthest corners stay, and a side gets an upper limit of 50 km (PLAN-14 section 7 item 14).

### Entity Framework

A type of our own with a converter to `Polygon` and the column type `geography (polygon, 4326)` gives a migration with an index of the kind `gist`. A write and a read are equal, and nothing counts as changed after a read. Functions of the database take the types of our own, also with a constant and with a change to `geometry`. All of it is the same under `ar-SA` and `en-US`.

### The drawing

Under the policy of a page with a map as the server sends it today, the browser refused nothing.

| Row of PLAN-14 section 3.12 | Seen |
| --- | --- |
| A click adds a corner | Six clicks, six corners |
| A corner is dragged | It moves and the map stays. No click follows it. A drag that ends where it began gives a click of the map, but not one on its picture, so the script can tell them apart |
| The mark in the middle of a side | A new corner there |
| A corner goes | With the key and with both buttons. **A click on a marker does not give it the focus**, because the library stops that, so the script has to do it |
| A double click | Two clicks at one place. The second one says so, and the script leaves it out |
| Below the names | Yes, before the first layer `name-` |
| 500 corners | As marks of the page: 19 ms to make, 8 ms for a picture while the map moves, 6 ms while a corner is dragged. As layers of the map: 6 ms and 6 ms. Both are smooth |
| Without scripts | The buttons are hidden, the words are there, and the field is there |

Marks of the page win: a keyboard and a screen reader reach them.

No fact of PLAN-14 section 2 was wrong. Two were not enough: `ST_Covers` alone does not keep the promise about a shared side, and a member of NetTopologySuite is not needed for any question.

## P-3 (AC-14-e)

| What | Result |
| --- | --- |
| Shared | `GeoPolygon`, `PageRequest` with `ListPage`, the six interfaces of `src/Taxi.Shared/Catalog/`, `DispatchMode` and the 12 colours |
| Mapping | `geography(Polygon,4326)`, read back equal in both directions of the corners, under both cultures |
| Shared side | 51,000 points on 1,000 sides of up to 700 m: `ST_Covers` loses 2,917 of them between the two polygons, a distance of zero 2,892, and the 1 cm of this plan none. On sides of up to 70 km the first two lose 1 to 122. This corrects the smaller number of P-2, which had long sides alone |
| Settings, codes | `cfg.admin.page_size` and `cfg.maps.service_area_required`, and the six codes of §3.8, each equal to its table |
| Lock and use by others | Written in `RecordChanges` and `RecordStore`. Their tests come with the first record, in P-4 and P-5 |
| Seen to fail in a scratch copy | The shared side with a distance of zero: 1,161 of 20,400 points lost. The overlap with another pattern of `ST_Relate`: a zone inside another one is missed |

## P-4 (AC-14-f)

| What | Result |
| --- | --- |
| Table | `catalog.service_types`, migration `ServiceTypes`. It adds one table and changes none |
| Service | `ServiceTypeService` behind `IServiceTypes`. The seam of the fare rule is `IFareRulesInForce`, with the answer "none" |
| Tests | 8 with the database, under both cultures |

## P-5 (AC-14-g, AC-14-j, AC-14-k)

| What | Result |
| --- | --- |
| Tables | `catalog.vehicle_types` and `catalog.vehicles`, migration `Vehicles`. The plate is unique among the active rows alone |
| Tests | 14 with the database, under both cultures. Each pair of changes at one moment is sent 30 times |
| Seen to fail in a scratch copy | No lock (three tests), a refused change that stays in memory, a module that is not asked, vehicles that are switched off and not counted, a plate that counts for them, a sign that vanishes in a plate, a version that is not checked. Each was found by a test |

## P-6 (AC-14-h, AC-14-i, AC-14-l)

| What | Result |
| --- | --- |
| Border | `ZoneBorder` in the Domain. The crossing is calculated with whole numbers, so no rounding decides it |
| Limit that moved | A side is 1 metre to 50 km long. The plan had no upper limit. P-2 measured that the flat side and the side on the earth lie up to 39 m apart on 50 km, and 4 km on 500 km |
| Table | `catalog.zones` with an index `gist` on the border, migration `Zones` |
| Largest entry | 500 corners that all moved, with both names at their longest: 21,000 to 30,000 signs. The limit of the log is 65,536 bytes |
| First view | The middle of the active zones by their area, at the zoom of the configuration. Read by `AppConfigQuery` and `_Map.cshtml` through `FirstView`. `PanelHeadersMiddleware` keeps the address alone |
| Database away | The last known middle stays in use, as the settings do |
| Tests | 28 without a database, 14 with it, under both cultures |
| Seen to fail in a scratch copy | A side that goes back, no upper limit of a side, the edge of the sheet, a zone that is switched off and covers, the limit of 200, a setting that is not asked, a change that this server does not see, a copy that lives two minutes, a failure of the database that reaches an app. The border that belongs to no zone is seen by the test of P-3 |
| Made simpler | One change was seen by no test: two of the four questions about a corner that touches a side were asked twice. Two are left, and a test sees each of them |

## P-7 (AC-14-m, AC-14-n, AC-14-o, AC-14-s for the service types)

| What | Result |
| --- | --- |
| The pattern | `RecordPages` is the base of a controller. `PanelList`, `PanelForm`, `PanelField` and `PanelSwitch` are what the shared views get. Every new view is free of the layout |
| The mark of a page | `NeedsPermission` takes several permissions, and one of them is enough. Several marks still add up. One unknown name closes the page |
| Service types | Seven addresses of PLAN-14 section 3.10, S-A-11 |
| Found on the way | A text with a zero in it made the filter of a list fail in the database. It finds nothing now |
| Tests | 105 of the panel, under both cultures |

## P-8 (AC-14-m, AC-14-n, AC-14-o, AC-14-s for the vehicles and their types)

| What | Result |
| --- | --- |
| Pages | Vehicle types with six addresses, vehicles with seven, S-A-09. A choice is a list of the form, with the seats or the capacity beside the name |
| Refusals as pages | F-15/AC-10, F-15/AC-11, and a deletion of a type that vehicles have. F-15/AC-12 for `Auditor` |
| Tests | 9 for the vehicles, and 9 for what every kind of record has in common, under both cultures |

## P-9 (the drawing of AC-14-p and AC-14-t)

| What | Result |
| --- | --- |
| The component | `PanelMap.Areas` and `PanelMap.Draw`. Corners and middles are marks of the page, areas are layers of the map below the first name. The corners travel as a `RouteLine`, which the script read already |
| Keyboard | One stop for the key Tab. Arrows move a corner, with Shift farther. Page Up and Page Down choose, Insert adds, Delete removes |
| Policy | `FormShownAgain` is said by the page about its own answer. The host asks for it at 400 and 409, and the page of a failure takes it back |
| Seen in Chrome, on the trial page | Areas in three looks, six clicks, a drag, a middle, the keys, each button, a crossing while drawing, corners typed in both forms of the digits, a form that comes back |
| Repaired after a look at the pictures | The name of an area stood on its edge. A border whose two halves cancel out had no line |
| Tests | 90 of the map, its text, the files and the rules of the panel, under both cultures |

## P-10 (AC-14-q, and AC-14-n and AC-14-o for the zones)

| What | Result |
| --- | --- |
| Pages | Seven addresses, S-A-12. The list and the form of a zone have a map, and the question before a deletion has none |
| The list | The map has every zone, whatever the list shows. A row names the zones that overlap it, also those that the page does not show |
| A refused border | F-15/AC-8: 400, everything that was typed, the words of the code, and the place for the mark. Every other limit marks the field |
| F-15/AC-7 | A zone of six corners, typed in four forms, covers a point inside and none outside |
| Repaired after a look in a browser | The words "saved" stood below the map, where nobody sees them. The box of a refusal touched the map |
| Tests | 12 for the zones and one more for the first view, under both cultures |

## P-11 (AC-14-r, the pages of AC-14-p)

| What | Result |
| --- | --- |
| Pages | Six addresses, S-A-14. `IPlaces` got a page of its list, one place, and a removal that names the version. The commands of PLAN-11 use what they used before |
| The map of the list | It shows the rows of the page and no others. PLAN-14 section 3.9 has one exception to the length of a page, and this is not it |
| The filter | A name is compared as in the other lists: without the marks of the vowels, in both forms of the digits, and with every other sign as itself |
| The search of PLAN-11 | Finds a new place at once, finds it by its new name after a change, and not after its removal |
| Home page | Six links. Each page says itself who may open it, so the home page has no list of permissions |
| Pages with a map in the tests | The file of the library, the map, the trial page, three addresses of the zones and three of the places |
| Tests | 107 of the places, the zones and the map, and 65 of the panel, under both cultures |

Seen to fail in scratch copies, P-8 to P-11: 18 of 18 changes, for example a form that comes back and says nothing, a crossing that the map does not get, a zone beside itself, a removal that forgets the version, and a home page that links to everything.

## P-12 (AC-14-u, AC-14-v, AC-14-w)

| What | Result |
| --- | --- |
| Log | One test sends every form of this plan with success, with a wrong field, with a stale version and with the refusals of a service, and uses each filter. It looks for 21 parts of names, plates, marks, corners and places in four ways of writing. None is in the log at its finest level |
| Seen to fail | With a page that writes a name, and with a database that writes its values. An argument of an action does not reach the log, because the format of the log leaves out what the framework says below `Information` |
| `api/`, `apps/`, `packages/`, `deploy/`, `maps/`, `.github/` | No difference to `main` |
| Permissions and roles | No difference to `main` |
| `python tools/db.py check` | Passed. The three migrations of `Catalog` create four tables with ten indexes and change none |
| `python tools/ci.py deploy` | Passed in 162 s |

## P-13 (AC-14-t)

A trial in a browser, and no test. `python tools/browser_trial.py` with Chrome 159 and the map services of this computer: 98 s, 882 requests, no breach of the content policy.

| Part, in Arabic and in English | What was done |
| --- | --- |
| Records | A service type with a capacity of 99 was refused at its field, then saved with 4. A vehicle type with 3 seats was refused for this service type, and one with 4 taken |
| Drawing | Six clicks, a drag, a corner in the middle of a side, a removal by the key in Arabic and by the button in English. The saved zone opened again with the same six corners. In English a corner that was dropped 8 points beside a corner of the first zone took its place, with all six decimals |
| Crossing | The hint while drawing, then the refusal of the server. Both marks stand at the crossing of the two sides, within 3 points |
| Places | Picked, saved, changed, removed |
| Without scripts | A zone of three typed corners was saved, one of them in Arabic digits |

- Requests: to this server and to the map service. The script of a security program of this computer is listed apart, as in PLAN-12.
- Every picture was looked at. Two faults were in the way the pictures were taken, and none in a page: a picture beyond the window makes the window one point wide for some milliseconds, the map follows, and the picture shows a small map. The trial makes the window as high as the page instead, and it stops when a map does not fill its area.
- The first runs stopped at two steps of the trial itself: a zone 300 km away opened the next map so wide that a side was longer than 50 km, and a corner taken from the far side of a zone made a border that really crossed itself.
- Against an environment the new parts do not run (PLAN-14 section 7 item 13). A zone would change where every trip of the environment can start.
- The services are stopped, and the profile is gone.

## P-14 (AC-14-x)

- Guide: a kind of record with its list and forms, a page with a drawing, a record of the catalog, a record that another module uses, a question about a zone. The new pages and what the trial draws, the folders, five messages.
- Specification: the glossary, the conventions 9, 14 and 16, the settings, the screens, F-15, F-02, F-03, C-02, C-03 and R-19. No header changed.
- Decisions D-260 to D-282, all `Proposed (PLAN-14)`. The pending decisions are section 20 now.
- Questions Q-108 to Q-113: five for the team, one for the authority. Q-12, Q-29 and Q-37 stay open and say what was built on them.
- `docs/licensing/` and `docs/client/` have no difference to `main`.
- `python tools/spec_check.py`: 24 of 24.

## P-15

The first full runs since P-7 found three things that the runs by class had not. All are repaired before the request:

| Found | Cause and repair |
| --- | --- |
| ARCH-4 named `IRecordStore` and `RecordChanges` (P-3) | No break. The tool of the rule tells two type parameters apart by their name alone, and the interface and the class in `Infrastructure` both had `TRecord`. The class has another name for it now. The rule is as before |
| `EventStoringTests` expected one table of the probe (P-3) | The probe got a second one for the polygons. The list of the test has both |
| 60 tests of the second culture found no free port | Windows keeps the port of a closed connection for two minutes and has 16,384. One run closed 7,400 connections, because each test server starts 25 loops of the events at once. The test servers start two workers for each module instead of four, and the tests of the delivery keep four. A smaller pool was tried and refused: with 8 connections a claim of an event waited 15 s for a second one |

| `python tools/ci.py all` | Time |
| --- | --- |
| `spec` | 0 s |
| `server` | 146 s, 1,302 tests in each culture, none failed. 11,740 ports in use at its end |
| `apps` | 102 s |
| `deploy` | 157 s |
| Together | 6 min 46 s |

The request holds 163 files. The largest new ones are the two input files, 44 kB and 42 kB, and no other passes 23 kB. No picture, no build of a map and no profile is in it.

## P-16

- The request is <https://github.com/omardefdev/taxi/pull/17>. Its first run was green in every job.
- The final report is `reports/plan14-final-report.md`.
- Removed: the scratch copies, the helpers under `build/`, and the images of the three runs of the stage `deploy`. No container, no browser and no server of this plan runs.
- The merge and the run on `main` come after this file, and are in the answer to the owner.
