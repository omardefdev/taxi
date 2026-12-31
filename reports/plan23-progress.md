# PLAN-23 progress log

One line for each step, with what a later step or a second session needs. Start: 2026-12-31, 09:47 Damascus time. The run stood still from 10:02 to 10:25.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-2 |
| P-1 Branch and input commit | Done | `a28531d` |
| P-2 First try | Done | `git log`, with "P-2" |
| P-3 The codes, the setting, the table | Done. First a test that took a random hash for a place, alone | `24fea85`, `e3f6a39` |
| P-4 The saved addresses at the server | Done | `e315a3d` |
| P-5 The deletion, the races, the leaks | Done | `4761649` |
| P-6 The core of the apps | Done | `5b59534` |
| P-7 The member for the location | Done | `cb5be41` |
| P-8 The two permissions | Done | `2e06565` |
| P-9 The marker | Done. The apps have one mode of the theme, the light one, so its picture is tried in that one | `33edc91` |
| P-10 to P-13 The main map, the search, the trip points, the saved addresses | Done, in one commit: the search opens the pin and the form of an address, and the form opens the search | `3af159f` |
| P-14 Places, leaks, pictures, rules | Done | `fc51843` |
| P-15 The trial | Done, see below | `git log`, with "P-15" |
| P-16 What must not have changed | Done, see below | with P-17 |
| P-17 Guide, specification, decisions, questions | Done: D-555 to D-580, Q-176 to Q-184, the checker passes with 24 of 24 | `git log`, with "P-17" |

The owner sent the prompt first and the plan after it. No message names the test environment, and none holds a word about a merge without checks of GitHub, or about a change or a restart of the neighbour.

## P-0 Preflight (AC-23-a)

- `main` = `origin/main` = `5df693cf842d82fb654e8866ae22ab60ce435b58`. The tree held the two input files and nothing else. No branch `owner-decisions-before-plan-23` exists, and no request was open.
- The last run on `main`, 52874981834 at `5df693c`, is green in every job that ran, with `apk`. The jobs `map` and `release` did not run, as they should.
- `gh` is signed in. Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3.
- `python tools/ci.py all`, in its four stages: `spec` 1 s, `deploy` 138 s and `apps` 141 s passed at the first run. **`server` passed at its third run.** Nothing was changed between the three:

| Run | Result | Cause |
| --- | --- | --- |
| 1, 09:53, 838 s | 17 of 2,770 tests failed in `ar-SA`, all with a broken connection to the database of the tests, at one moment | The computer was short of memory, and a second database of P-2 ran beside it. The database is gone, and nothing runs beside the stage any more |
| 2, 10:26, 579 s | One test failed in `ar-SA`: `PlaceLeakTests.The_places_of_a_driver_are_nowhere_but_in_their_table`, "A coordinate is in identity.verification_codes" | **A chance of the test, no leak.** The test looks for a place also without its decimal point, as eight digits in a row. The random hash of a code held these digits. A measurement found it in one of about 430,000 random hashes. P-3 repairs it first |
| 3, 10:36, 1016 s | All 2,770 passed in `ar-SA` and in `en-US` | |

- `python tools/ci.py apk` passed in 180 s: this computer builds both apps.
- The test environment runs `5df693cf842d` since 2026-12-31, 07:54: PLAN-22 with the request after it. Everything of ours was healthy after the last step, its four trials had passed, and the neighbour was as before. No command went to the host.
- The first commit of the branch, `a28531d958cff0dd729c2e7f6b72fd417ca24534`, holds the two input files, unmodified.

## P-2 First try (AC-23-b)

Everything ran in `build/plan23`, inside the repository: a copy of `5df693c` in which the change was built first, and a second copy as the version of before. Every container and database of this step is gone.

