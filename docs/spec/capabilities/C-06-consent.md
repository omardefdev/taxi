# C-06 — Versioned terms and privacy policy with acceptance

| Field | Value |
| --- | --- |
| ID | C-06 |
| Arabic name | الشروط وسياسة الخصوصية بإصداراتها، وحجب الاستخدام حتى قبولها |
| Release | 1 |
| Surfaces | R, D, A |
| Modules | Identity, Admin |
| Plans | 22, 39 |
| Parity basis | Above the matrix. BUILD-PLAN, sections on the data model and compliance |
| Status | Proposed |

## 1. Summary

The terms of use and the privacy policy exist in versions, in Arabic and English. Every user accepts them at the first registration and again at each new version. Without the acceptance the app cannot be used.

## 2. Actors and preconditions

- Rider and driver. Staff with `perm.identity.document.publish`.
- At least one version of both documents is in force.

## 3. Main flow

1. Staff write a new version in both languages, with a start time and a short summary of the changes.
2. Staff publish it. Signed-in users get `ntf.document_updated_user` when it is in force.
3. At the next use the app shows the document, its summary and the button «أوافق».
4. The user accepts. The server stores document, version and time.
5. The app continues where the user was.

## 4. Alternate and failure flows

- The user does not accept: the app stays on this screen. The user can sign out, read the older version, or delete the account.
- A version comes into force during a trip: the trip continues to its end. The screen appears after it.
- The app is offline: it shows the stored document and sends the acceptance when the connection returns. Until then, new trips are not possible.
- The English text is missing: the version cannot be published.

## 5. Business rules

- **BR-1** — There are two documents: the terms of use (شروط الاستخدام) and the privacy policy (سياسة الخصوصية). Each has its own versions.
- **BR-2** — Every version exists in Arabic and English.
- **BR-3** — A user accepts the current version of both documents before the first use and after every new version.
- **BR-4** — Without the acceptance, the server refuses every request of the user with `identity.consent_required`. [proposed] The exceptions are an open trip, the documents, the acceptance, sign-out and the account deletion.
- **BR-5** — The acceptance is stored with the document type, the version and the time. [proposed] It is never changed or deleted.
- **BR-6** [proposed] — A published version is never edited. A correction is a new version.
- **BR-7** [proposed] — The accept button works only after the text was shown. No box is ticked beforehand.
- **BR-8** [proposed] — Drivers accept the documents like riders.

## 6. Data

- `Consent`: document type, version, time of acceptance.
- The document with its versions, texts and start time is a new entity.

## 7. Interfaces

- `GET /public/documents/{type}`, `GET /rider/consents`, `POST /rider/consents`, `GET /driver/consents`, `POST /driver/consents`
- `/admin/documents`

PLAN-22 built the half of the riders who register:

- A version has a number, both texts, its start and the mark of a sample. The highest number whose start has come is in force. The database refuses a change and a removal of a version and of an acceptance (BR-5, BR-6).
- `GET /public/documents/terms` and `/privacy-policy` give the version in force in the language of the request. `POST /rider/consents` takes the number that the app showed. Another one is `common.version_conflict`.
- An account is active only with both acceptances, and before that every other path answers `identity.consent_required`. This gives AC-1, whose main map came with PLAN-23, and AC-6 on the screen of a registration.
- **The texts are samples.** Outside `Production` a server writes one of each document that has none. It binds nobody, and `Production` never counts one. The texts of the company come with `Q-44`.
- PLAN-39 completes the rest: writing and publishing a version with its summary, the notice to the users, the gate for an account that is active (BR-3, BR-4), the drivers (BR-8), and AC-2 to AC-5 and AC-7. Until then an account that was active before PLAN-22 has no acceptance and goes on.

## 8. Permissions

- Staff: `perm.identity.document.publish`.
- Rider: `RL-1`. Driver: `RL-2`.

## 9. Settings

- None. The start time belongs to the version.

## 10. Acceptance criteria

- **C-06/AC-1** — Given a new rider, when they accept both documents, then two acceptances with version and time are stored and the app opens the main map.
- **C-06/AC-2** — Given a rider who accepted version 1, when version 2 is in force and the rider requests a trip, then the answer is `identity.consent_required` and the app shows version 2.
- **C-06/AC-3** — Given a trip in `InProgress`, when version 2 comes into force, then the trip can be ended and paid, and the screen appears afterwards.
- **C-06/AC-4** — Given a version without an English text, when staff publish it, then it is refused.
- **C-06/AC-5** — Given a supervisor, when they send a publication, then it is refused, because only the administrator holds the permission.
- **C-06/AC-6** — Given the app in English, when the document is shown, then the English text appears, and the user can change to Arabic on the same screen.
- **C-06/AC-7** — Given a driver who did not accept the new version, when they tap «متصل», then they stay offline and see the document.

## 11. Out of scope

- The legal text itself. The company provides it.
- Separate consent for advertising by other companies. The system has none.

## 12. Open questions

- `Q-44` asks for the texts of the documents. `Q-167` asks whether the acceptances of a deleted account stay.
