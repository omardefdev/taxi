# F-12 — Notifications; account deletion from the app

| Field | Value |
| --- | --- |
| ID | F-12 |
| Arabic name | الإشعارات، وحذف الحساب من التطبيق |
| Release | 1 |
| Surfaces | R |
| Modules | Messaging, Identity |
| Plans | 19, 22, 26 |
| Parity basis | Row 12 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-12.1 Notifications: the rider is told about every step of the trip and finds the messages in a list.
- F-12.2 Account deletion: the rider closes the account from the app, without contacting the company.

The notification service of F-12.1 also serves the driver app and the staff. Their events are in [07-notifications.md](../07-notifications.md).

## 2. Actors and preconditions

- Rider, signed in.
- For the deletion: no open trip.

## 3. Main flow

**Notifications**

1. An event of a trip is written to the Outbox with the change itself.
2. The service writes the notification into the list of its person and tells the open apps on the realtime channel. When no app has read it after a short time, a push message follows, by the rules of the event.
3. The app reads its list, shows the notification, and has the counter of the unread items from the server.

**Account deletion**

1. The rider opens the profile and chooses «حذف الحساب».
2. The app explains what is deleted and what is kept.
3. The rider confirms with a new verification code.
4. The server anonymises the account and ends all sessions.

## 4. Alternate and failure flows

- The app is closed: the push message arrives. A tap opens the related trip.
- Push is off or not available: the rider sees the message in the list at the next opening. Trip offers and trip steps never depend on push alone.
- The rider refused the notification permission: the app works, and the list still fills.
- The rider has an open trip: the deletion is refused with `identity.open_trip_exists`.
- Wrong code at the deletion: nothing changes. A code that was sent for a sign-in deletes no account, and a deletion code opens no session.
- The number of a request without a session has no rider: the answer is the same, and no message goes out.
- The server cannot find out whether a trip is open: `common.temporarily_unavailable`, nothing changes, and the code still works.
- A blocked rider has no session: the deletion works with the phone number and a new verification code.

## 5. Business rules

- **BR-1** (F-12.1) — The order of channels is realtime, push, SMS. SMS is used only for the events in `cfg.messaging.sms_events`.
- **BR-2** (F-12.1) — An event is never lost when the server restarts, because it is in the Outbox.
- **BR-3** (F-12.1) [proposed] — Push is sent when no app of the person has read the notification from the server within `cfg.messaging.push_delay_s`, and only while `cfg.feature.push` is on. It goes to every phone of the person with a session and a push token.
- **BR-4** (F-12.1) [proposed] — The list keeps notifications for `cfg.messaging.inbox_days`.
- **BR-5** (F-12.1) [proposed] — The same event is shown once, even when it arrives on two channels. It makes one notification, whose identifier stands in the list, in the realtime event and in the push.
- **BR-6** (F-12.1) — Texts exist in Arabic and English and follow the language of the account. The list keeps both and follows the language of the request.
- **BR-7** (F-12.2) — The deletion replaces the name and the phone number with values that identify nobody. Trips and financial records stay.
- **BR-8** (F-12.2) [proposed] — Saved addresses, devices, push tokens, sessions and the notification list are deleted at once.
- **BR-9** (F-12.2) [proposed] — The deletion cannot be undone. The same number can register again as a new account without the old history.
- **BR-10** (F-12.2) [proposed] — A blocked rider can delete the account, without a session and with a verification code. A one-way fingerprint of the number keeps the block for a new registration.
- **BR-11** (F-12.2) [proposed] — The deletion code is a verification code with a purpose of its own and an SMS that says what it does. It follows the length, the time, the attempts and the limit of F-01, and its messages count together with those of a sign-in.
- **BR-12** (F-12.2) [proposed] — An open trip is named only after the right code. Nobody else learns of it.
- **BR-13** (F-12.2) [proposed] — The deletion does not set the limit of the messages back. The fingerprint keeps the moments that count, and goes after a day unless it keeps a block.

## 6. Data

- `Rider`: phone, name, language, status, and the moment of the deletion. The phone is empty then, and only then. `Device`: push token.
- The number fingerprint: a hash of the number with the number key, whether the account was blocked, the moments of the messages that count, and the moment of the deletion. It is a new entity.
- `Trip`, `Payment`, `Complaint` keep the anonymised rider.
- `Notification`: its person, the kind, the event, the trip, both texts, when it was received and read, what became of its push, and when an SMS went out. It is a new entity.
- `NotificationText`: what staff wrote in place of the two texts of a kind.

