# PLAN-18 — The dispatch

| | |
| --- | --- |
| Wave | 1 (The first release). Its fifth plan |
| Depends on | PLAN-08 (the channel), PLAN-11 (the travel times), PLAN-16 (the trip with `ITripDispatch`) and PLAN-17 (the presence, the wish and the fast store). It starts from `main` at `b82ec29`, the merge after PLAN-17 |
| Unblocks | PLAN-19 (the notifications of an offer and of a missing driver), PLAN-20 (the code of an accepted trip), PLAN-24 (the rider waits for a driver), PLAN-28 (the card of an offer), PLAN-32 (the page of the manual assignment) and PLAN-43 |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and the rehearsals for the one new command of the team. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-28 |
| Execution prompt | `docs/plans/execution/PLAN-18-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-16 a trip searches for a driver, and nobody looks. With this plan the system looks. It finds the drivers who are near and available, orders them by their arrival time, sends them offers with a deadline, and gives the trip to the first one who accepts. Two drivers never win one trip.

The search follows the mode of the service type: several drivers at once, one after the other, or staff alone. It widens its radius when nobody is left, and it ends the trip as `NoDriverFound` when its time is over.

A driver reads his open offer and accepts or rejects it. A staff member can give a searching trip to a driver, through an interface. Until PLAN-33 a command of the team says with which vehicle a driver works.

No notification goes out yet, an accepted trip has no code yet, and no screen and no page shows any of this: PLAN-19, PLAN-20, PLAN-24, PLAN-28 and PLAN-32 build them.

After the merge the agent brings the test environment of the owner to this state (§3.16), so that the owner runs no command there. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «وحدات الخادم», «نموذج البيانات» with `TripOffer`, «دورة حياة الرحلة», and «الإسناد والتتبع اللحظي» with the seven steps of the dispatch |
| `docs/plans/ROADMAP.md` | The row of PLAN-18, and the rows of PLAN-19, PLAN-20, PLAN-24, PLAN-28, PLAN-32, PLAN-33 and PLAN-43 |
| `docs/spec/capabilities/C-02-dispatch-modes.md`, `docs/spec/features/F-05-trip-request.md` and `F-06-driver-availability.md` in F-06.1 | The three that name this plan: the modes, the offers of a request, and the answer of a driver |
| `docs/spec/features/F-16-admin-people-manual-assignment.md` in F-16.3, `F-08-driver-trip-control.md`, and the capabilities C-03 and C-05 | What staff will do with a searching trip, a driver who gives a trip back, the vehicle of a driver, and the code that follows an acceptance |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `05-trip-lifecycle.md`, `06-settings.md`, `07-notifications.md`, `09-non-functional.md`, `11-open-questions.md` | The words of the dispatch. Sections 1 to 5, 7, 8 and 13 of the conventions. The two permissions of the dispatch. T-03, T-04 and the timeouts. The rows `cfg.dispatch.*`. The rows of an offer. N-03, N-05 and N-07. `Q-27`, `Q-28`, `Q-129` and `Q-135` with their defaults |
| `docs/DECISIONS.md` | D-259, D-133 to D-148 (the channel), D-333 to D-368 (the trip, above all D-338, D-343, D-344, D-349 and D-350), D-369 to D-411 (PLAN-17, above all D-379, D-390, D-391, D-394 and D-397) |
| `docs/dev/README.md`, `reports/plan17-final-report.md`, `reports/plan16-final-report.md`, `reports/plan11-final-report.md` | Sections 4 to 8 and 11 of the guide. What each of these plans tells this one |
| `src/Taxi.Modules.Dispatch`, `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Tracking`, `src/Taxi.Modules.Catalog`, `src/Taxi.Modules.Identity`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The wish of a driver, the trip with its interface for the dispatch, the places, the vehicles and the travel times, the account of a driver, the events, the kept answers, the fast store, and the commands of the team |
| `deploy/host/host.py`, `tools/deploy.py` with its parts | Which commands of the team a host allows, the rehearsal, and the way of a release |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/plan13a-progress.md`, `reports/gate-g0.md` | The rules of a host with a neighbour, the runs there until now, and where the test environment stands |
| `tests/`, `tools/api.py`, `tools/client.py`, `tools/db.py`, `tools/ci.py` | The helpers of the tests with their drivers, trips and played services, the descriptions with the client, the migrations, and the pipeline |

**Facts**

