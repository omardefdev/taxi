# PLAN-15 — Final report

## 1. Summary

1. The prices of the company are versions now: prepared as a draft, published with a reference by who may do it, and then unchanged. Each version has a start in the time of Damascus.
2. One calculation in decimals gives every fare, with five parts that add up to it exactly.
3. A rider asks once, with `POST /catalog/estimates`, and gets the route and a fare for each service type. The server keeps an estimate for a short time and then deletes both places.
4. 142 new tests under each of two cultures, and a trial in a browser with two persons, in Arabic and in English. A run of the server tests leaves less than a third of the closed connections that it left before.
5. **No fare of the company is in the system.** Each amount in a test or in the trial is invented. `Q-05` and `Q-06` are still open, and gate G0 as well.

## 2. What exists

| What | Content |
| --- | --- |
| The versions | `catalog.fare_rule_versions`: a series is one service type in one zone or in all zones. Draft, published, withdrawn. The words "still to start", "in force" and "ended" follow from the clock |
| The calculation | `FareCalculation` in the Domain of `Catalog`, the only place. The estimate, the comparison and later the final fare use it |
| The estimate | `POST /catalog/estimates`, for a signed-in rider alone. Three tables: the route, a fare for each type, and the requests that count for the limit |
| Interfaces | `IFareRules`, `IFares` and `IEstimates` in `src/Taxi.Shared/Catalog/`, `DamascusTime` in `src/Taxi.Shared/Primitives/`. `ICatalogUse` has a `Reason` |
| Settings and codes | `cfg.fare.currency`, `cfg.fare.rounding_unit`, `cfg.fare.estimate_ttl_min`. Four new codes, and the first use of three that were in the table |
| Pages | `/admin/fare-rules`: the list, a draft with its comparison, a new draft from a version, the deletion, the publication, the withdrawal |
| Tests | Server: 1,444 under each culture. New classes: the calculation and the time of Damascus without a server; the versions, what is in force, the overlap, the estimate, its life and its log with a database; the pages |
| Trial | A part of `tools/browser_records.py`, which `tools/browser_trial.py` runs |
| Documents | Guide, conventions, glossary, settings, screens, compliance, F-02, F-04, F-15, F-27, C-08, C-15. D-283 to D-307, Q-114 to Q-120 |

No package, no library and no image is new. The two migrations `FareRules` and `Estimates` only add tables.

## 3. Acceptance criteria of PLAN-15

| ID | Result | Evidence |
| --- | --- | --- |
| AC-15-a | Pass | Progress log, P-0 |
| AC-15-b | Pass | `f5a3886`. The read-only files have no difference to it |
| AC-15-c | Pass | Progress log, P-2 |
| AC-15-d | Pass | Section 9 |
| AC-15-e | Pass | `FareRuleTests` |
| AC-15-f | Pass | `FareRuleInForceTests`, with a clock that the test moves |
| AC-15-g | Pass | `ZoneOverlapTests` |
| AC-15-h | Pass | `FareCalculationTests`, under both cultures |
| AC-15-i | Pass | `FareRulePageTests` for the deletion, `ZoneOverlapTests` for 25 pairs of publications at one moment |
| AC-15-j | Pass | `EstimateTests` |
| AC-15-k, AC-15-l | Pass | `EstimateLifeTests`, `FareRuleInForceTests` |
| AC-15-m | Pass | `FareRuleInForceTests` |
| AC-15-n | Pass | `DamascusTimeTests`, `TypedFormTests` |
| AC-15-o, AC-15-p, AC-15-q | Pass | `FareRulePageTests` with each of the five roles, `RecordPageTests`, ARCH-11 and ARCH-12 |
| AC-15-r | Pass | `FareRuleTests` |
| AC-15-s | Pass | `PanelBaseTests`, `FareRulePageTests`. The pictures of the trial show the same |
| AC-15-t | Pass | `EstimateLeakTests`, `RecordLeakTests` |
| AC-15-u | Pass | Of the apps only the client and its test differ from `main`. Nothing in `deploy/`, no permission, no role. The stages `apps` and `deploy` |
| AC-15-v | Pass | `python tools/db.py check` in the stage `server` |
| AC-15-w | Pass, by a trial and by no test | Section 10 |
| AC-15-x | Pass | 24 of 24, job `spec` |
| AC-15-y | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

