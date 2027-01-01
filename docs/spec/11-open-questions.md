# Open questions

Every point that BUILD-PLAN leaves open and that somebody has to decide. Q-65 to Q-67 come from the reading of the regulation in PLAN-02, and Q-68 and Q-69 from the writing of its licensing file. Q-70 and Q-71 come from the first build of the apps in PLAN-03, Q-72 from the events of PLAN-04, Q-73 to Q-75 from the sign-in of PLAN-05, Q-76 to Q-81 from the staff accounts of PLAN-06, Q-82 to Q-84 from the apps of PLAN-07, Q-85 and Q-86 from the realtime channel of PLAN-08, Q-87 to Q-89 from the location of the driver in PLAN-09, Q-90 to Q-93 from the maps of PLAN-10, Q-94 to Q-97 from the routes and the search of PLAN-11, Q-98 to Q-100 from the map in the apps and in the panel of PLAN-12, Q-101 to Q-107 from the environments of PLAN-13, Q-108 to Q-113 from the records and the zones of PLAN-14, Q-114 to Q-120 from the fares of PLAN-15, Q-121 to Q-125 from the shared host of PLAN-13A, Q-126 to Q-133 from the trip of PLAN-16, Q-134 to Q-139 from the locations of PLAN-17, Q-140 to Q-146 from the dispatch of PLAN-18, Q-147 to Q-154 from the notifications of PLAN-19, Q-155 to Q-160 from the code, the invoice and the rating of PLAN-20, Q-161 to Q-166 from the measured distance and the tracks of PLAN-21, Q-167 to Q-175 from the acceptance and the account deletion of PLAN-22, Q-176 to Q-184 from the main map and the saved addresses of PLAN-23, Q-185 to Q-192 from the estimate, the request and the wait of PLAN-24, and Q-193 to Q-200 from the trip with its driver, the payment and the rating of PLAN-25. Each one has a proposed default, and the specs are written with it. If the answer differs, the setting or the spec changes before the named plan starts.

- **Owner:** `Company` decides about business, `Team` about technology, `Authority` about the licensing rules.
- **Needed before:** the plan that cannot be finished without the answer.
- **Status:** `Open` until the owner of the project records an answer, or leaves it to the agent. Then `Closed`, with the decision in the [register](../DECISIONS.md). A closed question stays in this file.

## 1. Overview

200 questions: 42 for the company, 139 for the team, 19 for the authority. Eight are closed: Q-26, Q-40, Q-73, Q-74, Q-83, Q-86, Q-98 and Q-99.

| Owner | Questions |
| --- | --- |
| Company | Q-02, Q-03, Q-04, Q-05, Q-06, Q-07, Q-08, Q-09, Q-11, Q-12, Q-14, Q-16, Q-22, Q-23, Q-24, Q-27, Q-29, Q-30, Q-31, Q-32, Q-33, Q-36, Q-37, Q-41, Q-42, Q-43, Q-44, Q-45, Q-46, Q-47, Q-48, Q-49, Q-50, Q-52, Q-53, Q-54, Q-55, Q-56, Q-57, Q-61, Q-62, Q-64 |
| Team | Q-01, Q-10, Q-13, Q-15, Q-25, Q-26, Q-28, Q-34, Q-35, Q-38, Q-39, Q-40, Q-51, Q-58, Q-59, Q-60, Q-63, Q-68, Q-70, Q-71, Q-72, Q-73, Q-74, Q-75, Q-76, Q-77, Q-78, Q-79, Q-80, Q-81, Q-83, Q-84, Q-85, Q-86, Q-87, Q-88, Q-89, Q-90, Q-91, Q-92, Q-93, Q-94, Q-95, Q-96, Q-97, Q-98, Q-99, Q-100, Q-101, Q-102, Q-103, Q-104, Q-105, Q-106, Q-107, Q-109, Q-110, Q-111, Q-112, Q-113, Q-114, Q-116, Q-117, Q-118, Q-119, Q-120, Q-121, Q-122, Q-123, Q-124, Q-125, Q-126, Q-127, Q-128, Q-129, Q-130, Q-131, Q-132, Q-133, Q-134, Q-135, Q-136, Q-137, Q-138, Q-139, Q-140, Q-141, Q-142, Q-143, Q-144, Q-145, Q-146, Q-147, Q-148, Q-149, Q-150, Q-151, Q-152, Q-153, Q-155, Q-156, Q-157, Q-158, Q-159, Q-160, Q-162, Q-163, Q-164, Q-165, Q-166, Q-169, Q-171, Q-172, Q-173, Q-174, Q-175, Q-178, Q-179, Q-180, Q-181, Q-182, Q-183, Q-184, Q-185, Q-186, Q-187, Q-188, Q-189, Q-190, Q-191, Q-192, Q-193, Q-194, Q-195, Q-196, Q-197, Q-198, Q-199, Q-200 |
| Authority | Q-17, Q-18, Q-19, Q-20, Q-21, Q-65, Q-66, Q-67, Q-69, Q-82, Q-108, Q-115, Q-154, Q-161, Q-167, Q-168, Q-170, Q-176, Q-177 |

| Needed for | Questions |
| --- | --- |
| Foundation (PLAN-01 to PLAN-13) | Q-01, Q-14, Q-15, Q-26, Q-34, Q-35, Q-39, Q-40, Q-43, Q-45, Q-73, Q-74, Q-83, Q-86, Q-93, Q-98, Q-99 |
| Release 1 (PLAN-14 to PLAN-45) | Q-02, Q-03, Q-04, Q-05, Q-06, Q-08, Q-09, Q-10, Q-12, Q-16, Q-17, Q-18, Q-19, Q-20, Q-21, Q-22, Q-23, Q-25, Q-27, Q-28, Q-29, Q-30, Q-31, Q-32, Q-33, Q-36, Q-37, Q-38, Q-41, Q-42, Q-44, Q-59, Q-62, Q-63, Q-64, Q-65, Q-66, Q-67, Q-68, Q-69, Q-70, Q-71, Q-72, Q-75, Q-76, Q-77, Q-78, Q-79, Q-80, Q-81, Q-82, Q-84, Q-85, Q-87, Q-88, Q-89, Q-90, Q-91, Q-92, Q-94, Q-95, Q-96, Q-97, Q-100, Q-101, Q-102, Q-103, Q-104, Q-105, Q-106, Q-107, Q-108, Q-109, Q-110, Q-111, Q-112, Q-113, Q-114, Q-115, Q-116, Q-117, Q-118, Q-119, Q-120, Q-121, Q-122, Q-123, Q-124, Q-125, Q-126, Q-127, Q-128, Q-129, Q-130, Q-131, Q-132, Q-133, Q-134, Q-135, Q-136, Q-137, Q-138, Q-139, Q-140, Q-141, Q-142, Q-143, Q-144, Q-145, Q-146, Q-147, Q-148, Q-149, Q-150, Q-151, Q-152, Q-153, Q-154, Q-155, Q-156, Q-157, Q-158, Q-159, Q-160, Q-161, Q-162, Q-163, Q-164, Q-165, Q-166, Q-167, Q-168, Q-169, Q-170, Q-171, Q-172, Q-173, Q-174, Q-175, Q-176, Q-177, Q-178, Q-179, Q-180, Q-181, Q-182, Q-183, Q-184, Q-185, Q-186, Q-187, Q-188, Q-189, Q-190, Q-193, Q-194, Q-195, Q-196, Q-198, Q-199, Q-200 |
| Release 2 (PLAN-46 to PLAN-59) | Q-07, Q-24, Q-46, Q-47, Q-48, Q-49, Q-197 |
| Release 3 (PLAN-60 to PLAN-74) | Q-11, Q-13, Q-50, Q-51, Q-52, Q-53, Q-54, Q-55, Q-56, Q-57, Q-58, Q-60, Q-61, Q-191, Q-192 |

**Three decisions with a deadline.** The SMS provider before PLAN-37 (Q-22), the hosting before PLAN-42 (Q-23, with Q-17 and Q-19), and the payment gateway before PLAN-49 (Q-24).

## 2. Where the open points of PLAN-01 are

| PLAN-01, section 7 | Settled in | Questions |
| --- | --- | --- |
| 1. Module ownership | F-03, F-04 | Q-01, Q-34 |
| 2. Cancellation | [05-trip-lifecycle.md](05-trip-lifecycle.md) | Q-02, Q-03, Q-04, Q-33, Q-51 |
| 3. Fare components | F-04, C-08, C-15 | Q-05, Q-06, Q-42, Q-115, Q-119 |
| 4. Employee drivers and money | F-22, F-23, C-04 | Q-07, Q-30, Q-31, Q-47 |
| 5. Surfaces of the complaint form | F-13 | Q-25 |
| 6. Sign-in for drivers | F-01, C-03 | Q-26 |
| 7. Lists to propose | F-03, F-11, F-13, F-27 | Q-03, Q-08, Q-09, Q-10, Q-11 |
| 8. Parcel delivery | F-02 | Q-12 |
| 9. Trip sharing | F-29 | Q-13 |
| 10. Platforms and distribution | [09-non-functional.md](09-non-functional.md) | Q-14, Q-15, Q-16 |
| 11. Questions for the authority | [10-compliance.md](10-compliance.md) | Q-17, Q-18, Q-19, Q-20, Q-21 |
| 12. Decisions with a deadline | C-16, F-24, [09-non-functional.md](09-non-functional.md) | Q-22, Q-23, Q-24 |

## 3. Questions

### Q-01 — Owner of the map services and saved addresses

**Question:** Which module owns the server side of the map services (route, arrival time, address search, the places table) and `SavedAddress`?

**Why it matters:** BUILD-PLAN gives them no module. Two modules that own one table break the module borders.

**Proposed default:** Catalog owns the map services and the places table. Identity owns `SavedAddress`. No tenth module is added. Used in F-03, F-04.

**Built on the default:** PLAN-11 has the map services in Catalog, and PLAN-23 the saved addresses in Identity, `identity.saved_addresses`.

**Owner:** Team

**Needed before:** PLAN-11

**Status:** Open

### Q-02 — Cancellation fee

**Question:** Does a rider pay for a cancellation after a driver accepted?

**Why it matters:** The lifecycle allows the cancellation, and neither the matrix nor the build plan names a fee.

**Proposed default:** No fee. `cfg.trip.cancel_fee` is 0.

**Built on the default:** PLAN-16. No step of a trip charges anybody, and no code reads the setting. A fee would need an amount on the trip and a way to collect it.

**Owner:** Company

**Needed before:** PLAN-16

**Status:** Open

### Q-03 — Cancellation reasons

**Question:** Which reasons can riders, drivers and staff choose?

**Why it matters:** The reasons appear in the apps and in the reports. A later change makes old reports hard to compare.

**Proposed default:** The list in [05-trip-lifecycle.md](05-trip-lifecycle.md), section 3.

**Built on the default:** PLAN-16. The fourteen codes are in the code with both texts, and each belongs to one actor. A trip and its trip events store the code, so a code that was used can get another text and cannot go.

**Owner:** Company

**Needed before:** PLAN-16

**Status:** Open

### Q-04 — Rider who does not come

**Question:** How long does a driver wait, and who ends the trip?

**Why it matters:** BUILD-PLAN sends a trip back to the search when the driver cancels, and that would send a second driver to an absent rider.

**Proposed default:** The driver waits 10 minutes and reports it. A staff member calls the rider and cancels for the administration. No fee.

**Built on the default:** PLAN-16. The driver reports after the minutes that the trip keeps. The report is noted once and changes no state, and staff cancel with `admin_rider_no_show`.

**Owner:** Company

**Needed before:** PLAN-16

**Status:** Open

### Q-05 — Currency and rounding

**Question:** Which currency code do the invoices show, and to which unit are fares rounded?

**Why it matters:** Every amount carries the code. The smallest note in use decides the rounding. Notes and code can change when a currency is replaced.

**Proposed default:** `SYP`, rounded to 1 unit. The company confirms the current code and the smallest note before the first price is entered.

**Built on the default:** PLAN-15. Both are settings, and a version of a fare rule keeps the code and the unit with which it was made. Another answer changes the settings before the first real price.

**Owner:** Company

**Needed before:** PLAN-15

**Status:** Open

### Q-06 — Prices by zone and time of day

**Question:** Do prices differ by zone, by time of day, or by neither?

**Why it matters:** `FareRule` has a zone and no time of day. A night price needs a new field.

**Proposed default:** Prices may differ by zone. There is no price by time of day.

**Built on the default:** PLAN-15. A version is for one zone or for all zones. A price by time of day would need a new field, and another way to find the version that counts.