- `main` equals `origin/main` at `b82ec29`. Its tree is clean. PLAN-17 is merged, and two small repairs of tests after it. Gate G0 is open.
- A trip enters `Searching` in the request of its rider, and again when its driver gives it back. Nothing looks for a driver, and nothing ends a search: a trip searches until its rider or staff cancel it.
- `ITripDispatch` of `Taxi.Shared/Trips` has three methods. `FindSearchAsync` gives the pickup point, the service type, the mode that the trip keeps, the start of the search, and the drivers who gave the trip back. `AcceptAsync` gives a trip its driver with a vehicle, and answers `Done`, `NotSearching`, `DriverHoldsAnotherTrip`, `DriverGaveItBack` or `VehicleUnknown`. `EndSearchAsync` answers `Done` or `NotSearching`. Nobody calls them outside a test.
- A trip changes its state through one function, on the condition of its state and its row version (D-336, D-338). A driver holds one trip at most, and the database refuses a second (D-343). An acceptance asks of the vehicle only that it exists (D-350).
- The trip tells `trips.trip.search_started.v1` with its mode, `trips.trip.returned_to_search.v1`, `trips.trip.accepted.v1`, `trips.trip.cancelled.v1` with the state before, and `trips.trip.no_driver_found.v1`. The events of one trip arrive in their order. A server hears an event in the moment of its commit, and a look of every second finds what was missed. A handler can be called twice and has 30 seconds.
- A trip keeps its two points, the planned metres and seconds, the estimated fare, and the names and the capacity of its service type. It keeps no name of a place.
- The module `Dispatch` has the wish of a driver with its rows, `DriverWork.IsAvailableAsync` for one driver, the turn of a driver (D-394), and a round for lost presences. It has no offer, no search and no setting. For a driver who is online the newest place has to be as new as his wish (D-397).
- `IDriverLocator.FindPresentAsync` gives the present drivers near a point, the nearest first, with their places. It answers null while the fast store is away, and its list is short in the first half minute after a start of the store. `IDriverPresence.FindAsync` answers for a list of drivers, also from the table.
- `IRoutes.FindTravelTimesAsync` gives the seconds and the metres of the way from up to 100 places to one place, in one question. It says when the route service is away, and it gives nothing for a place without a road.
- `IVehicles.FindAsync` gives one vehicle with its service type, its seats and whether it is switched on. `IOpenTrips` says of one account whether it is in a trip. Both answer for one at a time.
- The account of a driver has a phone number, a name, a language and a state. **Nothing says with which vehicle a driver works:** PLAN-33 joins them, and `Q-135` asks what holds until then.
- The team has commands of the server, such as `add-driver`. `Production` refuses those that only serve the time before the panel. A host lets pass the commands that its program lists, and that program comes with `setup`.
- Seven rows `cfg.dispatch.*` of the settings file belong to the first release and to no code yet. `cfg.dispatch.mode` is a field of the service type, built by PLAN-14. No page changes a setting yet: tests change one through the service of the settings.
- The specification names the paths `GET /driver/offers/current`, the acceptance with an idempotency key and the rejection, the events `OfferCreated` and `OfferWithdrawn` of the driver's hub, and the codes `dispatch.offer_no_longer_open` and `dispatch.driver_not_available`. No code of the server declares any of them. The conventions say of an acceptance: a lock in Redis, then the conditional update.
- A request with a key keeps its first answer in the transaction of its change, in the schema of its module. `POST /trips` is the example.
- The fast store gives an answer or none, and it may lose what it holds at any time. A module reaches it through `FastStore` in its `Infrastructure`, with keys that begin with its name.
- The permissions `perm.dispatch.trip.assign` and `perm.dispatch.parameter.manage` exist. An act of staff asks for its permission in its first line and writes an audit entry, as `IStaffTrips` does.
- N-07 belongs to this plan: no double acceptance in 1,000 races, in a test with a real database and a real store, on every merge. N-03 and N-05 are measured by PLAN-43.
- `Q-27` belongs to the company: `Broadcast` for every service type at the launch. `Q-28`, `Q-129` and `Q-135` belong to the team: a radius of 2, 4 and 8 km, a dispatch that checks the vehicle while the trip asks only whether it exists, and a vehicle that a command of the team sets until PLAN-33. All four are open.
- F-05 belongs to PLAN-16, PLAN-18, PLAN-24 and PLAN-28, F-06 to PLAN-17, PLAN-18, PLAN-27 and PLAN-28, C-02 to PLAN-18 and PLAN-32, and F-16 to PLAN-32, PLAN-33 and PLAN-34.
- No app can request a trip yet.
- By the record of the gate the test environment runs `1f0a1b1d6e50` since 2026-12-27, a version from before PLAN-16, and nothing written tells of a later release. Since PLAN-17 it needs a `setup` before its next release. The agents of earlier runs worked there through `tools/deploy.py` alone, with the SSH access of the owner as it is. The guard stops every step when something of the neighbour changed, and only the owner can say that the change was the neighbour's own (`Q-125`).
- The stage `server` runs 1,843 tests for each culture. In the request of PLAN-17 its two jobs took 10:53 and 12:46, the job of the apps 3:36, and the stage `deploy` 4:54. On the owner's computer a run of the stage `server` left 13,102 of the 16,384 ports of Windows free. The two rehearsals took 985 and 748 seconds. The pipeline stops a job `server` after 20 minutes.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The search

