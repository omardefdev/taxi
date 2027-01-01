# Trip lifecycle

One function performs every transition. It checks the current state and the actor, updates the trip conditionally on its state and row version, writes a `TripEvent`, and writes the outgoing event to the Outbox, all in one transaction.

## 1. States

| Identifier | Arabic | Meaning | End state | Release |
| --- | --- | --- | --- | --- |
| `Requested` | طُلبت | The rider confirmed the request and the estimated fare. The state is brief: T-01 follows in the same request | No | 1 |
| `Searching` | البحث عن سائق | Offers go to drivers, or the trip waits for a manual assignment | No | 1 |
| `Accepted` | قبِل السائق | The driver is on the way to the rider | No | 1 |
| `Arrived` | وصل السائق | The driver waits at the pickup point | No | 1 |
| `InProgress` | الرحلة جارية | The rider is in the vehicle | No | 1 |
| `AwaitingPayment` | بانتظار الدفع | The final fare is due | No | 1 |
| `Completed` | اكتملت | Paid, with an invoice | Yes | 1 |
| `Scheduled` | محجوزة مسبقاً | A booking that waits for its time | No | 3 |
| `Cancelled` | أُلغيت | Stopped before the start | Yes | 1 |
| `NoDriverFound` | لا يوجد سائق | No acceptance in the total search time | Yes | 1 |

A rating is a property of a completed trip and not a state.

## 2. Transitions

### T-01 — The search starts

| Field | Value |
| --- | --- |
| From, to | `Requested` (طُلبت) to `Searching` (البحث عن سائق) |
| Trigger | The rider confirms the request |
| Actor | Rider |
| Guard | The estimate is still valid (`cfg.fare.estimate_ttl_min`), the pickup point is served, and the rider has fewer than `cfg.trip.max_active_per_rider` open trips. Open means from `Requested` to `AwaitingPayment`. A trip that comes from T-02 is exempt from this limit (F-25) |
| Effects | The estimated fare and the fare rule version are fixed on the trip. Dispatch starts in the mode of the service type |
| Event | `trips.trip.search_started.v1` |

### T-02 — A booking becomes a request (release 3)

| Field | Value |
| --- | --- |
| From, to | `Scheduled` (محجوزة مسبقاً) to `Requested` (طُلبت) |
| Trigger | A scheduled job, `cfg.booking.activation_lead_min` before the booked time |
| Actor | System |
| Guard | The booking is still open and the rider is not blocked |
| Effects | The trip enters the normal path, and T-01 follows at once |
| Event | `trips.trip.booking_activated.v1` |

### T-03 — A driver accepts

| Field | Value |
| --- | --- |
| From, to | `Searching` (البحث عن سائق) to `Accepted` (قبِل السائق) |
| Trigger | A driver accepts an open offer |
| Actor | Driver |
| Guard | The offer is open, in time and belongs to this driver, his vehicle still fits, and he holds no other trip |
| Effects | The trip is locked to one driver and vehicle. All other offers of the trip are withdrawn. The trip code is created and sent to the rider |
| Event | `trips.trip.accepted.v1` |

### T-04 — No driver

| Field | Value |
| --- | --- |
| From, to | `Searching` (البحث عن سائق) to `NoDriverFound` (لا يوجد سائق) |
| Trigger | The total search time ends |
| Actor | System |
| Guard | No offer was accepted within `cfg.dispatch.search_timeout_s`, or `cfg.dispatch.manual_search_timeout_s` in the mode `Manual` |
| Effects | Open offers are withdrawn. The rider is notified with `ntf.trip_no_driver_rider` |
| Event | `trips.trip.no_driver_found.v1` |

### T-05 — The driver arrives

| Field | Value |
| --- | --- |
| From, to | `Accepted` (قبِل السائق) to `Arrived` (وصل السائق) |
| Trigger | The driver presses «وصلت» near the pickup point |
| Actor | Driver |
| Guard | The driver's last location is within `cfg.trip.arrival_radius_m` of the pickup point |
| Effects | The rider is notified with `ntf.driver_arrived_rider`. The no-show time starts |
| Event | `trips.trip.driver_arrived.v1` |

### T-06 — The trip starts

| Field | Value |
| --- | --- |
| From, to | `Arrived` (وصل السائق) to `InProgress` (الرحلة جارية) |
| Trigger | The driver confirms the trip code |
| Actor | Driver |
| Guard | The code equals the code of this trip |
| Effects | Measuring of distance and time starts. The code can no longer be used |
| Event | `trips.trip.started.v1` |

