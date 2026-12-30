# PLAN-22 — The rider: registration, terms, profile and account deletion

| | |
| --- | --- |
| Wave | 1 (The first release). Its ninth plan, and the first one with screens of the rider app |
| Depends on | PLAN-05 (the sign-in, the sessions and the account of a rider) and PLAN-07 (the base of the two apps). It takes the open trips of PLAN-16, the notification list of PLAN-19 and the ended trip of PLAN-20 as they are. It starts from `main` at `b693283`, which is PLAN-21 with the repaired trial of its driven trip |
| Unblocks | PLAN-23 (the home of the rider, with the saved addresses), PLAN-26 (the notification screen), PLAN-34 (the riders in the panel), PLAN-36 (the reports, with trips of deleted accounts), PLAN-39 (the versions of the documents, the acceptance of a driver and the public pages), PLAN-40 (the retention), PLAN-41 (the hardening, with the way to a new number key) and PLAN-45 (the licensing file) |
| Form | Build phase: code and tests, at the server and in the rider app. The proof is the pipeline on the owner's computer, the checks of the request, and a trial that registers a rider, deletes the account and registers the number again at a running server. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-30 |
| Execution prompt | `docs/plans/execution/PLAN-22-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-05 a rider signs in with a code and gives a name, and that is the whole registration. The terms and the privacy policy are words of the specification, an account cannot be deleted, and the rider app has the screens of PLAN-07 alone.

With this plan a new rider reads the terms and the privacy policy and accepts each of them, and only then the account is active. The server keeps the documents in versions, and every acceptance with its version and its moment. The texts of the company are not there yet, so the environments of the team work with marked sample texts, and production gets none.

A rider can delete the account from the app, with a new code by SMS. The name and the number go at once, with the sessions, the phones, the push tokens and the notification list. The trips and the financial records stay, without a name and without a number. A rider whom staff blocked deletes with the number and a code, and the block stays, with a fingerprint of the number. The same number can register again as a new account.

The rider app gets its first screens of release 1: the acceptance of the terms, and the profile with the language, the sign-out and the deletion.

Not built here: the page that publishes a version, the acceptance of a new version and of a driver, and the public pages. PLAN-39 does that. The real home of the rider is PLAN-23.

After the merge the agent brings the test environment of the owner to this state (§3.18), so that the owner runs no command. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «نموذج البيانات» with the rider, the consent and the device, «تطبيقا Flutter» with the screens of the rider, and «الأمان والامتثال لشروط الترخيص» with the rows for the terms, the privacy policy and the data of a subscriber |
| `docs/plans/ROADMAP.md` | The row of PLAN-22, and the rows of PLAN-23, PLAN-26, PLAN-34, PLAN-36, PLAN-37, PLAN-39, PLAN-40, PLAN-41, PLAN-42 and PLAN-45 |
| `docs/spec/features/F-01-phone-sign-in.md`, `docs/spec/features/F-12-notifications-account-deletion.md` | F-01.2 with the registration, F-01.3 with the language, and the whole of F-12.2 |
| `docs/spec/capabilities/C-06-consent.md`, `docs/spec/capabilities/C-10-retention-privacy.md` | The two documents and the acceptance, of which PLAN-39 builds the second half. Of the retention the part C-10.2 |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `C-11-security-controls.md`, `C-12-remote-config.md`, `C-16-sms-delivery.md` | The two languages on a screen, the rules of a code and of its limit, what an app reads of the settings, and the SMS with its kinds |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md`, `08-screens.md`, `10-compliance.md`, `11-open-questions.md` | The words `Terms`, `PrivacyPolicy`, `Consent` and `AccountDeletion`. Sections 1, 5, 6 and 15 of the conventions. RL-1 and RL-6. The rows `cfg.auth.*`. The row `ntf.otp_code`. S-R-03, S-R-04 and S-R-16. R-04, R-08 and R-09. `Q-38`, `Q-44` and `Q-69` |
| `docs/DECISIONS.md` | D-074, D-075 to D-090, D-114 to D-132, D-259, D-441 to D-483, D-501, and D-511 to D-535 |
| `docs/dev/README.md`, `reports/plan05-final-report.md`, `reports/plan07-final-report.md`, `reports/plan19-final-report.md`, `reports/plan20-final-report.md`, `reports/plan21-final-report.md` | Sections 2 to 11 of the guide. What each of the five plans tells this one |
| `src/Taxi.Modules.Identity`, `src/Taxi.Modules.Messaging`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The account of a rider, the codes with their limit, the sessions with their one end, the keys, the notification list, the SMS kinds, the events, and the commands of the server |
| `apps/rider`, `packages/core`, `packages/ui` | The registration of today, `Account`, the session, the places, the blocked screen, the played server and the played screens |
| `tools/live_trial.py`, `packages/core/tool`, `tools/browser_trial.py`, `tools/deploy_rehearsal.py`, `deploy/tests/stage.py` | The trial `apps`, and everything that registers a rider through the interface |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `b693283`: the merge of PLAN-21, and after it the small request that repaired the trial of a driven trip. Its tree is clean. Gate G0 is open.
- **Both requests were merged without a check of GitHub.** The runs of PLAN-21 got no machine for an hour, twice, and on 2026-12-30 the owner said to go on. Since then nobody has seen a stage on Linux, and nobody has seen the build of the two apps, which the job `apk` makes on `main` alone.
- A new rider is `Registering` after the first sign-in. `POST /rider/registration` takes the name and makes the account `Active`. `identity.consent_required` is the answer for a rider in `Registering` on every path that is not marked as open for him, and for nothing else. The registration, the profile and the sign-out are marked. No document, no acceptance and no deletion of an account exists in the code.
- `identity.riders` has the number, the name, the language and the state `Registering`, `Active` or `Blocked`. The number is never empty, and no two riders have one number.
- `identity.verification_codes` holds the number in a readable form beside the hash of the code. The limit of F-01/BR-3 counts the rows of a number, for both apps together. A new code ends the open one of the same number and app. Nothing removes an old row: C-10/BR-5 waits for PLAN-40.
- An SMS goes out only when `cfg.messaging.sms_events` names its kind. The default names the verification code and the trip code, and the limit of the setting says that both are always in it. The proxy counts `POST /auth/otp/request` for each address in its zone `codes`.
- Every end of a session goes through one place of `Sessions`. It removes the push token of the device and sends `identity.session.ended.v1`, which closes the connection of the channel. Its reasons are five words, and the table of the sessions stores them.
- `IAccountContacts` answers with the first name, the number and the language of an account, or with nobody, and the module `Messaging` ends a push for nobody without a failure. `IOpenTrips` says whether a rider has a trip in an open state.
- A trip, a trip event, a rating, an invoice and a payment name their rider by the identifier alone. No trip holds the name of its rider. The comment of a rating is a free text of the rider.
- `messaging.notifications` holds what an account was told, in both languages, in some texts with the first name of a driver. The estimates of the module `Catalog` and the kept answers hold places and answers of a rider for a short time, and rounds remove them.
- The keys of the panel are in `identity.panel_keys`, encrypted with a key of the configuration, and they protect the codes of the open trips too. The signing key changes in two steps, and the old one leaves the configuration after an hour.
- `identity.open_trip_exists` stands in the conventions with the status 409, and no code declares it. `common.version_conflict`, `common.not_found`, `identity.account_blocked` and `common.temporarily_unavailable` exist.
- The glossary has `Terms`, `PrivacyPolicy`, `Consent`, `AccountDeletion` and `Registration`. `08-screens.md` has S-R-03, S-R-04 and S-R-16, and for later plans S-D-02 and S-P-04.
- The interface has 39 operations. The profile of a rider answers with the name, the language and the state of the account, and its change takes a name or a language.
- The rider app has the welcome, the sign-in with its code, the registration with the name, the blocked account, the required update, and the temporary home of PLAN-07 with the part of the map. A session that is registering is sent to the registration from every place, and `identity.consent_required` leads there from every request.
- The phone stores the tokens and the device identifier, in its secure store, and nothing else of a person.
- These register a rider through the interface: the helper `AppUser` of the tests, `tools/browser_trial.py`, `tools/deploy_rehearsal.py`, `deploy/tests/stage.py`, and the trials through `Account` of `packages/core`.
- A server runs in `Development`, in `Staging` or in `Production`. The page of the codes exists in the first two alone, and the played SMS provider keeps its messages in the memory of the server.
- `Q-69` belongs to the authority and comes before this plan: whether a deleted account may become anonymous while its trips and financial records stay. It is open, with the default yes, and R-04 says "to be confirmed with the authority". `Q-44` asks the company for the texts of the documents. It is open, and its default gives the test environment marked sample texts.
- The test environment runs `1eb3a2394da2`, the merge of PLAN-21, since 2026-12-30. The commit after it changed a trial and no line of the server. Before that release the whole host had started again by itself, which is no release of the neighbour, and the owner accepted that one change. The server was away for 21.3 seconds, with four migrations. The trials left invented accounts there, and one invented trip that is still in its ride.
- The stage `server` runs 2,678 tests for each culture and took 961 seconds on the owner's computer, and `python tools/ci.py all` took 20 minutes. A run of the stage left 15,468 of the 16,384 ports of Windows free. The pipeline stops a job `server` after 20 minutes, and nobody has seen how long the jobs take on GitHub since PLAN-21.
- The job `secrets` reads the whole history (D-482). It takes its scanner from an archive whose hash `ci.yml` has. PLAN-21 pulled an image of the scanner by mistake, which the repository does not pin.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The two documents

