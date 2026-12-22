# C-07 — Public pages: prices, service guide, complaint tracking, privacy and terms

| Field | Value |
| --- | --- |
| ID | C-07 |
| Arabic name | الصفحات العامة: الأسعار، ودليل الخدمة، ومتابعة الشكوى، وسياسة الخصوصية والشروط |
| Release | 1 |
| Surfaces | P, A |
| Modules | Admin, Support, Catalog, Identity |
| Plans | 38, 39 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the admin panel and compliance |
| Status | Proposed |

## 1. Summary

- C-07.1 Prices: the fare rules in force and the next ones.
- C-07.2 Service guide: a text page that staff maintain.
- C-07.3 Complaint tracking: the state of a complaint by its tracking number.
- C-07.4 Privacy policy and terms: the current versions.

Anyone can open the pages without an account. The apps link to the same pages.

## 2. Actors and preconditions

- Visitor with a browser. Staff with `perm.support.page.manage` for the guide.

## 3. Main flow

1. The visitor opens the public address. The pages are in Arabic, with a switch to English.
2. On the price page they see each service type with its prices and the date since when they are valid.
3. On the tracking page they type the tracking number and see status, dates and reply.
4. In the apps, the menu opens the same content.

## 4. Alternate and failure flows

- Unknown tracking number: a general message that does not say whether a similar number exists.
- Too many lookups from one address: `common.rate_limited` with the time to wait.
- No price is published yet: the page says that prices will follow.
- The guide lacks the text of one language: it cannot be published, and the last published version stays.

## 5. Business rules

- **BR-1** (C-07.1) — The page shows for each active service type: flag-fall, price per kilometre, price per minute, minimum fare, rounding, zone and start date. It reads the published fare rules (C-08) and is never filled in by hand.
- **BR-2** (C-07.1) [proposed] — A published version that is not in force yet is shown as "from" its start date.
- **BR-3** (C-07.1) — The price page is reachable in the apps too.
- **BR-4** (C-07.2) — Staff edit the service guide in the panel, in Arabic and English. Every published change is in the audit log.
- **BR-5** (C-07.2) — The guide is available on the public page and in both apps.
- **BR-6** (C-07.3) — A complaint can be followed at any time with its tracking number, without signing in.
- **BR-7** (C-07.3) [proposed] — The page shows only what `RL-9` allows.
- **BR-8** (C-07.3) [proposed] — One address can look up at most `cfg.security.tracking_lookup_per_h` numbers in one hour.
- **BR-9** (C-07.4) — The page shows the version in force, its number and its date, in both languages. [proposed] Older versions stay readable.
- **BR-10** (C-07.4) — The pages set no advertising cookies and load nothing from other companies.

## 6. Data

- `FareRule`, `ServiceType`, `Zone`, `Complaint`.
- The service guide with its versions is a new entity. The documents belong to C-06.

## 7. Interfaces

- `GET /public/prices`, `GET /public/service-guide`, `GET /public/complaints/{trackingNumber}`, `GET /public/documents/{type}`
- The public pages in the browser, and `/admin/pages` for the guide

## 8. Permissions

- Visitors need none. `RL-9` limits the complaint page.
- Staff: `perm.support.page.manage`. Prices and documents have their own permissions in C-08 and C-06.

## 9. Settings

- `cfg.security.tracking_lookup_per_h`

## 10. Acceptance criteria

- **C-07/AC-1** (C-07.1) — Given a published rule in force for one service type, when a visitor opens the price page, then it shows flag-fall, price per kilometre, price per minute, minimum fare, rounding and the start date.
- **C-07/AC-2** (C-07.1) — Given a new version that starts in 5 days, when the page is opened today, then the current prices are shown as valid and the new ones with their start date.
- **C-07/AC-3** (C-07.1) — Given a rule that was prepared but not published, when the page is opened, then the rule is not on it.
- **C-07/AC-4** (C-07.2) — Given a member of customer service, when they publish a change of the guide, then the public page and both apps show it within one minute.
- **C-07/AC-5** (C-07.2) — Given the English switch, when a visitor uses it, then the guide is shown in English from left to right.
- **C-07/AC-6** (C-07.2) — Given an accountant, when they open the editor of the guide by its address, then access is refused.
- **C-07/AC-7** (C-07.3) — Given a complaint with a reply, when a visitor types its tracking number, then status, dates and reply are shown, and no name or phone number.
- **C-07/AC-8** (C-07.3) — Given a number that does not exist, when it is typed, then the page shows the general message.
- **C-07/AC-9** (C-07.3) — Given 20 lookups from one address in the last hour, when it sends another one, then the answer is `common.rate_limited`.
- **C-07/AC-10** (C-07.4) — Given version 2 of the privacy policy in force, when a visitor opens the page, then version 2 with its date is shown.
- **C-07/AC-11** (C-07.4) — Given the page in Arabic, when the visitor changes to English, then the English text of the same version is shown.
- **C-07/AC-12** (C-07.4) — Given a visitor without an account, when they open the terms, then no sign-in is asked.

## 11. Out of scope

- A marketing website of the company.
- Sending a complaint without an account. The form is in the apps (F-13).

## 12. Open questions

- `Q-44` asks for the text of the guide and the documents. `Q-43` asks for the name and the logo.
