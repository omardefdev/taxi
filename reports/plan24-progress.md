# PLAN-24 progress log

One line for each step, with what a later step or a second session needs. Start: 2027-01-01, 03:07 Damascus time.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-2 |
| P-1 Branch and input commit | Done | `0b87847` |
| P-2 First try | Done | `7c5bcec` |
| P-3 The guard at the server and the stage `server` | Done | `a96c0c4` |
| P-4 The time of the server | Done | `83601dc` |
| P-5 The numbers on a screen | Done | `d60ac07` |
| P-6 The codes and the played trips | Done | `41139cd` |
| P-7 to P-13 The app | Done | `4e65991`, one commit for the seven: the sheet, the request and the open trip were built together in the copy of P-2 |
| P-14 Places, leaks, pictures and rules | Done | `1de4bc2` |
| P-15 The trial | Done | `7072d57` |
| P-16 What must not have changed | Done | `7072d57` |
| P-17 Guide, specification, decisions, questions | Done | `5289723` |
| P-18 Pipeline, request and checks | Done | `89f8d42` |
| P-19 Final report and merge | This file ends before the merge | the last commit of the branch |
| P-20 The test environment | Not yet: no message of the owner names it | |

The owner sent the prompt alone. No message names the test environment in words of its own, and none holds a word about a merge without checks of GitHub, or about a change or a restart of the neighbour.

## P-0 Preflight (AC-24-a)

- `main` = `origin/main` = `f7718fbdf3881190714a7286b51d9f338306f951`. The tree held the two input files and nothing else. No branch `owner-decisions-before-plan-24` exists.
- The last run on `main`, 52986206430 at `f7718fb`, is green in every job that ran, with `apk`. `server (ar-SA)` took 12 min 49 s there and `server (en-US)` 16 min 4 s. The jobs `map` and `release` did not run, as they should.
- `gh` is signed in. Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3. The computer has 32 processors. 13.5 of its 31.7 GB of memory were free, and containers of other projects run there.
- The whole pipeline passed before any change, at its first run, and no test failed by chance. Its parts ran beside each other, the two cultures with 4 processors each, so 8 together as the prompt says:

| Part | Seconds |
| --- | --- |
| `spec` | 1 |
| `apps` | 175 |
| `server checks` | 97 |
| `deploy` | 144 |
| `server ar-SA`, 2,827 of 2,827 | 739 |
| `server en-US`, 2,827 of 2,827, beside it | 725 |
| `apk` | 96 |

- In each culture the integration tests took 12 min 15 s, the tests of the architecture 19 s and the unit tests 2 s. 16,302 of 16,384 ports were free before the two cultures, and 15,385 after them.
- The test environment runs `f7718fbdf388`, the merge of PLAN-23, since 2026-12-31, 19:12. Everything of ours was healthy after the last step, its four trials had passed, and the server was away for 24.0 s. No command went to the host.
- The first commit of the branch, `0b87847e77fd192fa107a1fcf2f2e53ba7043bf9`, holds the two input files, unmodified.

## P-2 First try (AC-24-b)

Everything ran in `build/plan24`, inside the repository: a copy of `f7718fb` in which the change was built first. Every container and database of this step is gone.