### T-07 — The trip ends

| Field | Value |
| --- | --- |
| From, to | `InProgress` (الرحلة جارية) to `AwaitingPayment` (بانتظار الدفع) |
| Trigger | The driver ends the trip |
| Actor | Driver |
| Guard | The driver confirms the question "End the trip?" |
| Effects | Measuring stops with the press of the driver, also when it arrives later. The final fare is calculated from the actual distance and time. Staff hear of a large difference to the estimate, and of a ride without a usable location point |
| Event | `trips.trip.ended.v1` |

### T-08 — The payment is confirmed

| Field | Value |
| --- | --- |
| From, to | `AwaitingPayment` (بانتظار الدفع) to `Completed` (اكتملت) |
| Trigger | The driver confirms the collected cash, or, from release 2, the electronic payment succeeds |
| Actor | Driver for cash, System for an electronic payment |
| Guard | A final fare exists and the trip has no confirmed payment yet |
| Effects | The payment is recorded and the invoice is issued. The rider is asked for a rating. The driver is available again |
| Event | `trips.trip.completed.v1` |

### T-09 — Cancellation

| Field | Value |
| --- | --- |
| From, to | As BUILD-PLAN writes it: from «البحث، أو قبِل السائق، أو وصل السائق» to «أُلغيت». These are `Searching`, `Accepted` or `Arrived` to `Cancelled` (أُلغيت). A cancellation by the driver sends the trip back to `Searching` instead |
| Trigger | A cancellation with a reason |
| Actor | Rider, Driver or the administration, by the table in section 3 |
| Guard | The actor may cancel in the current state |
| Effects | The reason is recorded and the trip code becomes invalid. The other party is notified. After a cancellation by the driver, dispatch starts again without this driver, and the total search time starts from zero |
| Event | `trips.trip.cancelled.v1`, or `trips.trip.returned_to_search.v1` after a cancellation by the driver |

Any other change of state is refused with `trips.invalid_transition`.

## 3. Cancellation rules

BUILD-PLAN names the states and the actors. The rest is `[proposed]`: see `Q-02`, `Q-03` and `Q-04`.

| State | Rider | Driver | Administration |
| --- | --- | --- | --- |
| `Requested` | No, T-01 follows at once | No | No |
| `Searching` | Yes | No. The driver rejects the offer instead | Yes |
| `Accepted` | Yes | Yes, and the search starts again | Yes |
| `Arrived` | Yes | Yes, and the search starts again | Yes |
| `InProgress` | No. The driver ends the trip | No. The driver ends the trip | No |
| `AwaitingPayment` | No | No | No |
| `Scheduled` | Yes, release 3 | Not applicable | Yes, release 3 |

**Reasons.** The actor chooses one reason. "Other" needs a short text.

| Actor | Code | Arabic | English |
| --- | --- | --- | --- |
| Rider | `rider_changed_mind` | غيّرت رأيي | I changed my mind |
| Rider | `rider_driver_late` | تأخر السائق | The driver is late |
| Rider | `rider_wrong_address` | العنوان غير صحيح | The address is wrong |
| Rider | `rider_driver_asked` | طلب السائق الإلغاء | The driver asked me to cancel |
| Rider | `rider_other` | سبب آخر | Another reason |
| Driver | `driver_vehicle_problem` | عطل في المركبة | Vehicle problem |
| Driver | `driver_cannot_reach` | تعذّر الوصول إلى نقطة الانطلاق | Cannot reach the pickup point |
| Driver | `driver_emergency` | ظرف طارئ | Emergency |
| Driver | `driver_other` | سبب آخر | Another reason |
| Administration | `admin_rider_no_show` | الزبون لم يحضر | The rider did not show up |
| Administration | `admin_rider_request` | بطلب من الزبون | At the rider's request |
| Administration | `admin_safety` | سبب يتعلق بالسلامة | Safety |
| Administration | `admin_duplicate` | طلب مكرر | Duplicate request |
| Administration | `admin_other` | سبب آخر | Another reason |

`[proposed]` **What the rider app offers.** In `Searching`, also after a driver gave the trip back, it leaves out `rider_driver_late` and `rider_driver_asked`, because there is no driver who could be late or ask. In `Accepted` and `Arrived` it offers all five, in the order of this table, and none is chosen at the beginning. The server takes each of them in each of these states (`Q-194`).

