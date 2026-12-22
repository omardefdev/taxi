# PLAN-06 agent prompt — Identity: staff and roles

You are the implementation agent for **PLAN-06** of the taxi system. Execute this prompt completely in this session.

This plan builds the staff side of the system: accounts, roles and permissions, the sign-in of the panel with a second step, and the audit log. It builds five plain pages and no other part of the panel.

## 1. Situation

- `main` equals `origin/main` at `19b1007`, the merge of PLAN-05, in the private GitHub repository `omardefdev/taxi`. The host does not protect `main`, so the merge flow holds by discipline.
- Riders and drivers sign in with a code, and every path under `/api/v1` knows its caller. Nothing exists for staff: no account, no page, and nothing that checks a path under `/admin`.
- `docs/dev/README.md` §6 and §7 say how to start the server and how to add a table, an event, an error code, a setting and a path. Follow them.
- The owner leads the development team and speaks Arabic. Your final reply is in Arabic. The pages of the panel are in Arabic and English. Everything else in the repository is in English.

## 2. Read first, in this order

1. `docs/plans/PLAN-06-identity-staff-roles.md`: what this plan fixes (§3), the deliverables (§4), the acceptance criteria (§5), the scope (§6), your own choices (§7).
2. `docs/dev/README.md` and `reports/plan05-final-report.md`.
3. `docs/spec/features/F-17-staff-roles.md` and `docs/spec/capabilities/C-14-audit-log.md`.
4. `docs/spec/capabilities/C-11-security-controls.md`, `C-01-arabic-first-ui.md`, and BR-8 of `C-12-remote-config.md`.
5. `docs/spec/04-roles-permissions.md`, the three `cfg.auth.staff_` rows of `06-settings.md`, the screen S-A-01 in `08-screens.md`, R-11 and R-20 in `10-compliance.md`, and `Q-39`.
6. D-008, D-064, D-065 and the decisions of PLAN-05 in `docs/DECISIONS.md`.
7. `docs/reference/BUILD-PLAN.md`: «لوحة الإدارة بـASP.NET Core MVC» and «الأمان والامتثال لشروط الترخيص».
8. The code of the modules `Identity` and `Admin`, `src/Taxi.Shared`, the outbox and the inbox of `src/Taxi.Persistence`, and the request pipeline of `Taxi.Host`.

**Precedence:** this prompt and PLAN-06, then the decisions of the owner, then the specification, then BUILD-PLAN, then ROADMAP. When you settle a conflict this way, write it in the final report.

**Read-only:** BUILD-PLAN, ROADMAP, the plan and prompt files of PLAN-01 to PLAN-06, and everything under `docs/client/` and `docs/licensing/`.

## 3. Standing rules

1. **One plan at a time.** PLAN-06 §6 lists what waits for later plans. The pages are the five of PLAN-06 §3.5, with one plain layout. The new tables are in the schemas `identity` and `support`.
2. **Original work.** Nothing is taken from the reference product.
3. **No effort and no prices** in any file.
4. **Status.** Your decisions are `Proposed (PLAN-06)`. You never mark an item approved, and you never sign for anyone. The owner's decisions keep the words and the status that he gave them.
5. **Names.** Permissions, setting keys, error codes and event names come from the specification. The Arabic words of the pages come from PLAN-06 §3.5 and the glossary. Do not coin a second name for a thing that has one.
6. **Security comes before convenience.** The hash of the password and the arithmetic of the second step come from ASP.NET Core Identity. Invent no cryptography. A password, a secret of the second step, a recovery code, a setup link and a cookie are never written to a log, an event, an audit entry or a table, except as PLAN-06 §3.10 allows. Secrets are compared in constant time and created with a cryptographic random source. No test, no setting and no environment switches a check off.
7. **Real tests, with a clock of their own.** No test without an assertion. A test that depends on time moves the clock of the host and never waits for real minutes. Every new rule and every check that compares the code with a file is seen to fail once, in a scratch copy outside the repository.
8. **Two cultures, two languages.** The server tests pass under `ar-SA` and `en-US`. Every text of a page exists in Arabic and in English, and a page in Arabic runs from right to left.
9. **Borders.** Work inside ARCH-1 to ARCH-10. PLAN-06 §3.6 names the only changes: ARCH-11 and ARCH-12 are new, and ARCH-4 may count the classes that the compiler writes for views as `Api`. A module calls another one only through an interface or an event of `Taxi.Shared`. No test page, test table or test setting is compiled into a source project: the tests bring their own.
10. **Files and platforms.** The owner works on Windows and on Linux, and CI runs on Linux. Every file is UTF-8 without a byte-order mark, with LF line endings. Automation is Python with the standard library. Create and change files with your file tools.
11. **Secrets of the repository.** Never write a token, a password, a key or a fingerprint into a file, a commit message, the progress log or a report. The keys of `Development` are created outside the repository. The only credentials in the repository stay those of the local development database.
12. **Network.** The package registries of .NET and Dart, the registry of the container image, and GitHub. Nothing else. A page of the panel loads nothing from another site. Install no tool on the owner's computer without his word.
13. **Git.** Work on the branch `plan-06-staff`, created from the newest `origin/main`. Commit after every step with the message `plan-06: P-n <what>`. Nothing reaches `main` except through a request with green checks. Never force-push, and never rewrite history that was pushed. If a secret was pushed, stop and tell the owner.
14. **Build-phase form.** Short reports. The proof is the pipeline on the owner's computer and the green CI run. Do not weaken a rule, a warning or a check to get there.

