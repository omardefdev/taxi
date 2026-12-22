# PLAN-01 agent prompt — Specification and detailed parity matrix

You are the implementation agent for **PLAN-01** of the taxi system: a rider app, a driver app and an admin panel for a local taxi company. Execute this prompt completely in this session.

This plan produces documents and one checker script. It produces **no application code**.

## 1. Situation

- This is a new project. The folder holds only planning documents under `docs/`. There is no solution, no CI and no remote repository yet: PLAN-03 creates them.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. Repository documents are in English, except the Arabic parts that the steps name.
- The planning documents are dated 2026-12-19. This prompt was written on 2026-12-22.

## 2. Read first, in this order

1. `docs/plans/PLAN-01-spec-and-parity-matrix.md`: the scope, the fixed identifier tables (§3), the deliverables (§4), the acceptance criteria (§5), and the open items to settle (§7).
2. `docs/reference/BUILD-PLAN.md` (Arabic): the build plan. Read all of it.
3. `docs/plans/ROADMAP.md` (Arabic): the 74 plans.

**Precedence:** this prompt and the fixed tables of PLAN-01, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**The four input files are read-only.** They are the three above and this prompt. Never edit them. If one is wrong, say so in the final report.

## 3. Standing rules

These rules hold in every plan of this project.

1. **One plan at a time.** Do not start PLAN-02 or PLAN-03, and do not write application code, a solution, CI or containers.
2. **Original work.** The system matches the reference product (Ridy) in function only. The parity basis is the matrix in BUILD-PLAN, and nothing more is required.
   - You may open the product's public item page, whose address is in the sources of BUILD-PLAN, to understand what a matrix row means.
   - You must not obtain, open or use its source code, a purchased, leaked or "nulled" copy, or decompiled apps.
   - You must not copy its text, its screenshots or its screen layouts. Write every behaviour in your own words, for this company.
   - Under `docs/spec`, the product's name appears only in `00-overview.md` and `03-parity-matrix.md`.
3. **Documents for the company.** Files under `docs/client/` never mention the reference product, the telecom authority or licensing, effort, or prices. The owner raises the licensing topics with the company in person.
4. **No effort, prices or dates** in any file you create.
5. **Status.** Everything you write is `Proposed`. You never mark an item approved, and you never sign for anyone.
6. **Terms.** Use the Arabic terms exactly as BUILD-PLAN and ROADMAP write them, for example «رمز الرحلة», «تسليم النقد», «الإسناد», «التعميم». Do not coin a synonym where a term exists.
7. **Git.** Work on the branch `plan-01-spec`. Commit after every step with the message `plan-01: P-n <what>`. Merge into `main` only in the last step. There is no remote: do not create one and do not push.
8. **Nothing outside this folder.** Do not install software, create accounts, or contact anyone.
9. **Build-phase form.** Keep the ceremony light: short reports, and evidence is the checker's output and file paths.
10. **Files and platforms.** The owner works on Windows and on Linux, so nothing you write may depend on one of them. Write every file as UTF-8 without a byte-order mark, with LF line endings. Create and change files with your file tools, not with shell redirection: on Windows PowerShell, redirection can change the encoding.

## 4. Questions and stops

Do not stop to ask the owner about scope or business rules. Where BUILD-PLAN is silent, design the behaviour for this company, mark the rule `[proposed]`, and record a question with your proposed default in `11-open-questions.md`. Then continue.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing;
- `git` or Python 3.8 or later is missing;
- git has no `user.name` or `user.email`. Do not invent an identity;
- the folder already holds source code or build files. This prompt is for a new project.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight and resume | `reports/plan01-progress.md` |
| P-1 | Seed commit and branch | the four input files committed unmodified |
| P-2 | Foundations | `docs/README.md`, `00-overview.md`, `01-glossary.md`, `02-conventions.md`, `_template.md` |
| P-3 | Checker, first version | `tools/spec_check.py` |
| P-4 | Cross-cutting specs | `04-roles-permissions.md`, `05-trip-lifecycle.md`, `06-settings.md`, `07-notifications.md` |
| P-5 | Feature specs | 35 files in `docs/spec/features/` |
| P-6 | Capability specs | 16 files in `docs/spec/capabilities/` |
| P-7 | Non-functional and compliance | `09-non-functional.md`, `10-compliance.md` |
| P-8 | Screens | `08-screens.md` |
| P-9 | Matrix | `03-parity-matrix.md` |
| P-10 | Questions and decisions | `11-open-questions.md`, `docs/DECISIONS.md` |
| P-11 | Arabic feature list | `docs/client/feature-list.ar.md` |
| P-12 | Checker green | `python tools/spec_check.py` exits 0 |
| P-13 | Independent cross-check | findings fixed or listed |
| P-14 | Final report and merge | `reports/plan01-final-report.md`, merge into `main` |