| # | Try | What it showed |
| --- | --- | --- |
| 1 | The scratch folder | With a C# file and a Dart file in it that do not build, `spec`, `server checks`, and the checks of `apps` (format, texts, client, rules, maps, analysis) passed: no stage reads the folder. It could be removed. So the whole plan works there |
| 2 | Ports and times | After the stage `server` 15,513 of 16,384 ports were free, and the stage took 1,016 s |
| 3 | The table | The key (rider, identifier) lets two riders have the same identifier. A unique index with a filter keeps one home and one work: the second one of two at one moment waits and is refused with `23505`. For the last free place an index cannot count, so the row of the rider is locked first, and the second request sees what the first one left. A point of the database stores each edge of the earth, and (0, 0) too |
| 4 | The trigger | A deletion removes the rows with both servers. The version of `5df693c` ran on a database of this branch: it signed riders in, deleted an account with two addresses (3 rows before, 1 after), registered its number again, and the server of this branch went on behind it. The migrations go back and forth over the trigger, and `db.py check` passes |
| 5 | The setting | `Identity` can declare a key of `cfg.maps`. The test of the settings asks for a line among the limits of `06-settings.md`, and the line of the setting was there |
| 6 | The search of the whole database | It reads the tables from the catalogue of the database, so it finds the new one by itself. A point stands there as the bytes of its two numbers and never as digits, so a test has to look for both |
| 7 | The package of the location | See below |
| 8 | What it brings | **A conflict that the plan does not name.** The package brings Google Play services and a service of the type `location`, and `tools/apk_check.py` forbids both in the rider app (D-220). The rule stays. The app leaves the group `com.google.android.gms` out, which the package foresees, and takes the type from the service, which it never starts in the foreground. `ACCESS_WIFI_STATE` of the map is still removed. The built app has `INTERNET`, `ACCESS_NETWORK_STATE` and the two of the location. **A release build then failed**, because its shrinking misses the classes: one rule for it (`proguard-rules.pro`) repairs that. The stage `apk` builds no release, so it would not have said so |
| 9 | A new member | It needs its line in the workspace, in `PACKAGES` of `tools/ci.py`, and in `tools/app_rules.py` with its tests. A forbidden package in it makes APP-1 fail, tried with the real member too. An import that its `pubspec.yaml` does not name is found by the analysis and not by APP-1, as in every member |
| 10 | The map | The pin stands in the middle of the part that the sheet leaves, and follows it. **Two faults of the first design:** the view of both points was made for the sheet of before, so a higher one hid a point; and a view that comes between two frames waited until something else moved. The home now shows both again when its sheet changes, until the rider moves the map, and the map asks for its own frame |
| 11 | The pause of the search | The client cannot end a question. The screen leaves the older answer alone |
| 12 | The name of a point | The server answers in the language of the request, and a point without a name is an answer without one. With the search service stopped `complete` is false. When the language changes, the app asks again |
| 13 | The size of a screen | At 130 percent on 360 by 640 the sheet of the home is higher than its share. It takes 60 percent at most and scrolls, and the pin stays free |
| 14 | The played parts | The played server knew neither path of the search. It learned both, and the four paths of the addresses with their refusals. The played location gives every state |
| 15 | The descriptions and the client | Both tools write the four operations without being taught. No line of an operation of before changes |
| 16 | The home of today | `sign_in_test`, `account_test`, `registration_test`, `map_screen_test`, the shared `playedScreens` and `testLeaks`. The driver app keeps the temporary home |

**The package of the location, `geolocator_android` 5.3.1, as its source says.** Asking for the permission of now gives `denied` for a person who was never asked, who refused, and who refused for good. Only the answer to a question says `deniedForever`. A question that is cancelled never answers. An approximate permission is `reduced`. The switch of the phone has a stream of its own. A stream of locations needs the service of the package, bound and not in the foreground. It does nothing by itself when the app is hidden, so the member ends the stream. On iOS the package lets an app read in the background unless it is told not to, so the member tells it. **No test of this plan shows** what a real phone answers, how long the first location takes without Google Play services, and what the settings of a phone look like.

**A fact of PLAN-23 section 2 that is wrong:** the test environment runs `5df693cf842d`, with PLAN-22, since 2026-12-31. It does not run `1eb3a2394da2` any more. A release of this plan brings this plan alone.

The two copies in `build/plan23` stay until P-19, because the later checks use them.

## Every new rule and check was seen to fail once

All of it in the scratch copy: APP-1 with the package of a queue in the new member, and with the member in the driver app. The index and both triggers, by the forbidden SQL and by a migration without them. The permissions, by a manifest without its line. The release build, without `proguard-rules.pro`. The home, for the notice below the edge, by its picture.