- There are two documents, as C-06/BR-1 says: the terms of use, `Terms`, «شروط الاستخدام», and the privacy policy, `PrivacyPolicy`, «سياسة الخصوصية». Their type is `DocumentType`. In a path its two values are `terms` and `privacy-policy`.
- A version of a document has a number that counts from 1, a text in Arabic, a text in English, and the moment from which it is in force. **The version in force** of a document is the one with the highest number whose moment has come.
- A version is never changed and never deleted (C-06/BR-6).
- A text is plain text: paragraphs with an empty line between them, and at most 100,000 characters `[proposed]`. Nothing in it is read as markup.
- The module `Identity` keeps the versions in `identity.documents`. Nothing writes one but §3.2: the page of staff that publishes a version is PLAN-39.
- `GET /public/documents/{type}` answers the version in force: its type, its number, its moment, whether it is a sample, and the text in the language of the request (C-06/AC-6). It needs no session. Without a version in force it answers `common.not_found`.

### 3.2 The sample texts

- The texts of the company are not there (`Q-44`), and no page publishes one before PLAN-39. So a server in `Development` or in `Staging` that finds no version of a document at its start writes version 1 of it as **a sample**, in force at once. Two servers that start at one moment write it once.
- A sample says in its first line, in both languages, that it is a sample text for trials, that it is not the text of the company, and that it binds nobody. Its row is marked as a sample, and the answer of §3.1 says so.
- **A server in `Production` never writes a sample and never counts one as in force.** There a document has no version in force until PLAN-39 publishes the text of the company, and until then no registration finishes (§3.4).
- The acceptance of a sample is a true row about a sample text. No file calls it the consent of a person to the terms of the company.

### 3.3 The acceptance

