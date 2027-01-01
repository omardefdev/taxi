# PLAN-25 — Final report

## 1. Summary

1. From the acceptance on the rider sees the driver, the vehicle, the trip code, the vehicle on the map and the arrival time, and calls the driver with one press.
2. The rider cancels with a reason, in the search and with a driver. Nothing is shown as cancelled before the server said so.
3. At the end the rider sees the final fare beside the estimated one, pays in cash, and rates the trip.
4. Each party of a trip reads the phone number of the other one only while a driver holds the trip. No other answer has one, and the module Trips keeps none.
5. **What does not work yet outside a test:** no phone showed a screen of this plan, no vehicle drove, and nobody called, paid or rated. The history and the notifications come with PLAN-26, and the driver app has no screen for a trip.

## 2. What exists

| What | Content |
| --- | --- |
| The number of the other party | `phone` in `driver` and in `rider` of the answer of a trip. `TripSight` decides who reads it and when, with one rule for both directions |
| The setting | `cfg.tracking.signal_lost_s`, 30 seconds, from 10 to 300, for the rider app alone |
| What an event means | A new state and a new code read the trip. A place of the driver and a notification read nothing |
| The place of the driver | `driverPlaceProvider`: the newest place with its moment and its direction, in the memory alone and in three states alone |
| S-R-09 | The sheet with the state, the driver, the vehicle and what was asked for. The code and «اتصال بالسائق» stay in sight below it |
| The arrival time | `driverWayProvider`: one question for a route in 15 seconds at most, after a move, and only while somebody sees the answer |
| The lost signal | `isSignalLostProvider`, in the time of the server, with the age of the last place as a time that runs |
| S-R-10 | The reasons, three in the search and five with a driver, none chosen at the beginning |
| S-R-11 | The payment with the parts of the fare, and no button for it. Then the completed trip with its rating |
| The trial | `python tools/live_trial.py ride`: two trips of the state of the rider app at a real server, one cancelled and one rated |
| The tests | 18 of the server more, 2,846 under each of two cultures. 1,300 of the apps, 215 more than before: 799 of the rider app, 118 of the driver app, 202 of the core, 65 of the components, 26 of the map and 90 of the location |

## 3. Acceptance criteria of PLAN-25

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-25-a | Pass | `a1fda08`, and the progress log, P-0. One test of an earlier plan failed there once by chance, and is repaired |
| AC-25-b | Pass | Progress log, P-2. One fact was different: a code has 6 digits at most |
| AC-25-c | Pass | `PartyNumberTests`, under both cultures |
| AC-25-d | Pass | `PartyNumberLeakTests`, and a number that was planted in three places |
| AC-25-e | Pass | `SettingTests`, `settings_test.dart`, `python tools/api.py check`, and the trial `trip` with the client of before |
| AC-25-f | Pass | `driver_place_test.dart`: twenty places and no reading |
| AC-25-g | Pass | `driver_place_test.dart`, `leak_test.dart` |
| AC-25-h, i, j, k | Pass | `ridden_trip_test.dart`, and the pictures |
| AC-25-l, m | Pass | `driver_way_test.dart`, with a phone an hour ahead and an hour behind |
| AC-25-n | Pass | `cancellation_test.dart`, and the pictures |
| AC-25-o | Pass | `payment_test.dart`, and the pictures |
| AC-25-p, q | Pass | `rating_test.dart`, and the pictures |
| AC-25-r | Pass | `driver_place_test.dart`, `driver_way_test.dart`, `ridden_trip_test.dart`, `PartyNumberTests` |
| AC-25-s | Pass | `leak_test.dart`, `playedScreens` with 17 new ones, the stage `apps` |
| AC-25-t | Pass | `ridden_trip_test.dart` in `packages/core` |
| AC-25-u | Pass | `ride` passed twice, in 129 and 119 s, then `waiting` 102 s, `trip` 215 s, `maps` 100 s, `apps` 69 s, `sending` 55 s and `notifications` 98 s. The map services are stopped |
| AC-25-v | Pass | `git diff`, `python tools/db.py check`, the stage `apk`, section 11 |
| AC-25-w | **Fail in one point** | Each part of `ci.py all` passed on this computer, and never all of them in one run. Section 4 of the prompt foresees it, and section 11 has the runs. Everything else of it holds: section 5 |
| AC-25-x | Pass | 24 of 24 |
| AC-25-y | After this file | Section 5. The merge and the state of the tree are in the answer to the owner |
| AC-25-z | Not yet | No message of the owner names the test environment for this plan |

