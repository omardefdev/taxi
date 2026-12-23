# PLAN-07 — Flutter base

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-03 and PLAN-05. It starts from `main` after the merge of PLAN-06 (`1f085ea`) |
| Unblocks | PLAN-08 (realtime channel), PLAN-09 (location of the driver), PLAN-12 (maps in the apps), PLAN-13 (gate G0), PLAN-22 and PLAN-27 (the first screens of each app) |
| Form | Build-phase (light): code with unit and widget tests. The proof is the pipeline on the owner's computer and a green CI run |
| Written | 2026-12-23 |
| Execution prompt | `docs/plans/execution/PLAN-07-AGENT-PROMPT.md` |

## 1. Goal

A rider and a driver sign in with a phone number and a verification code, each in the own app, in Arabic from right to left or in English.

Under these few screens this plan builds what every later screen stands on: the generated client of the interface, the session, the settings from the server, the errors, the two languages, the theme and the rules of the apps. It builds no map, no trip and no realtime channel.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/spec/features/F-01-phone-sign-in.md` | The sign-in, the registration by name, the choice of the language |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `C-12-remote-config.md` | The two languages. The settings, the flags and the minimum version, on the side of the apps |
| `docs/spec/capabilities/C-11-security-controls.md` | BR-10, BR-11, C-11/AC-9 and C-11/AC-10: the fields and the permissions of the apps |
| `docs/spec/02-conventions.md` | §1, §5, §6, §10 and §11: paths, errors, languages, limits, the headers of an app |
| `docs/spec/06-settings.md`, `08-screens.md` | The settings that an app receives. The screens S-R-01, S-R-02, S-R-03 and S-D-01, and the states of a screen |
| `docs/spec/09-non-functional.md`, `10-compliance.md` | N-36, N-37, N-39. R-02 (settings without a new app version), R-08 (permissions), R-11 (sensitive fields) |
| `api/openapi.v1.json` | The description from which the client is generated: 10 operations now |
| `docs/reference/BUILD-PLAN.md` | «تطبيقا Flutter»: the packages and the libraries that it names |
| `docs/DECISIONS.md` | D-003, D-009, D-052 to D-055, D-069, and D-082 to D-089 of the sign-in |
| `docs/dev/README.md`, `reports/plan05-final-report.md`, `reports/plan06-final-report.md` | The repository as PLAN-06 left it, and what PLAN-05 says to this plan |

**Facts**

- `main` equals `origin/main` at `1f085ea`, the merge of PLAN-06. The workspace has two apps and three packages with a few lines and one test each. Nothing of an app speaks to the server yet.
- The server has everything that the sign-in needs: the ten operations of `api/openapi.v1.json`, and `/dev/sms` in `Development` to read a code.
- `Q-14`, `Q-15` and `Q-43` are open and due before this plan. The plan builds on their proposed defaults: Android only, Android 8.0 as the oldest version, a neutral name and a neutral theme. If the owner records another answer first, his answer wins.
- The roadmap gives the registration of a rider to PLAN-22. This plan takes the one screen with the name from it, so that a new rider can finish the sign-in at the gate G0. The acceptance of the terms, the profile and the deletion of the account stay with PLAN-22 and PLAN-39.
- The Android SDK is complete on the owner's computer, and the stage `apk` passes there. CI builds the APKs on `main` and on demand.
- BUILD-PLAN names Riverpod, go_router, dio, flutter_secure_storage and ARB files, and leaves the last word on the first two to this plan.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Members and libraries

- The workspace keeps its five members. `taxi_core` holds the client of the interface, the session, the settings from the server and the errors, and no screen. `taxi_ui` holds the theme, the components, the languages, and the screens that both apps share. `taxi_maps` waits for PLAN-12.
- `taxi_core` imports no other member. `taxi_ui` imports `taxi_core`. An app imports the packages and never the other app.
- Only `taxi_core` names a package of the network or of the storage.
- State and navigation are Riverpod and go_router, the network is dio, as BUILD-PLAN names them. If one of them does not work with the pinned Flutter, the agent records the replacement and its reason.
- A generated file is either committed and compared in the stage `apps`, or written by the build itself and ignored by git. Never both, and never by hand.

### 3.2 The server and the build

- The address of the server comes from the build, never from the code and never from an answer of the server.
- A debug build without an address uses the developer's own computer, as the emulator sees it. A release build without one, or with one that does not begin with `https://`, does not start: it shows what is missing.
- Only a debug build may speak without TLS.
- Every request carries `X-App`, `X-App-Version`, `X-App-Platform` and `Accept-Language`. The version is the one of the installed app.
- The apps speak to this server and to nothing else: no analytics, no crash service, no font and no picture from another site.