- A search is one run of the dispatch for a trip: from the moment at which the trip enters `Searching` to an acceptance, a cancellation or the end of its time. A trip that a driver gave back gets a new search.
- A search belongs to the module `Dispatch` and stands in the database: its trip, its mode, its start, the values of §3.14 as they were at its start, the step of its radius, the moment at which it is due next, and how it ended.
- It begins with `trips.trip.search_started.v1` and with `trips.trip.returned_to_search.v1`. An event that comes twice begins no second one, and a trip has one running search at most.
- Its start is the moment that the trip names, and its mode is the one that the trip keeps. So a mode that staff change during a search changes nothing of it.
- **A search keeps no place.** It asks the module `Trips` for the pickup point each time.
- Every wait of a search is a moment in the database. A restart of the server loses none, and a search ends at its original time (C-02/AC-9).
- A changed setting counts for the searches that begin after the change (C-02 BR-8).
- A trip that was in `Searching` before this plan has no search. It stays there until its rider or staff cancel it.

### 3.2 The round

One round advances every search that is due. It is work that runs by itself: every second `[proposed]`, and at once when a search began, an offer was rejected or a slot became free. For one search it does this, in this order:

1. An open offer whose deadline has passed becomes `Expired`.
2. It asks the module `Trips` whether the trip still searches, since the start of this search. If not, the round does nothing more: the event of the trip ends the search (§3.9).
3. When the time of the search is over, it ends as §3.9 says.
4. In the mode `Manual` nothing more happens (§3.10).
5. For each free slot (§3.5) the next candidate (§3.3) gets an offer (§3.4).
6. When no offer is open and no candidate is left, the radius grows, or the search waits (§3.6).
7. It writes the moment at which the search is due next.

- The other modules are asked before the transaction that writes. The write counts only when the search did not change in between. So two servers that advance one search at one moment make one set of offers.
- One search that fails does not stop the others. The server writes one warning without any data, and the next round tries again.
- A server of the tests does not start the round. A test runs it.

### 3.3 The candidates

A driver is a candidate for a trip when every row holds:

| Condition | Where it comes from |
| --- | --- |
| He is available: online, present with a place that is as new as his wish, and without a trip | The one place of this rule in the module `Dispatch`, for a list of drivers |
| He is within the radius of the search, as the crow flies | `IDriverLocator` |
| He has no open offer | F-06 BR-4 |
| He never rejected an offer of this trip, never let one end, and never gave this trip back | F-06 BR-2, C-02 |
| He has a vehicle, it is switched on, and it has the service type of the trip | §3.12, `Q-129`, C-02 BR-2 |

- The search takes at most 500 present drivers from the locator `[proposed]`, the nearest first, and applies the conditions. For the nearest 100 of those who are left it asks `IRoutes` for the arrival times, in one question.
- **The order is the arrival time, and not the straight line** (C-02 BR-3). Of two with the same arrival time the one with fewer metres on the roads is first, and then the one with the smaller identifier.
- A driver without a road to the pickup point is no candidate.
- While the route service is away, the order is the straight line. Each offer notes how it was ordered, `Road` or `StraightLine`, and an offer by the straight line has metres and no arrival time.
- A driver whose offer was withdrawn can be a candidate again.
- The candidates are asked for anew each time a slot is free: who is nearest now.

### 3.4 The offer

- An offer is a trip that is shown to one driver with a deadline, the `TripOffer` of the glossary. It has its trip, its search, its driver and his vehicle, the moment at which it was sent, its deadline, its rank among the candidates, the arrival time and the metres to the pickup point, how it was ordered, the radius of that moment, its result with its moment, and the staff member who sent it, when one did.
- It is `Open` first, and then it gets its result once: `Accepted`, `Rejected`, `Expired` or `Withdrawn`.
- **One thing alone changes a result: the trip.** When a driver won the trip, his last offer of that search becomes `Accepted`, also when somebody had noted its end a moment before.
- **A driver has one open offer at most**, and the database refuses a second one. An offer that finds its driver taken is left out, and the next candidate gets the slot.
- The deadline of an offer is `cfg.dispatch.offer_timeout_s` after it was sent, and never after the end of its search.
- **The server decides whether an answer is in time** (F-06 BR-1). After its deadline an offer is open for nobody, also when no round has noted the end yet.
- No offer is ever deleted, so staff can see later why a driver got a trip (C-02 BR-10). The database refuses a deletion, and every change of a result but that one.
- An offer holds no place and no name.
- With each new offer `OfferCreated` goes to its driver, and `dispatch.offer.sent.v1` to the other modules.
- When an open offer ends without an answer of its driver, by its time or by a withdrawal, `OfferWithdrawn` goes to him.

### 3.5 Broadcast and sequential

