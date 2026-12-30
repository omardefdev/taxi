# PLAN-22 — Final report

## 1. Summary

1. A new rider reads the terms of use and the privacy policy in Arabic or English and accepts both. The account is active with a name and both acceptances, in any order, and before that no trip is possible.
2. A rider deletes the account with a code by SMS. The name, the number, the sessions, the codes and the notifications go at once. The trips, the invoices and the payments stay, without a name and without a number.
3. A blocked rider can delete the account too, with the number alone. The block stays, and the deletion gives nobody new messages.
4. The rider app has the registration with its documents, the profile and the deletion, in both languages.
5. **What does not work yet outside a test: no person registered or deleted an account, and no phone showed a screen of this plan.** The texts are samples that bind nobody, so no rider can register in `Production` before PLAN-39. No SMS reaches a phone before PLAN-37.

## 2. What exists

| What | Content |
| --- | --- |
| The documents | Versions with both texts, a start and the mark of a sample. The highest number whose start has come is in force. The database refuses every change |
| The samples | Outside `Production` a server writes one of each document that has none. `Production` writes none and counts none |
| The acceptance | One row for an account and a version, stored for good. Another number than the one in force is `common.version_conflict` |
| The registration | One place makes an account active, with one event. An account that was active before stays active |
| The deletion code | A verification code with a purpose of its own, and an SMS that says what it does. All messages to a number share one limit |
| The deletion | One step for both ways, with a session and with the number alone. An open trip refuses it, after the right code alone |
| The number fingerprint | A keyed hash of the number that keeps a block for good, and the messages of the limit for a day. The key stands in the database under the keys of the panel |
| The other modules | `identity.rider.deleted.v1`. Messaging removes the list, and nobody stands behind the account for any question |
| The rider app | S-R-03, S-R-04, S-R-16, the deletion, and the way to it from the blocked account |
| The trial | `python tools/live_trial.py apps` registers with both documents, deletes, registers the number again and deletes that account too |
| The tests | 2,770 of the server under each of two cultures, with 92 new cases, five races of 100 each and a search of every column of every table. 654 of the apps, with 128 new ones |

## 3. Acceptance criteria of PLAN-22

| Criterion | Result | Evidence |
| --- | --- | --- |
| AC-22-a | Pass | `3ebea0f`. `ci.py all` passed at its first run before any change. GitHub gave the last run on `main` no machine then. It came later: section 5 |
| AC-22-b | Pass | Progress log, P-2. One fact was wrong: section 8 |
| AC-22-c | Pass | `DocumentTests` |
| AC-22-d, AC-22-e | Pass | `ConsentTests`, `DocumentTests` |
| AC-22-f | Pass | `AccountDeletionTests`, `DeletionCodeTests`, `AppHubTests` |
| AC-22-g | Pass | `AccountDeletionTests`, `DeletedRiderTests` |
| AC-22-h, AC-22-i | Pass | `DeletedRiderTests` |
| AC-22-j, AC-22-k, AC-22-l | Pass | `AccountDeletionTests`, `DeletionCodeTests` |
| AC-22-m | Pass | `NumberKeyTests` |
| AC-22-n | Pass | `DeletedRiderTests` |
| AC-22-o | Pass | `AccountRaceTests`, `DeletedRiderTests` |
| AC-22-p | Pass | `DocumentTests`, `AccountDeletionTests`, `RidersFromBeforeTests`, and the progress log, P-16 |
| AC-22-q | Pass | `DescriptionTests`, `taxi_client_test.dart`, `git diff` of `api/` |
| AC-22-r | Pass | `registration_test.dart`, and the pictures |
| AC-22-s, AC-22-t | Pass | `account_test.dart`, `navigation_test.dart`, `sign_in_test.dart` of both apps, and the pictures |
| AC-22-u | Pass | `leak_test.dart`, the stages `apps` and `apk` |
| AC-22-v | Pass | `DeletionLeakTests` |
| AC-22-w | Pass | Progress log, P-15 and P-16. Section 11 |
| AC-22-x | Pass | 24 of 24 |
| AC-22-y | After this file | Section 5. The merge and the state of the tree are in the answer to the owner |
| AC-22-z | Not yet | The message that started the run does not name the test environment |

