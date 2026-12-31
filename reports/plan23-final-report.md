# PLAN-23 — Final report

## 1. Summary

1. The home of the rider app is the main map. The pin in its middle is the pickup point, and its name follows each rest of the map.
2. A rider searches for a place, or takes a point from the pin, from a saved address or from the own location. With both points the home shows both markers and both names.
3. A rider keeps up to 20 addresses at the server: one home, one work, and others. Nobody else reaches them, and the database removes them in the moment in which the account is deleted.
4. The own location is optional. The app asks for it after a press of its button alone, reads it only while a screen with a map or the search is in front, and stores it nowhere.
5. **What does not work yet outside a test: no phone read a location or showed the main map, and no person saved an address.** A trip cannot be requested from the home before PLAN-24.

## 2. What exists

| What | Content |
| --- | --- |
| The saved addresses | `identity.saved_addresses` and four operations below `/rider/saved-addresses`. A type, a point and a description of one line with at most 100 characters. The app makes the identifier, so a repeat stores nothing new |
| Their rules | One home and one work by an index, the limit `cfg.maps.saved_addresses_max` by a lock on the row of the rider. Two new codes of an error |
| The triggers | One removes the addresses with their account, also under the version of before. One refuses an address for a deleted account |
| The member `taxi_own_location` | Six states, a measurement every 5 seconds, none older than 2 minutes. It ends when nobody listens or the app is hidden. APP-1 lets the rider app alone use it |
| The two permissions | The precise and the approximate location, while the app is in use, each with its reason in `apps/permissions.json` |
| The main map, S-R-05 | The map with the sheet below it, the pin, the ways to the profile and the addresses, the button of the own location, both points |
| The search and the pin, S-R-06 | One question 300 ms after the last letter. The pin and the saved addresses stay in reach in every state |
| The trip points | `tripPointsProvider`, in the memory alone. They go with the sign-out |
| The saved addresses, S-R-13 | The list and the form, with a question before a home is replaced and before a deletion |
| The trial | `python tools/live_trial.py apps` saves two addresses, is refused a second home, changes, deletes, and finds an empty list after the number registered again |
| The tests | 2,827 of the server under each of two cultures, 57 more than before, with four races of 100 each. 838 of the apps, 184 more than before |

## 3. Acceptance criteria of PLAN-23

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-23-a | Pass | `a28531d`, and the progress log, P-0. The stage `server` passed at its third run then: section 8 |
| AC-23-b | Pass | Progress log, P-2. One fact was wrong: section 8 |
| AC-23-c, d, e, f, g | Pass | `SavedAddressTests` |
| AC-23-h | Pass | `SavedAddressTableTests`, `SavedAddressLeakTests`, and the progress log, P-16, for the version of before |
| AC-23-i | Pass | `SavedAddressRaceTests` |
| AC-23-j | Pass | `SavedAddressTableTests`, `SavedAddressLeakTests` |
| AC-23-k | Pass | `DescriptionTests`, `taxi_client_test.dart`, `git diff` of `api/` |
| AC-23-l | Pass | `own_location_test.dart`, `test_app_rules.py` |
| AC-23-m | Pass | The stage `apk` here, and one release build of the rider app |
| AC-23-n, o | Pass | `main_map_test.dart`, `sign_in_test.dart`, `registration_test.dart`, and the pictures |
| AC-23-p, q | Pass | `search_test.dart`, and the pictures |
| AC-23-r | Pass | `trip_points_test.dart`, and the pictures |
| AC-23-s | Pass | `addresses_test.dart`, and the pictures |
| AC-23-t | Pass | `navigation_test.dart`, `places_test.dart`, and the tests of both apps |
| AC-23-u | Pass | `leak_test.dart`, `playedScreens`, the stage `apps` |
| AC-23-v | Pass | Progress log, P-15 |
| AC-23-w | Pass | Progress log, P-16, and section 11 |
| AC-23-x | Pass | 24 of 24 |
| AC-23-y | After this file | Section 5. The merge and the state of the tree are in the answer to the owner |
| AC-23-z | Not yet | No message of the owner names the test environment for this plan |

