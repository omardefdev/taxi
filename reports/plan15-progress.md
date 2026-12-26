# PLAN-15 — Progress log

| | |
| --- | --- |
| Start | 2026-12-26 02:15, Damascus time |
| Branch | `plan-15-fare-rules-estimate`, from `3245ae8` |
| Input commit (AC-15-b) | `f5a3886` |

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

## P-0 (AC-15-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-15` |
| `main` | Equals `origin/main` at `3245ae8`, the merge of PLAN-14 |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/51779998772>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| Browsers | Chrome 159.0.8154.113, Edge 159.0.4402.78. None was started |
| The four stages of `python tools/ci.py all` | Passed on the untouched tree. They ran side by side, each as a call of its own: `spec` 0 s, `server` 194 s with 1,302 tests in each culture, `apps` 187 s, `deploy` 149 s |

Another project of the owner runs containers on this computer. They are not touched.

## P-2 (AC-15-c)

No fact of PLAN-15 §2 was wrong. What each try showed:

| Try | Found |
| --- | --- |
| 1. The time | This computer and the image of the server (`aspnet:10.0-noble-chiseled-extra`, by the digest of `deploy/server/Dockerfile`) both give +03:00 for `Asia/Damascus` on 2027-01-15 and on 2027-07-15, under both cultures. `DamascusTime` still has the three hours as a number of its own: then no old data of a computer can move a start |
| 2. The decimals | Every row of §3.6 and the row with the fraction come out right. A binary fraction differs: 0.10 at the start, 0.70 for a kilometre, unit 0.10 and 500 m give 0.45, so 0.50, and a binary fraction gives 0.4. The same with 2.30 for a kilometre and 1,500 m: 3.60 against 3.5 |
| 2. A division | Decimals alone are not enough. 20 seconds at 0.15 for a minute are exactly 0.05, but 20 / 60 × 0.15 is 0.04999… also with decimals. So nothing is divided before the last step, and the multiple comes from a remainder, which is exact |
| 2. `Money` | Refuses an amount with three decimals |
| 3. The database | A plain unique index lets two published rows without a zone and with the same start stand together. With `NULLS NOT DISTINCT` it refuses the second one. With 100,000 rows, what is in force comes in 54 ms with one row for each series, and in 993 ms with the question for a later row |
| 4. Entity Framework | The conventions make two columns of each `Money`. The plainest table has five amounts `numeric(18,2)` and one `currency character(3)` |
| 5. The form | A new kind of field is a member of `PanelFieldKind` and a method of `TypedForm`. `Digits` knows the digits alone, so the field of an amount reads the Arabic decimal sign itself |
| 6. Work by itself | The loops of the module Admin show the way: a class with one round, and a hosted service that repeats it with a time that an option holds. The time comes from the clock of the server |
| 7. The ports | See P-3 |
| 8. A route in a test | `PlayedMapService` answers with a recorded body or a body of the test, with "no road", with a status, or not at all |
| 9. The path and the client | One new path. Only `api/openapi.v1.json` and the written client change. A list of `Money` alone is an array that the client cannot read, so an item is an object that has a `Money` |
| 10. The limit | The sign-in reads the times of the last requests, the newest first. The one that stands on the place of the limit says when the next request works |

The database, its container and the scratch programs of this step are gone. The image of the server stays, because the stage `deploy` uses it as well.

## P-3 (AC-15-d)

Windows keeps the port of a closed connection for two minutes. It has 16,384 of them. The stage `server` was measured with `netstat` right after its end.

| Way, each alone, one run of the integration tests | Ports in use | Result |
| --- | --- | --- |
| Before | 5,739 | |
| One pool of connections for all servers and queries of a database | 4,393 | Taken |
| One worker of the events for each module, not two | 4,824 | Refused: a test of the audit log failed |
| An idle connection waits for its next use, not two seconds | 4,496 | Taken |
| The first and the third one together | 1,642 | Taken |

| Stage `server`, both cultures | Closed connections that hold a port at its end | Ports that are free |
| --- | --- | --- |
| Before the plan | 10,595 | about 5,600 |
| After it, the first run | 1,141 | 15,278 |
| After it, a second run at once | 2,288 | 14,211 |

- A pool ends with its test class. An idle connection of a database that nobody closes goes after 20 seconds.
- The most connections at one time were 582. With 600 allowed ones, a first try with 30 seconds reached the limit and failed. The container of the tests allows 900 now.
- **A test that was not sure.** `StopTests.A_request_whose_body_is_still_on_its_way_is_told_to_come_again` failed in two of five runs. It waited 300 ms and hoped that the server had begun to read the body. With no wait at all it fails with the same words every time, so the wait was the reason and not the pools: the test has no database. It now waits until the server has read the first part, and it checks what it checked before.
- No other test changed, and none is gone.