Twelve rules of the apps were broken in copies, each alone, after the same tests had passed whole:

| Broken rule | Tests that failed |
| --- | --- |
| The search takes an older answer, asks for every letter, asks below the least letters | 2, 2, 4 |
| The pin takes half of an answer for a name | 2 |
| **A name that comes late takes the place of a newer one** | **None at first.** Two tests are new, one for the pin and one for the home. The home has two guards, and its test fails when both are gone. Now 4 and 2 |
| The home takes an approximate location for the pickup point, and reads the phone below another screen | 2, 2 |
| The trip points outlive a sign-out | 1 |
| A home that only the server knows is not asked about | 2 |
| The member reads while the app is hidden, and while nobody listens | 1, 2 |
| A place stands in the log of the app | 8 |

Seven rules of the server were broken there too:

| Broken rule | Tests that failed |
| --- | --- |
| The index over home and work, the trigger of the deletion, the repeat of an identifier, the limit | 9 of 46, and each of the four has its own among them |
| The addresses of all riders in place of the own ones | `Only_the_owner_reaches_an_address`, and most others |
| No lock of the rider, and an address for a deleted account | All four races, and the test of the table |

## The tests of earlier plans that changed, and why

| Test | Change |
| --- | --- |
| `apps/rider/test/sign_in_test.dart`, `account_test.dart`, `registration_test.dart`, `played_rider_app.dart` | They stood on the temporary home. They say the same of the main map. The greeting with the name is gone with that home, so two of them look at the profile or at the server for the name |
| `apps/rider/test/map_screen_test.dart` | Removed with the button of the temporary map. The driver app keeps the same test of the same screen |
| `playedScreens`, `testLeaks` and `played_app.dart` in `packages/ui` | They open the account through a step that each app answers. The state "unexpected failure of the profile" stays for the driver app, whose home shows the profile |
| `packages/ui/test/navigation_test.dart` | More places behind the home |
| `packages/maps/test/taxi_map_test.dart` | The pictures of the markers are all kinds that exist |
| `packages/core/test/client/taxi_client_test.dart`, `DescriptionTests.cs` | Four more operations |
| `tools/tests/test_app_rules.py` | APP-1 as PLAN-23 section 3.8 changes it |
| `PlaceLeakTests.cs` | It looks for a place in a way that a random hash cannot meet |
| `Support/TaxiHost.cs`, which is no test itself | It makes one client after the other: see P-18, the fourth run |
| `Identity/DeletionLeakTests.cs` and `Identity/LeakTests.cs` | They look for a code in a way that the number of a migration cannot meet: see P-19, the second run on GitHub |
| `Events/EventProbes.cs`, which is no test itself | The played crash ends the connection that holds the event, and no other one: see P-18, the first run on GitHub |

## What the plan did not name

- **`tools/map_trial.py` knew the rider app by its temporary screen of the map.** It also looked for the button of that screen right after the name of a new rider, so since PLAN-22 it could not pass the two documents. It needs a phone or an emulator, and this plan uses neither. It now takes the driver app alone and says why, and `Q-184` asks who teaches it the main map. Condition 2 of the gate G0 names both apps, so for the rider app a person looks at the main map by hand until then.

## P-15 The trials

Each has a server and a database of its own on this computer.

| Trial | Result | Time |
| --- | --- | --- |
| `apps`, twice | Passed | 95 and 74 s |
| `sending` | Passed | 60 s |
| `notifications` | Passed | 106 s |
| `maps` | Passed | 115 s |
| `trip` | Passed when it ran alone | 249 s |

`trip` failed once before, with "temporarily unavailable" at the estimate. It ran beside `maps`, which stops the service for the routes on purpose and starts it again. So these two never run together. The map services did not run before, and were stopped after the trials.

## P-16 What must not have changed

- `git diff` against `main`: nothing in `apps/driver`, no page of the panel, no permission and no role of staff, no state of a trip, nothing in a module of the server but `Identity`. `docs/client/`, `docs/licensing/`, the plan of the build and the reports of earlier plans are as they were.
- `python tools/db.py check` passes in 26 s, and all 18 files of the tests of the tools pass.
- **The version of before on the new database,** `5df693c`: it answers a rider who has addresses, deletes the account of one, and nothing of that rider's addresses is left. The new version then finds the address of the rider who stayed.