- A search has slots for open offers: one in the mode `Sequential`, and `cfg.dispatch.broadcast_size` in the mode `Broadcast` (C-02 BR-4).
- At its start the first candidates get their offers together, as many as there are slots (F-05/AC-1, C-02/AC-1).
- **A slot that became free goes to the next candidate at once** `[proposed]`: after a rejection, and after an offer that ended (C-02/AC-2).
- The first acceptance wins, and every other open offer of the trip is withdrawn.

### 3.6 The radius

- A search begins with `cfg.dispatch.initial_radius_km`.
- **The radius grows when no offer is open and no candidate is left inside it** `[proposed]`. It is multiplied by `cfg.dispatch.radius_factor`, at most `cfg.dispatch.radius_widenings` times: 2, 4 and 8 km with the defaults (`Q-28`, C-02/AC-4). The round goes on with the wider one at once.
- It never grows beyond 50 km `[proposed]`, and it never gets smaller.
- At its largest radius a search without a candidate looks again every 5 seconds `[proposed]`, until its time is over (C-02/AC-5).

### 3.7 What a driver does with an offer

| Path | What it does |
| --- | --- |
| `GET /driver/offers/current` | The open offer of the driver with its card, or the answer that he has none |
| `POST /driver/offers/{id}/accept` | The driver takes the trip. It needs the header `Idempotency-Key` |
| `POST /driver/offers/{id}/reject` | The driver says no. He gives no reason (F-06 BR-3) |

The card of an offer has what a driver needs to decide (F-05 BR-7):

| On the card | From |
| --- | --- |
| The offer, its deadline, and the seconds that are left by the clock of the server | The offer |
| The arrival time and the metres to the pickup point, and how they were found | The offer |
| The pickup point and the destination | The trip |
| The planned metres and seconds of the ride, and the estimated fare | The trip |
| The name of the service type in the language of the driver, and the way of payment | The trip |

- The card has no name and no phone number of the rider.
- When the trip behind an offer does not search any more, the answer is that the driver has none, also before the event of the trip came.
- The module `Dispatch` asks the module `Trips` for the part of the trip when the card is read, and stores none of it. **A driver sees the two points of a trip only while his offer of it is open and in time, or while he holds it.**

The checks of an answer run in this order, and the first that fails answers:

| The offer | Acceptance | Rejection |
| --- | --- | --- |
| Is unknown, or belongs to another driver | `common.not_found` (F-05/AC-8) | `common.not_found` |
| Belongs to the driver, and he won the trip with it | The answer of the first time | `dispatch.offer_no_longer_open` |
| Belongs to the driver and has ended in another way, or its deadline has passed | `dispatch.offer_no_longer_open` (F-06/AC-2) | The answer of a rejection: nothing is left to reject |
| Belongs to the driver, is open and in time | §3.8 | It becomes `Rejected`, and its slot is free |

- A driver who rejected an offer never gets this trip from a search again (F-06/AC-3).

### 3.8 The acceptance

An acceptance goes this way, in this order:

1. The checks of §3.7.
2. The vehicle: the driver still has the vehicle of the offer, it is switched on, and it still fits as it did when the offer was sent (`Q-129`).
3. The lock of the trip in the fast store.
4. `ITripDispatch.AcceptAsync`: the conditional change of the trip.
5. In the module `Dispatch`, in one transaction: the offer becomes `Accepted`, every other open offer of its search `Withdrawn`, that search ends, and the answer is kept for its key.

- **The trip decides who won, and the lock decides nothing.** The lock keeps two drivers from asking the trip in the same moment. Whoever does not have it after 2 seconds `[proposed]`, because the store is away or somebody else holds it, goes on without it.
- The answer to the winner names the trip and says nothing else of it `[proposed]`. He is a party of the trip then, and his app reads it through `GET /trips/{id}`.
- A vehicle that does not pass the second step, and every other outcome of the fourth, end the offer as `Withdrawn`, and the answer is `dispatch.offer_no_longer_open`.
- **Two drivers never win one trip** (N-07). The one who loses gets `dispatch.offer_no_longer_open` (F-05/AC-2).
- The fourth and the fifth step are two transactions of two modules. When the server stops between them, the trip has its driver, and the module `Dispatch` does the fifth step when it hears `trips.trip.accepted.v1`.
- When the trip says that it does not search and this driver holds it, he won it before. His acceptance then goes on with the fifth step, and answers as the first one would have.
- Two requests with one key make one change and get one answer (conventions section 7).
- The code of an accepted trip comes with PLAN-20.

### 3.9 How a search ends

| How | Who notes it | What the trip is then |
| --- | --- | --- |
| A driver accepted | The fifth step of §3.8, or the handler of `trips.trip.accepted.v1` | `Accepted` |
| Its time is over | The round, through `ITripDispatch.EndSearchAsync` (T-04), or the handler of `trips.trip.no_driver_found.v1` | `NoDriverFound` |
| Its rider or staff cancelled the trip | The handler of `trips.trip.cancelled.v1` | `Cancelled` |

