# PLAN-15 — Fare rules and the estimate of a fare

| | |
| --- | --- |
| Wave | 1 (The first release). Its second plan |
| Depends on | PLAN-11 (the route between two places) and PLAN-14 (the service types and the zones). It starts from `main` after the merge of PLAN-14 (`3245ae8`) |
| Unblocks | PLAN-16 (a trip takes an estimate and keeps the version of its fare rule), PLAN-21 (the final fare with the version of the trip), PLAN-24 (the screen of the rider with the estimate), PLAN-39 (the price page) and PLAN-53 (coupons) |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and a trial in a browser of that computer. No host and no phone take part |
| Written | 2026-12-26 |
| Execution prompt | `docs/plans/execution/PLAN-15-AGENT-PROMPT.md` |

## 1. Goal

The company says what a trip is charged, and the system holds it to its word. An accountant prepares the amounts of a fare rule as a new version with a start, and an administrator publishes it with the reference of its approval. Nothing that was published is ever changed. From the start of a version on, the server calculates with it.

One calculation serves everybody: the comparison that staff see before a publication, the estimate that a rider gets before a request, and later the final fare of a trip.

A rider asks for the estimate of a trip: the server takes the planned route, finds the fare rule of each service type at the pickup point, and answers with one estimate for each type, valid for a few minutes.

No trip exists yet. PLAN-16 takes an estimate into a trip, PLAN-21 calculates the final fare, PLAN-24 shows the estimate on the screen of the rider, and PLAN-39 builds the price page.

Gate G0 is still open, by the decision D-259 of the owner. This plan needs no host and no phone.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «نموذج البيانات» with `FareRule`, and the parts about the fare and its governance |
| `docs/plans/ROADMAP.md` | The row of PLAN-15, and the rows of PLAN-16, PLAN-21, PLAN-24, PLAN-39 and PLAN-53 |
| `docs/spec/features/F-04-fare-estimate.md`, `F-02-service-types.md`, `F-15-admin-catalog.md` in F-15.2 and F-15 BR-7 | The estimate, the list of the types of a rider, the fare rules in the panel, and the zones that may not overlap |
| `docs/spec/capabilities/C-08-fare-governance.md`, `C-15-final-fare.md`, `C-07-public-pages.md` | The versions with their start and their approval. What the final fare and the price page ask of this plan |
| `docs/spec/05-trip-lifecycle.md` at T-01, `F-05-trip-request.md` | What a trip takes from an estimate |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `08-screens.md`, `11-open-questions.md` | Sections 1, 4, 5, 9, 10, 13, 14 and 17 of the conventions. The permissions `perm.catalog.fare_rule.manage` and `perm.catalog.fare_rule.publish`. The rows `cfg.fare.currency`, `cfg.fare.rounding_unit` and `cfg.fare.estimate_ttl_min`. The screen S-A-13. `Q-05`, `Q-06` and `Q-110` with their defaults |
| `docs/DECISIONS.md` | D-259 (wave 1 before gate G0), D-260 to D-282 (PLAN-14), above all D-264, D-265, D-268, D-269, D-271 to D-274, D-277 and D-279 |
| `docs/dev/README.md`, `reports/plan14-final-report.md`, `reports/plan14-progress.md` | Sections 4, 5 and 7 of the guide. What PLAN-14 tells this plan, and what it found about the ports of the tests |
| `src/Taxi.Modules.Catalog`, `src/Taxi.Shared/Catalog`, `src/Taxi.Shared/Maps/IRoutes.cs`, `src/Taxi.Shared/Primitives/Money.cs`, `src/Taxi.Persistence/GeoPolygons.cs` | The records of the catalog, the route, an amount, and the question whether two zones overlap |
| `src/Taxi.Modules.Admin/Api/Panel`, `src/Taxi.Modules.Admin/Api/Catalog`, `src/Taxi.Shared/Api`, `src/Taxi.Modules.Catalog/Api/MapEndpoints.cs` | The pattern of a list and of a form, and a path for riders |
| `tests/Taxi.IntegrationTests`, `tools/api.py`, `tools/client.py`, `tools/browser_trial.py`, `tools/browser_records.py`, `tools/db.py`, `tools/ci.py` | The helpers of the tests, the description of the interface with the client of the apps, the trial, and the pipeline |
| Pages about the time of Syria and about its new currency, read on 2026-12-26 | The facts at the end of this section |

**Facts**