## P-18 Where it stands

- The scan for secrets passed over the first 16 commits of the branch: the archive that `ci.yml` names, checked by its hash, in the image of the .NET SDK that `deploy/server/Dockerfile` pins, without a network. A commit after them needs the scan again before the first push.
- The first run of all stages, at `c701392`: `spec` 1 s, `apps` 211 s, `deploy` 293 s, the three at one time, and `apk` 140 s passed. **`server` failed after 762 s:** one of 2,825 tests in `ar-SA`, `NotificationLifeTests.Two_servers_at_one_moment_hand_each_push_over_once` of PLAN-19, could not open a connection to the database in time. This plan changes nothing that it tests. The computer had 4.9 GB of its memory free, because the Gradle of the builds before still held 3 GB. That is the likely cause, and not a proven one. The Gradle and a program of a test that had hung are stopped since.
- One release build of the rider app, with a made-up address, passed in 140 s.
- The second run of `server`, alone from our side, from 12:45 on: 7 of 2,825 tests failed in `ar-SA`, each with a time that was too short, in five modules that this plan does not change. **Other projects of the owner worked in the same Docker at that time.** Its machine had stood still for want of memory for 2.8 percent of the last five minutes when the run ended. Nothing of them was touched. The seven classes with all failures of both runs passed right after it, 80 of 80 tests.
- From then on the three parts of the stage run one after the other as they do on GitHub, `checks`, `ar-SA` and `en-US`, with a measurement of the memory beside them.
- The third run: `checks` passed in 50 s. **The computer was started anew at 13:06, in the middle of `ar-SA`,** so that part has no result. The repository and every file were whole after it. Both cultures run again since.
- The fourth run, both cultures at `d2b72b3`, 762 and 560 s: one failure in each, both in tests of earlier plans.
  - `ar-SA`: `PointMonthTests.A_round_that_cannot_have_the_lock_gives_up_and_every_write_passes` allows 10 s and took 13.7 s. The Docker machine had less than 2 GB free at that time, with other projects of the owner in it. The test is as it was.
  - `en-US`: `ManyDriversTests` passed, and the end of its server failed. **This was a real fault of the support of the tests, older than this plan.** The factory of the test servers keeps its clients in a list that does not bear two threads, and 30 drivers sign in at one moment there. In the scratch copy 20,000 clients made at one moment gave the same exception at the same line in the first round. `TaxiHost` now makes one client after the other, and ten such rounds pass. No test expects anything else than before.
- The fifth run at `28a86d9`, 747 and 667 s: 2 failures in `ar-SA` and 1 in `en-US`, all of tests of earlier plans whose time was too short. **The memory was not the cause this time,** at least 4 GB were free. So the sentence about it at the second run is a part of the truth at most.
- **A measurement says that this plan is not the cause.** Six older classes with 78 tests ran on `5df693c` and on the branch in turn: 82 and 70 s before, 70 and 68 s now, and all of them passed in each of the four. The first run of P-0, before any change, was as slow as the ones of now and failed too.
- What is left is the crowd: 32 classes of tests run at one time here, beside other projects of the owner in the same Docker. GitHub runs 4 at one time, and the job takes as long there. From the sixth run on `DOTNET_PROCESSOR_COUNT=8` stands before the same command. Every test runs, and none was changed.
- The sixth run at `28a86d9`, with 8 at one time: **`en-US` passed, 2,825 of 2,825 in 582 s, with 15,729 free ports after it.** `ar-SA` took 522 s, and one test failed: `EventServerTests.An_event_of_another_server_is_handled_within_two_seconds_too`, for the third time today. It passed on `5df693c` and on the branch in the measurement. It gives a server that looks once in a second two seconds of real time, so a computer that stands still for one second breaks it. In this run the Docker machine went down to 1.3 GB of free memory and stood still for 15 percent of ten seconds. The limit of the test stays as it is.
- The seventh run: `ar-SA` alone with 4 at one time, as on the machines of GitHub. **It passed, 2,825 of 2,825 in 670 s, with 15043 free ports after it.** Near its beginning the owner had two containers of another project stopped.
- So every stage has passed here on the code of this branch: `spec`, `apps`, `deploy` and `apk` at `c701392`, `server checks` and `en-US` at `28a86d9`, and `ar-SA` at `290aefb`. Between them only `Support/TaxiHost.cs` of the server tests and the reports changed.
- **The stage `server` once more, at `4a59604`: passed.** `checks` 74 s, `ar-SA` 645 s, `en-US` 444 s, each culture with 2,825 of 2,825. 14,917 ports were free after it.
- The scan for secrets passed over all 21 commits, and the branch was pushed at 14:36. The request is number 42.

