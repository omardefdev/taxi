# PLAN-01 — Final report

## 1. Summary

1. The build plan is now a specification: 35 feature specs, 16 capability specs and 12 cross-cutting files, all with the status `Proposed`.
2. A checker (`tools/spec_check.py`) verifies identifiers, headers, criteria, keys and links. It passes with 16 of 16 checks.
3. The Arabic feature list for the company is ready to send: [feature-list.ar.md](../docs/client/feature-list.ar.md).
4. 64 questions are open. Every one has a proposed default, so PLAN-02 and PLAN-03 can start.
5. No application code, solution, CI file or remote exists, and nothing was pushed.

## 2. Counts

| What | Count |
| --- | --- |
| Feature specs | 35 (17 in release 1, 7 in release 2, 11 in release 3) |
| Capability specs | 16 |
| Acceptance criteria | 442 (303 for features, 139 for capabilities) |
| Settings, permissions, notifications | 129, 60, 43 |
| Screens | 102 |
| Non-functional items, compliance requirements | 42, 20 |
| Decisions | 40: 21 approved in BUILD-PLAN, 19 proposed here |
| Open questions | 64: 42 for the company, 17 for the team, 5 for the authority |

## 3. Acceptance criteria of PLAN-01

| ID | Result | Evidence |
| --- | --- | --- |
| AC-01-a | Pass | Seed commit `64a3273`. `git diff 64a3273` of the four files is empty |
| AC-01-b | Pass | K-01, K-11 |
| AC-01-c | Pass | K-02, K-03, K-04 |
| AC-01-d | Pass | K-05 |
| AC-01-e | Pass | K-02 to K-05 |
| AC-01-f | Pass | K-11, K-13, cross-check points 2 and 3 |
| AC-01-g | Pass | K-09 |
| AC-01-h | Pass | K-10, cross-check point 5 |
| AC-01-i | Pass | K-08, cross-check point 3 |
| AC-01-j | Pass | [08-screens.md](../docs/spec/08-screens.md) section 6, cross-check point 4 |
| AC-01-k | Pass | K-12, cross-check point 10 |
| AC-01-l | Pass | K-15, cross-check point 8 |
| AC-01-m | Pass | Section 4 |
| AC-01-n | Pass | Section 7 |
| AC-01-o | Pass | This file. The merge commit is the last commit on `main`, and no remote exists |

## 4. Last output of the checker

```
K-01 PASS Every deliverable of PLAN-01 section 4 exists (21 paths)
K-02 PASS 35 feature files and 16 capability files with the fixed names (35 in features, 16 in capabilities)
K-03 PASS Header fields, twelve sections, module names, status (51 specs)
K-04 PASS Release, surfaces and plans equal PLAN-01 (51 specs)
K-05 PASS Acceptance criteria: unique, Given/When/Then, enough of them (442 criteria)
K-06 PASS Every cited identifier resolves (3166 citations)
K-07 PASS Release and wave agree (51 specs)
K-08 PASS Every plan from 14 to 74 except the gates is cited (58 plans)
K-09 PASS The matrix agrees with the spec headers (35 + 16 rows, releases 17/7/11)
K-10 PASS R-01 to R-20 are traced to items and plans (20 requirements)
K-11 PASS States, transitions, roles and dispatch modes (10 states, 9 transitions)
K-12 PASS Questions are complete, and the three deadlines exist (64 questions: 42 Company, 17 Team, 5 Authority)
K-13 PASS Every cited setting, permission and notification is defined (129 cfg, 60 perm, 43 ntf)
K-14 PASS No placeholder text, no broken link, valid UTF-8 without a mark (105 links, 74 files)
K-15 PASS The Arabic feature list (42 company decisions)
K-16 PASS The product name and effort words stay out of the specification (64 files)
16 of 16 checks passed
```

A scratch copy of the repository was broken in 36 ways, one at a time. The matching check failed every time, so each of the 16 checks can fail.

## 5. Conflicts and errors found in the plans