- `main` equals `origin/main` at `3245ae8`, the merge of PLAN-14. Its tree is clean. Gate G0 is open, and D-259 holds the words of the owner about it.
- The module `Catalog` has the service types, the vehicle types, the vehicles and the zones. Every change of them goes through one place, which has the lock of the catalog, the row version, the entry in the audit log, and the question who uses a record. Three kinds of record can be used by another module: a service type, a vehicle and a zone.
- The page of the service types asks one seam, `IFareRulesInForce`, which service types have a fare rule in force. It answers "none", so every active type says that riders do not see it yet.
- `IZones.ListCoveringAsync` gives the active zones that hold a point, the oldest first, with 1 cm beside a border counted as inside (D-264). `GeoPolygons.Overlap` says whether two zones share more than a border. `IServiceArea.IsServedAsync` says whether a trip may start at a point.
- `IRoutes.FindRouteAsync` answers with a route, with "no road" or with "not available", and never throws. A route has whole metres and whole seconds, both rounded up, and its line. The duration knows no traffic.
- `Money` is an amount with two decimals and an ISO code. It refuses an amount that would need rounding. In JSON it is a decimal text beside the code.
- The table of conventions section 5 has `catalog.estimate_expired`, `catalog.service_type_unavailable` and `catalog.outside_service_area`. The code declares none of the three yet.
- `cfg.fare.currency` with `SYP`, `cfg.fare.rounding_unit` with 1 as the offer of a new fare rule, and `cfg.fare.estimate_ttl_min` with 10 are rows of the settings file. The code declares none of them.
- `perm.catalog.fare_rule.manage` is in the roles `SystemAdmin` and `Accountant`. `perm.catalog.fare_rule.publish` is in `SystemAdmin` alone. `perm.catalog.service_type.view` is in all five roles, and its words name the fare rules.
- A kind of record gets its list and its forms from `RecordPages`. A form reads a text, a whole number, a place, lines, a choice and a flag. It reads no amount with decimals, no day and no time of the day.
- No page of the panel shows a moment in the time of Damascus yet, and nothing in the code knows that time. Conventions section 4 says that a time is stored in UTC and shown in the time of Damascus.
- No module has work that runs by itself every so often to remove old rows.
- A path for riders stands in the folder `Api` of its module and names its caller. After a new path, `python tools/api.py write` renews the description of the interface, and `python tools/client.py write` renews the client of the apps from it. Both files are committed.
- The sign-in counts the code requests of a phone number and answers `common.rate_limited` with the time to wait.
- F-02 names `GET /catalog/service-types` with both points and the estimates, and F-04 names `POST /catalog/estimates` with one estimate for each type. These are two paths for one answer.
- C-08 belongs to PLAN-15, PLAN-39 and PLAN-53. The roadmap gives the price page to PLAN-39.
- `Q-05` and `Q-06` belong to the company and are open. Their defaults: the code `SYP` with a rounding to 1, and fares that may differ by zone and not by the time of the day. `Q-110` belongs to the team: every overlap of two zones that is more than a border counts.
- The tests: 1,302 of the server for each culture. In the request of PLAN-14 the two jobs of the server took 9:05 and 5:22, the job of the apps 4:49, and the stage `deploy` 5:09.
- PLAN-14 found on the owner's computer: Windows has 16,384 ports for connections that leave the computer, and keeps the port of a closed connection for two minutes. One run of the stage `server`, which runs the server tests once for each culture, ends with 11,740 of them in use. A plan with many new tests that start a server meets this limit.

These facts were read on 2026-12-26. P-2 confirms what a computer can confirm.

- **The time of Syria.** Since October 2022 Syria keeps one offset all the year, three hours ahead of UTC. A computer with old data about time zones still moves the clock of Damascus in winter.
- **The currency.** On 1 January 2026 Syria put a new pound into use that has two zeros fewer: 100 old pounds are 1 new pound. Old and new notes were in use together for a time. The reports name notes of 10, 25, 50, 100, 200 and 500 new pounds. So the default of `Q-05`, a rounding to 1, may not fit the notes that people hold. The amounts and the unit of the rounding are data that the company enters.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 A series and its versions

- A **series** is the fare rule of one service type in one zone, or of one service type for all zones. A service type has at most one series for each zone, and at most one for all zones.
- A **version** belongs to one series. It holds the amounts, its start, the reference of its approval, and its state.
- This follows the default of `Q-06`: a fare may differ by zone, and it does not differ by the time of the day. A version has no field for an hour or a day of the week.
- A fare is never changed in place. A change is a new version (C-08 BR-1, BR-2).