### The first run on GitHub, 52957511174 at `4a59604`

`spec` 7 s, `secrets` 9 s, `server (checks)` 171 s, `apps` 186 s, `deploy` 249 s and `server (en-US)` 686 s were green. **`server (ar-SA)` was red after 985 s,** on a slow machine whose build took 72 s. One of 2,825 tests failed: `EventDeliveryTests.A_crash_between_the_handler_and_its_mark_delivers_the_event_again_and_changes_nothing` of PLAN-04.

**The cause is a race in the support of that test.** It plays a crash by ending every connection that stands idle in a transaction, and expects one. A second worker that looks for an event at this moment stands in such a transaction too. Then both end, the test finds two, both workers pause for an hour, and nobody tries again. The played crash now ends only a transaction that holds something, and still expects one.

- Beside one empty transaction the old way passed, and 360 rounds on this fast computer passed as well: the first worker looks again after a second and saves the test, unless it is one of the two.
- With a worker that is 200 ms slow, in the scratch copy, **24 of 24 rounds hung with the old way, and none of 24 with the repaired one.**
- The whole stage `server` at `efff4d3`, before the push: **passed.** `checks` 58 s, `ar-SA` 430 s, `en-US` 557 s, each culture with 2,825 of 2,825. 15,334 ports were free after it. Before the plan it was 15,513 with 2,770 tests. This ends AC-23-w.

## P-19

- The final report is `reports/plan23-final-report.md`.
- Removed from this computer: `build/plan23`, the four images of today that the stage `deploy` built, and one database of the tests, which the restart at 13:06 had left stopped.
- Left: everything of earlier plans and of other projects.

### The second run on GitHub, 52963932719 at `d2c41b1`

`spec` 5 s, `secrets` 7 s, `server (checks)` 155 s, `deploy` 208 s, `apps` 242 s and `server (en-US)` 711 s were green. **`server (ar-SA)` was red after 757 s.** The test of the first run passed. Another one failed: `DeletionLeakTests.Nothing_of_a_deletion_is_where_it_does_not_belong` of PLAN-22.

**It is a chance of the test, and no leak.** The test looks for its nine random codes of six digits in every table. It met one in a `migration_id` of the schema `tracking`, which is a number of 14 digits that our own code holds and no request writes.

- A measurement in a scratch copy wrote down each group of six digits that the test reads. About 190 of them come from the numbers of the migrations and 14 from invented phone numbers. The log has none. So the test failed about once in 600 runs. `LeakTests` of PLAN-06 looks in the same way, with one code.
- Both take the number of a migration out now, and nothing else. A new check in each shows that a code is still found in an event, in a text, in another number of 14 digits and beside another digit. With the old search both new checks fail.
- The whole stage `server` at `aa480dd`, before the push: `checks` passed in 86 s. **The computer was shut down at 15:49, in the middle of `ar-SA`,** and started again at 17:10, so that part and `en-US` have no result. The repository and every file were whole after it.
- **Docker did not run after that start,** and its start with Windows looks switched off. Section 4 of the prompt stops the run there. `aa480dd` is not pushed. Left: Docker, the parts `ar-SA` and `en-US`, the scan for secrets, the push, the checks on GitHub, the removal of `build/plan23`, and the merge.
- The owner had Docker started at 17:20. `ar-SA` and `en-US` at `9e0720e`: **passed,** 583 s and 545 s, each with 2,827 of 2,827. 15,540 ports were free after them. With `checks` at `aa480dd` the whole stage has passed on the code that is pushed.
- One more database of the tests, which the shutdown at 15:49 had left stopped, is removed. `build/plan23` stood again for the measurement and these runs, and is removed again.
