# PLAN-08 — Realtime channel

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-05 and PLAN-07. It starts from `main` after the second request of PLAN-07 (`b18c210`) |
| Unblocks | PLAN-18 (offers), PLAN-19 (notifications), and every later screen or page that shows a change without being asked |
| Form | Build-phase (light): code with unit, integration and widget tests. The proof is the pipeline on the owner's computer and a green CI run |
| Written | 2026-12-23 |
| Execution prompt | `docs/plans/execution/PLAN-08-AGENT-PROMPT.md` |

## 1. Goal

The server tells an app or a page at once that something changed, and nothing depends on it: every state can still be read through REST.

This plan builds the three hubs, the one way in which a module sends a message, the client of both apps with its reconnection, and the fallback that asks through REST while the channel is lost. It builds no event of a trip, an offer or a notification. Those come with their features.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/02-conventions.md` | §2: the hubs, the envelope, the fallback. §3: events and the outbox |
| `docs/spec/features/F-07-live-tracking.md`, `F-12-notifications-account-deletion.md`, `F-14-admin-overview.md` | What the first features expect of the channel: F-07 §4 and BR-1, F-12 BR-1 and BR-3, F-14 §4 |
| `docs/spec/06-settings.md`, `09-non-functional.md` | `cfg.app.poll_interval_s`. N-08: a trip works without the channel |
| `docs/DECISIONS.md` | D-004 and D-006. D-064, D-065 and D-108: events, handlers, and a record that travels through the outbox. D-080, D-084, D-085. D-101 and D-102: the session and the cookies of the panel |
| `docs/reference/BUILD-PLAN.md` | «الإسناد والتتبع اللحظي»: the channels. «البنية التشغيلية والنشر»: one server of the application at the launch |
| `docs/dev/README.md`, and section "For the later plans" of the final reports of PLAN-05, PLAN-06 and PLAN-07 | The repository as PLAN-07 left it, and what the three plans say to this one |

**Facts**

- `main` equals `origin/main` at `b18c210`. The server has the sign-in of the apps, the session of the panel, and the outbox with its dispatcher. It has no hub yet. The apps sign in on the base of PLAN-07.
- No question of the register is due before this plan.
- The conventions put the AdminHub at `/hubs/admin`. The cookie of the panel travels only to `/admin` (D-102), so §3.2 moves the hub there.
- There is no Redis yet, and BUILD-PLAN runs one server of the application at the launch. Until Redis comes with PLAN-17, a message reaches only the connections of the server that sends it.
- The module `Messaging` has no table. `cfg.app.poll_interval_s` is in the settings file and not yet in the code.
- D-004 names `signalr_netcore` for Flutter, behind an interface, and asks for an early test. This plan is that test.
- F-12 BR-3 wants an app to confirm a notification that came on the channel. How it does so is decided in PLAN-19.
- The job `server` takes 8 minutes in CI, and its limit is 20.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 What the channel is, and what it is not

- It only makes a change arrive sooner. Nothing is true on the channel alone: an app or a page can read every state through REST, and does so after every reconnection.
- It carries messages from the server to a client, and nothing back. An app acts through REST, and a location never travels on the channel (F-07 BR-1). No hub has a method that a client calls.
- It uses WebSockets only. Where they do not pass, the fallback of §3.9 works.
- One server for now. A module sends in a way that the distribution over Redis also carries, so that PLAN-17 adds it without a change of a module.

### 3.2 Hubs, and who may connect

| Hub | Path | Who | How the server knows the caller |
| --- | --- | --- | --- |
| DriverHub | `/hubs/driver` | An active driver | The access token |
| RiderHub | `/hubs/rider` | An active rider | The access token |
| AdminHub | `/admin/hub` | A staff member with an open session of the panel | The cookie of the panel |

- The hubs live in the module `Messaging`.
- **Apps.** The token travels in the header `Authorization`. If the chosen client can put it only into the address of the WebSocket, the server reads it there for the two hubs of the apps and nowhere else, and the agent records it. A refused caller gets the answer of a path under `/api/v1`: `identity.session_expired`, `identity.account_blocked`, `identity.consent_required`, or `common.not_found` at the hub of the other app (D-084).
- **Panel.** Every open session may connect, and its permissions decide what it receives (§3.4). A connection that another site starts is refused. Opening or keeping the channel is no activity of a staff member: it does not move the idle time of the session (the default of `Q-76`).

### 3.3 The life of a connection

- A connection lives as long as its session, not as long as the access token that opened it.
- It closes at most 30 seconds after its session ended: a sign-out, the sign-in of a driver on another phone (D-085), a blocked account. In the panel also: an idle session, a disabled account, a changed permission. The server that learns of the end closes at once.
- One session has a limited number of open connections. One more closes the oldest.
- Both sides notice a dead connection without waiting for a message.

### 3.4 Sending

- A module sends through one interface of `Taxi.Shared`. It names the receiver and the event, and nothing of SignalR.
- The receivers are one rider, one driver, each with every open connection of the account, and the staff who hold a permission.
- **With a change.** The message is stored in the outbox of the module, in the transaction of the change, and delivered after it (conventions §3, as D-108 does for the audit log). It arrives at least once, and the messages of one ordering key arrive in their order.
- **At once.** For a value of which only the newest counts, like a position, and for a secret. The message goes to the open connections now and is stored nowhere. It may be lost.
- A message with a secret, like a trip code, never goes through the outbox, because an event is stored (D-080).
- A receiver without an open connection gets nothing, and that is no failure.

### 3.5 The envelope and the description of the events

- One method of the client receives every event. Its only argument is the envelope of conventions §2: `eventId`, `type`, `version`, `occurredAt`, `tripId`, `sequence`, `data`.
- The events are described in `api/realtime.v1.json`: each with its name, its version, its hubs and the form of its `data`. A tool writes the file from the code of the server, and the stage `server` compares it. The Dart types of the envelope and of every event are generated from it, and the stage `apps` compares them.
- A client ignores an event whose `type` it does not know or whose `version` is newer than it knows, and an `eventId` that it has handled already.
- This plan has one event, `ChannelTested`, on all three hubs. It proves the way, and a client does nothing with it.

### 3.6 Command

`Taxi.Host send-test-event` sends `ChannelTested` to one rider or one driver, through the outbox, as a module would. Developers and the trials use it. It is refused in `Production`, like `add-driver`.

### 3.7 Setting

| Key | Default | Allowed values | Who receives it |
| --- | --- | --- | --- |
| `cfg.app.poll_interval_s` | 5 | 2 to 10 | Both apps |

The upper limit keeps N-08, whatever a person enters.

### 3.8 The client of the apps

- `taxi_core` has an interface for the channel, and one implementation with `signalr_netcore` (D-004). Only that implementation names the package. If the package does not pass the tests and the live trial of this plan with the pinned Flutter, the agent replaces it and records why.
- The channel is open while the app is in front, the account is active, and no update is required. It closes with the sign-out and with every other end of the session.
- **Reconnection.** After a loss the client tries again by itself, with pauses that grow up to 30 seconds and differ a little from phone to phone, for as long as the conditions hold. When the app comes back to the front it tries at once.
- **Refusal.** After `identity.session_expired` the client renews the token once, through the session of PLAN-07, and tries again. After any other refusal it asks the server through REST, where the base knows every code, and waits for a change of the session.
- The state of the channel is a value that a screen can show: connected, connecting or lost.
- What the channel does while the app is in the background belongs to PLAN-09 and PLAN-28.

### 3.9 A live value: the fallback through REST

A live value is a state that the app reads through REST and keeps current through events. `taxi_core` gives one form for it, and every later screen of a trip or an offer uses that form.

- It reads at its start.
- An event for it changes it, or makes it read again.
- While the channel is lost it reads every `cfg.app.poll_interval_s`.
- After a reconnection it reads once before it trusts a new event.
- It drops an event that is older than the state it shows, by `sequence`.

So a change is visible within 10 seconds without the channel (N-08).

### 3.10 What a person sees

- A notice of `taxi_ui` says that the live data is late, when the channel has been lost for more than a few seconds. It goes away by itself.
- The temporary home shows this notice. PLAN-23 and PLAN-27 take it over for their screens.
- The texts use these words, and the glossary receives them:

| English | Arabic |
| --- | --- |
| Realtime channel | القناة اللحظية |
| Connection lost | انقطع الاتصال |
| Reconnecting | جارٍ إعادة الاتصال |

### 3.11 What is stored, and what is written to a log

| Value | Stored | Log of the server or of the phone |
| --- | --- | --- |
| A message sent with a change | In the outbox of its module, like every event (D-064) | Its type and its identifier. Never its `data` |
| A message sent at once | Nowhere | The same |
| The token of a connection | Nowhere | Never, and no address that could hold it |
| An event on the phone | Nowhere. The last identifiers stay in memory | Its type. Never its `data` |

### 3.12 Rule

| ID | Rule | Change |
| --- | --- | --- |
| ARCH-13 | Only the module `Messaging`, and the host where its pipeline needs it, use a type of SignalR | new |

In the apps APP-1 does the same work: only `taxi_core` names the package of the channel.

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `Taxi.Shared` | The interface of §3.4, the envelope, the event `ChannelTested`, `cfg.app.poll_interval_s` |
| Module `Messaging` | The three hubs, who may connect, the life of a connection, the delivery of both ways of sending. A context of the schema `messaging` with an outbox and no other table |
| Module `Identity`, `Taxi.Host` | What the hubs need: which sessions are alive, the session of the panel read without moving its idle time, the command `send-test-event` |
| `api/realtime.v1.json` | Written by a tool, compared in the stage `server` |
| `packages/core` | The generated types of the events, the interface of the channel and its implementation, the reconnection, the live value |
| `packages/ui`, both apps | The notice, its texts in both languages, the temporary home with it |
| `db/messaging.sql`, `db/identity.sql` | Written by the tools, and committed |
| Tests | §5 |
| `docs/dev/README.md` | How to add an event of a hub, how to send it with a change and at once, how an app reads a live value. ARCH-13 |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `06-settings.md` | The words of §3.10. §2 of the conventions as this plan builds it: the path of the AdminHub, the one method, the way of the token, the life of a connection. The limits of §3.7 |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-08)`. New questions with the owner `Team` |
| `reports/plan08-progress.md`, `reports/plan08-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-08-a | Before the work: `main` equals `origin/main` at the second merge of PLAN-07, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, and `tools/ci.py all` passes | progress log |
| AC-08-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-08-c | Who may connect, for each hub of §3.2: the right caller is accepted. Without a token, with an ended token, as a blocked account, as a rider who is still registering, and at the hub of the other app, the caller gets the code of §3.2. Staff without a session, and a connection that another site starts, are refused | tests of the server |
| AC-08-d | A connection outlives its access token while the session lives. It closes within 30 seconds after a sign-out, after the sign-in of the driver on another phone, and after a block. In the panel it closes after a sign-out, a disabled account, a changed permission, and after 31 minutes without a page, although the connection stayed open. One connection more than the limit closes the oldest | tests with a clock that the test moves |
| AC-08-e | Sending with a change: the message exists exactly when the change exists. It reaches every connection of the account and no other account. Messages of one key arrive in their order, and a second delivery has the same `eventId`. Staff receive it only with the permission. A receiver without a connection is no failure | tests of the server |
| AC-08-f | Sending at once reaches the open connections and leaves no row in any table. A secret that is sent this way is in no table and in no log | tests of the server |
| AC-08-g | ARCH-13 is a test, was seen to fail, and passes. ARCH-1 to ARCH-12 pass | stage `server`; the violation tried |
| AC-08-h | `api/realtime.v1.json` is what the code of the server describes, and the stage `server` fails on a difference. The Dart types are what the file describes, and the stage `apps` fails on a difference. Both were seen to fail | the two checks |
| AC-08-i | `send-test-event` reaches the open connection of the named rider or driver through the outbox, and is refused in `Production` | tests of the server |
| AC-08-j | `cfg.app.poll_interval_s` is declared with the default and the limits of §3.7, both apps receive it, and the value inside the apps equals the settings file | tests of the server and of `taxi_core` |
| AC-08-k | The client of §3.8, against a channel that the test plays: it opens only while the three conditions hold; it tries again with growing pauses up to 30 seconds, and at once when the app comes to the front; after `identity.session_expired` it renews once and connects; after the end of the session it stops; the state shows connected, connecting and lost; it drops a repeated `eventId`, an unknown `type` and a newer `version` | tests of `taxi_core`, with a clock that the test moves |
| AC-08-l | The live value of §3.9: each of its five rules has a test. With the channel lost, a change on the played server shows within one interval, and with the largest allowed interval within 10 seconds (N-08) | tests of `taxi_core` |
| AC-08-m | The notice appears after the loss, not before the few seconds have passed, and goes away after the reconnection. It is tested in both languages and directions, at 130 percent on 360 by 640. The pictures of the home with and without it were written again and looked at | widget tests; `tools/pictures.py` |
| AC-08-n | APP-1 to APP-5 pass, and only `taxi_core` names the package of the channel. The searches for leaks of PLAN-06 and PLAN-07 pass with the channel in use: no token, no address with a token, and no `data` of an event is in a log. The new part of each search was seen to fail | stages `server` and `apps` |
| AC-08-o | Live trial, the real client against a real server in `Development`: a rider and a driver connect; each receives `ChannelTested` from the command; the hub of the other app refuses; after a stop and a start of the server the client is connected again by itself; after the sign-in of the driver as a second phone the first connection closes and the first session ends | the output, in the report |
| AC-08-p | Trial on a device: if an emulator or a phone is connected, the notice was seen after the server stopped, and seen to go after it started. If none is, the report and the final reply say that nobody has seen the channel on a phone yet | report |
| AC-08-q | Every new package is in the report with its version, licence, publisher, platforms and what it adds to the Android manifest. The list of the permissions of the apps is unchanged, or the report says why not | report; stage `apk` |
| AC-08-r | The guide, the glossary, the conventions, the settings file, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-08-s | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-08-t | Final report written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The events of a trip, an offer, a notification, a complaint and the live map | PLAN-16 to PLAN-19, PLAN-31, PLAN-38 |
| The client of the panel in a browser, and the first page that listens | PLAN-31 |
| The channel while an app is in the background, and the sound of an offer | PLAN-09, PLAN-28 |
| How an app confirms a notification, and the push that follows without it | PLAN-19 |
| Several servers, and Redis between them | PLAN-17, PLAN-42 |
| WebSockets through the reverse proxy, and a limit of connections per address | PLAN-13 |
| The token of a browser for the web version of the rider | PLAN-72 |
| The paths that a live value reads: the trip and the open offer | PLAN-25, PLAN-28 |
| A thousand open connections | PLAN-43 |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-08)` with its reason. A package must be maintained, free for commercial use, and work on Android and iOS with the pinned Flutter.

