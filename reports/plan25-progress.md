# PLAN-25 progress log

One line for each step, with what a later step or a second session needs. Start: 2027-01-01, 12:24 Damascus time.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-16 |
| P-1 Branch and input commit | Done | `a1fda08` |
| P-2 First try | Done | with the commits of P-3 to P-13: the change was built in a copy first |
| P-3 The setting | Done | `c4af460` for the test of an earlier plan, `35b0d9f` |
| P-4 The number of the other party | Done | `2b66c90` |
| P-5 The description, the client, the played server | Done | `0562d48` |
| P-6 to P-12 The app | Done | `2dea8c8`, one commit for the seven: one screen and its state, built together in the copy of P-2. `bd8dbfd` for one button of P-9, `08f9762` for one comparison of P-10 |
| P-13 The trial | Done | `d90dacc` |
| P-14 What must not have changed | Done | nothing to change |
| P-15 Guide, specification, decisions, questions | Done | `5b0900e` |
| P-16 Pipeline, request and checks | Done, and AC-25-w fails in one point: no run of `ci.py all` passed as a whole here | the commit of this log before the last one |
| P-17 Final report and merge | This file ends before the merge | the last commit of the branch |
| P-18 The test environment | Not yet: no message of the owner names it | |

The owner sent the prompt alone. No message names the test environment in words of its own, and none holds a word about a merge without checks of GitHub, or about a change or a restart of the neighbour.

## P-0 Preflight (AC-25-a)

- `main` = `origin/main` = `6e590755fe5d9812c9436964725db66fbbedcf21`. The tree held the two input files and nothing else. No branch `owner-decisions-before-plan-25` exists.
- The last run on `main`, 53078258792 at `6e59075`, is green in every job that ran, with `apk`: `spec` 5 s, `secrets` 10 s, `server (checks)` 133 s, `server (ar-SA)` 685 s, `server (en-US)` 990 s, `apps` 277 s, `deploy` 245 s, `apk` 305 s. The jobs `map` and `release` did not run, as they should.
- `gh` is signed in. Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3. The computer has 32 processors and had started last on 2026-12-31 at 17:10. 11.7 of its 31.7 GB of memory were free, and 16 containers of other projects ran there.
- The whole pipeline before any change:

| Part | Result | Seconds |
| --- | --- | --- |
| `spec` | 24 of 24 | 1 |
| `server ar-SA` | 2,828 of 2,828 | 467 |
| `server en-US`, first run | **2,827 of 2,828** | 453 |
| `server en-US`, second run | 2,828 of 2,828 | 540 |
| `apps` | Passed | 265 |
| `deploy` | Passed | 166 |
| `apk` | Passed | 142 |

- **The one failure was chance:** `DeletedRiderTests.The_name_and_the_number_stand_nowhere_any_more` lists the keys of the fast store and then reads each. A key whose time ends between the two questions has no type any more, and the test knew no such answer. Commit `c4af460` lets it count as nothing. The test expects as much as before.
- The free ports were not counted in this step. P-16 has them.
- The test environment runs `6e590755fe5d`, the merge of PLAN-24, since 2027-01-01, 11:57. Its seven containers were healthy after the last step, its trials had passed, and the server was away for 17.9 s. No command went to the host.

## P-2 First try (AC-25-b)

Everything ran in `build/plan25`, inside the repository: a copy of `6e59075` in which the change was built first, a clean copy of `main` for the old client, and small copies for the rules that were broken on purpose.