**Owner:** Company

**Needed before:** PLAN-15

**Status:** Open

### Q-07 — Commission, earnings and settlements of employees

**Question:** What do commission, earnings and settlements mean when the drivers are employees?

**Why it matters:** F-22 and F-23 are part of parity, but an employee has a salary, and the cash belongs to the company.

**Proposed default:** The whole fare belongs to the company (`cfg.payments.commission_pct` is 100). The driver's account holds tips, open cash and corrections. A settlement is closed every month by hand. Salaries stay outside the system.

**Owner:** Company

**Needed before:** PLAN-55

**Status:** Open

### Q-08 — Rating criteria

**Question:** By which criteria do riders rate a driver?

**Why it matters:** The matrix says "defined criteria" and names none.

**Proposed default:** Safe driving, good treatment, clean vehicle, punctuality.

**Built on the default:** PLAN-20. The four criteria have the names `SafeDriving`, `GoodTreatment`, `CleanVehicle` and `Punctuality`, and each is good or not good. A rating stores the names. So another criterion can be added at any time, and one that was used can get another text and cannot go.

**Owner:** Company

**Needed before:** PLAN-20

**Status:** Open

### Q-09 — Complaint types

**Question:** Which types of complaints exist?

**Why it matters:** The types steer the queue and the reports.

**Proposed default:** Riders: driver behaviour, driving and safety, fare and payment, vehicle, lost item, app, other. Drivers: rider behaviour, fare and cash, app, other.

**Owner:** Company

**Needed before:** PLAN-38

**Status:** Open

### Q-10 — Types of saved addresses

**Question:** Which types does a saved address have?

**Why it matters:** The matrix says "with types" and names none.

**Proposed default:** Home, Work and Other.

**Built on the default:** PLAN-23 has the three types, `Home`, `Work` and `Other`, at the server, in the database and in the rider app.

**Owner:** Team

**Needed before:** PLAN-23

**Status:** Open

### Q-11 — Ride preferences

**Question:** Which preferences exist, and which of them cost something?

**Why it matters:** A preference with equipment limits which drivers get the trip. A price needs an approval like every price.

**Proposed default:** Child seat and space for large luggage as equipment, help with getting in and quiet ride as wishes. At most 3 per trip. The company sets the prices.

**Owner:** Company

**Needed before:** PLAN-64

**Status:** Open

### Q-12 — Parcel delivery

**Question:** Does the company need a separate flow for parcels, with a receiver and a proof of delivery?

**Why it matters:** The source is not clear about it. A parcel flow would be a new feature outside the matrix.

**Proposed default:** No parcel flow. The administrator can define a service type with any name.

**Owner:** Company

**Needed before:** PLAN-14

**Status:** Open. On 2026-12-24 the owner left the answer to the agent, who keeps the proposed default until the company answers. PLAN-14 built on it: a service type has any name and no flow of its own

### Q-13 — Content and lifetime of a shared trip link

**Question:** What does the public page of a shared trip show, and how long does the link work?

**Why it matters:** Whoever has the link can see it, without an account.

**Proposed default:** Trip state, vehicle, first name of the driver, location and arrival time. No rider name, phone number, trip code or fare. The link ends 30 minutes after the trip.

**Owner:** Team

**Needed before:** PLAN-66

**Status:** Open

### Q-14 — iOS at the launch

**Question:** Is the rider app needed on iPhone at the launch, or only on Android?

**Why it matters:** iOS needs a developer account and a way of distribution that works in Syria.

**Proposed default:** Android for both apps at the launch. The code stays ready for iOS, and the rider app for iOS follows when its distribution is settled.

**Owner:** Company

**Needed before:** PLAN-07

**Status:** Open

### Q-15 — Oldest supported versions

**Question:** Which versions of Android and iOS are the oldest that the apps support?

**Why it matters:** Older versions reach more phones and cost more tests.

**Proposed default:** Android 8.0 and iOS 15.

**Owner:** Team

**Needed before:** PLAN-07

**Status:** Open

### Q-16 — How the apps reach the users

**Question:** Through which channels are the apps distributed?

**Why it matters:** Stores can be restricted in Syria, and the minimum version (C-12) needs a download address.

**Proposed default:** Google Play, if the company can open an account, and a direct download from the company's own address. The driver app is installed by the company.

**Owner:** Company

**Needed before:** PLAN-44

**Status:** Open

### Q-17 — Hosting outside Syria

**Question:** Is hosting outside Syria accepted, completely or for backups only?

**Why it matters:** It decides the servers and the place of the backups.

**Proposed default:** No. Servers and backups are in Syria.

**Owner:** Authority

**Needed before:** PLAN-42

**Status:** Open

### Q-18 — Tracking by phone

**Question:** Is tracking by the driver's phone enough, or do the vehicles need devices from a licensed provider?

**Why it matters:** Devices would be a second source of locations with its own connection.

**Proposed default:** The phone is enough. Locations enter behind `ILocationIngest`, so a device can be added later.

**Built on the default:** PLAN-17. `ILocationIngest` is the one entry for locations, and the path of the driver app is its only caller. A device in a vehicle would be a second caller, with a sign-in of its own. The checks, the storing and the presence would stay.

**Owner:** Authority

**Needed before:** PLAN-17

**Status:** Open

### Q-19 — Update of the server

**Question:** Does an update of the server, without a change of the app, need an approval in advance?

**Why it matters:** It decides how fast a fault can be corrected.

**Proposed default:** No approval is needed. Every release still has a change file.

**Owner:** Authority

**Needed before:** PLAN-42

**Status:** Open

### Q-20 — Notification permission

**Question:** Is the notification permission among the permissions that the apps may ask for?

**Why it matters:** The rule names location, phone and storage. Without push, a rider with a closed app sees changes only in the app or by SMS.

**Proposed default:** It is allowed. `cfg.feature.push` can switch push off, and no trip depends on it.

**Built on the default:** PLAN-19. The server hands a push over only while `cfg.feature.push` is on. Without the permission, without a push token or with the flag off, the list and the realtime channel have every notification, and no trip waits for one. No app asks for the permission before PLAN-26.

**Owner:** Authority

**Needed before:** PLAN-19

**Status:** Open

### Q-21 — Format of the read access and the reports

**Question:** In which format does the authority want the read access to the databases, and the reports?

**Why it matters:** It decides the views, the fields and whether phone numbers are masked.

**Proposed default:** A read-only database login on a reporting schema, a panel account with the role `Auditor`, and reports as CSV. Phone numbers are masked. The company adds the costs.

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-22 — SMS provider

**Question:** Which local provider sends the SMS, and which one is the fallback?

**Why it matters:** Without a contract nobody can sign in. The contract and the technical access take time.

**Proposed default:** One of the local mobile operators as the primary provider and the other one as the fallback. Until then a test provider is used.

**Owner:** Company

**Needed before:** PLAN-37

**Status:** Open

### Q-23 — Place of the hosting

**Question:** At which provider in Syria do the two servers and the backups run?

**Why it matters:** The production environment, the connection and the backups depend on it.

**Proposed default:** One provider in Syria for both servers, and a second place in Syria for the backups.

**Owner:** Company

**Needed before:** PLAN-42

**Status:** Open

### Q-24 — Payment gateway

**Question:** Which local payment gateway does the company sign with?

**Why it matters:** Release 2 needs its documentation and a test account.

**Proposed default:** None is chosen. The interface and a simulator are built first (PLAN-48).

**Owner:** Company

**Needed before:** PLAN-49

**Status:** Open

### Q-25 — Complaint form in the driver app

**Question:** Is the complaint form in both apps?

**Why it matters:** The matrix names the rider and the panel. The roadmap names both apps.

**Proposed default:** Yes, in both apps, with own types for drivers.

**Owner:** Team

**Needed before:** PLAN-38

**Status:** Open

### Q-26 — Driver accounts

**Question:** Can a driver register alone in the app?

**Why it matters:** The matrix names registration for "rider and driver", but the drivers are employees.

**Proposed default:** No. Staff create the account, and the driver signs in with the registered phone number.

**Owner:** Team

**Needed before:** PLAN-05

**Status:** Closed. The owner approved the proposed default on 2026-12-22 (D-073)

### Q-27 — Dispatch mode at the launch

**Question:** Which dispatch mode does each service type have at the launch?

**Why it matters:** It decides how many drivers see a trip and how fast one is found.

**Proposed default:** `Broadcast` for every service type. The company can change it at any time.

**What PLAN-18 built on it:** All three modes work, and each search takes the one that its trip keeps. The default of a new service type is still `Broadcast`. Another answer changes the service types in the panel, and no code.

**Owner:** Company

**Needed before:** PLAN-18

**Status:** Open

### Q-28 — Growth of the search radius

**Question:** By how much does the radius grow at each of the two widenings?

**Why it matters:** BUILD-PLAN says that the radius widens twice. This can also be read as one widening to the double.

**Proposed default:** Two widenings, each to the double: 2, 4 and 8 km.

**What PLAN-18 built on it:** The default: 2, 4 and 8 km. `cfg.dispatch.radius_widenings` and `cfg.dispatch.radius_factor` are settings, so another answer changes values, and no code. The radius never grows beyond 50 km.

**Owner:** Team

**Needed before:** PLAN-18

**Status:** Open

### Q-29 — Service area

**Question:** Where can a trip start and end?

**Why it matters:** Without a limit, riders request trips that no driver can reach.

**Proposed default:** It starts inside an active zone and can end anywhere on the covered map.

**Owner:** Company

**Needed before:** PLAN-14

**Status:** Open. On 2026-12-24 the owner left the answer to the agent, who keeps the proposed default until the company answers. PLAN-14 built on it: `cfg.maps.service_area_required` is on, and PLAN-16 asks for the start of a trip

### Q-30 — Rider who does not pay in full

**Question:** What happens when a rider pays less than the fare or nothing?

**Why it matters:** The driver has to hand over cash. Somebody carries the difference.

**Proposed default:** The driver enters the received amount and a reason, and the trip is completed. The difference is not expected from the driver. Staff see it and can block the rider.

**Built on the default:** PLAN-16. The trip is completed with the received amount and with what is uncollected, and the reason stands in the trip event. Nothing blocks the rider or the driver.

**Owner:** Company

**Needed before:** PLAN-30

**Status:** Open

### Q-31 — Day and place of the cash handover

**Question:** When does the cash day end, who receives the cash, how often, and what happens to a shortage?

**Why it matters:** The expected amount and the overdue mark depend on it.

**Proposed default:** The day starts at 00:00. The accountant receives the cash once a day. After 24 hours it is overdue. A shortage stays in the open cash of the driver until it is handed over or corrected.

**Owner:** Company

**Needed before:** PLAN-35

**Status:** Open

### Q-32 — Trip code

**Question:** How long is the trip code, and what happens when the rider cannot name it?

**Why it matters:** The code must be easy to say and hard to guess. The rider must not be stranded.

**Proposed default:** 4 digits, different from every other open trip, 5 attempts. Staff can read the code to the rider or issue a new one.

**Built on the default:** PLAN-20. The length and the attempts are settings, 4 to 6 digits and 3 to 10 attempts, and a trip keeps both from its request. Staff read a code or issue a new one with `perm.trips.trip_code.view`. Another answer changes the settings, and no code.

**Owner:** Company

**Needed before:** PLAN-20

**Status:** Open

### Q-33 — Help from staff to end a trip

**Question:** May staff end a trip or confirm its cash when the driver's phone is lost?

**Why it matters:** BUILD-PLAN names only the driver. Without help such a trip stays open for ever, and its driver cannot work.

**Proposed default:** Yes, supervisors only, with a reason, after speaking to the driver. The audit log keeps it.

**Built on the default:** PLAN-16. `IStaffTrips` ends a trip and confirms its cash for a driver, with the permission `perm.trips.trip.assist`, a reason, and an entry in the audit log. PLAN-32 builds the page.

**Owner:** Company

**Needed before:** PLAN-16

**Status:** Open

### Q-34 — Entities that the data model lacks

**Question:** Which module owns the entities that the specs need and BUILD-PLAN does not list?

**Why it matters:** Each needs one owner before the first table is created.

**Proposed default:** Identity: session, document versions. Catalog: places, vehicle types, preferences. Trips: favorite drivers, share links, estimates. Dispatch: periods online. Payments: saved cards, gift-card batches, settlements, gateway configuration. Messaging: notification list, SMS records, staff alerts. Support: complaint messages, service guide. Admin: settings and flags. The outbox: its contract is in `Taxi.Shared`, its tables are in the schema of each module that publishes or handles events, and its mechanism is in `Taxi.Persistence` (PLAN-04).