| # | Try | What it showed |
| --- | --- | --- |
| 1 | The scratch folder | No stage reads it: every stage below ran with a whole copy of the repository in it |
| 2 | The processors | The test program runs one class for each processor at one time, and it takes their number from `DOTNET_PROCESSOR_COUNT`. One class alone: 27.7 s without the variable, and 22.5 s with 8. `tools/ci.py` needs `os.cpu_count()` and nothing else. A machine of the pipeline has 4 processors, so nothing changes there |
| 3 | The header | Every answer of the running server has `Date` in the form of RFC 9110, `Fri, 01 Jan 2027 00:31:45 GMT`: 200, 201, 204, 403, 409, 422, 429, 503, and the settings for an app. The settings of the proxy say nothing of this header, so it hands it on. The servers of most integration tests are in the memory and send none: only Kestrel writes it. The core reads every answer in `ApiBase`, with its headers. A short reader in the core reads the one form, without a package |
| 4 | A wrong clock | The played server got a clock of its own, apart from the moved one of the phone. A count-down needs the moment in the time of the phone: the moment of the server, less the difference |
| 5 | The estimate | See below |
| 6 | The request | See below |
| 7 | The two moments | At the first search `searchingAt` is `requestedAt`, to the last digit. After a trip was given back `searchingAt` is later and `acceptedAt` is null. `TripReadingTests` holds them, with its moved clock. With a server in a scratch copy that sets the first one 5 ms later the new test fails |
| 8 | The channel | `TripStatusChanged` comes with each new state, and its `sequence` is the one of the trip: 2 at the request, 3 at the acceptance, 4 when it is given back, 5 at the end of that search. A cancellation in the first search is 3. `GET /trips/{id}` has the same number, and `GET /trips/current` is empty after an end. A live value takes the higher number, whichever way it came |
| 9 | The sheet | At 130 percent on 360 by 640 the two points and three types do not fit into 60 percent of the screen, so the rest scrolls. `MapWithSheet` had one list, so the button was out of sight. It gets a part below the list that never scrolls, with the fare and the button |
| 10 | The map | `packages/maps` draws a line already, and a view of a whole line above a sheet of any height. The played map tells the line to a test. **It knew one map at a time**, and now the place of a trip has a map above the one of the home, so it learned to hold several |
| 11 | The numbers | The server writes an amount as a text with its digits, and the app puts the groups of three into that text, so there is no float. The forms after a number in Arabic are forms of ICU in the ARB files, and `texts.py` takes them. **`app_rules.py` did not:** it took the first word of each form for a placeholder. It learned the forms, and a text with another placeholder still fails |
| 12 | The played parts | The played server has trips with their state, their `sequence` and their moments. A test moves one, and the played channel tells it. It took `/trips/current` for a trip with the identifier `current`: a path without a parameter comes first now |
| 13 | The home of PLAN-23 | One test said that the home with both points has no route, no fare and no button: `the home shows nothing that belongs to a request` in `trip_points_test.dart`. It says it now of a home with one point. The tests of the view and of the height of the sheet in the same file know the line |
| 14 | A trial in the rider app | A file in `apps/rider/tool` can hold the state of the app in a container of Riverpod with a real core, without a screen. `live_trial.py` needs its line in `TRIALS` and nothing else, because each trial has a folder there. The analysis and the rules take it |
| 15 | The search time of a trial | With 30 the search ended after 31.0 s. The first estimate came after 101 s in the longest run: a version of a fare rule begins with a full minute, and the server keeps what it read |
| 16 | The open trips | A rider who is registering gets 403 `identity.consent_required`, and the home is not there for them then. Any refusal leaves the home as it is |

**The answers of the running server, each in both languages.**

| Case | Answer |
| --- | --- |
| A pickup point outside every zone | 422 `catalog.outside_service_area` |
| No route | 422 `catalog.route_not_found` |
| Two points closer than 50 metres | 400 with the field `dropoff` and the code `out_of_range`, and words of the server with the distance |
| Estimate number 31 in the time of the limit | 429 `common.rate_limited`, with `Retry-After` 299 |
| The route service stopped | 503 `common.temporarily_unavailable` |
| No service type at that point, a fare rule that begins later | 200 without an item |
| A request | 201, `Searching`, `sequence` 2 |
| The same key again | 201 with the same trip |
| Another key while a trip is open | 409 `trips.active_trip_exists`, before the server looks at the estimate |
| An estimate that was used | 409 `trips.estimate_used` |
| An estimate that ended, or whose zone was switched off | 409 `catalog.estimate_expired` |
| A type that was switched off | 409 `catalog.service_type_unavailable` |
| More requests in an hour than the limit allows | 429 with `Retry-After` 3600 |
| A cancellation | 204, then `Cancelled` by the rider |
| A cancellation after the end | 409 `trips.invalid_transition` |

No fact of PLAN-24 section 2 was wrong. The copy in `build/plan24` stays until P-19, because the later checks use it.

## P-3 The guard at the server and the stage `server` (AC-24-m, AC-24-u)

- The new test, `TripReadingTests.The_first_search_begins_at_the_request_and_one_after_a_driver_gave_the_trip_back_begins_later`, takes 12 s alone. It failed, as it should, with a server in the scratch copy whose first `searchingAt` lay 5 ms later.
- `tools/ci.py` prints the variable before the command, and the tests of the tool try a computer with 32, with 8 and with 4 processors, and one where somebody set the variable.
- **First run of the whole stage without setting the variable**, from 04:07:55 on. The tests of the units passed after 70 s and those of the architecture after 82 s. After 279 s `EventServerTests.An_event_of_another_server_is_handled_within_two_seconds_too` failed with its limit of 2 seconds. In the same minute, at 04:12, another project on this computer started four containers, one of them with a sign-in server that takes much of the processors at its start. Three map services of this plan ran too, without work, and 3.9 GB of memory were free. Nothing of the other project was stopped. The map services were, and an idle helper of Gradle from the build of P-0.
- **Second run, `ar-SA` and then `en-US`, without the variable set: every test passed.** Another project started its containers anew beside it, and no test minded.

| Part | First run | Second run |
| --- | --- | --- |
| Build, format check and database scripts | 67 s | not again |
| `ar-SA`, 2,828 tests | 482 s, one failed | 478 s, all passed |
| `en-US`, 2,828 tests | did not begin | 491 s, all passed |
| Free ports before and after, of 16,384 | 16,332 and 15,211 | 16,094 and 15,168 |

