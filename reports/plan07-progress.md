# PLAN-07 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 10:44, Damascus time |
| Branch | `plan-07-flutter-base`, from `1f085ea` |
| Input commit (AC-07-b) | `c89a8e6` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 | Done |
| P-4 | Done |
| P-5 | Done |
| P-6 | Done |
| P-7 | Done |
| P-8 | Done |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Done |
| P-15 | The request is merged. The job `apk` on `main` needed a second request, below |

## P-0 Preflight (AC-07-a)

- Item 3: no branch `owner-decisions-before-plan-07`, here or on the host. The plan builds on the defaults of `Q-14`, `Q-15` and `Q-43`.
- Item 4: `main` equals `origin/main` at `1f085ea`, and `git status` showed only the two input files.
- Item 5: the run of `1f085ea` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51208375051>.
- Item 6: Docker 29.9.3 runs, the pinned image `postgis/postgis:18-3.7` is there with its digest, and `flutter --version` shows the pinned 3.50.3 with Dart 3.14.3.
- Item 6, `flutter devices`: Windows, Chrome and Edge. No phone and no running emulator. `flutter emulators` lists one that the owner made before, `Medium_Phone`, with Android 17.
- Item 7: `python tools/ci.py all` passed: `spec` 0 s, `server` 109 s with 677 tests under each culture, `apps` 49 s after a long pause of the computer. PLAN-06 measured 17 s for `apps`.

## P-2 Packages (AC-07-r)

Read on pub.dev on 2026-12-23. The table is in the final report. What was looked up before the choice:

- The pinned Flutter marks `package:flutter/material.dart` as deprecated: Material has moved to `material_ui`, from the same publisher `flutter.dev`. The templates of this Flutter use it. So the components come from `material_ui`, and `flutter_riverpod` and `go_router` need it too.
- `flutter_secure_storage` 11 wants Android 7.0 or later. `resetOnError` is on by default: what cannot be decrypted is removed, which is the "empty store" of PLAN-07 section 3.4.
- `shared_preferences` has a newer interface, `SharedPreferencesAsync`, without a cache of its own. A second isolate, as in PLAN-09, reads the same values.

## P-3 The generator (PLAN-07 section 7, item 1)

`swagger_parser` 2.5.0 was tried in a scratch folder on `api/openapi.v1.json`, with its client for dio. It made 52 files with 2000 lines. The analysis of the workspace found 445 issues in them, 51 of them against `always_use_package_imports` and 6 against the strict modes. It has no way to say which operation needs a session. So the client comes from a tool of this repository, `tools/client.py`, with Python and the formatter of Dart.

## P-4 to P-6 The base, the session, the settings

- The three parts need each other, so they were written together. `packages/core` has 86 tests. All of them run with a clock of their own, against the server that the test plays (`package:taxi_core/testing.dart`) below dio.
- A `GET` is repeated after 0.5 s and 1.5 s. The refresh inside of it is a `POST`, so a refresh without an answer is not repeated.
- The refresh first reads the store again: a service in the background (PLAN-09) may have refreshed the same session, and an old refresh token ends the session (D-082).
- The words of the played refusals are compared with the C# sources of the server.

## P-7 and P-8 Theme, texts, components, screens

- The font is IBM Plex Sans Arabic 1.005, regular and semi-bold, from `github.com/IBM/plex` at `73100777`, with its licence OFL-1.1. The hashes of the files equal those of the repository. The licence is in the list of licences of both apps.
- `flutter gen-l10n` writes the class of the texts. `tools/texts.py` runs it and compares, like `tools/client.py`.
- The code is shown as filled cells. The text field above them is not painted, because Flutter shows the last typed character of a hidden text for a moment.
- The tests found one defect of my own: after the registration the home greeted without the name, because it showed the profile that was read before. Repaired.
- Every screen in every state is tested in both languages at 130 percent on 360 by 640: no text is cut, and the size, the name and the contrast of what is touched follow the guidelines of Android.

## P-9 Pictures (AC-07-m)

- `python tools/pictures.py` writes 60 pictures, 32 of the rider app and 28 of the driver app, into `build/pictures/100`. With `130` it writes them with larger texts.
- I looked at all of them, at 100 and at 130 percent. No text was cut, and no digit and no direction was wrong. Repaired:
  1. The home offered the help twice after an unexpected failure. Now once, with a test.
  2. The arrow of «الخروج» pointed into the door in Arabic. Icons that point somewhere now turn (`TurningIcon`).
  3. The trace number was black inside a red notice, and its label pulled it apart. Now it has the colour of the notice and a line of its own.
  4. The time until a new code stood only on a button that cannot be pressed, in pale letters. Now it stands in the notice.
  5. "The session has ended" and "The code has ended" were one long title each. Now a title and a sentence.
  6. The name of the app and the language did not stand in line with the content.

