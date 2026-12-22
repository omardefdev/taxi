# F-33 — Announcements to both apps; notification center

| Field | Value |
| --- | --- |
| ID | F-33 |
| Arabic name | الإعلانات للتطبيقين ومركز التنبيهات |
| Release | 3 |
| Surfaces | A |
| Modules | Messaging, Admin |
| Plans | 69 |
| Parity basis | Row 33 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-33.1 Announcements: staff write a message for riders, drivers or both, and the apps show it for a period.
- F-33.2 Notification center: staff find all alerts of the panel in one list.

## 2. Actors and preconditions

- Staff with `perm.messaging.announcement.manage` or `perm.messaging.alert.view`.
- `cfg.feature.announcements` is on for the announcements.

## 3. Main flow

**Announcement**

1. Staff write a title and a text in Arabic and English, and choose audience, kind, start and end.
2. A preview shows the announcement in both languages.
3. Staff publish it. The apps show it from the start time and get `ntf.announcement_user`.
4. At the end time it disappears from the apps.

**Notification center**

1. A staff member opens the bell in the panel and sees the alerts for their permissions, the newest first.
2. A click opens the related page and marks the alert as read.

## 4. Alternate and failure flows

- The English text is missing: the panel does not publish.
- The limit of active announcements is reached: the panel names the active ones.
- Staff stop an announcement early: it disappears from the apps at their next refresh.
- An alert belongs to something that is already settled: it stays in the list, marked as settled.

## 5. Business rules

- **BR-1** (F-33.1) — An announcement has a title, a text, an audience (riders, drivers or both), a start and an end.
- **BR-2** (F-33.1) [proposed] — An audience sees at most `cfg.announcement.max_active` announcements at the same time.
- **BR-3** (F-33.1) [proposed] — The kinds are "Service information" and "Promotion". A rider who switched promotional messages off gets no push for a promotion.
- **BR-4** (F-33.1) [proposed] — An announcement about a price or a promotion names the approval reference (C-08).
- **BR-5** (F-33.1) [proposed] — A published text is not edited. Staff stop it and publish a new one.
- **BR-6** (F-33.1) [proposed] — An announcement never covers the screen of an open trip or an offer.
- **BR-7** (F-33.2) — The center collects the staff alerts of [07-notifications.md](../07-notifications.md). A staff member sees only alerts for permissions that they hold.
- **BR-8** (F-33.2) [proposed] — Read or unread belongs to each staff member. An open SOS alert stays on top until it is closed.
- **BR-9** (F-33.2) [proposed] — Alerts are kept for `cfg.messaging.inbox_days`.

## 6. Data

- `Announcement`: titles, texts, audience, kind, start, end, author.
- The staff alert with its read marks is a new entity.

## 7. Interfaces

- `/admin/announcements`, `/admin/alerts`
- `GET /rider/announcements`, `GET /driver/announcements`
- AdminHub `StaffAlertCreated`. RiderHub and DriverHub `NotificationCreated`

## 8. Permissions

- `perm.messaging.announcement.manage`, `perm.messaging.alert.view`

## 9. Settings

- `cfg.feature.announcements`, `cfg.announcement.max_active`, `cfg.messaging.inbox_days`

## 10. Acceptance criteria

- **F-33/AC-1** (F-33.1) — Given an announcement for drivers, when it is published, then the driver app shows it and the rider app does not.
- **F-33/AC-2** (F-33.1) — Given an announcement with an end at 18:00, when it is 18:01, then neither app shows it after its next refresh.
- **F-33/AC-3** (F-33.1) — Given 3 active announcements for riders, when staff publish a fourth for the same period, then it is refused and the panel lists the three.
- **F-33/AC-4** (F-33.1) — Given a rider app in English, when an announcement is shown, then title and text are the English ones.
- **F-33/AC-5** (F-33.1) — Given a driver with an open offer, when an announcement is published, then the offer card stays in front.
- **F-33/AC-6** (F-33.2) — Given a new complaint and a member of customer service, when they open the center, then the alert is on top and a click opens the complaint.
- **F-33/AC-7** (F-33.2) — Given an accountant without the permission for complaints, when they open the center, then no complaint alert is in the list.
- **F-33/AC-8** (F-33.2) — Given an alert that one staff member has read, when another one opens the center, then it is still unread for them.

## 11. Out of scope

- Advertising for other companies.
- Announcements by SMS or e-mail.

## 12. Open questions

- `Q-60` confirms the kinds, the limits and the audience.
