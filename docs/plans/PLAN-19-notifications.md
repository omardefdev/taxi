# PLAN-19 — The notifications

| | |
| --- | --- |
| Wave | 1 (The first release). Its sixth plan |
| Depends on | PLAN-05 (the accounts with their devices, and the SMS), PLAN-08 (the channel), PLAN-16 (the events of a trip) and PLAN-18 (the events of an offer). It starts from `main` at `afc0e41`, the merge after PLAN-18 |
| Unblocks | PLAN-20 (the trip code by SMS), PLAN-26 (the list in the rider app, and its push), PLAN-28 (an offer for a hidden driver app), PLAN-31 and PLAN-32 (the alerts on the pages of staff), PLAN-37 (the real provider of SMS), and every later plan that tells somebody something |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, a trial with the code of the apps, and the rehearsals for what changes at an environment. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-28 |
| Execution prompt | `docs/plans/execution/PLAN-19-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-16 a trip says what happens to it, and since PLAN-18 an offer does. Nobody hears it unless his app is open and asks. With this plan people are told: in a list that the server keeps for each of them, at once through the channel while the app is open, as a push on the phone while it is not, and by SMS where the company wants it.

The texts are in Arabic and in English. Staff change them on a page of the panel, without a new version of an app. Staff who give trips to drivers hear of a trip that needs them.

A push goes through Firebase Cloud Messaging (FCM). The part of the server is built and tested against a played service. No app has the library for it yet, and there is no project at Google yet, so no push reaches a phone with this plan. Everything else works without it, and no trip ever waits for a notification.

No screen of an app and no page with alerts is built here: PLAN-26, PLAN-28, PLAN-31 and PLAN-32 do that. The trip code comes with PLAN-20, and the real provider of SMS with PLAN-37.

After the merge the agent brings the test environment of the owner to this state (§3.17), so that the owner runs no command there. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «القرارات التقنية» in the row of the notifications, «وحدات الخادم» in the row of `Messaging`, «نموذج البيانات» with `Device`, and the risk of FCM |
| `docs/plans/ROADMAP.md` | The row of PLAN-19, and the rows of PLAN-20, PLAN-22, PLAN-26, PLAN-28, PLAN-31, PLAN-32 and PLAN-37 |
| `docs/spec/07-notifications.md` | Every kind with its event, its recipient, its channels and its two texts, and the rules above the table |
| `docs/spec/features/F-12-notifications-account-deletion.md` in F-12.1, and `docs/spec/capabilities/C-16-sms-delivery.md` | The two that name this plan: the list, the order of the channels, the texts and the SMS |
| `F-05`, `F-06`, `F-08`, `F-09` and `F-16`, and the capabilities C-02 and C-05 | The criteria that wait for a notification, and what PLAN-20 will send |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `08-screens.md`, `09-non-functional.md`, `10-compliance.md`, `11-open-questions.md` | Sections 1 to 6, 9, 13, 14 and 18 of the conventions. `perm.messaging.template.manage`. The rows `cfg.messaging.*` and `cfg.feature.push`. The screen S-A-24. N-10 and N-30. R-01 and R-12. `Q-20`, `Q-22` and `Q-72` with their defaults |
| `docs/DECISIONS.md` | D-013, D-014, D-038, D-080, D-088, D-132 to D-148, D-232, D-240 and D-242, D-259, D-355, D-357, D-403 to D-405, and D-412 to D-440 |
| `docs/dev/README.md`, `reports/plan18-final-report.md`, `reports/plan16-final-report.md`, `reports/plan08-final-report.md` | Sections 4 to 9 and 11 of the guide. What each of these plans tells this one |
| `src/Taxi.Modules.Messaging`, `src/Taxi.Modules.Identity`, `src/Taxi.Modules.Dispatch`, `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Admin`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The channel and the SMS, the devices with their sessions, the offers with their card, the events, the pages, the settings, the outbox and the inbox |
| `deploy/`, `tools/deploy.py` with its parts, `tools/live_trial.py` | The proxy, the networks and the secrets of an environment, the way of a release, and the trials with the code of the apps |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `afc0e41`. Its tree is clean. Gate G0 is open.
- The module `Messaging` has the channel, `ISmsSender` with a test provider, the page `/dev/sms` with its last 50 messages, and one text in its code, which a test compares with `07-notifications.md`. Its database has an outbox and no other table.
- `07-notifications.md` has 24 kinds of the first release. The code knows one of them, `ntf.otp_code`.
- A trip tells ten events and the dispatch three (conventions section 3). Each event of a trip that this plan needs names the rider, and the driver when there is one. `trips.trip.ended.v1` has the final fare, and `trips.trip.cancelled.v1` has who cancelled and the code of the reason. `dispatch.offer.sent.v1` has the arrival time or none, and the deadline. No event holds a name, the number of a trip, a phone number or the text of a reason.
- `trips.trip.attention_needed.v1` can come twice for a trip with one reason. `dispatch.trip.assignment_needed.v1` comes once for a search, and `dispatch.driver.presence_ended.v1` once for a silence.
- An event is handled at least once, and the events of one trip in their order. **A handler that fails holds back the later events of the same trip, for every module, until it succeeds.** After 12 tries, about 27 minutes, the event is parked and the later ones go on (`Q-72`).
- The channel goes from the server to an app alone, and no hub has a method for a client. So an app can prove only through REST that something arrived. A connection that is dead stays in the list of the server for up to 15 seconds.
- A `Device` of the module `Identity` is one account on one installation of an app, with its platform and version. It has no push token, which BUILD-PLAN and F-12 give it. A session names its device. It ends by a step, for one of five reasons, or without any step when its time is over. A phone in the hand of another account has another row.
- No interface of `Taxi.Shared` tells the name, the language or the phone number of an account, or the number of a trip.
- The fourteen reasons of a cancellation have their names from the side of the person who gives them: "I changed my mind".
- Seven settings `cfg.messaging.*` stand in the settings file, and no code reads them. `cfg.feature.push` is declared and goes to both apps, and nothing on the server reads it. No setting holds a list yet.
- `perm.messaging.template.manage` exists, and by default only a system administrator has it. S-A-24 joins the texts with the delivery of the SMS, which PLAN-37 builds.
- No list of an app has a cursor yet. The conventions have its form: `limit`, `cursor`, `items` and `nextCursor`.
- In an environment only the proxy reaches the internet, for its certificate. The server has no way out. A secret that comes from outside needs a command of `tools/deploy.py` that reads it from a file, as `certificate` does.
- Three pieces of code read a verification code from the page `/dev/sms`: the test helper of `packages/core`, `code_on` in `tools/live_trial.py`, which the other tools use, and `sign_in` in `deploy/tests/stage.py`.
- The documentation of Google of December 2026 says of FCM: a message goes with `POST` to `/v1/projects/<project>/messages:send` at `fcm.googleapis.com`, with an access token for the scope `https://www.googleapis.com/auth/firebase.messaging`. A signed request with the key of a service account brings that token from `oauth2.googleapis.com/token`, for an hour. The field `fid` names one app on one phone by its Firebase Installation ID. The older registration token and its field `token` are deprecated. `android` has `priority`, `ttl`, and a `notification` with `channel_id` and `tag`. A newer form, `android_v2`, is a preview. A message has at most 4,096 bytes.
- The same documentation of the answers: `UNREGISTERED` with 404 means that the app is gone from the phone, `SENDER_ID_MISMATCH` with 403 that it belongs to another project. `QUOTA_EXCEEDED` with 429, `UNAVAILABLE` with 503 and `INTERNAL` with 500 ask for a later try, with `Retry-After` when it is there. `INVALID_ARGUMENT` with 400 can mean the message or the installation.
- The list of unblocksyria.com says on 2026-12-10 that somebody made a project from Syria and used the messages of Firebase in an app for Android there. Nobody of the team has tried it, and BUILD-PLAN counts it among the risks.
- The platform of the server signs with RS256 by itself, and the module `Identity` has a library for signed tokens. No package for Firebase is in the repository.
- `Q-20` belongs to the authority: whether the apps may ask for the permission of notifications. Its default is yes. It is open.
- F-12 belongs to PLAN-19, PLAN-22 and PLAN-26, and C-16 to PLAN-19 and PLAN-37.
- No app can request a trip yet, so in an environment only the silence of a driver begins a notification.
- The test environment runs `afc0e41f982d`, the merge of PLAN-18, since 2026-12-28, 23:33 Damascus time. All seven containers of ours were healthy, the neighbour was as before after each step, and the trials `apps` and `sending` passed through the public address. The release took 209 seconds, and the server was away for 162 of them.
- The stage `server` runs 1,982 tests for each culture. In the request of PLAN-18 its two jobs took 7:18 and 6:41, the job `apps` 2:17 and the job `deploy` 3:50. A run of the stage left 13,982 of the 16,384 ports of Windows free. The two rehearsals took 1,117 and 781 seconds. The pipeline stops a job `server` after 20 minutes.
- Two older tests can fail by chance: `StopTests.On_the_signal…`, because its second client waits without an end, and `VehiclePageTests.A_vehicle_type_is_added_changed_and_deleted`, because it expects a record of another test. The final report of PLAN-18 names both and says what would repair the first.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The kinds

