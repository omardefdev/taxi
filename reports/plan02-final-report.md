# PLAN-02 — Final report

## 1. Summary

1. The technical part of the license application exists as a design-stage draft: eleven Arabic files and an internal README.
2. It cannot be submitted. Blanks of the company, open decisions and four unmet requirements stand in it, each marked.
3. The place of the hosting and of the backups is open (Q-17, Q-23). It is the first decision to take, because it changes the most.
4. The official regulation could not be downloaded. The reading in PLAN-02 was **not checked against the source**.
5. The checker passes with 24 of 24. Nothing of the system is built, and nothing was pushed.

## 2. Counts

| What | Count |
| --- | --- |
| Arabic files, sections | 11, 61 |
| Blanks of the company | 17 distinct, 24 with repetitions in several files |
| Pending decisions | 24 distinct, 42 with repetitions in several files |
| Diagrams | 5: states and message order of a trip, components, database, servers |
| Rows of the requirements table | 28: 9 «مصمَّم», 15 «قرار معلّق», 4 «غير ملبّى» |
| New compliance rows, questions, decisions | 4 (R-21 to R-24), 3 (Q-65 to Q-67), 4 (D-041 to D-044) |

## 3. Acceptance criteria of PLAN-02

| ID | Result | Evidence |
| --- | --- | --- |
| AC-02-a | Pass | Preflight lines in [plan02-progress.md](plan02-progress.md) |
| AC-02-b | Pass | Commit `e88468a`; `git diff e88468a` of the two files is empty |
| AC-02-c | Pass | [README](../docs/licensing/README.md), "Source check", and section 5 here. The result is "not checked" |
| AC-02-d | Pass | K-10, K-12. The three new questions have the owner Authority. `git diff e88468a -- docs/client` is empty |
| AC-02-e | Pass | K-17, K-18 |
| AC-02-f | Pass | Files 01, 03, 04 and 05; cross-check points 1 and 5 |
| AC-02-g | Pass | K-21, K-22 |
| AC-02-h | Pass | K-20 |
| AC-02-i | Pass | K-23 |
| AC-02-j | Pass | K-19 |
| AC-02-k | Pass | K-24 |
| AC-02-l | Pass | Cross-check: about 235 statements over all eleven files, with every row of the table. The unsupported or too strong ones were corrected. No number was wrong |
| AC-02-m | Pass | Section 4 |
| AC-02-n | Pass | Section 9 |
| AC-02-o | Pass | This file. The merge commit is the last commit on `main`, and no remote exists |

## 4. Last output of the checker

```
K-01 PASS Every deliverable of PLAN-01 section 4 exists (21 paths)
K-02 PASS 35 feature files and 16 capability files with the fixed names (35 in features, 16 in capabilities)
K-03 PASS Header fields, twelve sections, module names, status (51 specs)
K-04 PASS Release, surfaces and plans equal PLAN-01 (51 specs)
K-05 PASS Acceptance criteria: unique, Given/When/Then, enough of them (442 criteria)
K-06 PASS Every cited identifier resolves (3686 citations)
K-07 PASS Release and wave agree (51 specs)
K-08 PASS Every plan from 14 to 74 except the gates is cited (58 plans)
K-09 PASS The matrix agrees with the spec headers (35 + 16 rows, releases 17/7/11)
K-10 PASS R-01 to R-20 and the later requirements are traced to items and plans (24 requirements)
K-11 PASS States, transitions, roles and dispatch modes (10 states, 9 transitions)
K-12 PASS Questions are complete, and the three deadlines exist (67 questions: 42 Company, 17 Team, 8 Authority)
K-13 PASS Every cited setting, permission and notification is defined (129 cfg, 60 perm, 43 ntf)
K-14 PASS No placeholder text, no broken link, valid UTF-8 without a mark (136 links, 90 files)
K-15 PASS The Arabic feature list (42 company decisions)
K-16 PASS The product name and effort words stay out of the specification (64 files)
K-17 PASS Every file of PLAN-02 section 4 exists (19 files)
K-18 PASS Title, banner with a date, and the sections of each Arabic file (11 files, 61 sections)
K-19 PASS No internal identifier, product name, effort, price or other date in Arabic files (11 files)
K-20 PASS The README lists every marker of the Arabic files, and no other (24 blank, 42 pending)
K-21 PASS Every topic of PLAN-02 section 5.4 is marked as pending (12 topics, 14 questions)
K-22 PASS No claim word of PLAN-02 section 5.5 is in an Arabic file (9 words)
K-23 PASS The table of requirements has its rows, columns and allowed values (28 rows: 9 مصمَّم, 15 قرار معلّق, 4 غير ملبّى)
K-24 PASS At least four diagrams, and every section is traced in the README (5 diagrams, 61 sections)
24 of 24 checks passed
```

A scratch copy outside the repository was broken in 46 ways, one at a time, for the eight new checks and the three changed ones (K-06, K-10, K-14). The matching check failed every time.

## 5. Source check

- **What was read:** nothing. The name `sytpra.gov.sy` did not resolve in three attempts on 2026-12-22 (`curl: (6) Could not resolve host`), nor from a second fetcher. Other names resolved, so the fault is most likely on the authority's side.
- **Differences from PLAN-02 section 3:** unknown. The file follows that reading as it is. Items 4, 9 and 13 of Annex 1 stay uncertain.
- **What remains:** download the document to `docs/reference/licensing-regulation-2021.pdf`, read Articles 2 and 3, Annex 1 and the form, and fill the column "Result" in the README. A copy asked from the authority itself also settles Q-66.

