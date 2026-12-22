# PLAN-05 — Identity: verification code and sessions

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-04, merged into `main` in `1bb86ae` |
| Unblocks | PLAN-07 (Flutter base, with the sign-in path), PLAN-08 (realtime channel), PLAN-19, and every plan whose paths need a signed-in rider or driver |
| Form | Build-phase (light): code with unit and integration tests. The proof is the pipeline on the owner's computer and a green CI run |
| Written | 2026-12-22 |
| Execution prompt | `docs/plans/execution/PLAN-05-AGENT-PROMPT.md` |

## 1. Goal

A rider or a driver proves a phone number with a code, gets a session on this device, and every later plan can ask one question of a request: who is calling.

This plan builds the server side of F-01 and the account and session part of C-11. The apps follow in PLAN-07, PLAN-22 and PLAN-27.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/features/F-01-phone-sign-in.md` | The feature of this plan, on the side of the server |
| `docs/spec/capabilities/C-11-security-controls.md` | C-11.1: accounts and sessions |
| `docs/spec/capabilities/C-16-sms-delivery.md` | The interface `ISmsSender` and the test provider. Nothing else of C-16 |
| `docs/spec/capabilities/C-03-employee-drivers.md`, `C-06-consent.md` | What this plan must leave room for |
| `docs/spec/02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md` | Paths, error codes, the record-level rules, the eight `cfg.auth.` settings of F-01, the text of `ntf.otp_code` |
| `docs/DECISIONS.md` | D-073 and D-074 of the owner, and the decisions of PLAN-04 |
| `docs/dev/README.md` §7 | How to add a table, an event, an error code, a setting and an endpoint |

**Facts**

- `main` equals `origin/main` at `1bb86ae`, the merge of PLAN-04. The server has its base: a schema per module, the outbox, the error model, the request context, the settings, `api/openapi.v1.json`, 357 tests under two cultures.
- **The owner decided two points before this plan.** D-073: a driver cannot register in the app; staff create the account. D-074: a session lives for 30 days and its token rotates; a rider can use several devices, a driver one. They close `Q-26` and `Q-40`.
- When this plan was written, these decisions were on the branch `owner-decisions-before-plan-05`, not committed, in six files: `docs/DECISIONS.md`, `docs/spec/06-settings.md`, `docs/spec/11-open-questions.md`, `docs/spec/capabilities/C-03-employee-drivers.md`, `docs/spec/capabilities/C-11-security-controls.md`, `docs/spec/features/F-01-phone-sign-in.md`.
- There is no SMS provider yet (`Q-22`, PLAN-37), no staff account (PLAN-06), no panel (PLAN-31), no trip (PLAN-16), and no document to accept (PLAN-39).

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Accounts

| Account | Created | States |
| --- | --- | --- |
| Rider | By the first correct code of a number in the rider app | `Registering` until the registration is done, then `Active`. `Blocked` by staff, later |
| Driver | By staff only (D-073). In this plan: by a service of the module, and by a command of the host for the time before the panel | `Active`. `Suspended` by staff, later |

- The tables are in the schema `identity`. A rider has a phone, a name, a language and a state. A driver has the same. The permit and the vehicle of a driver come with PLAN-33.
- One phone number can be a rider and a driver. The two accounts know nothing of each other.
- Nothing is deleted. The deletion of an account is PLAN-22.

### 3.2 Phone numbers

- `PhoneNumber` in `Taxi.Shared`: one form, E.164.
- A number is accepted when it starts with `cfg.auth.phone_prefix` and has nine national digits. The local form with a leading zero is converted first, and digits in Arabic-Indic form are accepted.
- Any other number is a validation error of its field. No code is created and no SMS is sent.

### 3.3 Verification code

- The rules are F-01 BR-2 to BR-5, with the settings of F-01 §9: length, lifetime, attempts, messages per window. A new code makes the previous one void.
- The code is created with a cryptographic random source and stored only as a keyed hash. It is in no answer, no log line, no event and no table.
- The limits are counted in PostgreSQL, with the rows of the codes, and not in Redis. This leaves one line of the approved decision D-006. The reason: the count and the code change in one transaction, and Redis has no other use before the realtime channel.
- The answers:

| Case | Answer |
| --- | --- |
| A code was sent | Success, with the seconds until the code ends and the seconds until a new one may be asked |
| Too many messages for the number | `common.rate_limited` with `Retry-After`. No SMS |
| A number that is not allowed | A validation error. No SMS |
| A number without a driver account, in the driver app | An error with a code of its own. No account, no SMS |
| A wrong code | An error that says how many attempts are left |
| A code that ended, or has no attempt left | An error that offers a new code |
| A blocked or suspended account | `identity.account_blocked`. No session |

### 3.4 SMS

- `ISmsSender` in `Taxi.Shared`: a module asks for a message of a kind, with a phone number, values and a language. The module `Messaging` builds the text and gives it to a provider. This plan has one kind, `ntf.otp_code`, with the two texts of `07-notifications.md`.
- The language of the SMS is the language of the request.
- The code is sent inside the request, after the code row is stored. It never travels through the outbox, because the outbox would store it.
- The only provider of this plan is the test provider. It sends nothing and keeps the last messages in memory.
- In `Development` the page `/dev/sms` shows these messages, so that a developer can read a code. The page does not exist in another environment.
- In `Production` the host refuses to start with the test provider. PLAN-37 brings the real one.

### 3.5 Sessions, devices and tokens

- A session belongs to one account on one device. The device names itself with an identifier that the app creates once.
- **Access token:** a signed JWT that lives for `cfg.auth.access_token_min`. It holds the account, its kind, the session and the device, and no phone number and no name.
- **Refresh token:** a random value that is stored only as a hash. It lives for `cfg.auth.refresh_token_days` from its issue, it is bound to the device, and every use replaces it (D-074).
- **Reuse:** an old refresh token ends the session of its device. The one exception is the repetition of the last refresh within a short time, for an answer that was lost on the way: it gets the same new tokens.
- **Devices:** a rider can have several sessions. A driver has one: a sign-in on a second device ends the first session, unless the driver has an open trip there (F-01 BR-8).
- **Open trip:** `Taxi.Shared` gets an interface that answers whether an account has an open trip. Nobody implements it yet, and that means "no". PLAN-16 implements it.
- **Ended session:** after a sign-out, a reuse, a second device or a block, the access token of that session is refused within 30 seconds on every server, and at once on the server that ended it.
- **Signing key:** it comes from the configuration and never from the repository. Outside `Development` the host does not start without it. In `Development` it is created on the developer's computer, outside the repository. A second key can be accepted for a time, so that a key can be changed without ending every session.

### 3.6 Who is calling

- A path under `/api/v1` that is not `/public`, `/webhooks` or `/auth` needs a session. Without one, or with one that ended, the answer is 401 with `identity.session_expired`.
- A path belongs to the rider app or to the driver app. A rider's token on a driver's path is `common.not_found`, and the other way round.
- The request context of `Taxi.Shared` gives every module the caller: the account, its kind, the session and the device.
- A rider in the state `Registering` gets `identity.consent_required` on every path except the registration, the profile and the sign-out (F-01/AC-8). PLAN-39 adds the acceptance of the documents to the same gate.

### 3.7 Paths

| Path | Who | What |
| --- | --- | --- |
| `POST /auth/otp/request` | An app, without a session | §3.3 |
| `POST /auth/otp/verify` | An app, without a session | Opens the session. The answer holds the tokens and the state of the account |
| `POST /auth/token/refresh` | An app | §3.5 |
| `POST /auth/sign-out` | A session | Ends this session |
| `POST /rider/registration` | A rider in `Registering` | The name. The account becomes `Active` |
| `GET /rider/profile`, `PATCH /rider/profile` | A rider | Name and language |
| `GET /driver/profile`, `PATCH /driver/profile` | A driver | The language only |
| `/dev/sms` | A developer, in `Development` only | §3.4. Outside `/api/v1` |

The command `Taxi.Host add-driver` creates a driver account from a phone number and a name. It is refused in `Production`.

### 3.8 Events

The module publishes through the outbox, with contracts in `Taxi.Shared`: a rider finished the registration, a session started, a session ended with its reason. No event holds a phone number, a name, a code or a token.

### 3.9 Settings

The module `Identity` declares the eight `cfg.auth.` settings of F-01 §9, with limits. An app receives only what its sign-in screen needs.

### 3.10 What is stored, and what never is

| Value | Database | Log, event, answer |
| --- | --- | --- |
| Verification code | A keyed hash | Never. Only the SMS and, in `Development`, the page `/dev/sms` |
| Refresh token | A hash | Only in the answer that issues it |
| Access token | Not stored | Only in the answer that issues it |
| Signing key | Not stored | Never |
| Phone number | Yes, E.164 | Masked in a log. Never in a token or an event |
| Name | Yes | Masked in a log. Only in the profile of its owner |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `Taxi.Shared` | `PhoneNumber`, `ISmsSender`, the caller in the request context, the helpers that give a path to riders or to drivers, the interface of the open trip, the contracts of the events |
| Module `Identity` | §3.1 to §3.3 and §3.5 to §3.9, in its four layers, with the context of the schema `identity` and one migration |
| Module `Messaging` | §3.4: the text of `ntf.otp_code` in both languages, and the test provider |
| `Taxi.Host` | Authentication in the request pipeline, the command `add-driver`, the page `/dev/sms`, the refusal to start of §3.4 and §3.5 |
| `db/identity.sql`, `api/openapi.v1.json` | Written by the tools, and committed |
| Tests | §5 |
| `docs/dev/README.md` | How to give a path to riders or drivers, how to read the caller, the first sign-in in `Development`, the signing key |
| `docs/spec/02-conventions.md`, `06-settings.md` | The new `identity.` codes, how a token and a device identifier travel, the path `/dev/sms`, the limits of the eight settings |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-05)`, among them the counters in PostgreSQL. New questions with the owner `Team` |
| `reports/plan05-progress.md`, `reports/plan05-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-05-a | Before the work: `main` equals `origin/main` and holds the merge of PLAN-04 and the decisions D-073 and D-074, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, and the three stages of `tools/ci.py` pass | progress log |
| AC-05-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-05-c | Phone numbers: the international form, the local form and Arabic-Indic digits give the same E.164 number. A foreign number is refused, and no SMS is sent (F-01/AC-5) | tests |
| AC-05-d | The code: right within its time (F-01/AC-1), refused one second after it (AC-2), refused after the last wrong attempt (AC-3), void after a new one. The fourth message of a window is `common.rate_limited`, and no SMS is sent (AC-4) | tests with a clock that the test moves |
| AC-05-e | A new number in the rider app becomes a rider in `Registering`, and `Active` after the registration with a name (AC-6, without the documents). Before that, a path of the rider answers `identity.consent_required` (AC-8) | tests |
| AC-05-f | An unknown number in the driver app gets its own error, no account and no SMS (AC-7). A driver that the service or the command created signs in. The command is refused in `Production` | tests |
| AC-05-g | The SMS is in the language of the request (AC-10). The language of a profile is stored and comes back on another device (AC-11) | tests |
| AC-05-h | An access token is refused after its lifetime with `identity.session_expired`, and a refresh gives a new one without a code (C-11/AC-1). A used refresh token ends the session (C-11/AC-2). The repetition of the last refresh within the short time gives the same tokens | tests |
| AC-05-i | A refresh token works only with its device. A rider holds two sessions at once. A second device of a driver ends the first session, and does not end it while the open-trip interface says yes | tests |
| AC-05-j | An ended session is refused at once on the same server and within 30 seconds on a second one | tests with two hosts on one database |
| AC-05-k | Who is calling: no token, a bad signature, another key, a rider's token on a driver's path, and the other way round, each with its answer of §3.6. The caller in the request context is right | tests |
| AC-05-l | After a full sign-in, the code and the tokens are in no log line, no event and no table, and the tables hold only hashes of them. An access token holds no phone number and no name | tests that search the captured logs and the database |
| AC-05-m | The test provider keeps the messages. `/dev/sms` exists only in `Development`. The host does not start in `Production` with the test provider or without a signing key | tests |
| AC-05-n | The events of §3.8 are published with their changes, and hold nothing of §3.10 | tests |
| AC-05-o | The eight settings are declared with the defaults of the settings file. `api/openapi.v1.json` and `db/identity.sql` are current. The architecture rules pass, with the new code of two modules | stage `server` |
| AC-05-p | The guide, the conventions, the settings file, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-05-q | `tools/ci.py all` passes on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-05-r | Final report written. The request is merged after green checks, the run on `main` is green, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| Staff accounts, roles, the sign-in of the panel, the second step, the audit log | PLAN-06 |
| The apps: screens, the stored tokens, the generated client | PLAN-07, PLAN-22, PLAN-27 |
| The documents, their acceptance and its gate | PLAN-39 |
| The deletion of an account | PLAN-22 |
| Blocking and suspending from the panel, the permit and the vehicle of a driver | PLAN-33, PLAN-34. This plan has the service that ends the sessions of an account |
| The real SMS provider, the fallback, the delivery records and their page | PLAN-19, PLAN-37 |
| The push token of a device | PLAN-19 |
| Redis | The first plan that needs it, PLAN-08 or PLAN-17 |
| Limits per address and per user | PLAN-13 at the reverse proxy, PLAN-41 in the server |
| Closing the realtime connection of an ended session | PLAN-08 |
| The exemption of an open trip from the minimum version, and the real answer of the open-trip interface | PLAN-16 |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-05)` with its reason. A library must be maintained, free for commercial use, and work on .NET 10.