## P-4 (AC-15-n)

`DamascusTime`, the three settings, the four new codes with the three that the table had, and the fields for an amount, a day and a time of the day. Each field is a text, because a field of the browser for a day or a number drops the Arabic digits before the server sees them. A comma in an amount is refused: it stands for two things.

The scope of `cfg.fare.rounding_unit` was a sentence in the table of the settings. It is `global` now, as the comparison of the settings needs it, and the sentence went into the column of the unit.

## P-5 (AC-15-h)

`FareCalculation` in the Domain of `Catalog`, with 18 cases: each row of the table, the row with the fraction, both binary cases, the third of a minute, the largest amounts with the longest route, and 3,000 distances against whole numbers.

## P-6 (AC-15-e, AC-15-r)

The table `catalog.fare_rule_versions` with its migration `FareRules`, `IFareRules` and 13 tests. A change that comes for a fixed version is refused with `catalog.fare_rule_fixed`, also when its form is old, because that says more than that somebody was faster.

## P-7 (AC-15-f, AC-15-m)

`IFareRulesInForce` answers from the published versions, and the answer "none" of PLAN-14 is gone. `IFares` and the question for the price page are there. Each row of the two tables of PLAN-15 §3.4 is a test with a moved clock.

## P-8 (AC-15-g, AC-15-i)

- Among the published versions of a series one is always in force or still to start. So a zone carries a type exactly when it has a published version for it, and the rule needs no clock.
- The rule holds at a publication, at a change of a zone and when a zone is switched on. The refusal names the other zone in both languages.
- `ICatalogUse` can say now what uses a record, and the fare rules are the first who do. The panel shows the sentence.
- 25 pairs of publications at one moment never passed together.

## P-9 (AC-15-j, AC-15-k)

`POST /catalog/estimates` with the operation `EstimateFares`. The migration `Estimates` has three tables.

- The body has `pickup` and `dropoff`, the two words of the glossary. The rider comes from the session.
- Nobody who is outside the service area makes the server ask for a route.
- An answer without items is not stored: nothing could ask for its places again.
- A request is counted before the area and the route, one after the other for each rider. 35 requests at one moment, after one before them: 29 passed, 6 were refused, and the route service got 30 questions in all.
- An estimate is unknown from its last moment on, also while its row waits for the next round of the deletion. A server deletes once in a minute. A server of the tests does not do it by itself.
- For the app of a driver the path does not exist, as for every path of the riders: `common.not_found`.

## P-10 (AC-15-l)

`IEstimates` with its three refusals. With `IFares` a trip has what it needs from this plan.

## P-11 (AC-15-u, first half)

The description has one new path with its body and its answer, and nothing else changed. The client has `estimateFares`. The tool could write both, so it did not change. The stage `apps` passed.

## P-12 (AC-15-o)

`/admin/fare-rules` with the list, a draft, a new draft from another version, the deletion and the comparison.

- The list has the newest version first, and filters by service type, zone and state. "All zones" is a value of the filter of its own.
- `RecordPages` can now have a record that nobody can change any more, links and a table under a record, values as a text that differ from the form, and a page before a step to another state. The five earlier kinds of pages changed only the signature of one method.
- The zone of a draft must be chosen. An empty choice would count as all zones, and nobody said that.
- A day without a time is refused, and so is a time without a day. The form offers 00:00, so that one alone says nothing.
- After a refusal of a save the page shows what was typed. If somebody else changed the draft or published it, the page shows what is stored.

## P-13 (AC-15-p, AC-15-q, AC-15-s)

- The page before a publication shows the version, the comparison and the reference. The one before a withdrawal asks for the reason.
- An address of a step that the state does not allow leads to the version.
- Each of the five roles is a test. A `POST` without the permission changes nothing and stands in the audit log.
- The page of the zones does not say which fare rules a zone has. The list of the fare rules has a filter for the zone, and a refusal names the other zone.
- The fare rules are in the list of the tests that run for every kind of record.

## P-14 (AC-15-t, AC-15-u, AC-15-v)

- `EstimateLeakTests` asks ten times: with success, outside the service area, without a road, with a route service that fails in three ways, with three wrong bodies and without a session. No part of a place or of a route is in the log at its finest level. The same test sees that the route service got the places and that the database has them.
- `RecordLeakTests` sends the forms of a fare rule as well: a draft with its refusals, a publication and a withdrawal.
- Compared with `main`: of the apps only the client and its test changed. Nothing under `deploy/` changed, no permission and no role. The new migrations are `FareRules` and `Estimates` of the module `Catalog`, and both only add tables.
- `python tools/db.py check`, `python tools/spec_check.py` (24 of 24) and the stage `deploy` passed.
