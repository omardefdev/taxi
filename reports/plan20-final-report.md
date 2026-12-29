# PLAN-20 — Final report

## 1. Summary

1. Every acceptance makes a code of 4 digits. The rider reads it in the trip and gets it in one SMS, and the ride starts only when the driver types it. After 5 wrong attempts it is locked, staff hear of it at once, and they read it or issue a new one.
2. Each party of a trip sees the first name of the other one, and never a whole name or a phone number.
3. A completed trip has an invoice with a number that has no gap. Both parties have a history of their trips, and the rider rates the driver once within 72 hours. The next rider sees the average from the fifth rating on.
4. The database itself refuses to change a trip that has ended, so a final fare and an invoice stay as they are.
5. **What does not work yet outside a test: no SMS reached a phone,** because no provider exists before PLAN-37. No app shows any of this before PLAN-25, PLAN-26, PLAN-29 and PLAN-30, no page for staff exists before PLAN-32, and the fare uses the planned distance until PLAN-21.

## 2. What exists

| What | Content |
| --- | --- |
| The code | `trips.trip_codes`: one row for each code, encrypted with the keys of the panel. It differs from the code of every other open trip and from every earlier one of its trip. The digits are gone when the trip has ended |
| The attempts and the lock | A wrong code costs one attempt, also when the request is refused. Requests of one moment are compared one after the other. `trips.code_locked`, and `CodeLocked` for staff, once for a code |
| The SMS | Right after the transaction, noted before it goes out, never twice, ten side by side, 10 seconds for each. Its state stands beside the code |
| The two acts of staff | Read a code and issue a new one, in `IStaffTrips`, with `perm.trips.trip_code.view` and an audit entry without the code |
| The first names | One rule in the module Identity, and `IFirstNames` for the other modules |
| The answer of a trip | `code`, `codeEntry`, `driver`, `rider`, `invoiceNumber`, `rating` and `ratingOpenUntil`. One place, `TripSight`, says who sees what in which state |
| The invoice | `GET /trips/{id}/invoice`, a view of the trip. A trigger of the database gives the number |
| The history | `GET /trips` with a cursor. For a driver also the trips that he gave back, without their places |
| The rating | `POST /trips/{id}/rating` with stars, four criteria and a comment. The average is calculated at each reading |
| The guards | An ended trip never changes, one number for one invoice, one code that counts, one rating of a party, 1 to 5 stars |
| The trial | `python tools/live_trial.py trip`, and the command `trial-catalog` of the server, which `Production` refuses |
| The tests | 192 new cases under each of two cultures, 2,488 in all: codes, attempts, SMS, acts of staff, first names, answers in each state, invoices, history, ratings, forbidden SQL, 100 races of each pair, and one that reads the log, the events, the messages, the kept answers and the audit entries |

## 3. Acceptance criteria of PLAN-20

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-20-a | Pass | `204357b`. `ci.py all` passed at the second try. The first one was disturbed by a scratch database of this plan |
| AC-20-b | Pass | Progress log, P-2 |
| AC-20-c | Pass | `SettingDeclarationTests`, `TripRequestTests` |
| AC-20-d | Pass | `TripCodeTests`. The median: section 9 |
| AC-20-e, AC-20-f | Pass | `CodeEntryTests` |
| AC-20-g, AC-20-h | Pass | `StaffCodeTests`, `TripCodeTests`, `CodeEntryTests`, `CodeRaceTests`, `CodeReturnRaceTests` |
| AC-20-i, AC-20-j | Pass | `CodeMessageTests`, `NotificationTextTests` |
| AC-20-k, AC-20-l | Pass | `FirstNameTests`, `TripReadingTests`, `TripLeakTests` |
| AC-20-m, AC-20-n | Pass | `InvoiceTests`, `InvoiceNumberTests`, `CompletionRaceTests` |
| AC-20-o, AC-20-p | Pass | `TripHistoryTests`, and P-2 for the times |
| AC-20-q | Pass | `TripRatingTests`, `RatingTests`, `CompletionRaceTests` |
| AC-20-r | Pass | `TripRatingTests`, `TripReadingTests` |
| AC-20-s | Pass | `TripTableTests`, and P-2 try 15 |
| AC-20-t | Pass | Progress log, P-15. `TrialCatalogTests` |
| AC-20-u | Pass | `TripLeakTests` |
| AC-20-v | Pass | `DescriptionTests`, `RealtimeDescriptionTests`, `taxi_client_test.dart`, the stage `apps` |
| AC-20-w | Pass | Progress log, P-16 and P-19. Section 11 |
| AC-20-x | Pass | 24 of 24, job `spec` |
| AC-20-y | Pass once merged | The run on `main` and the state of the tree come after this file, and are in the answer to the owner |
| AC-20-z | Not yet | Section 10 |