A notification is a short text about one event, for one person. Its kind is the key of its row in `07-notifications.md`. This plan builds these:

| Kind | It begins with | For | Its ways |
| --- | --- | --- | --- |
| `ntf.trip_accepted_rider` | `trips.trip.accepted.v1` | The rider | The channel, then a push |
| `ntf.driver_arrived_rider` | `trips.trip.driver_arrived.v1` | The rider | The channel, then a push |
| `ntf.trip_started_rider` | `trips.trip.started.v1` | The rider | The channel |
| `ntf.trip_ended_rider` | `trips.trip.ended.v1` | The rider | The channel, then a push |
| `ntf.trip_completed_rider` | `trips.trip.completed.v1` | The rider | The channel, then a push |
| `ntf.trip_no_driver_rider` | `trips.trip.no_driver_found.v1` | The rider | The channel, then a push |
| `ntf.trip_searching_again_rider` | `trips.trip.returned_to_search.v1` | The rider | The channel, then a push |
| `ntf.trip_cancelled_rider` | `trips.trip.cancelled.v1`, when staff cancelled | The rider | The channel, then a push |
| `ntf.trip_cancelled_driver` | `trips.trip.cancelled.v1`, when a driver held the trip | That driver | The channel, then a push |
| `ntf.driver_offline_driver` | `dispatch.driver.presence_ended.v1` | The driver | A push at once |
| `ntf.offer_new_driver` | `dispatch.offer.sent.v1` | The driver of the offer | `OfferCreated`, then a push (§3.7) |
| `ntf.trip_needs_attention_staff` | `trips.trip.attention_needed.v1` and `dispatch.trip.assignment_needed.v1` | Staff | The channel of the panel (§3.13) |
| `ntf.otp_code` | The request of a code, as before | The owner of the number | An SMS at once |

