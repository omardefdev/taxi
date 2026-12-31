# F-01 — Phone sign-in with a verification code, registration, language choice

| Field | Value |
| --- | --- |
| ID | F-01 |
| Arabic name | الدخول برقم الهاتف ورمز التحقق، والتسجيل، واختيار اللغة |
| Release | 1 |
| Surfaces | R, D |
| Modules | Identity, Messaging |
| Plans | 05, 07, 22, 27 |
| Parity basis | Row 1 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

- F-01.1 Sign-in: a rider or a driver proves ownership of a phone number with a verification code sent by SMS.
- F-01.2 Registration: a new rider gives a name and accepts the terms, and the account is ready.
- F-01.3 Language choice: the user picks Arabic or English, before or after sign-in.

## 2. Actors and preconditions

- Rider: any person with a Syrian mobile number.
- Driver: an employee whose number staff already registered (C-03).
- The device has a network connection. The SMS provider or its test double is available (C-16).

## 3. Main flow

1. The user opens the app, chooses the language and types the phone number.
2. The server sends `ntf.otp_code` and answers with the time left before a new code can be requested.
3. The user types the code. The server checks it and opens a session for this device.
4. A known rider or driver enters the app. A new rider goes to registration.
5. The new rider types a name and accepts the current terms and privacy policy (C-06). The account becomes active.

## 4. Alternate and failure flows

- Wrong code: the app shows how many attempts are left. After the last one the code is void and the user requests a new one.
- Expired code: the app offers a new code.
- Too many messages: the server answers `common.rate_limited` with the time to wait.
- Unknown number in the driver app: no account is created. The app shows a text that asks the person to contact the company.
- Blocked rider or suspended driver: sign-in ends with `identity.account_blocked`. The screen for a blocked rider still offers the account deletion (F-12/BR-10).
- The rider closes the app during registration: the next start continues at the step that is missing.
- Another version of a document came into force while the rider read it: the acceptance is refused with `common.version_conflict`, and the app shows the new text from its beginning.
- A document has no version in force: the registration cannot be finished, and the app says so.
- The number belonged to a blocked account that was deleted: sign-in ends with `identity.account_blocked`, and no account is made (F-12/BR-10).

## 5. Business rules

- **BR-1** (F-01.1) — Only numbers that start with `cfg.auth.phone_prefix` and have nine national digits are accepted. [proposed] The local form with a leading zero, for example 0944123456, is converted first.
- **BR-2** (F-01.1) — A code has `cfg.auth.otp_length` digits, lives for `cfg.auth.otp_ttl_s` and allows `cfg.auth.otp_max_attempts` attempts.
- **BR-3** (F-01.1) — One number receives at most `cfg.auth.otp_max_sends` messages in `cfg.auth.otp_send_window_min`.
- **BR-4** (F-01.1) — The code is stored as a hash and never appears in a log or an answer.
- **BR-5** (F-01.1) [proposed] — A new code makes the previous one void.
- **BR-6** (F-01.1) — The access token lives for `cfg.auth.access_token_min`. The refresh token is bound to the device and changes at every use.
- **BR-7** (F-01.1) [proposed] — A refresh token lives for `cfg.auth.refresh_token_days`. Using an old refresh token again ends the session of that device.
- **BR-8** (F-01.1) [proposed] — A driver has one active device. Signing in on a second device ends the session on the first, unless the driver has an open trip there.
- **BR-9** (F-01.2) — The driver app never offers registration.
- **BR-10** (F-01.2) [proposed] — A name has 2 to 60 letters in any script. It is the only personal field that is asked besides the phone number.
- **BR-13** (F-01.2) [proposed] — An account is active when it has a name and an acceptance of the version in force of both documents, in any order. An account that was active before a document had a version stays active, until PLAN-39 asks for new versions.
- **BR-11** (F-01.3) — Arabic is the default language. The choice is stored on the device and, after sign-in, in the account.
- **BR-12** (F-01.3) [proposed] — The verification SMS uses the language chosen in the app.

## 6. Data

- `OtpCode`: phone, hashed code, expiry, attempts.
- `Rider`: phone, name, language, status. `Driver`: phone, status.
- `Device`: platform, push token, app version. The session and its refresh token are a new entity.
- `Consent`: account, document type, number of the version, time of acceptance.

## 7. Interfaces

- `POST /auth/otp/request`, `POST /auth/otp/verify`, `POST /auth/token/refresh`, `POST /auth/sign-out`
- `POST /rider/registration`, `GET /rider/profile`, `PATCH /rider/profile`
- `GET /public/documents/{type}`, `GET /rider/consents`, `POST /rider/consents` (C-06)
- `GET /driver/profile`, `PATCH /driver/profile` for the language only
- PLAN-22 completed F-01.2 at the server and in the rider app: AC-6 and AC-8, with a sample in place of the texts of the company (`Q-44`). PLAN-23 built the main map, so AC-1 holds on the screen after a sign-in and after a registration

## 8. Permissions

- No staff permission. The rules `RL-1` and `RL-2` apply to the profile.

## 9. Settings

- `cfg.auth.phone_prefix`, `cfg.auth.otp_length`, `cfg.auth.otp_ttl_s`, `cfg.auth.otp_max_attempts`
- `cfg.auth.otp_max_sends`, `cfg.auth.otp_send_window_min`
- `cfg.auth.access_token_min`, `cfg.auth.refresh_token_days`

## 10. Acceptance criteria

- **F-01/AC-1** (F-01.1) — Given a registered rider, when they enter the correct 6-digit code within 120 seconds, then they are signed in and see the main map.
- **F-01/AC-2** (F-01.1) — Given a code that was sent 121 seconds ago, when the user enters it, then sign-in is refused and the app offers a new code.
- **F-01/AC-3** (F-01.1) — Given 5 wrong attempts on one code, when the user enters the correct code, then sign-in is refused.
- **F-01/AC-4** (F-01.1) — Given 3 messages to one number in the last 10 minutes, when a fourth is requested, then no SMS is sent and the answer is `common.rate_limited`.
- **F-01/AC-5** (F-01.1) — Given the number `+14155550100`, when a code is requested, then the request is refused and no SMS is sent.
- **F-01/AC-6** (F-01.2) — Given a Syrian number without an account, when its owner verifies the code, enters a name and accepts the terms, then an active rider account exists with that name.
- **F-01/AC-7** (F-01.2) — Given a number that staff did not register, when its owner requests a code in the driver app, then no driver account is created and the app asks them to contact the company.
- **F-01/AC-8** (F-01.2) — Given a new rider who verified the code but did not accept the terms, when they call any trip interface, then the answer is `identity.consent_required`.
- **F-01/AC-9** (F-01.3) — Given a new installation on a phone set to French, when the app opens, then the interface is Arabic and right to left.
- **F-01/AC-10** (F-01.3) — Given the user chooses English on the first screen, when the code is requested, then the SMS text is the English one.
- **F-01/AC-11** (F-01.3) — Given a rider who changed the language to English, when they sign in on another device, then the app opens in English after sign-in.

## 11. Out of scope

- Sign-in by e-mail, password or a social account.
- Self-registration of drivers. Staff create driver accounts in C-03.
- Sign-in on the web, which F-35 adds.

## 12. Open questions

- None. `Q-26` and `Q-40` are closed: only staff create driver accounts (D-073), and a session lives for 30 days, with one device for a driver (D-074).