| Where | What | How it was settled |
| --- | --- | --- |
| BUILD-PLAN, lifecycle | The last row of the transition table has two results: a cancellation goes to «أُلغيت», but a cancellation by the driver goes back to the search | Kept as T-09 with both results |
| BUILD-PLAN, lifecycle | If a driver cancels because the rider did not come, a second driver is sent to the same empty place | The driver reports a no-show, and staff cancel (Q-04) |
| BUILD-PLAN, lifecycle | No way out of `Scheduled` except the activation | Cancellation is proposed under T-09 (Q-51) |
| BUILD-PLAN, lifecycle | Only the driver can end a trip or confirm cash. A lost phone leaves the trip open for ever | Help from a supervisor is proposed (Q-33) |
| BUILD-PLAN, trip code | The diagram says that the code is confirmed at the start, the compliance table says at the arrival | Both hold: the code is confirmed in `Arrived`, and this starts the trip (T-06) |
| BUILD-PLAN, dispatch | Step 2 uses the driver's distance filter, which is a feature of release 3 | It has no effect until F-32 |
| BUILD-PLAN, dispatch | «يتّسع نصف القطر مرتين» can mean two widenings or one doubling | Two widenings: 2, 4, 8 km (Q-28) |
| BUILD-PLAN, data model | Entities are missing: settings and flags, sessions, document versions, notification list, places, vehicle types, preferences, favorites, saved cards, settlements, share links, Outbox. `ServiceType` has no dispatch mode | An owner is proposed for each (Q-34) |
| BUILD-PLAN, compliance | It asks for cost reports, but the system has no cost data | The company adds the costs (C-09, Q-21) |
| BUILD-PLAN and ROADMAP | The complaint form is in the rider app in the matrix, and in both apps in PLAN-38 | Both apps (F-13, Q-25) |
| BUILD-PLAN | The matrix shows registration for the rider and the driver, but drivers are employees | Only staff create driver accounts (Q-26) |
| BUILD-PLAN | The apps share one package in the table of technologies and three in the section on the apps | D-009 says "shared packages". PLAN-03 and PLAN-07 decide the number |
| BUILD-PLAN | It names no mail service, so staff cannot be invited by e-mail | A setup link that the administrator hands over (F-17) |
| ROADMAP, PLAN-16 | It names seven states. Release 1 needs nine: the seven and the two exits | The lifecycle file has nine states in release 1 and ten in release 3 |
| ROADMAP, PLAN-04 and PLAN-07 | C-12 (settings from the server, minimum version) is not in their rows | PLAN-01 already says so. Their detailed plans must include it |
| PLAN-01 and its prompt | The pasted prompt and the file in the repository differ in about ten places, all about Windows and Linux | The file in the repository was followed |

The three planning files and the prompt were not changed.

## 6. Coverage of the roadmap

- Spec items that no roadmap plan builds: none.
- Plans from 01 to 13 that no spec item cites: PLAN-01 and PLAN-02. Both produce documents.
- PLAN-03, PLAN-10 and PLAN-13 are cited by N-items only.
- These proposals need work that their ROADMAP rows do not name: a page where staff edit the places table (PLAN-11), the settings page of the panel (PLAN-04 or PLAN-31), and the price of waiting in the fare rule (PLAN-63).

## 7. Independent cross-check

One reviewer with a fresh context checked the ten points of the prompt and changed nothing. It found no high, 14 medium and 23 low findings. Points 2, 4, 9 and 10 passed. It recalculated the fare, money and time examples and found no arithmetic error.

All 37 findings were corrected in commit `db0505f`. The most important ones:

- The Arabic list promised that the price of a trip never changes. It now says that the trip keeps the fare rule of its request.
- A cash shortage had two meanings. It now stays in the open cash of the driver until it is handed over or corrected (C-04, Q-31).
- A rider with a small wallet balance, or a blocked rider, could not delete the account. Both have a way now (F-12, F-18, Q-46).
- A button showed the verification code, against the compliance table. It is removed (C-11).
- The location of servers and backups and the change file per app version had no item. N-41 and N-42 are new.
- 25 rules without a source in BUILD-PLAN are now marked `[proposed]`.

Left as it is:

- The limits of the 129 settings. The plan that builds a setting adds them, because the pages do not exist yet.
- D-010 does not repeat the version number of `maplibre_gl`. PLAN-07 fixes the versions.

Not checked by anyone: the text of the regulation and the product page, because the work used no network for them. The corrections were checked by the checker and by the author, and not by a second independent reviewer.

## 8. Readiness for the next plans

| Plan | Ready | Open points |
| --- | --- | --- |
| PLAN-02, licensing file | Yes | It uses the defaults of Q-17 to Q-21 (authority) and Q-23 (hosting). The answers can change the file, but do not stop its start |
| PLAN-03, repository and CI | Yes | No question blocks it. Q-34 and Q-35 are needed before PLAN-04 |

Toolchain on this computer: Windows 11 Pro, git 2.56.1, Python 3.15.3 (command `python3`), .NET SDK 10.0.400 and 11.0.101, Flutter 3.50.3, Docker 29.9.3 with Compose 5.7.0. Node.js was not found, and Java is 1.8. Neither is needed for PLAN-02 or PLAN-03. Photon needs Java 21 and runs in a container.

## 9. Notes for the owner

- Python was missing and was installed with winget, and a git identity was set for this repository only. Both were done on the owner's instruction to take all needed steps.
- The matrix, the question file and the decision register were written by a small script outside the repository, from the spec headers and one list. The checker confirmed UTF-8 without a mark.
- Every status is `Proposed`. The approval block of the Arabic list is blank.

## 10. Timing

| | |
| --- | --- |
| First attempt, stopped in the preflight | 2026-12-22 18:04 |
| Start | 2026-12-22 18:13 |
| End | 2026-12-22 18:58 |
| Waiting for the owner | About 5 minutes, before the start (18:08 to 18:13) |
