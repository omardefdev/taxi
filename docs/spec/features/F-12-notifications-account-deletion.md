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
- Wrong code at the deletion: nothing changes.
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

## 6. Data

- `Rider`: phone, name, language, status. `Device`: push token.
- `Trip`, `Payment`, `Complaint` keep the anonymised rider.
- `Notification`: its person, the kind, the event, the trip, both texts, when it was received and read, what became of its push, and when an SMS went out. It is a new entity.
- `NotificationText`: what staff wrote in place of the two texts of a kind.

## 7. Interfaces

- `GET /rider/notifications` with a cursor, `POST /rider/notifications/read`
- `GET /driver/notifications` and `POST /driver/notifications/read`, the same for the driver app
- `POST /rider/account/deletion` with the verification code
- `POST /auth/account-deletion` with the phone number and the verification code, for a blocked rider
- `PUT /devices/current/push-token` and `DELETE /devices/current/push-token`, for both apps
- RiderHub and DriverHub `NotificationCreated`
- `/admin/messages/texts` for the texts
- PLAN-19 built the server of F-12.1: BR-1 to BR-6, with AC-1 to AC-4 at the server, tried against a played push service. No push has reached a phone. The removal of BR-4 is built too. PLAN-20 built the trip code with its SMS, which completes AC-5 at the server. PLAN-22 brings the whole of F-12.2, and PLAN-26 the lists on the screens of both apps, the first real push, and the rest of AC-1 to AC-4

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
- `Q-69` asks the authority whether a deleted account may become anonymous.
