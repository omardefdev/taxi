# PLAN-01 — Specification and detailed parity matrix

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | nothing |
| Unblocks | PLAN-02 (licensing technical file) and PLAN-03 (repository, solution and CI), and through them every later plan |
| Form | Build-phase (light): documents and one mechanical checker. No application code |
| Written | 2026-12-22 |
| Execution prompt | `docs/plans/execution/PLAN-01-AGENT-PROMPT.md` |

## 1. Goal

Turn the approved build plan into a specification that later plans can implement and test without deciding scope again:

- one spec per feature, with acceptance criteria;
- one shared vocabulary in English and Arabic;
- interface conventions;
- a matrix that ties every feature to its release and to the roadmap plans that build it;
- an Arabic feature list that the company can approve.

## 2. Inputs

| File | What it is | Authority |
| --- | --- | --- |
| `docs/reference/BUILD-PLAN.md` | The build plan (Arabic): scope, parity matrix, technical decisions, architecture, modules, data model, trip lifecycle, dispatch and tracking, maps, apps, admin panel, compliance table, operations, testing, risks | Authoritative for all of these |
| `docs/plans/ROADMAP.md` | The 74 plans in four waves, with what each delivers and what it depends on (Arabic) | Authoritative for plan numbers and order |

Both files are read-only. Nothing else is an input.

**Facts fixed by the owner**

- The client is a local taxi company that works in one governorate of about 7 million people, in Syria.
- The drivers are employees of the company. They do not sign up by themselves.
- Riders pay in cash and electronically. Cash comes first (release 1); electronic payment is release 2.
- There is no official tariff. The company sets its own fare rules in the admin panel.
- The system matches the reference product (Ridy) in function, in three releases. Code, screens and branding are original.
- Arabic (right to left) is the first language of every surface. English is the second.
- The stack is the one decided in BUILD-PLAN. This plan does not reopen it.
- Documents written for the company never mention the reference product, the telecom authority or licensing, effort, or prices. The owner raises the licensing topics with the company in person.

## 3. Identifier scheme

Every later plan and prompt cites these identifiers, so they are fixed here.

| Prefix | Meaning | Defined in |
| --- | --- | --- |
| `F-01` … `F-35` | Parity feature: row NN of the parity matrix in BUILD-PLAN, in its order | §3.1 |
| `C-01` … `C-16` | Company-specific or cross-cutting capability that the matrix does not list | §3.2 |
| `R-01` … `R-20` | Compliance requirement: row NN of the compliance table in BUILD-PLAN, in its order | `10-compliance.md` |
| `T-01` … `T-09` | Trip state transition: row NN of the transition table in BUILD-PLAN, in its order | `05-trip-lifecycle.md` |
| `N-nn` | Non-functional requirement | `09-non-functional.md` |
| `S-R-nn`, `S-D-nn`, `S-A-nn`, `S-P-nn`, `S-W-nn` | Screen or page: rider app, driver app, admin panel, public pages, rider web | `08-screens.md` |
| `Q-nn` | Open question | `11-open-questions.md` |
| `D-nnn` | Decision | `docs/DECISIONS.md` |
| `F-NN/AC-n`, `C-NN/AC-n` | Acceptance criterion of a spec | the spec file |
| `cfg.<area>.<name>` | Setting key | `06-settings.md` |
| `perm.<module>.<resource>.<action>` | Permission | `04-roles-permissions.md` |
| `ntf.<event>` | Notification key | `07-notifications.md` |

Surfaces: **R** rider app, **D** driver app, **A** admin panel, **P** public pages, **W** rider web.

### 3.1 Parity features (fixed)

The file of a feature is `docs/spec/features/<ID>-<slug>.md`.