## 4. Questions and stops

Do not stop to ask the owner about design. Decide inside PLAN-06 §3 and §7, and record the decision.

Stop only for one of these, and say why in one Arabic sentence:

- an input file is missing, or `git`, Python, the .NET SDK, Flutter or `gh` is missing, or `gh` is not signed in;
- Docker does not run, or the database image is not there and cannot be pulled. Give the exact message;
- the owner answered `Q-39` with another kind of second step than an authenticator app. Other numbers are no reason to stop: use his;
- `main` is not equal to `origin/main`, or its last run is red and P-0 could not repair it;
- the working tree has changes or untracked files other than those that P-0 allows. List them. They may be the owner's work.

## 5. Steps

| Step | What | Output |
| --- | --- | --- |
| P-0 | Preflight, the owner's decisions, resume | `reports/plan06-progress.md` |
| P-1 | Branch and input commit | the two input files, unmodified |
| P-2 | Contracts in `Taxi.Shared` | permissions, the staff caller, the interfaces of the pages and of the audit log |
| P-3 | Audit log | the record and its event, the table of `support`, the refusal of the database, the reading |
| P-4 | Roles and accounts | data and rules in `Identity`, the initial roles, the three settings |
| P-5 | Keys of the panel | storage, the key of the configuration, its change |
| P-6 | Sign-in | password, second step, lock, setup link, reset |
| P-7 | Base of the panel | pages in `Admin`, layout, two languages, headers, error pages |
| P-8 | Session and permissions | the session on the server, the check of the permission, ARCH-11 and ARCH-12 |
| P-9 | The five pages | PLAN-06 §3.5 |
| P-10 | Command, settings, entries | `add-staff`, the entry of a changed setting, every entry of PLAN-06 §3.7 |
| P-11 | Search for leaks | AC-06-l |
| P-12 | Files, guide, specification, decisions, questions | the documents of PLAN-06 §4 |
| P-13 | Pipeline, request and green checks | every job green |
| P-14 | Final report and merge | `reports/plan06-final-report.md`, the merge on the host |

### P-0 Preflight, the owner's decisions, resume

1. If `reports/plan06-progress.md` exists, read it and continue from the first step that is not done.
2. Find the Python 3 command, as the guide says. Wherever this prompt writes `python`, use it.
3. `git fetch origin`. Then look for decisions of the owner.
   - If no branch `owner-decisions-before-plan-06` exists, go on. The plan builds on the default of `Q-39`.
   - If it exists and is not merged, with changes, committed or not, only in files under `docs/`: this is the owner's finished text. Run the checker, which must pass with 24 of 24. Commit what is not committed as `docs: decisions of the owner before PLAN-06`. Push the branch if it is not pushed, and open a request unless one is open. Wait for green checks, merge it, then `git switch main` and `git pull --ff-only`. You carry his text through the merge flow: change none of its words.
   - If his text gives `Q-39` other numbers, use his numbers wherever PLAN-06 names the default, and write the difference into the progress log.
4. `git switch main` and `git pull --ff-only`. Check that `main` equals `origin/main`, that `19b1007` is its ancestor, and that `git status` shows only the two input files of this plan.
5. With `gh`, look at the last run on `main`. Wait if it is still running. It must be green in every job, with `apk`. If a job is red and the cause is plain, repair it first through a small request of its own, `fix-main-<what>`. Otherwise stop.
6. Check that Docker runs and that the pinned database image is there.
7. Run `python tools/ci.py all`. It must pass before you change anything.
8. Create `reports/plan06-progress.md` with the start time, what you found for AC-06-a, and one line per step. Update it after every step.

