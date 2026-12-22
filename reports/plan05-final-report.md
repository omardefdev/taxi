# PLAN-05 — Final report

## 1. Summary

1. A rider or a driver proves a phone number with a code and gets a session on the device. Every later path can ask who is calling.
2. The module `Identity` has its data, its rules and nine operations. The module `Messaging` has the text of the code and a test provider.
3. Every path under `/api/v1` is protected without a line of its own, and an ended session is refused at once by every server.
4. The search for leaks found no code, no token and no key in a log line, an event or a table.
5. This report is part of the request, so it is older than the merge. AC-05-q and AC-05-r are marked for that reason.

## 2. What exists

| What | Count |
| --- | --- |
| Tables | 7 in the schema `identity`: `riders`, `drivers`, `verification_codes`, `devices`, `sessions`, `outbox_events`, `inbox_events`, beside the history of the migrations |
| Operations | `POST /auth/otp/request`, `/auth/otp/verify`, `/auth/token/refresh`, `/auth/sign-out`, `/rider/registration`. `GET` and `PATCH` of `/rider/profile` and `/driver/profile`. In `Development` also `/dev/sms` |
| Command | `Taxi.Host add-driver`, refused in `Production` |
| Error codes | 7 with `identity.`: `session_expired`, `consent_required`, `account_blocked` were in the conventions, `driver_not_registered`, `driver_exists`, `code_expired`, `code_wrong` are new |
| Settings | The 8 of F-01 section 9, with limits. An app receives `cfg.auth.phone_prefix` and `cfg.auth.otp_length` |
| Events | `identity.rider.registered.v1`, `identity.session.started.v1`, `identity.session.ended.v1` |
| Server tests | 516 under `ar-SA` and again under `en-US`: 86 unit, 325 integration, 105 architecture. Before: 357 |
| Decisions, questions | 16 (D-075 to D-090), 3 (Q-73 to Q-75) |

## 3. Acceptance criteria of PLAN-05

| ID | Result | Evidence |
| --- | --- | --- |
| AC-05-a | Pass, after a stop and a repair | Docker did not run, and the owner said to start it. The run on `main` was red by an unstable test and was repaired by a request of its own. Progress log, P-0 |
| AC-05-b | Pass | `36cc62f`. `git diff 36cc62f -- docs/plans docs/client docs/licensing` is empty |
| AC-05-c | Pass | `Every_way_to_write_a_number_is_the_same_number`, `Another_number_is_refused_and_no_sms_is_sent`, `PhoneNumberTests` |
| AC-05-d | Pass | `A_code_is_right_for_its_time_and_not_a_second_longer`, `After_the_last_wrong_attempt_the_right_code_is_refused_too`, `A_new_code_makes_the_previous_one_void`, `The_fourth_message_of_a_window_is_refused_until_the_first_one_leaves_it`, `Of_requests_at_the_same_moment_only_three_pass` |
| AC-05-e | Pass | `A_new_number_becomes_a_rider_who_is_active_after_the_registration`, `Before_the_registration_only_its_own_paths_are_open` |
| AC-05-f | Pass | `An_unknown_number_in_the_driver_app_gets_its_own_error_and_nothing_happens`, `A_driver_that_staff_created_signs_in`, `The_command_creates_a_driver_who_signs_in`, `The_command_refuses_and_says_why` |
| AC-05-g | Pass | `The_sms_is_in_the_language_of_the_request`, `The_language_of_a_rider_comes_back_on_another_device`, `A_driver_changes_the_language_and_nothing_else` |
| AC-05-h | Pass | `An_access_token_ends_after_its_lifetime_and_a_refresh_gives_a_new_one_without_a_code`, `An_old_refresh_token_ends_the_session`, `A_refresh_that_is_repeated_at_once_gives_the_same_tokens`, `Refreshes_at_the_same_moment_all_get_the_same_tokens` |
| AC-05-i | Pass | `A_refresh_token_works_only_with_its_device_and_its_app`, `A_rider_uses_two_devices_and_signs_out_of_one`, `A_second_device_of_a_driver_ends_the_first_session`, `A_driver_with_an_open_trip_keeps_the_first_device_until_the_trip_is_over` |
| AC-05-j | Pass | `A_session_that_one_server_ended_is_refused_by_every_other_one_at_once`, with two hosts on one database |
| AC-05-k | Pass | `Without_a_token_of_this_server_the_answer_is_the_same_401` for 7 kinds, `A_server_with_another_signing_key_refuses_the_token`, `A_path_of_one_app_does_not_exist_for_the_other`, `The_caller_is_the_account_the_kind_the_session_and_the_device` |
| AC-05-l | Pass | `LeakTests`, `An_access_token_says_who_and_until_when_and_nothing_of_the_person`. Section 6 |
| AC-05-m | Pass | `SmsTests`, with `The_page_with_the_messages_exists_only_in_development` and `Production_does_not_start_with_the_test_provider`. `Outside_development_the_server_does_not_start_without_a_key` |
| AC-05-n | Pass | `PublishedEventTests` |
| AC-05-o | Pass | Stage `server`: `SettingDeclarationTests`, `The_file_in_the_repository_is_what_the_server_describes`, `tools/db.py check`, ARCH-1 to ARCH-10 |
| AC-05-p | Pass | Checker 24 of 24, job `spec` |
| AC-05-q | Pass on the computer and in the second run. Last commit: on the page of the request | Section 4 |
| AC-05-r | After this commit | The merge is on the page of the request, the run on `main` on the page of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. Request and CI

