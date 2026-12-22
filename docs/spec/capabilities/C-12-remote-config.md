# C-12 — Settings and feature flags from the server, and a minimum app version

| Field | Value |
| --- | --- |
| ID | C-12 |
| Arabic name | الإعدادات وأعلام الميزات من الخادم، وفرض حد أدنى لإصدار التطبيق |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Admin, Identity |
| Plans | 04, 07 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the Flutter apps and compliance |
| Status | Proposed |

## 1. Summary

A new app version can need an approval that takes time. Therefore the apps read their settings and feature flags from the server, and the company changes them without a new version. The server can also refuse app versions that are too old.

## 2. Actors and preconditions

- `SystemAdmin` with `perm.admin.setting.manage`.
- Rider app and driver app.

## 3. Main flow

1. At the start, the app asks the server for its settings, flags and the minimum version.
2. The app shows or hides features by the flags.
3. The app asks again every `cfg.app.config_refresh_min` and when it returns to the front.
4. The administrator changes a setting in the panel. The server uses it within one minute, the apps after their next refresh.

## 4. Alternate and failure flows

- The server cannot be reached at the start: the app uses the last settings that it stored. At the first start it uses the ones inside the app.
- The app is below the minimum version: it shows the update screen with the download address and nothing else.
- The app is too old during a trip: the trip can be finished first.
- A value outside its limits is entered: the panel refuses it and shows the limits.
- The server sends a flag that the app does not know: the app ignores it.

## 5. Business rules

- **BR-1** — Every value in [06-settings.md](../06-settings.md) is stored on the server and can be changed in the panel.
- **BR-2** [proposed] — The apps receive only the settings that they need. No secret and no internal limit is among them.
- **BR-3** — A flag hides a feature in the app, and the server refuses its requests as well.
- **BR-4** [proposed] — The flag of an unfinished feature is off.
- **BR-5** — The minimum version is set per app and platform with `cfg.app.min_version_rider` and `cfg.app.min_version_driver`.
- **BR-6** [proposed] — The minimum version never interrupts an open trip.
- **BR-7** [proposed] — A minimum version above the newest released version is refused.
- **BR-8** — Every change is in the audit log with the value before and after.
- **BR-9** [proposed] — The help button of both apps uses `cfg.app.support_phone` and is hidden while it is empty.

## 6. Data

- The setting (key, value, scope, limits) and the feature flag are new entities.
- `Device`: app version.

## 7. Interfaces

- `GET /public/app-config` with app, version and platform
- The headers `X-App`, `X-App-Version` and `X-App-Platform` on every request
- `/admin/settings`, `/admin/settings/flags`

## 8. Permissions

- `perm.admin.setting.view`, `perm.admin.setting.manage`

## 9. Settings

- `cfg.app.min_version_rider`, `cfg.app.min_version_driver`, `cfg.app.latest_version_rider`, `cfg.app.latest_version_driver`, `cfg.app.download_url_rider`, `cfg.app.download_url_driver`, `cfg.app.config_refresh_min`, `cfg.app.support_phone`, `cfg.feature.push`

## 10. Acceptance criteria

- **C-12/AC-1** — Given the administrator changes the support phone number, when a rider opens the app again, then the help button uses the new number without an app update.
- **C-12/AC-2** — Given a minimum version of 1.2.0, when a rider opens version 1.1.9, then only the update screen is shown.
- **C-12/AC-3** — Given a driver with version 1.1.9 and a trip in `InProgress`, when the minimum becomes 1.2.0, then the driver can end the trip and confirm the cash, and the update screen follows.
- **C-12/AC-4** — Given a flag that is off, when the request of this feature is sent directly to the server, then it is refused.
- **C-12/AC-5** — Given a phone without a connection, when the app starts, then it uses the last stored settings.
- **C-12/AC-6** — Given the answer of the settings request, when it is searched, then it contains no key of a provider and no limit of the sign-in.
- **C-12/AC-7** — Given a supervisor, when they send a change of `cfg.app.support_phone`, then it is refused with `common.permission_denied`.
- **C-12/AC-8** — Given an offer deadline with the test limits 5 and 60 seconds, when the administrator enters 0, then it is refused and the page shows "5 to 60".

## 11. Out of scope

- Different settings for a part of the riders as a test.
- Loading new program code into the installed app.

## 12. Open questions

- `Q-19` asks whether an update of the server needs an approval. `Q-43` gives the support phone number.
