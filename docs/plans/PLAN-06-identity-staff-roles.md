# PLAN-06 — Identity: staff and roles

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-04. It starts from `main` after the merge of PLAN-05 (`19b1007`) |
| Unblocks | PLAN-31 (shell of the panel), PLAN-33 and PLAN-34 (pages for drivers, riders, staff, roles and the audit log), and every later page for staff |
| Form | Build-phase (light): code with unit and integration tests. The proof is the pipeline on the owner's computer and a green CI run |
| Written | 2026-12-23 |
| Execution prompt | `docs/plans/execution/PLAN-06-AGENT-PROMPT.md` |

## 1. Goal

A staff member signs in to the panel with a password and a second step, every page asks for a permission, and every action of staff leaves a record that nobody can change.

This plan builds the accounts, the roles, the sign-in pages and the audit log. It builds no other page: the shell of the panel is PLAN-31, and the pages that manage staff, roles and the log are PLAN-34.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/features/F-17-staff-roles.md` | Accounts, roles, the sign-in. Its pages `/admin/staff` and `/admin/roles` wait for PLAN-34 |
| `docs/spec/capabilities/C-14-audit-log.md` | The audit log. Its page `/admin/audit` waits for PLAN-34 |
| `docs/spec/capabilities/C-11-security-controls.md` | BR-4, BR-5, BR-10, and C-11/AC-3 |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `C-12-remote-config.md` | The two languages and the direction of the pages. BR-8 of C-12: a changed setting is in the audit log |
| `docs/spec/04-roles-permissions.md` | The five initial roles, the rules about roles, the 60 permissions |
| `docs/spec/06-settings.md`, `08-screens.md`, `10-compliance.md` | The three `cfg.auth.staff_` settings. The screen S-A-01. R-11 (sensitive fields) and R-20 (an account with the role `Auditor`) |
| `docs/DECISIONS.md` | D-008: the panel is ASP.NET Core MVC with Razor and Identity. D-064 and D-065: events and handlers. The decisions of PLAN-05 |
| `docs/dev/README.md`, `reports/plan05-final-report.md` | The repository as PLAN-05 left it |

**Facts**

- `main` equals `origin/main` at `19b1007`, the merge of PLAN-05. Riders and drivers sign in with a code. The rules of the paths speak only of `/api/v1`, so the panel needs its own check.
- `Q-39` (second step and lock for staff) is open and due before this plan. The plan builds on its proposed default: an authenticator app with recovery codes, a lock after 5 failed attempts for 15 minutes, the end of a session after 30 minutes without action. If the owner records another answer first, his answer wins.
- There is no mail service, so nothing is sent to a staff member. A setup link is shown once and handed over by a person.
- `taxi_app` is the only database role. It runs the server and the migrations, and it owns every table.
- The comment of `SettingChanged` in `Taxi.Shared` says that the audit log is written from that event. §3.7 decides otherwise: there is one way into the log.
- The request log names the template of a route and never the address, so a secret in an address does not reach it.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Staff accounts

- Tables of the schema `identity`, beside riders and drivers. A staff account has a user name, a name, a language, a state and roles.
- The user name has 3 to 32 characters: Latin letters, digits, dot, dash and underscore. It is unique without regard to case, and it never changes.
- The states are `Active` and `Disabled`. An account is never deleted (F-17 BR-9), so the audit log keeps its owner.
- An account is created by staff with `perm.identity.staff.manage`, or by the command of §3.9, through one service of the module. It starts without a password and without a second step, and it cannot sign in before its owner has set both through the setup link.
- Nobody changes the own roles or disables the own account (F-17 BR-6).

### 3.2 Roles and permissions

- The 60 permissions are constants of `Taxi.Shared`. A test compares them with `04-roles-permissions.md`, in both directions.
- A role has a name and a set of these permissions. A staff member can hold several roles, and the rights add up.
- The five initial roles are created once, when the database is first prepared, with exactly the marks of the table and with their names in both languages. A later change of a role in the running system is never overwritten.
- `SystemAdmin` holds every permission, also one that a later plan adds, and it cannot be changed or deleted. The last account that holds it and can sign in cannot be disabled, and cannot lose it. This widens F-17 BR-6, so that no change of a role locks the administration out.
- `Auditor` takes only permissions whose action is `view` or `export`. A role that staff hold cannot be deleted.
- A changed role, a changed account or a disabled account takes effect at the next request of that staff member (F-17 BR-5).

### 3.3 The sign-in of staff

- It uses ASP.NET Core Identity (D-008). The hash of the password and the arithmetic of the code of the second step come from the library. No cryptography is invented here.
- **Password:** 12 to 128 characters, and not in a list of common passwords (F-17 BR-7).
- **Second step:** an authenticator app with a 6-digit code, and 10 recovery codes that each work once (F-17 BR-2). No staff account works without it.
- **Lock:** after `cfg.auth.staff_lockout_attempts` failed attempts in a row, for `cfg.auth.staff_lockout_min`, with the values of the settings at that moment. A wrong password, a wrong code of the second step and a wrong recovery code all count.
- **Wrong sign-in:** one general message, the same for an unknown user name, a wrong password, a disabled account, an account without a finished setup and a locked account. It says that repeated wrong attempts lock an account for a time. The lock has no message of its own, because that would tell that the account exists.
- **Setup link:** created with the account, and again when staff ask for a new one. A link is made only for an account that lacks a part of the sign-in, and a new link ends the one before it. It is shown once, ends after 72 hours, and ends when the setup is complete. Only its hash is stored.
- **Setup:** it asks for both parts of the sign-in. The part that the account has is proved, and the part that it lacks is set. Opening the link changes nothing and shows no secret: the secret of the second step appears only after its owner has sent the first form. So a program that only follows links does no harm.
- **Reset:** staff with `perm.identity.staff.manage` can reset the password or the second step of another account. Either ends the sessions of that account at once, and its owner sets the missing part through a new setup link.
- **Time:** every limit of this plan follows `TimeProvider`: the lock, the 72 hours, and the idle time of §3.4.

### 3.4 The session of the panel

- A cookie that a script cannot read, that travels only over TLS and only to the panel, and that a form of another site cannot send.
- The session is kept on the server. A sign-out ends it there, so a copy of the cookie opens nothing afterwards.
- It ends after `cfg.auth.staff_idle_min` without a request, and every request before that keeps it open.
- It ends at the next request when the account is disabled, its password changes, or its second step is reset.
- **The keys of the panel** protect the cookie, the forms, and the stored secrets and recovery codes of the second step. They survive a restart, are shared by every server, and are not in the repository. The database alone is not enough to read them: a key of the configuration protects them. No change of a key of the server, done as the guide says, loses any of them.

### 3.5 Pages

Every page of the panel lives in the module `Admin`, in its layer `Api`. The module `Identity` does the work behind interfaces of `Taxi.Shared`.

| Path | What |
| --- | --- |
| `/admin/sign-in` | User name and password, then the second step: the code of the app, or a recovery code. After an ended session the page says so |
| `/admin/setup/{token}` | The setup of §3.3. At its end it shows the recovery codes, once |
| `/admin/sign-out` | Ends the session. It is a `POST` |
| `/admin/access-denied` | Shown when a permission is missing |
| `/admin` | A plain page that names the signed-in staff member and the roles. PLAN-31 replaces it with the home page |

- Arabic from right to left is the default, and English is complete. A language switch is on every page. A text that exists in one language only fails the stage `server`.
- One layout file serves every page. It is plain: no style library and no script library, and nothing is loaded from another site. PLAN-31 replaces it.
- A password, a code of the second step and a recovery code are typed into fields without automatic completion and without keyboard memory, they stay hidden, and no button shows them (R-11, C-11 BR-10). A code may be typed with Arabic-Indic digits (C-01 BR-4).
- A page of the panel is never part of `api/openapi.v1.json`.

The pages use these words, and the glossary receives them:

| English | Arabic |
| --- | --- |
| Staff sign-in | دخول الموظفين |
| User name | اسم المستخدم |
| Password | كلمة المرور |
| Two-step verification | التحقق بخطوتين |
| Authenticator app | تطبيق المصادقة |
| Code of the authenticator app | رمز تطبيق المصادقة |
| Recovery codes | رموز الاسترداد |
| Setup link | رابط الإعداد |
| Sign out | الخروج |

### 3.6 Who may open a page

- Every page and every action of the panel names the permission that it needs. The pages of §3.5 that work without a session, or with any session, are a short list in one place.
- The server checks the permission on every request (F-17 BR-4). A missing permission shows the page of §3.5 and writes the attempt to the audit log. A request without a session is sent to the sign-in and leaves no entry.
- A request that changes something is never a `GET`, and it carries a token against forged requests that the server checks.
- The request context of `Taxi.Shared` gives every module the staff member who is calling, with the permissions. The service behind an action checks the same permission, so that no second way to it stays open.
- Every answer of the panel carries the headers that forbid framing, forbid a guessed content type, limit where scripts and styles may come from, tell no other site the address of a page, and forbid storing a page.

| ID | Rule | Change |
| --- | --- | --- |
| ARCH-4 | The classes that the compiler writes for the views of `Admin` count as its layer `Api` | changed, only if the test needs it |
| ARCH-11 | Every page and action under `/admin` names its permission, or is in the list of the pages that need none | new |
| ARCH-12 | Under `/admin`, every action names its method, every action that is not a `GET` checks the token against forged requests, and none switches the check off | new |

### 3.7 The audit log

- The table is in the schema `support`. An entry has the actor, the action, the kind and the identifier of the record, the value before and after, the time of the change, the network address and the `traceId`.
- **One way in.** A module records an entry through one interface of `Taxi.Shared`, in the same transaction as its change. No entry is built from another event.
- **A change and its record cannot be separated.** The record is stored as an event in the outbox of the module that changes, and `Support` writes it into the log with its inbox, once. If the record cannot be stored, the change is not saved (C-14/AC-2). A record that the log could not hold is refused when it is made, and not later. The entry is in the log within seconds. This is the form that C-14 BR-2 takes where every module owns its tables (D-064).
- **Nobody changes an entry.** The application has no way to update or delete one. The database refuses an update, a deletion and an emptying of the table, also from the database role of the application (C-14/AC-3).
- The actor is a staff member, with the user name, or the system, for a command or a job.
- A password, a key, a token and a code are never in an entry. An entry about one of them says that it changed (C-14 BR-6). A failed sign-in with an unknown user name does not store the typed text, because it may be a password in the wrong field.
- This plan records: an account created, changed, disabled or enabled; a role created, changed or deleted, with the permissions before and after; a setup link created; a password or a second step reset; a password set and a second step set up; a sign-in, a failed sign-in and a sign-out, each with the network address; a refused access; and a changed setting with the value before and after (C-12 BR-8), recorded by the service that changes it. `admin.setting.changed.v1` stays as it is.
- A service reads the log with filters by actor, action, kind of record and period. Only a caller with `perm.support.audit.view` gets an answer. The page is PLAN-34.

### 3.8 Settings

The module `Identity` declares the three settings with the defaults of the settings file. No app receives them.

| Key | Allowed values |
| --- | --- |
| `cfg.auth.staff_lockout_attempts` | 3 to 10 |
| `cfg.auth.staff_lockout_min` | 5 to 1440 |
| `cfg.auth.staff_idle_min` | 5 to 120 |

### 3.9 Command

`Taxi.Host add-staff` creates a staff account from a user name, a name and one role or more, and prints the setup link once. It is how the first administrator comes into a new installation, and how the administration comes back when nobody can sign in. So it works in every environment. Its audit entry names the system as the actor.

### 3.10 What is stored, and what never is

| Value | Database | Log, event, audit entry |
| --- | --- | --- |
| Password | The hash of the library | Never |
| Secret of the second step | Encrypted with the keys of the panel | Never. The setup shows it to its owner until the setup is complete |
| Recovery codes | Protected with the keys of the panel: the database alone is not enough to read one or to test a guess | Never. They are shown once, at the end of the setup |
| Setup link | A hash | Never. It is shown once, to the staff member who created it, or printed by the command |
| Cookie of the session | Not stored as it is | Never |
| Keys of the panel | Encrypted with the key of the configuration | Never |
| Key of the configuration | Never | Never |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `Taxi.Shared` | The 60 permissions, the staff member in the request context, the interfaces of the sign-in and of the accounts and roles that the pages need, the interface that records an audit entry, the interface that reads the log |
| Module `Identity` | §3.1 to §3.4 and §3.8, with its migration |
| Module `Admin` | §3.5 and §3.6: the pages, the layout, the texts in two languages, the check of the permission. The audit entry of a changed setting |
| Module `Support` | §3.7: the context of the schema `support`, the table of the log, the handler, the reading service |
| `Taxi.Host` | The pipeline of the panel, the headers, the error pages of the panel, the command `add-staff` |
| `db/identity.sql`, `db/support.sql`, `db/admin.sql` | Written by the tools, and committed |
| Tests | §5 |
| `docs/dev/README.md` | How to add a page of the panel with its permission and its texts. How to record an audit entry. The first administrator. The keys of the panel, and how to change the key of the configuration |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `06-settings.md` | The words of §3.5, as additions only. The rules of the pages of the panel. The limits of §3.8 |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-06)`. New questions with the owner `Team`. `Q-39` stays as its owner left it |
| `reports/plan06-progress.md`, `reports/plan06-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-06-a | Before the work: `main` equals `origin/main` with the merge of PLAN-05, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, and `tools/ci.py all` passes | progress log |
| AC-06-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-06-c | The permissions of the code equal `04-roles-permissions.md`, and this check was seen to fail. A new database has the five roles with exactly the marks of the table. A changed role survives the next start. `SystemAdmin` holds every permission and refuses a change | tests |
| AC-06-d | The rules of §3.1 and §3.2: no change of one's own roles, no disabling of oneself (F-17/AC-6) or of the last administrator who can sign in, no deletion of a role that staff hold, no changing permission for `Auditor`. An account is disabled and never deleted | tests |
| AC-06-e | Opening a setup link changes nothing and shows no secret. The link works until the setup is complete, and for 72 hours. A new link ends the old one. The password rules hold. The second step is set up, and ten recovery codes are shown once. A reset of the password, and one of the second step, are each completed through a new link | tests with a clock that the test moves |
| AC-06-f | A right password without the second step opens no page (C-11/AC-3). A wrong code of the second step is refused (F-17/AC-2). A recovery code works once. Five wrong passwords lock the account for 15 minutes (F-17/AC-3), with the values of the settings at that moment, and wrong codes count as well. The message of a wrong sign-in is the same in each of the five cases of §3.3 | tests |
| AC-06-g | A session with a request every 29 minutes stays open, and one without a request for 31 minutes ends (F-17/AC-7). A disabled account, a changed password and a reset second step end it at the next request. A copy of the cookie of a signed-out session opens no page. The cookie has the properties of §3.4 | tests |
| AC-06-h | An account with the role `Accountant` opens a page that needs `perm.payments.handover.view`, and not one that needs `perm.identity.staff.view` (F-17/AC-1). A refused request changes nothing (F-17/AC-4) and leaves an entry. A removed permission is missing at the next request, without a new sign-in (F-17/AC-5). A request without a session is sent to the sign-in. The tests bring pages of their own | tests |
| AC-06-i | ARCH-11 and ARCH-12 are tests, each was seen to fail, and every page of this plan passes them | test names; the violations tried |
| AC-06-j | A change whose record cannot be stored is not saved (C-14/AC-2). Every kind of entry of §3.7 is written with its fields, and its time is the time of the change. A changed role shows who, when, and the permissions before and after (F-17/AC-8). A changed setting shows its author and both values. The reading service filters by actor and day (C-14/AC-6) and refuses a caller without the permission (C-14/AC-4) | tests |
| AC-06-k | The database refuses an update, a deletion and an emptying of the log, also from the role of the application (C-14/AC-3). A password reset leaves an entry without a password (C-14/AC-7). A failed sign-in with an unknown user name leaves an entry without the typed text | tests |
| AC-06-l | After a full life of an account, from the command to the sign-out, the password, the secret of the second step, the recovery codes, the setup link and the cookie are in no log line, no event, no audit entry and no table, except as §3.10 allows. This search was seen to fail | tests |
| AC-06-m | The keys of the panel survive a restart, and a second server reads the cookie of the first one. They are not in the repository, and the rows of the database are not enough to read them. After a change of the key of the configuration, and after one of the signing key of PLAN-05, each done as the guide says, an open session, the second step and a recovery code of an account still work | tests with two hosts on one database |
| AC-06-n | The pages are complete in Arabic, from right to left, and in English, with the words of §3.5. The sensitive fields have their properties, and a code typed with Arabic-Indic digits is accepted. Every answer of the panel has its headers. A missing text fails the stage `server`, and that was seen | tests |
| AC-06-o | `add-staff` creates the first administrator in an empty installation and prints the link once. The owner of the link sets up the account and signs in. The entry names the system | tests |
| AC-06-p | The three settings are declared with the defaults of the settings file and the limits of §3.8. `db/identity.sql`, `db/support.sql` and `db/admin.sql` are current. `api/openapi.v1.json` holds no page of the panel. ARCH-1 to ARCH-12 pass | stage `server` |
| AC-06-q | The guide, the glossary, the conventions, the settings file, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-06-r | `tools/ci.py all` passes on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-06-s | Final report written. The request is merged after green checks, the run on `main` is green, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The shell of the panel: menu, style library, home page, live map | PLAN-31 |
| The pages for staff, roles and the audit log, with the masking of phone numbers for a reader | PLAN-34 |
| The page of the settings | PLAN-31 |
| Blocking a rider, suspending a driver, and their audit entries | PLAN-33, PLAN-34 |
| The recorded readings of C-14 BR-4: a trip code, a full phone number, an export | The plan of each page |
| A page where a staff member changes the own password or makes new recovery codes | A question for PLAN-34 |
| The read-only access to the database for the party that the authority names | PLAN-40 |
| E-mail, a second step by SMS, a sign-in through another identity provider | Not planned |
| Limits of sign-in attempts per address | PLAN-13, PLAN-41 |
| A database role for the migrations apart from the role of the running server | A question for PLAN-41 |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-06)` with its reason. A library must be maintained, free for commercial use, and work on .NET 10.

