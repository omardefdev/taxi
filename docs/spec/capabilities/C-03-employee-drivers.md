# C-03 — Employee-driver accounts, permits and suspension

| Field | Value |
| --- | --- |
| ID | C-03 |
| Arabic name | حسابات السائقين الموظفين: التصريح وصلاحيته، والمركبة، والإيقاف، وسجل النشاط |
| Release | 1 |
| Surfaces | A, D |
| Modules | Identity, Admin, Catalog |
| Plans | 33 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on scope, the admin panel and compliance |
| Status | Proposed |

## 1. Summary

The drivers are employees of the company. Staff create their accounts, record the permit and the contract, assign the vehicle, suspend and close accounts, and read what a driver did.

## 2. Actors and preconditions

- Staff with `perm.identity.driver.manage` or `perm.identity.driver.suspend`.
- The vehicle exists (F-15).

## 3. Main flow

1. Staff enter name, phone number, permit number, permit expiry, contract number and vehicle.
2. The server checks the phone number and creates the account.
3. The driver signs in with this phone number (F-01).
4. Before the permit ends, staff and driver get a reminder.
5. Staff enter the new expiry date after the renewal.

## 4. Alternate and failure flows

- The phone number belongs to another driver: the save is refused, and the panel names the driver.
- The phone number belongs to a rider: it is accepted. Rider and driver accounts are separate.
- The driver changes the phone number: staff change it, and all sessions of the driver end.
- The permit has expired: the driver cannot go online until staff enter a new date.
- Suspension during a trip: the driver finishes the trip and is taken offline after it.

## 5. Business rules

- **BR-1** — Only staff create a driver account. The driver app has no registration.
- **BR-2** — An account needs a name, a phone number, a transport-ministry permit number and its expiry date.
- **BR-3** — The driver's file has the number of the subscription contract. The vehicle has its distinguishing mark (F-15).
- **BR-4** [proposed] — A driver has one vehicle at a time. Several drivers can share a vehicle, but only one of them can be online with it.
- **BR-5** — A reminder is sent `cfg.driver.permit_alert_days` before the expiry. [proposed] It is repeated every `cfg.driver.permit_alert_repeat_days` with `ntf.permit_expiring_driver` and `ntf.permit_expiring_staff`.
- **BR-6** [proposed] — A driver with an expired permit cannot go online.
- **BR-7** — A suspended driver cannot sign in, go online or accept an offer. [proposed] A suspension needs a reason and sends `ntf.driver_suspended_driver`.
- **BR-8** [proposed] — When a driver leaves the company, staff close the account. The phone number becomes free, and the trips and cash records stay.
- **BR-9** [proposed] — An account with cash that was not handed over cannot be closed.
- **BR-10** [proposed] — The activity log shows, by time: sign-ins, online and offline, offers with their results, trips, cancellations, handovers, and changes that staff made.

## 6. Data

- `Driver`: phone, name, permit number and expiry, vehicle, status, average rating. The contract number is a field that BUILD-PLAN names only in the compliance table.
- `Vehicle`: plate, model, colour, service type, distinguishing mark. PLAN-14 built it, and nothing in it says who drives it. PLAN-33 joins it with the driver.
- The activity log reads `TripOffer`, `TripEvent`, `CashHandover` and `AuditLog`.

## 7. Interfaces

- `/admin/drivers`, `/admin/drivers/{id}`, `/admin/drivers/{id}/activity`
- DriverHub `DriverStateChanged`

## 8. Permissions

- `perm.identity.driver.view`, `perm.identity.driver.manage`, `perm.identity.driver.suspend`, `perm.identity.contact.view`

## 9. Settings

- `cfg.driver.permit_alert_days`, `cfg.driver.permit_alert_repeat_days`

## 10. Acceptance criteria

- **C-03/AC-1** — Given a supervisor, when they save a driver with all required fields, then this driver can sign in to the driver app with that phone number.
- **C-03/AC-2** — Given a form without a permit number, when it is saved, then no account is created and the field is marked.
- **C-03/AC-3** — Given a permit that ends in 30 days, when the daily job runs, then the driver and the supervisors are notified, and again after 7 days if the date did not change.
- **C-03/AC-4** — Given a permit that ended yesterday, when the driver tries to go online, then they stay offline and the app names the permit as the reason.
- **C-03/AC-5** — Given an online driver without a trip, when a supervisor suspends them with a reason, then they are offline at once and get no more offers.
- **C-03/AC-6** — Given an accountant, when they send a suspension, then it is refused.
- **C-03/AC-7** — Given two drivers with one vehicle, when the second goes online while the first is online, then it is refused and the app names the vehicle as the reason.
- **C-03/AC-8** — Given a driver who went online at 08:00 and rejected an offer at 08:10, when a supervisor opens the activity log, then both entries are there with their times.
- **C-03/AC-9** — Given a driver with open cash, when staff close the account, then it is refused with a link to the handover.

## 11. Out of scope

- Salaries, working hours, leave and shift plans.
- Copies of documents as files.
- The driver's own view of the profile, which F-32 adds.

## 12. Open questions

- `Q-62` decides what an expired permit blocks. `Q-37` confirms shared vehicles. That only staff create accounts is decided (D-073).