- Request: <https://github.com/omardefdev/taxi/pull/5>
- First run, red in `server` by one test: <https://github.com/omardefdev/taxi/actions/runs/51178007644>. The cause was in the code, see section 5.
- Second run: <https://github.com/omardefdev/taxi/actions/runs/51179130661>

| Job | State in the second run | Time |
| --- | --- | --- |
| `spec` | Green | 4 s |
| `server` | Green, 516 tests under each culture | 238 s. After PLAN-04 it took 185 s |
| `apps` | Green | 67 s |
| `secrets` | Green | 6 s |
| `apk` | Skipped, it runs on `main` only | |

| Time of the stage `server` on this computer | |
| --- | --- |
| Before this plan, from the prompt | 59 s |
| Before this plan, measured at the start of this work | 82 s, 357 tests under each culture |
| After this plan | 54 s, 516 tests under each culture |

`python tools/ci.py all` ended with exit code 0 after 68 s: `spec` 0 s, `server` 54 s, `apps` 13 s. The first attempt was red by the databases of the tests, see the end of section 5.

## 5. Choices of PLAN-05 section 7, and where section 3 was left

1. HMAC-SHA256 for the access token. One key in `Identity:SigningKeys:Current`, a second one in `Previous`, and from each a key of its own per use (D-076, D-077).
2. The code: HMAC-SHA256 with the key and the identifier of the row. The refresh token: SHA-256 (D-078, D-081).
3. The device identifier is the field `deviceId` of the body (D-083).
4. A refresh can be repeated for 60 seconds, from the same device (D-082).
5. Every request reads its session once from the database, so there is nothing to spread (D-084).
6. Four new codes, with texts in both languages (D-086).
7. An app receives the prefix and the length of the code. The limits are in the settings file (D-087).
8. The provider keeps 50 messages. The page shows time, number, kind and text (D-088).
9. The wait for a new code is 0 seconds while the window has room (D-089).

Section 3 was not left. In three points it goes further, or fills a gap:

- An ended session is refused at once by every server, and not within 30 seconds.
- When a driver has two sessions because of an open trip, the older one ends at its next refresh after the trip (D-085).
- A used refresh token from another device ends the session even within the 60 seconds.

Conflicts between the inputs: D-006 puts the counters of the codes into Redis, and PLAN-05 section 3.3 puts them into PostgreSQL. PLAN-05 won, and D-079 records it.

Two faults were found on the way and repaired:

- CI on Linux showed that two development servers that start together could each create a signing key. One server at a time does it now, and `Servers_that_start_at_the_same_moment_use_one_key` tries it 20 times.
- Two test databases could be prepared at the same moment and then one failed, because the script changes a role that they share. They are now prepared one after the other. Six repeated runs, three at a time, are clean.

## 6. The search for leaks

After a full sign-in with a wrong attempt, a refresh, a repeated refresh, a refresh from a wrong device and a sign-out, once as a rider and once as a driver, the test searches:

| Where | For what | Found |
| --- | --- | --- |
| Every log line of every level | The code, both access tokens and their signatures, both refresh tokens, also as hex and base64, the signing key, the phone number, the name | Nothing |
| Every row of every table of `identity` | The code, the tokens in every form, the signing key | Nothing |
| The same rows | The phone number | Only in the table of the account and in `verification_codes` |
| Every stored event | The phone number, the name | Nothing |

The test was seen to fail with a log line that holds the code. The other comparisons with files that this plan extended were seen to fail too: settings, limits, error codes, the text of the SMS, the description of the interface. The list is in the progress log.

## 7. For the later plans

The guide, [docs/dev/README.md](../docs/dev/README.md), has the first sign-in and the signing key in section 6, and in section 7 how a path is given to riders or drivers.

| Plan | What it must know |
| --- | --- |
| PLAN-06 | Staff get tables of their own beside `riders` and `drivers`. `AccountKind`, `sessions` and `devices` can take a third kind. The rules of the paths speak only of `/api/v1`, so the pages of the panel need their own check |
| PLAN-07 | The app keeps both tokens and a `deviceId` that it creates once. On `identity.session_expired` it refreshes once, and then shows the sign-in. Refreshes at the same moment are allowed. `accountState` says which screen follows |
| PLAN-08 | Only `/api/v1` is checked. A hub asks `ICallerCheck` itself. `identity.session.ended.v1` says which connection to close |
| PLAN-13 | The test environment needs a signing key, and a way to read a code: Q-73, Q-74 |
| PLAN-16 | It implements `IOpenTrips` of `Taxi.Shared`. Until then the answer is "no" |
| PLAN-33, PLAN-34 | They change the state of the account first and then call `Sessions.EndAllAsync` in the same transaction |
| PLAN-37 | It adds a real `ISmsProvider`. Until then the host does not start in `Production` |
| PLAN-39 | The gate is `CallerCheck`, with `LiveCaller.IsRegistering` and `.OpenWhileRegistering()`. The acceptance of the documents joins it there |
| PLAN-40 | Old codes, ended sessions and devices are not removed yet. Q-38 decides how long they stay |

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-06 | Yes | Q-39 |
| PLAN-07 | Yes | Q-14, Q-15, Q-43 |
| PLAN-08 | Yes | None in the register |
| PLAN-10 | Yes | None in the register |
| PLAN-11 | Yes | Q-01 |

Q-34 and Q-35 are still open. This plan uses their defaults.

## 8. Timing

- Start 2026-12-23 00:05, request opened 00:45, Damascus time.
- Waiting for the owner: about 2 minutes, for the word about Docker. The repair of `main` took until about 00:26, and the code was written meanwhile.
- CI minutes: 9.6 in the first two runs, or 16 when every job is rounded up to a minute. The runs of the last commit and of `main` come after this report.