**Fee.** `[proposed]` No cancellation costs the rider anything. `cfg.trip.cancel_fee` is 0, and the matrix lists no such fee.

**No-show.** `[proposed]` BUILD-PLAN sends a trip back to the search when the driver cancels. For a rider who did not come, that would send a second driver to the same empty place. Therefore the driver does not cancel in this case:

1. After `cfg.trip.no_show_wait_min` in `Arrived`, the driver app offers the button "The rider did not come".
2. The button alerts the operations staff with `ntf.trip_needs_attention_staff`. The state does not change.
3. A staff member calls the rider, then cancels for the administration with the reason `admin_rider_no_show` (T-09).

## 4. Help from staff

`[proposed]` T-07 and T-08 have the driver as their actor. If the driver's phone is lost or broken, the trip would stay open for ever. A staff member with `perm.trips.trip.assist` may perform T-07 or T-08 on behalf of the assigned driver, with a reason, after speaking to the driver. The `TripEvent` names both. See `Q-33`.

## 5. Timeouts

| What | Setting | Result |
| --- | --- | --- |
| One offer | `cfg.dispatch.offer_timeout_s`, and never longer than the search | The offer ends and the next driver gets it at once |
| Total search, from the moment at which the trip enters `Searching` | `cfg.dispatch.search_timeout_s` | T-04 |
| Total wait for a manual assignment | `cfg.dispatch.manual_search_timeout_s` | T-04 |
| Rider absent after arrival | `cfg.trip.no_show_wait_min` | The driver can report a no-show |
| No location from the driver during a trip | `cfg.trip.attention_no_signal_min` | Staff are alerted. The state does not change |
| Payment not confirmed | `cfg.trip.attention_payment_min` | Staff are alerted. The state does not change |

`[proposed]` Timers are kept in the database, so a restart of the server loses none of them. A search keeps the values of its settings from its start on. A round looks every second for the searches that are due, and at once when one begins or an offer ends early.

## 6. Additions of release 3

- `Scheduled` and T-02 enter with the scheduled booking (F-25).
- `[proposed]` A booking can be cancelled before its activation, by the rider or the administration, under the rules of T-09. BUILD-PLAN lists no transition out of `Scheduled` except T-02. See `Q-51`.
- Stops and paid waiting (F-26) happen inside `InProgress` and add no state.

## 7. The steps of the first release

`[proposed]` The code has one name for each way between two states, and a `TripEvent` stores it. A test reads this table and tries every state, every step and every actor. T-02 belongs to release 3 and has no step yet.

| Step | Transition | From | To | Who acts |
| --- | --- | --- | --- | --- |
| `StartSearch` | T-01 | `Requested` | `Searching` | Rider |
| `Accept` | T-03 | `Searching` | `Accepted` | Driver |
| `EndSearch` | T-04 | `Searching` | `NoDriverFound` | System |
| `Arrive` | T-05 | `Accepted` | `Arrived` | Driver |
| `Start` | T-06 | `Arrived` | `InProgress` | Driver |
| `End` | T-07 | `InProgress` | `AwaitingPayment` | Driver, Staff |
| `Complete` | T-08 | `AwaitingPayment` | `Completed` | Driver, Staff |
| `Cancel` | T-09 | `Searching`, `Accepted`, `Arrived` | `Cancelled` | Rider, Staff |
| `GiveBack` | T-09 | `Accepted`, `Arrived` | `Searching` | Driver |
| `ReportNoShow` | Section 3 | `Arrived` | `Arrived` | Driver |

`ReportNoShow` is a report and changes no state. The `TripEvent` stores it beside the nine steps.

The checks of a step run in this order, and the first that fails answers:

| The caller | Answer |
| --- | --- |
| Is no party of the trip: neither its rider nor the driver who holds it, or held it when it ended | `common.not_found` |
| Is a party, and the step belongs to another kind of account | `common.permission_denied` |
| Is the right party, and the state does not allow the step | `trips.invalid_transition` |
| Is the right party in the right state, and the guard of the step fails | The code of the guard |

Two callers may take a step at the same moment. One of them wins, and the other one gets `trips.invalid_transition`.

A driver who gave a trip back is no party of it any more. A driver who held a trip at its end stays one.

## 8. What is built, and what is still to come

`[proposed]` The nine steps and the report work, each through one function in the module Trips. No other code sets the state of a trip, and a check of the code guards that.