**Owner:** Team

**Needed before:** PLAN-04

**Status:** Open

### Q-35 — Conventions of the interfaces

**Question:** Does the team accept the proposed conventions for paths, errors, idempotency, pages and events?

**Why it matters:** All later plans follow them, and a change after the first app version is expensive.

**Proposed default:** Everything marked `[proposed]` in [02-conventions.md](02-conventions.md).

**Owner:** Team

**Needed before:** PLAN-04

**Status:** Open

### Q-36 — Phone numbers during a trip

**Question:** May rider and driver see each other's real number during the trip?

**Why it matters:** The call works without a paid service, but both keep the number in their call list.

**Proposed default:** Yes, from the acceptance until the trip is paid. After that the system shows no number.

**What is built on it:** PLAN-25 builds the default at the server, for both directions, and the button of the rider (D-608, D-609, D-616). With the answer "no" the line of `TripSight` goes, the answer has no number, and the button is not there. Everything else works without it.

**Owner:** Company

**Needed before:** PLAN-25

**Status:** Open

### Q-37 — Vehicles that several drivers share

**Question:** Do several drivers use one vehicle in shifts?

**Why it matters:** It decides how a vehicle is assigned.

**Proposed default:** Yes. Several drivers can have the same vehicle, but only one of them can be online with it.

**Owner:** Company

**Needed before:** PLAN-14

**Status:** Open. On 2026-12-24 the owner left the answer to the agent, who keeps the proposed default until the company answers. PLAN-14 built on it: a vehicle does not say who drives it

### Q-38 — Retention periods

**Question:** How long are tracks, technical logs and other data kept?

**Why it matters:** One year is the minimum for locations. More time needs more disk.

**Proposed default:** Tracks 365 days, technical logs 90 days, trips and financial records without an end.

**Built on the default:** PLAN-21 built `cfg.retention.ping_compaction_days` alone, and the guard that keeps a track for 365 days. PLAN-40 builds the two other settings. PLAN-22 removes the codes of a number at once when its account is deleted, and every other code stays until PLAN-40.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-39 — Second step and lock for staff

**Question:** Which second step do staff use, and when is an account locked?

**Why it matters:** SMS costs money and depends on the provider.

**Proposed default:** An authenticator app with recovery codes. Lock after 5 failed attempts for 15 minutes. End of the session after 30 minutes without action.

**Owner:** Team

**Needed before:** PLAN-06

**Status:** Open

### Q-40 — Session of the apps

**Question:** How long does a session live, and how many devices can a user have?

**Why it matters:** Long sessions save SMS. Short ones protect a lost phone.

**Proposed default:** 30 days with rotation. A rider can use several devices, a driver one.

**Owner:** Team

**Needed before:** PLAN-05

**Status:** Closed. The owner approved the proposed default on 2026-12-22 (D-074)

### Q-41 — Time to answer a complaint

**Question:** Within which time does the company answer a complaint?

**Why it matters:** The queue marks late complaints by it.

**Proposed default:** 24 hours.

**Owner:** Company

**Needed before:** PLAN-38

**Status:** Open

### Q-42 — Final fare above or below the estimate

**Question:** Does the rider always pay the final fare, even when it is much higher than the estimate?

**Why it matters:** BUILD-PLAN calculates the final fare from the actual distance. A large difference leads to complaints.

**Proposed default:** Yes. The app shows both amounts, and staff are alerted above a difference of 30 percent.

**Built on the default:** PLAN-21. The final fare counts the driven way, also when it is far above or below the estimate. The answer of a trip has both amounts. Above `cfg.fare.difference_alert_pct`, 30 percent, staff hear `FareDifference`, once. The setting is from 5 to 200 percent. This is no answer of the company.

**Owner:** Company

**Needed before:** PLAN-21

**Status:** Open

### Q-43 — Name, logo, colours and support number

**Question:** What are the names of the two apps in both languages, the logo, the colours and the support phone number?

**Why it matters:** The app identity cannot easily change after the first release.

**Proposed default:** A neutral working name and a neutral theme until the company delivers them. The help button stays hidden without a number.

**Built on the default:** PLAN-20. The invoice of the server has no name of the company. The apps show the name that they carry beside it, so the answer changes the apps alone.

**Owner:** Company

**Needed before:** PLAN-07

**Status:** Open

### Q-44 — Texts of the documents

**Question:** Who writes the terms, the privacy policy and the service guide, in Arabic and English?

**Why it matters:** The apps cannot be used without the first two.

**Proposed default:** The company and its lawyer deliver the texts. The team uses marked sample texts in the test environment.

**Built on the default:** PLAN-22 built the versions, the acceptance and a sample of each text in both languages. A sample says in its first line that it is no text of the company, and `Production` never counts one: without the real texts no rider can register there. PLAN-39 builds the page that publishes them.

**Owner:** Company

**Needed before:** PLAN-39

**Status:** Open

### Q-45 — Phones of the drivers

**Question:** Do the drivers get phones from the company or use their own?

**Why it matters:** Background tracking differs between phone models. One or two models are much easier to support.

**Proposed default:** Android phones that the company buys, of one or two models that passed the field trial.

**Owner:** Company

**Needed before:** PLAN-09

**Status:** Open

### Q-46 — Rules of the wallet

**Question:** Which limits does the wallet have, and where does a refund go?

**Why it matters:** A balance is money that the company owes to the rider.

**Proposed default:** No upper limit for a top-up, refunds to the method that paid or to the wallet, and no payout in cash. A rider who deletes the account asks for a refund of the balance or gives it up with a confirmation.

**Owner:** Company

**Needed before:** PLAN-47

**Status:** Open

### Q-47 — Tips

**Question:** Does the whole tip go to the driver, and is there a limit?

**Why it matters:** Tips are paid to the company's account first.

**Proposed default:** 100 percent to the driver, at most the amount of the fare, within 72 hours.

**Owner:** Company

**Needed before:** PLAN-52

**Status:** Open

### Q-48 — Coupons and promotions

**Question:** Who carries a discount, and are promotional messages on by default?

**Why it matters:** It changes the revenue reports and the privacy policy.

**Proposed default:** The company carries it. One coupon per trip. Promotional messages are on, and the rider can switch them off.

**Owner:** Company

**Needed before:** PLAN-53

**Status:** Open

### Q-49 — Gift cards

**Question:** How long is a gift card valid, and how does the company hand the cards out?

**Why it matters:** Unused cards are a debt of the company.

**Proposed default:** 365 days. The company sells or gives them outside the system.

**Owner:** Company

**Needed before:** PLAN-54

**Status:** Open

### Q-50 — Limits of the booking

**Question:** How early and how late can a trip be booked, and how many bookings can a rider have?

**Why it matters:** The number of drivers decides what the company can promise.

**Proposed default:** From 30 minutes to 7 days ahead, 3 open bookings, search from 15 minutes before the time.

**Owner:** Company

**Needed before:** PLAN-60

**Status:** Open

### Q-51 — Cancellation of a booking

**Question:** Can a trip be cancelled while it is in `Scheduled`?

**Why it matters:** BUILD-PLAN lists no way out of this state except the activation.

**Proposed default:** Yes, by the rider or the administration, under the rules of T-09.

**Owner:** Team

**Needed before:** PLAN-60

**Status:** Open

### Q-52 — Price of a round trip

**Question:** Is the return leg cheaper?

**Why it matters:** The driver does not come back empty, so a discount is possible.

**Proposed default:** No discount. `cfg.fare.return_discount_pct` is 0 and can be set per service type.

**Owner:** Company

**Needed before:** PLAN-61

**Status:** Open

### Q-53 — Number of stops

**Question:** How many stops can a trip have?

**Why it matters:** More stops hold a driver longer.

**Proposed default:** 3 stops besides the destination.

**Owner:** Company

**Needed before:** PLAN-62

**Status:** Open

### Q-54 — Paid waiting

**Question:** How long is waiting at a stop free, and what does a minute cost after that?

**Why it matters:** The price needs its own field in the fare rule and an approval.

**Proposed default:** 5 minutes free per stop. The company sets the price per minute in the fare rule. Waiting at the pickup point is free.

**Owner:** Company

**Needed before:** PLAN-63

**Status:** Open

### Q-55 — Favorite drivers and the rating of riders

**Question:** Does a favorite driver get a trip before nearer drivers, and who sees the rating of a rider?

**Why it matters:** The first can make the rider wait longer. The second is sensitive.

**Proposed default:** A favorite is asked first when they are at most 10 minutes away. Only staff and drivers see a rider's rating.

**Owner:** Company

**Needed before:** PLAN-65

**Status:** Open

### Q-56 — Reading of chats

**Question:** Who in the company may read a chat, and how long is it kept?

**Why it matters:** The privacy policy has to say it.

**Proposed default:** Only for a trip with a complaint or an SOS alert, by staff with the permission. Kept for 365 days.

**Owner:** Company

**Needed before:** PLAN-67

**Status:** Open

### Q-57 — Answering an SOS alert

**Question:** Who answers SOS alerts, at which hours, and what do they do?

**Why it matters:** An alert that nobody answers is worse than no button.

**Proposed default:** The operations supervisor on duty, during all hours in which trips are possible. They call the rider and then the public emergency services.

**Owner:** Company

**Needed before:** PLAN-68

**Status:** Open

### Q-58 — Session and realtime channel on the web

**Question:** How does the web version keep a session, which realtime client does it use, and how does the rider get the trip code?

**Why it matters:** A browser protects data less than a phone. The realtime client on the web is not verified yet.

**Proposed default:** A session of 12 hours with a protected cookie, the official JavaScript client if the Flutter client fails, and the trip code on the page and by SMS.

**Owner:** Team

**Needed before:** PLAN-72

**Status:** Open

### Q-59 — Thresholds of tracking and arrival

**Question:** Are the proposed thresholds right: 160 km/h, 150 metres for the arrival, 30 seconds for a lost signal, 50 percent matching confidence?

**Why it matters:** BUILD-PLAN gives the accuracy of 50 metres and leaves the others open.

**Proposed default:** The values in [06-settings.md](06-settings.md). The field trial (PLAN-44) corrects them.

**Built on the default:** PLAN-17. The speed is a setting from 60 to 300 km/h. The accuracy of both points is taken off their distance, a time below one second counts as one second, and a point before that is older than 20 seconds does not count. These numbers are in the code, and the verdicts in the table tell the field trial how often each check failed.

**Built on the default:** PLAN-21. The confidence is a setting from 0 to 100 percent, and 50 counts. Three numbers more are in the code: 20 metres for a step, 60 seconds for a gap, and a radius of 5 to 30 metres for the match. Each trip keeps both distances and the confidence. The confidence of made-up traces was 84 to 98, also beside a parallel road, and says nothing about the places of a phone.

**Owner:** Team

**Needed before:** PLAN-17

**Status:** Open

### Q-60 — Rules of the announcements

**Question:** Which kinds of announcements exist, and how many can be active?

**Why it matters:** Too many announcements hide the important ones.

**Proposed default:** Service information and promotion, at most 3 active per audience.

**Owner:** Team

**Needed before:** PLAN-69

**Status:** Open

### Q-61 — Distance filter for employed drivers

**Question:** May employed drivers limit how far away a pickup point is?

**Why it matters:** The filter is part of parity, but it lets an employee refuse work.

**Proposed default:** The filter is built, with 2 to 10 km, and stays off until the company switches it on.

**Owner:** Company

**Needed before:** PLAN-70

**Status:** Open

### Q-62 — Expired permit

**Question:** Does an expired permit stop a driver from working, and how early is the reminder?

**Why it matters:** Without a stop, a driver without a permit can carry riders.

**Proposed default:** A reminder 30 days before, repeated every 7 days. After the expiry the driver cannot go online.

**Built beside it:** PLAN-17. `POST /driver/online` asks for no permit and no vehicle, because nothing knows them before PLAN-33. Every change of the wish is a row with its reason, so PLAN-33 can show them.

**Owner:** Company

**Needed before:** PLAN-33

**Status:** Open

### Q-63 — Rate limits

**Question:** Are the proposed limits right?

**Why it matters:** Too low limits block real users, and too high ones do not protect.

**Proposed default:** 120 requests per minute per user, 10 trip requests per hour per rider, 20 complaint lookups per hour per address, 5 wrong gift codes per hour per rider.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-64 — Directions in the driver app

**Question:** Is the route on the map with the next turn as text enough, or do the drivers need spoken directions?

**Why it matters:** BUILD-PLAN names navigation without its extent. Spoken Arabic directions need their own work.