### 3.2 The record of a version

The table is `catalog.fare_rule_versions`. A row has an identifier of the kind UUID v7, the times of its creation and of its last change, and a row version.

| Field | What it is | Limit, `[proposed]` |
| --- | --- | --- |
| Service type | The type of the series | It exists |
| Zone | The zone of the series, or none for all zones | It exists |
| Flag-fall | The amount at the start of a trip | 0 to 100,000,000, with at most two decimals |
| Price per kilometre | The amount for 1,000 metres | The same |
| Price per minute | The amount for 60 seconds | The same |
| Minimum fare | The lowest fare | The same |
| Rounding unit | A fare is a multiple of it | 0.01 to 1,000,000. Never zero |
| Currency | The code of `cfg.fare.currency` at the creation of the version. Every amount of the version has it | Three capital letters |
| Start | The moment from which the version counts: a day and a time of the day in Damascus, to the minute | A moment |
| Approval reference | The number of the written approval that the company holds | Up to 100 signs. A draft may have none |
| State | `Draft`, `Published` or `Withdrawn` | One of the three |
| Number | A whole number that people say: the next one of its series, given at the publication | From 1 |

- No amount is negative, and the rounding unit is above zero (F-15 BR-4).
- A published version also keeps the moment of its publication. A withdrawn one keeps the moment and the reason of its withdrawal, a text of 1 to 500 signs.
- The form of a new version offers the rounding unit of `cfg.fare.rounding_unit`.
- A version keeps its currency when the setting changes later.

### 3.3 The states of a version

| State | What can be done | Who |
| --- | --- | --- |
| `Draft` | Change it, delete it, publish it | To change and to delete: `perm.catalog.fare_rule.manage`. To publish: `perm.catalog.fare_rule.publish` |
| `Published`, before its start | Withdraw it, with a reason | `perm.catalog.fare_rule.publish` |
| `Published`, from its start on | Nothing | Nobody |
| `Withdrawn` | Nothing | Nobody |

- A publication needs all of these: the approval reference (C-08 BR-3), a start that lies in the future at that moment (C-08 BR-4), no other published version of the same series with the same start, and the rule of §3.5.
- A published version is never changed and never deleted (C-08 BR-2). A fault in a version that has started is corrected by a new version.
- A new draft can be made from any version of any state. It takes the series and the amounts, and no start and no approval reference.
- One person may prepare and publish only with both permissions. The audit log names both steps, each with its person (C-08 BR-6).

### 3.4 Which version is in force

- At a moment, the version in force of a series is its published version with the latest start that is not after that moment. A draft and a withdrawn version are never in force. A version ends at the start of the next published one of its series (F-04 BR-5, C-08 BR-5).

| Published versions of one series | The moment | In force |
| --- | --- | --- |
| 1 starts on 1 January, 2 starts on 1 March | 15 February | 1 |
| The same | 1 March at 00:00 | 2 |
| 2 was withdrawn in February | 15 March | 1 |
| 1 starts tomorrow, and nothing is older | Today | None |

- At a pickup point, the rule of a service type is found like this (F-04 BR-4):

| The active zones that hold the point | Series of the type with a version in force | The rule that counts |
| --- | --- | --- |
| A | The one of A | The one of A |
| A | Only the one for all zones | The one for all zones |
| A and B, which overlap | The one of B, and the one for all zones | The one of B |
| None | The one for all zones | The one for all zones |
| Any | None of them | The type is not offered at this point (F-02 BR-3) |

- By §3.5 at most one zone of a point has a series of the type, so the table has one answer.
- The seam `IFareRulesInForce` answers from the fare rules now: a service type has a fare rule when one of its series has a version in force.

### 3.5 Zones that carry a fare rule do not overlap

- A zone **carries** a service type while a published version of that zone and that type is in force or still to start.
- Two active zones that carry the same service type do not overlap (F-15 BR-7). Whether their amounts are equal does not matter. An overlap is what `Q-110` says by default: more than a shared border.
- The rule is checked on each of three ways, inside the lock of the catalog: a version is published, the border of a zone changes, and a zone is switched on.
- The refusal is `catalog.zones_overlap`, and it names the other zone (F-15/AC-9).
- Zones that carry no common service type may overlap as before, and the page of the zones still names every overlap.

### 3.6 The calculation