- The first ten stand in the list of their person (§3.6).
- Nobody is told of what he did himself.
- `ntf.offer_withdrawn_driver` is the message `OfferWithdrawn` of PLAN-18, and its words belong to the app.
- Every other row of the release waits for its plan. `ntf.trip_code_rider` waits for PLAN-20.

### 3.2 How a notification begins

- **The module `Messaging` hears the events of the other modules.** No module calls it to tell somebody something. A later plan adds a kind with its row, its two texts and a handler of an event.
- One event makes one notification for a person, also when the event comes twice.
- The notification stands in the database when its event counts as handled. So a restart loses none (F-12 BR-2).
- **No trip waits for a notification.** What a text needs beside its event is asked once: the name of the driver from `Identity`, the arrival time from `Dispatch`, the number of the trip from `Trips`. When nobody knows it, or the question fails, the text leaves that part out (§3.3), and the event counts as handled.
- A notification keeps its text in both languages, as it was at that moment. What staff change later counts for the next ones.
- No notification holds a place, a phone number or the text of a reason.
- **A text with a code is stored nowhere.** It goes out from the request that makes the code, as the verification code does. PLAN-20 does the same with the trip code, so that one stands in no list.

### 3.3 The texts

- Each kind has one text in Arabic and one in English. The default stands in the code and in `07-notifications.md`, and a test compares the two. A text of staff takes its place (§3.14).
- `{name}` is a value that the server fills in. **A part in square brackets is left out when a value inside it is missing.**
- **A number comes with its noun, in the form that the language asks for:** «دقيقة واحدة», «دقيقتين», «5 دقائق», «11 دقيقة», "1 minute", "5 minutes". So no noun of a number stands in a text.
- An amount looks as on a page of the panel, with its code (conventions section 4).
- An arrival time is a number of whole minutes, rounded up, and at least one.
- **A reason is told in the words of the one who reads it.** The driver reads "The rider changed their mind", and not "I changed my mind". "Another reason" says nothing, so its part is left out.

These defaults change. Every other one of this plan stays as it is in `07-notifications.md`. The rows of later plans take the rule of the brackets and the rule of the nouns too:

| Kind | Arabic | English |
| --- | --- | --- |
| `ntf.otp_code` | رمز التحقق: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد. | Verification code: {code}. Valid for {minutes}. Do not share it. |
| `ntf.trip_accepted_rider` | قبِل السائق[ {driverName}] رحلتك[، ويصل خلال {minutes}]. | Your driver[ {driverName}] accepted your trip[ and arrives in {minutes}]. |
| `ntf.trip_cancelled_rider` | ألغت الإدارة رحلتك.[ السبب: {reason}.] | The company cancelled your trip.[ Reason: {reason}.] |
| `ntf.trip_cancelled_driver` | أُلغيت الرحلة.[ السبب: {reason}.] | The trip was cancelled.[ Reason: {reason}.] |
| `ntf.offer_new_driver` | رحلة جديدة[ على بعد {minutes}]. | New trip[, {minutes} away]. |
| `ntf.trip_needs_attention_staff` | الرحلة[ {tripNumber}] تحتاج إلى متابعة: {reason}. | Trip[ {tripNumber}] needs attention: {reason}. |

### 3.4 The way of a notification

| Step | When | What |
| --- | --- | --- |
| 1 | With its event | It stands in the list of its person, and `NotificationCreated` goes to his open apps |
| 2 | `cfg.messaging.push_delay_s` later, when none of his apps has received it | A push goes to each of his phones (§3.8) |
| 3 | Right after the second step, when no push could be handed over at its first try and the kind stands in `cfg.messaging.sms_events` | One SMS goes to his number (§3.12), and no push is tried any more |