All paths that start with a number are under `docs/spec/`.

### P-0 Preflight and resume

1. If `reports/plan01-progress.md` exists, read it and continue from the first step that is not done. Do not redo finished steps.
2. Check the stop conditions of §4. If the folder is not a git repository, run `git init -b main`.
3. Find the Python 3 command of this machine. Try `python3 --version`, then `python --version`, then `py -3 --version`, and take the first one that prints version 3.8 or later. On Windows, `python3` can be a store shortcut that prints no version: skip it. Wherever this prompt writes `python`, use the command you found.
4. Record the toolchain you find, and install nothing: the operating system, `git`, the Python command, `dotnet --list-sdks`, `flutter --version`, `docker --version`, `docker compose version`, `node --version`, `java -version`. A missing tool is not an error here: write "not found".
5. Create `reports/plan01-progress.md` with the start time, the Python command, and one line per step: step, status, commit, note. Update it after every step.

### P-1 Seed commit and branch

1. If `.gitattributes` is missing, create it with the single line `* text=auto eol=lf`, so that the files keep the same bytes on Windows and Linux.
2. Commit `.gitattributes` and the four input files in one commit on `main`: `docs: seed planning documents`. The input files go in unmodified. In a new repository it is the first commit. Record its hash.
3. `git switch -c plan-01-spec`.

### P-2 Foundations

Write the files that everything else cites. PLAN-01 §4 says what each must contain.

- **`01-glossary.md`.** Give every trip state, role and dispatch mode an English identifier, to be used in code later, and its Arabic term. There are ten trip states: the seven of the successful path, the scheduled entry of release 3, and the two exits. There are five initial roles and three dispatch modes.
- **`02-conventions.md`.** Stay inside the decisions of BUILD-PLAN: REST with JSON described by OpenAPI, three SignalR hubs with REST polling as the fallback, the outbox, UUID v7, UTC timestamps shown in Damascus time, amounts as decimals with a currency code and never floats, phone numbers in E.164, WGS84 coordinates. Decide and write down what BUILD-PLAN leaves open: path prefix and versioning, JSON casing, the error model with stable machine codes, localization of messages, idempotency keys for the requests that must not repeat (trip request, offer acceptance, payment), optimistic concurrency, pagination, rate-limit responses, the forced-update response for an app below the minimum version, hub event naming and the event envelope, domain-event naming, masking of phone numbers and names in logs. Fix the three key syntaxes that the checker reads: `cfg.<area>.<name>`, `perm.<module>.<resource>.<action>`, `ntf.<event>`.
- **`_template.md`.** Use the template in §6.

Every new convention is a proposed decision. P-10 registers it.

### P-3 Checker, first version

Write `tools/spec_check.py` now, with the checks of §7. Use Python 3 and the standard library only. It will fail until P-11. Run it after each step and use its failures as your list of what is left.

The checker must run unchanged on Windows and Linux: open every file with `encoding='utf-8'`, build paths with `pathlib`, and make its own output UTF-8 with `sys.stdout.reconfigure(encoding='utf-8')`, because a Windows console does not print Arabic by default.

### P-4 Cross-cutting specs

Only you edit files `01` to `07`. Specs cite them and never restate them.