- The fare of a distance in whole metres and a duration in whole seconds, by a version:
  1. The sum is the flag-fall, plus the metres divided by 1,000 times the price per kilometre, plus the seconds divided by 60 times the price per minute (F-04 BR-1).
  2. A sum below the minimum fare becomes the minimum fare (F-04 BR-2).
  3. The result is rounded to the nearest multiple of the rounding unit, and a half goes up (F-04 BR-3).
- The numbers are decimals from the first step to the last. No step rounds but the third one, and no binary fraction takes part.
- The rows of this table use the test rule of F-04: flag-fall 100, price per kilometre 20, price per minute 5, minimum fare 150, rounding unit 10.

| Metres | Seconds | Sum | Fare | Why |
| --- | --- | --- | --- | --- |
| 10,000 | 960 | 380 | 380 | F-04/AC-1 |
| 1,000 | 120 | 130 | 150 | The minimum, F-04/AC-2 |
| 10,300 | 900 | 381 | 380 | Rounded down, F-04/AC-3 |
| 10,250 | 960 | 385 | 390 | A half goes up |
| 10,249 | 960 | 384.98 | 380 | Just below the half |
| 0 | 0 | 100 | 150 | The minimum |
| 1,000 | 120 | 130 | 160 | With a minimum fare of 155: first 155, then rounded |

- One more row has a fraction without an end: flag-fall 2.50, price per kilometre 1.20, price per minute 0.35, minimum fare 4, rounding unit 0.25. For 3,700 metres and 500 seconds the sum is 9.8566…, and the fare is 9.75.
- A fare has five parts, which add up to it exactly:

| Part | What it is |
| --- | --- |
| Flag-fall | As the version has it |
| Distance | The second term of the sum, to two decimals, a half up |
| Time | The third term of the sum, to two decimals, a half up |
| Minimum | What the minimum fare adds to the three parts above, or zero |
| Rounding | The fare less the four parts above. It can be below zero |

- This calculation stands in one place, in the Domain of the module `Catalog`. The estimate, the comparison of §3.12 and the final fare of C-15 all use it, and nothing calculates a fare a second time.

### 3.7 A version uses its service type and its zone

- A service type and a zone that a version of any state names are in use. They are not deleted, and the refusal `catalog.record_in_use` says that a fare rule uses the record.
- A zone that carries a service type can be switched off. Its series then counts at no point, because the zone holds no point.
- A service type that is switched off keeps its series, and is offered to nobody.

### 3.8 The estimate

- One path serves the rider: `POST /catalog/estimates`, for a signed-in rider alone. The path `GET /catalog/service-types` of F-02 is not built, because this answer holds everything that the list of F-02 needs. The body has the pickup point and the destination, so no place stands in an address.

| Step | When it fails |
| --- | --- |
| The two points are read. The destination lies at least 50 metres from the pickup point, as the crow flies `[proposed]` | `common.validation_failed` |
| The rider has sent fewer than 30 requests in the last 5 minutes `[proposed]`. A request that failed at the step above does not count | `common.rate_limited`, with the time to wait |
| A trip may start at the pickup point (PLAN-14 section 3.4) | `catalog.outside_service_area` |
| The route service gives the planned route | `catalog.route_not_found` for no road, `common.temporarily_unavailable` when the service is away |
| Each active service type, in its order, gets its rule by §3.4 and its fare by §3.6 | A type without a rule at this point is left out |

- The answer has the distance in metres, the duration in seconds, the line of the route, the moment at which the estimates end, and the items in the order of the types. An item has the identifier of the estimate, the identifier of the service type, its name in the language of the request, its capacity, and the fare as an amount with its code.
- An answer without items is an answer: no type is offered at this point.
- An estimate is valid for `cfg.fare.estimate_ttl_min` minutes, 10 by default and from 1 to 60 `[proposed]`. All items of one answer end at the same moment (F-04 BR-7).
- The server stores an estimate with its rider, both points, the route, and for each item the service type, the version and the fare. An estimate holds places of a person, so it lives short: it is removed 60 minutes after its end `[proposed]`, by work that the server does by itself.
- Between its end and its removal an estimate is known and expired. After its removal it is unknown.
- No coordinate of an estimate stands in a log.

### 3.9 What other modules ask

The interfaces stand in `src/Taxi.Shared/Catalog/`.