- `ntf.trip_started_rider` ends with the first step.
- `ntf.driver_offline_driver` stands in the list without a message, and its push goes at once: an app that is silent hears nothing.
- An offer stands in no list (§3.7).
- While `cfg.feature.push` is off, no push goes out, not even one that waits.
- Every wait is a moment in the database. One round does what is due, every second `[proposed]` and at once when something is due.
- What became of the second step is noted. It is `Waiting` first, and then one of these: `Received`, because an app was faster. `Taken`, because a push service took it for at least one phone. `Impossible`, because push is off or no phone has a push token. `Failed`, because no service took it before its end. A kind without a second step has none of them.

### 3.5 When an app has received a notification

- **An app has received a notification when it has read it through REST.** Nothing else proves it, because the channel goes one way.
- An app reads its list when it hears `NotificationCreated`, when its channel is open again, and when the person opens the list. **It reads only what it can show:** a hidden app that cannot show a notification does not read it. PLAN-26 and PLAN-28 keep to this.
- One app of a person is enough.
- Received is not read. A person has read a notification when his app says so (§3.6).

### 3.6 The list

| Path | What it does |
| --- | --- |
| `GET /rider/notifications`, `GET /driver/notifications` | The notifications of the caller, the newest first, with `limit` and `cursor`. The answer also has `unreadCount` |
| `POST /rider/notifications/read`, `POST /driver/notifications/read` | Marks everything up to the notification that `upTo` names as read. It answers `unreadCount` |

- An item has its identifier, its kind, its text, its trip or none, its moment, and whether it is read. The text is in the language of the request, as every text of the interface.
- A notification that comes while the person reads stays unread, because the app names the newest one that it showed. An unknown one, and the one of somebody else, answer `common.not_found`.
- An app shows the text of a kind that it does not know, and a tap on it opens nothing.
- After `cfg.messaging.inbox_days` a notification is deleted (F-12 BR-4).
- This is the first list of an app with a cursor. Its form is shared, so that later lists take it.

### 3.7 An offer

- The first step of an offer is `OfferCreated` of PLAN-18. It stands in no list, and `NotificationCreated` does not come for it.
- **The app of a driver has received an offer when it has read its card** through `GET /driver/offers/current`. The module `Dispatch` notes the first time, beside the offer. The row of the offer and its version stay as they are, so this note never stands in the way of an acceptance. PLAN-44 counts N-10 from it.
- When nobody has read the card `cfg.messaging.push_delay_s` after the offer was sent, a push goes out. It goes only while the offer is open and in time, and it ends with the deadline.
- When an offer ends, no push says so. An offer never becomes an SMS.

### 3.8 The push

- It has the text in the language of the account, **without the part that names a person**. The text passes through a service outside Syria, and a locked phone shows it to everybody. So a push holds no name, no phone number, no place and no code (R-12).
- Beside the text it has the identifier of the notification, its kind, and its trip, or the offer with its deadline. So an app shows once what came on two ways (F-12 BR-5), and a tap opens the trip.
- It goes to every phone of the person that has a live session and a push token.
- It names one of two channels of Android: `messages`, or `offers` for an offer. PLAN-26 and PLAN-28 make them in the apps.
- On the phone a newer push about a trip takes the place of the older one.
- **A push has an end:** the deadline of its offer, or an hour after its event `[proposed]`. After it nobody tries again, and the service does not deliver it any more.

| What the push service says | What happens |
| --- | --- |
| It took the push | It is `Taken` |
| The app is gone from this phone, or belongs to another project | The push token is forgotten |
| It is busy, or gives no answer | It is tried again before its end, with pauses that grow, and not before the moment that the service names |
| It refuses our key, or the message itself | One line in the log says which of the two. This push is not tried again |

- A server that stops after the sending and before the note may send a push twice. Both have one name, so the phone shows one.

### 3.9 The push token

| Path | What it does |
| --- | --- |
| `PUT /devices/current/push-token` | The app brings its push token, with the name of its push service |
| `DELETE /devices/current/push-token` | The app takes it back. A second time changes nothing |

- A push token is the value by which a push service finds one app on one phone. The server does not look into it. With FCM it is the Firebase Installation ID, and not the older registration token.
- The only service of this release is `Fcm`. Another one can join later, for phones without the services of Google.
- Both paths are open to riders and drivers. The device is the one of the session, so no request names it.
- **A push token belongs to one device.** Whoever brings it takes it from every other one, so a phone that changes its owner never shows a push of the one before.
- **It goes with the session:** the step that ends a session takes it away in the same transaction, for each of the five reasons. A session whose time is over gets no push.
- An app brings it after a sign-in and at each start.
- It stands in no answer, no event, no log and no audit entry.

### 3.10 The push service