1. The names and the form of the interface of §3.4, of the event that carries a message through the outbox, and of the part of `Messaging` that receives it.
2. How a hub learns its caller with the steps that the host has already, and how the token travels with the chosen client.
3. How the server keeps its open connections, the limit per session, and how often it looks for ended sessions inside the 30 seconds.
4. The times after which the server and a client take a connection for dead.
5. The form of `api/realtime.v1.json`, and how the tools write and compare it and the Dart types.
6. The version of `signalr_netcore`, or what replaces it.
7. The pauses of the reconnection, and how they differ from phone to phone.
8. The form of the live value in Dart.
9. The arguments of `send-test-event`.
10. How the connections of staff are grouped by permission, and how a changed permission reaches them.
11. How ARCH-13 is tested.
12. The texts of the notice, and after how many seconds it appears.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The client of the community fails with the pinned Flutter, or is given up later | It stands behind an interface, the live trial runs it against the real server, and D-004 allows a replacement |
| A second server would not reach the connections of the first | One server until Redis. The report says it to PLAN-13 and PLAN-17 |
| A token in an address reaches a log | The header comes first. The log of the server names no address, and the report tells PLAN-13 what the reverse proxy must leave out |
| A forgotten screen of the panel goes on receiving | The channel is no activity, and a connection closes within 30 seconds after its session |
| Every phone reconnects at the same moment after a restart | Growing pauses that differ from phone to phone |
| The channel is designed before its first real event | The envelope and the rules come from the conventions. PLAN-16 to PLAN-19 change them only through a decision |
| The job `server` comes near its limit | The report gives its time, and says when a later plan must divide it |
