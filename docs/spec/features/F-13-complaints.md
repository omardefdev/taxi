# F-13 — Complaint form inside the app

| Field | Value |
| --- | --- |
| ID | F-13 |
| Arabic name | نموذج الشكوى داخل التطبيق |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Support, Messaging |
| Plans | 38 |
| Parity basis | Row 13 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

A rider or a driver sends a complaint from the app at any time of day and gets a tracking number. Staff handle it in a queue, reply and close it. The sender follows it in the app or on the public page (C-07).

## 2. Actors and preconditions

- Rider or driver, signed in.
- Staff with `perm.support.complaint.view` or `perm.support.complaint.handle`.

## 3. Main flow

1. The user opens the complaint form from the menu or from a past trip. From a trip, the trip is filled in.
2. The user chooses a type and writes the text.
3. The server creates the complaint with a tracking number and sends `ntf.complaint_received_user`.
4. The panel shows the complaint in the queue, and the staff get `ntf.complaint_new_staff`.
5. A staff member takes it, writes a reply and changes the status. The sender gets `ntf.complaint_updated_user`.
6. The staff member closes the complaint.

## 4. Alternate and failure flows

- The text is empty or too long: the form shows the limit and sends nothing.
- No connection: the app keeps the draft and sends nothing until the user presses the button again.
- The sender adds something to an open complaint: the text is added to the same complaint.
- The sender deleted the account: the complaint stays without a name, and the reply is visible on the public page.
- Nobody replied within `cfg.support.complaint_reply_h`: the complaint is marked as late in the queue.

## 5. Business rules

- **BR-1** — The form is available in both apps, at all hours.
- **BR-2** — A complaint has a tracking number, a sender, an optional trip, a type, a text, a status and a reply.
- **BR-3** [proposed] — Types for riders: driver behaviour (تعامل السائق), driving and safety (القيادة والسلامة), fare and payment (الأجرة والدفع), vehicle (المركبة), lost item (غرض مفقود), app (التطبيق), other (أخرى).
- **BR-4** [proposed] — Types for drivers: rider behaviour (تعامل الزبون), fare and cash (الأجرة والنقد), app (التطبيق), other (أخرى).
- **BR-5** [proposed] — The status goes from New (جديدة) to In progress (قيد المعالجة) to Answered (تم الرد) to Closed (مغلقة). A closed complaint can be opened again by staff, with a reason.
- **BR-6** [proposed] — The tracking number has 10 characters that cannot be guessed from another number.
- **BR-7** [proposed] — The text has at most `cfg.support.complaint_text_max` characters. Pictures cannot be attached, because the apps may not use the camera.
- **BR-8** — Staff can filter the queue by status, type and period, and can print a report of complaints.
- **BR-9** [proposed] — A complaint is never deleted. Every change is in the audit log.
- **BR-10** [proposed] — A driver never sees a complaint about them in the app. Staff speak to the driver.

## 6. Data

- `Complaint`: tracking number, sender, trip, type, text, status, reply.
- The messages and status changes of a complaint need a new entity.

## 7. Interfaces

- `POST /complaints`, `GET /complaints`, `GET /complaints/{id}`, `POST /complaints/{id}/messages`
- `GET /public/complaints/{trackingNumber}` (C-07)
- `/admin/complaints`, with the printed report
- AdminHub `ComplaintCreated`

## 8. Permissions

- Rider: `RL-1`. Driver: `RL-2`, and only their own complaints.
- Staff: `perm.support.complaint.view`, `perm.support.complaint.handle`.

## 9. Settings

- `cfg.support.complaint_reply_h`, `cfg.support.complaint_text_max`

## 10. Acceptance criteria

- **F-13/AC-1** — Given a completed trip, when the rider sends a complaint of the type "Lost item" from it, then a complaint with this trip and a tracking number exists and the rider sees the number.
- **F-13/AC-2** — Given a signed-in driver, when they send a complaint of the type "Fare and cash", then it appears in the same queue of the panel, marked as sent by a driver.
- **F-13/AC-3** — Given the panel is open, when a complaint is created, then it appears in the queue within 5 seconds without a reload.
- **F-13/AC-4** — Given an open complaint, when a staff member replies, then its status is "Answered" and the sender gets `ntf.complaint_updated_user`.
- **F-13/AC-5** — Given a text of 2,001 characters, when the user sends it, then nothing is created and the form shows the limit of 2,000.
- **F-13/AC-6** — Given a complaint of another user, when a rider requests it by its identifier, then the answer is `common.not_found`.
- **F-13/AC-7** — Given an auditor, when they open a complaint, then they can read it and there is no reply button.
- **F-13/AC-8** — Given a complaint without a reply for 25 hours, when staff open the queue, then it is marked as late.
- **F-13/AC-9** — Given a filter by one month and the status "Closed", when staff print the report, then it lists exactly the complaints of the filter in Arabic.

## 11. Out of scope

- Refunds that follow a complaint, which F-18 adds.
- Reading the chat of the trip, which F-30 adds.

## 12. Open questions

- `Q-09` confirms the types. `Q-25` confirms the form in the driver app. `Q-41` sets the time to reply.