### 3.3 The client of the interface

- It is generated from `api/openapi.v1.json` by one command of the repository, committed, and compared in the stage `apps`. A description that changed without a new client fails the stage, and the message names the command.
- It has one method per operation, named by its `operationId`, a type per schema, and it sends its requests with dio.
- An unknown value of an enumeration and an unknown property do not fail: the value reads as "unknown", and the property is ignored (conventions §1).
- The same description gives the same bytes on Windows and on Linux.
- The generator needs nothing that the repository does not need already: Python, Dart or .NET.
- The generated code passes the analysis and the format check of the workspace.

### 3.4 Session

- After a right code the app keeps the access token, the refresh token and the state of the account. The device identifier is a random UUID that the app creates once and keeps while it is installed.
- `identity.session_expired`: the app refreshes once and repeats the request once, without a word to the person. Requests that fail at the same moment share one refresh. New tokens are stored before they are used (D-082).
- A refused refresh ends the session: the tokens go, and the app shows the sign-in with a note that the session ended.
- A sign-out tells the server and removes the tokens. Without a connection it removes them all the same.
- The start does not wait for the network. With stored tokens the app opens where the stored state of the account says, and checks in the background.
- A store that cannot be read is an empty store: the app shows the sign-in and never fails at its start.
- The app is closed to the backup of the phone and to the copy to a new phone. A session and a device identifier never travel.
- The base repeats a `GET` that got no answer, at most twice. It never repeats another method by itself.

### 3.5 Errors and states

- The app decides by the `code` of a problem document, never by a text and never by the status alone. It shows the text that the server sent.
- The base handles these codes itself, from whichever request they come:

| Code | What the app does |
| --- | --- |
| `identity.session_expired` | §3.4 |
| `identity.consent_required` | The registration of §3.9 |
| `identity.account_blocked` | The screen of a blocked account, and the session ends on the phone |
| `common.app_update_required` | The update screen of §3.6 and nothing else |
| `common.rate_limited` | It shows the time of `Retry-After` and does not ask again before it |
| `common.temporarily_unavailable`, or no answer | The state "error" or "offline", with a button to try again |
| `common.unexpected_error`, and every code that the app does not know | The state "error" with the `traceId`, so that the support can find it |

- No connection is what a failed request says. The app asks no other service whether the phone is online.
- A screen that loads something has the states of `08-screens.md`: loading, error and offline, as components of `taxi_ui`.

### 3.6 Settings from the server

- The app reads `GET /public/app-config` at its start, again every `cfg.app.config_refresh_min`, and when it comes back to the front (C-12).
- It stores the last answer. Without a connection it uses the stored one, and at the very first start the values inside the app. These equal the defaults of `06-settings.md`, and a test compares them.
- The code reads a setting and a flag through one typed place. A key that the app does not know is ignored, and a value that cannot be read gives the default.
- Below the minimum version the app shows the update screen and nothing else: the minimum version, and a button to the download address when one is set (C-12/AC-2). The app compares its own version with the stored minimum, so an updated app opens without waiting for the server.
- The help button calls `cfg.app.support_phone` through the dialer of the phone. It is hidden while the number is empty (C-12 BR-9).

### 3.7 Languages and direction

- Arabic from right to left is the default, whatever the language of the phone (F-01/AC-9). English is complete.
- Every text for a person is in the ARB files, with the same keys in both languages. A missing key fails the stage `apps` and names the key (C-01/AC-3).
- **Whose language.** The account holds the language, and the phone keeps a copy for the time before the sign-in. A choice made before the sign-in is sent to the account after it. Without such a choice the app takes the language of the account (F-01/AC-11). A choice made while signed in is sent at once.
- A change of the language shows at once, with its direction, without a new start.
- `Accept-Language` follows the language of the app, so the SMS with the code has it too (F-01/AC-10).
- A number shows Western digits in both languages. A phone number and a code are written from left to right, and may be typed with Arabic-Indic digits (C-01 BR-2, BR-4, C-01/AC-5).
- Every screen stays usable at a font size of 130 percent on a screen of 360 by 640 (C-01/AC-7).