66 rules were broken on purpose in copies outside the repository: 62 in the server, and four in the tools and on the host. The tests noticed 61 at once. Three times they did not look at the right moment, and two tests waited for ever in place of failing. All five are repaired.

**Not proven:** a real provider of SMS, a phone, a road with a real driver, and more than one server under the load of a city.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| C-05/AC-1 to AC-6, AC-8 | Built here at the server. PLAN-25 and PLAN-29 bring the screens, PLAN-37 a real SMS |
| C-05/AC-7, AC-9 | Built here at the server. PLAN-32 brings the page |
| F-10/AC-1, AC-2, AC-3, AC-6 | Built here at the server. PLAN-26 and PLAN-30 bring the screens |
| F-10/AC-5, AC-7 | Built here at the server. PLAN-26 shows the invoice |
| F-10/AC-4, AC-8 | PLAN-26 and PLAN-30: the time and the words belong to the apps |
| F-11/AC-1 to AC-6 | Built here at the server. PLAN-25 brings the screen, and with it AC-7 |
| F-05, F-08 | The code of step 6, and the start with it, are built here. PLAN-24, PLAN-25 and PLAN-29 bring the screens |
| F-09/BR-5 | The invoice has the received amount. PLAN-25 and PLAN-26 show it |
| F-12/AC-5 | Built here at the server: one SMS from the request to the invoice |
| F-16 | What the pages show of a trip and of a driver is built here. PLAN-32 and PLAN-33 bring the pages |
| C-10/AC-6 | The first name, the plate, the code and the comment are in no log. The rest: PLAN-40 |
| C-14/AC-5 | The entries of both acts have no code. The page of the log: PLAN-34 |
| C-15/AC-7 | Built here for every trip that has ended, also for the owner of the table |
| C-16/AC-7 | Built here for the trip code, through the test provider. The rest of C-16: PLAN-37 |

## 5. Pipeline

