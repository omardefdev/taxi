# PLAN-24 — Final report

## 1. Summary

1. With both trip points the home of the rider app shows the service types, their capacity, their estimated fares, the route and the button that requests the trip.
2. One press makes one trip, with the fare that the rider reads at that moment. A try after a lost answer makes no second one.
3. The rider waits for a driver on the place of the trip, sees how long the search has run, can cancel, and can request again after a search without a driver. The home has a link to an open trip.
4. The apps compare a moment of the server with the time of the server, and no longer with the clock of the phone.
5. **What does not work yet outside a test:** a rider with a driver sees the state of the trip alone until PLAN-25, no phone showed a screen of this plan, no person requested a trip, and no driver app can accept one.

## 2. What exists

| What | Content |
| --- | --- |
| The time of the server | `ServerTime` in `packages/core`, measured with the header `Date` of each answer, and `serverTimeProvider` |
| The forms of the numbers | `amountText`, `distanceText`, `durationText` and the text `passengers` in `packages/ui`, with the forms of the Arabic words |
| The estimate, S-R-07 | `tripEstimateProvider`, and the sheet of the home with the service types. Each refusal of the server has its words and its way out |
| The request | `tripRequestProvider`: one key for a press, and the same key for a new try |
| The open trip | `openTripProvider` follows one trip as a live value, and asks for it at five moments |
| The place of the trip, S-R-08 | `/trip`: the wait, the cancellation with one question, no driver found, and the state in words from the acceptance on |
| The way to a new request | Both places of the trip become the trip points, with a new estimate. Nothing is requested by itself |
| The link on the home | In place of the trip points while the app follows a trip |
| The trial | `python tools/live_trial.py waiting` drives the state of the rider app against the real server and the real map services |
| The stage `server` | At most 8 test classes at one time on a computer with more processors |
| The tests | One of the server more, 2,828 under each of two cultures. 1,085 of the apps, 247 more than before: 593 of the rider app, 118 of the driver app, 193 of the core, 65 of the components, 26 of the map and 90 of the location |

## 3. Acceptance criteria of PLAN-24

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-24-a | Pass | `0b87847`, and the progress log, P-0 |
| AC-24-b | Pass | Progress log, P-2. No fact was wrong |
| AC-24-c | Pass | `server_time_test.dart`, `estimate_test.dart`, `trip_screen_test.dart` with a phone an hour ahead and an hour behind |
| AC-24-d | Pass | `number_texts_test.dart` |
| AC-24-e, f, g, h | Pass | `estimate_test.dart`, and the pictures |
| AC-24-i, j | Pass | `request_test.dart` |
| AC-24-k, n, o, p | Pass | `trip_screen_test.dart`, and the pictures |
| AC-24-l | Pass | `trip_screen_test.dart`, `open_trip_test.dart` |
| AC-24-m | Pass | `trip_screen_test.dart`, and `TripReadingTests` at the server |
| AC-24-q | Pass | `open_trip_test.dart`, and the pictures |
| AC-24-r | Pass | `places_test.dart`, `navigation_test.dart` |
| AC-24-s | Pass | `leak_test.dart`, `playedScreens` with 25 new ones, the stage `apps` |
| AC-24-t | Pass | `trips_test.dart` in `packages/core` |
| AC-24-u | Pass | `test_ci.py`, and section 11 |
| AC-24-v | Pass | `waiting` twice in 118 and 116 s, `maps` 92 s, `trip` 230 s, `apps` with `sending` and `notifications` 181 s. Progress log, P-15 |
| AC-24-w | Pass | `git diff`, the stage `apk`, section 11 |
| AC-24-x | Pass | 24 of 24 |
| AC-24-y | After this file | Section 5. The merge and the state of the tree are in the answer to the owner |
| AC-24-z | Not yet | No message of the owner names the test environment for this plan |