- In each case every offer of the search that is still open becomes `Withdrawn`, and its driver hears it (F-05/AC-3).
- The time of a search is `cfg.dispatch.search_timeout_s` from its start, and `cfg.dispatch.manual_search_timeout_s` in the mode `Manual` (F-05/AC-4, F-16/AC-9).
- **A search ends by what the trip says, and by nothing else.** When the end of the time and an acceptance meet, the trip decides between them. Until its event has come, a trip that does not search any more gets no new offer.
- An event that comes late, or twice, changes nothing.

### 3.10 The mode `Manual`

- A search in the mode `Manual` sends no offer by itself (C-02/AC-6). It waits for staff until its time is over.
- At its start it tells `dispatch.trip.assignment_needed.v1`, once for a search. PLAN-19 alerts staff with it.

### 3.11 An offer from staff

- `IStaffDispatch` of `Taxi.Shared/Dispatch` gives a searching trip to a driver whom a staff member chose. It asks for `perm.dispatch.trip.assign` and writes an audit entry with the staff member, the trip and the driver (F-16 BR-11).
- It works in every mode (F-16 BR-7). The open offers of the trip are withdrawn first (F-16/AC-10). While the offer of staff is open, the search sends no other one.
- The driver has to be available, to have no open offer of another trip, and never to have given this trip back. His vehicle has to be switched on and to have at least as many seats as the service type of the trip takes passengers. It need not have that service type (F-16 BR-10).
- Otherwise the answer is `dispatch.driver_not_available`, and nothing was withdrawn.
- A driver who rejected the trip before, or let its offer end, may get it from staff.
- A trip that does not search answers `dispatch.trip_not_searching` `[proposed]`, a new code.
- The driver answers such an offer like every other one (F-16 BR-8, F-16/AC-7). When he rejects it or lets it end, the trip searches on: in the mode `Manual` it waits for staff again, and in the other modes the search goes on by itself (F-16/AC-8).
- The page, the list of the drivers by their arrival time and the list of the offers of a trip come with PLAN-32.

### 3.12 The vehicle of a driver

- The account of a driver names his vehicle, or none (`Q-135`). It belongs to the module `Identity`, where BUILD-PLAN has it.
- `IDriverVehicles` of `Taxi.Shared/Identity` tells the vehicles of a list of drivers, and sets or clears the one of a driver.
- A command of the team sets it: `set-vehicle` `[proposed]`, with the phone number of the driver and the plate of the vehicle, or with a word that clears it. `Production` refuses it, as it refuses `add-driver`.
- A host lets the command pass after its next `setup`, because the list of the commands is a part of its program. A release needs no `setup` for this plan.
- A vehicle that a driver has, or that an offer names, cannot be deleted.
- A driver without a vehicle goes online as before, and is no candidate.
- Until PLAN-33 nothing asks for a permit, and nothing keeps two drivers from one vehicle (C-03 BR-4).

### 3.13 A driver who leaves

- When a driver goes offline, his open offer becomes `Withdrawn`, and its slot is free: by his own tap, by the end of his session, or by a block of staff.
- A driver who goes offline while a round is at work gets no offer from it.
- A driver who is silent keeps his open offer until its time is over, and is no candidate for a new one (F-06/AC-6).

### 3.14 Settings, codes, events and questions between the modules

| Setting | Default | Allowed `[proposed]` |
| --- | --- | --- |
| `cfg.dispatch.initial_radius_km` | 2 | 1 to 20 |
| `cfg.dispatch.offer_timeout_s` | 15 | 5 to 60, and not above `cfg.dispatch.search_timeout_s` |
| `cfg.dispatch.broadcast_size` | 5 | 1 to 20 |
| `cfg.dispatch.search_timeout_s` | 180 | 30 to 900 |
| `cfg.dispatch.radius_widenings` | 2 | 0 to 5 |
| `cfg.dispatch.radius_factor` | 2 | 1 to 4 |
| `cfg.dispatch.manual_search_timeout_s` | 600 | 60 to 3600 |

- A search keeps all seven from its start on (C-02/AC-7). No app receives one of them.
- `dispatch.offer_no_longer_open` and `dispatch.driver_not_available` get their declaration with their texts. `dispatch.trip_not_searching` is the one new code.

| New | Where | What it holds |
| --- | --- | --- |
| `dispatch.offer.sent.v1` | An event of `Dispatch` | The offer, the trip, the driver, the arrival time in seconds or none, and the deadline |
| `dispatch.trip.assignment_needed.v1` | An event of `Dispatch` | The trip |
| `OfferCreated` | The realtime channel, to the driver | The offer and its deadline |
| `OfferWithdrawn` | The realtime channel, to the driver | The offer and how it ended |
| `IStaffDispatch` | `Taxi.Shared/Dispatch` | §3.11 |
| `IDriverVehicles` | `Taxi.Shared/Identity` | §3.12 |
| What a card shows of a trip, and which drivers of a list hold a trip, each with his trip | `Taxi.Shared/Trips` | §3.7, §3.3, §3.8 |
| Many vehicles in one question | `Taxi.Shared/Catalog` | §3.3 |
| The present drivers near a point, also without the store | `Taxi.Shared/Tracking` | §3.15 |

