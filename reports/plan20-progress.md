# PLAN-20 — Progress log

| | |
| --- | --- |
| Start | 2026-12-29 19:06, Damascus time |
| Branch | `plan-20-trip-code-invoice-rating`, from `2c13bfb` |
| Input commit (AC-20-a) | `204357b` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done. The pipeline passed in its second run (below) |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done, in one commit with P-5 to P-13: the tables, the steps and the answers of the module `Trips` do not build without each other |
| P-4 | Done. The rule, the question for a name, and the notification of an acceptance. The name in the trip came with P-3 |
| P-5 | Done, with P-3 |
| P-6 | Done. The words for staff came first, with P-7 |
| P-7 | Done. The kind and its text came first, with P-6 |
| P-8 | Done, with P-3 |
| P-9 | Done, with P-3 |
| P-10 | Done, with P-3 |
| P-11 | Done, with P-3 |
| P-12 | Done, with P-3 |
| P-13 | Done, with P-3 |
| P-14 | Done. No tool had to learn anything |
| P-15 | Done. The trial passed twice (below) |
| P-16 | Done. The test that reads the log came with P-13, because it plays the parts of the new module (below) |
| P-17 | Done. 278 tests of the tools, and the stage `deploy`. Under `deploy/` only a name in a list and a reader of a test changed, so no rehearsal was needed |
| P-18 | Done. 24 of 24. D-484 to D-510, Q-155 to Q-160 |
| P-19 | Done. The pipeline passed here at the fourth try (below), and the scan for secrets found nothing in the whole history. The request is [omardefdev/taxi#36](https://github.com/omardefdev/taxi/pull/36) |
| P-20 | The final report is written. The merge follows the checks of its commit |
| P-21 | Not yet: the message that started this plan did not name the test environment |

## P-0 (AC-20-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-20` |
| `main` | Equals `origin/main` at `2c13bfb`. The tree had the two input files of this plan and nothing else |
| The last run on `main` | [52462504440](https://github.com/omardefdev/taxi/actions/runs/52462504440), green, with `apk`. `map` and `release` did not run, as they should |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3, `gh` signed in |
| The folder of PLAN-19 | `C:\taxi-plan19` holds scratch scripts, logs and drafts, and nobody changed it since that plan. Its removal was refused on this computer, so it stays. The command stands in the final reply |
| What stood on the computer | Containers of other projects of the owner run. The database of the development stands still. All of it stays |

| `python tools/ci.py all` | Result |
| --- | --- |
| 1 | **Failed**, 2,294 of 2,296 tests in the culture `en-US`, after 2,296 of 2,296 in `ar-SA`. The two were `FastStoreTests.A_store_that_hangs_costs_one_wait_of_two_seconds_and_no_second_one` (4.1 s in place of at most 4) and `StoreAwayTests.After_its_return_every_driver_who_sends_is_known_again_and_nobody_was_lost`. Both measure times, and at that minute a scratch database of P-2 wrote a million trips on the same computer |
| 2, with nothing beside it | **Passed**: 2,296 of 2,296 tests in each culture, and the stages `apps` and `deploy`, in 860 s |

The first run was disturbed by this plan and not by the tests, and neither of the two failed again. So P-3 has no test to repair.

## P-2 First try (AC-20-b)

Everything ran in scratch copies and in one more database in `C:\taxi-plan20`. The container of that database is removed.

| Try | What it showed |
| --- | --- |
| 1 Ports and time | The stage `server` took 601 s. The free ports never fell below 12,536 of 16,384 during the whole pipeline, and 16,086 were free at its end |
| 2 The key ring | Four digits become a text of 134 signs. 1,000 openings take 7 to 16 ms, and 1,000 sealings 14 ms. With the purpose of another trip it does not open. A second server on the same database opens it, one with another key of the panel does not, and it works when nobody has opened the panel before |
| 3 A free code | See the table below. **Taken: the memory of the server with a number that grows** |
| 4 The locks | 1,000 pairs in two orders: all 1,000 ended with `40P01`. In one order: none. The same was found later in the step of today: the trip event was stored before the row of the trip, and 100 of 100 races with somebody who holds the row ended in a deadlock. The row comes first now, and none does |
| 5 A wrong attempt | The transaction that takes the attempt is stored, and the refusal follows. 100 wrong codes at one moment: 5 compared, 95 locked, one alert |
| 6 The invoice numbers | A trigger of the database gives the next number in a turn. 103 completions with one refused, one rolled back and one sent twice: 1 to 101 without a gap, half of them after 394 ms and the last after 770 ms. The same through the path with its kept answer |
| 7 An ended trip | The stage passed with the trigger. No code of today changes a trip after its end |
| 8 The history | A million trips. Without indexes 346 to 371 ms for a rider and 56 to 71 ms for a driver. With three partial indexes 1.3 ms for a rider, and 1.1 ms for a driver with both sources, for the first part and the next one |
| 9 The average | 20,200 ratings of one driver among 200,000: 22.9 ms without an index, 11.3 ms with one for the driver, 3.0 ms when the index holds the stars |
| 10 The text of the SMS | The new Arabic text has 39 signs without its values. With 4 digits it is one SMS as long as the first name and the plate have 20 signs together, and 18 with 6 digits. The one of today allows 17. A name of 30 signs with a plate of 20 needs two SMS, and never three. The English text with Latin values is always one |
| 11 The SMS after the transaction | With a provider that holds everybody 50 acceptances go on. A server that stops before the SMS leaves it to the next one. One that stops while it hands it over leaves `Sending`, and nobody sends it again |
| 12 The page `/dev/sms` | All three programs took the plate `123456` for a verification code. The cell with the kind tells the rows apart |
| 13 First names | 43 invented names. One was wrong, «عبد. الكريم» with a point, so signs beside a word do not count now |
| 14 The descriptions | A number with a decimal, a list of criteria, a new value and an event without data need no change of a tool. A value that the client does not know becomes `unknown`, and an unknown event is passed over |
| 15 The way back | The version `2c13bfb` runs on the new tables: a request, an acceptance, an arrival, a trip that is given back, and a cancellation. A trip that it accepted has no code, so the new version answers `trips.code_locked`, and staff issue one |
| 16 The trial | A zone, a vehicle type, a service type, a vehicle and a fare rule, in this order, through the services of the panel. A version counts from the next full minute on. The live build of the maps works: `python tools/maps.py start` took 44 s, and both services answered |

50 acceptances at one moment, the middle one, in three runs:

| Way | No other open code | 1,000 | 3,000 |
| --- | --- | --- | --- |
| Open all codes in the turn | 184 ms | 501 ms | 911 ms |
| Open them before the transaction | 181 ms | 310 ms | 524 ms |
| **Keep what was opened, and read only what is new** | 240, 272, 215 ms | 225, 219, 211 ms | 229, 263, 228 ms |
| A fingerprint of each code with a key | 17 to 24 ms | 20 to 32 ms | 16 to 24 ms |

The last acceptance waited 380 to 490 ms, and each one holds the turn for some 5 ms. The fingerprint is the fastest and needs one more key that somebody has to keep and to change. Fifty acceptances at one moment are far more than this company will have, so it is not worth a key.

**No fact of PLAN-20 section 2 was wrong.** One was missing: in which order a step stores its trip event and its trip (try 4).

## P-15 The trials on this computer (AC-20-t)

| What | Time |
| --- | --- |
| `python tools/maps.py start` | 49 s |
| `python tools/live_trial.py trip`, the first run | Passed in 96 s. The estimate came after 45 s, when the fare rule counted |
| The second run | Passed in 52 s. The records were there, and the estimate came after 10 s |
| A third one after the last change of the server | Passed in 52 s |
| `python tools/live_trial.py`, the usual three | Passed in 177 s |

The map services did not run before this plan, and they are stopped and removed.

## P-16 What must not have changed

- No file of `apps/` changed, no page of the panel, neither the list of the permissions nor the roles, no state and no way between two states. `python tools/db.py check` passed, and both migrations only add.
- The version `2c13bfb` on the new tables was tried in P-2 (try 15).

## Rules that were broken on purpose

66 rules were broken in copies outside the repository, one at a time: 62 in the server, and four in the tools and on the host. The tests noticed 61 of them at once, and the other five after a change of the tests:

| What the tests did not notice | What they do now |
| --- | --- |
| The search upwards for a free code loses the zeros in front, so `0007` becomes `7` | The only free code of `TripCodeTests` begins with zeros |
| The first name of the driver stays in a trip that he gave back | `TripGuardTests` looks at it |
| A completed trip shows the average of its driver | `TripRatingTests` reads the trip again after the fifth rating. Before that there was no average to see |
| Two tests waited for ever: the one of the ten seconds for an SMS, and the one that reads the history in parts of one trip | Both have an end and fail |

## P-19 The pipeline on this computer

| `python tools/ci.py all` | Result |
| --- | --- |
| 1 | **Failed**, 2,486 of 2,488 tests in the culture `ar-SA`. The rule that one function sets the state of a trip allows no `ExecuteUpdate` in the module `Trips`, and four statements about the codes used it. They are plain SQL now, as the others in both files are, and the rule stays as it was. `06-settings.md` called the scope of the attempts `per trip code`, which the test of the settings does not know. It is `per code` now, as for the verification code. The four statements were broken once more in copies, and the tests noticed each |
| 2 | **Failed** in the stage `apps`, after `server` had passed with 2,488 of 2,488 tests in each culture, in 823 s. The test that calls every operation of the client did not know the three new ones, and P-14 had not run this stage. It calls them now, and `apps` and `deploy` passed alone |
| 3 | **Failed**, 2,487 of 2,488 tests in the culture `en-US`, after 2,488 of 2,488 in `ar-SA`. `EventServerTests.Two_servers_on_one_database_share_the_events_and_keep_the_order_of_each_key` is a test of PLAN-04. It found one server alone at work: on a busy computer the second one started half a second later, when nothing was left. No event goes on now before both servers have begun |
| 4 | **Passed**: 2,488 of 2,488 tests in each culture. `spec` 1 s, `server` 833 s, `apps` 71 s, `deploy` 131 s |

Test 3 was tried in copies. With a second server that comes two seconds late the old form fails and the new one passes. With one server that does all the work the new one fails too.

At GitHub the first run of the request passed. The second one, after a commit with this log and the final report, **failed** in `server (ar-SA)` with 2,487 of 2,488: `StaffAlertTests.Each_reason_reaches_the_two_roles_that_assign_trips_once_and_nobody_else`. The test moves its clock by 32 minutes, a staff session ends after 30 without a request, and every ten seconds of real time the server closes the connections of such sessions. It is right, and the test was not: on a slow computer this came before the last alert. The idle time is 120 minutes for this test now, and it looks that each connection is still open at its end.

It was tried in copies, with a pause of 11 seconds after the last move of the clock. The old form fails at the same line as at GitHub, also in the version before this plan. The new one passes. Without the longer idle time the look at the connections fails.

The third run **failed** in `deploy`, after both server jobs had passed: `test_a_rider_signs_in_with_the_code_of_the_page_of_the_team` got 503 from the proxy. The test before it, of PLAN-19, starts the server anew and waited until a push was out. The proxy looks every two seconds whether the server is there. Over 12 new starts in a copy the push was out 4 times while the proxy still refused. The test waits for the server behind the proxy too now, as its neighbour does, and then 12 of 12 were right.

The integration tests of one culture had grown from 283 to 410 s, and the class with the seven races of the codes ran from the first second to the last. It is three classes now, which run side by side, with the same hundred races for each pair.

| Free ports of 16,384 | At the end of the stage `server` | The fewest during the pipeline |
| --- | --- | --- |
| Before the plan | 14,943 | 12,536 |
| Try 2 | 15,400 | 13,099 |
| Try 4 | 15,509 | 13,130 |
| The stage `server` alone, on `c28b429`: 2,488 of 2,488 in each culture, 836 s | 15,393 | 13,172 |

What the request holds: 120 files of source, tests, tools and descriptions beside the documents. The largest new files are the two that EF Core writes beside the migrations, with 786 lines each.