- **`04-roles-permissions.md`.** The five initial roles of BUILD-PLAN; the record-level rules (a rider sees only their own trips; a driver sees the rider's number only during the trip); the permission list; the role-by-permission matrix.
- **`05-trip-lifecycle.md`.** The ten states and T-01 … T-09, in the order of the transition table in BUILD-PLAN. For each transition: trigger, actor, guard, effects, event. Then the cancellation rules of PLAN-01 §7 item 2: who may cancel in each state, the reasons, and your proposed default on fees. Then the timeouts. Mark what belongs to release 3. Do not change a transition of BUILD-PLAN. If one looks wrong, keep it and report it.
- **`06-settings.md`.** Every configurable value, with every default that BUILD-PLAN states: dispatch (2 km, 15 seconds, 5 drivers, 3 minutes, two widenings of the radius), location (every 5 seconds in a trip and every 15 to 30 seconds outside it, presence key of 60 seconds, accuracy better than 50 metres), verification code (6 digits, 2 minutes, 5 attempts, 3 messages per number in 10 minutes), sessions (access token of 15 minutes), admin live map (every 5 seconds), compaction of location pings after 30 days.
- **`07-notifications.md`.** One row per event and recipient. Channels follow BUILD-PLAN: the realtime channel first, then push, then SMS. By default SMS is used only for the verification code and the trip code, because every SMS has a cost. Draft each text in Arabic and English.

### P-5 Feature specs

Write the 35 specs with the IDs, slugs, releases, surfaces and plans of PLAN-01 §3.1.

- **Source of behaviour.** Where BUILD-PLAN speaks, follow it: trip lifecycle, dispatch steps and defaults, location path, verification-code rules, data model, app and admin sections. Where it is silent, design the behaviour for this company: employee drivers, cash first, no official tariff, Arabic first.
- **Bundled rows.** When a matrix row holds several capabilities, number them in the summary (`F-26.1`, `F-26.2`, `F-26.3`) and tag each rule and acceptance criterion with its number.
- **Acceptance criteria.** At least 4 per spec and at least 3 per numbered sub-capability. Each one is Given / When / Then, tests one behaviour, and uses concrete values taken from `06-settings.md`. Cover the main flow, one failure or alternate flow, one authorization or ownership rule and, where it applies, one limit or one language case. An acceptance criterion must be checkable by an automated test or a scripted manual check.
- **Citations.** Cite transitions as `T-nn`, settings as `cfg.…`, permissions as `perm.…`, notifications as `ntf.…`, questions as `Q-nn`, in backticks. When a spec needs a new setting, permission or notification, add it to its file in `04` to `07`.
- **Interfaces.** Name the endpoints and hub events by the conventions. Schemas belong to the plan that builds the interface.
- **Release boundaries.** A release-1 spec does not depend on a later item. Name later extensions under "Out of scope" with the ID that adds them.
- **Length.** 60 to 150 lines. Rules and criteria, not prose. No code, no JSON, no screen layouts.
- **PLAN-01 §7.** Apply items 3 to 9 in the specs they touch.

You may run up to three sub-agents in parallel in P-5 and P-6, one per release. Give each one PLAN-01 §3, the template, files `01` to `07`, and BUILD-PLAN. A sub-agent writes spec files only. It returns the settings, permissions, notifications, glossary terms and questions it needs as a list, and you add them to files `01` to `07` and `11`. Afterwards, read every spec yourself and make the terms and keys uniform.

### P-6 Capability specs

Write the 16 specs of PLAN-01 §3.2 with the same template and the same standard. In the header, `Parity basis` names the section of BUILD-PLAN that the capability comes from, and you choose `Surfaces`.

### P-7 Non-functional and compliance

- **`09-non-functional.md`.** N-items with a measurable target, how it is verified, and the plan that proves it. Take the targets from BUILD-PLAN: the load test (1,000 drivers with a location every 5 seconds and 50 trip requests per minute for one hour; 95th-percentile response under 300 ms; the offer reaches the first driver within 2 seconds; no location lost), backup and recovery targets, the map coverage tests (100 addresses, 50 routes), background tracking measured in the field trial, the monitored metrics, the security tests, the operations duties (notice before planned downtime, reporting of long outages). Mark the targets that BUILD-PLAN calls proposed. Cite PLAN-42, PLAN-43 and PLAN-44 where they prove an item.
- **`10-compliance.md`.** R-01 … R-20 in the order of the compliance table of BUILD-PLAN. For each: the requirement in Arabic as written and in English, the F, C and N items and the plans that meet it, the evidence expected, and the line "to be confirmed with the authority". The regulation text is from 2021 and was read from a scan. This file is not legal advice: say so at its top.

### P-8 Screens

`08-screens.md`: every screen of the rider app and the driver app and every admin area that BUILD-PLAN names for release 1, plus the screens that the specs of releases 2 and 3 need, the public pages, and the rider web. For each: ID, Arabic and English name, purpose, spec items served, and the states to design. Describe purpose and content, not layout.

### P-9 Matrix

`03-parity-matrix.md`: 35 feature rows and 16 capability rows that agree with the spec headers. After them, from BUILD-PLAN: what the reference product has and this system does not build, and the parcel-delivery ambiguity.

### P-10 Questions and decisions

- **`11-open-questions.md`.** Every `[proposed]` rule that needs a decision, every item of PLAN-01 §7, the five questions for the authority, and the three decisions with a deadline (before PLAN-37, PLAN-42 and PLAN-49). Each question has: why it matters, the proposed default, the owner (`Company`, `Team` or `Authority`), `Needed before: PLAN-NN`, and a status.
- **`docs/DECISIONS.md`.** As `Approved (BUILD-PLAN, 2026-12-19)`: the 17 rows of the technical decisions table and the scope decisions (functional parity in three releases, what is outside parity, what is above it, original work). As `Proposed (PLAN-01)`: the conventions and the defaults you chose. As `Pending`: the open questions, by the plan that needs them.

### P-11 Arabic feature list

`docs/client/feature-list.ar.md` is the document the owner sends to the company for approval. Write it in plain Arabic for a manager, not for an engineer.

1. A short opening: what the system is, and that it arrives in three releases. Name them «الإصدار الأول: التشغيل التجاري», «الإصدار الثاني: الدفع الإلكتروني والتسويق», «الإصدار الثالث: اكتمال الميزات».
2. The 35 features by release. For each: its ID, its Arabic name, and one or two sentences on what the rider, the driver or the supervisor can do.
3. «إضافات خاصة بالشركة»: the capabilities a manager would recognise, such as the Arabic interface, employee-driver accounts, the daily cash handover, the trip code, the complaint tracking page, the price page and the reports. Leave out the purely technical ones.
4. «قرارات مطلوبة من الشركة»: every question whose owner is `Company`, each with its `Q` number, the proposed default and room for the answer. In this section, name a feature by its Arabic name and not by its ID, so that each feature ID appears once in the file.
5. A blank approval block: name, position, date, signature. Leave it blank.

Standing rule 3 applies in full. Use the Arabic terms of the glossary, and promise nothing that the specs do not contain.

### P-12 Checker green

Complete the checker, run `python tools/spec_check.py`, and fix the documents until it exits with 0. Fix the document, not the check. Never weaken a check to make it pass.

### P-13 Independent cross-check

Start one sub-agent with a fresh context. Give it only the repository and this list. It reports findings and edits nothing.

1. Each row of the parity matrix in BUILD-PLAN is fully covered by its spec: nothing in the row's wording is left unspecified.
2. T-01 … T-09 and the state names agree with BUILD-PLAN, and no spec contradicts them.
3. Every default that BUILD-PLAN states is in `06-settings.md` or `09-non-functional.md` with the same value.
4. Every release-1 screen and admin area that BUILD-PLAN names is in `08-screens.md`.
5. Each R row is met by items that really address it.
6. No release-1 spec depends on an item of release 2 or 3.
7. Acceptance criteria are testable: concrete values, one behaviour each.
8. The Arabic feature list is plain, uses the glossary's terms, respects standing rule 3, and promises nothing that the specs lack.
9. No passage reads as copied from a product page.
10. `docs/DECISIONS.md` holds the 17 technical decisions.

Fix what it finds, or list it in the final report with your reason. Then run the checker again.

### P-14 Final report and merge

1. Write `reports/plan01-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - counts: specs, acceptance criteria, settings, permissions, notifications, screens, questions by owner;
   - the table AC-01-a … AC-01-o with Pass or Fail and its evidence;
   - the last output of the checker;
   - conflicts and errors you found in BUILD-PLAN, ROADMAP or PLAN-01, and how you settled each;
   - spec items that no roadmap plan builds, and plans from 01 to 13 that no spec item cites;
   - the cross-check findings you did not fix;
   - readiness for PLAN-02 and PLAN-03: the questions that block each, and the toolchain found in P-0;
   - timing: start, end, and time spent waiting for the owner.
2. Commit. Then `git switch main` and `git merge --no-ff plan-01-spec`. Check that `git status` is clean. Do not push.

## 6. Spec template

Every feature and capability spec has this header and these twelve sections, in this order. No section is empty: where one does not apply, write `None.` and a reason of a few words.

```markdown
# F-05 — Instant trip request, broadcast to drivers

| Field | Value |
| --- | --- |
| ID | F-05 |
| Arabic name | طلب رحلة فورية وتعميمه على السائقين |
| Release | 1 |
| Surfaces | R, D |
| Modules | Trips, Dispatch |
| Plans | 16, 18, 24, 28 |
| Parity basis | Row 5 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary
## 2. Actors and preconditions
## 3. Main flow
## 4. Alternate and failure flows
## 5. Business rules
## 6. Data
## 7. Interfaces
## 8. Permissions
## 9. Settings
## 10. Acceptance criteria
## 11. Out of scope
## 12. Open questions
```

- `Modules` takes its values from the nine modules of BUILD-PLAN: Identity, Catalog, Trips, Dispatch, Tracking, Payments, Messaging, Support, Admin. Do not add a module. For PLAN-01 §7 item 1, propose an owner among the nine and raise a `Team` question.
- A business rule is one testable statement: `**BR-3** [proposed] — …`. Leave out `[proposed]` when the rule comes from BUILD-PLAN.
- An acceptance criterion is one line or one short block: `**F-05/AC-2** — Given …, when …, then …`. For a bundled row, add the sub-capability: `**F-26/AC-4** (F-26.2) — Given …`.
- "Data" names the entities of BUILD-PLAN and the fields a rule depends on.

## 7. The checker

`python tools/spec_check.py` prints one line per check, with PASS or FAIL and the details, and exits with a non-zero code when any check fails. It reads the tables of PLAN-01 §3.1 and §3.2 as the source of truth. PLAN-03 will run it in CI.

| Check | What it verifies |
| --- | --- |
| K-01 | Every file of PLAN-01 §4 exists |
| K-02 | Exactly 35 feature files and 16 capability files, named `<ID>-<slug>.md` with the slugs of PLAN-01 |
| K-03 | Each spec has the header fields and the twelve sections of the template, in order, none empty; `Modules` holds only the nine module names; `Status` is `Proposed` |
| K-04 | In each feature spec, `Release`, `Surfaces` and `Plans` equal PLAN-01 §3.1. In each capability spec, `Release` and `Plans` equal §3.2 |
| K-05 | Acceptance-criterion IDs are unique; each has Given, When and Then; at least 4 per spec and at least 3 per numbered sub-capability |
| K-06 | Every identifier cited under `docs/spec` and `docs/client` resolves to a definition: F, C, R, N, S, T, Q, D, and plan numbers from 01 to 74 |
| K-07 | Release and wave agree: a release-1 item cites at least one plan from 01 to 45, release 2 from 46 to 59, release 3 from 60 to 74 |
| K-08 | Every plan from 14 to 74, except 45, 59 and 74, is cited by at least one F, C or N item |
| K-09 | `03-parity-matrix.md` has 35 and 16 rows that agree with the spec headers; the features per release are 17, 7 and 11 |
| K-10 | `10-compliance.md` has R-01 … R-20, each with at least one F, C or N item that exists and at least one plan |
| K-11 | `05-trip-lifecycle.md` defines ten states and T-01 … T-09; the glossary has an English identifier and an Arabic term for each state, each of the five roles and each of the three dispatch modes |
| K-12 | Each question has an owner (`Company`, `Team` or `Authority`), a proposed default, `Needed before: PLAN-NN` and a status; questions exist with deadlines PLAN-37, PLAN-42 and PLAN-49 |
| K-13 | Every `cfg.`, `perm.` and `ntf.` key cited in a spec is defined in `06`, `04` or `07` |
| K-14 | No placeholder text (`TODO`, `TBD`, `FIXME`, `???`, `lorem`); every relative link resolves; every file under `docs`, `tools` and `reports` is valid UTF-8 without a byte-order mark |
| K-15 | `docs/client/feature-list.ar.md` cites each of F-01 … F-35 exactly once, has the decisions section and the approval block, and contains none of: `Ridy`, `ريدي`, `CodeCanyon`, `الهيئة`, `الناظمة`, `ترخيص`, `$`, `دولار`, `أسبوع-مطوّر` |
| K-16 | Under `docs/spec`, `Ridy` appears only in `00-overview.md` and `03-parity-matrix.md`; no file under `docs/spec` or `docs/client` contains `dev-week`, `أسبوع-مطوّر` or `man-day` |

## 8. Done means

- AC-01-a … AC-01-o of PLAN-01 §5 all pass, each with its evidence in the final report.
- `python tools/spec_check.py` exits with 0 on `main`.
- The four input files are unchanged since the seed commit: `git diff` of them against it is empty.
- `main` holds the merge commit, the working tree is clean, and nothing is pushed.
- No application code, no solution, no CI file exists.

## 9. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد: ما يرسله إلى الشركة وما يجيب عنه بنفسه>

- ما أُنجز: <الأعداد في سطرين>
- نتيجة الفحص: <ناجح أو فاشل، وعدد الفحوص>
- الأسئلة المفتوحة: <عدد> للشركة، <عدد> للفريق، <عدد> للهيئة. أهم خمسة: …
- ملاحظات على خطة البناء وخارطة التنفيذ: <ما وجدته من تعارض أو نقص>
- التقرير النهائي: reports/plan01-final-report.md
```