- An acceptance, `Consent`, says: this account accepted this version of this document at this moment (C-06/BR-5). It stands in `identity.consents`, once for an account, a type and a version.
- It is never changed and never deleted, also not with its account (§3.8). It holds no name and no number.
- `GET /rider/consents` answers for each of the two documents: the version in force, or none, and whether this rider accepted it.
- `POST /rider/consents` takes a type and the number of the version that the app showed. It stores the acceptance and answers as the `GET` does, with the state of the account. A second one for the same version changes nothing and gets the same answer. Another number than the version in force answers `common.version_conflict`, and the app reads the document again.
- Only a rider accepts here. The acceptance of a driver (C-06/BR-8), the acceptance of a new version by an account that is active, and the refusal of C-06/BR-4 for such an account are PLAN-39.

### 3.4 The registration

- A new rider is `Registering` after the first sign-in, as before. **The account becomes `Active` when it has a name and an acceptance of the version in force of each of the two documents** (F-01.2), in whatever order they came. The request that brings the last of them makes the account active, and `identity.rider.registered.v1` goes out then, once.
- `POST /rider/registration` stores the name, as before. Its answer says `Registering` as long as an acceptance is missing.
- Without a version in force of both documents no registration finishes.
- Until the account is active every other path answers `identity.consent_required`, as before (F-01/AC-8). The paths that were open for a rider who is registering stay open. The two paths of the acceptances and the two paths of the deletion with a session (§3.6) join them.
- An account that was active before this plan stays active, without an acceptance. PLAN-39 asks it, with its gate for a new version. Until gate G1 such an account is an account of a trial.
- An app that was built before this plan cannot finish a registration, because it has no screen for the terms. It still serves an account that is active.

### 3.5 The profile

- `GET /rider/profile` and `PATCH /rider/profile` stay as they are: the name, with the rule of F-01/BR-10, and the language.
- No answer for an app gets the number of the account. A screen that speaks of it says "the number of your account".

### 3.6 The deletion of an account

- Only a rider deletes the account (F-12.2), and it cannot be undone (F-12/BR-9).
- **With a session:** `POST /rider/account/deletion/code` sends a deletion code to the number of the account, and `POST /rider/account/deletion` takes that code. Both are open to a rider who is registering.
- **With the number alone,** for a rider who has no session because staff blocked the account (F-12/BR-10): `POST /auth/account-deletion/code` takes a number, and `POST /auth/account-deletion` takes the number and the code. They serve every rider account that has the number, blocked or not `[proposed]`: whoever holds a code of a number could sign in with it anyway.
- In both ways the server does the same, in this order:
  1. It asks the module `Trips` whether the rider has an open trip, before its transaction begins.
  2. In one transaction it locks the account and tries the code (§3.7). A wrong code counts an attempt and changes nothing else.
  3. With the right code and an open trip it answers `identity.open_trip_exists` (F-12/AC-8). The code is used up.
  4. With the right code and no open trip it does what §3.8 says, and answers 204.
- The refusal for an open trip comes after the right code alone, so nobody learns of a trip of a number that is not his.
- Afterwards the number is free. Whoever signs in with it gets a new account in `Registering`, with a new identifier and with nothing of before (F-12/AC-9), unless §3.9 keeps a block.

### 3.7 The deletion code

- A deletion code is a verification code with the purpose `AccountDeletion`. The code of a sign-in has the purpose `SignIn`. **A code serves only what it was sent for.** At the other place it counts as no code, and the answer is `identity.code_expired`.
- It has the length, the life and the attempts of `cfg.auth.*`, it is stored as a hash, and a new code of either purpose ends the open one of the same number and app (F-01/BR-2, F-01/BR-4 and F-01/BR-5).
- Its message counts for the limit of F-01/BR-3 like every other one. The proxy counts the request for a code without a session in its zone `codes`, with the requests for the code of a sign-in.
- `cfg.messaging.sms_events` always names the kind, like the verification code: its default and its limit get it, and so does an environment whose value was stored before.
- Its SMS is a kind of its own, `ntf.account_deletion_code`, so that the text says what the code does `[proposed]`:

| Language | Text |
| --- | --- |
| Arabic | رمز حذف حسابك: {code}. صالح لمدة {minutes}. لا تشاركه مع أحد. |
| English | Code to delete your account: {code}. Valid for {minutes}. Do not share it. |

- `POST /auth/account-deletion/code` answers in the same way for every number that may sign in, whether a rider has it or not. The row is stored and counted, and the message goes out only when a rider account has the number `[proposed]`. So the path tells nobody who is a rider, and it sends nothing to a stranger. A code that was stored for a number without a rider deletes nothing: the answer is `identity.code_expired`.

### 3.8 What goes, what stays

| What | Where | What happens |
| --- | --- | --- |
| The name and the number of the account | `identity.riders` | Both are emptied, and the row gets the moment of the deletion. The identifier, the language and the state stay |
| The sessions, the devices and the push tokens | `identity.sessions`, `identity.devices`, `identity.push_tokens` | Every live session ends as at a sign-out, so its connection closes. Then every row of the account goes |
| The codes of the number, for the rider app | `identity.verification_codes` | The rows go |
| The acceptances | `identity.consents` | They stay |
| The notification list | `messaging.notifications` | The rows of the account go, when the module hears of the deletion |
| The saved addresses | Not built yet | PLAN-23 removes them at the same event |
| The trips, their events, the ratings, the invoices and the payments | `trips`, `payments` | Nothing changes (F-12/BR-7, C-10/BR-1) |
| The estimates, the kept answers, and the messages that wait for a connection | `catalog`, `trips`, the fast store | They end by themselves, as before. P-2 writes down after which time |
| What the block and the limit need | `identity.number_fingerprints` | §3.9 |

