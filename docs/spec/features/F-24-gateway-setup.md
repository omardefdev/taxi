# F-24 — Payment gateway setup with keys

| Field | Value |
| --- | --- |
| ID | F-24 |
| Arabic name | ربط بوابات الدفع بمفاتيحها |
| Release | 2 |
| Surfaces | A |
| Modules | Payments, Admin |
| Plans | 48, 58 |
| Parity basis | Row 24 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The administrator enters the keys of a payment gateway, tests the connection, and switches the gateway on or off. Every gateway sits behind one interface, so the trip logic does not change.

## 2. Actors and preconditions

- Staff with `perm.payments.gateway.manage`.
- The gateway is one that the system supports. A simulator is available outside production.

## 3. Main flow

1. The administrator opens the gateway page and chooses a gateway.
2. The administrator enters its keys and chooses test or live operation.
3. The administrator runs the connection test. The page shows the result.
4. The administrator activates the gateway, and riders see it as a payment method (F-18).

## 4. Alternate and failure flows

- The connection test fails: the page shows the reason of the gateway, and the gateway cannot be activated.
- A gateway is switched off during a payment: running payments finish, and new ones are not offered.
- Failures pass `cfg.payments.gateway_failure_alert_pct` in one hour: staff get `ntf.gateway_failure_staff`.

## 5. Business rules

- **BR-1** — All gateways implement the interface `IPaymentGateway`. The trip module does not know which gateway is used.
- **BR-2** — Keys are stored encrypted, apart from the source code. [proposed] After saving, the page shows only the last four characters.
- **BR-3** [proposed] — A gateway can be activated only after a successful connection test with the same keys.
- **BR-4** [proposed] — A new installation has no active gateway. Without one, riders see only cash.
- **BR-5** [proposed] — Test keys cannot be activated in production, and live keys cannot be saved outside it.
- **BR-6** — Every change is written to the audit log. The value of a key is never written, only that it changed.
- **BR-7** [proposed] — A confirmation from a gateway is accepted only on its own address and with its own signature key.
- **BR-8** [proposed] — The share of failures is failed ÷ all finished payments of the last 60 minutes. It counts from 10 payments on, and one alert is sent per hour.

## 6. Data

- The gateway configuration (name, encrypted keys, operation, state) is a new entity.
- `Payment`: gateway reference.

## 7. Interfaces

- `/admin/finance/gateways`
- `POST /webhooks/payments/{gateway}`

## 8. Permissions

- `perm.payments.gateway.manage`

## 9. Settings

- `cfg.payments.gateway_timeout_s`, `cfg.payments.gateway_failure_alert_pct`

## 10. Acceptance criteria

- **F-24/AC-1** — Given correct test keys, when the administrator runs the connection test, then the page shows success and the button to activate.
- **F-24/AC-2** — Given a wrong key, when the test runs, then it fails with the reason and the gateway stays inactive.
- **F-24/AC-3** — Given saved keys, when the page is opened again, then only the last four characters of each key are in the page and in its source.
- **F-24/AC-4** — Given an accountant, when they open the gateway page by its address, then access is refused.
- **F-24/AC-5** — Given an active gateway, when the administrator switches it off, then the next rider who requests a trip sees no gateway method, and cash is still there.
- **F-24/AC-6** — Given 9 payments in the last hour of which 2 failed, when the tenth fails, then the share is 30 percent and `ntf.gateway_failure_staff` is sent once.
- **F-24/AC-7** — Given a changed key, when an auditor opens the audit log, then the change is there without the old or the new value.

## 11. Out of scope

- The connection to the company's own gateway, which PLAN-49 builds behind the same interface.
- Routing a payment between several gateways by price.

## 12. Open questions

- `Q-24` names the first gateway.