| Interface | For staff, with the `Actor` | For other modules, without one |
| --- | --- | --- |
| `IFareRules` | The list, one version, a new draft, a change, a deletion, the publication, the withdrawal, and the comparison of §3.12 | The versions in force and the published ones that start later, and nothing else, for the price page (C-08 BR-8) |
| `IFares` | Nothing | The fare with its parts for a published version, a distance and a duration. It answers for a version that has ended too (C-08 BR-7) |
| `IEstimates` | Nothing | One estimate for the rider who asked for it, with both points, the route, the service type, the fare, and the version with its number |

- `IEstimates` refuses in three ways:

| Case | Answer |
| --- | --- |
| The estimate is unknown, or another rider asked for it | `common.not_found` (F-04/AC-8) |
| The estimate has ended | `catalog.estimate_expired` (F-04/AC-5) |
| Its service type was switched off since | `catalog.service_type_unavailable` (F-02/AC-5) |

- Reading an estimate does not use it up. Whether one estimate may start more than one trip is decided with the trip, in PLAN-16.
- The seam `IFareRulesInForce` stays inside the module.

### 3.10 Errors

| Status | Code | When |
| --- | --- | --- |
| 409 | `catalog.fare_rule_fixed` | A version that is published or withdrawn would be changed, deleted or published again |
| 409 | `catalog.fare_rule_started` | A version that has started would be withdrawn. A new version corrects it |
| 409 | `catalog.fare_rule_start_taken` | Another published version of the same series starts at the same moment |
| 409 | `catalog.zones_overlap` | Two active zones that carry the same service type would overlap. The answer names the other zone |

- The code declares three rows that the table has already: `catalog.estimate_expired`, `catalog.service_type_unavailable` and `catalog.outside_service_area`.
- A wrong field is `common.validation_failed`. At a publication that is a missing approval reference, with the field code `required`, and a start that is not in the future, with `out_of_range`.
- Every code has its texts in both languages, and the table of conventions section 5 gets the four new rows.

### 3.11 Settings

| Setting | Default | Allowed, `[proposed]` | What it does |
| --- | --- | --- | --- |
| `cfg.fare.currency` | `SYP` | Three capital letters | The code of a new version |
| `cfg.fare.rounding_unit` | 1 | A whole number from 1 to 10,000 | What the form of a new version offers. A version may have a unit with decimals |
| `cfg.fare.estimate_ttl_min` | 10 | 1 to 60 | How long an estimate is valid |

- No app receives one of them. An amount carries its code, and an answer carries its end.
- `cfg.fare.match_confidence_min_pct` and `cfg.fare.difference_alert_pct` belong to the final fare and to PLAN-21.

### 3.12 The pages

The screen is S-A-13, «قواعد الأجرة», at `/admin/fare-rules`. The pages are in `src/Taxi.Modules.Admin/Api/Catalog/` and follow the pattern of PLAN-14 (D-271 to D-274).

| What | Method and address | Permission |
| --- | --- | --- |
| The list | `GET /admin/fare-rules` | To see: `perm.catalog.service_type.view`, or one of the two below |
| The empty form of a draft, also from another version | `GET /admin/fare-rules/new` | `perm.catalog.fare_rule.manage` |
| Create a draft | `POST /admin/fare-rules/new` | `perm.catalog.fare_rule.manage` |
| One version | `GET /admin/fare-rules/{id}` | To see |
| Save a draft | `POST /admin/fare-rules/{id}` | `perm.catalog.fare_rule.manage` |
| The question before a deletion, and the deletion of a draft | `GET` and `POST /admin/fare-rules/{id}/delete` | `perm.catalog.fare_rule.manage` |
| The page before a publication, and the publication | `GET` and `POST /admin/fare-rules/{id}/publish` | `perm.catalog.fare_rule.publish` |
| The page before a withdrawal, and the withdrawal | `GET` and `POST /admin/fare-rules/{id}/withdraw` | `perm.catalog.fare_rule.publish` |

