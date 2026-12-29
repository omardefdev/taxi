# PLAN-19 — Final report

## 1. Summary

1. Every rider and every driver has a list of what happened to him, which the server keeps for 90 days. An open app hears of a new item at once, and staff who give trips to drivers hear of a trip that needs them.
2. When no app has read an item within 5 seconds, a push goes out through FCM, and when none could go out, one SMS for the kinds that a setting names. By default that is no kind beside the codes.
3. Staff change the Arabic and the English text of each kind on a page of the panel, and the next notification has it.
4. No trip waits for any of this: a step of a trip takes 3 to 6 ms more until every module has heard of it, and what a notification does not know is left out of its text.
5. **What does not work yet outside a test: no push of this plan reached a phone.** There is no project at Google, and no app has the library before PLAN-26. No app shows a list before PLAN-26, no page shows an alert before PLAN-31, no trip code exists before PLAN-20, and no provider sends a real SMS before PLAN-37. The test environment does not run this version yet.

## 2. What exists

| What | Content |
| --- | --- |
| The kinds | 13 in `NotificationKinds`: the verification code, eight for a rider, three for a driver, and the alert for staff. The rows of `07-notifications.md` say the same, and a test compares them |
| The texts | A default for each kind in both languages, with values in braces and parts that are left out when a value is missing. The row of a notification keeps both languages as they were at the event |
| The lists | Two operations for each app: read a part with a cursor, and mark as read up to an item. The number of the unread ones stands in every answer |
| The push token | One for a device, with two operations. It goes with the session, in the same transaction |
| The round | Every second, and at once after a commit that leaves something due. A server takes a row for 60 seconds, so two servers hand a push over once, and a restart loses no wait |
| The push services | One interface. A client of FCM of our own without a package, a test provider that keeps the last 50 for `/dev/sms`, and none in production without a key |
| The third step | One SMS with the text of the list, noted before it goes out |
| The alerts | `TripNeedsAttention` on the channel of staff, for four reasons, for everybody who holds `perm.dispatch.trip.assign`. Nobody keeps it |
| The page | `/admin/messages/texts`: the kinds, a form with its values and examples, the way back to the default, and an audit entry for each change |
| The way out | The proxy passes two questions of the server to two fixed names outside, and nothing else. `tools/deploy.py push-key` brings the key of a service account, or takes it away |
| The trial | `python tools/live_trial.py notifications`: a driver falls silent, finds it in his list in both languages, and the page of the team shows the push without his name |
| The tests | 311 new cases under each of two cultures, 2,293 in all: the texts and kinds without a database, the lists, the round, the offers, the SMS, the alerts, the client of FCM against a played service, the push token, the page, and one that reads the log. Beside them 10 of the proxy, and those of the tools |

## 3. Acceptance criteria of PLAN-19

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-19-a | Pass, with a note | `35d3279`. `ci.py all` did not pass in one run before the plan: two older tests failed by chance, `StopTests` and `FastStoreTests`. Both are repaired, and the stage `server` passed alone in the unchanged copy |
| AC-19-b | Pass | Progress log, P-2. The documentation of FCM was read on 2026-12-29 |
| AC-19-c, AC-19-f | Pass | `NotificationTextTests` in the unit tests, `SettingDeclarationTests` |
| AC-19-d, AC-19-e | Pass | `NotificationStartTests`, `StaffTextTests` |
| AC-19-g, AC-19-h | Pass | `NotificationListTests`, `NotificationLifeTests`, `NotificationStaffTests` |
| AC-19-i, AC-19-j, AC-19-k | Pass | `NotificationPushTests`, `OfferPushTests` |
| AC-19-l, AC-19-n | Pass | `FcmTests`, `FcmWayTests`, against a played service |
| AC-19-m | Pass | `PushTokenTests`, `NotificationStaffTests` |
| AC-19-o, AC-19-p | Pass | `NotificationSmsTests`, `StaffAlertTests` |
| AC-19-q | Pass | `NotificationTextPageTests`, `StaffTextTests` |
| AC-19-r | Pass | `NotificationLifeTests` |
| AC-19-s | Pass | `test_way_out.py`, `test_environment.py`, `test_deploy_host.py`. Section 5 |
| AC-19-t | Pass | Three trials on this computer, and both rehearsals from nothing with the new one: 1,123 s and 956 s. `push-key` in the second, 8 s. The played neighbour was asked 933 times and answered each time |
| AC-19-u | Pass | `NotificationLeakTests` |
| AC-19-v | Pass | Progress log, P-16. The stage `apps` |
| AC-19-w | Pass | Progress log, P-18 and P-21. Section 11. 15,722 ports free |
| AC-19-x | Pass | 24 of 24, job `spec` |
| AC-19-y | Pass once merged | The run on `main` and the state of the tree come after this file, and are in the answer to the owner |
| AC-19-z | Not yet | Section 10 |

