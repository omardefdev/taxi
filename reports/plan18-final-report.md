# PLAN-18 — Final report

## 1. Summary

1. A trip that searches finds its driver. The dispatch asks who is present and near, orders them by the time that they need on the roads, and sends offers with a deadline: to one driver after the other, or to several at once.
2. Two drivers never win one trip. In 1,000 races with the fast store and 100 without it one driver won each time, and the trip alone decides.
3. When nobody takes it, the radius grows, and at the end of its time the trip is in `NoDriverFound`. A restart of the server, a second server and a loss of the fast store change nothing of this.
4. Staff can offer a trip to a chosen driver through `IStaffDispatch`, and a command of the team gives a driver his vehicle. 139 new tests of the server under each of two cultures, 1,982 in all.
5. **What does not work yet outside a test:** nobody gets a notification before PLAN-19, no trip starts before its code in PLAN-20, no app shows a search or an offer before PLAN-24 and PLAN-28, and no page of staff offers a trip before PLAN-32. The test environment does not run this version yet, and no driver there has a vehicle.

## 2. What exists

| What | Content |
| --- | --- |
| The search | A row in `dispatch.searches` for each run, with the values of the settings of its start and the moment at which it is due. It keeps no place. It begins and ends by the events of its trip, and the version of the trip tells its runs apart |
| The round | Every second, and at once after a commit that leaves a search due. Four searches side by side. Two servers make one set of offers |
| The candidates | Present, near, available, with a vehicle that fits, without an open offer, and without a refusal of this trip. By arrival time, or by the straight line while the route service is away |
| The offers | A row in `dispatch.trip_offers` with its rank, the way, the radius and its result. The database keeps it from a deletion and from a second open one of a driver |
| Three operations | `GET /driver/offers/current`, `POST /driver/offers/{id}/accept` and `POST /driver/offers/{id}/reject` |
| The acceptance | The trip decides. A key of the store lets the acceptances of one trip go one after the other and decides nothing. The event of the trip repairs what a stopped server left undone |
| The offer of staff | `IStaffDispatch`, with its permission, its audit entry and a sentence for each refusal. The mode `Manual` waits for it and tells `dispatch.trip.assignment_needed.v1` |
| The vehicle of a driver | A column in his account, `IDriverVehicles`, and the command `set-vehicle` |
| Messages and events | `OfferCreated` and `OfferWithdrawn` for the driver, `dispatch.offer.sent.v1` and `dispatch.trip.assignment_needed.v1` for the modules |
| Settings | The seven of the dispatch are in use, with limits and one order |
| Tests | Without a server: the order of the candidates, the radius. With one: candidates, searches, offers, radius, paths, acceptances, ends, staff, leaving drivers, news, tables, settings, the vehicle, and a search for places in every way out. With a store that stops, and with two servers. Of the tools: the commands of the team |
| Documents | Guide, glossary, conventions, lifecycle, settings, C-02, F-05, F-06, F-08, F-16. D-412 to D-440, Q-140 to Q-146 |

Three migrations: two in `Dispatch`, one in `Identity`. All of them add.

## 3. Acceptance criteria of PLAN-18

| ID | Result | Evidence |
| --- | --- | --- |
| AC-18-a, AC-18-b | Pass | `53f83cc`. The read-only files have no difference to it. Progress log, P-0 and P-2 |
| AC-18-c | Pass | `DispatchSettingTests`, `SearchTests.What_staff_change_during_a_search…` |
| AC-18-d, AC-18-e | Pass | `SearchTests`, 12 tests, two of them with two servers |
| AC-18-f, AC-18-g | Pass | `CandidateTests`, `CandidateOrderTests` |
| AC-18-h | Pass | `DispatchTableTests` at the database, `AcceptanceTests`, `SearchRadiusTests` |
| AC-18-i, AC-18-j, AC-18-k, AC-18-l | Pass | `OfferRoundTests`, `RadiusTests`, `OfferPathTests`, `AcceptanceTests` |
| AC-18-m | Pass | `AcceptanceRaceTests`. Section 9 |
| AC-18-n, AC-18-o, AC-18-p | Pass | `SearchEndTests` for n, `StaffOfferTests` for the other two |
| AC-18-q | Pass | `DriverVehicleTests`, `test_deploy_host.py` |
| AC-18-r, AC-18-s | Pass | `LeavingDriverTests`, `DispatchWithoutStoreTests`, `StoreAwayTests` |
| AC-18-t | Pass | `OfferNewsTests`, `DispatchLeakTests` |
| AC-18-u | Pass | Progress log, P-17. The stage `apps` |
| AC-18-v | Pass | The stage `deploy`. 1,117 s and 781 s, both from nothing. The neighbour was asked 753 times and answered each time |
| AC-18-w | Pass | Progress log, P-18. Section 11 |
| AC-18-x | Pass | 24 of 24, job `spec` |
| AC-18-y | Pass once merged | The run on `main` and the state of the tree come after this file, and are in the answer to the owner |
| AC-18-z | Not yet | Section 10 |