1. The algorithm of the signature, the form of the keys in the configuration, and how a second key is accepted.
2. The keyed hash of the code, and the hash of the refresh token.
3. How the device identifier travels: a field of the body, or a header beside the three of the app.
4. The length of the short time for a repeated refresh.
5. How an ended session reaches the other servers within 30 seconds.
6. The names, statuses and texts of the new `identity.` codes.
7. Which of the eight settings an app receives, and the limits of each.
8. How many messages the test provider keeps, and what `/dev/sms` shows.
9. What "seconds until a new code may be asked" is while the window still has room.

## 8. Risks

| Risk | Handling |
| --- | --- |
| A code or a token leaks into a log, an event or a table | AC-05-l searches for them after a full sign-in. The code never enters the outbox |
| The test provider or the page of the codes reaches production | The host refuses to start, the page is mapped in `Development` only, and AC-05-m tests both |
| A lost answer of a refresh ends the session of an honest user | The short time for the repetition of the last refresh |
| Code requests for many numbers cost money when the real provider comes | The limit per number is here. The limit per address is a question for PLAN-13 and PLAN-41 |
| The plan grows into the panel or the apps | The scope table of §6. A driver is created by a service and a command, and nothing has a page |
| Time-dependent tests are slow or fragile | Every test moves a clock of its own. Nothing waits for real minutes |