**55 rules were broken on purpose in copies:** 8 of the server and 47 of the app. The tests noticed 53 at once. The two others were a hidden app that asks for a route and a lost signal that does. Their tests are sharper now, and **one of them found a real fault:** after its return the app asked for a route from the place of before. It reads the trip first now. A last check came after them, that no button keeps a trip whose cancellation is on its way. Its first form did not notice the fault, and the second one does.

**Not proven:** how a vehicle looks that moves in steps, whether the code is easy to find at the kerb, what the channel does while a phone sleeps, and how good the arrival time is in real traffic.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-07/AC-4, AC-8 | Completed here, the first on the screen and the second at the server |
| F-07/AC-3, AC-5, AC-6 | At the server by PLAN-16 and PLAN-17. The screen follows them here |
| F-07/AC-7, AC-9 | The call of the driver: PLAN-28 and PLAN-29 |
| F-07/AC-1, AC-2 | Measured on real phones by PLAN-44 |
| F-09/AC-7 | Completed here, on the screen |
| F-09/AC-1 to AC-4, AC-6 | At the server by PLAN-16. The screen of the driver comes with PLAN-30 |
| F-09/AC-5 | At the server by PLAN-16 and PLAN-19. The pages of staff come with PLAN-31 and PLAN-32 |
| F-11/AC-2, AC-5, AC-7 | The first two at the server before. All three on the screen here |
| F-11/AC-1, AC-3, AC-4, AC-6 | At the server by PLAN-20. The app sends and shows what they say |
| C-05/AC-1, AC-6 | At the server before, and completed on the screen here |
| C-05/AC-2 to AC-5, AC-7 to AC-9 | At the server by PLAN-20. PLAN-29 takes the code from the driver, and the page of staff for AC-7 comes with PLAN-32 |
| C-15/AC-5 | At the server before, and completed on the screen here |
| C-15/AC-1 to AC-4, AC-6 to AC-8 | At the server by PLAN-21. AC-3 and AC-8 wait for the driver app of PLAN-29 |
| N-08 | Built for the rider up to the rating. Its check waits for PLAN-29, and its status did not change |
| R-07 | The rider has the code in the app beside the SMS. Its status stays "to be confirmed with the authority" |
| R-21 | The driver reads the number of the rider at the server. The button comes with PLAN-29. Its status stays the same |

## 5. Pipeline