73 rules were broken on purpose in copies outside the repository, and at least one test noticed each of them. Seven were not noticed at the first try, so four tests are new and three are stricter. The list is in the progress log. What is not proven: no test had a phone, and nothing here measures how long the search takes under the load of N-03 and N-05.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| C-02/AC-1, AC-2, AC-3, AC-4, AC-5, AC-7, AC-9 | Built here |
| C-02/AC-6 | No driver gets an automatic offer, and the event is told. PLAN-19 alerts the supervisor |
| C-02/AC-8 | The permission holds since PLAN-06. PLAN-31 brings the page |
| F-05/AC-1, AC-2, AC-8 | Built here |
| F-05/AC-3, AC-4 | The offers end with their message, and the trip is in `NoDriverFound`. PLAN-19 sends both notifications, PLAN-28 takes the card away |
| F-05/AC-5, AC-6, AC-7, AC-9 | Built by PLAN-16 |
| F-06/AC-1, AC-2, AC-3 | Built here |
| F-06/AC-4, AC-6 | A silent driver gets no new offer. PLAN-19 sends both notifications, and PLAN-28 opens the card |
| F-08/AC-6 | The search passes this driver by. PLAN-19 sends the notification |
| F-16/AC-7, AC-8, AC-9, AC-10 | Built on the server. PLAN-32 brings the page |

## 5. Pipeline