**Proposed default:** Route, distance, time and the next turn as text. No spoken directions, and no change to another navigation app.

**Owner:** Company

**Needed before:** PLAN-29

**Status:** Open

### Q-65 — Launch with cash only

**Question:** Is a launch with cash only accepted, with electronic payment in release 2?

**Why it matters:** Annex 1, item 9, as read in PLAN-02, asks for a link with electronic payment systems. Release 1 has none.

**Proposed default:** Yes. The item, as read, depends on such services being in operation.

**Owner:** Authority

**Needed before:** PLAN-45

**Status:** Open

### Q-66 — Template of the technical specifications

**Question:** Does the authority have its own template or order for the technical specifications?

**Why it matters:** A file in another order would have to be arranged again before the submission.

**Proposed default:** No. The order of the files in [../licensing/README.md](../licensing/README.md) is used.

**Owner:** Authority

**Needed before:** PLAN-45

**Status:** Open

### Q-67 — Body and time of the security tests

**Question:** Which body runs the security tests, and is the first one due before the license or after it?

**Why it matters:** A test before the license needs a running system and time in the schedule.

**Proposed default:** After the license. An internal test comes before gate G1.

**Owner:** Authority

**Needed before:** PLAN-41

**Status:** Open

### Q-68 — Lifetime of the backups

**Question:** How long is each backup kept before it is deleted?

**Why it matters:** N-19 sets how often a backup is made, and not how long it lives. A longer time needs more storage, and an old backup still holds the name and number of an account that was deleted since.

**Proposed default:** 30 days for the daily full backups, with the archive of the log that they need. The periods of Q-38 are met by the live database, and a backup serves only for a restore.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-69 — Deleted account and the duty to keep subscriber data

**Question:** May the system replace the name and phone number of a deleted account, while its trips and financial records stay?

**Why it matters:** R-04 asks to keep subscriber data for the term of the license. After the deletion the live database no longer holds the identity of the subscriber in a readable form.

**Proposed default:** Yes. The deletion makes the account anonymous at once, as F-12 describes, and trips and financial records stay without an end.

**Built on the default:** PLAN-22 built the deletion as the default says. The name and the number go at once, and the trips, the payments and the acceptances stay with the identifier of the account. No real rider can delete an account before gate G1, and PLAN-45 needs the answer before that.

**Owner:** Authority

**Needed before:** PLAN-22

**Status:** Open

### Q-70 — Final application identifiers

**Question:** What are the final Android application identifiers of the two apps?

**Why it matters:** An identifier can never change after the first installation from a store: a new one is a new app, and every user has to install it again. The identifiers in the code are provisional, `dev.taxi.rider` and `dev.taxi.driver`.

**Proposed default:** An internet domain of the company, written backwards, with `.rider` and `.driver` at the end. They are set after the names of the apps are known (`Q-43`), and before the first installation outside the team.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-71 — Signing keys of the apps

**Question:** Who creates the signing keys of the two apps, where are they kept, and who can use them?

**Why it matters:** Android accepts an update only with the key of the first installation. A lost key ends the updates of every installed app, and a stolen key lets a stranger sign one.

**Proposed default:** One key per app, created by the owner and kept outside the repository in two places, one of them offline. The release build of CI receives it as a protected secret. Until then every build is signed with the debug key.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-72 — Events that could not be handled

**Question:** Who is told about a parked event, who may release or drop it, and how long may it stay?

**Why it matters:** After 12 failed attempts an event is parked, and the later events of its trip go on without it. Then a step is missing, for example a notification or a record. The body of an event can hold personal data, and a parked one has no end of its life.

**Proposed default:** The monitoring of PLAN-42 raises an alarm for the log line of the level `Error`. A developer finds the cause and releases the event with a command that is written into the audit log. A parked event is dropped after 30 days, like a row of the inbox.

**Built on the default:** PLAN-19. A handler of a notification does not fail because of something that it does not know, so an event is not parked for a missing name or a push service that is away. An event that is parked all the same means a notification that never comes, and nobody is told. The body of such an event has no text of a notification.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-73 — Code requests from one address

**Question:** How many verification codes may one network address ask for, and where is that counted?

**Why it matters:** The server limits the messages of one number. A program can still ask for codes for a thousand numbers, and with the real provider every message costs money. Many phones in Syria share one address of their mobile network, so a low limit locks out honest users.

**Proposed default:** The reverse proxy limits `POST /auth/otp/request` to 30 requests per address in 10 minutes. PLAN-41 adds an alarm for an unusual number of messages, and a limit for the whole system that staff can raise.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner left the answer to the agent on 2026-12-24, who took the proposed default (D-231)

### Q-74 — Verification codes in the test environment

**Question:** How does the team read a verification code in the test environment before a real SMS provider exists?

**Why it matters:** The page `/dev/sms` exists only on the computer of a developer. The test environment of PLAN-13 comes long before the provider of PLAN-37, and without a code nobody can sign in there. A page that shows every code to everybody opens every account.

**Proposed default:** The test environment gets the same page behind the access control of the reverse proxy, for the team only, and has no data of real people. `Production` never has it.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner left the answer to the agent on 2026-12-24, who took the proposed default (D-232)

### Q-75 — Signing key of the server

**Question:** Who creates the signing key of the production server, where is it kept, and how often is it changed?

**Why it matters:** Whoever has the key can write an access token for a session, and can find a verification code from its hash. When the key is lost, no data is lost, but every open code ends and every app has to refresh its session.

**Proposed default:** The person who runs the server creates it on the server with the command of the developer guide. It is kept in the store for secrets of the hosting, and in no copy of the database. It is changed once a year, and at once when somebody who knew it leaves. The second key keeps the sessions alive during the change.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-76 — Longest session of staff

**Question:** How long may a session of the panel last, however active it is?

**Why it matters:** Today a session ends after 30 minutes without a request, and every request keeps it open. The live map of PLAN-25 asks the server all the time, so a session on a forgotten screen would never end.

**Proposed default:** A session ends 12 hours after its sign-in, which covers one shift. Requests that a page sends by itself do not count as activity. PLAN-31 builds both with the final layout.

**Owner:** Team

**Needed before:** PLAN-31

**Status:** Open

### Q-77 — Own password and new recovery codes

**Question:** Can a staff member change the own password and make new recovery codes on a page, without another person?

**Why it matters:** Now only somebody with `perm.identity.staff.manage` can reset them, and then a new setup link is needed. Whoever suspects that somebody knows the password waits for a colleague. Whoever has used most of the ten codes gets no new ones without a reset of the whole second step.

**Proposed default:** Yes, both. PLAN-34 adds a page for the own account that every staff member can open. It asks for the password and for a code of the authenticator app again, ends the other sessions, and is written into the audit log.

**Owner:** Team

**Needed before:** PLAN-34

**Status:** Open

### Q-78 — Database role for the migrations

**Question:** Do the migrations get a database role of their own, apart from the role of the running server?

**Why it matters:** The database refuses to change or delete an entry of the audit log, with a trigger. The server owns its tables, because it also runs the migrations, so whoever takes over the server could remove the trigger first.

**Proposed default:** Two roles. One owns the tables and is used only by `Taxi.Host migrate`. The running server has a role that reads and writes rows, and only adds rows to the audit log. PLAN-41 separates them, and PLAN-42 keeps the password of the first one outside the running server.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-79 — Key of the panel in production

**Question:** Who creates the key that protects the keys of the panel in production, where is it kept, and who has a copy?

**Why it matters:** This key of the configuration encrypts the keys that are in the database, and those protect the cookies and the secrets of the second step. Whoever has the database and this key can read the secrets. When it is lost, nobody of the staff can sign in, and every second step has to be set up again. The signing key of `Q-75` is different: its loss costs no data.

**Proposed default:** The same person and the same store for secrets as in `Q-75`, and one more copy offline, never beside the copies of the database. It is changed once a year, and at once when somebody who knew it leaves, with the three steps of the developer guide.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-80 — A code of the second step used twice

**Question:** Is a code of the authenticator app refused when it was used once already?

**Why it matters:** The library of ASP.NET Core accepts the code of the present 30 seconds and of the two steps before and after, and keeps no record of the codes that were used. Whoever sees a code and also knows the password can use both again within about a minute. RFC 6238 says that a code is accepted once.

**Proposed default:** Yes. PLAN-41 stores the time step of the last accepted code with the credentials, and refuses that step and every older one.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-81 — Who makes a system administrator

**Question:** May somebody who manages staff but is no system administrator give the role `SystemAdmin`, or reset the sign-in of a system administrator?

**Why it matters:** Among the five initial roles only `SystemAdmin` has `perm.identity.staff.manage`, so the case does not exist yet. A company can give the permission to another role later. Its holder could then give full control to a second account.

**Proposed default:** No. Only a system administrator does either. PLAN-34 adds the refusal together with the pages for staff and roles. Until then the permission stays with `SystemAdmin`, and the audit log names who gave a role.

**Owner:** Team

**Needed before:** PLAN-34

**Status:** Open

### Q-82 — Permissions that nobody is asked for

**Question:** Does the limit of R-08, location, phone and storage, also count a permission that Android gives without asking, like the access to the network?

**Why it matters:** No app can reach the server without the permission of the network, and Android asks nobody for it. The built apps also hold one permission that a library declares for the app itself. The driver app holds three more that nobody is asked for: the service that sends the location while the app is hidden, the type of this service, and the processor that stays awake for it. The authority may compare the list of the installed app with the three words of the rule.

**Proposed default:** No. The rule means what a person is asked for. The technical file names every permission of both apps with its reason, from `apps/permissions.json`.

**Owner:** Authority

**Needed before:** PLAN-45

**Status:** Open

### Q-83 — The app of the test environment

**Question:** How does a build get the address of each environment, and can the app of the test environment stand beside the released one on the same phone?

**Why it matters:** The address is a build value today, and both builds have the same identifier and the same name. So the test app would replace the released one on a phone, with its session, and nobody could tell the two apart.

**Proposed default:** The pipeline gives the address of its environment to the build, and it is no secret. The app of the test environment gets its own identifier with the ending `.test`, a name with the word for test, and an icon of its own, so both can stand on one phone.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner left the answer to the agent on 2026-12-24, who took the proposed default (D-233)

### Q-84 — Pinning of the certificate

**Question:** Do the apps accept only the certificate or the key of our own server, beside the usual check of TLS?

**Why it matters:** Pinning stops somebody who can bring a false authority onto a phone. But a certificate that changes without a new app locks every rider and every driver out, and only an update of the app helps then.

**Proposed default:** No pinning in release 1. TLS with the authorities of the phone, and a release build that refuses an address without it. PLAN-41 looks at it again with the security test, and then with a second key in reserve.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-85 — The channel on several servers

**Question:** Does Redis carry the realtime channel from PLAN-17 on, or only when a second server of the application is planned?

**Why it matters:** A message reaches the connections of the server that sends it. With two servers and without Redis, a driver could miss an offer until the app reads it through REST. With Redis from the start, every message depends on one more service, also while there is only one server.

**Proposed default:** Redis comes with PLAN-17 for the positions and the locks of the offers, and carries the channel from the same plan on, so that a second server needs no change. The modules do not notice: they name a receiver and an event. PLAN-17 tests that a connection joins its groups before an app has read the state, because that takes a round trip then.

**Built on the default:** PLAN-17. The channel goes over the fast store in every environment, and an environment can say no with one setting. A connection hears `ChannelOpened` when it has joined its groups, and an app reads the state only then. While the store does not answer, the channel closes and the apps read through REST.

**Owner:** Team

**Needed before:** PLAN-17

**Status:** Open

### Q-86 — New connections from one address

**Question:** How many connections to the hubs may one network address open in a minute, and where is that limit?

**Why it matters:** The server limits the connections of a session, and refuses a caller without one. But each attempt costs a handshake and a look at the session. The mobile networks of Syria put many phones behind one address, so a low limit would lock honest people out, most of all when all of them come back after a stop of the server.

**Proposed default:** The reverse proxy limits it, together with the paths of the sign-in (`Q-73`): 300 new connections in a minute from one address, and an answer of 429 above that. The apps take it for a loss and try again with growing pauses. PLAN-41 measures it again with the load test.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner left the answer to the agent on 2026-12-24, who took the proposed default (D-234)

### Q-87 — Location all the time, battery saving and a start with the phone

**Question:** Does the driver app also ask for the location all the time and for the exemption from the battery saving, and does the sending begin by itself when the phone starts?