### P-1 Branch and input commit

1. `git switch -c plan-06-staff`.
2. Commit `docs/plans/PLAN-06-identity-staff-roles.md` and this prompt, unmodified, as the first commit: `docs: add PLAN-06 plan and prompt`. Record its hash for AC-06-b.

### P-2 Contracts in `Taxi.Shared`

- The 60 permissions as constants, grouped by module, with the test that compares them with `04-roles-permissions.md` in both directions. See it fail once.
- The staff member in the request context: the account, the user name, the permissions. Add the network address of the request, if the context does not give it yet.
- The interfaces that the pages of `Admin` call and `Identity` implements: the sign-in with its two steps, the setup, the sign-out, and the accounts and roles that PLAN-34 will manage. Each one names its actor: a staff member or the system.
- The interface that records an audit entry, and the one that reads the log.
- A type that carries a password, a code or a link is a class and no record, as the guide says.

### P-3 Audit log

Build PLAN-06 §3.7.

1. The interface of P-2 stores a record with the change, as an event of the module that changes. Choose the name, the form and the order of the event (PLAN-06 §7 item 9). Choose a form of the values that lets a later plan mark a field as a phone number, because C-14 BR-7 masks them for some readers.
2. A record is checked when it is made: its fields and its size. A record that the log could not hold is refused there, so its change is not saved.
3. The module `Support` gets its context, the table of the log and the inbox, and the handler that writes an entry once. The time of an entry is the time of the change, not the time of the handler.
4. The database refuses an update, a deletion and an emptying of the log, also from the role `taxi_app`. Test it with that role, not with an administrator.
5. The reading service with its filters and its permission.
6. Test the first sentence of AC-06-k. Of AC-06-j, test that a change whose record cannot be stored is not saved, that an entry has the time of its change, and the reading service. Until P-8 a test names the actor itself.

### P-4 Roles and accounts

Build PLAN-06 §3.1, §3.2 and §3.8 in the module `Identity`.

1. The entities in `Domain`, with the rules that need no database: the form of a user name, what `Auditor` may hold, that `SystemAdmin` does not change.
2. The tables in the context of `identity`, and the migration. The five initial roles are created once, with the marks of the table and their names in both languages. A test compares a new database with `04-roles-permissions.md`.
3. The services for accounts and roles, with every rule of PLAN-06 §3.1 and §3.2. Each change records its audit entry. A change takes effect at the next request of the staff member.
4. Declare the three settings with their limits, and add the limits to `06-settings.md`.
5. Test what AC-06-c and AC-06-d ask for.

### P-5 Keys of the panel

Build the last point of PLAN-06 §3.4.

1. Choose how the keys of the panel are stored, encrypted and shared, and the form of the key of the configuration (PLAN-06 §7 item 6). Prefer what the framework offers to code of your own.
2. In `Development` the key of the configuration is created at the first start, in the folder of the user and outside the repository, like the signing key of PLAN-05. Outside `Development` the host does not start without it.
3. Nothing of staff may depend on the signing key of PLAN-05 in a way that its change, done as the guide says, would break.
4. Write the section of the guide about the keys of the panel now, with the steps of a change. Then test, by following those steps, what AC-06-m says about a restart, about the rows of the database and about the change of each key, with a value that the keys protect. P-6 and P-8 repeat it with the second step, a recovery code and the cookie.

### P-6 Sign-in

Build PLAN-06 §3.3.

1. Before you build, find out for the version of the library in use: whether it takes its time from `TimeProvider` for the lock and for the code of the second step, and how its own stores keep the secret of the second step and the recovery codes. Write what you found into the progress log. It decides PLAN-06 §7 items 1 and 2.
2. ASP.NET Core Identity over the tables of this system. The entities of `Domain` stay free of its types, as ARCH-5 asks.
3. The password rules, with the list of common passwords (PLAN-06 §7 item 4).
4. The second step with the authenticator app and ten recovery codes, stored as PLAN-06 §3.10 says.
5. The lock, with the values of the settings at the moment of the attempt (PLAN-06 §7 item 3). A wrong code of the second step and a wrong recovery code count.
6. An unknown user name takes the same work as a known one: the password is still checked against a fixed hash.
7. The setup link, the setup with its two parts, and the two resets. A reset ends the sessions of the account once P-8 has built them.
8. Every step of the sign-in records its audit entry. A failed sign-in with an unknown user name stores no typed text.
9. Test what AC-06-e and AC-06-f ask for, at the level of the services, and the rest of AC-06-k. Repeat the test of P-5 with the second step and a recovery code. The pages follow in P-9.