42 rules were broken on purpose in copies outside the repository: 22 of the server, 20 of the apps, and one path of the proxy beside them. The tests noticed each one, three of them only after a test became sharper.

**Not proven:** the build on a phone, an SMS through a real provider, what the authority says of such a deletion (`Q-69`), and the acceptance of a real text.

## 4. Criteria of the features

| Criterion | State |
| --- | --- |
| F-01/AC-6, AC-8 | Built here, with sample texts |
| F-01/AC-1 | The home is the temporary one. PLAN-23 brings the main map |
| F-12/AC-6, AC-8, AC-10 | Built here |
| F-12/AC-7 | The trips stay as they were, at the server. PLAN-36 builds the report |
| F-12/AC-9 | Built for the trips. PLAN-23 brings the saved addresses, and removes them |
| C-06/AC-1, AC-6 | Built here for a registration. The main map is PLAN-23 |
| C-06/AC-2, AC-3, AC-4, AC-5, AC-7 | PLAN-39 |
| C-06/BR-5, BR-6, BR-7 | Built here |
| C-10/AC-5, BR-6 | Built here, for every table and the fast store |
| C-10/AC-6 | Built here for a registration and a deletion |
| C-10/BR-5 | Only the codes of a deleted account go. PLAN-40 removes the others |
| R-04 | The deletion stands on the default of `Q-69`. Its status did not change |
| R-09 | The versions and the acceptance at the registration are built. PLAN-39 completes it. Its status did not change |

## 5. Pipeline