## P-10 Android (AC-07-o)

- `tools/apk_check.py` reads the debug APK with `aapt2` of the Android SDK, and the merged manifest of the release that Gradle writes in the same build. A whole release build is not needed for that. It compares the permissions with `apps/permissions.json`, and checks `minSdk`, the names in both languages, the backup, TLS and debugging.
- The names must equal the ones that the app shows by itself, so a new name after `Q-43` cannot be changed in one place only.
- Both apps hold two permissions: the network, and one that `androidx.core` declares for the app itself. Nobody is asked for either.
- `android:usesCleartextTraffic` alone does not bind Dart, which has its own network code. `ServerAddress` refuses an address without TLS in every build that is not a debug build, with tests.
- `python tools/ci.py apk` passed in 144 s, and in 134 s in the scratch copy. The very first build of the rider app with the new packages took 467 s.

## P-11 Search for leaks (AC-07-n)

- `testLeaks` goes through every screen in every state and through a whole session of each app: 18 tests in the rider app, 16 in the driver app. It collects `debugPrint` and `print`. It searches the log and both stores for the number in both forms and with Arabic digits, the code, the name, the device identifier and every token.
- Every other test of an app searches at its end too.

## P-12 Trials (AC-07-p, AC-07-q)

`python tools/live_trial.py` passed in 45 s, with a database, keys and a port of its own:

```text
rider: a code was sent. It ends in 120 s, and a new one may follow in 0 s
rider: a wrong code: identity.code_wrong, "الرمز غير صحيح", 4 attempts left
rider: the right code opened a session, and the registration is open
rider: the registration is done, and the profile has the name
rider: the account has the chosen language
rider: an old access token was refreshed without a word to the person
rider: signed out, and the server takes neither of the last tokens
rider: 19 lines of the log, and no secret in them
driver: a code was sent. It ends in 120 s, and a new one may follow in 0 s
driver: the code opened a session, and the profile has the name
driver: an old access token was refreshed without a word to the person
driver: signed out, and the server takes neither of the last tokens
driver: 14 lines of the log, and no secret in them
driver: an unknown number: identity.driver_not_registered, "الرقم غير مسجّل"
driver: 1 lines of the log, and no secret in them
```

The device. `flutter devices` showed no phone and no running emulator. The owner had made the emulator `Medium_Phone` before, so I started it without a window and with `-read-only`: nothing was created, nothing was installed on the computer, and the emulator is as it was. It has Android 17 with pages of 16 KB. The debug builds of both apps ran on it against `python tools/live_trial.py serve`:

- Rider: first screen in Arabic on an English phone, sign-in, wrong code, ended code, registration, continued after the app was closed in the middle of it, home, home after a restart, English, airplane mode and back, sign-out.
- Driver: unknown number, sign-in, home, sign-out.
- Android holds the network permission and no backup flag for both. No crash.
- The apps wrote no number, no code, no name and no token into the log of the phone, and none is readable in their files. The number and the code are in that log only where `adbd` repeats the commands with which I typed them.
- No defect was found. Nobody has tried a real phone, an older Android or a release build.

## P-13 Documents (AC-07-s)

- Decisions `D-114` to `D-132`, all `Proposed (PLAN-07)`. The pending decisions are section 11 now.
- Questions `Q-82` (authority, before PLAN-45), `Q-83` (team, before PLAN-13) and `Q-84` (team, before PLAN-41). `Q-14`, `Q-15` and `Q-43` stay open.
- Glossary and conventions have additions only: the words of the app screens, and section 15 about the two apps.
- The guide has the map of the packages, APP-1 to APP-5, how to start an app on an emulator and on a phone, how to add a screen, a text, a call, a setting and a permission, and the messages of the new checks.
- The text key `offline` is `noConnection` now, because the glossary has `Offline` as a state of the driver. The words on the screen are the same. After it the tests of all four members passed again (core 87, ui 51, rider 59, driver 49), and the analysis found nothing.
- That `--urls` on the command line wins over the address of the settings was tried with the real server, because the guide says so for a phone in the same network. The way over the network itself was not tried with a phone.
- `python tools/spec_check.py`: 24 of 24.

## P-14 Pipeline on this computer (AC-07-t)

The stages of `python tools/ci.py all`, with `server` beside the other two, and then `apk`. All ended with exit code 0.

| Stage | Time | Before this plan |
| --- | --- | --- |
| `spec` | 1 s, 24 of 24 | 0 s |
| `server` | 134 s, 677 tests under each culture | 109 s, the same tests |
| `apps` | 48 s beside `server`, 54 s alone | 17 s in PLAN-06 |
| `apk` | 117 s, both apps and their check | Without a check |

