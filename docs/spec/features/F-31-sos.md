# F-31 — SOS with an immediate alert to the administration

| Field | Value |
| --- | --- |
| ID | F-31 |
| Arabic name | إشارة الطوارئ بتنبيه فوري للإدارة |
| Release | 3 |
| Surfaces | R, A |
| Modules | Support, Tracking |
| Plans | 68 |
| Parity basis | Row 31 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-31.1 SOS button: the rider sends an alert from the trip screen, with the location.
- F-31.2 Handling: the panel shows the alert at once with a sound, and staff acknowledge, handle and close it.

## 2. Actors and preconditions

- Rider with a trip from `Accepted` to `AwaitingPayment`.
- Staff with `perm.support.sos.handle` who are signed in to the panel.
- `cfg.feature.sos` is on.

## 3. Main flow

1. The rider presses and holds the SOS button for `cfg.sos.hold_s`.
2. The app sends the alert with the location of the phone and offers a call to `cfg.app.support_phone`.
3. Every open page of the panel shows the alert with a sound (`ntf.sos_new_staff`): trip, rider, driver, vehicle, location and phone numbers.
4. A staff member acknowledges it. The rider gets `ntf.sos_acknowledged_rider`.
5. The staff member calls the rider, acts, writes a note and closes the alert.

## 4. Alternate and failure flows

- No data connection: the app keeps trying, says that the alert has not arrived yet, and shows the call button in front.
- The location of the phone is unknown: the last location of the driver is used and marked as such.
- Nobody acknowledges: the sound repeats every `cfg.sos.repeat_alert_s` until somebody does.
- The rider sent it by mistake: they can say so in the app. The alert stays open until staff close it.
- The trip ends or is cancelled: the alert stays open and keeps its data.

## 5. Business rules

- **BR-1** (F-31.1) [proposed] — The button works only while it is held, so that it is not pressed by accident.
- **BR-2** (F-31.1) [proposed] — One trip has one open alert. Pressing again updates the location of the same alert.
- **BR-3** (F-31.1) [proposed] — The driver app does not show that an alert was sent.
- **BR-4** (F-31.1) — The alert does not change the state of the trip.
- **BR-5** (F-31.2) — The alert reaches the panel through the realtime channel, without a reload of the page.
- **BR-6** (F-31.2) [proposed] — The states are New (جديدة), Acknowledged (مستلَمة) and Closed (مغلقة). Closing needs a note.
- **BR-7** (F-31.2) [proposed] — The first staff member who acknowledges the alert is its owner. A supervisor can take it over.
- **BR-8** (F-31.2) [proposed] — While an alert is open, the panel follows the vehicle on the map.
- **BR-9** (F-31.2) [proposed] — The system does not call the police or an ambulance. The staff member does.
- **BR-10** (F-31.2) — An alert is never deleted, and every step is in the audit log.

## 6. Data

- `SosAlert`: trip, sender, location, handling state. The owner, the note and the times are fields that BUILD-PLAN does not list.

## 7. Interfaces

- `POST /trips/{id}/sos`, `POST /trips/{id}/sos/mistake`
- AdminHub `SosAlertCreated`, RiderHub `SosStatusChanged`
- `/admin/sos`

## 8. Permissions

- Rider: `RL-1`.
- Staff: `perm.support.sos.view`, `perm.support.sos.handle`.

## 9. Settings

- `cfg.feature.sos`, `cfg.sos.hold_s`, `cfg.sos.repeat_alert_s`, `cfg.app.support_phone`

## 10. Acceptance criteria

- **F-31/AC-1** (F-31.1) — Given a trip in `InProgress`, when the rider holds the button for 3 seconds, then an alert with the trip and the location exists and the app confirms it.
- **F-31/AC-2** (F-31.1) — Given a trip in `InProgress`, when the rider taps the button for less than 3 seconds, then no alert is sent and the app explains how to use it.
- **F-31/AC-3** (F-31.1) — Given a phone without a data connection, when the rider holds the button, then the app says that the alert has not arrived and offers the call.
- **F-31/AC-4** (F-31.1) — Given a rider without an open trip, when they look at the main map, then there is no SOS button.
- **F-31/AC-5** (F-31.2) — Given a supervisor on any page of the panel, when an alert is created, then it appears with a sound within 2 seconds.
- **F-31/AC-6** (F-31.2) — Given an alert that nobody acknowledged, when 30 seconds have passed, then the sound plays again.
- **F-31/AC-7** (F-31.2) — Given a new alert, when a staff member acknowledges it, then the rider is notified and the other staff members see who has it.
- **F-31/AC-8** (F-31.2) — Given an acknowledged alert, when a staff member closes it without a note, then it is refused.
- **F-31/AC-9** (F-31.2) — Given an auditor, when they open an alert, then they can read it and have no button to acknowledge or close it.

## 11. Out of scope

- An SOS button in the driver app. The matrix names the rider and the panel.
- Sound or video recording. The apps may not use the microphone or the camera.
- A direct connection to public emergency services.

## 12. Open questions

- `Q-57` names who answers an alert, at which hours, and what they do.