The request is [omardefdev/taxi#36](https://github.com/omardefdev/taxi/pull/36).

| Job of [its first run](https://github.com/omardefdev/taxi/actions/runs/52589182478), at `55b2026` | State | Time |
| --- | --- | --- |
| `server (ar-SA)`, `server (en-US)` | Passed, 2,488 tests each | 11:59, 14:13 |
| `deploy`, `apps`, `spec`, `secrets` | Passed | 4:06, 2:40, 6 s, 6 s |

**One job took more than 14 minutes,** `server (en-US)`. The same two jobs took 12:34 and 7:34 on `main` before the plan, so they differ much from run to run. This plan added 192 tests to each of them, 110 of them at a running server. No job took more than 17.

**[The second run](https://github.com/omardefdev/taxi/actions/runs/52596107724), at `52f0b8f`, failed** in `server (ar-SA)` with 2,487 of 2,488. `StaffAlertTests`, a test of PLAN-19, moves its clock by 32 minutes, and after 30 the server closes the idle connections of staff, as it should. On a slow computer that came before the last alert, and the fifth reason of this plan gave it more time. The sessions of the test last longer now, and it looks that every connection is open. **[The third run](https://github.com/omardefdev/taxi/actions/runs/52599444084), at `c28b429`, failed** in `deploy`, and both server jobs passed in 12:48 and 11:12. A test of PLAN-19 starts the server anew and waited for a push alone, while the proxy sends requests to a new server only after its next look, up to two seconds later. It waits for both now. The server and the proxy were right each time, and nothing of them changed. The runs after this file are in the answer to the owner.

On this computer `ci.py all` passed at the fourth try. The first three each found one thing, and the progress log has them: a rule of the architecture that four statements broke, a list of the operations of the client, and `EventServerTests`, a test of PLAN-04 that failed by chance on a busy computer. No rule was changed for it, and no test became weaker.

## 6. Choices of PLAN-20 section 7

| Item | Decision, `Proposed (PLAN-20)` |
| --- | --- |
| 1 | D-486, D-496, D-500 and D-502: three tables, seven columns, two migrations |
| 2 | D-485 a free code, D-486 its encryption, D-487 the order of the locks |
| 3 | D-488 a wrong attempt, D-489 the notes of a lock |
| 4, 5 | D-491, D-492 the SMS and its round, D-493 what `ISmsSender` answers |
| 6, 7 | D-495 the first name, D-496 the question for it, D-494 what the two acts give |
| 8 | D-498 the members of a trip, D-505 the body of a rating |
| 9, 10 | D-500 the number of an invoice, D-503 the history, D-504 a trip that was given back |
| 11, 12 | D-506 the average, a JSON number, D-507 the words |
| 13 | D-490 `TripCodeRenewed`: its subject is the trip, and its `sequence` the version of the trip |
| 14, 15 | D-508 the trial, D-509 the readers of `/dev/sms` |
| 16 | D-510. No proposed limit moved |

Beside them: D-484 the code of a trip, D-497 what the rider sees of a completed trip, D-499 the invoice as a view, D-501 the ended trip.

## 7. Where this plan left its prompt or PLAN-20 section 3

- **When more trips are open than codes exist, two trips share a code.** Section 3.1 wants each one to be different. A driver compares only with the code of his own trip, and a trip never waits for a code. With 4 digits this begins at 10,000 open trips (D-484).
- **P-3 and P-5 to P-13 are one commit.** The tables, the steps and the answers of the module do not build without each other. The words and the SMS came before it, in a commit of their own.
- **A step of today changed its order:** the trip event is stored after the row of the trip and no longer before it (D-487). Section 2 did not name this order, and the old one ended in a deadlock with every reader that holds the row.

## 8. The first try

Sixteen tries are in the progress log. No fact of PLAN-20 section 2 was wrong, and one was missing: the order that section 7 names. What shaped the design:

| Try | Found |
| --- | --- |
| A free code | Opening the 1,000 codes of other trips in the turn made 50 acceptances of one moment wait 501 ms in the middle. A server that remembers what it opened needs 225 ms, as many as without them |
| A wrong attempt | A refusal that rolls everything back gives endless attempts, so the attempt is stored first |
| The invoice numbers | A sequence of the database leaves a gap after each failure. A trigger with a turn leaves none |
| The page `/dev/sms` | Three programs took a plate of six digits for a verification code. They look at the kind now |

## 9. Times

| What | Time |
| --- | --- |
| An acceptance, one after the other, without another open code | 25.4, 18.1 and 16.0 ms in the middle, in three runs of 100 |
| The same with 1,000 kept codes | 27.4, 17.3 and 16.7 ms: at most 2 ms more |
| 50 acceptances at one moment, without and with 1,000 kept codes | 215 to 272 ms, and 211 to 225 ms, in the middle |
| From the answer of an acceptance to its SMS at the provider | 4.7 ms in the middle, 45.5 ms at most, of 100 |
| 100 completions at one moment | 646 ms in the middle, and all after 956 ms |
| A part of the history among a million trips | 1.3 ms for a rider and 1.1 ms for a driver. Up to 371 ms without the indexes |
| The average of a driver with 20,200 ratings | 3.0 ms |
| The trial of a whole trip | 96 s, and twice 52 s when its records are there |

## 10. The host of the owner

**Nothing went there before this file.** P-21 runs only when the message that starts the agent names the test environment beside this prompt, and this one did not. The first release of this version needs these commands, once and in this order, on the newest `main`:

`python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test`. Then `python tools/live_trial.py --environment test apps sending notifications trip`.

- `setup` is needed this time: it brings the program of the host that knows `trial-catalog`.
- `release` says for how long the server was away. It has migrations, so this is the first measurement of D-483.
- When `picture` shows a change of the other system, an agent accepts it only with the word of the owner, and only when every condition of D-480 holds.
- What an agent does there after the merge stands in the answer to the owner. Gate G0 is open, and this plan changes nothing of it.

## 11. The ports and the time of the stage `server`

Windows has 16,384 ports for connections, and keeps the one of a closed connection for two minutes.

| When | Free ports at the end of the stage | The fewest during the pipeline | Time of the stage, both cultures |
| --- | --- | --- | --- |
| Before the plan | 14,943 | 12,536 | 601 s |
| At the end, three runs | 15,393 to 15,509 | 13,099 to 13,172 | 823 to 836 s |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-155: do the invoice numbers begin again each year, or have a sign | Team, PLAN-26 |
| Q-156: what else an invoice has to say, for example for the tax administration | Team, PLAN-26 |
| Q-157: does a person get a field for the first name | Team, PLAN-33 |
| Q-158: may staff replace a code that still counts, with the permission that reads one | Team, PLAN-32 |
| Q-159: how long is a comment kept, and may staff take one away | Team, PLAN-40 |
| Q-160: what a driver sees of a trip that he gave back | Team, PLAN-30 |

This plan stands on the defaults of two open questions: **Q-08** the four criteria of a rating, and **Q-32** the four digits of the code with its five attempts. Q-43, Q-126 and Q-131 have a note about what it built. All stay open.

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| The store of Docker for builds, also of other projects, and small folders of the .NET SDK for temporary files | `docker builder prune`, and "Disk Cleanup" of Windows |
| `C:\taxi-plan19`: a safety check of the agent's program did not let it remove the folder | `Remove-Item -Recurse -Force C:\taxi-plan19` |
| `C:\taxi-plan20`: scratch copies, scripts and logs of this plan, when the same check holds it back. The answer to the owner says so | `Remove-Item -Recurse -Force C:\taxi-plan20` |

Nothing that the plan started still runs, nothing was installed, no new package and no new image came, and no setting of Windows changed.

## 14. What a later plan must know

- **PLAN-21:** the final fare has to stand before the step to `Completed`. After it the database refuses every change of the trip, also of its distance and of a note.
- **PLAN-22, PLAN-40:** `trips.trips.driver_first_name` keeps a first name, `trips.ratings.comment` a free text, and `trips.trip_codes.sealed` a code until the end of its trip. The first name of a rider stands in no trip. The guard refuses to empty the name of a driver in a trip that has ended, so an erasure needs a decision and a migration.
- **PLAN-25:** read the trip again at `TripStatusChanged` and at `TripCodeRenewed`. The members are `code`, `driver`, `rating` and `ratingOpenUntil`. `RateTrip` has no `Idempotency-Key`: `trips.already_rated` after a lost answer means that the rating is there.
- **PLAN-26:** `ListTrips` and `GetInvoice`. The invoice has no name of the company, so the app shows its own (Q-43). It shows `received` when it differs from `total`.
- **PLAN-29:** `codeEntry` has the length and the attempts that are left, and 0 says that the code is locked. `trips.code_wrong` has `attemptsLeft`. After `trips.code_locked` wait for `TripCodeRenewed`.
- **PLAN-30:** a trip with `GivenBack` has no places, and `GET /trips/{id}` does not know it for this driver.
- **PLAN-31, PLAN-32:** `trips.trips.code_locked_at` and `code_renewed_at` note a lock and the last new code. The acts are `OpenCodeAsync` and `RenewCodeAsync` of `IStaffTrips`. The states of the SMS are `Waiting`, `Sending`, `Taken`, `Impossible` and `Failed`. A rating stands in `trips.ratings` with `trips.rating_criteria`.
- **PLAN-33, PLAN-36:** the average with the number of its ratings comes from `IRatingStore`, which is inside the module. A page needs a question in `Taxi.Shared`.
- **PLAN-37:** `ISmsSender` answers `true` when a provider took the message, and `false` when the setting does not name the kind. A second provider belongs behind `ISmsProvider`. A trip code has 10 seconds for all of them, and nobody tries again.
- **PLAN-52, PLAN-53, PLAN-63:** the invoice is a view of its trip, and an ended trip takes no change. What is added to a fare must stand in the trip before the step to `Completed`, or in a table of its own.
- **PLAN-65:** `trips.ratings.rater_kind` names who rated, and the unique index allows one rating of each party.

## 15. Readiness and timing

**PLAN-21 can start:** Q-42 comes before it. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-26: Q-43, Q-147, Q-149, Q-151, Q-155, Q-156. PLAN-27: Q-87, Q-88, Q-134. PLAN-28: Q-142, Q-143, Q-150. PLAN-29: Q-64, Q-92, Q-128. PLAN-30: Q-160. PLAN-31: Q-76, Q-153. PLAN-32: Q-145, Q-158. PLAN-33: Q-157. PLAN-37: Q-152. PLAN-39: Q-154. PLAN-40: Q-159. PLAN-44: Q-148.

**Timing:** start 2026-12-29 19:06 Damascus time, and the first form of this file 22:30 on the same day. The run above used 37 minutes of the pipeline, each job rounded up. The whole number is in the answer to the owner.
