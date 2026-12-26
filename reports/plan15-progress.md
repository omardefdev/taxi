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
| P-15 | Done |
| P-16 | Done |
| P-17 | Done |
| P-18 | The report is written. The merge and the run on `main` are in the answer to the owner |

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

The first run of all tests of the server together found two tests that did not fit. One moved the clock past the end of a session when another test had moved it before. It now chooses a start two minutes ahead. The other one opens every page of the panel, and the page before a withdrawal needs a published version. All 1,061 integration tests passed in both cultures after that.

A name was wrong, too: the glossary says `PricePerKm` and `PricePerMinute`, and two fields had names of their own. They have the names of the glossary now, in the code, in the table and in the audit log.

## Each new rule was seen to fail once

A script broke one rule at a time in clones outside the repository, and ran the tests of that part. Each broken rule made at least one test fail.

| Broken rule | A test that failed |
| --- | --- |
| The clock of Damascus is two hours ahead | `A_day_and_a_time_lie_three_hours_ahead_of_utc_in_winter_and_in_summer` |
| An amount may have three decimals | `An_amount_with_a_third_decimal_or_another_sign_is_refused_with_its_field` |
| The calculation uses a binary fraction | `The_fare_and_its_parts_are_exact`, three cases |
| A half goes to the even neighbour | `Every_second_and_every_metre_gives_the_nearest_multiple`, and three rows of the table |
| A published version changes | `Each_state_allows_what_its_table_says_and_nothing_else` |
| A start in the past is published | `A_publication_needs_an_approval_and_a_start_in_the_future` |
| No reference is needed | The same, and the one of the page |
| Two versions start at one moment | `One_start_belongs_to_one_published_version_of_a_series` |
| A version is withdrawn after its start | `A_version_is_withdrawn_before_its_start_with_a_reason_and_not_after_it` |
| Who prepares may publish, in the service | `Every_call_asks_for_its_permission` |
| Who prepares may publish, on the page | `Each_role_prepares_and_publishes_what_its_permissions_say` |
| A version counts one moment too late | `The_version_with_the_latest_start_that_has_come_is_in_force` |
| The fare for all zones comes before the one of the zone | `The_rule_of_a_zone_comes_before_the_one_for_all_zones` |
| Nobody looks for an overlap | Seven tests |
| No look when a zone changes | `A_zone_that_carries_the_type_does_not_move_over_another_one` |
| A fare rule does not say that it uses its service type | `A_zone_that_would_overlap_is_refused_with_the_name_of_the_other_one`, which also deletes. The first time no test failed, so the test was extended |
| A fare rule does not say that it uses its zone | The same |
| The area is asked after the route | `Each_step_has_its_failure_in_its_order` |
| The requests of a rider do not wait for each other | `A_rider_asks_30_times_in_5_minutes_and_then_knows_how_long_to_wait` |
| Another rider reads an estimate | `Another_rider_and_an_unknown_estimate_get_nothing` |
| An estimate never ends | `An_estimate_ends_after_its_minutes_and_is_forgotten_an_hour_later` |
| The places stay | `A_server_deletes_old_estimates_by_itself` |
| A place is in the log | `After_every_kind_of_request_no_place_is_in_the_log` |
| An amount of a form is in the log | `After_every_form_with_success_and_with_a_refusal_nothing_of_what_was_typed_is_in_the_log` |
| A type counts before its version starts | `The_list_of_the_service_types_says_which_one_has_no_price_now` |

## P-15 The trial in a browser (AC-15-w)

`python tools/browser_trial.py` with Chrome 159, in Arabic and in English, on a server and a database of the trial alone. The amounts and the approvals were invented. An accountant and an administrator each had a browser with a profile of its own, and both profiles are gone.

The first run stopped at the publication: the browser holds a form back whose reference is empty, so the server was never asked. The trial now sees that the browser does this, and then sends a space, which the server refuses.

I looked at all 59 pictures. Those of the fare rules showed five things, which are repaired:

| What a picture showed | Now |
| --- | --- |
| The Arabic words beside the day showed `2027-03-01` from its end to its start, so the example taught the wrong order | The day stands between two signs that keep its direction, and so does an amount with its code |
| "6 دقيقة", which is wrong Arabic | «2 كم، 6 د» |
| The missing reference was marked twice on the page before a publication | What a step asks for stands in its field alone |
| The day and the time stood on the other side than the amounts | All on one side |
| Amounts and states broke into two lines in the English list, and the fields of a draft were as wide as the page | One line each, and the fields have their usual width |

After the repairs the whole trial ran again and passed: the direction, the words, the amounts with their code, the starts in the time of Damascus and the comparison are right in both languages. The comparison was calculated by hand once: 7 km in 18 minutes are 3,795.25, and so 3,800.

## P-16 (AC-15-x)

The guide, the specification, 25 decisions (D-283 to D-307) and 7 questions (Q-114 to Q-120). `Q-05`, `Q-06` and `Q-110` stay open, and each says that this plan built on its default. The checker passes, 24 of 24.

## P-17 (AC-15-d)

`python tools/ci.py all` passed at `aaac33c`: `spec` 0 s, `server` 136 s, `apps` 55 s, `deploy` 211 s. The stage `server` has 1,444 tests in each culture, 142 more than before the plan.

The stage `server` ran once more, in 134 s, and the ports were counted right after its end as in P-3: 3,106 closed connections, and **13,404 of the 16,384 ports free**. That is more than after P-3, because the tests of this plan came after that count. It is less than a third of the 10,595 before the plan.

The request holds no picture and no profile of a browser. Its largest new file is the generated part of the migration `Estimates`, with 724 lines.

Request <https://github.com/omardefdev/taxi/pull/18>. Its first run, [51872706174](https://github.com/omardefdev/taxi/actions/runs/51872706174), is green in all six jobs.