19 rules were broken on purpose in a copy: 12 of the apps and 7 of the server. The tests noticed 18 at once. **One they did not:** a name of a point that comes late could take the place of a newer one. Two new tests notice it now.

**Not proven:** what a real phone answers to the question for the location, how long the first location takes without Google Play services, whether it is accurate to 100 metres inside a house, and the 4 seconds of N-38.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-03/AC-1 | Built at the server since PLAN-11 and shown here. It waits for the owner of `Q-95` |
| F-03/AC-2, AC-3 | Built by PLAN-11 and PLAN-14. The app shows their results |
| F-03/AC-4, AC-5 | Built here, on the screens |
| F-03/AC-6, AC-7, AC-8, AC-9 | Built here, at the server and on the screens |
| F-01/AC-1 | Built here: a sign-in and a registration end on the main map |
| F-12/AC-9, F-12/BR-8 | Built here for the saved addresses. The trips were PLAN-22 |
| C-06/AC-1 | Built here for the main map. The documents were PLAN-22 |
| N-38 | The home waits for the settings of the app alone. Nobody measured it on a phone. Its status did not change |
| R-08 | Both permissions have their reasons, and the app works without them. Its status did not change |

## 5. Pipeline

The request is [omardefdev/taxi#42](https://github.com/omardefdev/taxi/pull/42).

- **[First run](https://github.com/omardefdev/taxi/actions/runs/52957511174), at `4a59604`:** `spec` 7 s, `secrets` 9 s, `server (checks)` 171 s, `apps` 186 s, `deploy` 249 s and `server (en-US)` 686 s were green. **`server (ar-SA)` was red after 985 s,** in one test of PLAN-04. The support of that test had a race, which section 7 names. That is above the 14 minutes that the prompt asks to name, and below its 17. The machine was a slow one: its build took 72 s, and 52 and 56 s in the last run on `main`. There the same two jobs took 696 s (`ar-SA`) and 786 s (`en-US`), so the machines differ by more than the new tests add. Nobody measured what those add alone.
- **[Second run](https://github.com/omardefdev/taxi/actions/runs/52963932719), at `d2c41b1`:** `spec` 5 s, `secrets` 7 s, `server (checks)` 155 s, `deploy` 208 s, `apps` 242 s and `server (en-US)` 711 s were green. **`server (ar-SA)` was red after 757 s,** in another test, of PLAN-22: it took six digits in the number of a migration for a code of a rider. That is a chance of about one in 600 runs, and no leak.
- The run of the last commit comes after this file. The request is merged with green checks alone, and the answer to the owner has the result.
- **On this computer every stage passed:** `spec` 1 s, `apps` 211 s, `deploy` 293 s, `apk` 140 s, and `server` in its three parts, three times whole, the last time with every repair. The stage `server` needed several runs before: section 11.
- The scan for secrets found nothing in the commits of the branch, before each push.

## 6. Choices of PLAN-23 section 7

| Item | Decision, `Proposed (PLAN-23)` |
| --- | --- |
| 1 | D-555 the table with its index, D-556 the triggers |
| 2 | D-557 the four operations, D-558 the identifier that the app makes |
| 3, 4 | D-559 the description, D-560 one home and one work, the limit, and the two codes |
| 5 | D-561 the setting: 20, from 1 to 50 |
| 6 | D-563 the member, and APP-1 |
| 7 | D-564 the permissions, D-565 the words of the home before it asks |
| 8 | D-567 the main map, D-568 what it does not show |
| 9 | D-566 when a location sets the pickup point |
| 10, 11 | D-569 the name of a point, D-570 the search, D-571 the pin |
| 12 | D-572 the trip points |
| 13, 14 | D-573 the saved addresses on the screen, D-574 the places of the app |
| 15, 16 | D-575 the marker, D-576 the texts |
| 17, 18 | D-577 what the tests play, D-580 the limits |

Beside them: D-562 the owner alone, D-578 the trial of the map on a device, D-579 the scratch folder.

## 7. Where this plan left its prompt or PLAN-23 section 3

- **P-10 to P-13 stand in one commit.** The search opens the pin and the form of an address, and the form opens the search, so none of them builds alone.
- **The release build of the rider app needed a rule for its shrinking.** The package of the location brings parts of Google Play services, which D-220 forbids there. The app leaves them out, and only a release build fails without `proguard-rules.pro`. The stage `apk` builds debug alone.
- **`tools/map_trial.py` takes the driver app alone now.** It opened the temporary screen of the map, which the rider app no longer has. It could not end the registration of a rider since PLAN-22 either. It needs a device, and this plan uses none. Condition 2 of the gate G0 names both apps, so a person looks at the main map by hand until `Q-184` is answered.
- **The marker is tried in one mode of the theme**, because the apps have only the light one.
- **Four older tests failed by chance and are repaired.** None expects less than before. `PlaceLeakTests` took a random hash for a place, about once in 430,000 hashes. `DeletionLeakTests` and `LeakTests` took the number of a migration for a code. Each has a check now that the search still finds what it looks for. In two others the support had a race. `TaxiHost` made clients in a list that does not bear two threads. The played crash of `EventProbes` could end the connection of a second worker too. Both were shown in the scratch copy first. 20,000 clients broke the list in the first round, and ten rounds passed after the repair. With a slow worker 24 of 24 rounds of the crash hung, and none of 24 after it.
- **Without a connection the home hides the words about the location**, because both notices together pushed a button below the edge.

## 8. The first try

Sixteen tries are in the progress log. One fact of PLAN-23 section 2 was wrong: the test environment runs PLAN-22 already, since 2026-12-31. A release of this plan brings this plan alone.

| Try | Found |
| --- | --- |
| The scratch folder | No stage reads `build/plan23`, also with broken files in it |
| The table and the triggers | A deletion through the version of before removes the addresses too |
| The package of the location | It brings Google Play services and a service of the type `location`. The app has neither |
| The view of both points | It was made for the height of the sheet before, so a higher one hid a point. The home shows it again when its sheet changes |
| 130 percent on 360 by 640 | The sheet of the home is higher than its share, so it scrolls |
| A test of an earlier plan | `PlaceLeakTests` failed by chance: section 7 |

**What the package does, as its source says, and no test shows:** Android says "refused for good" only as the answer to a question. A question that is cancelled never answers, so the member asks again when the app comes back. On iOS the package reads in the background unless it is told not to, and the member tells it.

## 9. The screens

| Screen | States with a picture |
| --- | --- |
| The main map | Loading, not shown, with a name, offline, the channel is late, a destination alone, both points. For the location: not asked, refused, switched off, awaited, known only about |
| The search | Before a text, loading, results, nothing found, not available, an error, offline |
| The pin | With a name, and without one |
| The saved addresses | The list, empty, loading, an error, offline, the question before a deletion |
| The form of an address | New, changed, the search for its point, refused, the question before a home is replaced, the limit |

Each is there in Arabic and English. `python tools/pictures.py` puts them into `build/pictures/100`, which git ignores. A test makes each picture, and no phone showed one.

## 10. The host of the owner

**Nothing went to it before this file.** P-20 runs only when the owner names the test environment for this plan, and nobody did. After the merge a release needs these commands, once and in this order, on the newest `main`: `python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test server 100`. Then `python tools/live_trial.py --environment test apps sending notifications`, and `trip`. A change of the neighbour is accepted only with the word of the owner. The version of before works on the new database. When the owner names it later, the result is in the answer to the owner.

## 11. The ports and the stage `server`

| When | Free ports at the end, of 16,384 | Time of the stage, both cultures |
| --- | --- | --- |
| Before the plan | 15,513 | 1,016 s, 2,770 tests each |
| `ar-SA` at `290aefb`, `en-US` at `28a86d9` | 15,043 and 15,729 | 670 and 582 s, 2,825 tests each |
| Whole, at `4a59604` | 14,917 | 1,163 s, 2,825 tests each |
| Whole, at `efff4d3` | 15,334 | 1,045 s, 2,825 tests each |
| **At the end of the plan:** `checks` at `aa480dd`, both cultures at `9e0720e` | 15,540 | 1,214 s, 2,827 tests each |

**Seven runs of this day failed or were cut off,** five with one to seven failed tests and two by a restart of the computer. The tests that failed changed from run to run, all of them belong to earlier plans, and nearly all missed a limit of real time. Older classes ran as fast on the branch as on the version of before, so this plan is not the cause. The computer runs 32 classes at one time, beside other projects in the same Docker. With `DOTNET_PROCESSOR_COUNT=8` or 4 before the same command, every test passed in `en-US`. `ar-SA` passed after two containers of another project no longer ran: one had ended by itself, and one was stopped at the word of the owner. GitHub runs 4.

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-176: may the rider app ask for the precise location | Authority, PLAN-44 |
| Q-177: does a saved address stay as long as its account | Authority, PLAN-40 |
| Q-178: may staff read one for a complaint | Team, PLAN-38 |
| Q-179: does it keep the name that the map gave its point | Team, PLAN-24 |
| Q-180: does the server limit the questions of a search | Team, PLAN-43 |
| Q-181, Q-182: a location far from the map, and the last destinations on the home | Team, PLAN-44 |
| Q-183: does the driver app read its location through the new member | Team, PLAN-27 |
| Q-184: who teaches the trial of the map the main map | Team, PLAN-44 |

This plan stands on the defaults of three open questions: **Q-01**, where the saved addresses live, **Q-10**, the three types, and **Q-95**, how the search is measured. All stay open.

## 13. What is on the computer now

Nothing that the plan started still runs. The scratch folder of this plan was `build/plan23` inside the repository, and it is gone. So are the images that the stage `deploy` built here, and two databases that runs of the tests left when the computer restarted. The folders `C:\taxi-plan21` and `C:\taxi-plan22` of earlier plans stay, as the prompt says. Images and two empty networks that an earlier plan left on 2026-12-25 stay too. The pictures of the screens stand in `build/`. One image that the repository pins, the one of the .NET SDK, was used for the scan. Nothing was installed, and no setting of Windows changed.

## 14. What a later plan must know

- **PLAN-24:** `tripPointsProvider` in `apps/rider/lib/state/trip_points.dart` has both points, and `areBoth` says when an estimate can be asked for. A `ChosenPlace` keeps the point and what the app knows of it: a name, the word of the rider with the type, or that it came from the phone. The pickup point is missing while the location is known only about. The services and the fare go into the sheet of the main map, which takes 60 percent at most. The state "outside the service area" and the link to an open trip are missing there.
- **PLAN-25, PLAN-26:** a screen behind the home gets its place in `rider_places.dart` and a line in `places_test.dart`. No place has a point or a text in it.
- **PLAN-27:** APP-1 keeps `taxi_own_location` to the rider app (`Q-183`). `MarkerKind.own` is in `taxi_maps`. The temporary home and the temporary map serve the driver app alone and go with it.
- **PLAN-34, PLAN-38:** staff have no path to a saved address (`Q-178`).
- **PLAN-40:** the database removes the addresses with their account, so the retention has nothing to do for them (`Q-177`).
- **PLAN-43:** a typed text makes one question for each pause of 300 ms, and each rest of the map one for a name (`Q-180`).
- **PLAN-44:** N-38 on a phone, the location of a real phone, the trial of the map (`Q-184`), and the limits that a phone corrects: 100 metres, 2 minutes, 5 and 10 seconds, 5 metres (D-566, D-580).
- **PLAN-45:** the two permissions with their reasons, for the change file and for R-08 (`Q-176`).

## 15. Readiness and timing

**PLAN-24 can start:** Q-126, Q-133 and Q-179 come before it. PLAN-25: Q-36, Q-109. PLAN-26: Q-147, Q-149, Q-151, Q-155, Q-156, Q-165. PLAN-27: Q-87, Q-88, Q-134, Q-183. PLAN-34: Q-77, Q-81, Q-169. PLAN-38: Q-09, Q-25, Q-41, Q-162, Q-178. PLAN-40: Q-177 beside its others. PLAN-43: Q-113, Q-122, Q-180. PLAN-44: Q-176, Q-181, Q-182, Q-184 beside its others. Each has a default.

**Timing:** start 2026-12-31 09:47 Damascus time. The run stood still from 10:02 to 10:25, and for about 20 minutes after 12:20. The first push was at 14:36, and this file is of 17:45. The computer was off from 15:49 to 17:10, and Docker ran again at 17:21. The first two runs on GitHub used about 73 minutes of the pipeline.