### P-7 Base of the panel

Build the common parts of PLAN-06 §3.5 and the headers of §3.6.

1. Pages and views in the module `Admin` (PLAN-06 §7 item 8). The host serves them under `/admin`, and nothing of them enters `api/openapi.v1.json`. BUILD-PLAN names areas that follow the modules.
2. One plain layout, from right to left in Arabic. The texts of both languages with the words of PLAN-06 §3.5, and the language switch (PLAN-06 §7 item 11). A missing text fails the stage `server`: see it fail once.
3. The headers of PLAN-06 §3.6 on every answer of the panel.
4. The error pages of the panel for a missing page and for an unexpected failure, in both languages, with the `traceId` and nothing of the inside. A path under `/api/v1` still answers with the problem document.
5. If ARCH-4 fails on the classes that the compiler writes for the views, change it as PLAN-06 §3.6 says and no further.

### P-8 Session and permissions

Build PLAN-06 §3.4 and §3.6.

1. The session, kept on the server (PLAN-06 §7 item 7), and its cookie (PLAN-06 §7 item 10). It ends after the idle time of the setting, and every request before that keeps it open.
2. It ends at the next request after a disabled account, a changed password or a reset second step. A sign-out ends it on the server.
3. The staff member in the request context. The check of the permission on every request, the page for a refused access with its audit entry, and the way to the sign-in for a request without a session, which leaves no entry.
4. ARCH-11 and ARCH-12 as tests (AC-06-i). Prove each with one violation at a time in a scratch copy: a page without a permission, an action without a method, a `POST` whose check is switched off.
5. Test what AC-06-g and AC-06-h ask for, and the cookie of AC-06-m with two hosts on one database, also after the change of a key. The tests bring pages of their own, and they speak to the host as a browser does.

### P-9 The five pages

Build the pages of PLAN-06 §3.5 on the services of P-6 and the session of P-8.

- **Sign-in:** a wrong first step gets the general message at once. A right one leads to the second step, and no page opens before that is right. After an ended session the page says so.
- **Setup:** no `GET` shows a secret. After the first form, the page shows the secret of the second step as a picture and as text (PLAN-06 §7 item 5), asks for one code to prove that the app works, and then shows the recovery codes once. After that the link is dead.
- **Fields:** the sensitive fields have the properties of PLAN-06 §3.5. A code may be typed with Arabic-Indic digits.
- **Sign-out** is a form with a `POST`. `/admin` names the staff member and the roles.
- Test the pages through the host, as a browser would use them: the forms, the token, the cookie, the redirects. Test what AC-06-n asks for, and AC-06-e and AC-06-f once more through the pages.
- The cookie asks for TLS in `Development` too, and browsers accept such a cookie on `http://localhost`. Say in the guide which address to open. If you could not try the sign-in in a real browser, say so in the final reply, so that the owner tries it first.

### P-10 Command, settings, entries

1. `Taxi.Host add-staff`, as PLAN-06 §3.9 says (PLAN-06 §7 item 12). Test AC-06-o from an empty database to the first page after the sign-in.
2. The service that changes a setting records the entry itself, with the staff member of the request context or the system, and asks for `perm.admin.setting.manage` when a staff member calls it. `admin.setting.changed.v1` stays as it is. Correct the comment of `SettingChanged`, which says that the log is written from the event.
3. Go through the list of PLAN-06 §3.7 and see that every kind of entry is written, with its fields and without a secret. Test the rest of AC-06-j.

### P-11 Search for leaks

Write the tests of AC-06-l. Run the full life of an account: the command, the setup, a wrong and a right sign-in, the password typed once into the field of the user name, a recovery code, a reset of the second step, a changed role, a sign-out. Then search every captured log line, every stored event, every audit entry and every row of the tables of `identity` and `support` for the password, the secret of the second step, the recovery codes, the setup link and the value of the cookie. See the search fail once with a planted value.

### P-12 Files, guide, specification, decisions, questions