**Why it matters:** With the permission for the time in which the app is used, Android lets the sending begin only while the app is in front. It then goes on in the background. But after a restart of the phone, and after Android or the driver ended the app, nothing is sent until the driver opens it. Each of the two permissions costs the driver one more question with a page of the settings, and the store looks closely at the first one.

**Proposed default:** None of the three. The driver opens the app to go online, and the sending begins there. PLAN-27 asks for the exemption from the battery saving only on the phone models where the field trial shows gaps.

**Owner:** Team

**Needed before:** PLAN-27

**Status:** Open

### Q-88 — App removed from the recent apps

**Question:** What happens when a driver who is online removes the app from the list of recent apps?

**Why it matters:** The program of the app ends, and the service and the sending with it. The trial of PLAN-09 showed that nothing is sent until the driver opens the app again, and that the sending then begins by itself. A driver who clears the list by habit would disappear from the dispatch without knowing it, also in the middle of a trip. A service with a program of its own would live on, and would need a session, a channel and a sign-in of its own.

**Proposed default:** The one program stays. The app says before the first shift that it must stay open. The server sees the missing location after `cfg.tracking.presence_ttl_s`, gives no offer to this driver, and tells the driver by a push. PLAN-19 built it at the server, and PLAN-26 and PLAN-28 bring it to the phone.

**Owner:** Team

**Needed before:** PLAN-27

**Status:** Open

### Q-89 — A phone whose clock is wrong

**Question:** What does the system do with the locations of a phone whose clock is wrong?

**Why it matters:** The time of a point comes from the phone. A clock that is wrong by an hour makes a new location look old, or puts it into the future, and the presence, the map and the distance of a trip all read this time. Drivers change the clock by hand, and a phone without a network does not correct it.

**Proposed default:** A batch carries the time at which the phone sent it. PLAN-17 compares that with the time of its arrival, moves the points of the batch by the difference when it is above 30 seconds, and keeps both times. The app tells the driver to correct the clock when the difference is above 5 minutes.

**Built on the default, with one difference:** PLAN-17. The table keeps the three times. The moment that counts is the later of two readings, the measured time as it stands and the one that is moved by the difference, and never later than the arrival. So a time is never moved back, and it is moved forward also below 30 seconds: the server cannot see which clock stamped a point, and moving a right time back would make a driver silent who is there. The answer of a batch has the difference above 30 seconds. PLAN-27 tells the driver from 5 minutes on.

**Owner:** Team

**Needed before:** PLAN-17

**Status:** Open

### Q-90 — The whole country or the governorate

**Question:** Does the map keep the whole country, or is it cut at the governorate?

**Why it matters:** The governorate is Aleppo (D-228), and a trip may end anywhere on the covered map (the default of `Q-29`). The whole country costs little: a build takes less than a minute and is a file of 118 MB. A map that is cut is smaller, and ends at a straight edge in front of a driver who leaves the governorate.

**Proposed default:** The whole country. A cut is one line in `maps/area.json` and a new build.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-91 — A second font for the map

**Question:** Does the map need a second font for the letters that the font of the apps lacks?

**Why it matters:** A letter without a glyph is left out of a name. The first build has 45,439 names that a style can show. They use 88 letters that the font lacks: Latin letters with signs, such as ş, ā and ğ in at most 58 names each, and Hebrew, Cyrillic, Syriac and Chinese letters in at most 11 names each. Every letter of the Arabic alphabet, both kinds of digits and the English letters are there. A second font adds a file, a licence and names in scripts that no rider asked for.

**Proposed default:** No second font. The report of each build lists the letters with their numbers, and the field trial shows whether a rider or a driver misses one.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-92 — Icons on the map

**Question:** Does the map need icons, such as the arrows of one-way streets?

**Why it matters:** The style draws areas, lines and text. An arrow tells a driver at once which street may be entered. The instructions of the route already avoid a wrong street, and the voice names the turn. Icons need a sprite of our own, and more of them make the map less calm.

**Proposed default:** No icons in the first release, except what the apps draw above the map. PLAN-29 decides about the arrows when a driver follows a route.

**Owner:** Team

**Needed before:** PLAN-29

**Status:** Open

### Q-93 — The border and the Golan

**Question:** Which border of the country may the map show, and what does it show of the Golan?

**Why it matters:** The map data know two views of the border at the Golan. The extract of Syria holds only the line that Israel claims, with this remark, and neither the western line nor the roads and places of the Golan. A company with a Syrian licence should not show the line of another state as the border of the country, and the authority may ask for a certain picture. The company has to confirm the answer.

**Proposed default:** The style leaves out a border that only another country claims, so the map draws no line there. The Golan stays an area without content until the company decides. Another extract could fill it.

**Owner:** Team

**Needed before:** PLAN-12

**Status:** Open. On 2026-12-24 the owner left the answer to the agent, who keeps the proposed default until the company answers

### Q-94 — The two lists of the company

**Question:** Who gets the 100 addresses and the 50 trips with their real times from the company, and when?

**Why it matters:** N-12 and N-13 are promises that only these lists can prove. The lists of PLAN-11 have places that the map data know already, and no trip with a measured time. The speeds of the routes come from the profile of the tool, and nobody has compared them with a real street of the governorate.

**Proposed default:** The team asks the company for both lists as soon as the test environment runs, and has them before the field trial. Both are files with commas in the form of `maps/search-cases.csv` and `maps/route-cases.csv`, and `python tools/maps.py cases <file>` runs them. The addresses are places of the public, and no homes of customers.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-95 — The measure of the first letters

**Question:** Which measure takes the place of F-03/AC-1, by which 2 letters bring a place into the 10 results?

**Why it matters:** Two letters begin the names of thousands of places, so no search can promise this for every place. In the list of PLAN-11 ten places of different cities were typed letter by letter, with the position of a person in the same city. Eight of them were there after 2 letters, one after 3 and one after 6.

**Proposed default:** The place is among the results after its whole first word, for 9 of 10 places of the list of the company, with the position of a person in the same city. The search still starts at 2 letters, and the rule of the places table stays: its exact name comes first (F-03/AC-3).

**Built on the default:** PLAN-23 shows what the search finds from the letters of `cfg.maps.search_min_chars` on, and changed nothing of the search at the server. The app sends the position of the person with each question, which the measure needs.

**Owner:** Team

**Needed before:** PLAN-23

**Status:** Open

### Q-96 — The pause at an exchange

**Question:** May production have the pause of the route service and of the search service when a new map build takes over?

**Why it matters:** Tiles are exchanged without a pause. The two other services start again on the new data. On the computer of PLAN-11 the route service gave no answer for 5 seconds, and the search service for 15, at the exchange and at the way back. During this time a rider sees only the entries of the places table, gets no route, and a request for a trip cannot show its price.

**Proposed default:** Yes, once in a month and at the hour with the fewest trips. Without the pause a second pair of the services would run beside the first for some minutes, with about 1.3 GB more memory, and the reverse proxy would move the requests.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-97 — The source of the search data

**Question:** Do the search data stay the file that another project publishes every week, or are they imported from the extract of the map itself?

**Why it matters:** The file comes from the company GraphHopper, without a promise that it will be there next year. Its day differs from the day of the tiles and the routes by up to a week, so a new street can be on the map and not in the search. An import of our own needs a database of Nominatim, which is one more program with much memory and time for each build.

**Proposed default:** The published file stays. A build keeps its own copy, so a missing file stops only the next build and never a running service. When the file is missing for two months, the import of our own is built.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-98 — How a map opens in the test environment and in production

**Question:** Which place and which zoom does a map show first, before somebody moves it, in the test environment and in production?

**Why it matters:** The server does not start without this value outside the computer of a developer. The governorate of the company was not in the repository. A rider whose position is not known, and every staff member, sees this view first. A wrong city makes the map look broken.

**Proposed default:** The middle of the largest city of the governorate at zoom 11, which shows the city with its surroundings. Until the governorate is known, the middle of Damascus, `33.5138,36.2765,11`. When the zones exist (PLAN-14), the middle of the service area.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner named Aleppo on 2026-12-24 (D-228) and left the rest to the agent, who took the proposed default (D-229)

### Q-99 — The phone of the gate G0

**Question:** On which phone is the map shown at the gate G0?

**Why it matters:** Until now only an emulator with the graphics card of a computer has drawn the map. A cheap phone has another graphics chip, less memory and a slower network. The time until the map is shown (N-38), the names and the heat of the phone are known only there. A phone without Google Play services is one more case.

**Proposed default:** The cheapest Android phone that a driver of the company really uses, with Android 8 to 10 and 3 GB of memory, on a cable with `python tools/map_trial.py`, and afterwards against the test environment over the mobile network.

**Owner:** Team

**Needed before:** PLAN-13

**Status:** Closed. The owner left the answer to the agent on 2026-12-24, who took the proposed default (D-230)

### Q-100 — iOS 15.5 as the oldest one

**Question:** Does iOS 15.5 become the oldest iOS of both apps, in place of iOS 15?

**Why it matters:** N-36 names iOS 15 and newer. The map library asks for iOS 15.5. A phone with iOS 15.0 to 15.4 can take the update to a later 15 without a new phone, so nearly nobody loses the app, but the number stands in the requirement and in the text of the store.

**Proposed default:** Yes, 15.5, when an app for iOS is built at all (`Q-14`). N-36 then changes its number.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-101 — The version before, after a migration

**Question:** Must every migration keep the version before it working?

**Why it matters:** The way back keeps the database, because everything after the copy would be lost otherwise. The old server then meets the new tables. When a migration takes a column away, the old one fails, and only the way back with the copy is left.

**Proposed default:** Yes, from the first release of production on. A column goes one release after the last version that reads it. A test starts the version before against the new tables, and the pipeline runs it with every request.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-102 — The pause of a release

**Question:** May a release of production have a pause?

**Why it matters:** The server stops before the migrations, and nobody gets an answer for about ten seconds. The apps try again by themselves. A second server without a pause needs more memory, and Q-101 answered with yes.

**Proposed default:** Yes, at an hour with few trips, while the pause stays below 30 seconds. PLAN-43 measures it with the load of a whole fleet.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-103 — The registry of the company

**Question:** Where does the registry of the images stay once production exists?

**Why it matters:** Each environment has one of its own on its host now. When the host is gone, its images are gone too, and production needs them for the way back.

**Proposed default:** Each environment keeps its own. The backups of PLAN-42 take the images that run and the ones before them to a second place. What production gets is what the test environment ran, with the same digests.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-104 — The certificate of production

**Question:** Which authority gives the certificate of production, and what happens when it refuses?

**Why it matters:** The large authorities belong to companies of other countries, and one can end its service for an address here from one day to the next. Without a certificate both apps and the panel stop.

**Proposed default:** A public authority through ACME, and a second one of another company in the settings. The proxy asks the second one when the first refuses. An alarm comes 20 days before the end of a certificate. Somebody tried the way with two files once.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-105 — A line of the proxy for a request

**Question:** Does the security work need a line of the proxy for each request, and in which form?

**Why it matters:** The proxy writes none, so nobody sees an attack at the door afterwards. A line with an address and a tile says where a person looked. A rule of the authority can ask for the address of a sign-in.

**Proposed default:** One line for each answer of the kind 4xx or 5xx, without a path below `/tiles` and without a query, with the group of the path in its place. The address of the client is kept for a short time that Q-67 gives, and in no other log.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-106 — The way of a test app to a phone

**Question:** How does a test app reach the phone of a driver?

**Why it matters:** The pipeline keeps both test apps with its run for seven days, and only who can read the repository gets them. A driver of the field trial has no account there, and each new version has to reach them.

**Proposed default:** The company hands the first one over by itself. Later versions come from a page of the test environment behind the door of the team, with the hash beside each file. PLAN-44 gives the test apps a key of their own.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-107 — The rights of an environment on its host

**Question:** With which rights does the account of a production host work?

**Why it matters:** An account that starts containers has all rights of its host. Whoever has the key of a person, or can bring an image with the key of the pipeline, can do everything there. For a test environment without real people that is enough.

**Proposed default:** An engine without the rights of the root for production, with an account of its own. A release needs the approval of a person, and the host takes only an image that the test environment ran.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-108 — The distinguishing mark of a vehicle

**Question:** What is the distinguishing mark that the regulation wants, and may a vehicle work without one?

**Why it matters:** The regulation names a mark and does not describe it. A vehicle without one may break a condition of the licence.

**Proposed default:** A text that may stay empty. The list of the vehicles shows which ones have none, and nothing stops such a vehicle.

**Owner:** Authority

**Needed before:** PLAN-33

**Status:** Open

### Q-109 — The colours of the vehicles