- **The list** shows for each version its service type, its zone or the words for all zones, its number, its start, its amounts with their code, and one of five words: draft, published and still to start, in force, ended, withdrawn. Its filters are the service type, the zone or all zones, and that word.
- **A draft** is a form for who may prepare it. An amount is typed with at most two decimals, in both forms of the digits. The start is two fields, a day and a time of the day, and the form offers the beginning of a day.
- **The comparison** stands on the page of a draft and on the page before a publication: three sample trips, each with the fare of this version beside the fare of the version that it would follow, which is the one of its series in force at its start, or now while the draft has no start (F-15 BR-5). The sample trips are 2 km in 6 minutes, 7 km in 18 minutes, and 20 km in 40 minutes `[proposed]`.
- **A published or withdrawn version** shows its values as a text, with the moments of §3.2, and offers a new draft from it to who may prepare one (F-15/AC-4).
- **The page before a publication** has the field of the approval reference, the comparison, and the start. A publication without the reference comes back with the field marked (C-08/AC-2).
- **Who may only prepare** gets no button to publish, and a `POST` of such a person is refused, stands in the audit log, and leaves the version a draft (F-15/AC-6, C-08/AC-5).
- A moment is shown in the time of Damascus, to the minute, with Western digits.
- The home page links to the list for who may open it.
- The page of the service types needs no change: its words about a missing fare rule follow the seam of §3.4. The forms of a zone show the refusal of §3.5 with the name of the other zone.

### 3.13 The time of Damascus

- One type in `Taxi.Shared`, `DamascusTime`, turns a day and a time of the day in Damascus into a moment, and a moment back. No page, no form and no module does that by itself.
- A moment is stored and sent in UTC, as conventions section 4 says.
- A test asks for a day of January and a day of July. Both lie three hours ahead of UTC, on every computer on which the tests run.

### 3.14 The audit log

| Kind of record | Actions |
| --- | --- |
| `fare_rule` | `catalog.fare_rule.added`, `catalog.fare_rule.changed`, `catalog.fare_rule.removed`, `catalog.fare_rule.published`, `catalog.fare_rule.withdrawn` |

- A change of a draft names every changed field with its value before and after. A save that changes nothing writes nothing.
- The entry of a publication holds the number, the start and the approval reference. The entry of a withdrawal holds the reason.

### 3.15 Checks

| Check | What it guards |
| --- | --- |
| Tests of the Domain | Every row of the table in §3.6, the parts, each limit of §3.2 at both of its ends, and the states of §3.3 |
| Tests with the database, under both cultures, with a clock that the test moves | §3.3 to §3.5 and §3.7: the publication with its refusals, what is in force at a moment and at a point, the overlap on its three ways, the use of a record, and two changes at one moment |
| Tests of the path | §3.8 with a played route service: each step of its table with its failure, the answer, and its language |
| Tests of the estimates | The end of an estimate, its removal, the limit of a rider, and the three refusals of §3.9 |
| Tests of the pages, in both languages | §3.12 for each role: the list, the draft, the comparison, the publication, the withdrawal, and who gets which button |
| A test that reads the log | No coordinate of an estimate, and no value of a form |
| The comparisons that exist | The texts, the error codes, the settings, the scripts of the database, the description of the interface with the client of the apps, ARCH-11 and ARCH-12 |
| The ports | A run of the stage `server` leaves room on the owner's computer |

Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.16 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Series | سلسلة قاعدة الأجرة | The versions of the fare rule of one service type in one zone, or for all zones |
| Version | إصدار | One set of amounts with its start |
| Draft, `Draft` | مسودة | A version that is prepared and counts for nothing yet |
| Published, `Published` | منشور | A version that counts from its start on |
| Withdrawn, `Withdrawn` | مسحوب | A published version that was taken back before its start |
| In force | سارٍ | The published version of a series that counts now |
| All zones | كل المناطق | A series that names no zone |