| ID | Slug | Feature | Release | Surfaces | Plans |
| --- | --- | --- | --- | --- | --- |
| F-01 | phone-sign-in | Phone sign-in with a verification code, registration, language choice | 1 | R, D | 05, 07, 22, 27 |
| F-02 | service-types | Multiple service types with vehicle capacity | 1 | R | 14, 24 |
| F-03 | address-search | Address search; saved addresses with types | 1 | R | 11, 23 |
| F-04 | fare-estimate | Fare estimate by distance and time | 1 | R | 15, 24 |
| F-05 | trip-request | Instant trip request, broadcast to drivers | 1 | R, D | 16, 18, 24, 28 |
| F-06 | driver-availability | Accept or reject an offer; online and offline with one tap | 1 | D | 17, 18, 27, 28 |
| F-07 | live-tracking | Live tracking; phone call between rider and driver | 1 | R, D | 08, 09, 17, 25, 29 |
| F-08 | driver-trip-control | Driver map and navigation, trip control and cancellation, sound alerts | 1 | D | 12, 16, 28, 29 |
| F-09 | cash-payment | Cash payment | 1 | R, D | 16, 25, 30 |
| F-10 | trip-history | Trip history and invoices | 1 | R, D | 20, 26, 30 |
| F-11 | driver-rating | Driver rating with defined criteria | 1 | R | 20, 25 |
| F-12 | notifications-account-deletion | Notifications; account deletion from the app | 1 | R | 19, 22, 26 |
| F-13 | complaints | Complaint form inside the app | 1 | R, D, A | 38 |
| F-14 | admin-overview | Overview of users, trips and activity | 1 | A | 31 |
| F-15 | admin-catalog | Setup of services, pricing, zones and vehicle types | 1 | A | 14, 15 |
| F-16 | admin-people-manual-assignment | Rider and driver management; manual assignment of a booking | 1 | A | 32, 33, 34 |
| F-17 | staff-roles | Staff roles and permissions | 1 | A | 06, 34 |
| F-18 | wallet-epayment | Wallet, electronic payment, saved cards | 2 | R | 46, 47, 48, 49, 50, 51 |
| F-19 | tipping | Tipping | 2 | R | 52 |
| F-20 | coupons | Coupons and promotions | 2 | R, A | 53 |
| F-21 | gift-cards | Gift cards; batch creation with CSV export | 2 | R, A | 54 |
| F-22 | driver-earnings | Driver earnings dashboard and payout history | 2 | D | 57 |
| F-23 | commission-settlements | Revenue and commission settings; driver settlements | 2 | A | 55, 56 |
| F-24 | gateway-setup | Payment gateway setup with keys | 2 | A | 48, 58 |
| F-25 | scheduled-booking | Scheduled booking; list of booked trips | 3 | R | 60 |
| F-26 | round-trip-stops-waiting | Round trip, multiple stops, paid waiting | 3 | R, D | 61, 62, 63 |
| F-27 | ride-preferences | Paid and free ride preferences | 3 | R, A | 64 |
| F-28 | favorite-driver-rider-rating | Favorite driver; the driver rates the rider | 3 | R, D | 65 |
| F-29 | trip-sharing | Share trip details with contacts | 3 | R | 66 |
| F-30 | chat | Chat inside the app | 3 | R, D | 67 |
| F-31 | sos | SOS with an immediate alert to the administration | 3 | R, A | 68 |
| F-32 | driver-profile-stats | Driver profile, statistics, distance filter | 3 | D | 70 |
| F-33 | announcements | Announcements to both apps; notification center | 3 | A | 69 |
| F-34 | charts-export | Registration and service-activity charts; CSV export | 3 | A | 71 |
| F-35 | rider-web | Rider web version | 3 | W | 72, 73 |

Release counts: 17 in release 1, 7 in release 2, 11 in release 3.

### 3.2 Company-specific and cross-cutting capabilities (fixed)

BUILD-PLAN builds these on top of parity: the Arabic interface, automatic dispatch, the employee-driver model, and what the compliance table needs as a function. The file of a capability is `docs/spec/capabilities/<ID>-<slug>.md`.

| ID | Slug | Capability | Release | Plans |
| --- | --- | --- | --- | --- |
| C-01 | arabic-first-ui | Arabic-first right-to-left interface with English second, in both apps, the admin panel, public pages and message templates | 1 | 07, 19, 31 |
| C-02 | dispatch-modes | Dispatch mode per service type: broadcast, automatic sequential to the nearest driver by arrival time, manual; the dispatch parameters | 1 | 18, 32 |
| C-03 | employee-drivers | Driver accounts created by staff; transport-ministry permit number and expiry with alerts; vehicle with its distinguishing mark; suspension; activity log | 1 | 33 |
| C-04 | cash-handover | Cash collected per trip and the daily cash handover of each driver, with variance and report | 1 | 30, 35 |
| C-05 | trip-code | Trip code: created on acceptance, sent to the rider by SMS and shown in the app, confirmed by the driver at pickup | 1 | 20, 29 |
| C-06 | consent | Versioned terms and privacy policy in Arabic and English; acceptance at registration and at each new version; use blocked until accepted | 1 | 22, 39 |
| C-07 | public-pages | Public pages: prices, service guide, complaint tracking by tracking number, privacy policy and terms | 1 | 38, 39 |
| C-08 | fare-governance | Fare rules with versions, effective date and approval reference; published prices; approval reference on promotions (release 2) | 1 | 15, 39, 53 |
| C-09 | auditor-access | Read-only auditor role in the admin panel, read-only reporting schema, reports for the authority | 1 | 36, 40 |
| C-10 | retention-privacy | No physical deletion of trips and financial records; account deletion anonymises; location tracks kept at least one year; personal data masked in logs; no third-party analytics by default | 1 | 21, 40 |
| C-11 | security-controls | Syrian mobile numbers only, verification-code limits, sessions, two-step verification and lockout for staff, record-level authorization, rate limiting, rejection of mock locations, keyboard rules on sensitive fields, app permissions limited to location, phone and storage | 1 | 05, 06, 17, 41 |
| C-12 | remote-config | Settings and feature flags served by the server; enforcement of a minimum app version | 1 | 04, 07 |
| C-13 | reports | Reports of trips and revenue by period, driver and service; CSV export | 1 | 36 |
| C-14 | audit-log | Audit log of every administrative action, with the value before and after | 1 | 06, 34 |
| C-15 | final-fare | Final fare from the actual distance and time of the trip: map-matched trace, with a fallback | 1 | 15, 21 |
| C-16 | sms-delivery | SMS through the local provider behind `ISmsSender`: delivery monitoring and a fallback provider | 1 | 19, 37 |