The request is [omardefdev/taxi#40](https://github.com/omardefdev/taxi/pull/40), and GitHub gives machines again.

- **[First run](https://github.com/omardefdev/taxi/actions/runs/52850686798), at `2d994c2`:** `spec` 6 s, `secrets` 6 s, `apps` 143 s and `deploy` 216 s were green. Both jobs `server` were red after 693 and 692 s, in one test of PLAN-21, which also made [the last run on `main`](https://github.com/omardefdev/taxi/actions/runs/52824979383) red. The test reads two runs that began at one moment. Request 39 of another session repairs it, and this branch took that commit as it is.
- **[Second run](https://github.com/omardefdev/taxi/actions/runs/52856970766), at `b628d5a`:** `spec` 9 s, `secrets` 7 s, `apps` 144 s, `deploy` 224 s and `server (en-US)` 852 s were green. **`server (ar-SA)` was stopped at its limit of 20 minutes.** Its build took twice as long as in the first run. Started anew at the same commit, it was green after 693 s. No test hung in a whole run on four cores here, so a slow machine is the likely cause, and not a proven one.
- **So the format and the database check have a job of their own now** (D-554). They took 66 s of `server (ar-SA)`, and 127 s on the slow machine. The new tests of this plan take about half a minute of such a job.
- The run of the last commit comes after this file. The request is merged with green checks alone, and the answer to the owner has the result.
- **On this computer** `ci.py all` passed at its first run in 21 min 50 s, at `1c18e47`: `spec` 1 s, `server` 1,041 s, `apps` 130 s, `deploy` 138 s. `apk` passed in 127 s; on Linux it runs on `main` alone, so nobody saw it there before the merge. The scan for secrets found nothing.

## 6. Choices of PLAN-22 section 7

| Item | Decision, `Proposed (PLAN-22)` |
| --- | --- |
| 1 | D-536 four tables, three columns, two migrations and the guards |
| 2, 3 | D-537 the seven operations, D-538 the samples, which a server writes beside its start |
| 4 | D-539 one place makes an account active |
| 5 | D-540 the purpose of a code, and an answer that tells nobody who is a rider |
| 6 | D-541 the order of the step, and its two questions before it |
| 7, 8 | D-542 the fingerprint and its day, D-543 the key under the keys of the panel |
| 9, 10 | D-544 nobody stands behind the account, and a late notification goes |
| 11 | D-545 what goes and what stays: section 9 |
| 12 | D-546 one place for the registration, and one for the deletion |
| 13, 14 | D-547 the screens and their words |
| 15 | D-548 the core, and a new device identifier after a deletion |
| 16, 17 | D-549 the trial, D-550 the helper of the tests and the tools |
| 18 | D-551 the limit that moved |

Beside them: D-552 a merge while GitHub gives no machine, D-553 the restart of a host, and D-554 the parts of the job `server`.

## 7. Where this plan left its prompt or PLAN-22 section 3

- **P-3 to P-10 were built and tested as a whole** in a copy outside the repository, and came here as one commit for each step. A registration without documents is no state worth a test. Each commit builds.
- **`cfg.messaging.sms_events` demands two codes and not three.** The plan took the limit of before for wider than it was (D-551).
- **P-17 came before the end of P-15**, because the rehearsal takes long. It ran in two copies at the same time, one for a host of its own and one for a shared host. `Q-175` is one question more than the prompt names.
- **Two tests of earlier plans changed without a new rule**, because they failed by chance: the one of request 39, and one of PLAN-18 that failed once here. There a played answer had 3 real seconds, and on a busy computer it came too late. Both expect the same as before.

## 8. The first try

Sixteen tries are in the progress log. One fact of PLAN-22 section 2 was wrong: the limit of `cfg.messaging.sms_events` demanded the code of a sign-in alone.

| Try | Found |
| --- | --- |
| An account without a number, at the version of before | The profile answers 500 while a session of it lives. So the rows of the sessions go in the step of the deletion |
| A registration that needs the acceptances | 504 of 1,896 tests failed, and 500 of them at one helper |
| A notification on its way | An event of a trip after the deletion made a row again, for nobody. The round removes it now |
| A stored list of the SMS kinds | It does not name the new kind, so no deletion code would go out. It is completed when it is read |
| A long document | One text of 30,000 characters takes 487 ms, and a text for each paragraph 97 ms |
| The number key | It stays the same after each step of a change of the panel key, and cannot be read with another one |

## 9. What holds something of a rider

| Place | After a deletion |
| --- | --- |
| Name and number in `identity.riders` | Gone at once. The identifier, the language, the state and the moment of the deletion stay |
| Codes, sessions, devices, push tokens | Gone at once |
| The notification list | Gone when Messaging hears the event, within seconds |
| The number fingerprint | It is made at the deletion. It goes at the first deletion of anybody after a day, and with a block it stays (`Q-170`) |
| Estimates and their requests | They go by themselves within minutes |
| Kept answers of requests | They go by themselves after `cfg.security.idempotency_ttl_h` |
| Trips with their events, places and ratings, payments | They stay with the identifier: C-10/BR-1 and F-12/BR-7. The comment of a rating stays too (`Q-168`) |
| Acceptances | They stay with the identifier: C-06/BR-5 (`Q-167`) |
| The audit log | It stays, and never held a name or a number |
| The phone | It forgets the tokens, the device identifier and a choice of the language that was not sent |

## 10. The screens

| Screen | States with a picture |
| --- | --- |
| S-R-03, the name | Empty, refused, failed, offline |
| S-R-04, both documents | Sample text, loading, changed text, no version, failed, offline |
| S-R-16, the profile | With the name, loading, refused, failed, offline |
| The deletion | What goes and what stays, the code, a wrong one, an ended one, the limit, an open trip, offline, sending |
| The blocked account | The way to the deletion, the number, the code |
| The sign-in | "The account is deleted" |

Each is there in Arabic and English. `python tools/pictures.py` puts them into `build/pictures/100`, which git ignores. A test makes each picture, and no phone showed one.

## 11. The host, the rehearsal, the ports and the stage `server`

**Nothing went to the host of the owner before this file.** P-20 runs only when the message that starts the agent names the test environment, and this one did not. After the merge the release needs these commands, once and in this order, on the newest `main`: `python tools/deploy.py` with `state test`, `picture test`, `build`, `setup test`, `bring test`, `release test`, `state test` and `log test server 100`. Then `python tools/live_trial.py --environment test apps sending notifications`, and `trip`. The trial `apps` waits there up to 10 minutes for the limit of the messages. The team then installs the new test app: the one of before cannot finish a registration.

The rehearsal of a release passed in both boxes. A release with a migration held the server away for 8.6 s, one that fails and goes back for 19.1 s, and the way back took 9.4 s without the copy of the database. Its first release has every migration, so it could not begin with riders of the version of before. The progress log, P-16, and `RidersFromBeforeTests` are the proof for them.

| When | Free ports at the end of the stage, of 16,384 | Time of the stage, both cultures |
| --- | --- | --- |
| Before the plan | 15,912 | 987 s, 2,678 tests each |
| At the end, three runs | 15,432, 15,417 and 15,352 | 1,041, 995 and 983 s, 2,770 tests each |

## 12. Questions

| New question | Owner, before |
| --- | --- |
| Q-167 and Q-168: do the acceptances of a deleted account stay, and the comment of its ratings | Authority, PLAN-40 |
| Q-169: how staff lift the block of a number without an account | Team, PLAN-34 |
| Q-170: how long a kept block stays | Authority, PLAN-40 |
| Q-171: does a registration that nobody finished go | Team, PLAN-40 |
| Q-172: how a new number key begins after a loss | Team, PLAN-41 |
| Q-173: what a restored backup does with a deleted account | Team, PLAN-42 |
| Q-174 and Q-175: does the SMS provider have to know the text beforehand, and may the time of an answer tell who is a rider | Team, PLAN-37 |

This plan stands on the defaults of two open questions: **Q-69**, that a deleted account may become anonymous at once, and **Q-44**, sample texts until the company gives its own. Q-38 has a note about the codes. All stay open.

## 13. What is on the computer now

**Two folders of scratch copies, scripts and logs:** `C:\taxi-plan21` with 30 MB and `C:\taxi-plan22` with 1.6 GB. The prompt allows to remove both. A safety check of the agent's program refused each of them, and nobody went around it.

The image of the scanner that PLAN-21 left is gone, and so are the six images of this plan and the one of the .NET SDK that its scan fetched. The store of Docker for builds grew. The pictures of the screens stand in `build/`. Nothing that the plan started still runs, nothing was installed, and no setting of Windows changed.

## 14. What a later plan must know

- **PLAN-23:** the home takes the entrance of S-R-16, `ProfilePart`. The saved addresses go at `RiderDeleted`, and the text of the deletion names them already.
- **PLAN-26:** the list of a deleted account is gone, and a tap on an old push finds no session.
- **PLAN-32, PLAN-34:** `IAccountContacts`, `IFirstNames` and `IAccountSearch` know nobody. The row of the account keeps its state and `deleted_at`. The block of a number without an account stands in its fingerprint alone (Q-169).
- **PLAN-36:** the trips of a deleted account count as before, and their rider has no name.
- **PLAN-37:** the kind `ntf.account_deletion_code` and its text (Q-174). After a lost answer of a deletion by number, the app says that the code has ended, and a new one brings no message, because the account is gone.
- **PLAN-39:** the gate for an active account belongs to `CallerCheck`, and `Registration` says what is missing. Accounts of before have no acceptance. A real version gets the number 2 after a sample. Drivers have `account_kind` in the table already. The view of a document is `document_screen.dart` in the rider app, and the driver app needs it too.
- **PLAN-40:** old codes, ended sessions, unfinished registrations (Q-171), and fingerprints, which go only when somebody else deletes an account.
- **PLAN-41, PLAN-42:** the number key and its loss (Q-172). A backup brings a deleted account back (Q-173). No sample counts in `Production`, so the texts have to be there first. **PLAN-45:** Q-69 with R-04 and R-09.

## 15. Readiness and timing

**PLAN-23 can start:** Q-10 and Q-95 come before it. PLAN-24: Q-126, Q-133. PLAN-25: Q-36, Q-109. PLAN-26: Q-147, Q-149, Q-151, Q-155, Q-156, Q-165. PLAN-34: Q-77, Q-81, Q-169. PLAN-37: Q-22, Q-152, Q-174, Q-175. PLAN-39: Q-44, Q-115, Q-154. Each has a default.

**Timing:** start 2026-12-30 22:47 Damascus time, and this file 2026-12-31 02:40. The pipeline used about 90 minutes of the owner until then: 33, 45 and 12.