### 3.8 Theme and components

- Material components with one theme in `taxi_ui`: colours, type, spacing and shapes. It is neutral until the company delivers its brand (`Q-43`), and light only.
- No screen names a colour or a text style of its own, so the brand replaces the theme in one place.
- One font family with Arabic and Latin letters is bundled with its licence, so that a text looks the same on every phone.
- The components of this plan: the frame of a screen with its states, the main button, the text field, the fields of a phone number and of a code, the notice, the help button.

### 3.9 The sign-in and its screens

| Screen | App | What |
| --- | --- | --- |
| Welcome and language (S-R-01) | Rider | At the first opening: Arabic or English |
| Phone number (S-R-02, S-D-01) | Both | The number and the switch of the language. In the driver app an unknown number shows a text that asks the person to contact the company, with the help button |
| Code (S-R-02, S-D-01) | Both | The code, the time left, the attempts left, and a new code |
| Registration (S-R-03) | Rider | The name. The terms follow in PLAN-22 and PLAN-39 |
| Blocked account | Both | The text of the server and the help button. The deletion of the account follows in PLAN-22 |
| Update | Both | §3.6 |
| Home, temporary | Both | The name of the account, the switch of the language, the help button and the sign-out. PLAN-23 and PLAN-27 replace it |

- **Phone number:** the app accepts the forms of F-01 BR-1, checks them with `cfg.auth.phone_prefix`, and sends the number in the form E.164.
- **Code:** it has `cfg.auth.otp_length` digits. The time left comes from `codeEndsInSeconds`. A new code is offered when the time has ended or the server says `identity.code_expired`, and not before `newCodeInSeconds` (D-089). `identity.code_wrong` shows `attemptsLeft`.
- **Fields:** the fields of the phone number and of the code have no automatic completion, no suggestion and no keyboard memory. The code is hidden while it is typed, and no button shows it (R-11, C-11 BR-10, C-11/AC-10). The app never reads an SMS.
- **After a right code:** an account in the state `Registering` goes to the registration, an active one to the home. A rider who closed the app during the registration continues there.
- The driver app never offers a registration (F-01 BR-9).

The screens use these words, and the glossary receives the new ones:

| English | Arabic |
| --- | --- |
| Language | اللغة |
| Phone number | رقم الهاتف |
| Verification code | رمز التحقق |
| Sign in | الدخول |
| Send the code | إرسال الرمز |
| New code | رمز جديد |
| Attempts left | المحاولات المتبقية |
| Registration | إكمال التسجيل |
| Name | الاسم |
| Continue | متابعة |
| Try again | إعادة المحاولة |
| No connection | لا يوجد اتصال |
| Update the app | تحديث التطبيق |
| Help | المساعدة |
| Sign out | الخروج |

### 3.10 Android

- The oldest version is Android 8.0, `minSdk` 26 (N-36, default of `Q-15`). The apps are built for Android only (D-053, default of `Q-14`), and no code of this plan stands in the way of iOS.
- **Permissions.** An installed app holds the permission of the network and nothing that a person is asked for. The stage `apk` reads the permissions of each built app and compares them with a list in the repository, where every permission has its reason. Another permission fails the stage (R-08, C-11 BR-11, C-11/AC-9).
- The backup and the copy to a new phone are switched off (§3.4). A release build cannot speak without TLS.
- Working names until `Q-43`: «تكسي الزبون» and Taxi Rider, «تكسي السائق» and Taxi Driver. The identifiers stay provisional (D-053, `Q-70`).

### 3.11 Rules of the apps

They are checks of the stage `apps`, like the architecture rules of the server. The guide lists them beside ARCH-1 to ARCH-12.

| ID | Rule |
| --- | --- |
| APP-1 | The members import each other only as §3.1 says, and only `taxi_core` names a package of the network or of the storage |
| APP-2 | A layout names start and end, never left and right |
| APP-3 | No text for a person is a literal in the code, and both languages have the same keys |
| APP-4 | A colour and a text style exist only in the theme |
| APP-5 | Only one place of `taxi_core` writes to the log of the phone. It takes no body, no header, no phone number, no code and no token |

