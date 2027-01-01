# Roles and permissions

Staff rights are permissions, grouped in roles. Rider and driver rights are record-level rules. Both are checked on the server for every page, action and request.

## 1. Initial roles

The five roles come from BUILD-PLAN. The administrator can create more roles from the same permission list.

| Role | Arabic | Purpose |
| --- | --- | --- |
| `SystemAdmin` | مدير النظام | Settings, staff, roles, and everything below |
| `OperationsSupervisor` | مشرف العمليات | Trips, manual assignment, drivers, vehicles, zones, live map |
| `Accountant` | المحاسب | Cash handover, payments, financial reports, settlements |
| `CustomerService` | خدمة الزبائن | Riders, complaints, help during a trip |
| `Auditor` | مدقق | Reads trips, financial records, complaints, reports and the audit log. Has no permission that changes data |

## 2. Record-level rules

| Rule | Applies to | Statement | Source |
| --- | --- | --- | --- |
| RL-1 | Rider | Sees only their own trips, invoices, ratings, saved addresses, complaints and notifications | BUILD-PLAN |
| RL-2 | Driver | Sees only the offers sent to them, the trips assigned to them and their own cash records | proposed |
| RL-3 | Driver | Sees the rider's phone number only during the trip: from `Accepted` until the trip leaves `AwaitingPayment`. It disappears at once when the trip is cancelled or goes back to the search | BUILD-PLAN, limits proposed |
| RL-4 | Rider | Sees the driver's first name, phone number, average rating and the vehicle's plate, model, colour and distinguishing mark, in the same period as RL-3. The first name and the vehicle stay visible in a completed trip, because its invoice names both | proposed |
| RL-5 | Rider | Sees the driver's location only in `Accepted`, `Arrived` and `InProgress` | proposed |
| RL-6 | Everyone | A record outside these rules answers `common.not_found`, exactly like a record that does not exist | proposed |
| RL-7 | Staff | Lists show masked phone numbers. The full number needs `perm.identity.contact.view` | proposed |
| RL-8 | Driver | The trip history shows the rider's first name and no phone number | proposed |
| RL-9 | Visitor | The complaint tracking page shows the status, the dates and the reply, and no name, phone number or trip detail | proposed |

RL-3, RL-4 and RL-5 are built at the server: the names, the average, the vehicle and the place by PLAN-16 to PLAN-20, and the two phone numbers by PLAN-25. One place decides what a party sees in a state, and the numbers have one rule for both directions there. The rider app shows its part since PLAN-25, with a button that calls in place of the digits (`Q-193`). The driver app shows its part with PLAN-28 and PLAN-29. `Q-36` asks the company about the numbers.

## 3. Rules about roles

- A staff member can hold several roles. The rights add up.
- `[proposed]` A permission change takes effect at the next request of that staff member, without a new sign-in.
- `[proposed]` Nobody can change their own roles or disable their own account. The last active `SystemAdmin` cannot be disabled.
- `[proposed]` A role that is assigned to staff cannot be deleted. The role `Auditor` cannot receive a permission whose action is not `view` or `export`.
- Every use of a permission that changes data is written to the audit log with the value before and after.

## 4. Permissions and initial roles

✔ means that the initial role holds the permission.