The request is [omardefdev/taxi#33](https://github.com/omardefdev/taxi/pull/33).

| Job of [its first run](https://github.com/omardefdev/taxi/actions/runs/52332840916), at `116b52a` | State | Time |
| --- | --- | --- |
| `server (ar-SA)`, `server (en-US)` | Passed, 1,982 tests each | 7:18, 6:41 |
| `deploy`, `apps`, `spec`, `secrets` | Passed | 3:50, 2:17, 5 s, 8 s |

No job came near 14 minutes. Commits after `116b52a` hold only the two reports. Their run and the one on `main` are in the answer to the owner. On this computer `ci.py all` passed at the fifth try: `spec` 1 s, `server` 615 s on the battery, `apps` 111 s, `deploy` 161 s. The stage `server` alone took 435 s with the cable. Its integration tests take 3:25 for one culture, and took 2:43 before the plan.

**A fault that the last runs found, and that is repaired.** When the store was away and an app sent one acceptance twice at the same moment, the winner could get 409 for the second one, although the trip was his. A driver "who holds a trip" was taken for one who holds another trip. The trip itself was right each time. It came in 3 runs of 1,000 trips with 6 requests at once, and not once in 3 such runs after the change. Two new tests keep it. The rehearsals ran before this change, which touches one method of the server and no image, no migration and no tool, so they did not run again. The stage `deploy` ran after it.

**A helper of an earlier plan changed.** The played client of the channel, `ChannelClient`, gives its sign of life every 5 seconds now, as the apps do. Before it gave one every 15, and the server closed a silent connection by chance. No expectation changed for it. Tests of earlier plans changed what they expect only where a decision of this plan changed the rule: `DriverPlacesTests` and `StoreAwayTests`, because the stored points answer now while the store is away (D-420). Lists and helpers followed the new names. The progress log names each one.

**A test that can still fail on Windows: `StopTests.On_the_signal…` of PLAN-13.** It failed in 2 of the 4 last runs of the stage `server` that came to an end. The version from before this plan has the same fault. The server closes its port 32 ms after the signal, but the library drops a connection that arrives in that moment, and it ends only when the garbage collector finds it. The test then waits longer than a stop may take. A time limit on its second client would repair it. This plan changes no rule of that test, so it stays as it is, and the owner decides. `VehiclePageTests.A_vehicle_type_is_added_changed_and_deleted` failed once in the version from before the plan: it expects a record of another test of its class.

## 6. Choices of PLAN-18 section 7

| Choice | Taken |
| --- | --- |
| 1 | D-412 the search, D-414 three migrations, D-415 what the database refuses |
| 2 | D-416 every second and by a signal, D-417 a write counts only for the version that was read, D-418 the order of the locks |
| 3 | D-419 one question for a list: 500 drivers, 100 for the route service |
| 4 | D-420 the stored points answer for a minute after the return of the store. No new index |
| 5 | D-421 no road means no candidate. A tie goes by the metres, then by the identifier |
| 6 | D-426 the three operations, D-427 the card |
| 7 | D-428 the lock: 2 seconds of patience, 10 of life. D-429 the way and the repair, D-430 the vehicle at the acceptance |
| 8 | D-431 the two events and the two messages |
| 9 | D-432 a sentence in two languages for each refusal, D-433 what the offer of staff holds |
| 10 | D-434 a column in the account of the driver, D-435 `set-vehicle <phone> <plate>` or `none` |
| 11 | D-427 more in what `FindSearchAsync` gives |
| 12 | D-440 no limit moved |
| 13 | D-437 the races run under both cultures |
| 14 | D-438 `SearchHost` |
| 15, 16 | D-436 the texts, one warning with the kind of the failure, and the next round tries again |

Beside them: D-413 which run an event means, D-422 a free slot, D-423 when the radius grows, D-424 the result of an offer, D-425 the end of a search, D-439 the test environment.

## 7. Where this plan left PLAN-18 section 3

In no rule. Three points say more than the plan did:

- **An offer that ends with the search at its deadline is `Expired`,** also when the end of the search notes it first. So the result says what happened, and not who came first.
- **Whoever won with an offer cannot reject it.** The answer is `dispatch.offer_no_longer_open`, also before the module Dispatch noted the acceptance.
- **A trip that was given back several times** before its events came gets one search, for its newest state.

## 8. The first try

Fourteen tries are in the progress log. No fact of PLAN-18 section 2 was wrong, and two were less than the whole: the store did not tell since when it is there, and a module had no way to wake a round of its own after a commit. What changed the design:

| Try | Found |
| --- | --- |
| Two searches for the same drivers | In opposite orders they blocked each other 100 times of 100, and in one order never. So the turns of the drivers come first, by their identifiers |
| A row that is due | A write that counts only for the version that was read needs no connection while the other modules are asked |
| Questions for 100 drivers, and a million stored points | 470 ms one at a time, 3 ms as a list. 4 ms with the index that is there, so no new index |
| Two modules, two transactions | When the server stops between them, the trip has its driver and no answer is kept. So the repeat asks who holds the trip |

## 9. The races

2 to 5 drivers accept one trip at the same moment, on two servers.

| Races | `en-US` | `ar-SA` | Winners |
| --- | --- | --- | --- |
| 1,000 with the fast store | 19.6 s | 19.4 s | One each time |
| 100 without it | 2.7 s | 2.5 s | One each time |
| 100 times the end of the time against an acceptance | 29 for the driver | 32 for the driver | The trip and the search agree each time |

## 10. The host of the owner

**Nothing went there before this file.** P-23 runs only when the message that starts the agent names the test environment beside this prompt, and this one did not. The first release of this version needs these commands, once and in this order, on the newest `main`:

`python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, and `state test` again.

- `setup` brings the image and the secret of the fast store when they are not there yet, and the new command. Without the image or the secret a release is refused, and nothing changes. On a host that has both, the release works without it, and only `set-vehicle` is refused.
- When `picture` shows a change of the neighbour, only its owner says whether it was his. Then `picture test --accept`.
- **The way back to a version from before PLAN-17 needs `back test --with-copy`.**
- A driver gets a vehicle there like this: staff add the vehicle in the panel, then `python tools/deploy.py server test set-vehicle <phone> "<plate>"`. Without it nobody gets an offer.
- A box proves the tools and the files of a release, and not this host. Gate G0 is open, and this plan changes nothing of it.

## 11. The ports of the tests

Windows has 16,384 ports for connections, and keeps the one of a closed connection for two minutes.

| When | Free ports after the stage `server` with its two cultures |
| --- | --- |
| Before the plan | 13,253 |
| At the end | 13,982 |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-140: does a free slot go to the next driver at once | Team, PLAN-44 |
| Q-141: does the radius grow while an offer is open | Team, PLAN-44 |
| Q-142: does the card show the destination before the acceptance | Team, PLAN-28 |
| Q-143: what does the card say without an arrival time | Team, PLAN-28 |
| Q-144: does the system set a driver offline who lets every offer end | Team, PLAN-36 |
| Q-145: may staff give a trip to a driver who rejected it | Team, PLAN-32 |
| Q-146: how long is an offer kept | Team, PLAN-40 |

This plan stands on the defaults of four open questions: **Q-27** (Company) the mode of each service type, **Q-28** (Team) how the radius grows, **Q-129** (Team) a vehicle that changes under an offer, **Q-135** (Team) the vehicle of a driver before PLAN-33.

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| The store of Docker for builds, also of other projects, and small folders of the .NET SDK for temporary files | `docker builder prune`, and "Disk Cleanup" of Windows |
| **Four copies of the repository, 950 MB:** `C:\taxi-faults-0`, `C:\taxi-faults-1`, `C:\taxi-faults-2` and `C:\taxi-rehearsal-18`. The planted faults and the rehearsals ran in them, and nothing in them is needed. A safety check of the agent's program did not let it remove them | `Remove-Item -Recurse -Force C:\taxi-faults-0, C:\taxi-faults-1, C:\taxi-faults-2, C:\taxi-rehearsal-18` |

Nothing that the plan started still runs, nothing was installed, no new package came, and no setting of Windows changed. Its boxes, its databases and its images of versions are gone. What stood there before is as it was: the stopped database of a developer, the image `taxi/box:rehearsal`, six images `taxi/server` and `taxi/proxy` with the tag `38d8c99cf5c7-changed-…`, two networks `taxi-stage-environment-1e143b_…` of an earlier plan, and the containers of the owner's other projects.

## 14. What a later plan must know

- **PLAN-19:** `dispatch.offer.sent.v1` holds the offer, the trip, the driver, `arrivalSeconds` or null, and the deadline. `dispatch.trip.assignment_needed.v1` holds the trip, once for a search. `OfferWithdrawn` is what the app of a driver hears of a lost offer, and no event tells the modules of it. The arrival time of the offer that won stands in `dispatch.trip_offers.arrival_seconds`, in the row with the result `Accepted`.
- **PLAN-20:** an acceptance comes as `trips.trip.accepted.v1`, also for an offer of staff. Nothing here makes a code.
- **PLAN-24:** a rider reads `Searching` in `GET /trips/{id}` and hears `TripStatusChanged`. The radius, the offers and their number are in no answer to him.
- **PLAN-28:** `getCurrentOffer`, `acceptOffer` with an `Idempotency-Key`, and `rejectOffer` in the client. Show the time from `secondsLeft` and not from the clock of the phone. `OfferCreated` holds the offer and its deadline, so read the card then. When the channel is away, read it with the interval of the polling. `arrival.durationSeconds` is null while the route service is away. After an acceptance read the trip.
- **PLAN-31:** the seven settings are one group. The limits are in `06-settings.md`, and the time of an offer is never above the one of a search. The page only has to show them.
- **PLAN-32:** `IStaffDispatch.OfferAsync` makes the offer, and `AppException.Reason` has the sentence for the person. The rows of `dispatch.trip_offers` tell the offers of a trip, with `rank`, `ordering` and `staff_id`. `CandidateOrder` orders the drivers for the list. The module Dispatch needs one more question that reads them for a page.
- **PLAN-33:** `IDriverVehicles` reads and sets the vehicle, with `perm.identity.driver.manage`. Its page replaces `set-vehicle`. Nothing checks yet whether two drivers have one vehicle, or whether the permit and the documents are right.
- **PLAN-36, PLAN-42:** the results in `dispatch.trip_offers` say how many offers were accepted, rejected or ran out, and `started_at` and `ended_at` in `dispatch.searches` how long a search took.
- **PLAN-43:** a round asks each module once for a list, then the route service once, and writes in one short transaction. The first offer starts with a signal and waits for no second. For N-03 take `started_at` of a search and `sent_at` of its first offer, and add the way to the phone. N-05 is the choosing and the ordering in `Candidates` and `CandidateOrder`, without the questions to the database and to the route service.

## 15. Readiness

**PLAN-19 can start:** Q-20 comes before it. PLAN-20: Q-08, Q-32. PLAN-21: Q-42. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-27: Q-87, Q-88, Q-134. PLAN-28: Q-142, Q-143. PLAN-29: Q-64, Q-92, Q-128. PLAN-31: Q-76. PLAN-32: Q-145. PLAN-33: Q-62, Q-108, Q-111. PLAN-36: Q-132, Q-138, Q-144. PLAN-44 has the measuring of Q-140 and Q-141 in the field trial.

## 16. Timing

Start 2026-12-28 16:07 Damascus time. This file: 23:00. The lid of the computer was closed for 2:53 of it. No time was spent waiting for an answer of the owner. The run above used 24 minutes of the pipeline, each job rounded up. The whole number is in the answer to the owner.