Each new rule was broken once in a copy outside the repository, 25 in all, and at least one test noticed each of them. The list is in the progress log.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-04/AC-1 to AC-4 | Built, and tested through the path |
| F-04/AC-5, AC-8 | `IEstimates` refuses so. PLAN-16 completes them with the request of a trip |
| F-04/AC-6 | The answer is built. The button comes with PLAN-24 |
| F-04/AC-7 | PLAN-24 |
| F-02/AC-1, AC-2, AC-4 | The answer has the types in their order, with the name in the language of the request. PLAN-24 shows them |
| F-02/AC-3 | Built, and tested |
| F-02/AC-5 | `IEstimates` refuses so. PLAN-16 completes it |
| F-02/AC-6 | Built for the one path that took the place of the list |
| F-15/AC-1 | The type and its fare rule are built. PLAN-24 shows them to the rider |
| F-15/AC-4, AC-5, AC-6, AC-9 | Built, and tested on the pages |
| C-08/AC-1, AC-2, AC-4, AC-5 | Built, and tested |
| C-08/AC-3 | `IFares` answers for a version that has ended. PLAN-16 stores the version of a trip, PLAN-21 calculates its final fare |
| C-08/AC-6, AC-7, AC-8 | `IFareRules.ListPublishedAsync` has the content. The price page is PLAN-39 |
| C-08/AC-9 to AC-11 | The plan of the coupons |

## 5. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/18>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