The request is [omardefdev/taxi#44](https://github.com/omardefdev/taxi/pull/44).

| Job of the [first run](https://github.com/omardefdev/taxi/actions/runs/53135078845), at `2aa98c4` | State | Seconds |
| --- | --- | --- |
| `spec`, `secrets` | Green | 4, 7 |
| `server (checks)` | Green | 133 |
| `server (ar-SA)` | Green | 990 |
| `server (en-US)` | Green | 938 |
| `apps` | Green | 299 |
| `deploy` | Green | 275 |

- **Two jobs took more than 14 minutes, and none more than 17:** `server (ar-SA)` with 16.5 and `server (en-US)` with 15.6. This plan added 18 tests to each. The 14 that need a server take 35 s at most when they run alone. In PLAN-24 the same code took 675 s and then 990 s there, so the rest is the swing of the machines. None failed, and none was started anew.
- **On this computer** each stage passed, and `python tools/ci.py all` never as a whole: `spec` 1 s, `apps` 239 s, `deploy` 262 s, `apk` 61 s, and the stage `server` in parts (section 11).

- The run of the last commit comes after this file, and so does the run on `main` with `apk`. The request is merged with green checks alone, and the answer to the owner has the result.
- The scan for secrets found nothing in the commits of the branch, before each push.

## 6. Choices of PLAN-25 section 7

| Item | Decision, `Proposed (PLAN-25)` |
| --- | --- |
| 1 | D-608 the number of the other party, D-609 where it comes from and where it is not |
| 2, 3, 4 | D-610 the setting of a lost signal, D-611 what an event means for an open trip, D-612 the place of the driver |
| 5 | D-613 the place of the trip with a driver. It takes the place of D-599 |
| 6, 7 | D-614 the trip code, D-615 the driver and the vehicle |
| 8 to 11 | D-616 the call, D-617 the map, D-618 the arrival time, D-619 a lost signal |
| 12 | D-620 the reasons, D-621 what comes back from a cancellation. They take the place of D-597 |
| 13 | D-622 the payment |
| 14 | D-623 the completed trip, D-624 the rating |
| 15 | D-625 the texts |
| 16, 17 | D-626 what the tests play, D-627 the trial `ride` |
| 18 | D-630 the limits. One moved: the sheet may take more than 60 percent of the screen while a keyboard is open |

Beside them: D-628 the two members as the only change of the interface, and D-629 the scratch folder.

## 7. Where this plan left its prompt or PLAN-25 section 3

- **P-6 to P-12 stand in one commit.** One screen and its state were built together in the copy of the first try.
- **P-15 was written beside the trials,** before P-13 had ended.
- **The sheet may be higher than 60 percent of the screen while a keyboard is open.** On a small phone the comment did not fit beside it.
- **The vehicle moves in one step from one place to the next.** PLAN-25 leaves the movement open, and the map library gives a marker no movement of its own.
- **The driver of the trial drives the last 360 metres to the pickup point** and the first 360 of the ride. The whole way is almost 3 km, and the server refuses places that are too fast.
- **The sentence below an estimate has the word of the glossary now,** «الأجرة النهائية» in place of «السعر النهائي», so that one amount has one name from the request to the payment.
- **One test of an earlier plan is repaired:** `DeletedRiderTests` read a key of the fast store whose time had just ended. It expects as much as before.

## 8. The first try

Twelve tries are in the progress log, with every answer that has a trip and every event.

| Try | Found |
| --- | --- |
| The answers with a trip | The two that are kept for a repeat have no number: one trip searches, and the other one is completed |
| The events | Before this plan each place of the driver made the app read the whole trip, about 30 times in a minute. Now none does. Five changes of a state make one reading each, before and now |
| The route | 11 ms in the middle and 48 ms at most for 20 questions in a row. Without the route service the answer comes after 2.1 s |
| The reasons | The server takes all five in every state that can be cancelled, so the app alone leaves two out |
| The rating | It does not change the version of the trip, so the app takes its answer and waits for no event |
| The code | `cfg.trip.code_length` allows 6 digits at most, and PLAN-25 speaks of 8. The screen holds both |

## 9. The screens

| Screen | States with a picture |
| --- | --- |
| S-R-09 | The driver is on the way, without a place yet, with a late channel, with a lost signal. The driver waits. The ride. A long code, and no code |
| S-R-10 | In the search, with a driver, offline, a refused text, no longer possible |
| S-R-11 | Awaiting the payment, the same with the minimum fare, completed, the rating filled, refused, offline, its time is over, rated |
| The end of a cancelled trip | With the two markers alone |

Each is there in Arabic and English. `python tools/pictures.py` puts them into `build/pictures/100`, and with `130` into `build/pictures/130`, which git ignores. A test makes each picture with a plain area in place of the map, and no phone showed one.

## 10. The host of the owner

**Nothing went to it before this file.** P-18 runs only when the owner names the test environment for this plan, and nobody did. After the merge a release needs these commands, once and in this order, on the newest `main`: `python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test server 100`. Then `python tools/live_trial.py --environment test apps sending notifications`, then `trip`, then `waiting`, and then `ride`. This plan has no migration. The result of a release stands in the answer to the owner.

## 11. The ports and the stage `server`

| Run | Seconds, `ar-SA` and `en-US` | Result | Free ports at the end, of 16,384 |
| --- | --- | --- | --- |
| P-0, 2,828 tests each | 467, then 453 and 540 | `DeletedRiderTests` failed once in `en-US` by chance, and is repaired | Not counted |
| P-16, first, inside `ci.py all`, 2,846 tests each | 458 and 529 | `AcceptanceRaceTests.One_driver_wins_each_trip` in `en-US`: one answer 503 in 1,000 races | 15,174 |
| Second, inside `ci.py all` | 549, then it ended | `EventServerTests`, the event of another server came after its 2 seconds | Not counted |
| Third, with 4 processors | 624, then it ended | `EventServerTests`, the event of the same server came after its 2 seconds | Not counted |
| **Fourth, `en-US` alone** | 481 | Passed | 15,181 |

**Three runs of four failed in P-16, each in one other test of an earlier plan.** In all of them another project on this computer ran its own trials with up to ten containers. Nothing of it was stopped. The two classes alone passed at once in both cultures. That events come late under such a load is known since PLAN-23. The one answer 503 is new: it says that the database had a fault that passes, the trip had one winner all the same, and the cause is not known. When it comes again, the log of the test database is the place to look. No test was changed for any of this.

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-193: does a rider read the digits of the number of the driver | Team, PLAN-44 |
| Q-194: which reasons is a rider offered in the search | Team, PLAN-44 |
| Q-195: does the app or the server ask for the arrival time | Team, PLAN-43 |
| Q-196: does the rating open by itself after a trip that ended while the app was closed | Team, PLAN-26 |
| Q-197: does a rider see a fee before a cancellation | Team, PLAN-46 |
| Q-198: is the code kept out of a picture that the phone takes of its screen | Team, PLAN-41 |
| Q-199: how long does a vehicle stay on the map after its signal was lost | Team, PLAN-44 |
| Q-200: does the rider see the parts of the final fare or the total alone | Team, PLAN-26 |

This plan stands on the defaults of four open questions: **Q-36**, the numbers that the parties see, which is a question for the company, **Q-109**, the names of the colours, **Q-187**, a reason in the search, and **Q-190**, how an amount is written.

## 13. What is on the computer now

Nothing that the plan started still runs, and nothing was installed. The scratch folder of this plan was `build/plan25` inside the repository, and it is gone. The map services did not run before, and they are stopped. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stay, as the prompt says. The pictures of the screens are in `build/pictures`.

## 14. What a later plan must know

- **PLAN-26:** the place of the trip lets a completed trip go with «ليس الآن» and with the way back, and nothing leads to it again. The history offers the rating while the trip has `ratingOpenUntil`. `RatingForm`, `FinalFare` and the texts of the parts fit the history and the invoice. The app does nothing with `NotificationCreated`, so no notification of a trip has a screen. Section 7 of the guide has a part for this.
- **PLAN-29:** the driver reads `rider.phone` in every answer of a trip that they hold, and `CallButton` in `packages/ui` opens the phone app. After `arrive` the rider reads that the driver waits, after `start` the code goes, after `end` the amount is there, and after the cash the rating. The rider sees none of it before the server said so.
- **PLAN-32, PLAN-34:** the numbers that staff see follow RL-7 and `perm.identity.contact.view`, and not this plan.
- **PLAN-41:** the exception of `Q-133` has to hold for `GET /maps/route` and `POST /trips/{id}/rating` too, beside the paths that PLAN-24 named. `Q-198` comes before it.
- **PLAN-43:** one trip makes one reading for each new state, two after each return of the app, and one every 5 seconds without the channel. While its place is in sight it makes at most 4 questions for a route in a minute, and none at the pickup point.
- **PLAN-44:** a vehicle that really moves, a call from a real phone, and the limits that a phone corrects: 10 metres for a direction, 50 metres and 15 seconds for a route, 30 seconds for a signal. Section 6 of the guide has the steps.
- **PLAN-45:** R-21 is built at the server for the driver, with the limit of D-608. The authority should confirm the limit.

## 15. Readiness and timing

**PLAN-26 can start:** Q-196 and Q-200 come before it, beside Q-147, Q-149, Q-151, Q-155, Q-156 and Q-165. PLAN-27: Q-87, Q-88, Q-134, Q-183. PLAN-28: Q-142, Q-143, Q-150. PLAN-41: Q-133 and Q-198 beside its others. PLAN-43: Q-195. PLAN-44: Q-193, Q-194 and Q-199 beside its others. PLAN-46: Q-197. Each has a default.

**Timing:** from 12:24 on 2027-01-01 to 15:20, Damascus time, when this file was written. The first run of the request used 48 minutes of the pipeline, each job rounded up. The run of the last commit and the one on `main` stand in the answer to the owner.
