# C-11 — Security controls of accounts, requests and devices

| Field | Value |
| --- | --- |
| ID | C-11 |
| Arabic name | ضوابط الأمان: التسجيل والجلسات والصلاحيات وتحديد المعدل والموقع الوهمي |
| Release | 1 |
| Surfaces | R, D, A, P |
| Modules | Identity, Tracking, Admin |
| Plans | 05, 06, 17, 41 |
| Parity basis | Above the matrix. BUILD-PLAN, section on security and compliance |
| Status | Proposed |

## 1. Summary

- C-11.1 Accounts and sessions: who can sign in, and how long a session lives.
- C-11.2 Requests: who may read or change a record, and how often.
- C-11.3 Devices and fields: false locations, sensitive fields, and the permissions of the apps.

## 2. Actors and preconditions

- Everybody who uses the system. The controls work on the server and need no action.

## 3. Main flow

1. A user signs in with a verification code, or a staff member with a password and a second step.
2. Each request carries a short-lived access token or the session of the panel.
3. The server checks the token, the permission and the record, and then the rate limit.
4. Locations are checked before they are used.

## 4. Alternate and failure flows

- The access token has ended: the app renews it with the refresh token, without a word to the user.
- An old refresh token is used again: the session of the device ends, and the user signs in again.
- A user asks for a record of somebody else: `common.not_found`.
- A false location arrives: it is stored with its verdict and used for nothing, and staff see a mark on the driver.
- The limit is reached: `common.rate_limited` with the time to wait.

## 5. Business rules

- **BR-1** (C-11.1) — Only Syrian mobile numbers that start with `cfg.auth.phone_prefix` can sign in.
- **BR-2** (C-11.1) — A verification code follows `cfg.auth.otp_length`, `cfg.auth.otp_ttl_s`, `cfg.auth.otp_max_attempts`, `cfg.auth.otp_max_sends` and `cfg.auth.otp_send_window_min`, and is stored as a hash.
- **BR-3** (C-11.1) — An access token lives for `cfg.auth.access_token_min`. The refresh token rotates and is bound to the device, for `cfg.auth.refresh_token_days`.
- **BR-4** (C-11.1) — Staff use a password and a second step. After `cfg.auth.staff_lockout_attempts` failed attempts the account is locked for `cfg.auth.staff_lockout_min`. [proposed] A session without action ends after `cfg.auth.staff_idle_min`.
- **BR-5** (C-11.2) — Every request is checked against the permission or the record-level rule on the server ([04-roles-permissions.md](../04-roles-permissions.md)).
- **BR-6** (C-11.2) — Limits apply at the reverse proxy, on verification codes and on trip requests. [proposed] A user has `cfg.security.api_rate_per_min` requests per minute and `cfg.security.trip_requests_per_h` trip requests per hour. Location batches have their own limit.
- **BR-7** (C-11.2) — Every connection uses TLS. Secrets are kept outside the repository.
- **BR-8** (C-11.3) — A mock location is refused while `cfg.security.mock_location_block` is on. A point also fails when its accuracy is worse than `cfg.tracking.max_accuracy_m` or it needs a speed above `cfg.tracking.max_speed_kmh`.
- **BR-9** (C-11.3) [proposed] — After 3 mock locations in 10 minutes, the driver is taken offline and staff see the reason. An open trip continues.
- **BR-10** (C-11.3) — Phone, code and password fields have no automatic completion and no keyboard memory. Passwords and codes are hidden while they are typed, and no button shows them.
- **BR-11** (C-11.3) — The apps ask only for location, phone and storage. They never ask for contacts, camera or microphone. The notification permission depends on `Q-20`.
- **BR-12** (C-11.3) [proposed] — The checks run in one order, and the first that fails gives the verdict: `Clock`, `Mock`, `Accuracy`, `Speed`. The numbers of the clock and of the speed are in F-07.

## 6. Data

- `OtpCode`, `Device`, `StaffUser`, `Role`, `LocationPing`, `AuditLog`. The session is a new entity.

## 7. Interfaces

- All paths of [02-conventions.md](../02-conventions.md), above all `/auth`, `POST /trips` and `POST /driver/locations`
- `/admin/sign-in`
- PLAN-22 built the deletion code. A code serves one purpose, a sign-in or a deletion, and both follow BR-2 and share the limit of a number. The path that asks for one without a session has the limit of the proxy together with the sign-in, and says to nobody whether a number has an account
- PLAN-17 built the checks of C-11.3: BR-8 and BR-12, AC-8, and the first half of AC-7. The verdict of every point is in the table, and the command `location-report` counts them. PLAN-31 or PLAN-33 shows staff the mark, PLAN-41 builds BR-9 and the limit for batches of BR-6

## 8. Permissions

- The rules `RL-1` to `RL-9` and every permission of the list. `perm.admin.setting.manage` changes the limits.

## 9. Settings

- `cfg.auth.phone_prefix`, `cfg.auth.otp_length`, `cfg.auth.otp_ttl_s`, `cfg.auth.otp_max_attempts`, `cfg.auth.otp_max_sends`, `cfg.auth.otp_send_window_min`
- `cfg.auth.access_token_min`, `cfg.auth.refresh_token_days`, `cfg.auth.staff_lockout_attempts`, `cfg.auth.staff_lockout_min`, `cfg.auth.staff_idle_min`
- `cfg.security.api_rate_per_min`, `cfg.security.trip_requests_per_h`, `cfg.security.mock_location_block`, `cfg.tracking.max_accuracy_m`, `cfg.tracking.max_speed_kmh`

## 10. Acceptance criteria

- **C-11/AC-1** (C-11.1) — Given an access token that is 16 minutes old, when it is used, then the answer is `identity.session_expired`, and the app renews it without a new sign-in.
- **C-11/AC-2** (C-11.1) — Given a refresh token that was already used, when it is used again, then the session of the device ends.
- **C-11/AC-3** (C-11.1) — Given a staff account, when the correct password is entered without the second step, then no page of the panel opens.
- **C-11/AC-4** (C-11.2) — Given two riders with trips, when each interface with an identifier is called for the other rider's record, then every answer is `common.not_found`.
- **C-11/AC-5** (C-11.2) — Given a user with 120 requests in the last minute, when they send another one, then the answer is `common.rate_limited`, and after the waiting time it works again.
- **C-11/AC-6** (C-11.2) — Given a request without TLS, when it reaches the server, then no data is returned over the open connection.
- **C-11/AC-7** (C-11.3) — Given a driver app that reports a mock location, when the point arrives, then the position on the map does not change and staff see the mark.
- **C-11/AC-8** (C-11.3) — Given a jump of 5 km within 10 seconds, when the second point arrives, then it is dropped.
- **C-11/AC-9** (C-11.3) — Given the installed apps, when their permission lists are read, then they contain no contacts, camera or microphone.
- **C-11/AC-10** (C-11.3) — Given the field for the verification code, when the user types in it, then the keyboard offers no suggestions and the digits are hidden.

## 11. Out of scope

- The tests of security by an outside body. See [09-non-functional.md](../09-non-functional.md) and [10-compliance.md](../10-compliance.md).
- Protection of a phone that its owner has modified.

## 12. Open questions

- `Q-20` asks about the notification permission. `Q-39` and `Q-63` confirm the limits. The length of a session is decided (D-074).