ROADMAP does not name C-12 in the rows of PLAN-04 and PLAN-07. Their detailed plans will include it.

## 4. Deliverables

| File | Must contain |
| --- | --- |
| `docs/README.md` | Map of `docs/`, the identifier scheme, how plans, prompts and reports are named |
| `docs/spec/00-overview.md` | Actors; surfaces; the three releases with their item IDs; scope boundaries from BUILD-PLAN (in parity, not built, above parity, the parcel-delivery ambiguity); status legend |
| `docs/spec/01-glossary.md` | Table `Identifier / English / Arabic / Definition` for every trip state, role, dispatch mode, money term and document term that the specs use. Arabic terms exactly as BUILD-PLAN and ROADMAP write them |
| `docs/spec/02-conventions.md` | REST, realtime hubs and events, domain events and the outbox, formats (ids, time, money, phone, coordinates), error model, localization, idempotency, concurrency, pagination, versioning and minimum app version, naming of permissions, settings and notifications, log masking. Consistent with the decisions in BUILD-PLAN |
| `docs/spec/03-parity-matrix.md` | 35 feature rows and 16 capability rows: ID, Arabic name, English name, release, surfaces, modules, plans, link to the spec, number of acceptance criteria, status. Then what the reference product has and this system does not build |
| `docs/spec/04-roles-permissions.md` | The five initial roles; record-level rules for riders and drivers; the permission list; the role-by-permission matrix |
| `docs/spec/05-trip-lifecycle.md` | The ten states; T-01 … T-09 with trigger, actor, guard, effects and event; cancellation rules; timeouts; release-3 additions marked as such |
| `docs/spec/06-settings.md` | Every configurable value: key, default, unit, scope, who may change it, release, the spec items that use it. Includes every default that BUILD-PLAN states |
| `docs/spec/07-notifications.md` | Event, recipient, channels, key, draft text in Arabic and English, release |
| `docs/spec/08-screens.md` | Inventory per surface and release: S-id, Arabic and English name, purpose, spec items served, states to design (loading, empty, error, offline). Text only |
| `docs/spec/09-non-functional.md` | N-items: measurable target, how it is verified, the plan that proves it |
| `docs/spec/10-compliance.md` | R-01 … R-20: the requirement, the spec items and plans that meet it, the evidence expected. Every row marked "to be confirmed with the authority" |
| `docs/spec/11-open-questions.md` | Q-items: question, why it matters, proposed default, owner (Company, Team or Authority), the plan it must be answered before, status |
| `docs/spec/_template.md` | The spec template |
| `docs/spec/features/` | 35 feature specs |
| `docs/spec/capabilities/` | 16 capability specs |
| `docs/DECISIONS.md` | Decision register: the 17 technical decisions and the scope decisions of BUILD-PLAN as approved; decisions taken in this plan as proposed; pending decisions with the plan that needs them |
| `docs/client/feature-list.ar.md` | Arabic feature list for the company's approval: the 35 features in three releases, the company-specific additions, the decisions the company must take, a blank approval block |
| `tools/spec_check.py` | The mechanical checker |
| `reports/plan01-progress.md`, `reports/plan01-final-report.md` | Progress log and final report |