**Question:** Does the list of 12 colours fit the vehicles of the company, and how does an app name a colour?

**Why it matters:** A rider looks for the vehicle by its colour, in his own language. A free text would exist in one language alone.

**Proposed default:** The list of PLAN-14. Each app gets a text for every colour, and a new colour is a change of the code.

**What is built on it:** the server sends the name of the colour in the language of the app, and PLAN-25 shows this name with a dot for each of the twelve (D-615). The app has no text of its own for a colour. A colour that it does not know has its name and no dot.

**Owner:** Team

**Needed before:** PLAN-25

**Status:** Open

### Q-110 — A small overlap of two zones

**Question:** How small may the overlap of two zones be before a fare rule is refused for it?

**Why it matters:** Two zones that were drawn side by side can share a strip of some centimetres. The rule of F-15 BR-7 would refuse a fare rule because of it.

**Proposed default:** Every overlap that is more than a border counts. A corner that is dropped near a corner of another zone takes its place, so no strip comes up.

**Built on the default:** PLAN-15 refuses every overlap of two zones that carry a fare rule of one service type.

**Owner:** Team

**Needed before:** PLAN-15

**Status:** Open

### Q-111 — The driver of a vehicle that is switched off

**Question:** What happens to a driver whose vehicle staff switch off?

**Why it matters:** The driver may be online or in a trip at that moment. PLAN-14 changes the record alone.

**Proposed default:** He cannot go online with it. A trip that has begun goes on to its end.

**Owner:** Team

**Needed before:** PLAN-33

**Status:** Open

### Q-112 — The first zones of the company

**Question:** Who draws the first zones, and does the company need an import from a file?

**Why it matters:** Without an active zone no trip can start. A company that has its zones in another program would draw them twice.

**Proposed default:** Staff of the company draw them in the panel. No import is built.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-113 — The questions about a zone

**Question:** Does a question about a zone need a copy in the memory of the server?

**Why it matters:** Every estimate and every request asks which zones hold a point, and each question goes to the database. With 200 zones an index answers it.

**Proposed default:** No copy. The database answers each time, and PLAN-43 measures it under load.

**Owner:** Team

**Needed before:** PLAN-43

**Status:** Open

### Q-114 — Zones with equal prices

**Question:** May two zones overlap that carry a fare rule of one service type, when their prices are equal?

**Why it matters:** F-15 BR-7 speaks of zones with different fare rules. Prices that are equal today can differ after the next version, and then nothing would say which one counts in the overlap.

**Proposed default:** They may not. The rule holds for every two active zones that carry the same service type, whatever their prices are. Used in F-15.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-115 — Time between a publication and its start

**Question:** Must a new fare be published a least time before it starts?

**Why it matters:** R-15 asks for published prices. A fare that starts one minute after its publication is on the price page, and nobody had the time to read it.

**Proposed default:** Any moment in the future is allowed. The company chooses it with the approval. Used in C-08.

**Owner:** Authority

**Needed before:** PLAN-39

**Status:** Open

### Q-116 — One estimate for several trips

**Question:** May one estimate start more than one trip?

**Why it matters:** A rider can send a request twice, or cancel a trip and ask again within the validity of the estimate.

**Proposed default:** A trip uses an estimate once. Reading it does not use it up, so PLAN-16 decides where the use is stored. Used in F-04, F-05.

**Built on the default:** PLAN-16. The trip names its estimate, and an index of the database lets one trip do so. A second one is refused with `trips.estimate_used`. More trips from one estimate would need another index and no other change.

**Owner:** Team

**Needed before:** PLAN-16

**Status:** Open

### Q-117 — Life and number of the estimates

**Question:** How long is an estimate kept after its end, and for how many may a rider ask?

**Why it matters:** An estimate holds two places of a person, so it should live short. Without a limit an app with a fault could keep the route service busy.

**Proposed default:** 60 minutes after its end, and 30 requests in 5 minutes. Used in F-04 and in the conventions, sections 10 and 13.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-118 — Sample trips of the comparison

**Question:** Which three trips does the comparison of a new fare calculate?

**Why it matters:** They should be trips that the riders of the town really make. Trips that nobody makes hide what a new price means.

**Proposed default:** 2 km in 6 minutes, 7 km in 18 minutes and 20 km in 40 minutes. Used in F-15.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-119 — Fares after a change of the currency code

**Question:** What happens to the prices when the code of the currency changes?

**Why it matters:** `cfg.fare.currency` is one setting. An amount in the old currency under the new code would be a wrong price.

**Proposed default:** A version keeps its code, and only a new version has the new one. So staff publish new versions that start at the change. Used in F-04, C-08.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-120 — End of the fares of a zone

**Question:** How do the fares of one zone end, so that the fare for all zones counts there again?

**Why it matters:** A version ends only when the next one of its series starts. A series of a zone has no last version.

**Proposed default:** It does not end. Staff switch the zone off and draw a new one that carries nothing. Used in F-15.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-121 — A public name for the test environment

**Question:** Does the test environment get a public name?

**Why it matters:** It has the address of its host. Every installed test app and every link holds that address, and a new address of the host ends all of them at once.

**Proposed default:** The address, until the owner has a name. Then a new description, a setup and a release bring the name, and every tester installs a new test app.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-122 — The host of the load trial

**Question:** Does the test environment stay beside a neighbour when the load trial comes?

**Why it matters:** A load trial takes what it gets. On a shared host the limits of ours would be measured and not the system, and the neighbour would feel it.

**Proposed default:** The load trial needs a host of its own. The shared one keeps the test environment of every day.

**Owner:** Team

**Needed before:** PLAN-43

**Status:** Open

### Q-123 — The neighbour needs port 80

**Question:** What happens when the neighbour of a shared host needs port 80 itself?

**Why it matters:** The authority proves an address there, every few days. Without the port the certificate ends within a week, and with it every way into the environment.

**Proposed default:** Ours gives the port back and takes a certificate from files, which the owner brings. With a public name, a proof through the DNS becomes possible too.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-124 — An address as the public address of the server

**Question:** Shall the server itself take an address of IPv4 as its public address?

**Why it matters:** PLAN-13 refuses it, so the proxy tells the server an inner name and translates the public one (D-310). It works, and it is one more thing to know. A name for the environment (Q-121) makes both needless.

**Proposed default:** No. The proxy translates while the test environment has an address, and production has a name.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-125 — A release of the neighbour and our pipeline

**Question:** May the pipeline go on after the neighbour changed by its own release?

**Why it matters:** The guard cannot know who changed the neighbour. So each release of the neighbour stops our next one until a person accepts the new picture (D-318). When both release often, ours waits often.

**Proposed default:** A person accepts it: `python tools/deploy.py picture test --accept`. The pipeline never does it by itself.

**What PLAN-18 built on it:** A run of an agent accepts a release of the neighbour only with the word of the owner in the message that started it, and only by the conditions of PLAN-18 section 3.16 (D-439). The pipeline accepts none.

**What PLAN-19 changed:** The word of the owner is needed as before. The new condition is PLAN-19 section 3.17 (D-480): a new container of the neighbour may have ended, because a job runs once, while at least as many run as before and no more have ended than before.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-126 — What the trip number shows

**Question:** May the number of a trip show how many trips the company has?

**Why it matters:** The number grows by one with every trip. Whoever requests a trip today and another one next week can count what lies between them. A number that says nothing is longer and harder to say on the phone.

**Proposed default:** A number that grows, with gaps. It is short, and staff find a trip by it.

**Built on the default:** PLAN-20 gives each invoice a number that grows by one without a gap. It says as much as the number of a trip: how many trips were completed. The rider and the driver see it. PLAN-24 shows the number of a trip on its place in the rider app, as the server gives it.

**Owner:** Team

**Needed before:** PLAN-24

**Status:** Open

### Q-127 — A refused request and the limit of a rider

**Question:** Does a request that was refused count for `cfg.security.trip_requests_per_h`?

**Why it matters:** A rider whose estimate has ended tries again, and should not lose one of the ten. A program that asks again and again is refused each time, and only the limits of the proxy and of the estimates slow it down.

**Proposed default:** No. Only a trip that was created counts.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-128 — How old the place of an arrival may be

**Question:** How old may the newest place of a driver be for «وصلت», and does a mock location count?

**Why it matters:** The phone sends a place every few seconds. A weak network keeps the newest one back, and then a driver who stands at the door is refused. An old place lets a driver arrive who has left again.

**Proposed default:** 60 seconds, from the measurement on the phone to the moment of the press. A mock location never counts.

**Built on the default, with one difference:** PLAN-16 and PLAN-17. The 60 seconds count from the moment that counts, which allows for a wrong clock of the phone. A mock location counts for the arrival exactly while `cfg.security.mock_location_block` is off, as it then counts everywhere.

**Owner:** Team

**Needed before:** PLAN-29

**Status:** Open

### Q-129 — What an acceptance asks of the vehicle

**Question:** Does the trip itself check that the vehicle is switched on and has the service type of the trip?

**Why it matters:** The dispatch chooses the driver with the vehicle, and staff can switch a vehicle off a second later. Two places that check the same rule can differ.

**Proposed default:** No. The dispatch checks it, and the trip asks only whether the vehicle exists.

**What PLAN-18 built on it:** The default. The dispatch asks for the vehicle when it chooses the driver and again at the acceptance: this driver has it, it is switched on, and it fits. A vehicle that is switched off in the last moment between that question and the trip still gets the trip.

**Owner:** Team

**Needed before:** PLAN-18

**Status:** Open

### Q-130 — The reason of a lower amount

**Question:** Is the reason of a lower amount a free text or one of a list?

**Why it matters:** A list can be counted in a report and typed with one tap. A text says what happened, and it may name a person.

**Proposed default:** A text of 1 to 200 characters. No answer and no event has it.

**Owner:** Team

**Needed before:** PLAN-30

**Status:** Open

### Q-131 — The places in a kept answer

**Question:** May the answer that is kept for a repeated request hold the places of its trip?

**Why it matters:** The first answer has the pickup point, the destination and the way between them. It is kept for `cfg.security.idempotency_ttl_h`, 24 hours at first, beside the trip that keeps the same places.

**Proposed default:** Yes. It is deleted with the answer, and no log has it.

**Built on the default:** Since PLAN-20 the kept answer of a completion also holds the first name of the rider, because the driver gets the trip with it. It goes with the answer. No kept answer holds a trip code.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-132 — A driver who gives trips back often

**Question:** Does something limit a driver who gives trips back again and again?

**Why it matters:** Each time a rider waits longer, and it costs the driver nothing. A limit could also hit a driver with a broken vehicle.

**Proposed default:** Nothing limits it. The trip events have every case with its reason, and a report shows them.

**Owner:** Team

**Needed before:** PLAN-36

**Status:** Open

### Q-133 — An old app version in an open trip

**Question:** Do the paths of an open trip stay open to an app below the minimum version?

**Why it matters:** Conventions section 11 says that the check of the version never interrupts a trip. The server refuses every path of an old app today, and since PLAN-16 trips exist. A driver could then not end a ride until the app is updated.

**Proposed default:** Yes, as the conventions say. PLAN-41 builds the exception, before production, and until then the minimum version is not raised while trips are open.

**What PLAN-24 did:** It has the first screen of a trip, and by the default of before it had to build the exception. It did not. The exception is one rule for the server and for both apps, over every path of an open trip, and a part of it protects nobody: a driver in a ride would still be shut out. It is built once, when every screen of an open trip exists. PLAN-24 is done, so the question stands before PLAN-41 now.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-134 — The clock that stamps a point

**Question:** Which clock stamps a point on the phones of the drivers, and shall the driver app tell the age of a point by a clock that never jumps?

**Why it matters:** A phone gives a point the time of the satellites or its own, and nothing says which. The server therefore counts the later of two readings. A point can count as newer than it is, by the time that the phone kept it, and a driver without a network looks present that much longer. No test of PLAN-17 had a phone.

**Proposed default:** The rule of PLAN-17: the later reading, and never later than the arrival. PLAN-27 looks at the phones of the drivers, and when their clocks differ it sends the age of each point beside its time.

**What PLAN-21 adds:** the age of a press needs no right clock, because both of its moments come from one phone. The points of a wrong clock stand in the month that the clock names, or in `location_pings_elsewhere`, and count by their moment as before. One case stays: the points of a phone whose clock is ahead count from their arrival on. When it sends its queue only after the press, they are no part of the ride.

**Owner:** Team

**Needed before:** PLAN-27

**Status:** Open

### Q-135 — The vehicle of a driver before PLAN-33