| Permission | Allows | Release | SystemAdmin | OperationsSupervisor | Accountant | CustomerService | Auditor |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `perm.identity.rider.view` | Search riders and open a rider's page | 1 | ✔ | ✔ | | ✔ | ✔ |
| `perm.identity.rider.block` | Block and unblock a rider | 1 | ✔ | ✔ | | ✔ | |
| `perm.identity.driver.view` | Open driver pages and the activity log of a driver | 1 | ✔ | ✔ | ✔ | ✔ | ✔ |
| `perm.identity.driver.manage` | Create and edit driver accounts, permits and vehicle assignment | 1 | ✔ | ✔ | | | |
| `perm.identity.driver.suspend` | Suspend and reactivate a driver | 1 | ✔ | ✔ | | | |
| `perm.identity.contact.view` | See full phone numbers | 1 | ✔ | ✔ | | ✔ | |
| `perm.identity.staff.view` | See staff accounts | 1 | ✔ | | | | ✔ |
| `perm.identity.staff.manage` | Create, edit and disable staff accounts, reset two-step verification | 1 | ✔ | | | | |
| `perm.identity.role.manage` | Create and edit roles | 1 | ✔ | | | | |
| `perm.identity.document.publish` | Publish a new version of the terms or the privacy policy | 1 | ✔ | | | | |
| `perm.catalog.service_type.view` | See service types, vehicles, zones and fare rules | 1 | ✔ | ✔ | ✔ | ✔ | ✔ |
| `perm.catalog.service_type.manage` | Create and edit service types and their dispatch mode | 1 | ✔ | ✔ | | | |
| `perm.catalog.vehicle.manage` | Create and edit vehicles and vehicle types | 1 | ✔ | ✔ | | | |
| `perm.catalog.zone.manage` | Draw and edit zones | 1 | ✔ | ✔ | | | |
| `perm.catalog.fare_rule.manage` | Prepare a new version of a fare rule | 1 | ✔ | | ✔ | | |
| `perm.catalog.fare_rule.publish` | Publish a fare rule version | 1 | ✔ | | | | |
| `perm.catalog.place.manage` | Add and edit entries of the places table | 1 | ✔ | ✔ | | ✔ | |
| `perm.catalog.preference.manage` | Create and edit ride preferences | 3 | ✔ | ✔ | | | |
| `perm.trips.trip.view` | See the trip list and the trip page | 1 | ✔ | ✔ | ✔ | ✔ | ✔ |
| `perm.trips.trip.cancel` | Cancel a trip for the administration | 1 | ✔ | ✔ | | ✔ | |
| `perm.trips.trip.assist` | End a trip or confirm its cash on behalf of its driver | 1 | ✔ | ✔ | | | |
| `perm.trips.trip_code.view` | Read the trip code to a rider who lost it, or issue a new code after too many wrong attempts | 1 | ✔ | ✔ | | ✔ | |
| `perm.dispatch.trip.assign` | Assign a trip to a driver by hand | 1 | ✔ | ✔ | | | |
| `perm.dispatch.parameter.manage` | Change the dispatch settings | 1 | ✔ | ✔ | | | |
| `perm.tracking.live_map.view` | Open the live map | 1 | ✔ | ✔ | | ✔ | |
| `perm.tracking.track.view` | See the route of a finished trip | 1 | ✔ | ✔ | | ✔ | ✔ |
| `perm.payments.payment.view` | See payments and collected cash | 1 | ✔ | ✔ | ✔ | | ✔ |
| `perm.payments.handover.view` | See cash handovers | 1 | ✔ | ✔ | ✔ | | ✔ |
| `perm.payments.handover.record` | Record and correct a cash handover | 1 | ✔ | | ✔ | | |
| `perm.payments.wallet.view` | See wallets and their movements | 2 | ✔ | | ✔ | ✔ | ✔ |
| `perm.payments.wallet.adjust` | Correct a wallet with a reversing entry | 2 | ✔ | | ✔ | | |
| `perm.payments.refund.create` | Refund an electronic payment | 2 | ✔ | | ✔ | | |
| `perm.payments.ledger.view` | See ledger accounts and entries | 2 | ✔ | | ✔ | | ✔ |
| `perm.payments.coupon.view` | See coupons and their use | 2 | ✔ | ✔ | ✔ | ✔ | ✔ |
| `perm.payments.coupon.manage` | Create, edit and stop coupons | 2 | ✔ | | ✔ | | |
| `perm.payments.gift_card.view` | See gift cards, with hidden codes | 2 | ✔ | | ✔ | ✔ | ✔ |
| `perm.payments.gift_card.manage` | Create gift cards one by one or in a batch, and cancel them | 2 | ✔ | | ✔ | | |
| `perm.payments.gift_card.export` | Export the codes of a batch | 2 | ✔ | | ✔ | | |
| `perm.payments.commission.manage` | Change the revenue and commission settings | 2 | ✔ | | ✔ | | |
| `perm.payments.settlement.view` | See settlements | 2 | ✔ | | ✔ | | ✔ |
| `perm.payments.settlement.manage` | Open and close a settlement | 2 | ✔ | | ✔ | | |
| `perm.payments.gateway.manage` | Set up payment gateways and their keys | 2 | ✔ | | | | |
| `perm.messaging.template.manage` | Edit notification texts | 1 | ✔ | | | | |
| `perm.messaging.delivery.view` | See SMS delivery and failures | 1 | ✔ | ✔ | | ✔ | ✔ |
| `perm.messaging.announcement.manage` | Create and stop announcements | 3 | ✔ | ✔ | | | |
| `perm.messaging.alert.view` | Open the notification center | 3 | ✔ | ✔ | ✔ | ✔ | |
| `perm.support.complaint.view` | See complaints | 1 | ✔ | ✔ | | ✔ | ✔ |
| `perm.support.complaint.handle` | Change the status of a complaint and reply | 1 | ✔ | ✔ | | ✔ | |
| `perm.support.page.manage` | Edit the service guide | 1 | ✔ | | | ✔ | |
| `perm.support.audit.view` | Open the audit log | 1 | ✔ | | | | ✔ |
| `perm.support.sos.view` | See SOS alerts | 3 | ✔ | ✔ | | ✔ | ✔ |
| `perm.support.sos.handle` | Acknowledge and close an SOS alert | 3 | ✔ | ✔ | | | |
| `perm.support.chat.view` | Read the chat of a trip that has a complaint or an SOS alert | 3 | ✔ | ✔ | | ✔ | ✔ |
| `perm.admin.dashboard.view` | Open the home page with the figures of the day | 1 | ✔ | ✔ | ✔ | ✔ | ✔ |
| `perm.admin.report.view` | Open the reports of trips and revenue | 1 | ✔ | ✔ | ✔ | | ✔ |
| `perm.admin.report.export` | Export a report to CSV | 1 | ✔ | ✔ | ✔ | | ✔ |
| `perm.admin.authority_report.view` | Open and export the reports for the authority | 1 | ✔ | | | | ✔ |
| `perm.admin.setting.view` | See the settings | 1 | ✔ | ✔ | | | ✔ |
| `perm.admin.setting.manage` | Change the settings and feature flags | 1 | ✔ | | | | |
| `perm.admin.chart.view` | Open the registration and activity charts | 3 | ✔ | ✔ | ✔ | | ✔ |