| # | Try | What it showed |
| --- | --- | --- |
| 1 | The scratch folder | No stage reads it: every stage ran with whole copies of the repository in it |
| 2 | The number at the server | `TripSight` is the one place that says what a party sees. The first name comes from `IFirstNames`, and the number from `IAccountContacts.FindAsync`, which the SMS of a code uses already. An account that is gone gives null. `PhoneNumber` masks itself in a text |
| 3 | The answers with a trip | See below |
| 4 | The setting | It needs its declaration in the module Tracking and a row in "Limits" of `06-settings.md`. Its row with the default stood there. No row in the database and no migration. The one snapshot is in `SettingTests` |
| 5 | The description | Two members `phone`, text or null, in two types. 50 operations as before. The description of the channel has no difference. The Dart client differs in these two types alone |
| 6 | The events of a trip | See below |
| 7 | The place of a driver | One event about every 2.0 to 2.1 s. Its `sequence` is its moment in microseconds and equals `at`. The direction is null for a phone that stands, and otherwise as the driver app sent it. `driverPlace` in an answer has none |
| 8 | The route | 20 questions in a row were answered, in 11 ms in the middle and 48 ms at most. The same place twice: 0 m and 0 s. With the route service stopped: 503 `common.temporarily_unavailable` after 2.1 s. No limit of the proxy meets this path |
| 9 | The sheet at 130 percent on 360 by 640 | The code and the button that calls fit below the part that scrolls, with four digits and with eight |
| 10 | The digits | The code and the plate stand from left to right in both languages |
| 11 | The reasons | The server takes all five reasons of a rider in the search and with a driver. "Another reason" without a text or with a space: field `text`, `required`. 201 signs: `out_of_range`. A reason of a driver: `unknown_value`. A second cancellation, and one in the ride: 409 `trips.invalid_transition` |
| 12 | The payment and the rating | The total 150.00 is 100.00 + 3.22 + 2.00 + 44.78 up to the minimum + 0.00 of the rounding. With 149.00 received the answer has 1.00 uncollected. A rating does not change the `sequence` of a trip. A second one is 409 `trips.already_rated`. The end of the time for a rating could not be shown at the running server, because its moment cannot be moved there. The tests of the server with a moved clock show it |

**Every answer with a trip, and the number in it.**

| Answer | Number |
| --- | --- |
| `GET /trips/{id}`, `GET /trips/current`, `arrive`, `start`, `end`, `no-show` | The one of the other party while a driver holds the trip |
| `POST /trips`, which is kept | None: the trip searches |
| `POST /trips/{id}/cash-payment`, which is kept, and `rating` | None: the trip is completed |
| `cancel` | No body |
| `POST /driver/offers/{id}/accept` | The identifier of the trip alone |
| `GET /trips`, `GET /trips/{id}/invoice`, the offer, the notifications | Types of their own, without a number |

**The events of one trip for its rider, and the readings that they make.**

| Event | How many | Readings before | Readings now |
| --- | --- | --- | --- |
| `TripStatusChanged` | 5 from the request to the completion, with the `sequence` 3 to 7 | One each | One each |
| `NotificationCreated` | One beside most of them | None: its envelope names no trip | None, and now the code says so |
| `DriverLocationUpdated` | About 30 in a minute | One each | None |
| `TripCodeRenewed` | Only after a new code of staff | One | One |

**One fact was different from PLAN-25:** `cfg.trip.code_length` allows 4 to 6 digits, and the plan speaks of 8. The screen holds 8 all the same. No other fact of section 2 was wrong.

**An app of before PLAN-25** went through the whole trial `trip` against the new server: the clean copy of `main` with its own client. It passed in 204 s.

## P-3 to P-5 The server and the interface (AC-25-c, AC-25-d, AC-25-e, AC-25-f)

- Tests of earlier plans that changed, each by a decision: two of `TripReadingTests`, which say what the two parties read (D-608), and the snapshot of `SettingTests` (D-610).
- Each rule was broken once in the copy, and tests failed: the number always for the rider (4 tests), always for the driver (5), none in the payment (4), the setting for the driver app (3), other limits (3). A number that was planted in a log line, in an event and in a kept answer was found by `PartyNumberLeakTests` each time.

## P-6 to P-12 The app (AC-25-g to AC-25-t)

- Seven new test files of the rider app, one of `packages/core`.
- **17 screens and states are new in `playedScreens`, and five others show something else now.** All 52 pictures of a trip, in both languages and at 130 percent, were looked at: no text is cut, no button is below the edge, and the code, the plate and the amounts have their direction. They come from `python tools/pictures.py 130`.
- **47 rules of the app were broken on purpose, each in a small copy.** The tests noticed 45 at once, also a code, a number, a place and a comment in the log. The two others were noticed after their tests became sharper: a hidden app that asks for a route, and a lost signal that does.
- **The sharper test found a real fault.** After the app came back it asked for a route from the place of before, and read the trip only then. It waits for the reading now.
- Two more faults were found on the way: a covered place of the trip went on asking, because a plain `ref.listen` never rests, and a refused comment stood out of sight.
- Tests of PLAN-24 that changed, each by a decision:

| Test | What happened | Decision |
| --- | --- | --- |
| `trip_screen_test.dart`: the question before a cancellation, its "no", its failure, a cancellation that leads home, one that came too late, the same without the channel, and a driver who comes before the yes | Replaced by `cancellation_test.dart`, which has each case with the choice of a reason | D-620, D-621 |
| `trip_screen_test.dart`: a trip that has a driver says its state | Replaced by `ridden_trip_test.dart` | D-613 |
| `trip_screen_test.dart`: the wait, no driver found, a cancelled trip | They know the new words of the button and the new markers | D-617, D-620 |
| `estimate_test.dart`: the sheet shows what the rider can request | It forbids «الأجرة» for the estimate as before, and allows the name of the final fare, «الأجرة النهائية» | D-625 |
| The pictures `trip-cancel`, `trip-cancel-offline`, `trip-accepted`, `trip-completed`, `trip-cancelled` | They show what stands there now | D-613 to D-623 |

- A last look at the finished screens found one more thing: «الإبقاء على الرحلة» could be pressed while the cancellation was on its way. It is off in that moment now, with a check whose first form did not notice the fault, and whose second one was seen to fail.
- The first run of the stage `apps` in the main tree failed by that one test of `estimate_test.dart`: I had changed the sentence and not seen its rule.

## P-13 The trial (AC-25-u)

The map services did not run before, so they were started with `python tools/maps.py start`, and stopped after the trial `maps`.

| Trial | Result | Seconds |
| --- | --- | --- |
| `ride`, first run | Passed. An estimate after 10 s, 9 places without a reading of the trip, one new route in 27 s, a ride of 321 m | 129 |
| `ride`, second run | Passed. An estimate after 15 s, and the rest as before | 119 |
| `waiting` | Passed | 102 |
| `trip` | Passed | 215 |
| `maps` | Passed | 100 |
| `apps` | Passed | 69 |
| `sending` | Passed | 55 |
| `notifications` | Passed | 98 |

- The first run of `ride` in the copy of P-2 failed by a fault of the trial: its driver drove almost 3 km in half a minute, and the server refused the places as too fast. The driver drives the last 360 metres of the way now.
- No log of the app and of the server holds a place, a name, a number, a code or a token: the trial looks for them itself.
- At its start the trial ends what a failed run left open. That part has not been needed yet.

## P-14 What must not have changed (AC-25-v)

- Of the server the modules Trips and Tracking changed, and one comment in `Taxi.Shared/Identity`. No page of the panel, no list of the permissions or of the roles, no state, no way between two states and no reason changed. `apps/driver` has no changed file, and `apps/permissions.json` is as it was.
- The read-only files are as they were at `a1fda08`.
- The stage `apk` passed in 61 s: both apps have the permissions of the list and no other one. `python tools/db.py check` runs inside the stage `server` of P-16.
- The tests of the tools pass, with the new ones of `ride`.

## P-15 Guide, specification, decisions, questions (AC-25-x)

- The guide, F-05, F-07, F-09, F-11, C-05, C-15, the lifecycle, the conventions, the roles, the settings, the screens, the glossary, N-08, R-07 and R-21 say what this plan built. No header of a feature and no status of a requirement changed.
- The register has D-608 to D-630. D-586, D-597 and D-599 name what takes their place.
- Q-193 to Q-200 are new, all of `Team`. Q-36, Q-109, Q-187 and Q-190 say what is built on them. No question was closed.
- The checker passes with 24 of 24.

**First run of `python tools/ci.py all`, from 14:04:10 on: no result, one test failed.** `spec` passed in 1 s, `ar-SA` passed with 2,846 tests in 458 s, and under `en-US` 2,845 of 2,846 passed in 529 s. The one that failed is a test of an earlier plan, `AcceptanceRaceTests.One_driver_wins_each_trip(races: 1000, withStore: True)`: of its 1,000 races one loser got `503 common.temporarily_unavailable` in place of `409 dispatch.offer_no_longer_open`. The server gives this answer for every temporary fault of its database: no answer in time, a lost connection or a deadlock. The output of the run does not say which one it was, so the cause is not known. The trip still had one winner. When the run ended, ten containers that the tests of another project on this computer had started one to two minutes before were up, the load was at 85 %, and 5.9 GB of memory were free. Nothing of them was stopped. This plan changes no file of the module Dispatch.

