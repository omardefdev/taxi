# Overview

This specification turns the build plan into rules and acceptance criteria that later plans implement and test. The system serves one local taxi company in one governorate of about 7 million people, in Syria. It is the governorate of Aleppo (D-228).

## Facts that shape every spec

- The drivers are employees of the company. Staff create their accounts. Nobody signs up as a driver.
- Riders pay in cash in release 1. Electronic payment arrives in release 2, and cash stays available.
- There is no official tariff. The company sets its own fare rules in the admin panel.
- Arabic, right to left, is the first language of every surface. English is the second.
- Maps, routes and address search run on the company's own server from OpenStreetMap data.
- Code, screens and branding are original.

## Actors

| Actor | Arabic | Who it is | Surface |
| --- | --- | --- | --- |
| Rider | الزبون | A person who requests trips | R, W from release 3 |
| Driver | السائق | An employee who carries out trips | D |
| Staff member | الموظف | An employee who works in the admin panel, with one or more roles from [04-roles-permissions.md](04-roles-permissions.md) | A |
| Visitor | الزائر | Anyone who opens a public page without signing in | P |
| System | النظام | Timers and background jobs of the server | none |

## Surfaces

| Code | Surface | Arabic | First release |
| --- | --- | --- | --- |
| R | Rider app | تطبيق الزبون | 1 |
| D | Driver app | تطبيق السائق | 1 |
| A | Admin panel | لوحة الإدارة | 1 |
| P | Public pages | الصفحات العامة | 1 |
| W | Rider web | نسخة الويب للزبون | 3 |

## Releases

| Release | Purpose | Features | Capabilities |
| --- | --- | --- | --- |
| 1 | A complete cash trip and commercial operation | F-01, F-02, F-03, F-04, F-05, F-06, F-07, F-08, F-09, F-10, F-11, F-12, F-13, F-14, F-15, F-16, F-17 | C-01, C-02, C-03, C-04, C-05, C-06, C-07, C-08, C-09, C-10, C-11, C-12, C-13, C-14, C-15, C-16 |
| 2 | Electronic payment and marketing | F-18, F-19, F-20, F-21, F-22, F-23, F-24 | The approval reference on promotions, inside C-08 |
| 3 | Completion of the features | F-25, F-26, F-27, F-28, F-29, F-30, F-31, F-32, F-33, F-34, F-35 | None |

A release is delivered and accepted before the next one starts. A spec of release 1 never depends on an item of a later release.

## Environments

| Environment | Name in the system | Who uses it | Data |
| --- | --- | --- | --- |
| A developer's computer | `Development` | One developer | Made up |
| The test environment, «بيئة الاختبار» | `Staging` | The team, with the test apps and the panel | Made up. No real name and no real number |
| Production | `Production` | Riders, drivers and staff | Real. It comes with PLAN-42 |

The last two run the same containers. What differs, and what is public, is in [02-conventions.md](02-conventions.md) section 18.

## Scope boundaries

The reference product is Ridy. The parity basis is the matrix in the build plan, and nothing outside that matrix is required.

**In parity.** 35 features with the same function, in original code and original screens. See [03-parity-matrix.md](03-parity-matrix.md).

**Not built.**

- The fleet add-on for partner fleets. It is a separate product.
- Direct payouts to drivers through a payment provider. A manual settlement record replaces them, because the drivers are employees.
- The full number of integrations: the reference product lists 16 payment gateways and 16 languages. This system builds one gateway interface with the gateways the company needs, in Arabic and English.
- Fares that follow live traffic. OpenStreetMap routing has no live traffic. The actual distance and time of the trip set the final fare.

**Above parity.**

- Automatic dispatch to the nearest driver by arrival time.
- The employee-driver model with the daily cash handover.
- What the licensing rules require as a function: trip code, consent, complaint tracking, published prices, retention, auditor access.

**Ambiguity about parcels.** The page of the reference product names delivery among its service types, and its own comparison table says that parcel delivery does not exist. This system builds service types that the administrator defines, and has no parcel flow. The company confirms this in `Q-12`.

## Status legend

| Status | Meaning | Who sets it |
| --- | --- | --- |
| Proposed | Written, not yet approved | The plan that writes it |
| Approved | Accepted by the company | The owner only |
| Implemented | Built, and its acceptance criteria pass in tests | The plan that builds it |
| Accepted | Passed the live acceptance of a gate plan | The gate plan |

Every item in this specification is `Proposed`.

## How a spec marks its sources

- A rule without a mark comes from the build plan or from the facts the owner fixed.
- A rule marked `[proposed]` was designed in PLAN-01 because the build plan is silent. The ones that need a decision have a question in [11-open-questions.md](11-open-questions.md).
