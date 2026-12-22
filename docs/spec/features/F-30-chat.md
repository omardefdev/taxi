# F-30 — Chat inside the app

| Field | Value |
| --- | --- |
| ID | F-30 |
| Arabic name | المحادثة داخل التطبيق |
| Release | 3 |
| Surfaces | R, D |
| Modules | Messaging, Trips |
| Plans | 67 |
| Parity basis | Row 30 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

Rider and driver write to each other while their trip is open. Short ready-made messages help the driver answer without typing. The chat is stored with the trip.

## 2. Actors and preconditions

- Rider and driver of a trip from `Accepted` to `AwaitingPayment`.
- `cfg.feature.chat` is on.

## 3. Main flow

1. One party opens the chat from the trip screen.
2. They choose a ready-made message or type a text.
3. The server stores the message and sends `ChatMessageReceived` to the other party.
4. If the app of the other party is in the background, `ntf.chat_message_rider` or `ntf.chat_message_driver` appears.
5. The sender sees whether the message was delivered and read.

## 4. Alternate and failure flows

- No connection: the message waits in the app with a mark and is sent later in its order. The user can remove it before that.
- The trip ends while a message waits: the message is not sent, and the app says so.
- Too many messages: `common.rate_limited`, and the text stays in the field.
- The driver cancels: the chat with this driver closes. The next driver starts with an empty chat.

## 5. Business rules

- **BR-1** — A chat belongs to one trip and one driver. Only these two parties read and write in it.
- **BR-2** — Messages are possible from `Accepted` until the trip leaves `AwaitingPayment`.
- **BR-3** [proposed] — After that, neither party can open the chat. It stays stored for complaints.
- **BR-4** [proposed] — A message is plain text with at most `cfg.chat.message_max` characters. There are no pictures, voice messages or files, because the apps may not use the camera or the microphone.
- **BR-5** [proposed] — A sender can send `cfg.chat.rate_per_min` messages in one minute.
- **BR-6** [proposed] — While the vehicle moves, the driver app offers only the ready-made messages.
- **BR-7** [proposed] — Ready-made messages are sent as a code, so each party reads them in their own language. A typed text is not translated.
- **BR-8** [proposed] — Staff can read a chat only when the trip has a complaint or an SOS alert. Every opening is in the audit log.
- **BR-9** [proposed] — A chat is kept for `cfg.retention.chat_days`. A chat that belongs to an open complaint is kept until the complaint is closed.
- **BR-10** — Message texts never appear in a technical log or in a push text.

## 6. Data

- `ChatMessage`: trip, sender, text or code, time, delivered, read.

## 7. Interfaces

- `GET /trips/{id}/messages`, `POST /trips/{id}/messages`, `POST /trips/{id}/messages/read`
- RiderHub and DriverHub `ChatMessageReceived`

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`.
- Staff: `perm.support.chat.view`.

## 9. Settings

- `cfg.feature.chat`, `cfg.chat.message_max`, `cfg.chat.rate_per_min`, `cfg.retention.chat_days`

## 10. Acceptance criteria

- **F-30/AC-1** — Given a trip in `Accepted` and both apps open, when the rider sends "I am at the gate", then the driver sees it within 2 seconds.
- **F-30/AC-2** — Given the driver app in English and the rider app in Arabic, when the driver sends the ready-made message "I have arrived", then the rider reads it in Arabic.
- **F-30/AC-3** — Given a completed trip, when the rider sends a message, then it is refused and not stored.
- **F-30/AC-4** — Given a text of 501 characters, when the user sends it, then it is refused and the app shows the limit of 500.
- **F-30/AC-5** — Given a trip without a complaint or SOS alert, when a staff member requests its chat, then access is refused.
- **F-30/AC-6** — Given a trip whose first driver cancelled, when the second driver opens the chat, then it is empty.
- **F-30/AC-7** — Given a message that was sent without a connection, when the connection returns during the trip, then the other party gets it once.
- **F-30/AC-8** — Given a driver of another trip, when they request the messages by the trip identifier, then the answer is `common.not_found`.

## 11. Out of scope

- A chat with the customer service. Complaints cover this (F-13).
- Automatic translation of typed texts.

## 12. Open questions

- `Q-56` decides who may read a chat and how long it is kept.