**Question:** With which vehicle does a driver work until PLAN-33 joins the two?

**Why it matters:** A trip that is accepted names its vehicle, and the rider sees it. Since PLAN-17 a driver can be available, and nothing knows with which vehicle.

**Proposed default:** PLAN-18 asks for the vehicle of a driver through an interface, and a command of the team sets it until PLAN-33.

**What PLAN-18 built on it:** The default: `IDriverVehicles`, and the command `set-vehicle`. A driver without a vehicle goes online and gets no offer. Nothing keeps two drivers from one vehicle yet.

**Owner:** Team

**Needed before:** PLAN-18

**Status:** Open

### Q-136 — The program of the fast store

**Question:** Does Valkey stay the program of the fast store?

**Why it matters:** BUILD-PLAN writes Redis. Its versions under the BSD licence get no repairs any more, and the newer ones come under licences that ask more of whoever runs them. Valkey is the free continuation and speaks the same protocol. Another program would be another image and another look at the licences.

**Proposed default:** Yes. The image is pinned by its digest, and a release with a repair is taken like one of the database.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-137 — The length of the presence

**Question:** Is a presence of 60 seconds long enough for a vehicle that stands and sends every 30?

**Why it matters:** Two locations that are lost on the way, or that are not exact enough between high houses, end the presence. The driver then gets no offers until the next one, and a notification says that he is silent.

**Proposed default:** The settings as they are. The field trial of PLAN-44 counts the presences that ended while the driver was there.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-138 — A driver who is online and absent for long

**Question:** Does the system set a driver offline who is online and absent for a long time?

**Why it matters:** A driver who forgets to go offline stays online for days. He gets no offers, because he is not present, and yet every list has him as online.

**Proposed default:** No. A report counts the present time alone, and the driver goes offline by himself or with the end of his session.

**Owner:** Team

**Needed before:** PLAN-36

**Status:** Open

### Q-139 — How long a point is kept that does not count

**Question:** Is a location that failed a check kept as long as one that counts?

**Why it matters:** Such a point is no part of a distance, and it still says where a person was. Staff need it to see a false location, and the field trial needs it to judge the checks.

**Proposed default:** Yes, as long as an accepted one, and it goes with the same deletion.

**Built on the default:** PLAN-21. A track keeps a refused point with its verdict, as long as an accepted one.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-140 — A free slot of a broadcast

**Question:** When one of five open offers ends, does the next driver get one at once, or only when all offers of the group have ended?

**Why it matters:** At once is faster for the rider. With groups the five nearest drivers decide first, and nobody farther away gets the trip while one of them still thinks.

**Proposed default:** At once.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-141 — The radius while an offer is open

**Question:** Does the radius grow while a driver still has an open offer of the trip?

**Why it matters:** A search with one driver nearby waits for this driver up to 15 seconds before it asks anybody farther away. A radius that grows earlier saves that time, and a far driver can then win against a near one who was about to accept.

**Proposed default:** No. It grows when no offer is open and nobody is left inside it.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-142 — The destination on the card of an offer

**Question:** Does the card show the destination to a driver who has not accepted yet?

**Why it matters:** A driver who sees it can reject short or unwelcome rides. A driver who does not see it accepts without knowing where the ride leads, and may give the trip back. The place of a rider is also seen by drivers who never drive this ride.

**Proposed default:** Yes, as BR-7 of F-05 says, and only while the offer is open.

**Owner:** Team

**Needed before:** PLAN-28

**Status:** Open

### Q-143 — The card without an arrival time

**Question:** What does the card say in place of the arrival time while the route service is away?

**Why it matters:** The server knows only the straight line then. A driver could take these metres for the way on the road.

**Proposed default:** The metres as the crow flies, with words that say so.

**Owner:** Team

**Needed before:** PLAN-28

**Status:** Open

### Q-144 — A driver who lets every offer end

**Question:** Does the system set a driver offline who lets offers end again and again?

**Why it matters:** Each offer that nobody answers costs the rider up to 15 seconds. The phone may lie in the vehicle while its driver is away.

**Proposed default:** No. A report counts the offers that ended, and staff speak to the driver.

**Owner:** Team

**Needed before:** PLAN-36

**Status:** Open

### Q-145 — A trip for a driver who rejected it

**Question:** May staff give a trip to a driver who rejected it, or who let its offer end?

**Why it matters:** The search never asks this driver again. A staff member may have called the driver in the meantime.

**Proposed default:** Yes. Only a driver who gave the trip back never gets it again.

**Owner:** Team

**Needed before:** PLAN-32

**Status:** Open

### Q-146 — How long an offer is kept

**Question:** How long does the server keep the offers of a trip?

**Why it matters:** They say which driver was asked, when, how far away, and what the answer was. Staff need them to explain why a driver got a trip. They hold no place and no name.

**Proposed default:** As long as the trip that they belong to.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-147 — The project at Google

**Question:** Who makes the project at Google that the pushes need, and does the company get one of its own before production?

**Why it matters:** Without a project no push reaches a phone. Its key can send to every phone with our app, and whoever owns the project can take it away.

**Proposed default:** One project of the team for both apps in the test environment, and one of the company before production. The owner makes it and hands over the path of its key, and `push-key` brings the key to the host.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-148 — Phones without the services of Google

**Question:** What do people get whose phone has no services of Google?

**Why it matters:** A push of FCM reaches no such phone. Some phones that are sold in Syria have none. How many riders and drivers have one is not known.

**Proposed default:** No push. The list, the realtime channel and an SMS for the kinds of `cfg.messaging.sms_events` reach them. The name of the push service stands beside each push token, so another service can join later.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-149 — The name of the driver in a push

**Question:** May the name of the driver stand in a push?

**Why it matters:** A rider would know from a locked phone who comes. The push passes through a service outside Syria, and everybody who sees the phone reads it.

**Proposed default:** No. The text of the list has the name, and the push leaves it out.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-150 — The push for an offer

**Question:** Does the push for an offer go out at once, and not only when no app has read the card after `cfg.messaging.push_delay_s`?

**Why it matters:** An offer has 15 seconds. With a delay of 5 seconds a driver whose app is asleep has at most 10 of them. A push at once would ring beside the card on every phone that is awake.

**Proposed default:** After the delay, as every other one.

**Owner:** Team

**Needed before:** PLAN-28

**Status:** Open

### Q-151 — A notification on a second phone

**Question:** Does a notification that one phone has received still go as a push to the other phones of the person?

**Why it matters:** A rider can be signed in on several phones. One that lies at home and stays open would keep the push from the phone in the hand.

**Proposed default:** No. Whoever has read it on one phone needs no push.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-152 — The kinds that go by SMS

**Question:** Which kinds go by SMS beside the codes, when no push could be handed over?

**Why it matters:** Every SMS has a cost. Without one a person whose phone gets no push sees a change only in the open app.

**Proposed default:** None. The administrator can add one with `cfg.messaging.sms_events`, for example `ntf.driver_arrived_rider`.

**Owner:** Team

**Needed before:** PLAN-37

**Status:** Open

### Q-153 — An alert that nobody has seen

**Question:** Is an alert for staff kept until a staff member has seen it?

**Why it matters:** `TripNeedsAttention` reaches only the pages that are open. At night nobody may look, and a trip in the mode `Manual` waits for a person.

**Proposed default:** No, until the notification center of release 3 (F-33). The overview of PLAN-31 lists the trips that need somebody, whenever it is opened.

**Owner:** Team

**Needed before:** PLAN-31

**Status:** Open

### Q-154 — A push through a service outside Syria

**Question:** Does a push through a service outside Syria need the consent of the person?

**Why it matters:** The service learns the identifier of the app on this phone, the time, and a sentence about a trip without a name. The rule about sharing the data of a subscriber asks for the consent (R-12), and the one about hosting speaks of the servers alone (R-01).

**Proposed default:** The push holds nothing that says who the person is, the privacy policy names the service, and `cfg.feature.push` can switch the pushes off.

**Owner:** Authority

**Needed before:** PLAN-39

**Status:** Open

### Q-155 — The row of the invoice numbers

**Question:** Do the numbers of the invoices begin again each year, or have a sign before them?

**Why it matters:** Some companies write `2027-000123`. The numbers have no gap, and a number that was given never changes, so another form can only count for new invoices.

**Proposed default:** One row of numbers from 1 on, without a sign.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-156 — What else an invoice says

**Question:** What does an invoice have to say beside F-10/BR-7, for example for the tax administration?

**Why it matters:** A tax number of the company, a tax amount or an address can be a duty. An invoice is a view of its trip, so what it lacks today cannot be added to an old one without a rule.

**Proposed default:** What F-10/BR-7 lists, and nothing more.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-157 — A field for the first name

**Question:** Does a person get a field of its own for the first name?

**Why it matters:** The first name follows from the whole one by a rule for the usual cases. A rare name can come out too short, and nobody can correct it.

**Proposed default:** No. The rule of PLAN-20 decides.

**Owner:** Team

**Needed before:** PLAN-33

**Status:** Open

### Q-158 — A new code from staff

**Question:** May staff issue a new trip code while the old one still counts, and with the permission that also reads one?

**Why it matters:** Whoever may read a code can already start a ride with a driver, so a second permission protects little. A new code while the old one counts can confuse a driver who types at this moment.

**Proposed default:** Yes to both. Each act has its entry in the audit log.

**Owner:** Team

**Needed before:** PLAN-32

**Status:** Open

### Q-159 — The comment of a rating

**Question:** How long is the comment of a rating kept, and may staff take one away?

**Why it matters:** A comment is a free text about a person, and it can name somebody or insult. The trip and its rating stay for ever.

**Proposed default:** As long as the trip, and nobody takes one away.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-160 — A trip that a driver gave back

**Question:** What does a driver see in his history of a trip that he gave back?

**Why it matters:** F-10/BR-4 shows him the trip. Its places are those of a rider whom somebody else drove.

**Proposed default:** Its number, both moments and the service type, and no place.

**Owner:** Team

**Needed before:** PLAN-30

**Status:** Open

### Q-161 — What a track keeps of a point

**Question:** Does a track have to keep more of a location than its moment, its place, its verdict and the mark of a mock location?

**Why it matters:** After some weeks the raw points are removed, and nothing brings back what a track lacks: the accuracy, the speed, the direction and the three times of a point. The regulation asks for the traffic and location data of a year, and does not say which fields.

**Proposed default:** No. The way and its times are there, for every driver and not only for rides.

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-162 — A final fare that was measured wrongly

**Question:** What do staff do for a rider whose final fare was measured wrongly?

**Why it matters:** A match can add a way that nobody drove, and a phone can lose its points. Staff see it, and no path changes a final fare after the end of a ride (C-15/BR-7).

**Proposed default:** The system changes nothing. Staff settle it with the rider outside the system.

**Owner:** Team

**Needed before:** PLAN-38

**Status:** Open

### Q-163 — How old a press may be

**Question:** Is there a limit for the time between the press that ends a ride and its sending?

**Why it matters:** A phone without a network sends the end later, and the server believes the time between the two moments. A driver who changes the clock of the phone in between can make his ride end earlier, and never later than the arrival.

**Proposed default:** No limit, but the start of the ride: a press before it is not believed.

**Owner:** Team

**Needed before:** PLAN-29

**Status:** Open

### Q-164 — The hours of a compaction

**Question:** In which hours may a compaction begin?

**Why it matters:** One of its steps can hold up the writing of locations for two seconds, and it reads a whole month. A month of 300 drivers needs about half an hour by calculation.

**Proposed default:** Between 01:00 and 05:00 Damascus time. A run that began goes on after that, month by month only inside these hours.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-165 — The driven way in a past trip

**Question:** Does an app show the line of the way that was really driven in a past trip?

**Why it matters:** The final fare follows the driven way since PLAN-21, and the app shows the planned line beside its metres. A driven line says exactly where two people were.

**Proposed default:** No. The app shows the planned line and the metres that counted.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-166 — A trace without its beginning or its end

**Question:** Do staff hear of a ride whose trace lacks its beginning or its end?

**Why it matters:** Nothing is added before the first and after the last point, so such a ride is measured too short. Nobody is told, unless the fare is far from its estimate.

**Proposed default:** No. The alert for a large difference tells the cases that matter.

**Owner:** Team

**Needed before:** PLAN-32

**Status:** Open

### Q-167 — Acceptances of a deleted account

**Question:** Do the acceptances of a rider stay when the rider deletes the account?

**Why it matters:** They prove that somebody accepted a version. After the deletion nothing says who that was.