| Run | Commit | Result |
| --- | --- | --- |
| [51872706174](https://github.com/omardefdev/taxi/actions/runs/51872706174), request | `aaac33c` | **Green:** `spec` 6 s, `server` 7:18 under `ar-SA` and 6:46 under `en-US`, `apps` 4:44, `secrets` 8 s, `deploy` 5:34 |

No job took more than 12 minutes. On this computer `python tools/ci.py all` took 6:42: `server` 136 s for both cultures, `apps` 55 s, `deploy` 211 s.

## 6. Choices of PLAN-15 section 7

| Choice | Taken |
| --- | --- |
| 1, 2 | D-283 one table with five amounts and one code. D-285 the number is the largest one of the series and one more, inside the lock of the catalog, with two unique indexes behind it. D-291 the tables of an estimate |
| 3 | D-296 the three interfaces |
| 4, 5 | D-297 three hours ahead of UTC stand in the code. D-298 every field is a text, and a comma in an amount is refused |
| 6, 7 | D-299 the newest version first, three filters. D-301 the proposed sample trips stay |
| 8, 9 | D-292 the database counts, the requests of one rider one after the other. D-293 every server deletes once in a minute, and a server of the tests does not |
| 10 | D-306 one pool of connections for each test database |
| 11, 12 | D-290 `pickup` and `dropoff`, `EstimateFares`. D-302 the page of the zones does not say which types a zone carries |
| 13 | D-303 no proposed limit moved |
| 14, 15, 16 | D-304 the words. D-305 two migrations. D-307 the trial does not run against an environment |

Beside them: D-284 a start is a moment and no day, D-286 a change that comes too late is told so first, D-287 nothing about prices is copied into the memory of a server, D-288 a zone carries a fare from the publication until the withdrawal, D-289 a refusal says what uses a record, D-294 and D-295 the calculation and its parts, D-300 pages of a record with states.

## 7. Where this plan left PLAN-15 section 3

Nowhere. Two points say more than the plan did:

- **The rule about zones needs no clock (3.5).** Among the published versions of a series one is always in force or still to start. So a zone carries a type exactly when it has a published version for it.
- **An answer without items is not stored (3.8).** Nobody could ask for its places again.

## 8. The first try

No fact of PLAN-15 section 2 was wrong. What the tries showed:

| Try | Found |
| --- | --- |
| Time | This computer and the image of the server know no summer time of Damascus. The code does not ask them |
| Decimals | Decimals alone are not enough. 20 seconds at 0.15 for a minute are exactly 0.05, and 20 / 60 × 0.15 is a little less, so a half would go down. Nothing is divided before the last step |
| Database | A plain unique index lets two versions for all zones start at one moment. `NULLS NOT DISTINCT` refuses the second one |
| Client | A list of `Money` alone is an array that the client cannot read, so an item is an object |

## 9. The ports of the tests

Windows has 16,384 ports for connections and keeps the port of a closed one for two minutes.

| Stage `server`, both cultures | Closed connections at its end | Free ports |
| --- | --- | --- |
| Before the plan | 10,595 | about 5,600 |
| After P-3, two runs one after the other | 1,141 and 2,288 | 15,278 and 14,211 |
| At the end, with the 142 new tests | 3,106 | 13,404 |

What brought it down: all servers and queries of a test database share one pool of connections, and an idle connection waits 20 seconds for its next use. One test hoped for 300 ms and failed now and then. It waits for what it needs now, and checks the same. No test is gone and none is weaker. The code of the server did not change for this.

## 10. The trial in a browser, which is no test

Chrome 159 on this computer: 1,070 requests, no breach of the content policy. The agent looked at all 59 pictures.

| Done, in Arabic and in English | Refused, in Arabic and in English |
| --- | --- |
| An accountant prepares a draft, with the digits of the language, and sees the comparison | An amount with three decimals |
| An administrator publishes it, makes a second version from it, compares both and publishes it as well | The accountant finds no way to publish, and the address of the publication is closed to them |
| The administrator withdraws the second version with a reason | A publication without a reference: the browser holds it back, and the server refuses a space |

The first pictures showed five mistakes, which are repaired. The gravest: an Arabic sentence showed the example of a day from its end to its start.

## 11. Questions

| New question | Owner, before |
| --- | --- |
| Q-114: may two zones with equal prices overlap | Team, PLAN-44 |
| Q-115: must some time lie between a publication and its start | Authority, PLAN-39 |
| Q-116: may one estimate start several trips | Team, PLAN-16 |
| Q-117: do the life of an estimate and the limit of a rider fit | Team, PLAN-41 |
| Q-118: which sample trips show the town well | Team, PLAN-44 |
| Q-119: what happens to the fares when the currency code changes | Team, PLAN-42 |
| Q-120: how does a zone stop having a fare of its own | Team, PLAN-44 |

Two questions of the company are still open, and this plan built their defaults: **Q-05**, the currency and the rounding, and **Q-06**, whether prices differ by zone and by the time of the day. Prices by zone work. Prices by the time of the day do not exist. Q-110 of the team is open too: the smallest overlap still counts as one.

## 12. What is on the computer now

| What | How it goes |
| --- | --- |
| 59 pictures of the trial in `build/browser_trial/`, 13 MB, which git ignores | Delete the folder |
| The base image `mcr.microsoft.com/dotnet/aspnet` by the digest of `deploy/server/Dockerfile`. The stage `deploy` uses it as well | `docker image rm` with its identifier |
| 184 small folders of the .NET SDK in the folder for temporary files, 2 MB, beside 1,468 older ones | Windows clears that folder with "Disk Cleanup" |
| The store of Docker for builds, which the stage `deploy` fills. It also holds what other projects of the owner built | `docker builder prune` |

Nothing that the plan started still runs, and nothing was installed. The images of its own runs, the scratch copies, both profiles of the browser and the database of P-2 are gone. What earlier plans left is as it was.

## 13. What a later plan must know

- **PLAN-16:** a request names an estimate and nothing else. `IEstimates.GetAsync` gives both places, the route, the type, the fare, and the version with its number, or refuses with `common.not_found`, `catalog.estimate_expired` or `catalog.service_type_unavailable`. Reading does not use an estimate up: see Q-116. Copy what the trip needs, because the estimate is deleted an hour after its end. The code `catalog.outside_service_area` is declared.
- **PLAN-20:** `Fare` has the flag-fall, the distance, the time, the minimum and the rounding. The rounding can be below zero.
- **PLAN-21:** `IFares.FindAsync` calculates with the version of the trip, also when it has ended. `cfg.fare.match_confidence_min_pct` and `cfg.fare.difference_alert_pct` wait for this plan.
- **PLAN-24:** `estimateFares` of the client. No items means that no type is offered there. Failures: `common.validation_failed`, `common.rate_limited` with the time to wait, `catalog.outside_service_area`, `catalog.route_not_found`, `common.temporarily_unavailable`.
- **PLAN-39:** `IFareRules.ListPublishedAsync` has what is in force and what starts later, and never a draft or a withdrawn version.
- **PLAN-41:** 30 requests in 5 minutes for a rider, an estimate for 10 minutes and its places for 60 minutes more.
- **PLAN-43:** one estimate asks the route service once. It asks the database for the count of the rider under a lock, the service area, the zones of the place, the versions in force and the service types, and it writes one route with its fares. With 100,000 versions the question for what is in force took 54 ms.

## 14. Readiness

**PLAN-16 can start.** Before it: Q-02, Q-03, Q-04 and Q-33 of the company, and Q-116 of the team.

Then PLAN-17: Q-18, Q-59, Q-85, Q-89. PLAN-18: Q-27, Q-28. PLAN-19: Q-20. PLAN-20: Q-08, Q-32. PLAN-25: Q-36, Q-109. PLAN-33: Q-62, Q-108, Q-111. PLAN-39: Q-44, Q-115. PLAN-41, PLAN-42 and PLAN-44 have Q-117, Q-119, and Q-114, Q-118 and Q-120 beside the ones they had.

## 15. Timing

Start 2026-12-26 02:15 Damascus time. This file: 03:52 on the same day. No time was spent waiting for the owner. The run above used 25 minutes of the pipeline, or 28 with each job rounded up. The whole number is in the answer to the owner.