- The transaction of §3.6 does everything of the module `Identity` at once. The module `Messaging` removes the list within seconds (§3.10).
- **After that the number and the name stand nowhere in the database and nowhere in the fast store in a readable form** (C-10/AC-5), outside the account of a driver who has the same number. A test searches for them.
- What the played SMS provider keeps in the memory of a server in `Development` and in `Staging` is gone with the next start of that server.
- A backup from before the deletion still holds what was deleted. PLAN-42 says what a restore does with it.

### 3.9 The number fingerprint

- For two things the server has to know a number again after its account is gone: the block of staff (F-12/BR-10), and the limit of the messages (F-01/BR-3), which a deletion would otherwise set back to nothing.
- So a deletion keeps a **number fingerprint**: an HMAC-SHA-256 of the number in the form E.164, made with the number key. Its row in `identity.number_fingerprints` has the fingerprint, whether the account was blocked, the moments of the messages that the limit still counted, and the moment of the deletion. It has no identifier of an account.
- A request for a code counts the moments of the fingerprint together with the rows of the codes. A sign-in with a number that no rider has asks for a block: with one, the answer is `identity.account_blocked` after the right code, as for an account that is blocked.
- A second deletion of the same number adds to its row. A row without a block whose last moment is older than a day `[proposed]` is removed at the next deletion. A row with a block stays: the act of staff that lifts it is PLAN-34.
- **The number key** is 32 random bytes. A server that finds none at its start makes it, once for the database. It stands in `identity.number_keys`, protected by the keys of the panel, like the codes of the open trips. So a copy of the database alone matches no number, and a change of the signing key or of the panel key changes no fingerprint.
- When the number key cannot be read, **no sign-in and no registration fails because of it.** The limit then counts the rows of the codes alone, a kept block is not seen, and the log has an error. A deletion answers `common.temporarily_unavailable`. Nothing replaces the key by itself: PLAN-41 gives the way to a new key after the panel key was lost for good.
- A fingerprint follows one person. It stands in its table and nowhere else: never in a log, in an event, in the text of an error or in an answer.

### 3.10 A deleted account, for the other modules

- `identity.rider.deleted.v1`, `RiderDeleted`, holds the identifier of the account and nothing else. Every module that keeps something of a rider outside a trip and a financial record handles it. In this plan that is the module `Messaging`, which removes the notification list of the account. PLAN-23 does the same for the saved addresses.
- `IAccountContacts` answers with nobody for a deleted account, so a notification for it reaches no phone, and nothing fails. `IFirstNames` has no name for it, and `IAccountSearch` finds it under no number.
- The trips, their events, the ratings with their comments, the invoices and the payments keep the identifier of the account. A trip never held the name of its rider.
- A later plan that gives a table something of a rider handles the event, and the test of §3.8 finds what it forgot.

### 3.11 The interfaces

| Path | Who | Takes | Answers | Refuses with |
| --- | --- | --- | --- | --- |
| `GET /public/documents/{type}` | Anybody | The type | The version in force, with its text | `common.not_found` |
| `GET /rider/consents` | A rider, also while registering | Nothing | For both documents: the version in force, and whether it is accepted | Nothing of its own |
| `POST /rider/consents` | The same | The type and the number of the version | The same, with the state of the account | `common.version_conflict` |
| `POST /rider/registration` | A rider who is registering | The name | The profile, with `Registering` while an acceptance is missing | As before |
| `POST /rider/account/deletion/code` | A rider, also while registering | Nothing | When the code ends, and when a new one may be asked | `common.rate_limited` |
| `POST /rider/account/deletion` | The same | The code | 204 | `identity.code_wrong`, `identity.code_expired`, `identity.open_trip_exists`, `common.temporarily_unavailable` |
| `POST /auth/account-deletion/code` | Anybody | A number | The same as for the code of a sign-in | `common.rate_limited`, `common.validation_failed` |
| `POST /auth/account-deletion` | Anybody | The number and the code | 204 | The same four as with a session |

- Seven operations are new: the interface has 46 instead of 39. No operation of before changes its form, and the description of the channel does not change.
- No code of an error is new. `identity.open_trip_exists` gets its words in both languages now.
- None of the seven takes an `Idempotency-Key`. When the answer of a deletion was lost, the repeat meets a session that has ended, and the app shows the sign-in.

### 3.12 The screens of the rider app

| Screen | What it shows and does | States |
| --- | --- | --- |
| S-R-03 «إكمال التسجيل» | The name, as today. It is the first step of a registration | loading, error, offline |
| S-R-04 «قبول الشروط» | One document after the other: its name, its text, and below the text the button «أوافق». With the switch of the language on the screen (C-06/AC-6), the sign-out, and the way to the deletion (C-06 section 4) | loading, error, offline, no version in force |
| S-R-16 «الملف واللغة وحذف الحساب» | The name with its change, the language, the sign-out, and the way to the deletion | loading, error, offline, deletion not possible |
| The deletion, a part of S-R-16 | What goes, what stays, and that it cannot be undone. Then the code of the SMS with its time and its attempts, and the last button | sending, wrong code, ended code, limit reached, open trip, offline |
| The blocked account | As today. For a rider also the way to the deletion, with the number and a code | as today |
| The sign-in | As today, and once the notice that the account was deleted | as today |

- A registration goes on where it stopped: without a name at the name, and with one at the first document that is not accepted (F-01 section 4).
- **The button «أوافق» stands below the text and does nothing before the text is on the screen. No box is ticked beforehand** (C-06/BR-7).
- Before its code the deletion says: the name, the number, the phones, the notifications and the saved addresses go. The trips and the invoices stay, without a name and without a number. It cannot be undone. The number can register again, as a new account. An account that staff blocked keeps its block.
- With a session the screen asks for no number: the server sends the code to the number of the account. Without one the rider types the number.
- The driver app gets none of it: no registration, no acceptance, no profile of this plan and no deletion (F-01/BR-9).
- The entrance to S-R-16 is a part of the temporary home of PLAN-07. PLAN-23 gives it its place in the real home.
- The state "new version" of S-R-04, with what changed, is PLAN-39.