- Inside the module `Messaging` one interface hands a push over and answers with one row of the table in §3.8.
- **The test provider** sends nothing. It keeps the last 50 pushes in memory, and the page `/dev/sms` shows them below the SMS. It works in `Development` and in `Staging` while no key is there, and never in `Production`.
- **FCM** is a client of our own for the documented interface. It needs the key of a service account, `Push:ServiceAccount`, and no new package. It keeps an access token in memory until shortly before its end.
- The rules of the guide for a call to another service hold: a limit of 10 seconds `[proposed]`, a client that logs nothing, and a pause after 5 failures in a row.
- **No push service is no fault.** `Production` without a key starts and sends no push. A key that nobody can read stops nothing: the log says so once, as an error, and no push goes out.
- **No test, no trial and no rehearsal asks Google.** A made-up key is made when a test runs, and none stands in the repository.

### 3.11 The way out of an environment

- **The server of an environment still has no way to the internet.** It asks the proxy, at an address inside, and the proxy passes two questions on: the one for an access token, and the one that hands a push over. Each goes to one fixed name outside, those of §2.
- Every other path, method and name is refused there. Nobody outside reaches that address, and the proxy writes no line about a question.
- So an environment asks nobody outside but the authority of its certificate and this one push service (R-01).
- `python tools/deploy.py push-key <name> <file>` brings the key to a host. It checks the form of the file on the computer of the person and shows nothing of it. The host keeps it beside the other secrets and starts the server again. `none` in place of the file takes it away.
- `state` says whether a key is there.
- PLAN-37 opens the way to the provider of SMS in the same manner.

### 3.12 The SMS

- `cfg.messaging.sms_events` names the kinds that may go by SMS. Its default is the two codes, `ntf.otp_code` and `ntf.trip_code_rider`.
- **The verification code is always among them:** without it nobody could sign in, so the store refuses such a list. Of the other kinds it takes those of §3.1 whose ways are the channel and then a push, and `ntf.driver_offline_driver`.
- A code goes out at once, from the request that makes it. Every other kind goes by SMS as the third step alone, and at most once for a notification.
- The SMS has the text of the list.
- No text needs more than two SMS with its longest values, and a code fits into one where that is possible (C-16 BR-7).
- `ISmsSender` stays the only way of the other modules (C-16 BR-1). The provider stays the test provider until PLAN-37.

### 3.13 The alerts for staff

`TripNeedsAttention` goes to everybody who holds `perm.dispatch.trip.assign` and has the channel of the panel open.

| Reason | It comes from |
| --- | --- |
| `AssignmentNeeded` | `dispatch.trip.assignment_needed.v1` |
| `RiderNoShow`, `PaymentNotConfirmed` and `SignalLost` | `trips.trip.attention_needed.v1` |

- It holds the trip, its number, the reason, and the text in both languages. A page shows the text in the language of its reader.
- **Nothing of it is kept.** Whoever has no page open hears nothing. The list of the alerts belongs to release 3 (F-33), and the state of each trip can always be read.
- No page listens before PLAN-31.

### 3.14 The page of the texts

- `/admin/messages/texts`, for `perm.messaging.template.manage`. It is one half of S-A-24, and PLAN-37 adds the delivery.
- The list shows every kind that the code knows, in the order of `07-notifications.md`: its event in words, who reads it, its ways, both texts, and whether staff changed it. A kind cannot be added or deleted there.
- The form has both texts, the values that the kind knows with an example of each, and how the texts look with these examples: in the list, as a push, and as how many SMS.

| The server refuses a text | Why |
| --- | --- |
| With a value that the kind does not know | It could never be filled in |
| Without a value that the kind cannot do without | Without `{code}` nobody could sign in |
| With a value that may be missing and stands outside square brackets | The text would have a hole |
| With brackets that are no pair, stand inside each other, or hold no value | Nobody could say what is left out |
| With more than one line, with more than 200 characters, or for more than two SMS | A phone would cut it, and a kind of §3.12 could not go out |

- "Back to the default" is a step of its own that asks first.
- Each change writes an audit entry with both texts before and after. A stale save answers `common.version_conflict`.
- A text of staff that no longer passes the table, because a new version changed its kind, is passed over. The default counts, and the page says so.

### 3.15 Settings, messages and questions between the modules

| Setting | Default | Allowed `[proposed]` |
| --- | --- | --- |
| `cfg.messaging.push_delay_s` | 5 | 2 to 60 |
| `cfg.messaging.inbox_days` | 90 | 7 to 365 |
| `cfg.messaging.sms_events` | The two codes | §3.12 |

- No app receives one of them. The other four of `cfg.messaging.*` belong to PLAN-37.

| New | Where | What it holds |
| --- | --- | --- |
| `NotificationCreated` | The channel, to a rider or a driver | The notification, its kind, and its trip or none |
| `TripNeedsAttention` | The channel, to the panel | §3.13 |
| The name, the language and the phone number of an account | `Taxi.Shared/Identity` | §3.2, §3.8, §3.12 |
| The push tokens of an account, and that one is gone | `Taxi.Shared/Identity` | §3.8, §3.9 |
| The arrival time with which a driver took a trip, and whether an offer still waits for its driver and was received | `Taxi.Shared/Dispatch` | §3.2, §3.7 |
| The number of a trip | `Taxi.Shared/Trips` | §3.13 |