Everything this plan writes has the status `Proposed`. Approval is the company's, and the owner records it. An agent never marks an item approved and never signs.

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-01-a | The four provided planning files are committed unmodified in the seed commit | commit hash; empty diff of those files against the seed commit |
| AC-01-b | Overview, glossary and conventions exist. The glossary gives an English identifier and an Arabic term for every trip state, role and dispatch mode | checker |
| AC-01-c | 35 feature specs follow the template, and their headers equal §3.1 | checker |
| AC-01-d | Every spec has at least 4 acceptance criteria in Given / When / Then form, and at least 3 for each numbered sub-capability | checker |
| AC-01-e | 16 capability specs meet the same standard, and their headers equal §3.2 | checker |
| AC-01-f | Roles and permissions, trip lifecycle, settings and notifications exist; the lifecycle agrees with BUILD-PLAN; every setting, permission and notification that a spec cites is defined | checker and cross-check |
| AC-01-g | The matrix has 35 and 16 rows that agree with the spec headers, with 17, 7 and 11 features per release | checker |
| AC-01-h | Every R-01 … R-20 is traced to spec items and plans | checker |
| AC-01-i | Non-functional requirements carry the measurable targets of BUILD-PLAN, each with the plan that proves it; every plan from 14 to 74 except the gates 45, 59 and 74 is cited by a spec item | checker and cross-check |
| AC-01-j | The screen inventory covers every release-1 screen and admin area that BUILD-PLAN names, and maps each screen to spec items | cross-check |
| AC-01-k | Every open question has an owner, a proposed default and the plan it blocks. The register holds the 17 technical decisions and the scope decisions | checker and cross-check |
| AC-01-l | The Arabic feature list has each of the 35 features once, the company's decisions, a blank approval block, and none of the forbidden terms | checker |
| AC-01-m | The checker `tools/spec_check.py` exits with 0 | its output in the final report |
| AC-01-n | One independent cross-check ran; its findings are fixed or listed | final report |
| AC-01-o | Final report written, branch merged into `main`, working tree clean, nothing pushed | `git status`, `git log` |

## 6. Out of scope

- Application code, the solution, CI, containers: PLAN-03 and later.
- Visual design and branding. This plan gives designers the screen inventory, not layouts.
- The licensing technical file: PLAN-02.
- Request and response schemas and the OpenAPI document: PLAN-04 and the plans that own each interface.
- Database schema: the plans that own each module.
- Effort, prices and dates. No file of this plan contains them.

## 7. What BUILD-PLAN leaves open

Settle each item in the specs with a proposed default, and raise a question where the company or the team must decide.

1. **Module ownership.** BUILD-PLAN assigns no module to the server-side map services (route, arrival time, address search, the places table) or to `SavedAddress`.
2. **Cancellation.** The lifecycle table allows cancellation while searching, after acceptance and after arrival. It does not list the reasons, say who may cancel in each state, or say whether a fee applies. The matrix lists no cancellation fee.
3. **Fare components.** `FareRule` has a flag-fall, a price per kilometre, a price per minute, a minimum, rounding, an effective date and an approval reference. Currency, the rounding unit, and differences by time of day or zone are open.
4. **Employee drivers and money.** What commission, earnings and settlements (F-22, F-23) mean when drivers are employees who collect cash for the company.
5. **F-13 surfaces.** The matrix names the rider app and the admin panel. ROADMAP PLAN-38 puts the form in both apps. Specify both apps.
6. **Sign-in for drivers.** Registration in F-01 is for riders. A driver signs in with a phone number that staff registered (C-03).
7. **Lists to propose.** Rating criteria, complaint types, saved-address types, cancellation reasons, preference types.
8. **Parcel delivery.** BUILD-PLAN builds service types that the administrator defines, with no parcel flow.
9. **Trip sharing.** It goes through the system share sheet with a public tracking link, because the apps may not ask for the contacts permission.
10. **Platforms and distribution.** Whether iOS is needed at launch, the oldest Android and iOS versions to support, and how the apps reach users.
11. **Questions for the authority.** The five listed in BUILD-PLAN, with owner `Authority`.
12. **Decisions with a deadline.** The SMS provider before PLAN-37, the hosting location before PLAN-42, the payment gateway before PLAN-49.

## 8. Risks

| Risk | Handling |
| --- | --- |
| Specs written in parallel disagree on terms, settings or permissions | One integrator owns files 01 to 07; the checker resolves every cited key |
| Unintended copying from the reference product | The parity basis is the matrix only; behaviour is written for this company; the product name stays out of the feature specs |
| Parity without a boundary grows the scope | The matrix is the acceptance reference; anything outside it is a change request |
| Long specs nobody reads | A spec is rules and acceptance criteria, not prose: 60 to 150 lines |