121 rules were broken on purpose in copies outside the repository: 110 in the server and 11 in the proxy. The tests did not notice 14 of them at the first try. Thirteen have a test now, and one repeated what the library does and is gone. **Not proven:** a played service shows that we do what the documentation says, and neither that Google does, nor that a phone in Syria gets anything.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-12/AC-1, AC-2, AC-3, AC-4 | Built here at the server. PLAN-26 brings the screens, the tap and the first push to a phone |
| F-12/AC-5 | One SMS for a trip: nothing else sends one by default. PLAN-20 brings the trip code |
| C-16/AC-1 to AC-8 | AC-7 stands for every SMS that exists, and PLAN-20 brings the trip code. The others: PLAN-37 |
| C-02/AC-6 | The alert is built here. PLAN-31 and PLAN-32 show it |
| F-05/AC-3, AC-4 | The notifications of both are built here. PLAN-24 and PLAN-28 bring the screens |
| F-06/AC-4, AC-6 | Both are built here at the server, the first with the time that is left. PLAN-28 opens the card and brings the sound, PLAN-26 shows the list |
| F-08/AC-4, AC-6, AC-10 | The notifications are built here, and the push of AC-10 without its sound. PLAN-28 brings it, PLAN-29 the screens |
| F-09/AC-5 | The alert is built here. PLAN-32 brings the page |
| F-16/AC-11 | Built here at the server. PLAN-32 brings the cancellation by staff |

## 5. Pipeline