- **No message of a notification holds its text.** An app reads the list when it hears one. The text of `TripNeedsAttention` holds nothing of a person, so it travels with the message.
- A type that holds a name, a phone number, a text of a notification or a push token is a class and no record.
- The new operations of REST are six: two for each list, and two for the push token.

### 3.16 When something is away

| What | What happens |
| --- | --- |
| A restart of the server | Every wait goes on from the database |
| Two servers | One of them takes a push, and the other one passes it by |
| The channel carries nothing | The message waits. When no app reads the list meanwhile, the push goes after its delay |
| The push service is away | §3.8 |
| `Identity`, `Dispatch` or `Trips` does not know something, or fails | §3.2: that part of the text is left out |

### 3.17 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the program of the host that knows `push-key`, our images, and the release with its copy of the database, its migrations and its checks |
| `state`, `log`, and the trial of §3.18 | That the merge runs, that everything of ours is healthy, and that a notification arrives there |

- No key goes there, because there is no project at Google yet. The test provider stands in its place.
- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own.** It is one when all of this holds: at least as many of its containers run as before, no more of them have ended than before, none is unhealthy, each one that stayed is in the state in which it was, no network, no volume and no port is gone, and nothing of ours was at work there since the last picture. This replaces the condition of PLAN-18 section 3.16 that every new container runs, because a job of the neighbour runs once and ends.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- This part shows one release on one host. It proves no condition of gate G0, and no push to a phone.

### 3.18 Checks

| Check | What it guards |
| --- | --- |
| Tests of the texts without a server | §3.3: the numbers at 1, 2, 3, 10, 11, 100 and 103, each part that is left out, each reason for each reader, the limits of §3.14 |
| Tests of each kind with the event that begins it, under two cultures | §3.1 and §3.2: who is told, and who is not |
| Tests of a notification whose questions fail, with more events of the same trip behind it | No trip waits |
| Tests of the lists and of the push token, as another account too | §3.6 and §3.9 |
| Tests of the round with a moved clock and a played push service | §3.4, §3.5, §3.7 and §3.8 |
| Tests of the client of FCM against a played service that checks the signature | §3.10, each answer of the documentation |
| Tests of the alerts with staff of every role connected | §3.13 |
| Tests of the page | §3.14 |
| Tests with two servers, and with one that stops between the sending and the note | §3.16 |
| Tests of the stage `deploy` with a played service outside | §3.11: two questions pass, and nothing else |
| **A trial with the code of the apps:** a driver brings a made-up push token, goes online, sends one place and falls silent. When his presence has ended, his list has one unread notification, in both languages, and the page of the team shows the push without a name. He marks it as read | The whole way at a running server, on the computer and in the test environment |
| A test that reads the log, the events, the messages, the audit entries and the rows | No text of a notification, no push token, no name and no key where none belongs |
| The two rehearsals | The proxy, the command `push-key` and the trial in a box |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.19 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Notification | الإشعار | A short text about one event, for one person |
| Notification list | قائمة الإشعارات | The notifications of one person, which the server keeps for the days of its setting |
| Notification text | نص الإشعار | The two texts of a kind, with their values and the parts that can be left out |
| Received | وصل إلى التطبيق | An app of the person has read the notification from the server |
| Unread | غير مقروء | The person has not seen the notification in his list yet |
| Push | إشعار الهاتف | A notification that a push service brings to a phone, also while the app is closed |
| Push token | رمز الإشعار | The value by which a push service finds one app on one phone |
| Push service | خدمة إشعارات الهاتف | Who brings a push to a phone. FCM is the only one of the first release |
| Alert | التنبيه | What an open page of the panel hears at once about something that needs staff |