**Proposed default:** Yes. An acceptance holds the identifier of the account, the version and the time, and neither a name nor a number. No acceptance is ever deleted (C-06/BR-5).

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-168 — Comment of a rating after a deletion

**Question:** Does the comment of a rating stay in its trip when its rider deletes the account?

**Why it matters:** The rider wrote it, and a person can name somebody in it.

**Proposed default:** Yes. It belongs to the trip, as the stars do.

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-169 — The block of a number without an account

**Question:** How do staff lift the block of a number whose account was deleted?

**Why it matters:** The block stays with the fingerprint of the number (F-12/BR-10). No account is left that a page could show.

**Proposed default:** A member of staff types the number, and the server lifts the block of its fingerprint, with `perm.identity.rider.block` and an audit entry that masks the number.

**Owner:** Team

**Needed before:** PLAN-34

**Status:** Open

### Q-170 — How long a kept block stays

**Question:** How long does the server keep the fingerprint of a blocked number whose account was deleted?

**Why it matters:** It is the one thing of a person that has no end after a deletion.

**Proposed default:** Until staff lift the block.

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-171 — A registration that nobody finished

**Question:** Is an account removed with its number when nobody finishes its registration?

**Why it matters:** Such an account has a number and no trip. The number stays for as long as nobody deletes it.

**Proposed default:** Not before PLAN-40 decides it together with the old codes.

**Owner:** Team

**Needed before:** PLAN-40

**Status:** Open

### Q-172 — A new number key after a loss

**Question:** How does a new number key begin when the key of the panel was lost for good?

**Why it matters:** Without a key that can be read nobody can delete an account, and no kept block is seen. Nothing replaces the key by itself (D-543).

**Proposed default:** A command of the server removes the number key together with every fingerprint, and the server makes a new one. Every kept block is gone then.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-173 — A backup from before a deletion

**Question:** What does a restored backup do with an account that was deleted after it was made?

**Why it matters:** The restore brings the name, the number and the account back.

**Proposed default:** Nothing by itself. The guide of the restore says so, and names what a person has to do.

**Owner:** Team

**Needed before:** PLAN-42

**Status:** Open

### Q-174 — The text of the deletion code at the provider

**Question:** Does the SMS provider have to know the text of the deletion code beforehand?

**Why it matters:** Some providers send only texts that they have approved. A new kind would be refused there.

**Proposed default:** The text is handed in with the others.

**Owner:** Team

**Needed before:** PLAN-37

**Status:** Open

### Q-175 — The time of an answer at the deletion with a number

**Question:** May the time of an answer tell whether a number belongs to a rider?

**Why it matters:** `POST /auth/account-deletion/code` gives the same answer for every number, and sends a message only to a rider. With a real provider the answer for a rider takes longer, and a failure of the provider shows.

**Proposed default:** No. PLAN-37 hands the message over after the answer on this path.

**Owner:** Team

**Needed before:** PLAN-37

**Status:** Open

### Q-176 — The precise location of a rider

**Question:** May the rider app ask for the precise location, or for the approximate one alone?

**Why it matters:** R-08 allows the location and says nothing of its accuracy. A pickup point needs a place that is right to some metres. An approximate one is right to a few kilometres.

**Proposed default:** The precise one, while the app is in use and never in the background. The app works without it, and takes an approximate one when the person gives only that.

**Owner:** Authority

**Needed before:** PLAN-44

**Status:** Open

### Q-177 — How long a saved address stays

**Question:** Does a saved address stay as long as its account lives?

**Why it matters:** It tells where a person lives and works. No other rule removes it.

**Proposed default:** Yes, until its owner deletes it, or the account.

**Owner:** Authority

**Needed before:** PLAN-40

**Status:** Open

### Q-178 — Staff and the saved addresses

**Question:** May staff read a saved address of a rider for a complaint?

**Why it matters:** A complaint can speak of a pickup point. The trip has its two places already.

**Proposed default:** No. No path and no page of staff shows a saved address.

**Owner:** Team

**Needed before:** PLAN-38

**Status:** Open

### Q-179 — The name of the point of a saved address

**Question:** Does a saved address keep the name that the map gave its point?

**Why it matters:** Without it the app asks for the name again when it shows the form of the address. With it the name grows old and has one language.

**Proposed default:** No. The description of the rider names it.

**Built on the default:** PLAN-24 changed nothing of it. A trip point that comes from a saved address shows its type and the description of the rider.

**Owner:** Team

**Needed before:** PLAN-24

**Status:** Open

### Q-180 — A limit for the questions of a search

**Question:** Does the server limit how many questions of a search one rider asks?

**Why it matters:** Each pause in the typing of a text is a question to the search service.

**Proposed default:** No. The app waits between two questions, and PLAN-43 measures the load.

**Owner:** Team

**Needed before:** PLAN-43

**Status:** Open

### Q-181 — A location far from the map

**Question:** What does the main map do with a location far from the map of the company?

**Why it matters:** A rider who is abroad sees an empty map, because no tiles exist there.

**Proposed default:** The map goes there as to every other location, and the pin sets a point there. The search, the saved addresses and the pin lead back. A request there is refused with its estimate (PLAN-24).

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-182 — The last destinations

**Question:** Does the home show the last destinations of a rider?

**Why it matters:** It would save typing. It would also keep where a person goes.

**Proposed default:** No. Nothing of a search is kept. A rider saves an address instead.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-183 — The own location in the driver app

**Question:** Does the driver app read its own location through the member `taxi_own_location`?

**Why it matters:** It has a member of its own, which sends the location also while the app is hidden. Two readers of one phone would ask twice.

**Proposed default:** No. The driver app has its own.

**Owner:** Team

**Needed before:** PLAN-27

**Status:** Open

### Q-184 — The trial of the main map on a device

**Question:** Who teaches `tools/map_trial.py` the way to the map of the rider app?

**Why it matters:** The trial opened the temporary screen of the map, which the rider app does not have any more. It also did not know the two documents of a registration since PLAN-22. Condition 2 of the gate G0 names it for both apps.

**Proposed default:** PLAN-44, with a phone in the hand. Until then the trial takes the driver app alone, and a person looks at the main map by hand.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-185 — The end of a search on the waiting screen

**Question:** Does the waiting screen show how long a search may still take?

**Why it matters:** A rider who sees an end knows when to look for another way. The time that is left is also a promise: a driver who gives the trip back begins it anew. The total search time is sent to no app today.

**Proposed default:** No. The screen shows how long the search has run, and the total search time is sent to no app.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-186 — A new estimate without a press

**Question:** Does the app ask for a new estimate by itself when one has ended?

**Why it matters:** The rider would always see an amount that holds. But a phone that lies on a table with the sheet open would ask the route service every ten minutes, and an amount would change under the finger of the rider.

**Proposed default:** No. The sheet says that the estimate has ended, and the rider presses a button for a new one.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-187 — The reason of a cancellation in the search

**Question:** Is a rider who cancels in the search asked for a reason?

**Why it matters:** The reasons show why riders leave a search, above all when it takes too long. A question costs the rider a step at a moment at which nobody else is concerned.

**Proposed default:** Yes, with the choice of S-R-10 that PLAN-25 builds. Until then every cancellation in the search carries `rider_changed_mind`, so nobody reads a reason out of these.

**What is built on it:** PLAN-25 asks for a reason in the search too, with three of the five (D-620). See Q-194.

**Owner:** Team

**Needed before:** PLAN-25

**Status:** Open

### Q-188 — More than one open trip in the app

**Question:** Does the rider app follow more than one open trip?

**Why it matters:** `cfg.trip.max_active_per_rider` can be raised, and a rider could then request a trip for somebody else beside their own. The app shows one trip, so a second one would be out of sight.

**Proposed default:** No. The app follows the newest one, and the setting stays at 1.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-189 — The open trip at the start of the app

**Question:** Does the app open the place of an open trip by itself when it starts?

**Why it matters:** Whoever opens the app in the middle of a trip wants to see that trip most of the time. An app that goes somewhere by itself also takes the map away from a person who was about to use it, when the answer comes late.

**Proposed default:** No. The home shows the link to the trip.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-190 — The form of an amount

**Question:** How is an amount written for a rider, with its groups and the name of its currency?

**Why it matters:** The fares have five to seven digits. The same number with a point or a comma means something else to some people, and the long name of the currency takes room on a small screen.

**Proposed default:** Groups of three with a comma, two decimals after a point only when the amount is not whole, and the whole name behind it: «25,000 ليرة سورية», "25,000 Syrian pounds".

**What is built on it:** PLAN-25 writes the final fare, its parts and the collected cash in the form of the default.

**Owner:** Team

**Needed before:** PLAN-25

**Status:** Open

### Q-191 — The time of the server in a browser

**Question:** Where does the time of the server come from when the rider app runs in a browser?

**Why it matters:** The apps read it from the header `Date` of an answer. A browser shows a page from another origin only the headers that the server opens to it, and this one is not among those that are always open.

**Proposed default:** From the same header, which the server opens to the browser with `Access-Control-Expose-Headers`.

**Owner:** Team

**Needed before:** PLAN-72

**Status:** Open

### Q-192 — A new search after a booking

**Question:** What tells an app that a search is a new one, when a booking becomes a request?

**Why it matters:** The rider app knows a search that began after a driver gave the trip back from two moments: `searchingAt` lies after `requestedAt`. The first search of a booking begins later than the booking was made, so it would look like a second one.

**Proposed default:** A sign of its own in the answer of a trip, which PLAN-60 adds.

**Owner:** Team

**Needed before:** PLAN-60

**Status:** Open

### Q-193 — The digits of the number on the screen

**Question:** Does a rider read the digits of the number of the driver on the screen?

**Why it matters:** A rider whose phone has no balance could type the number into another phone. A number on a screen is also read by whoever looks over a shoulder, and it stands in a picture of the screen.

**Proposed default:** No. The button opens the phone app with the number, and only a phone without one gets a short message with it.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-194 — The reasons in the search

**Question:** Which reasons is a rider offered who cancels in the search?

**Why it matters:** Two of the five name a driver, and nobody has one in the search. The server takes all five there, because they belong to the rider and not to a state.

**Proposed default:** Three: a changed mind, a wrong address, and another reason with a text.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-195 — Who asks for the arrival time

**Question:** Does the app or the server ask the route service for the arrival time?

**Why it matters:** Every rider who waits asks up to four times a minute. The server could ask once for each driver who moves and send the time with the place, but then it would also ask for riders whose app is closed.

**Proposed default:** The app, at most once in 15 seconds, while the place of the trip is in front and after the vehicle moved. PLAN-43 measures the load.

**Owner:** Team

**Needed before:** PLAN-43

**Status:** Open

### Q-196 — The rating of a trip that ended while the app was closed

**Question:** Does the rating open by itself when a trip was completed while the app was closed?

**Why it matters:** Most riders close the app before they pay. A form that opens by itself collects more ratings. It also stands in the way of a rider who wants the next trip.

**Proposed default:** No. The history of PLAN-26 offers the rating until its time ends.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open

### Q-197 — A fee before a cancellation

**Question:** Does a rider see the fee before a cancellation?

**Why it matters:** Nobody should pay for a press that they did not understand. The app knows no fee today, because release 1 has none.

**Proposed default:** No fee exists in release 1, so the screen names none. The plan that brings one sends it to the app, and the rider reads it before they confirm.

**Owner:** Team

**Needed before:** PLAN-46

**Status:** Open

### Q-198 — The trip code in a picture of the screen

**Question:** Is the trip code kept out of a picture that the phone takes of its screen?

**Why it matters:** Whoever has the code can begin the ride in the place of the rider. A picture of the screen goes into a cloud or to another person. A screen that refuses pictures also refuses them to a rider who wants to show a fault, and to some helpers for people who see little.

**Proposed default:** No. The code opens one trip for some minutes, and only the driver of this trip can use it.

**Owner:** Team

**Needed before:** PLAN-41

**Status:** Open

### Q-199 — A vehicle whose signal was lost

**Question:** How long does a vehicle stay on the map after its signal was lost?

**Why it matters:** The last place helps a rider to look in the right direction. After some minutes the driver is somewhere else.

**Proposed default:** As long as the state of the trip lasts, with the words of a lost signal and the age of the place.

**Owner:** Team

**Needed before:** PLAN-44

**Status:** Open

### Q-200 — The parts of the final fare

**Question:** Does the place of the trip show the parts of the final fare, or the total alone?

**Why it matters:** The parts explain an amount that differs from the estimate. At the moment of the payment most people read one number.

**Proposed default:** The parts, below the total and the estimate, as the invoice has them.

**Owner:** Team

**Needed before:** PLAN-26

**Status:** Open