### 3.12 What is stored on the phone, and what never is

| Value | On the phone | Log of the phone |
| --- | --- | --- |
| Access token, refresh token | The secure store | Never |
| Device identifier | The secure store | Never |
| Verification code | Never | Never |
| Phone number, name | Never. They come from the server when a screen shows them | Never |
| State of the account, language, last settings from the server | A plain store | Allowed |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `packages/core` | §3.2 to §3.6: the generated client, the build values, the session, the errors, the settings from the server, the one place of the log |
| `packages/ui` | §3.7 to §3.9: the theme with its font, the components, the ARB files, the shared screens of the sign-in |
| `apps/rider`, `apps/driver` | The start, the navigation by the state of the session, the own screens of §3.9, the Android files of §3.10 |
| `tools/` and `.github/` | The command that writes the client, and its check in the stage `apps`. The checks APP-1 to APP-5. The check of the permissions in the stage `apk` |
| The list of the permissions | One file in the repository: each permission of each app, with its reason |
| Tests | §5 |
| A tool for the live trial | Signs in through the code of `taxi_core` against a server in `Development`. It is no part of an app |
| Pictures of the screens | One command writes every screen of §3.9 in both languages into a folder that git ignores |
| `docs/dev/README.md` | The map of the packages, the rules APP-1 to APP-5, and how to add a screen, a text, a call of the server, a setting that an app reads. How to run an app against the local server, on an emulator and on a phone |
| `docs/spec/01-glossary.md`, `02-conventions.md` | The words of §3.9, as additions only. What this plan adds to the rules of the apps |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-07)`. New questions with the owner `Team` or `Authority`. `Q-14`, `Q-15` and `Q-43` stay as their owners left them |
| `reports/plan07-progress.md`, `reports/plan07-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-07-a | Before the work: `main` equals `origin/main` with the merge of PLAN-06, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, and `tools/ci.py all` passes | progress log |
| AC-07-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-07-c | APP-1 to APP-5 are checks of the stage `apps`, and each was seen to fail | names of the checks; the violations tried |
| AC-07-d | One command writes the client, and the stage `apps` fails on a description that changed without it, which was seen. Every operation has its method. An unknown value of an enumeration and an unknown property do not fail. CI, on Linux, finds the client that Windows wrote unchanged | tests; job `apps` |
| AC-07-e | A debug build without an address uses the developer's computer. A release build without an address, or without `https://`, does not start. Every request carries the four headers of §3.2 | tests |
| AC-07-f | The session of §3.4: one refresh and one repeat; requests at the same moment share one refresh; new tokens are stored before they are used; a refused refresh shows the sign-in with its note; the sign-out works with and without a connection; a store that cannot be read is an empty one; the start with stored tokens opens without the network | tests with a server that the test plays, and a clock that the test moves |
| AC-07-g | Each code of §3.5 leads to its behaviour, from a request of any screen. A code that the app does not know shows the `traceId`. A problem document is read with the content type that the server really sends | tests |
| AC-07-h | The settings of §3.6: read at the start, by the time and at the return to the front; without a connection the stored ones (C-12/AC-5); at the first start the values inside, which equal `06-settings.md`, and this check was seen to fail; an unknown key is ignored. Below the minimum only the update screen shows (C-12/AC-2), and an updated app opens. The help button follows a changed number and hides without one (C-12/AC-1) | tests |
| AC-07-i | A new installation on a phone set to French opens in Arabic from right to left (F-01/AC-9, C-01/AC-1). The switch changes texts and direction at once. A choice before the sign-in reaches the account, and without one the app takes the language of the account (F-01/AC-11). `Accept-Language` follows the app (F-01/AC-10). A missing key fails the stage and names the key (C-01/AC-3), which was seen | tests |
| AC-07-j | A number shows Western digits in Arabic. A phone number and a code are written from left to right and accept Arabic-Indic digits (C-01/AC-5). The two fields have the properties of §3.9 (C-11/AC-10) | tests |
| AC-07-k | With a server that the test plays, in both apps: a new rider signs in, gives the name and reaches the home; a known rider and a known driver reach the home; an unknown number in the driver app shows the text and no registration (F-01/AC-7); a wrong code shows the attempts left; an ended code offers a new one (F-01/AC-2); a limit shows its time; a blocked account shows its screen; a rider who closed the app during the registration continues there | widget tests of both apps |
| AC-07-l | Every screen of §3.9 is tested in both languages and directions, and at 130 percent on 360 by 640 nothing is cut (C-01/AC-7, N-37, N-39) | widget tests |
| AC-07-m | One command writes a picture of every screen of §3.9 in both languages, with the bundled font. The agent looked at each picture, and the report says what was repaired | the command; the report |
| AC-07-n | After the flows of AC-07-k in both apps, the phone number, the code and the tokens are in no line of the log, and in no store except as §3.12 allows. This search was seen to fail | tests |
| AC-07-o | The built apps have `minSdk` 26, the working names, no backup and no connection without TLS in a release build. The stage `apk` compares the permissions with the list and fails on another one, which was seen | stage `apk`; the list |
| AC-07-p | Live trial: against a server in `Development` with a database of its own, the code of `taxi_core` signs in a new rider and a driver, registers the rider, reads both profiles, refreshes, signs out, and sees a wrong code and an unknown driver | the output, in the report |
| AC-07-q | Trial on a device: if an emulator or a phone is connected, the sign-in of both apps was tried on it. If none is, the report and the final reply say that nobody has run the apps on a phone yet | report |
| AC-07-r | Every new package is in the report with its version, licence, publisher and platforms. Each is maintained, free for commercial use, and works on Android and iOS. None speaks to another service than this server | report |
| AC-07-s | The guide, the glossary, the conventions, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-07-t | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-07-u | Final report written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The realtime channel | PLAN-08 |
| The location of the driver, and the permission for it | PLAN-09 |
| Maps | PLAN-12 |
| The address of the test environment in a build, and a build for each environment | PLAN-13 |
| Notifications and push | PLAN-19 |
| The acceptance of the terms, the profile screen, the deletion of the account | PLAN-22, PLAN-39 |
| The home of each app | PLAN-23, PLAN-27 |
| `Idempotency-Key`, lists with a cursor, the minimum version during an open trip | The plan of the first screen that needs them, from PLAN-24 on |
| A complete trip on an emulator | PLAN-45 |
| Pinning of the certificate of the server | A question for PLAN-41 |
| The signing of a release, the stores, the final identifiers, the icon and the brand | PLAN-44, `Q-43`, `Q-70` |
| iOS, the web version, a dark theme | `Q-14`, PLAN-72, not planned |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-07)` with its reason. A package must be maintained, free for commercial use, and work on Android and iOS with the pinned Flutter.

1. The generator of the client: a package, or a tool of this repository, inside §3.3.
2. The versions of Riverpod, go_router and dio, and whether the state uses generated code.
3. The packages of the secure store and of the plain store.
4. How the app learns its own version.
5. The font family: its name, source, licence and weights.
6. The colours and the type of the neutral theme.
7. Where the shared screens live, and how each app sets what differs.
8. How the ARB files are organised, and how the stage fails on a missing key.
9. How APP-1 to APP-5 are checked, and the list of their exceptions.
10. How a number keeps Western digits in Arabic.
11. The names of the build values, and the address that a debug build uses by itself.
12. The time limits of a request, and the pauses between the repeats of a `GET`.
13. How the stage `apk` reads the permissions of a built app.
14. The form of the tool for the live trial, and of the command for the pictures.

## 8. Risks

| Risk | Handling |
| --- | --- |
| A package brings a permission or speaks to another service | The stage `apk` compares the permissions, and AC-07-r names every package |
| The client and the server drift apart | The stage `apps` compares the client with the description, and the live trial runs against the real server |
| An interrupted refresh loses the session | New tokens are stored first, and the server repeats the last refresh for 60 seconds (D-082) |
| A screen looks wrong in Arabic and no test sees it | The pictures of AC-07-m, and APP-2 for every later screen |
| Nobody ran the apps on a phone | AC-07-q says so plainly, and the guide tells the owner how to try it |
| A later brand needs a change in every screen | APP-4: one theme |
| The plan is large for one session | The progress log, and steps that each leave a green stage |