These names are fixed: the kinds of §3.1, `NotificationCreated` and `TripNeedsAttention` with its four reasons, the six operations with their paths, the five states of a push in §3.4, the service `Fcm`, the two channels `messages` and `offers`, `Push:ServiceAccount`, the command `push-key`, the address `/admin/messages/texts`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Messaging` | The notifications with their tables, the texts, the handlers of the events, the round, the four paths of the lists, the push services, the third step, the alerts for staff, the settings, the removal, and the second part of the page `/dev/sms`, with its migrations |
| `src/Taxi.Modules.Identity` | The push token of a device with its two paths, and what other modules may ask of an account, with a migration |
| `src/Taxi.Modules.Dispatch` | The note that a card was read, with a migration, and the two answers of §3.15 |
| `src/Taxi.Modules.Trips` | The number of a trip for another module. No step and no table changes |
| `src/Taxi.Modules.Admin` | The page of the texts |
| `src/Taxi.Shared` | The questions and the messages of §3.15, the form of a list with a cursor, a setting that holds a list, and the words of a reason for each reader |
| `deploy/`, `tools/deploy.py` with its parts and their tests | The way out through the proxy, and the command `push-key` |
| `tools/live_trial.py`, `packages/core/tool/` | The trial of the notifications |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | Six new operations, two new events, and the client that is written from them |
| `tests/` | The tests of §3.18, and the two older tests made steady |
| `docs/dev/README.md` | Sections 2, 3, 7, 8 and 11: a notification and a new kind, a text, a list with a cursor, a push and its token, the push service, the trial, the way out of an environment and its key |
| `docs/spec/`, `docs/DECISIONS.md` | The notifications, the conventions, the settings, the glossary, the screens, F-12, C-16, C-02, F-05, F-06, F-08, F-09 and F-16 as they are built, R-01 and R-12 with what this plan built, the decisions of this plan, and the new questions |
| `reports/` | `plan19-progress.md` and `plan19-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-19-a | Before any change `main` equals `origin/main`, `afc0e41` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-19-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it, and read the documentation of FCM of that day | The progress log |
| AC-19-c | The three settings of §3.15 are declared with their limits. A list without the verification code, with an unknown kind, with one that §3.12 does not allow, or with a kind twice is refused. The kinds, the ways and the texts in the code are those of `07-notifications.md` | Tests |
| AC-19-d | Each of the first ten kinds of §3.1 begins with its event, for the person of its row and for nobody else, and once when the event comes twice (F-05/AC-4, F-08/AC-4, F-08/AC-6 and F-16/AC-11 at the notification) | Tests |
| AC-19-e | No trip waits for a notification: when a name, an arrival time or a number is unknown, when each of these questions fails, and when a text of staff does not count, the notification begins, and the later events of the trip are handled at once | Tests |
| AC-19-f | The texts follow §3.3 in both languages and under both cultures: the numbers with their nouns, the parts that are left out, the amount, the minutes, and each of the reasons in the words of each reader (F-12/AC-3) | Tests |
| AC-19-g | The lists follow §3.6 for a rider and for a driver and for nobody else: the order, the cursor through three pages, the language of the request, the number of the unread ones, reading up to one of them while another one comes, the record of somebody else, and the removal after its days (F-12 BR-4) | Tests, with a moved clock |
| AC-19-h | With an app that is connected, `NotificationCreated` arrives within 2 seconds after the step of the trip, holds no text, and the list has one new unread item (F-12/AC-1 at the server) | A test that lets the server run by itself |
| AC-19-i | A notification that an app read in time gets no push. One that nobody read gets one push after the delay and stands in the list once (F-12/AC-2 and F-12/AC-4 at the server). Each of the five states of §3.4 is reached | Tests, with a moved clock |
| AC-19-j | An offer whose card was read gets no push. Another one gets it after the delay, with the time that is left, and none after its end (F-06/AC-4 at the server). In 1,000 acceptances beside a reading of the card none fails or waits because of the note | Tests |
| AC-19-k | A driver who falls silent has one unread notification in his list, and his push goes at once, without a message on the channel (F-06/AC-6) | Tests |
| AC-19-l | A push holds exactly what §3.8 says, goes to each phone with a live session and a push token and to no other one, names its channel and its end, and none goes out while the flag is off | Tests that read what the played service got |
| AC-19-m | The push token follows §3.9: it is taken from every other device, goes with the session for each of the five reasons and with its time, and stands in no answer. Two apps that bring one token at one moment leave it with one device | Tests |
| AC-19-n | The client of FCM signs what the documentation asks for, keeps an access token until shortly before its end, sends exactly the documented fields, and turns each answer of the documentation into its row of §3.8. Without a key the test provider works in `Staging`, and `Production` starts and sends none. A key that cannot be read stops nothing | Tests against a played service |
| AC-19-o | With the default of the setting only a code goes by SMS. A kind that staff added goes by SMS once when no push was handed over, and not at all when one was, or when an app was faster. The verification code goes out as before, with its new text | Tests |
| AC-19-p | `TripNeedsAttention` reaches everybody who holds `perm.dispatch.trip.assign` and nobody else, for each of the four reasons, once for an event, with the number of the trip and the text in both languages (C-02/AC-6 and F-09/AC-5 at the message) | Tests with each of the five roles |
| AC-19-q | The page of the texts follows §3.14 for each of the five roles: the list, the form with its examples, each refusal of the table, a stale save, the way back to the default, the audit entry, and the next notification with the new text | Tests |
| AC-19-r | After a restart every wait goes on. Two servers hand a push over once, in 100 meetings. A server that stops between the sending and the note leads to at most one more push with the same name. The removal deletes what is too old and nothing else | Tests |
| AC-19-s | From inside an environment the two questions reach a played service outside through the proxy, and every other path, method and name is refused. Nobody outside reaches that address, the server still has no way out of its own, and the log of the proxy has no line about it. `push-key` brings a made-up key, refuses a file that is none, shows nothing of it and takes it away again | The stage `deploy`, and the tests of the tools |
| AC-19-t | The trial of the notifications passes on the computer. Both rehearsals pass from nothing with it, and with `push-key` in one of them | The trial, and the two rehearsals with their times |
| AC-19-u | No text of a notification, no push token, no name, no phone number, no place and no part of a key stands in the log, in an event, in a message of the channel or in an audit entry. Two things are allowed: the text of an alert in its message (§3.13), and the texts of staff in their audit entry | A test that reads them |
| AC-19-v | The descriptions have six new operations and two new events of the channel, and no other change, and the client has them | The differences, and the stage `apps` |
| AC-19-w | No screen of an app changed, no permission and no role, no step of a trip, and no result of an offer. The new migrations add. The two older tests of §2 pass 20 times in a row. After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, and the numbers in the progress log |
| AC-19-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-19-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-19-z | The test environment runs the merge of this plan, as §3.17 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trial of the notifications passed there. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.17 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The project at Google with its key, and the first push to a real phone | The owner makes the project before PLAN-26. PLAN-26 tries the first push |
| The library of FCM in the apps, the question for the permission, the channels of Android, the sound, and what a tap opens | PLAN-26 for the rider, PLAN-28 for the driver |
| The screens of the lists, S-R-15 and S-D-14, with their number of unread ones | PLAN-26 |
| The notification that a hidden driver app shows by itself for an offer | PLAN-28 |
| The trip code, its SMS and its message | PLAN-20 |
| The deletion of the list and of the push tokens with an account | PLAN-22, F-12 BR-8 |
| The pages that show `TripNeedsAttention` | PLAN-31 and PLAN-32 |
| The kinds of a permit, a suspension, a handover, a complaint and a document | PLAN-33, PLAN-35, PLAN-38 and PLAN-39 |
| The real provider of SMS, its delivery reports, the fallback, the alarm about failures, and the other half of S-A-24 | PLAN-37 |
| The page of the settings | PLAN-31 |
| What an iPhone needs beside this | `Q-14`, with the app for it |
| Announcements, and a list of the alerts for staff | Release 3, F-33 |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-19)`.

1. The tables of the notifications, of their waits and of the texts of staff, their indexes, and how many migrations there are.
2. How a text is read and filled in, where the values with their forms stand, and at which moment the text of a push is made.
3. The words of each reason for each reader, the words of the four reasons for staff, and the sentence for each event on the page of the texts.
4. The round: its pause, its signal, how many pushes go side by side, and how a server takes one so that no connection to the database waits for a push service.
5. The shape of the four questions between the modules in §3.15, and how a question that fails is told from one without an answer.
6. The shared form of a list with a cursor, what a cursor holds, the names of the six operations, and the fields of an item.
7. Where the module `Dispatch` keeps the note that a card was read.
8. Where the push token stands, how long it may be, and how it leaves another device.
9. The fields of a push for FCM: what stands in `notification`, in `android` and in `data`, its name on the phone, and the pauses between two tries.
10. The client of FCM: how it signs, when it asks for a new access token, and how it tells a refusal of the message from one of the installation.
11. The address inside the proxy with its two paths, and where the two names outside stand, so that a test can play them.
12. The form of `push-key`, what it checks on the computer, and the words of `state`.
13. The form of a setting that holds a list, as text and in the code.
14. The fields and the `sequence` of the two messages.
15. The page of the texts: with the parts of a kind of record or alone, and how it shows its examples without a script.
16. The trial: its name, where it runs beside the others, and how the page `/dev/sms` shows a push without changing what its three readers find.
17. A limit that is marked `[proposed]` in §3 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A notification holds back a trip, for every module | §3.2 leaves out what is missing, and AC-19-e lets every question fail with more events behind it |
| Somebody gets a thing twice, or not at all | One event makes one notification, the app knows it by its identifier, and the list has it in every case |
| A push shows something of a person to others | §3.8 leaves the name out, the check of the texts knows only the values of a kind, and AC-19-l reads what the service got |
| A phone changes its owner and shows a push of the one before | A push token belongs to one device and goes with the session |
| FCM changes, or does not work in Syria | One interface hides it, nothing waits for it, the list and the channel work without it, and PLAN-26 tries it with a phone before a screen relies on it |
| Staff break a text, and nobody can sign in | The table of §3.14, the examples on the page, and one step back to the default |
| A setting sends SMS for everything | Only a kind that staff add goes by SMS, once for a notification, and only when no push was handed over |
| The way out opens more than two questions | Fixed names, one address that nobody outside reaches, and tests that ask for everything else |
| The key of the project gets out | It lives in one file on the host, no command shows it, no test uses a real one, and every request is searched for secrets |
| The page `/dev/sms` changes, and no trial finds its code | P-2 reads its three readers, and all trials run with the new page |
| Each event of a trip takes longer, because one more module hears it | A handler asks each module once and writes once, and the final report says what it adds |
| The release meets a change of the neighbour, or fails | §3.17 says which change is accepted with the word of the owner, a release that fails goes back by itself, and everything else waits for him |