**30 rules were broken on purpose in copies:** 26 of the rider app, 2 of `packages/core` and 2 of `packages/ui`. The tests noticed 25 at once. One of the others is held by a second guard, and with both broken the tests notice it. **Four they did not notice:** an answer for points of before, the service type of a trip after a new start, a cancellation that came too late without the channel, and an older reading after a change of the language. Each has a test now. No rule of the app itself was wrong. The test of the two moments, the rule for the texts and the number of processors were seen to fail too.

**Not proven:** whether the sheet leaves enough of the map on a small phone, what the channel does while a phone sleeps, and how a phone with a wrong clock behaves in a hand.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-02/AC-1, AC-4, AC-5 | At the server before, and completed on the screen here |
| F-02/AC-2, AC-3, AC-6 | Built at the server by PLAN-14 and PLAN-15. The app shows what the server lists |
| F-04/AC-6, AC-7 | Completed here, on the screen |
| F-04/AC-5 | At the server before. On the screen the end of an estimate needs a press for a new one |
| F-04/AC-1 to AC-4, AC-8 | Built at the server by PLAN-15 and PLAN-16 |
| F-05/AC-5, AC-6, AC-7, AC-9 | At the server before, and completed on the screen here |
| F-05/AC-4 | The state by PLAN-18 and its notification by PLAN-19. The screen shows it here |
| F-05/AC-1, AC-2, AC-3, AC-8 | At the server by PLAN-18 and PLAN-19. The screen of the driver comes with PLAN-28 |
| N-08 | Built for the rider up to the acceptance: a new state shows within 5 seconds without the channel. Its status did not change, and PLAN-29 has its check |

## 5. Pipeline