- **No event, no message and no row of the module `Dispatch` holds a place.** An app reads the card through REST when it hears `OfferCreated`.
- The steps of a trip do not change: the module `Dispatch` changes a trip through `ITripDispatch` alone.

### 3.15 Without the fast store, and after a restart

| What | What happens |
| --- | --- |
| The candidates, while the store is away | `IDriverLocator.FindPresentAsync` answers from the stored points, by the same rules |
| The candidates, after the store came back or the server started | For the time of a presence the stored points answer `[proposed]`, because the store may not know every present driver yet |
| The lock of an acceptance | It is left out, and the trip decides |
| The messages to the drivers | The channel closes, as PLAN-17 built it, and an app reads `GET /driver/offers/current` |
| A restart of the server | Every search goes on from the database. An offer whose deadline passed in between becomes `Expired` in the first round |
| The route service is away | The order is the straight line (§3.3) |

- **No search ends because the fast store is away**, and no driver gets an error for it.
- So `FindPresentAsync` never answers that it cannot know, which changes D-391 for this one question.

### 3.16 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host with its secrets and the images of others, our images, and the release with its copy of the database, its migrations and its checks |
| `state`, `log`, and the command of §3.12 | That the merge runs, that everything of ours is healthy, and that the new command answers |

- When nobody released PLAN-16 or PLAN-17 there before, this release brings them too, with the container of the fast store.
- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own.** It is one when all of this holds: at least as many of its containers run as before, every new one runs and is not unhealthy, each one that stayed has the state that it had, no network, no volume and no port is gone, and nothing of ours was at work there since the last picture.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- No driver gets a vehicle there, because no app can request a trip before PLAN-24.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.17 Checks

| Check | What it guards |
| --- | --- |
| Tests of the order of the candidates and of the radius, without a server | §3.3 and §3.6, with every limit at its edge |
| Tests of a search with a database, a played route service and a clock that the test moves, under two cultures | §3.1 to §3.6, §3.9 and §3.10 |
| Tests of the three paths and of the card | §3.7 |
| Tests of the acceptance, with a server that stops between the two modules | §3.8 |
| 1,000 races for one trip with the store, and 100 without it | N-07: nobody wins twice |
| Tests of the offer of staff, for each of the five roles | §3.11 |
| Tests of the vehicle of a driver, and of the command | §3.12 |
| Tests with a fast store that stops and starts, and with two servers | §3.15, and the turn of a search |
| A test that reads the log, the events, the messages, the audit entries and the rows of the offers | No place and no name outside the card |
| The tests of the tools, and both rehearsals | The new command on a host |
| The descriptions and the client | Three new operations and two new events of the channel |
| The ports of the tests | A run of the stage `server` leaves enough of them free |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.18 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Search | البحث | One run of the dispatch for a trip, from its start to an acceptance, a cancellation or the end of its time |
| Trip offer | عرض الرحلة | A trip shown to a driver with a deadline to answer. The glossary has the word |
| Candidate | المرشح | A driver who may get the offer. The glossary has the word |
| Slot of a search | خانة العرض | Room for one open offer of a search: one in the mode `Sequential`, several in the mode `Broadcast` |
| Arrival time | زمن الوصول | The driving time from the driver to the pickup point. The glossary has the word |
| Offer deadline | مهلة العرض | The time that a driver has to answer an offer. The glossary has the word |
| Withdrawn | مسحوب | An open offer that the system ended before its driver answered |

