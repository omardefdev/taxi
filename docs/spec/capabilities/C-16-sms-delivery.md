# C-16 — SMS delivery through the local provider, with a fallback

| Field | Value |
| --- | --- |
| ID | C-16 |
| Arabic name | الرسائل النصية عبر المزوّد المحلي: مراقبة التسليم ومزوّد احتياطي |
| Release | 1 |
| Surfaces | A |
| Modules | Messaging, Admin |
| Plans | 19, 37 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the technical decisions and compliance |
| Status | Proposed |

## 1. Summary

The verification code and the trip code depend on SMS. The system sends them through a local provider behind the interface `ISmsSender`, watches the delivery, and changes to a second provider when the first one fails.

## 2. Actors and preconditions

- System. Staff with `perm.messaging.delivery.view`.
- A contract with a provider. Until then, a test provider shows the messages to the team and sends none.

## 3. Main flow

1. A module asks for a message of a certain kind with a phone number and values.
2. The server builds the text in the language of the recipient, from the text of the kind that staff can change, and gives it to the primary provider.
3. The provider accepts it and later reports the delivery.
4. The delivery page shows numbers and failures.

## 4. Alternate and failure flows

- The primary provider refuses the message or cannot be reached: the fallback provider gets it at once.
- No delivery report within `cfg.messaging.sms_delivery_timeout_s`: the message is sent once more through the fallback provider, with the same code.
- No fallback provider is set: the message is tried once more with the primary one.
- Both providers fail: the message is marked as failed. The app says that the code could not be sent and offers another try.
- Failures pass `cfg.messaging.sms_failure_alert_pct` in one hour: staff get `ntf.sms_failure_staff`.

## 5. Business rules

- **BR-1** — Every module sends SMS only through `ISmsSender`. A change of the provider changes nothing else.
- **BR-2** — By default only the events in `cfg.messaging.sms_events` use SMS, because every message has a cost. The verification code of a sign-in and the one of a deletion are always among them. A code goes out at once. A trip code goes out once too, and it has no push. Any other kind goes by SMS once, and only when no push could be handed over at its first try.
- **BR-3** — The providers are set with `cfg.messaging.sms_primary` and `cfg.messaging.sms_fallback`.
- **BR-4** [proposed] — One message is tried at most twice. A second try with the same verification code does not count against the limit of the user.
- **BR-5** [proposed] — The delivery page shows the masked number, the kind, the provider, the state and the times. It never shows the text or a code.
- **BR-6** [proposed] — The test provider cannot be the primary provider in production.
- **BR-7** [proposed] — A text of a code fits into one Arabic SMS of 70 characters where possible, and no text needs more than two with its longest values. The page of the texts refuses a longer one.
- **BR-8** — Keys of the providers are kept outside the source code and are never shown again.
- **BR-9** [proposed] — The share of failures is failed ÷ all finished messages of the last 60 minutes. It counts from 20 messages on, and one alert is sent per hour.

## 6. Data

- The message (kind, masked number, provider, state, times) is a new entity.

## 7. Interfaces

- The internal interface `ISmsSender`
- `POST /webhooks/sms/{provider}` for delivery reports
- `/admin/messages` for the delivery, `/admin/messages/texts` for the texts
- PLAN-22 built the deletion code as a kind of its own, `ntf.account_deletion_code`, with AC-7 for it. `Q-174` asks whether a provider has to know its text beforehand, and `Q-175` how the time of an answer stays silent about a number
- PLAN-19 built the texts with their page, the setting of BR-2, the third step of a notification, and BR-1 and BR-7. AC-7 stands at the server for the verification code. PLAN-20 built the SMS of a trip code, with AC-7 for it: it goes out once for each code, right after the transaction that made the code, and the code stands beside the result and never in the message to another module. `ISmsSender` answers whether the kind goes by SMS at all. The provider is the test provider. PLAN-37 brings the real ones with the delivery page: BR-3 to BR-6, BR-8 and BR-9, with AC-1 to AC-6 and AC-8

## 8. Permissions

- `perm.messaging.delivery.view`, `perm.messaging.template.manage` for the texts, `perm.admin.setting.manage` for the providers

## 9. Settings

- `cfg.messaging.sms_events`, `cfg.messaging.sms_primary`, `cfg.messaging.sms_fallback`, `cfg.messaging.sms_delivery_timeout_s`, `cfg.messaging.sms_failure_alert_pct`

## 10. Acceptance criteria

- **C-16/AC-1** — Given a working primary provider, when a verification code is requested, then the provider gets one message and the page shows it as delivered after the report.
- **C-16/AC-2** — Given a primary provider that refuses every message and a fallback, when a code is requested, then the fallback sends it, and the user notices nothing.
- **C-16/AC-3** — Given no delivery report for 60 seconds, when the time ends, then the same code is sent once through the fallback provider.
- **C-16/AC-4** — Given 100 messages in the last hour of which only the last 10 failed, when the next one fails, then the share passes 10 percent and `ntf.sms_failure_staff` is sent once.
- **C-16/AC-5** — Given the delivery page, when a member of customer service opens it, then numbers are masked and no code is visible.
- **C-16/AC-6** — Given a delivery report with a wrong signature, when it arrives, then it is refused and no state changes.
- **C-16/AC-7** — Given a rider with an account in English, when a trip code is sent, then the SMS is in English.
- **C-16/AC-8** — Given the production environment, when the administrator sets the test provider as primary, then it is refused.

## 11. Out of scope

- Advertising by SMS.
- Reading SMS from the phone. The app does not ask for this permission.

## 12. Open questions

- `Q-22` asks the company for the provider and the fallback.