These names are fixed: the table `catalog.fare_rule_versions`, the three states, `IFareRules`, `IFares`, `IEstimates`, `DamascusTime`, the path `POST /catalog/estimates`, the kind and the actions of §3.14, the codes of §3.10, the settings of §3.11, and the addresses of §3.12. The names of the fields follow the glossary: `FlagFall`, `MinimumFare`, `Rounding`, `EffectiveFrom` and `ApprovalReference`.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Shared` | `DamascusTime`. In the folder `Catalog`: `IFareRules`, `IFares` and `IEstimates` with what they take and give |
| `src/Taxi.Modules.Catalog` | The versions with their states and rules, the calculation, what is in force, the overlap on its three ways, the use of a record, the estimates with their life and their limit, the path, the settings, the error codes, and the migrations with their script |
| `src/Taxi.Modules.Admin` | The pages of §3.12 with their texts, the fields of a form for an amount, a day and a time, and the link of the home page |
| `api/`, `packages/core` | The description of the interface with the new path, and the client of the apps written anew from it. Nothing else of an app |
| `tests/` | The tests of §3.15, and what brings the ports down |
| `tools/browser_records.py` | A part for the fare rules |
| `docs/dev/README.md` | How a module asks for a fare and for an estimate, how a page shows a moment and reads an amount, and how work that runs by itself is added |
| `docs/spec/` | The glossary, the conventions, the settings, the screens, F-04, F-02, F-15, C-08 and C-15 as far as this plan builds them, and the new questions |
| `docs/DECISIONS.md` | The decisions of this plan, and the pending table |
| `reports/` | `plan15-progress.md` and `plan15-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-15-a | Before any change `main` equals `origin/main`, `3245ae8` is its ancestor, its last run is green, and `python tools/ci.py all` passes | The progress log |
| AC-15-b | The first commit of the branch holds the two input files, unmodified | The hash of the commit |
| AC-15-c | P-2 confirmed or corrected every fact of §2 that a computer can confirm, before anything was built on it | The progress log |
| AC-15-d | After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports of Windows are free on the owner's computer. The report has the number before the plan and after it, and what brought it down | The progress log |
| AC-15-e | A version keeps §3.2 and §3.3: each limit, the three states, a publication without an approval reference or with a start that is not in the future is refused with its field, a published version is neither changed nor deleted, a second one with the same start is refused, and a version that has started is not withdrawn | Tests |
| AC-15-f | What is in force follows §3.4: each row of its two tables, with a clock that the test moves. An estimate of today uses the old version, and one after the start uses the new one (F-04/AC-4, C-08/AC-1). A type whose only version starts tomorrow is not offered today (F-02/AC-3) | Tests |
| AC-15-g | The rule of §3.5 holds on each of its three ways, with `catalog.zones_overlap` and the name of the other zone. A shared side, a zone that is switched off, a draft and another service type are no reason for a refusal | Tests |
| AC-15-h | The calculation gives every row of the table in §3.6 and the row with the fraction, under both cultures, and the five parts add up to the fare in each of them | Tests of the Domain |
| AC-15-i | A service type and a zone that a version names are not deleted, and the refusal says that a fare rule uses the record. Two publications at the same moment that would break §3.5 together do not both pass | Tests |
| AC-15-j | The path answers as §3.8 says: F-04/AC-1 to F-04/AC-3 through the path, the items in the order of the types with the name in the language of the request, each failure of its table, an answer without items, and nobody but a signed-in rider | Tests of the path |
| AC-15-k | An estimate ends after the minutes of its setting, a rider with too many requests waits as the answer says, and an estimate is gone 60 minutes after its end | Tests with a moved clock |
| AC-15-l | `IEstimates` gives a rider's own valid estimate with its version, and refuses in each of the three ways of §3.9. `IFares` gives the fare of a version that has ended | Tests |
| AC-15-m | The question for the price page gives the versions in force and the published ones that start later. A draft and a withdrawn version are not in it | Tests |
| AC-15-n | `DamascusTime` gives three hours ahead of UTC for a day of January and a day of July, and a form reads a day and a time in both forms of the digits, the same under both cultures | Tests |
| AC-15-o | The list, the draft and the comparison of §3.12 work: the five words of a version, the filters, an amount with two decimals in both forms of the digits, a new draft from a version, and a published version without a form (F-15/AC-4) | Tests of the pages |
| AC-15-p | The publication and the withdrawal follow §3.12 for each role: who may only prepare cannot publish, also not with a `POST` (F-15/AC-6, C-08/AC-5), a missing reference marks its field (C-08/AC-2), a change that is sent to a published version is refused and changes nothing (C-08/AC-4), and ARCH-11 and ARCH-12 pass | Tests of the pages |
| AC-15-q | The page of the service types says that a fare rule is missing exactly for a type without a version in force. The forms of a zone show the refusal of §3.5 with the name of the other zone | Tests of the pages |
| AC-15-r | Every step of §3.14 writes its entry. The preparation and the publication stand apart, each with its person, and a save without a change writes none | Tests |
| AC-15-s | Every new text is in both files. Every new page is right in Arabic from right to left and in English from left to right, with Western digits, and an amount stands with its code | Tests of the pages |
| AC-15-t | No coordinate of an estimate and no value of a form of this plan stands in a log of the server, also not when the route service fails | A test that reads the log |
| AC-15-u | The description of the interface has the one new path and no other change. The client of the apps is written anew from it, and its comparison passes. No other file of an app, no permission, no role and nothing under `deploy/` changed | The comparison, and the stage |
| AC-15-v | Only the module `Catalog` got migrations. They add tables and change none, their script is renewed, and `python tools/db.py check` passes | The pipeline |
| AC-15-w | The trial ran in a browser of the owner's computer, in both languages: a draft, the comparison, a publication by a second person, and a withdrawal. Its pictures were looked at. Or the report says "not proven" with the reason | The log of the trial, and its pictures |
| AC-15-x | The guide, the specification, the register and the questions hold what §4 says, the header of no feature changed, and the checker passes with 24 of 24 | The checker |
| AC-15-y | Every job is green on the request and on `main`, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links to the runs, and the final report |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The request of a trip: it takes an estimate, keeps the fare and the version, and decides whether an estimate is used up | PLAN-16 |
| The final fare from the real distance and time, with its two settings and the notice to staff | PLAN-21 |
| The screen S-R-07 with the words «السعر التقديري», and the second half of F-04/AC-6 and F-04/AC-7 | PLAN-24 |
| The price page and the path `GET /public/prices`, with C-08/AC-6 to C-08/AC-8 at the page | PLAN-39 |
| Coupons and promotions with their approval, C-08.3 | PLAN-53 |
| A fare by the time of the day, and a fare that follows the demand | Not built. `Q-06` asks the company |
| Stops, a round trip and paid waiting, F-26. Ride preferences, F-27 | Release 3 |
| The fee of a cancellation, and the invoice | PLAN-16 and PLAN-20 |
| A page that changes a setting | A later plan of the panel |
| Gate G0, a host, a phone, an emulator, and anything at the proxy | The prompt of PLAN-13, when the owner brings his four lines |
| A screen of an app | No app gets one here |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-15)`.

1. The tables: how the amounts and the code of a version are stored, the tables of an estimate with its items, and the indexes for the questions of §3.4 and §3.8.
2. How a version gets its number at the publication, so that two publications never get the same one.
3. The shape of `IFareRules`, `IFares` and `IEstimates`: their methods, and what they take and give.
4. Where `DamascusTime` gets its offset from, and how a page writes a moment.
5. How a form reads an amount, a day and a time of the day, and what each field offers.
6. The order of the list of the versions, the names of its filters, and what the scheme of §3.12 leaves open.
7. The three sample trips, if P-2 or a test shows that the ones of §3.12 say too little.
8. How the requests of a rider are counted for the limit of §3.8.
9. The work that removes old estimates: where it runs, how often, and how a test runs it once. A test server does not start it unless a test asks for it.
10. How the tests use fewer ports (§3.15).
11. The names in the body and in the answer of the path beyond §3.8, and the name of its operation for the client.
12. Whether the page of the zones says which service types a zone carries.
13. A limit that is marked `[proposed]` in §3.2, §3.8, §3.11 or §3.12 may move when P-2 or a test shows that it is wrong. The reason stands in the register.
14. The words of the pages in both languages, with the Arabic words of §3.16.
15. How many migrations the plan has, and their names.
16. Whether the part of the trial for the fare rules runs as D-282 says for the records, and what it draws.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| The company has not answered `Q-05` and `Q-06`. A fare by the time of the day would need a new field | The calculation and the choice of a version stand in one place each. The amounts, the code and the unit of the rounding are data |
| The new pound: the unit of the rounding that the settings offer may not fit the notes in use | Every version has its own unit, and the comparison shows the fares before a publication |
| The parts of a fare are rounded to two decimals, and the fare is not the rounded sum of them | The fare comes from the exact sum, and the last part takes the difference, so the parts always add up |
| A computer with old data about time zones shows a start one hour off | One type knows the time of Damascus, and a test fails on such a computer |
| An estimate holds two places of a person | It lives for minutes, it is removed by itself, and no log has a coordinate |
| The rule of §3.5 is stricter than the words of F-15 BR-7, which speak of different rules | It needs no comparison of amounts over time, and a question asks the team |
| A version is published by mistake | It can be withdrawn before its start. After its start a new version corrects it, and both stand in the audit log |
| The route service is away, so no estimate and no trip | The answer says so, and the app can ask again. PLAN-42 watches the service |
| The ports of the owner's computer end during the tests | P-3 brings their use down before the first new test |
| The jobs of the server grow with the new tests | The report gives their times, and says so when one passes 12 minutes |
| Wave 1 builds on a foundation that no host and no real phone has proven | D-259 keeps the gate open, and the owner can check it at any time with the prompt of PLAN-13 |