These names are fixed: `Open` and the four results of an offer, the two values `Road` and `StraightLine`, `OfferCreated` and `OfferWithdrawn`, the two events and the three codes of §3.14, `IStaffDispatch` and `IDriverVehicles`, the three paths of §3.7, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Dispatch` | The search and the offer with their tables, the round, the candidates, the three paths, the acceptance, the handlers of the five events of a trip, the offer of staff, the settings and the codes, with its migrations |
| `src/Taxi.Modules.Trips` | What a card shows of a trip, and which drivers of a list hold a trip. No step and no table changes |
| `src/Taxi.Modules.Tracking` | The way of the locator through the stored points, with its migration when it needs an index |
| `src/Taxi.Modules.Catalog` | Many vehicles in one question |
| `src/Taxi.Modules.Identity` | The vehicle of a driver, with its migration |
| `src/Taxi.Shared` | The questions, the events and the messages of §3.14 |
| `src/Taxi.Host`, `deploy/host/host.py`, `tools/deploy.py` with its parts and their tests | The command of the team, on a computer and on a host |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | Three new operations, two new events, and the client that is written from them |
| `tests/` | The tests of §3.17 |
| `docs/dev/README.md` | Sections 2, 3, 7 and 11: a search and its round, an offer, the candidates, an acceptance across two modules, the vehicle of a driver, and the new command |
| `docs/spec/`, `docs/DECISIONS.md` | The conventions, the settings, the glossary, the lifecycle, C-02, F-05, F-06, F-08 and F-16 as they are built, the decisions of this plan, and the new questions |
| `reports/` | `plan18-progress.md` and `plan18-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-18-a | Before any change `main` equals `origin/main`, `b82ec29` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-18-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-18-c | The seven settings of §3.14 are declared with their limits and their order, and a search keeps them: a change counts for the next search alone (C-02/AC-7) | Tests |
| AC-18-d | A search begins with each of the two events and only once, a trip has one running search at most, its start and its mode are those of the trip, and it keeps no place (§3.1) | Tests |
| AC-18-e | The round does the seven steps of §3.2 in their order. A search goes on after a restart and ends at its original time (C-02/AC-9), two servers make one set of offers, and a server that runs the round by itself sends the first offer when the search begins, without waiting for its next look | Tests, with a moved clock and with two servers |
| AC-18-f | Each condition of §3.3 leaves a driver out, alone and at its edge, and a driver whose offer was withdrawn is a candidate again (F-06/AC-3, F-08/AC-6 at the search) | Tests |
| AC-18-g | The order is the arrival time (C-02/AC-3), with its two rules for a tie. A driver without a road is left out, and without the route service the order is the straight line and each offer says so | Tests with a played route service |
| AC-18-h | An offer is what §3.4 says: one open offer for a driver, a deadline that is never after the end of its search, an answer that the server judges by its own clock (F-06/AC-1, F-06/AC-2), and a row that the database keeps from a deletion and from every change of a result but the one of §3.4 | Tests, also at the database itself |
| AC-18-i | §3.5 holds: of 7 drivers the 5 with the shortest arrival times get the offer (F-05/AC-1), in the mode `Sequential` one driver alone (C-02/AC-1), a free slot goes to the next one at once (C-02/AC-2), and a search never has more open offers than slots | Tests |
| AC-18-j | §3.6 holds: a driver at 3.5 km gets his offer after the first widening (C-02/AC-4), the radius grows only when no offer is open and nobody is left, never beyond its bound, and a search without a driver ends in `NoDriverFound` at its time (C-02/AC-5, F-05/AC-4 at the state) | Tests, with a moved clock |
| AC-18-k | The three paths of §3.7 work for a driver and for nobody else. The card has its five rows in both languages and nothing of the rider, the checks answer in the order of their table (F-05/AC-8), and a driver without an open offer gets no point of a trip | Tests |
| AC-18-l | An acceptance goes the way of §3.8: a vehicle that changed ends the offer, every answer of the trip has its answer here, and one key makes one change. After a stop of the server between the two modules the event leaves an offer that is `Accepted`, and so does the trip for an offer whose end was noted in that moment | Tests |
| AC-18-m | In 1,000 races for one trip with the store, and in 100 without it, exactly one driver wins each time, every other one gets `dispatch.offer_no_longer_open`, and the rows are those of one winner (N-07, F-05/AC-2) | A test, with its numbers and its time in the progress log |
| AC-18-n | A search ends in each of the three ways of §3.9, every open offer is withdrawn with its message (F-05/AC-3 at the message), the end of the time and an acceptance at one moment leave what the trip says, a round that comes before the event sends nothing, and a late or a second event changes nothing | Tests |
| AC-18-o | In the mode `Manual` no offer goes out by itself, the event of §3.10 is told once for a search, and the search ends after its own time (C-02/AC-6 at the event, F-16/AC-9) | Tests, with a moved clock |
| AC-18-p | The offer of staff follows §3.11 for each of the five roles: the audit entry, the withdrawal first (F-16/AC-10), an acceptance (F-16/AC-7), a rejection after which the trip searches on (F-16/AC-8), and each of its refusals, after which nothing was withdrawn | Tests |
| AC-18-q | The vehicle of a driver follows §3.12: the interface, the command with each of its answers, a vehicle that cannot be deleted, and a driver without a vehicle who is online and gets no offer | Tests, and the tests of the tools |
| AC-18-r | A driver who goes offline in each of the three ways loses his open offer, and its slot goes to the next candidate. A silent driver keeps his offer until its end and gets no new one (F-06/AC-6 at the search) | Tests |
| AC-18-s | Every row of §3.15 holds with a store that stops and starts in the middle of a search: the same candidates in the same order, an acceptance without the lock, and no search that ends for it | Tests |
| AC-18-t | The two events and the two messages hold exactly what §3.14 says and reach whom it names. No place, no coordinate and no name of a rider stands in the log, in an event, in a message, in an audit entry or in a row of the module `Dispatch` | Tests that read them |
| AC-18-u | The descriptions have three new operations and two new events of the channel, and no other change, and the client has them | The differences, and the stage `apps` |
| AC-18-v | The command of the team works on a computer and passes on a host after its `setup`: the tests of the tools pass, both rehearsals pass from nothing, and nothing else under `deploy/` changed | The stage `deploy`, and the two rehearsals with their times |
| AC-18-w | No page and no screen changed, no permission and no role, and no step of a trip. The new migrations add. After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, and the count in the progress log |
| AC-18-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-18-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-18-z | The test environment runs the merge of this plan, as §3.16 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the new command answers there. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.16 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The notifications of an offer, of an acceptance, of a missing driver and of a trip that waits for staff | PLAN-19, from the events |
| The code of an accepted trip, and its SMS | PLAN-20 |
| The screens of the rider who waits, and the card of an offer with its sound | PLAN-24 and PLAN-28 |
| The page of the manual assignment, the list of the drivers by their arrival time for staff, and the offers of a trip on its page | PLAN-32, on §3.11 |
| The file of a driver with his vehicle, his permit, his suspension and his activity, and one driver for a vehicle | PLAN-33 |
| The page of the settings, with the values of the dispatch and their permission (C-02/AC-8) | PLAN-31 |
| A warning for staff while the route service is away | PLAN-32, from how each offer was ordered |
| The reports of the offers, and the share of accepted ones as a metric | PLAN-36 and PLAN-42 |
| The time from a request to an offer under load, and the time of the matching | PLAN-43 |
| The distance filter of a driver, the favourite driver, bookings for later, and the matching of many trips together | Releases 2 and 3 |
| Vehicles and drivers for a trial of the dispatch in the test environment | PLAN-28, with the first app that can take a trip |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-18)`.

1. The tables of the search and of the offer, their indexes, what the database refuses, and how many migrations there are.
2. The round: its pause, its signal, how it takes the turn of a search, and what keeps two servers from one offer twice.
3. The shape of the new questions between the modules: which drivers hold a trip, many vehicles, the vehicles of drivers, and how many drivers each takes.
4. The way of the locator through the stored points: its query, its index, and how long it answers after the store came back.
5. What counts as no road, and how the order is kept when two drivers have the same arrival time.
6. The names of the three operations, the fields of the card, and the answers of an acceptance and of a rejection.
7. How an acceptance crosses the two modules: the lock with its name and its time, where the answer is kept, and the repair from the event.
8. The fields of the two events and of the two messages, and how `OfferWithdrawn` says how an offer ended.
9. The shape of `IStaffDispatch`, how its refusal says which condition failed, and the audit entry.
10. Where the account of a driver keeps its vehicle, the shape of `IDriverVehicles`, and the words of the command.
11. What the card and the offer of staff need of a trip: one more method of `ITripDispatch`, or more in what `FindSearchAsync` gives.
12. A limit that is marked `[proposed]` in §3 may move when P-2 shows that it is wrong. The decision gives the reason.
13. How the 1,000 races run so that the pipeline bears them, also whether they run under one culture alone.
14. How a test makes drivers who are online and near with a vehicle, and a route service that answers with chosen times.
15. The texts of the three codes in both languages, and what a round writes into the log.
16. What a search does when the module `Trips` or the database does not answer in a round.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| Two drivers win one trip | The trip decides by its conditional change, the database lets a driver hold one trip, and AC-18-m runs 1,000 races with the store and 100 without it |
| The server stops between the trip and the offer, or a round ends the offer in that moment | The event of the acceptance repairs the module `Dispatch`, the trip may correct a result, and AC-18-l tries both |
| A search hangs and a rider waits without an end | Every wait is a moment in the database, and the round ends the trip at the time of its search |
| The fast store is away, or new | The stored points answer the same question (§3.15), and AC-18-s stops the store in the middle of a search |
| The route service is away | The straight line orders the candidates, and each offer says so |
| A driver sees where a rider goes and never gets the trip | The card shows the two points only while the offer is open, as F-05 BR-7 asks. A question asks the team before PLAN-28 |
| A far driver gets a trip while a near one still thinks | The radius grows only when no offer is open. A question asks the team before the field trial |
| A driver has no vehicle, or two have one | The command of the team sets it until PLAN-33, a driver without one is no candidate, and the report says what nothing checks yet |
| The round and the many races make the pipeline long | A server of the tests starts no round, the races share their servers, and the progress log has the time |
| A host that stands does not know the new command | Only `setup` brings it, §3.16 runs it before the release, and a release works without it |
| The release meets a change of the neighbour, or fails | §3.16 says which change is accepted with the word of the owner, a release that fails goes back by itself, and everything else waits for him |