| Step | Comes through | As it is built | Still to come |
| --- | --- | --- | --- |
| `StartSearch` | `POST /trips` | The trip is created and searches in one transaction, so nobody reads a trip in `Requested`. The dispatch begins its search from the event. The app shows the wait since PLAN-24 | Built |
| `Accept` | `ITripDispatch` | The trip gets its driver and the vehicle as it is then. A driver holds one trip at most, and never gets one that he gave back. The dispatch calls it for `POST /driver/offers/{id}/accept`, after it asked whether the offer is in time and the vehicle still fits, and withdraws the other offers. The trip keeps the first name of the driver as it is then. The code is made in the same transaction, and its SMS goes out right after it | Built |
| `EndSearch` | `ITripDispatch` | The search ends. The round of the dispatch calls it when the time is over. When an acceptance comes at the same moment, the trip decides between them | Built |
| `Arrive` | `POST /trips/{id}/arrive` | The newest location of the driver that counts decides, when it is at most 60 seconds old. A mock location counts only while `cfg.security.mock_location_block` is off. What the request says does not count | Built |
| `Start` | `POST /trips/{id}/start` | The state is checked before the code. A wrong code takes one attempt, which is stored although the request is refused. The last attempt locks the code | Built |
| `End` | `POST /trips/{id}/end`, `IStaffTrips` | The ride ends at the press of the driver when the request says how long ago that was, and otherwise with its arrival. The final fare uses the measured metres, the whole seconds since the start, and the version of the fare rule that the trip keeps. The trip stores the method: `Matched`, `CleanedPoints`, or `Planned` for a ride without a usable point. The measurement takes 3 seconds at most and never makes the end fail. The event `trips.trip.attention_needed.v1` tells `FareDifference` and `NoUsablePoints` | PLAN-29 sends the moment of the press |
| `Complete` | `POST /trips/{id}/cash-payment`, `IStaffTrips` | The trip keeps the received amount and what is uncollected. The module Payments stores the payment from the event. The trip gets the next number of an invoice in the same transaction, and the rider can rate it from then on. The rider app shows the payment and asks for the rating since PLAN-25 | Built |
| `Cancel` | `POST /trips/{id}/cancel`, `IStaffTrips` | The trip keeps who cancelled and the code of the reason. Its driver is free at once. The rider chooses the reason in the app since PLAN-25 | PLAN-32 builds the page of staff |
| `GiveBack` | `POST /trips/{id}/cancel` by the driver | The driver, the vehicle and the note of a report leave the trip. The code of the trip ends. The time of the search begins again, with a new search that never asks this driver | Built |
| `ReportNoShow` | `POST /trips/{id}/no-show` | The report is noted once, and the event `trips.trip.attention_needed.v1` goes out. PLAN-19 alerts staff with it | Built |

`[proposed]` **The two moments of a search.** The first search of a trip begins at the moment of its request, so `moments.searchingAt` equals `moments.requestedAt`. After a driver gave the trip back `moments.searchingAt` is the later moment at which the new search began. The rider app tells the two apart by nothing else, and a test of the server holds it since PLAN-24. A booking becomes a request at a later moment than the one at which it was made, so PLAN-60 gives the answer of a trip a sign of its own (`Q-192`).

PLAN-19 built the notifications that sections 2 and 3 name, from the events. No step waits for one, and a notification that lacks a value goes out without it. A payment that nobody confirms is noted once by a round that reads the database every minute, and tells the same event `trips.trip.attention_needed.v1` with the reason `PaymentNotConfirmed`.

**The lock of a code.** A code is locked when its last attempt was wrong. A trip in `Accepted` or `Arrived` whose code is not there, or that no key opens, is treated in the same way. While it is locked, `Start` is refused with `trips.code_locked`, the right code too. The first refusal tells `trips.trip.attention_needed.v1` with the reason `CodeLocked`, once for a code. The state does not change: staff issue a new code (C-05), the driver reports a no-show or gives the trip back, or somebody cancels.

**A trip that has ended never changes.** The database refuses every change of a trip in `Completed`, `Cancelled` or `NoDriverFound`, whoever asks for it. So its fare and its invoice stay as they are.

A driver who sends no location that counts for longer than `cfg.trip.attention_no_signal_min` while the trip is in `Accepted`, `Arrived` or `InProgress` is noted by another round, twice a minute, and the event has the reason `SignalLost`. The time counts from his newest such location, or from the moment at which he took the trip when that is later. One silence is told once. The note goes when a location comes again, so a second silence is told again.