1. How ASP.NET Core Identity stores its data in the tables of this system, inside the conventions of PLAN-04 and the architecture rules.
2. Which parts of the library are used as they are, and which piece is code of this system because the library reads the clock of the computer or would store a value openly.
3. How the lock and the idle time follow a changed setting.
4. The list of common passwords: its source, its licence, its size.
5. How the setup shows the secret of the second step: as a picture that the app can scan, and as text.
6. How the keys of the panel are stored, encrypted and shared. The form of the key of the configuration, and how it is changed.
7. How a session is kept on the server and ended, and how the permissions of a staff member are read on each request.
8. How the module `Admin` holds pages and views, and how the layout and the texts of the two languages are organised.
9. The name, the form and the order of the event that carries an audit record, and how the database refuses a change of an entry.
10. The name, the path and the same-site rule of the cookie.
11. How the language is chosen before the sign-in, and how the switch stores it.
12. What `add-staff` prints as the link, since it does not know the public address of the panel.

## 8. Risks

| Risk | Handling |
| --- | --- |
| A page is added later without a permission | ARCH-11 fails the build |
| A secret of staff leaks into a log, an event or the audit log | AC-06-l searches after a full life of an account |
| Nobody can sign in: the only administrator lost the second step, or a key was changed carelessly | `add-staff` works in every environment, an administrator resets another account, and AC-06-m tests the change of the key |
| The audit log misses a change | The record is stored in the transaction of the change and checked when it is made. A record that waits stays stored, and its `Error` line raises the alarm of `Q-72` |
| The plan grows into the panel | The scope table of §6: five pages, one plain layout |
| A restart ends every session, or two servers refuse each other's cookies | AC-06-m tests both |