## 7. Interfaces

- `GET /rider/notifications` with a cursor, `POST /rider/notifications/read`
- `GET /driver/notifications` and `POST /driver/notifications/read`, the same for the driver app
- `POST /rider/account/deletion/code` sends a deletion code to the number of the account, and `POST /rider/account/deletion` deletes it with the code
- `POST /auth/account-deletion/code` and `POST /auth/account-deletion` do the same with the phone number, for a blocked rider
- `PUT /devices/current/push-token` and `DELETE /devices/current/push-token`, for both apps
- RiderHub and DriverHub `NotificationCreated`
- `/admin/messages/texts` for the texts
- PLAN-19 built the server of F-12.1: BR-1 to BR-6, with AC-1 to AC-4 at the server, tried against a played push service. No push has reached a phone. The removal of BR-4 is built too. PLAN-20 built the trip code with its SMS, which completes AC-5 at the server. PLAN-26 brings the lists on the screens of both apps, the first real push, and the rest of AC-1 to AC-4

PLAN-22 built F-12.2 at the server and in the rider app:

- One step of the server deletes the account, with a session or with the number alone. It takes the name, the number, the sessions, the devices, the push tokens and the codes. The module Messaging removes the list when it hears `identity.rider.deleted.v1`.
- **What stays:** the trips with their events and ratings, the payments, the acceptances of the documents, and the entries of the audit log. Each names the account by its identifier. The state and the language stay in the row of the account.
- **What goes by itself:** estimates within minutes, and the kept answers of requests after `cfg.security.idempotency_ttl_h`.
- This gives AC-6, AC-8 and AC-10, and AC-7 and AC-9 as far as something exists. The report of AC-7 comes with PLAN-36. PLAN-23 added the saved addresses of BR-8 and AC-9: the database removes them in the same step as the name and the number, and the number that registers again has an empty list. PLAN-34 lets staff lift a kept block (`Q-169`).
- No person has deleted an account yet, and no SMS with such a code has reached a phone.

## 8. Permissions

- Rider: `RL-1`.
- Staff edit the texts with `perm.messaging.template.manage`.

## 9. Settings

- `cfg.messaging.sms_events`, `cfg.messaging.push_delay_s`, `cfg.messaging.inbox_days`, `cfg.feature.push`

## 10. Acceptance criteria

- **F-12/AC-1** (F-12.1) — Given the rider app is open, when the driver arrives, then the app shows `ntf.driver_arrived_rider` within 2 seconds and the list has one new unread item.
- **F-12/AC-2** (F-12.1) — Given the rider app is closed and push works, when the driver accepts, then the push message appears and a tap opens the trip.
- **F-12/AC-3** (F-12.1) — Given an account in English, when the trip is completed, then the text of `ntf.trip_completed_rider` is the English one.
- **F-12/AC-4** (F-12.1) — Given an event that arrived on the realtime channel and as push, when the rider opens the list, then it is there once.
- **F-12/AC-5** (F-12.1) — Given a trip from the request to the invoice, when it is completed, then exactly one SMS was sent, and it holds the trip code.
- **F-12/AC-6** (F-12.2) — Given a rider without an open trip, when they confirm the deletion with the correct code, then the name and the phone number are no longer stored in the account and all sessions are ended.
- **F-12/AC-7** (F-12.2) — Given a deleted account with 3 completed trips, when the accountant opens the revenue report, then the 3 trips are still in it, without a name or phone number.
- **F-12/AC-8** (F-12.2) — Given a trip in `Accepted`, when the rider asks for the deletion, then it is refused with `identity.open_trip_exists`.
- **F-12/AC-9** (F-12.2) — Given a deleted account, when its owner registers the same number, then the new account has no trips and no saved addresses.
- **F-12/AC-10** (F-12.2) — Given a blocked rider, when they confirm the deletion with the phone number and the correct code, then the account is anonymised and a new registration of the number is refused with `identity.account_blocked`.

## 11. Out of scope

- Announcements from the company, which F-33 adds.
- Deleting a driver account. Staff close it in C-03.
- What happens to a wallet balance, which F-18 defines.

## 12. Open questions

- `Q-20` asks whether the notification permission is allowed. `Q-38` covers how long data is kept.
- `Q-69` asks the authority whether a deleted account may become anonymous. The deletion is built on its default.
- `Q-167` and `Q-168` ask about the acceptances and the comment of a rating, `Q-169` and `Q-170` about a kept block, and `Q-173` about a restored backup.
