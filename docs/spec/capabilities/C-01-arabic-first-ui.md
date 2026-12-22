# C-01 — Arabic-first right-to-left interface, English second

| Field | Value |
| --- | --- |
| ID | C-01 |
| Arabic name | واجهة عربية كاملة من اليمين إلى اليسار، ثم الإنجليزية |
| Release | 1 |
| Surfaces | R, D, A, P |
| Modules | Messaging, Admin, Catalog, Identity |
| Plans | 07, 19, 31 |
| Parity basis | Not in the matrix. BUILD-PLAN, sections on the matrix, the Flutter apps and the admin panel |
| Status | Proposed |

## 1. Summary

Every surface is designed in Arabic, from right to left, and exists in English as well. Both languages are complete from the first release.

## 2. Actors and preconditions

- Riders, drivers, staff and visitors of the public pages.
- The Arabic terms are those of [01-glossary.md](../01-glossary.md).

## 3. Main flow

1. A surface opens in Arabic, unless the user chose English before.
2. The user changes the language in the profile, in the header of the panel or on the public page.
3. The surface changes its texts and its direction at once, without a new sign-in.
4. Messages from the server follow the language of the account.

## 4. Alternate and failure flows

- A catalogue record has no English text: the Arabic text is shown.
- The language of the phone is neither Arabic nor English: Arabic is used.
- A translation is missing in the code: the build fails, so no key is ever shown to a user.

## 5. Business rules

- **BR-1** — Arabic is the default language of every surface.
- **BR-2** — In Arabic the layout runs from right to left. Maps, phone numbers, plates and codes keep their own direction.
- **BR-3** — The apps, the panel and the public pages contain no text that exists in one language only.
- **BR-4** [proposed] — Numbers are shown with Western digits in both languages. Input accepts Arabic-Indic digits as well.
- **BR-5** [proposed] — Dates and times follow the Damascus time zone, with Arabic month names in Arabic.
- **BR-6** [proposed] — An amount shows the number and the currency name in the language of the surface.
- **BR-7** — The map shows Arabic names first.
- **BR-8** [proposed] — Texts and controls stay usable at a font size of 130 percent.

## 6. Data

- `Rider`: language. The language of a driver and a staff member is a field that BUILD-PLAN does not list.
- `ServiceType`: name in Arabic and English.

## 7. Interfaces

- The header `Accept-Language` on every app request
- `PATCH /rider/profile`, `PATCH /driver/profile` for the language
- The language switch of the panel and the public pages

## 8. Permissions

- None. Everybody can choose the language.
- Staff edit the message texts with `perm.messaging.template.manage`.

## 9. Settings

- None. The two languages are fixed.

## 10. Acceptance criteria

- **C-01/AC-1** — Given a new installation of the rider app or the driver app, when it opens for the first time, then all texts are Arabic and the layout runs from right to left.
- **C-01/AC-2** — Given a staff member who works in Arabic, when they change to English in the header, then the same page is shown in English from left to right.
- **C-01/AC-3** — Given the translation files of both languages, when the build runs with one key missing in English, then the build fails and names the key.
- **C-01/AC-4** — Given a rider with an account in English, when an error comes from the server, then its text is English.
- **C-01/AC-5** — Given a phone number field, when a user types «٠٩٤٤١٢٣٤٥٦», then the app accepts it like 0944123456.
- **C-01/AC-6** — Given a service type without an English name in an old record, when the list is shown in English, then its Arabic name is shown.
- **C-01/AC-7** — Given the main screens at a font size of 130 percent, when they are opened in both languages, then no button or amount is cut off.

## 11. Out of scope

- More languages.
- Translation of texts that people write, such as complaints and comments.

## 12. Open questions

- `Q-43` gives the name of the system in both languages.