In P-0 each culture took 739 s with 4 processors, both beside each other.

## P-14 Places, leaks, pictures and rules (AC-24-r, AC-24-s)

- The stage `apps` passed in 177 s: 593 tests of the rider app, 118 of the driver app, 193 of `packages/core`, 65 of `packages/ui`, 26 of `packages/maps`, 72 of `packages/driver_location` and 18 of `packages/own_location`. Together 1,085, and 838 before this plan.
- 25 screens and states are new in `playedScreens`. All 50 pictures of them were looked at: no text is cut, no button is below the edge, every number has its direction, and the sheet hides no marker in the tests of the view.
- **30 rules of this plan were broken on purpose in copies:** 26 of the rider app, 2 of `packages/core` and 2 of `packages/ui`. The tests noticed 25 at once. For one of the other five a second guard holds the same rule, and with both broken the tests notice it: a second press while a request is on its way. **Four rules were broken without a test that noticed:**
  - an answer for points of before could show. The test had a slow answer, and it came before the second choice. It comes after it now;
  - a new request after a start of the app could forget the service type of the trip;
  - a cancellation that came too late could stand there as a failure while the channel is away;
  - an older reading could take the place of a newer state after a change of the language.

  Each has a test now, and each was broken again and noticed. No rule of the app itself was wrong.
- The test of the channel that is away waits 5 seconds for a new state now, as `cfg.app.poll_interval_s` says, and no longer 11.

## P-15 The trial (AC-24-v)

The map services did not run before, so they were started with `python tools/maps.py start` in 47 s, and stopped after the trial `trip`.

| Trial | Result | Seconds |
| --- | --- | --- |
| `waiting`, first run | Passed. An estimate after 15 s, and the search ended after 30 s | 118 |
| `waiting`, second run | Passed. An estimate after 35 s, and the search ended after 30 s | 116 |
| `maps` | Passed | 92 |
| `trip` | Passed | 230 |
| `apps`, `sending`, `notifications`, together | Passed | 181 |

The first run of `waiting` in the copy of P-2 failed at its end, by a fault of the trial: it counted a refused request of its own with those of the app. It counts from before the new request now. No log of the app and of the server holds a place, a name, a number or a token: the trial looks for them itself.

## P-16 What must not have changed (AC-24-w)

- Nothing under `src/` and `api/` differs from `main`, and the interface has its 50 operations. No page of the panel, no list of the permissions or of the roles, no state of a trip and no way between two states changed. `apps/driver` has no changed file, no manifest, no build file and no lock file changed, and `apps/permissions.json` is as it was.
- The read-only files are as they were at `0b87847`.
- The stage `apk` passed in 121 s: both apps have the permissions of the list and no other one.
- The tests of the tools run in the stage `apps`, which passed.

## P-17 Guide, specification, decisions, questions (AC-24-x)

- The guide, F-02, F-04, F-05, the lifecycle, the conventions, the screens, the glossary and N-08 say what this plan built. The register has D-581 to D-607, and D-568 names what takes its place.
- Q-185 to Q-192 are new, all of `Team`. Q-126 and Q-179 have a note, and Q-133 stands before PLAN-41. No question was closed.
- The checker passes with 24 of 24.

## P-18 Pipeline, request and checks (AC-24-u, AC-24-w)

`python tools/ci.py all` at `5289723`, from 04:58:47 on, without the variable set. It passed at its first run.

| Stage | Seconds |
| --- | --- |
| `spec` | 1 |
| `server` | 1,058: 67 for the build, the format check and the database scripts, 513 for `ar-SA` and 478 for `en-US`, 2,828 tests each |
| `apps` | 180 |
| `deploy` | 138 |

- 16,199 of 16,384 ports were free before the run, and 15,141 right after the stage `server`. In P-3 it was 15,168.
- The scan for secrets passed over every commit of the branch before the first push: the archive that `ci.yml` names, checked by its hash, in the image of the .NET SDK that `deploy/server/Dockerfile` pins, without a network.
- The request holds 71 files. The largest new one is `apps/rider/test/trip_screen_test.dart` with 585 lines.
- The branch was pushed at 05:22, and the request is number 43. The first try to open it ended with a fault of GitHub's own server, and no request existed then. The second one opened it.
- The run 53075312296 at `89f8d42` is green in every job: `spec` 5 s, `secrets` 11 s, `server (checks)` 222 s, `server (ar-SA)` 714 s, `server (en-US)` 689 s, `apps` 301 s, `deploy` 237 s.

## P-19 Final report and merge (AC-24-y)

- The containers, the map services, the helpers of Gradle and the four images of this plan are gone, and no program of it runs. The scratch folder goes with the push of this commit.
- The merge, the run on `main` and the state of the tree stand in the answer to the owner.