The request is [omardefdev/taxi#34](https://github.com/omardefdev/taxi/pull/34).

| Job of [its second run](https://github.com/omardefdev/taxi/actions/runs/52427222584), at `db2e1fd` | State | Time |
| --- | --- | --- |
| `server (ar-SA)`, `server (en-US)` | Passed, 2,293 tests each | 13:07, 11:00. In [the first run](https://github.com/omardefdev/taxi/actions/runs/52424699758) 10:03 and 7:46 |
| `deploy`, `apps`, `spec` | Passed | 3:16, 2:05, 7 s |
| `secrets` | Red. Repaired since, with the word of the owner | 6 s |

**The scan for secrets names two lines of one commit, `c2d1845`, and neither is a secret:** the marks of a private key around bytes that a test makes from one repeated value, and the text `assertion=planted-assertion`. Both are written in another way since `db2e1fd`, but the scan reads the whole history. The prompt lets the agent weaken no check and rewrite no pushed history, so it asked. **The owner allowed an exception for exactly these two lines on 2026-12-29.** It stands in `.gitleaksignore` with their fingerprints (D-482), and with them the same version of the scan here found nothing up to `db2e1fd`. In the first run `deploy` was red too: a test changed the rights of files that belong to another user on Linux. That is repaired.

No job took more than 14 minutes. The runs after this file are in the answer to the owner. The jobs of the server took 7:18 and 6:41 at PLAN-18, and this plan added 311 tests to each. On this computer `ci.py all` passed at the second try, after the order of the imports of one file: `spec` 1 s, `server` 847 s, `apps` 123 s, `deploy` 142 s. The stage `server` took 643 s before the plan.

The rehearsals ran before the last commits, which change the order of the imports of one file, the progress log and one sentence of the guide. Tests of earlier plans changed where a decision of this plan changed the rule, where their list of names had to grow, and in three that failed by chance (sections 7 and 9). The progress log names each one.

## 6. Choices of PLAN-19 section 7

| Item | Decision, `Proposed (PLAN-19)` |
| --- | --- |
| 1 | D-443 three tables in `messaging`, one each in `identity` and `dispatch`, three migrations. D-444 one event, one notification |
| 2 | D-445 both languages in the row, D-446 how a text is written, D-447 what can be missing |
| 3 | D-448 numbers with their noun, D-449 a sentence for each reason and each reader |
| 4 | D-451 the round, D-452 the end of a push, D-453 the pauses |
| 5 | D-454 four questions, each with 3 seconds |
| 6 | D-455 the list with a cursor, D-456 its operations |
| 7 | D-457 a row in `dispatch.offer_receipts` |
| 8 | D-459, D-460 the push token |
| 9 | D-461, D-462 what a push holds |
| 10 | D-463 to D-466 the client of FCM |
| 11, 12 | D-474 the way out, D-475 `push-key` |
| 13, 14 | D-470 `Setting.Names`, D-471 the two messages |
| 15, 16 | D-472, D-473 the page of the texts, D-468, D-476 the page of the team and the trial |
| 17 | D-481. No proposed limit moved |

Beside them: D-441 and D-442 who hears and who never waits, D-450 what counts as received, D-458 the push of an offer, D-467 a server without a push service, D-469 the SMS as the third step, D-477 the played push service, D-478 the removal, D-479 the tests, D-480 a release of the neighbour, D-482 the exception of the scan.

## 7. Where this plan left its prompt or PLAN-19 section 3

In no rule of section 3. Two points of the prompt went another way:

- **P-3 to P-14 and P-16 are one commit** and not one for each step. The kinds, the texts, the tables and the round were built into each other. From P-17 on each step has its own.
- **`FastStoreTests` changed, although P-3 does not name it.** Its test of a full store failed in two of the runs before any change. When its filling is repeated, it goes on at the next number, and it expects what it expected before.

P-20 came before P-19, so that the rehearsals ran at a commit with everything in it.

## 8. The first try

Sixteen tries are in the progress log. No fact of PLAN-19 section 2 was wrong. What shaped the design:

| Try | Found |
| --- | --- |
| A handler that always fails | It held back every later event of its trip, for every module, for about 29 minutes. So a handler here leaves out what it does not know |
| FCM on 2026-12-29 | `fid` is the field for an installation, and `token` is deprecated. The documentation asks for growing pauses from 10 seconds on |
| 1,000 due rows, two workers | Each once, in 3.3 s, and no transaction was open while a service was asked |
| A million notifications | The newest 20 in 0.2 ms, the next 20 after a cursor in 3.7 ms, the unread ones in 1.4 ms |
| The way out in a box | Both questions pass, everything else gets 404. A question with a query passed at first, and is refused now |

## 9. Times

| What | Time |
| --- | --- |
| From the acceptance of a trip to `NotificationCreated` in a connected app | 98 ms |
| What the handlers add to an event of a trip | 3 to 6 ms |
| 1,000 acceptances without and with a reading of the card at the same moment | Median 56.9 and 56.7 ms. None failed |
| From the last place of a silent driver to his push, in the trial | 63 s, of which 60 are the setting |

The two older tests that P-3 names: `StopTests.On_the_signal…` gives its second client a limit of 5 seconds, and `VehiclePageTests.A_vehicle_type…` makes the record that it expects. Both, and the one of `FastStoreTests`, passed 20 times in a row.

## 10. The host of the owner

**Nothing went there before this file.** P-23 runs only when the message that starts the agent names the test environment beside this prompt, and this one did not. The first release of this version needs these commands, once and in this order, on the newest `main`:

`python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, and `state test` again. Then `python tools/live_trial.py --environment test apps sending notifications`.

- `setup` is needed this time: it brings the command `push-key` and the address of the proxy on the network inside.
- When `picture` shows a change of the other system, an agent may accept it alone only with the word of the owner, and only when every condition of D-480 holds.
- **The key of a project one day:** the owner makes the project at Google, accepts its terms, and hands over the path of the file with the key. An agent runs `python tools/deploy.py push-key test <file>`. Nobody writes the key into a chat.
- A box proves the tools, and not this host. Gate G0 is open, and this plan changes nothing of it.

## 11. The ports of the tests

Windows has 16,384 ports for connections, and keeps the one of a closed connection for two minutes.

| When | Free ports after the stage `server` with its two cultures |
| --- | --- |
| Before the plan | 15,211 |
| At the end | 15,722 |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-147: who makes the project at Google, and whether the company gets its own | Team, PLAN-26 |
| Q-148: what people get whose phone has no services of Google | Team, PLAN-44 |
| Q-149: may the name of the driver stand in a push | Team, PLAN-26 |
| Q-150: does the push of an offer go at once | Team, PLAN-28 |
| Q-151: does a push go to the other phones of a person when one has read it | Team, PLAN-26 |
| Q-152: which kinds beside the codes go by SMS | Team, PLAN-37 |
| Q-153: is an alert kept until somebody has seen it | Team, PLAN-31 |
| Q-154: does a push through a service outside Syria need a consent | Authority, PLAN-39 |

This plan stands on the defaults of three open questions: **Q-20** the channels of each kind, **Q-22** the default of `cfg.messaging.sms_events`, and **Q-72** the texts. They stay open.

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| The store of Docker for builds, also of other projects, and small folders of the .NET SDK for temporary files | `docker builder prune`, and "Disk Cleanup" of Windows |
| `C:\taxi-plan19`, about 14 MB: scratch scripts, logs and drafts of this plan. A safety check of the agent's program did not let it remove the folder | `Remove-Item -Recurse -Force C:\taxi-plan19` |

Nothing that the plan started still runs, nothing was installed, no new package came, and no setting of Windows changed. Its boxes, its databases, its images and its copies of the repository are gone. **The four folders of PLAN-18,** `C:\taxi-faults-0`, `-1`, `-2` and `C:\taxi-rehearsal-18`, were copies of the repository that nobody had changed since that plan, and are gone too. What stood there before is as it was: the stopped database of a developer, six images `taxi/server` and `taxi/proxy` with the tag `38d8c99cf5c7-changed-…`, and the containers of the owner's other projects.

## 14. What a later plan must know

- **PLAN-20:** a code goes out with `ISmsSender` inside its request, with its values and never through an event. Its kind gets a row in `07-notifications.md`, a key in `SmsKinds` and an entry in `NotificationKinds` with the way `Sms`. It gets no row in the list, so the app shows it from the answer of a trip and from a message of its own. "A kind of notification" in the guide has every step.
- **PLAN-22:** `messaging.notifications` holds what an account was told, with the name of a driver in some texts. `identity.push_tokens` goes with the sessions. Both have to go with the account.
- **PLAN-26:** the six operations are in the client. Read the list when `NotificationCreated` comes and after each reconnection. A push holds its text, `notificationId`, `kind`, and `tripId` or `offerId`. The app makes the channel `messages`, brings its Firebase Installation ID to the service `Fcm`, and switches the registration by installation on. Before that the owner needs a project at Google with both apps and the key of a service account.
- **PLAN-28:** reading `GET /driver/offers/current` counts as received. The push of an offer comes on the channel `offers` with `offerId` and `deadline`. The app makes that channel with its sound, and its own words stand on the card.
- **PLAN-31, PLAN-32:** `TripNeedsAttention` has `tripId`, `tripNumber`, `reason`, and `text` with `arabic` and `english`. Nobody keeps it, so a page reads its trips when it opens.
- **PLAN-33, PLAN-35, PLAN-38, PLAN-39:** a new kind is a row, an entry in `NotificationKinds`, and a handler with one call of `NotificationStart.BeginAsync`.
- **PLAN-36, PLAN-42:** `messaging.notifications.push_state` is `Waiting`, `Received`, `Taken`, `Impossible` or `Failed`, beside the moments of each step.
- **PLAN-37:** the third step sends through `ISmsProvider` as a code does. The way out needs a part of its own in the proxy for a provider. The other half of S-A-24 is the delivery.
- **PLAN-44:** count N-10 from `occurred_at` to the moment at which a phone shows the push. The state `Taken` only says that a service took it.

## 15. Readiness

**PLAN-20 can start:** Q-08 and Q-32 come before it. PLAN-21: Q-42. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-26: Q-147, Q-149, Q-151. PLAN-27: Q-87, Q-88, Q-134. PLAN-28: Q-142, Q-143, Q-150. PLAN-29: Q-64, Q-92, Q-128. PLAN-31: Q-76, Q-153. PLAN-32: Q-145. PLAN-37: Q-152. PLAN-39: Q-154. PLAN-44: Q-148.

## 16. Timing

Start 2026-12-28 23:55 Damascus time. The first form of this file: 2026-12-29 05:00. After that the work waited for the one answer of the owner about the scan. The two runs above used 62 minutes of the pipeline, each job rounded up. The whole number is in the answer to the owner.