### 3.13 The core of the apps, and what the phone keeps

- `Account` of `packages/core` gets the document, the acceptances, the change of the name, and the deletion in both ways. The session gets one more end: the account was deleted. No request goes to the server for it, the tokens and the device identifier are forgotten, and the sign-in says it once.
- The state of the account decides the place, as before. A session that is registering reaches the registration with its two steps and the deletion, and nothing else. A blocked account reaches the blocked screen and the deletion. No button and no address leads around it, and `navigation_test.dart` has a case for each.
- **The phone stores nothing new.** The number, the name, a code and the text of a document live in the memory of a screen and go with it, and none of them reaches the log of the phone.
- Every text of a screen is in both ARB files, with the words of the glossary. The words of a refusal come from the server.
- Every new screen and state is in `playedScreens`, so the tests try it in both languages at 130 percent on 360 by 640, and search it for leaks.

### 3.14 What the database refuses, and the version of before

- A change and a deletion of an acceptance, and of a version of a document.
- A deleted account that has a number or a name, and an account without a number that is not deleted.
- As before: every change of an ended trip, the deletion of a trip, and every change of a trip event and of a payment.
- **The version of before works on the new database,** also when it holds deleted accounts, acceptances and number fingerprints. It signs a rider in, registers one, and takes a trip through all of its steps.
- So a new column of an old table has a default in the database or may be empty, no old column gets a word that the version of before cannot read (D-514), and a session that ends for a deletion ends with a reason that exists, `SignedOut`.
- From now on the number of an account may be empty. The version of before never reads the row of a deleted account: it has no session, and no number finds it. P-2 tries that.
- After a way back the version of before registers a rider without an acceptance, sees no kept block, takes a deletion code for a sign-in code, and does not handle the event of a deletion that still waited. None of it harms a trip.

### 3.15 At one moment, and when something is away

| What | What happens |
| --- | --- |
| Two deletions of one account | One deletes. The other one finds no code or no account, and is refused |
| A deletion and a sign-in with the same number | A new code ends the open one, so only one of the two holds a code. The end is one of two: the account is deleted and the number is free, or a new account stands after the deletion |
| A deletion and a request for a code | The request that comes after the deletion counts the moments of the fingerprint |
| A deletion and a trip request of the same rider | A request that was past its check may still make a trip. Nobody follows it, and it ends as a trip does whose rider does not come. No rule of a trip changes for it |
| Two acceptances of one version | One row |
| The name and the last acceptance at one moment | The account becomes active once, with one event |
| A version comes into force between the reading and the acceptance | `common.version_conflict`, and the app reads again |
| The module `Messaging` is behind, or its server stops | The event waits, and the list goes when it is handled |
| The module `Trips` does not answer the question for an open trip | The deletion answers `common.temporarily_unavailable`, and nothing has changed |
| The number key cannot be read | §3.9 |
| The fast store is away | Nothing of this plan needs it |

### 3.16 The trial, and the tools that register a rider

- `python tools/live_trial.py apps` registers its rider with both acceptances, through `packages/core`. Then it asks for a deletion code, reads it where it reads the code of a sign-in, tries a wrong one, and deletes the account. It signs in again with the same number: the account is a new one, in `Registering`, without a name. It deletes that one too.
- With `--environment` it does the same against an environment, and so it leaves no rider of its own there.
- It prints no code, no number and no token, as before.
- Everything that registers a rider through the interface accepts the two documents from now on: the helper `AppUser` of the tests, `tools/browser_trial.py`, `tools/deploy_rehearsal.py`, `deploy/tests/stage.py`, and the other trials through `Account`.

### 3.17 The checks of the request, while GitHub may give no machine

- The rule stays: nothing reaches `main` except through a request with green checks. A job that is red is repaired, and never merged over.
- The runs of PLAN-21 got no machine. When that happens again, so that no job of a run has begun after 30 minutes `[proposed]`, and again after one new start, the checks count as not run.
- **Then the request is merged only when all of this holds:** the message of the owner that started the agent says that such a merge is accepted, `python tools/ci.py all` passed on the owner's computer at the commit of the request, the scan for secrets passed over the commits of the branch, and the report says what nobody has seen. Otherwise the request stays open, and the owner decides.
- The job `apk` on `main` is the only place that builds the two apps for Android. P-0 looks whether the owner's computer can run `python tools/ci.py apk`. When it can, the agent runs it before the request. It installs nothing for it.
- The scan for secrets runs the version that `ci.yml` names, from its archive, checked by the hash that `ci.yml` has, in a container of an image that the repository pins. An image of the scanner itself is not pinned, and is never pulled.

### 3.18 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host, our images, and the release with its copy of the database, its migrations and its checks |
| `state`, `log`, and the trials `apps`, `sending`, `notifications` and `trip` | That the merge runs, that everything of ours is healthy, and that a rider registers with the sample texts, deletes the account and registers the number again there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). It is one when all of this holds: at least as many of its containers run as before, no more of them have ended than before, none is unhealthy, each one that stayed is in the state in which it was, no network, no volume and no port is gone, and nothing of ours was at work there since the last picture.
- **A restart of the whole host is no release of the neighbour.** On 2026-12-30 the owner accepted one, for that one time. When the agent meets another one, it accepts it only when the message of the owner says that the restart of the host is accepted, and when all of this holds: every container of the neighbour that ran before runs again with the image of before, none is unhealthy, none is new and none is gone, its networks, its volumes and its ports are the same, and the containers of ours started again in the same minutes.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- The release has the migrations of the module `Identity`, and a proxy with one more path in a zone. The command says for how long the server was away. It was 21.3 seconds the last time.
- A server of this plan writes the two samples there at its first start. The accounts of trials that were active stay active.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.19 Checks