The longer time of `apps` comes from its tests: 246 in the four members with screens or a core, where there were 5, and 25 of the tools.

The first run of the request, <https://github.com/omardefdev/taxi/actions/runs/51294449264>: `spec`, `server` (677 tests under each culture) and `secrets` green, `apps` red. The client, the class of the texts, the rules and the analysis were right on Linux, and so were the tests of `core`, `ui` and the driver app. Two of the 59 tests of the rider app failed: the contrast on the screen `registration-refused`, in both languages.

- **Cause:** a mistake of the check and not of the screen. The guideline of Flutter takes the most frequent dark pixel around a text. The letters of the word «الاسم» are one pixel thin, so they have 39 pixels of their own colour against 29 of one soft edge, and Linux draws them a little differently. The colour itself has a contrast of 6.14, and 4.5 is needed.
- **Seen on Windows too:** with four other sizes of the letters beside 130 percent, 4 of 160 screens failed the old way, among them the two of Linux.
- **Repair:** the same guideline with the same limits looks at letters of three times the size, and the test also fails when a part of the screen is not in the picture. At five sizes all 160 screens passed. With a pale text colour in a scratch copy all 28 screens of the driver app failed, as they must.

The second run, <https://github.com/omardefdev/taxi/actions/runs/51296842994>, is green in `spec`, `server`, `apps` and `secrets`.

## P-15 The merge, and the second request (AC-07-u)

- The checks of `432e2be` were green, <https://github.com/omardefdev/taxi/actions/runs/51298700415>, and the request was merged as `d94794b` with a merge commit.
- The run on `main`, <https://github.com/omardefdev/taxi/actions/runs/51304047859>: `spec`, `server`, `apps` and `secrets` green, `apk` red with `No space left on device` during the second app. The first app was built.
- **Cause:** `shared_preferences` brings `jni`, which compiles native code. A build leaves about 2 GB, and the machine installs CMake too. Before this plan the apps had no native code of their own, and the space was enough.
- **Repair:** the job `apk` first removes CodeQL, .NET, Swift and Haskell from its own machine, which is thrown away after the job. Nothing of the build, of a check or of the owner's computer changed.
- Tried by hand on the branch `plan-07-apk-space` before the merge: <https://github.com/omardefdev/taxi/actions/runs/51306486105>. All five jobs green, 11 GB free before the step and 26 GB after it, and `apk_check.py` found both apps right on Linux too.

## Checks that were seen to fail

Each in a scratch copy outside the repository, with one violation at a time.

| Check | Violation | Result |
| --- | --- | --- |
| APP-1 | `apps/rider` names `taxi_driver` | Failed: `apps/rider may not name the package taxi_driver` |
| APP-1 | `packages/ui` names `dio` | Failed: `packages/ui may not name the package dio` |
| Client, AC-07-d | A new property in `CodeSent` of the description | Failed, and named the command `python tools/client.py write` |
| APP-5 | `print(signedIn.tokens.accessToken)` in the session | Failed, and named the file and the line |
| Settings, AC-07-h | Another default of `cfg.app.config_refresh_min` in `06-settings.md` | Failed: `the values inside the app are the defaults of the specification` |
| Codes of the errors | `identity.code_wrong` renamed in the table of the conventions | Failed: `every code of the apps is in the table of the conventions` |
| Words of the played server | Another title in `IdentityErrors.cs` | Failed: `the played server says the words of the real one` |
| APP-2 | `EdgeInsets.only(left: …)` in the notice | Failed, and named the file and the line |
| APP-3 | «متابعة» as a literal in the first screen | Failed, and named the text |
| APP-3, AC-07-i | `signOut` removed from `texts_en.arb` | Failed: `texts_en.arb: the text signOut is missing` |
| APP-4 | A `TextStyle` in the first screen | Failed: `TextStyle belongs into packages/ui/lib/src/theme/` |
| Class of the texts | Another word in `texts_ar.arb` without `texts.py write` | Failed, and named the command |
| Permissions, AC-07-o | `ACCESS_FINE_LOCATION` in the manifest of the driver app | Stage `apk` failed, and named the permission for the APK and for the release |
| Leaks, AC-07-n | The refresh token is printed when the session opens | 7 of 18 tests of the rider app failed: `In the log of the phone` |
| Leaks, AC-07-n | The access token goes to the plain store | 6 of 16 tests of the driver app failed: `In the plain store` |
| Contrast, after its repair | The text colour `#8A8A8A` in the theme | 28 of 28 screens of the driver app failed: `at least 4.5 but found 3.28` |