## 6. New compliance rows and questions

- **Rows:** R-21, the rider's phone number for the pickup call. R-22, the link with electronic payment. R-23, tracking devices from licensed providers. R-24, the law on online communication and cybercrime.
- **Questions, all for the authority:** Q-65, a launch with cash only. Q-66, a template or an order for the technical file. Q-67, the body and the time of the security tests.

## 7. Before a submission

**The company supplies:**

- Identity: trade name, commercial register, address, contact, name and logo of the app.
- Contracts: hosting provider with its data center and license, SMS provider, and the list of third parties that receive user data.
- Service: governorate and service area, and the proposed fares with their basis.
- People: technical staff with qualification and experience, the data-protection officer, and the statement of its lawyer.

**To be decided:**

| Decision | Questions | Who |
| --- | --- | --- |
| Place of the servers and of the backups | Q-17, Q-23 | Authority, company |
| Tracking devices, or the driver's phone | Q-18 | Authority |
| Update approval for server changes, notification permission, format of reports and of the read access | Q-19, Q-20, Q-21 | Authority |
| Cash-only launch, template of the file, security tests | Q-65, Q-66, Q-67 | Authority |
| SMS providers, payment gateway, currency, prices by zone or time, iOS, ways to publish, dispatch mode | Q-22, Q-24, Q-05, Q-06, Q-14, Q-16, Q-27 | Company |
| Phone numbers during a trip, trip code, texts of the policy, terms and guide | Q-36, Q-32, Q-44 | Company |
| Retention of data and of backups | Q-38 | Team |

**Not met by the design:** caching in text fields (row 13), which the design does not cover; the cost report, because the system has no cost data; the data-protection officer, which is an appointment by the company; the tracking devices, if the authority insists on them.

## 8. Conflicts and errors found

| Where | What | How it was settled |
| --- | --- | --- |
| C-10, N-19, Q-38 | C-10 says that the retention of backups is in the non-functional file. No retention of backups is there, and no question names it | Marked as pending under Q-38. The owner of N-19 must add a value |
| R-04, F-12 | Nobody asks if anonymising a deleted account satisfies the duty to keep subscriber data. Older backups would still hold the identity | Marked as pending under Q-38 |
| Annex 1 item 7, C-05 | The item asks for a unique trip identifier. The code of the design is unique only among open trips | Row 7 is pending (Q-32) |
| Annex 1 item 4, C-06 | "At every update" may mean every version of the app. The design asks again only for a new version of the documents | Row 4 is pending, and says what the design does |
| BUILD-PLAN and N-27, PLAN-02 and Q-67 | The internal penetration test comes "before the license file is submitted" in the first two, before gate G1 in the others | PLAN-02 was followed. The owner of N-27 must align it |
| BUILD-PLAN | The server language is not named, only the frameworks. The licenses of most open-source parts are not in the design documents | File 04 names only what the documents name |
| PLAN-02, steps P-3, P-10 and P-12 | K-17 asks for this report before the step that writes it. The change of K-10 belongs to P-3 | A draft was committed in P-10. K-10 was committed with the checker in P-4 |

The planning files and the prompts were not changed.

## 9. Independent cross-check

One reviewer with a fresh context read all eleven files and changed nothing. It found 1 high, 16 medium and about 30 low findings. Point 10 passed, and no number was wrong. The most important corrections, in commit `2f8fa9b`:

- The cover said that the building of the system is "not complete". It now says that it has not started.
- Rows 8 and 19 of the table were «مصمَّم», but rest on open questions (Q-36, Q-21). They are «قرار معلّق» now. Row 13 covers half of its requirement, and is «غير ملبّى» now.
- Row 5 did not say that the driver app has notifications of its own and an exemption from battery saving.
- The push service is named as a service of Google whose availability in Syria is not confirmed.
- Proposed rules without the word «مقترح», the deadline of three months in rows 19 and 21, and the relation of a trip to its rating were corrected.

Not changed, with the reason:

| Finding | Reason |
| --- | --- |
| The banner says «بناؤه لم يكتمل بعد», although nothing is built | PLAN-02 section 5.1 fixes the text, and K-18 checks it. The cover says it exactly |
| The internal security test comes earlier in BUILD-PLAN and N-27 | Section 8. It is in the README checklist |
| No question asks about the lifetime of backups or about anonymising a deleted account | PLAN-02 names three new questions, and these are not among them. Added after this report, on the owner's word: Q-68 (team) and Q-69 (authority) |
| «بيانات الحركة» in row 18 may mean data traffic. Then the 90 days of the technical logs are too short | No source settles it. The row says how the file reads the term, and the company is told to ask |
| The relation of a trip to its payments allows several | F-09 asks for one *confirmed* payment. The text says so |
| Rows 6 and 7 show the SMS provider only as a blank | The provider is a fact of the company. Files 02 and 07 carry the open decision |
| The database diagram leaves out `Device` and `OtpCode` | It shows the main entities. The table of the file has both |

The corrections were checked by the checker and by the author, and not by a second reviewer.

## 10. Readiness for PLAN-03, and timing

- Ready. No open question of this plan blocks the repository and CI. PLAN-04 needs Q-34 and Q-35, as before.
- Start 2026-12-22 19:13, end 19:40. Waiting for the owner: none.