**Second run, from 14:22:25 on: no result, another test failed.** Under `ar-SA` 2,845 of 2,846 passed in 549 s, and `EventServerTests.An_event_of_another_server_is_handled_within_two_seconds_too` missed its two seconds of real time. `AcceptanceRaceTests` passed in this run. 5.2 GB of memory were free, and eight containers of another project on this computer were started during the run: two databases, a map server, a search, a sign-in service, a file server and two helpers. The log of the test database was followed in this run and had no deadlock, which says nothing about the first run. Nothing of the other project was stopped.

Two runs, and another test in each: section 4 of the prompt asks for a third run with `DOTNET_PROCESSOR_COUNT` at 4.

**The other two stages ran on their own in between,** because they measure no real time: `apps` passed in 239 s, with 1,300 tests of the apps and packages and 291 of the tools, and `deploy` passed in 262 s.

**Third run of the stage `server`, from 14:42:36 on, with `DOTNET_PROCESSOR_COUNT=4`: no result, a third test failed.** Under `ar-SA` 2,845 of 2,846 passed in 624 s, and `EventServerTests.An_event_is_handled_within_two_seconds_of_its_commit` missed its two seconds. The stage ended there, so `en-US` did not run. 7.4 GB of memory were free. The trial of the other project still ran with nine containers, and its map server and one of its helpers were started anew during the run.

**What holds now.** Section 4 of the prompt says to go on, and AC-25-w fails in this point: no run of the stage `server` passed as a whole on this computer, and the three parts of `server` on GitHub are the proof. So each part of `all` passed on this computer, and never all of them in one run. What the runs show together:

| Run | `ar-SA` | `en-US` |
| --- | --- | --- |
| 1, with 8 processors | 2,846 of 2,846 in 458 s | 2,845 in 529 s, `AcceptanceRaceTests` |
| 2, with 8 | 2,845 in 549 s, `EventServerTests`, the event of another server | Did not run |
| 3, with 4 | 2,845 in 624 s, `EventServerTests`, the event of the same server | Did not run |
| 4, with 8, `python tools/ci.py server en-US` alone, from 14:57:34 on, while the request waited for its checks | Not asked for | 2,846 of 2,846 in 481 s, with the build 507 s |

- The build, the format check and `python tools/db.py check` passed in each run.
- The two classes alone passed right after it in both cultures, 6 of 6 each, in 47 and 50 s. They belong to PLAN-04 and PLAN-18, and this plan changed neither them nor what they test.
- That an event comes after two seconds under load is known from PLAN-23 and PLAN-24. The one answer 503 of the first run is new, and its cause is not known. No test was made weaker.
- 15,174 of 16,384 ports were free right after the tests of both cultures in the first run, and 15,181 after the fourth.

**The request**

- The scan for secrets passed over every commit of the branch before the first push: the archive that `ci.yml` names, checked by its hash, in the image of the .NET SDK that `deploy/server/Dockerfile` pins, without a network.
- The request holds 83 files before the final report. The largest new one is `apps/rider/test/ridden_trip_test.dart` with 429 lines.
- The branch was pushed at 14:56, and the request is number 44.
- The run 53135078845 at `2aa98c4` is green in every job: `spec` 4 s, `secrets` 7 s, `server (checks)` 133 s, `server (ar-SA)` 990 s, `server (en-US)` 938 s, `apps` 299 s, `deploy` 275 s. Two jobs took more than 14 minutes. The two new classes of this plan take 21 and 14 s alone, with the start of their database.

## P-17 Final report and merge (AC-25-y)

- The containers, the map services, the helpers of Gradle and the four images of this plan are gone, and no program of it runs. The scratch folder goes with the push of this commit.
- The merge, the run on `main` and the state of the tree stand in the answer to the owner.