| Check | What it guards |
| --- | --- |
| Tests of the documents: the version in force with a moved clock, both languages, the samples in each of the three environments, two servers at one start | §3.1 and §3.2 |
| Tests of the acceptance and of the registration, in both orders, with the paths that are open and the ones that are closed | §3.3 and §3.4 |
| Tests of the deletion in both ways: the right code, a wrong one, an ended one, a code of the other purpose, and each open state of a trip | §3.6 and §3.7 |
| A test that plants a number and a name, takes the account through a trip and its messages, deletes it, and searches every column of every table and the fast store | §3.8, C-10/AC-5 |
| A test that compares the trips and the financial records of an account before and after its deletion | §3.8, F-12/AC-7 at the server |
| Tests of the number fingerprint: the block, the limit, the removal after a day, the keys that change, and a key that cannot be read | §3.9 |
| Tests of what the other modules see, and of the list that goes | §3.10 |
| Tests that send the forbidden SQL to the database, and the version of before on the new database | §3.14 |
| Races, a hundred of each pair | §3.15 |
| Widget tests of every screen and state with the played server, the cases of the navigation, and the search for leaks | §3.12 and §3.13 |
| The pictures of the screens | What a person sees, in both languages |
| The trial | The whole way at a running server through `packages/core`, on the computer and in the test environment |
| A test that reads the log, the events, the messages, the kept answers and the audit entries | No number, no name, no code and no fingerprint where none belongs |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
- A test that depends on time moves a clock of its own.

### 3.20 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Version in force | النسخة السارية | The newest version of a document whose moment has come |
| Sample text | نص تجريبي | A text for trials that stands where the text of the company is not there yet |
| Deletion code | رمز حذف الحساب | A verification code that serves the deletion of an account and nothing else |
| Deleted account | حساب محذوف | An account without a name and without a number, whose trips and financial records stay |
| Number fingerprint | بصمة الرقم | What the server keeps of a number after its account is gone, and from which nobody reads the number |
| Number key | مفتاح البصمات | The key of the server without which no number fingerprint is made or matched |

The glossary has «قبول الشروط» for a consent, «حذف الحساب» for the account deletion, «إكمال التسجيل» for the registration and «رمز التحقق» for a verification code already.

