# PLAN-23 progress log

One line for each step, with what a later step or a second session needs. Start: 2026-12-31, 09:47 Damascus time. The run stood still from 10:02 to 10:25.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-2 |
| P-1 Branch and input commit | Done | `a28531d` |
| P-2 First try | Done | with this line |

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
| 9 | A new member | It needs its line in the workspace, in `PACKAGES` of `tools/ci.py`, and in `tools/app_rules.py` with its tests. A forbidden import in it makes APP-1 fail |
| 10 | The map | The pin stands in the middle of the part that the sheet leaves, and follows it. **Two faults of the first design:** the view of both points was made for the sheet of before, so a higher one hid a point; and a view that comes between two frames waited until something else moved. The home now shows both again when its sheet changes, until the rider moves the map, and the map asks for its own frame |
| 11 | The pause of the search | The client cannot end a question. The screen leaves the older answer alone |
| 12 | The name of a point | The server answers in the language of the request, and a point without a name is an answer without one. With the search service stopped `complete` is false. When the language changes, the app asks again |
| 13 | The size of a screen | At 130 percent on 360 by 640 the sheet of the home is higher than its share. It takes 60 percent at most and scrolls, and the pin stays free |
| 14 | The played parts | The played server knew neither path of the search. It learned both, and the four paths of the addresses with their refusals. The played location gives every state |
| 15 | The descriptions and the client | Both tools write the four operations without being taught. No line of an operation of before changes |
| 16 | The home of today | `sign_in_test`, `account_test`, `registration_test`, `map_screen_test`, the shared `playedScreens` and `testLeaks`. The driver app keeps the temporary home |

**The package of the location, `geolocator_android` 5.3.1, as its source says.** Asking for the permission of now gives `denied` for a person who was never asked, who refused, and who refused for good. Only the answer to a question says `deniedForever`. A question that is cancelled never answers. An approximate permission is `reduced`. The switch of the phone has a stream of its own. A stream of locations needs the service of the package, bound and not in the foreground. It does nothing by itself when the app is hidden, so the member ends the stream. On iOS the package lets an app read in the background unless it is told not to, so the member tells it. **No test of this plan shows** what a real phone answers, how long the first location takes without Google Play services, and what the settings of a phone look like.

**A fact of PLAN-23 section 2 that is wrong:** the test environment runs `5df693cf842d`, with PLAN-22, since 2026-12-31. It does not run `1eb3a2394da2` any more. A release of this plan brings this plan alone.
