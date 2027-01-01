# PLAN-24 progress log

One line for each step, with what a later step or a second session needs. Start: 2027-01-01, 03:07 Damascus time.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-2 |
| P-1 Branch and input commit | Done | `0b87847` |
| P-2 First try | Done | `git log`, with "P-2" |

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