These names are fixed: the seven paths of §3.11, the type `DocumentType` with `Terms` and `PrivacyPolicy` and with `terms` and `privacy-policy` in a path, the tables `identity.documents`, `identity.consents`, `identity.number_fingerprints` and `identity.number_keys`, the purposes `SignIn` and `AccountDeletion`, the event `identity.rider.deleted.v1` with `RiderDeleted`, the SMS kind `ntf.account_deletion_code`, the trial `apps`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Identity` | The documents with their samples, the acceptances, the registration, the deletion code, the deletion in both ways, the number fingerprint with its key, and what the database refuses, with their migrations |
| `src/Taxi.Modules.Messaging` | The SMS kind of the deletion code with its words, and the handler that removes the list of a deleted account. No table changes |
| `src/Taxi.Shared` | The event of a deleted account, the SMS kind, and what the questions about an account say of a deleted one |
| `packages/core` | The client that is written from the description, `Account` with the acceptances and the deletion, the session that ends for a deleted account, and the played server |
| `packages/ui` | The blocked screen and the sign-in with their new parts, the places, the texts in both languages, and the played screens |
| `apps/rider` | S-R-03 and S-R-04 as the two steps of a registration, S-R-16 with the deletion, their tests and their pictures |
| `tools/live_trial.py`, `packages/core/tool`, `tools/browser_trial.py`, `tools/deploy_rehearsal.py`, `deploy/tests/stage.py` | The trial `apps` with the acceptances and the deletion, and every tool that registers a rider |
| `deploy/proxy/Caddyfile`, `deploy/tests/test_proxy.py` | The request for a deletion code without a session, in the zone `codes` |
| `api/openapi.v1.json` | Seven new operations |
| `tests/` | The tests of §3.19 |
| `docs/dev/README.md` | Sections 2, 3, 6, 7, 8 and 11: what the trial `apps` does now, the new files, the number key beside the keys of the panel, a document and its acceptance, a code with a purpose, what a module does with what it keeps of a rider when the account is deleted, a screen that the state of the account decides, the merge while GitHub gives no machine, and what a release of this plan needs of the apps |
| `docs/spec/`, `docs/DECISIONS.md` | F-01 and F-12 as they are built, C-06 with what PLAN-39 completes, C-10 with the part C-10.2, the conventions, the notifications, the screens, the glossary, R-04 and R-09 with what this plan built, the decisions, and the new questions |
| `reports/` | `plan22-progress.md` and `plan22-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-22-a | Before any change `main` equals `origin/main`, `b693283` is its ancestor, and `python tools/ci.py all` passes. The last run on `main` is green, or the progress log says that GitHub gave it no machine. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-22-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-22-c | `GET /public/documents/{type}` answers the version in force of each of the two documents, in Arabic and in English by the language of the request, and `common.not_found` without one. A version whose moment has not come is not answered. A server in `Development` and one in `Staging` write the two samples once, also when two start at one moment. A server in `Production` writes none and counts none as in force | Tests, with a moved clock |
| AC-22-d | An acceptance is stored with its type, its version and its moment, once: a second one for the same version changes nothing. Another number than the version in force answers `common.version_conflict`. `GET /rider/consents` says for both documents what is in force and what is accepted (C-06/BR-5) | Tests |
| AC-22-e | A new rider becomes `Active` with a name and both acceptances, in either order, and `identity.rider.registered.v1` goes out once (F-01/AC-6, and C-06/AC-1 at the server). Before that every trip interface answers `identity.consent_required` (F-01/AC-8), and the paths of §3.4 are open. Without a version in force no registration finishes. An account that was active before stays active | Tests |
| AC-22-f | With the right deletion code the account has no name and no number any more, every session of it has ended with its connection, and its sessions, devices, push tokens and codes are gone (F-12/AC-6, F-12/BR-8). A wrong code changes nothing and counts an attempt, an ended one answers `identity.code_expired`, a sign-in code deletes nothing, and a deletion code signs nobody in. A deletion code goes out also where `cfg.messaging.sms_events` was stored before this plan | Tests |
| AC-22-g | With a trip in each open state the deletion is refused with `identity.open_trip_exists`, and after the right code alone (F-12/AC-8). When the trip has ended, a new code deletes the account | Tests |
| AC-22-h | After the deletion of an account that made a trip, got notifications and asked for codes, the number and the name stand in no column of any table and in no key or value of the fast store, in any way of writing a number (C-10/AC-5). The notification list of the account is empty, and its rows are gone | A test that plants both and searches for them |
| AC-22-i | An account with three completed trips is deleted. Each trip, its events, its rating, its invoice and its payment are the same row for row, and staff still read them. None of them has a name or a number of the rider (F-12/AC-7 at the server, C-10/BR-6) | Tests |
| AC-22-j | After a deletion the same number signs in and gets a new account in `Registering`, with another identifier, without a name, without a trip, without an acceptance and without a notification (F-12/AC-9) | Tests |
| AC-22-k | A blocked rider deletes the account with the number and a code, without a session. Afterwards a sign-in with that number answers `identity.account_blocked` after the right code (F-12/AC-10). The same way deletes an account that is not blocked. For a number without a rider the request for a code answers as for one with a rider, and no message goes out | Tests |
| AC-22-l | With three messages in the window, the deletion code among them, a request for a code right after the deletion answers `common.rate_limited`, and after the window it passes (F-01/BR-3). A fingerprint without a block is removed at a deletion that comes a day after its last moment, and one with a block stays | Tests, with a moved clock |
| AC-22-m | The fingerprint of a number is the same after a restart, after a change of the signing key, and after the three steps of a change of the panel key. A server with another panel key on the same database reads no number key: there a sign-in and a registration pass, a deletion answers `common.temporarily_unavailable`, the log has an error, and the key in the table is not replaced | Tests |
| AC-22-n | For a deleted account `IAccountContacts` answers with nobody, `IFirstNames` has no name, and `IAccountSearch` finds nothing under its old number. A notification for it reaches no phone, and the later events are handled. The event of the deletion holds the identifier alone | Tests |
| AC-22-o | A hundred times each: two deletions of one account, a deletion and a sign-in with the same number, a deletion and a request for a code, two acceptances of one version, and the name with the last acceptance. Each ends in a state of §3.15, and the rows say the same as the answers. A server that stops between the deletion and the handler of the module `Messaging` loses nothing | Tests |
| AC-22-p | The database refuses each point of §3.14, also for the owner of the table. The version at `b693283` works on the new database, with deleted accounts, acceptances and fingerprints in it: it signs a rider in, registers one, and takes a trip from its request to its completion | Tests, and the progress log |
| AC-22-q | The description of the interface has seven new operations, no operation of before has another form, the description of the channel has no change, and the client has the seven | The differences, and the stage `apps` |
| AC-22-r | In the rider app a new rider goes from the name through both documents to the home (C-06/AC-1). A registration that was left goes on at the step that is missing. The button «أوافق» does nothing before the text is on the screen, the language changes on the screen (C-06/AC-6), a version that changed is read again, and each state of S-R-04 in §3.12 has its picture | Widget tests with the played server, and the pictures |
| AC-22-s | S-R-16 shows the name and changes it with the rule of F-01/BR-10, changes the language, signs out, and leads to the deletion. Each of its states in §3.12 has its picture | Widget tests, and the pictures |
| AC-22-t | The deletion in the app needs no number with a session, says what §3.12 names before the code, handles a wrong code, an ended one, the limit and an open trip, and ends at the sign-in with its notice. A blocked rider reaches it from the blocked screen, with the number. The driver app offers none of it. The navigation has a case for each state of §3.13 | Widget tests, and `navigation_test.dart` |
| AC-22-u | Nothing new is stored on the phone, and no number, name, code or text of a document is in its log. Every new screen and state is in `playedScreens`, and every text is in both ARB files. `python tools/app_rules.py` and the stage `apps` pass. The stage `apk` passes on the owner's computer when the computer can run it, and otherwise the report says that nobody has seen the build of the apps | The tests of the leaks, the stages, and the progress log |
| AC-22-v | No number, no name, no code, no number fingerprint and no key stands in the log of the server at its finest level, in an event, in a message of the channel, in a kept answer or in an audit entry. The text of an SMS with a code is stored nowhere | A test that reads them |
| AC-22-w | The trial `apps` passes twice on the computer with what §3.16 says, and the other trials pass after it. Every tool of §3.16 registers its rider with the acceptances, the proxy counts the request for a deletion code without a session in its zone `codes`, and the stage `deploy` passes. No page of the panel changed, no permission and no role, no state of a trip and no way between two states. After a run of the stage `server` at least 5,000 of the 16,384 ports are free | The trial with its times, `git diff`, `python tools/db.py check`, and the numbers in the progress log |
| AC-22-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-22-y | The request is merged with green checks, or as §3.17 says when GitHub gave no machine. The final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree. It is "not yet", with its reason, when §3.17 leaves the merge to the owner | The links, and the final report |
| AC-22-z | The test environment runs the merge of this plan, as §3.18 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trials passed there, with a registration and a deletion. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.18 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The page of staff that writes and publishes a version, with `perm.identity.document.publish`, its start time and the summary of its changes | PLAN-39 |
| The acceptance of a new version by an account that is active, the refusal of C-06/BR-4 for it, `ntf.document_updated_user`, and the state "new version" of S-R-04 | PLAN-39 |
| The acceptance of a driver, with S-D-02 | PLAN-39 |
| The public pages with the documents and their older versions, and the texts of the company | PLAN-39, with `Q-44` |
| The real home of the rider, the saved addresses, and their removal at a deletion | PLAN-23 |
| The notification screen of the rider | PLAN-26 |
| The riders in the panel, a deleted account in a list, the block and its lifting, also for a number whose account is gone | PLAN-34 |
| The revenue report with the trips of a deleted account (F-12/AC-7) | PLAN-36 |
| The real SMS provider, and what it needs for the text of the deletion code | PLAN-37 |
| The removal of old codes, of old sessions, and of a registration that nobody finished | PLAN-40, with `Q-38` |
| A new number key after the panel key was lost for good | PLAN-41 |
| What a restored backup does with an account that was deleted after it | PLAN-42 |
| The answer of the authority to `Q-69`, in the licensing file | PLAN-45 |
| A deletion that can be undone, or that waits for some days | Nowhere: F-12/BR-9 |
| The deletion of the account of a driver | Nowhere: a driver is an employee, and staff suspend the account (C-03) |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-22)`.

1. The tables and the columns: the documents, the acceptances, the number fingerprints, the number key, what the row of a rider gets, where the purpose of a code stands, their indexes and their guards, and how many migrations there are.
2. The forms of the seven operations: their names, their bodies and their answers, how `GET /rider/consents` says what is missing, and how a type stands in a path and in the client.
3. The sample texts: their words in both languages, how a server writes them once, and how a sample is kept out of force in `Production`.
4. The registration: where the step lives that makes an account active, so that both orders work and the event goes out once.
5. The deletion code: how the purpose is kept and asked, what the two paths for a code share with the code of a sign-in, and the final words of its SMS, which fit one message in both languages.
6. The step of the deletion: the order of its questions and its locks, how the sessions end and their rows go with their events, and what the answer is when the same deletion comes twice.
7. The number fingerprint: the form of the number that is hashed, its table, how the moments of the limit are kept and counted, and how old rows are removed.
8. The number key: how a server makes it once, how it is protected and read, how long a server keeps it in its memory, and what the log says when it cannot be read.
9. What the other modules see of a deleted account: the answers of `IAccountContacts`, `IFirstNames` and `IAccountSearch`, and whether `Taxi.Shared` gets a question for a deleted account.
10. The removal of the notification list: its handler, and what becomes of a notification of the account that is on its way to a phone.
11. For every other place that P-2 finds with something of a rider: whether it goes at once, goes by itself, with its time, or stays, with its reason.
12. The places of the app: where the two steps of the registration, S-R-16 and the deletion stand in the navigation, and how a registration finds the step that is missing.
13. The screens in detail: how a long text is shown, when a text counts as on the screen, how the name is changed, and how the steps of the deletion follow each other.
14. The texts of the screens: their keys and their words in both languages, with the words of the glossary.
15. The core: the methods of `Account`, how the session ends for a deleted account, and what the phone forgets then.
16. The trial: its numbers, its order, how it reads a deletion code, and what it prints.
17. The tests of earlier plans and the tools that register a rider: how their helper accepts the two documents, so that each test still proves what it proved.
18. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| An account is deleted by somebody who is not its owner | A new code by SMS whose text says what it does, a code that serves the deletion alone, five attempts, and the limit of the messages |
| The authority answers `Q-69` with no, after accounts were deleted | Until gate G1 every account is an account of a trial. The question stays open with its default, the report names it, and PLAN-45 needs its answer before a real rider can delete |
| Something of a rider stays in a place that nobody thought of | P-2 lists every place, a test searches the whole database and the fast store for a planted number and name, and the same test finds a later table |
| The block of a rider is lost when the account is deleted | The number fingerprint, which no change of a key touches |
| A fingerprint tells a number | It needs the number key, which a copy of the database does not open. A row without a block goes after a day |
| The number key cannot be read | No sign-in and no registration fails. A kept block is not seen in that time, the log says so, and nothing replaces the key by itself |
| A deletion sets the limit of the messages back, and somebody lets the server send messages without an end | The fingerprint keeps the moments that the limit counted |
| A sample text is taken for the terms of the company | Its first line and its mark say what it is, production counts none, and no file calls its acceptance a consent to the terms of the company |
| An app of before this plan cannot finish a registration | The team installs the new test app. The report says so, and an account that is active goes on |
| A trip is requested at the moment of the deletion | §3.15: the trip ends as one whose rider does not come, and no rule of a trip changes |
| The release goes back, and the version of before meets the new database | §3.14, and AC-22-p |
| GitHub gives no machine again | §3.17: the merge needs the word of the owner and what passed on his computer, a red job is never merged over, and the report says what nobody has seen |
| The build of the apps for Android breaks unseen | The stage `apk` on the owner's computer when it can run there, and the first run on `main` that gets a machine |
| The stage `server` grows towards the limit of its job | The time of each job stands in the report. Above 17 minutes it gets faster before the merge, without a weaker test |
| The release in the test environment meets a change of the neighbour, or the restart of the host | §3.18: only what the message of the owner accepts, and only with every condition |