The request is [omardefdev/taxi#43](https://github.com/omardefdev/taxi/pull/43).

| Job of the [first run](https://github.com/omardefdev/taxi/actions/runs/53075312296), at `89f8d42` | State | Seconds |
| --- | --- | --- |
| `spec` | Green | 5 |
| `secrets` | Green | 11 |
| `server (checks)` | Green | 222 |
| `server (ar-SA)` | Green | 714 |
| `server (en-US)` | Green | 689 |
| `apps` | Green | 301 |
| `deploy` | Green | 237 |

- No job took more than 14 minutes, none failed, and none was started anew. `apk`, `map` and `release` do not run for a request.
- The run of the last commit comes after this file, and so does the run on `main` with `apk`. The request is merged with green checks alone, and the answer to the owner has the result.
- **On this computer** `python tools/ci.py all` passed at its first run, without a variable, in 1,376 s: `spec` 1 s, `server` 1,058 s, `apps` 180 s and `deploy` 138 s. The stage `apk` passed in 121 s.
- The scan for secrets found nothing in the commits of the branch, before each push.

## 6. Choices of PLAN-24 section 7

| Item | Decision, `Proposed (PLAN-24)` |
| --- | --- |
| 1 | D-581 the time of the server, D-582 the clock of the phone decides nothing |
| 2 | D-583 the numbers on a screen, D-584 the forms of a word in the ARB files |
| 3 | D-585 the estimate on the home. It takes the place of D-568 |
| 4 | D-586 the sheet with the service types, D-587 one name for the amount, and cash |
| 5, 6 | D-588 the end of an estimate, D-589 what stands in its way |
| 7 | D-590 the rider confirms what they see, D-591 one key for a press, D-592 an open trip that the server names |
| 8 | D-593 the open trip that the app follows |
| 9 | D-594 the place of the trip, D-595 the wait for a driver |
| 10, 11 | D-597 the cancellation in the search, D-598 no driver found |
| 12, 13 | D-599 the place from the acceptance on, D-600 the link on the home |
| 14, 15 | D-601 the texts, D-602 what the tests play |
| 16 | D-603 the trial `waiting` |
| 17 | D-596 a new search is known from two moments, D-605 the stage `server` with 8 at one time |
| 18 | D-607 the limits |

Beside them: D-604 an old app version in an open trip, and D-606 the scratch folder.

## 7. Where this plan left its prompt or PLAN-24 section 3

- **P-7 to P-13 stand in one commit.** The sheet, the request and the open trip were built together in the copy of the first try, and none of them builds alone.
- **P-17 was written beside the runs of the stage `server`,** before P-14 to P-16 had ended.
- **The place of the trip has no state "loading".** The app has read a trip before it shows its place. Without a trip the place leads to the home after one frame.
- **Without a connection the place of the trip has no button for a new try.** It says that the app is connecting again, because it reads the trip again by itself.
- **The played map learned to hold several maps at one time,** because the place of a trip has a map above the one of the home. No line of `taxi_maps` that an app uses changed.
- **The rule for the texts learned the forms of a number.** `tools/app_rules.py` took the first word of each form for a placeholder. It still refuses a text with another placeholder, and a test holds both.

## 8. The first try

Sixteen tries are in the progress log. No fact of PLAN-24 section 2 was wrong.

| Try | Found |
| --- | --- |
| The header `Date` | Kestrel writes it on every answer, a refusal and 503 too. The proxy hands it on by its settings. Nobody looked at the host. The servers in the memory of the tests send none |
| A wrong clock | A phone that is an hour off ended each estimate at once before |
| The two moments | Equal to the last digit at the first search, and later after a trip was given back |
| The processors | One class takes 27.7 s with 32 and 22.5 s with 8 |
| The sheet | At 130 percent on 360 by 640 the button was out of sight, so the sheet got a part that never scrolls |
| A trial in the rider app | The state of the app runs without a screen, so the trial stands in `apps/rider/tool` |

What the server answers for each refusal: `catalog.outside_service_area` and `catalog.route_not_found` with 422, two points closer than 50 metres with 400 at the field `dropoff`, `common.rate_limited` with 429 and its time, `common.temporarily_unavailable` with 503 while the route service is away, `trips.active_trip_exists`, `trips.estimate_used`, `catalog.estimate_expired`, `catalog.service_type_unavailable` and `trips.invalid_transition` with 409. A point without a service type gets 200 and an empty list. The progress log has the whole table.

## 9. The screens

| Screen | States with a picture |
| --- | --- |
| The home with both points, S-R-07 | The estimate is awaited, shown, with another type, ended, new after a refusal. Outside the service area, no type, no route, two points too close, the limit, not available, offline. The request is on its way, without an answer, and the limit |
| The home with an open trip, S-R-05 | The link in a search, and after an end |
| The place of the trip, S-R-08 | Searching, searching again, offline, the question before the cancellation, a cancellation without an answer, no driver found |
| The place from the acceptance on | A state with a driver, completed, cancelled |

Each is there in Arabic and English. `python tools/pictures.py` puts them into `build/pictures/100`, which git ignores. A test makes each picture, and no phone showed one.

## 10. The host of the owner

**Nothing went to it before this file.** P-20 runs only when the owner names the test environment for this plan, and nobody did. After the merge a release needs these commands, once and in this order, on the newest `main`: `python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test server 100`. Then `python tools/live_trial.py --environment test apps sending notifications`, then `trip`, and then `waiting`. This plan has no migration. The result of a release stands in the answer to the owner.

## 11. The ports and the stage `server`

| When | Seconds, `ar-SA` and `en-US` | Free ports at the end, of 16,384 |
| --- | --- | --- |
| P-0, both beside each other with 4 processors each, 2,827 tests each | 739 and 725 | 15,385 |
| P-3, first run, without the variable set, 2,828 tests each | 482, then it ended | 15,211 |
| P-3, second run, the same way | 478 and 491 | 15,168 |
| **P-18, whole, inside `ci.py all`** | 513 and 478, with the build and the checks 1,058 | 15,141 |

**One run of four failed, in one test:** `EventServerTests.An_event_of_another_server_is_handled_within_two_seconds_too` of PLAN-04 missed its limit of 2 seconds, in the minute in which another project on this computer started a server for sign-ins. It passed in every later run, twice while containers of that project started again. On the day of PLAN-23 five runs failed here by such limits. `tools/ci.py` prints `DOTNET_PROCESSOR_COUNT=8` before the command, and no test changed for it.

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-185: does the wait show how long a search may still take | Team, PLAN-44 |
| Q-186: does the app ask for a new estimate by itself | Team, PLAN-44 |
| Q-187: is a rider who cancels in the search asked for a reason | Team, PLAN-25 |
| Q-188: does the app follow more than one open trip | Team, PLAN-44 |
| Q-189: does the app open the place of an open trip at its start | Team, PLAN-44 |
| Q-190: how is an amount written for a rider | Team, PLAN-25 |
| Q-191: where does the time of the server come from in a browser | Team, PLAN-72 |
| Q-192: what tells an app that a search is a new one after a booking | Team, PLAN-60 |

This plan stands on the defaults of two open questions: **Q-126**, the number of a trip, and **Q-179**, the name of the point of a saved address. **Q-133** stays open and stands before PLAN-41 now.

## 13. What is on the computer now

Nothing that the plan started still runs, and nothing was installed. The scratch folder of this plan was `build/plan24` inside the repository, and it is gone. The map services did not run before, and they are stopped. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stay, as the prompt says. The pictures of the screens are in `build/pictures/100`. The four images that the stage `deploy` built here are removed. Six images and two empty networks that earlier plans left stay, and so does the stopped database of development.

## 14. What a later plan must know

- **PLAN-25:** `TripScreen` in `apps/rider/lib/screens/trip_screen.dart` is the place to build into, and `openTripProvider` the state to watch. The driver, the vehicle, the code and the way to call take the place of `TripFacts` from `Accepted` on. The payment and the rating belong to `AwaitingPayment` and `Completed`, and the choice of a reason into `_cancel`. Until then every cancellation in the search carries `rider_changed_mind`. Take `amountText` for an amount, `timeText` for a time that runs, and `serverTimeProvider` for the age of a location.
- **PLAN-26:** the notifications of a search have no screen yet. The app reads the trip and shows no list of them.
- **PLAN-27, PLAN-28:** a rider sees "searching again" from the moment at which a driver gives a trip back, and the time of the search begins at zero. A deadline of an offer needs the time of the server too. The trial `waiting` plays one driver through the client, without a screen.
- **PLAN-41:** the exception of `Q-133` has to hold for every path of an open trip: `GET /trips/current`, `GET /trips/{id}`, `POST /trips/{id}/cancel`, and for the driver `arrive`, `start`, `end`, `no-show`, `cash-payment`, the offers and the locations. The settings and the channel belong to them.
- **PLAN-43:** one request makes one estimate for each change of a point, one `POST /trips`, and one reading for each new state. Without the channel there is one reading every 5 seconds.
- **PLAN-44:** a request on a real phone, a phone with a wrong clock, and the small screen. Section 6 of the guide has the steps.
- **PLAN-60:** the first search of a booking begins after its request, so it needs a sign of its own (`Q-192`).
- **PLAN-72:** a browser shows the header `Date` only when the server opens it (`Q-191`).

## 15. Readiness and timing

**PLAN-25 can start:** Q-36, Q-109, Q-187 and Q-190 come before it. PLAN-26: Q-147, Q-149, Q-151, Q-155, Q-156, Q-165. PLAN-27: Q-87, Q-88, Q-134, Q-183. PLAN-28: Q-142, Q-143, Q-150. PLAN-41: Q-133 beside its others. PLAN-44: Q-185, Q-186, Q-188, Q-189 beside its others. PLAN-60: Q-192. PLAN-72: Q-191. Each has a default.

**Timing:** start 2027-01-01 03:07 Damascus time, first push at 05:22, and this file is of 05:40. The computer neither slept nor started anew. The first run on GitHub used about 40 minutes of the pipeline.