1. Write `db/identity.sql`, `db/support.sql` and `db/admin.sql` again with the tools, and check `api/openapi.v1.json` (AC-06-p).
2. **`docs/dev/README.md`:** how to add a page of the panel with its permission and its texts; how to record an audit entry with a change; the first administrator with `add-staff`, and how to try the sign-in in `Development`; the keys of the panel. Update the map and the table of rules.
3. **`docs/spec/01-glossary.md`, `02-conventions.md` and `06-settings.md`:** the words of PLAN-06 §3.5, the rules of the pages of the panel, and the limits of the three settings. Check that nothing else changed in them.
4. **`docs/DECISIONS.md`:** every choice of PLAN-06 §7; the pages in `Admin`; the audit record as an event of the module that changes, as the form of C-14 BR-2; `SystemAdmin` as a role that does not change; the lock without a message of its own; ARCH-11 and ARCH-12, and ARCH-4 if it changed.
5. **`docs/spec/11-open-questions.md`:** the questions this plan raises, with the owner `Team`. At least these:
   - the longest life of a session of staff, however active it is, before PLAN-31;
   - whether a staff member changes the own password and makes new recovery codes on a page, before PLAN-34;
   - a database role for the migrations apart from the role of the running server, so that the server cannot remove the refusal of PLAN-06 §3.7, before PLAN-41;
   - who keeps the key of the configuration of the panel in production, beside `Q-75`, before PLAN-42;
   - only if you found it so: that the library accepts a code of the second step more than once inside its time window, before PLAN-41.

   Do not close `Q-39`: only the owner does. Update the overview tables, the counts, and the pending table of the register.
6. Run the checker: 24 of 24 (AC-06-q).

### P-13 Pipeline, request and green checks

1. Run `python tools/ci.py all` on this computer until it passes. Write the time of the stage `server` into the progress log, beside the 54 seconds before this plan.
2. Push the branch if it is not pushed, and open a request to `main` unless one is open, with a short description in English: what the plan adds, and how to verify it.
3. Wait for the checks inside this session. When a job fails, read only the failing part of its log, fix the cause, push, and wait again, until `spec`, `server`, `apps` and `secrets` are all green (AC-06-r).

### P-14 Final report and merge

1. Write `reports/plan06-final-report.md`, at most 150 lines:
   - a summary of five lines;
   - what exists: tables, pages, permissions, roles, settings, events, tests by kind;
   - the table AC-06-a … AC-06-s with Pass or Fail and its evidence;
   - the links to the request and to the runs, and the state of each job;
   - your choices of PLAN-06 §7, each in one line, with their numbers;
   - where you left PLAN-06 §3, and why;
   - what the search of AC-06-l covered, and what it found;
   - what a later plan must know: how PLAN-31 replaces the layout and the page `/admin`; how PLAN-33 and PLAN-34 add a page with a permission and an audit entry; what PLAN-13 must provide: the key of the configuration, the network address behind a reverse proxy, a limit of sign-in attempts per address, and a reverse proxy that keeps the address of a setup link out of its log;
   - readiness for PLAN-07, PLAN-08, PLAN-09, PLAN-10 and PLAN-11, with the questions that come before each;
   - timing: start, end, time spent waiting for the owner, and the CI minutes used.
2. Commit and push. Wait until the checks of this last commit are green.
3. Merge the request on the host with a merge commit. Then `git switch main` and `git pull --ff-only`.
4. Wait for the run on `main`, with the `apk` job. If it fails, fix it through a second small request, and say so in the report.
5. Check that local `main` equals `origin/main` and that the working tree is clean (AC-06-s).

## 6. Done means

- AC-06-a … AC-06-s of PLAN-06 §5 all pass, each with its evidence in the final report.
- `python tools/ci.py all` passes on the owner's computer, and every CI job is green on the request and on `main`.
- The read-only files of §2 are unchanged: `git diff` of them against the commit of P-1 is empty.
- The panel has the five pages of PLAN-06 §3.5 and no other one. The new tables are in `identity` and `support`.
- Nothing was pushed to `main` directly, and nothing was force-pushed.

## 7. Final reply

Reply to the owner in Arabic, in this shape and no longer:

```
المطلوب منك أنت فقط: <سطر واحد>

- ما أُنجز: <الجداول والصفحات والاختبارات في سطرين>
- الفحوص: <رابط طلب الدمج، وحالة كل مهمة>
- قرارات اتخذتها: <أهم ثلاثة>
- أين خالفت الخطة ولماذا: <أو «لم أخالفها»>
- كيف تدخل اللوحة على حاسوبك: <ثلاث خطوات: add-staff، رابط الإعداد مع تطبيق المصادقة، الدخول بالخطوتين>
- جاهزية الخطط التالية: <PLAN-07 إلى PLAN-11، والأسئلة التي تسبق كلاً منها>
- التقرير النهائي: reports/plan06-final-report.md
```
