# PLAN-06 — Final report

## 1. Summary

1. A staff member sets up a password and an authenticator app through a link, and signs in to the panel with both. The first administrator comes from the command `add-staff`.
2. Five roles with the permissions of the specification exist in a new database. Every page and every action names its permission, and the server checks it at each request.
3. The audit log receives every kind of entry of PLAN-06 section 3.7, in the same transaction as the change. The database refuses to change an entry.
4. The search for leaks found no password, no secret, no code, no link and no cookie in a log line, an event, an audit entry or a table.
5. This report is part of the request, so it is older than the merge. AC-06-r and AC-06-s are marked for that reason.

## 2. What exists

| What | Count |
| --- | --- |
| Tables | 6 new in `identity`: `staff_accounts`, `staff_credentials`, `staff_roles`, `staff_account_roles`, `staff_sessions`, `panel_keys`. The first one of `support`: `audit_entries`, beside its outbox and inbox |
| Pages | The five of PLAN-06 section 3.5: `/admin/sign-in`, `/admin/setup/{token}`, `/admin/sign-out`, `/admin/access-denied`, `/admin`. Beside them the language switch `POST /admin/language`, the style file and the page of a failure |
| Permissions, roles | 60 permissions as constants, 5 initial roles |
| Command | `Taxi.Host add-staff`, in every environment |
| Error codes | 9 new: 8 with `identity.`, and `common.form_expired` |
| Settings | `cfg.auth.staff_lockout_attempts`, `cfg.auth.staff_lockout_min`, `cfg.auth.staff_idle_min`, with limits. No app receives them |
| Events | `identity.audit.recorded.v1` and `admin.audit.recorded.v1`, for the audit log only |
| Audit entries | 17 kinds |
| Server tests | 677 under `ar-SA` and again under `en-US`: 99 unit, 473 integration, 105 architecture. Before: 516 |
| Decisions, questions | 23 (D-091 to D-113), 6 (Q-76 to Q-81) |

## 3. Acceptance criteria of PLAN-06

| ID | Result | Evidence |
| --- | --- | --- |
| AC-06-a | Pass | Progress log, P-0 |
| AC-06-b | Pass | `db9a39f`. `git diff db9a39f -- docs/plans docs/reference docs/client docs/licensing` is empty |
| AC-06-c | Pass | `PermissionTests`, `A_new_database_has_the_five_roles_with_exactly_the_marks_of_the_specification`, `A_changed_role_survives_the_next_start`, `The_administrator_holds_every_permission_and_the_role_refuses_a_change` |
| AC-06-d | Pass | `Nobody_changes_the_own_roles_or_ends_the_own_access`, `The_last_administrator_who_can_sign_in_stays_one`, `A_role_that_staff_hold_cannot_be_deleted`, `An_auditor_takes_only_permissions_that_change_nothing`, `An_account_is_disabled_and_enabled_and_never_deleted` |
| AC-06-e | Pass | `SetupTests` on the services, `SetupPageTests` on the pages |
| AC-06-f | Pass | `SignInTests` on the services, `SignInPageTests` on the pages. The five wrong sign-ins give the same page, byte for byte |
| AC-06-g | Pass | `A_session_stays_open_with_a_request_every_29_minutes_and_ends_after_31_without_one`, `It_ends_at_the_next_request_after_a_change_of_the_account`, `A_copy_of_the_cookie_of_a_signed_out_session_opens_nothing`, `Every_cookie_is_closed_to_scripts_travels_only_over_TLS_and_only_to_the_panel` |
| AC-06-h | Pass | `A_role_opens_the_pages_of_its_permissions_and_no_other`, `A_refused_request_changes_nothing_and_leaves_an_entry`, `A_removed_permission_is_missing_at_the_next_request_without_a_new_sign_in`, `A_request_without_a_session_is_sent_to_the_sign_in_and_leaves_no_entry` |
| AC-06-i | Pass | `ARCH_11_…`, two tests `ARCH_12_…`, `The_rules_find_every_violation_of_the_sample`. The violations tried are in the progress log |
| AC-06-j | Pass | `Every_kind_of_entry_is_written_with_its_author_its_fields_and_the_time_of_the_change`, `A_change_whose_record_cannot_be_stored_is_not_saved`, `The_log_is_read_by_actor_and_day_and_the_newest_entry_is_first`, `A_reader_without_the_permission_gets_nothing` |
| AC-06-k | Pass | `The_database_refuses_an_update_a_deletion_and_an_emptying_also_from_the_application`, and `AuditEntryTests` for the reset and the unknown name |
| AC-06-l | Pass | `StaffLeakTests`. Section 6 |
| AC-06-m | Pass | `PanelKeyTests`, `Every_server_reads_the_cookie_and_an_open_session_survives_a_change_of_each_key`, `The_second_step_and_a_recovery_code_survive_a_change_of_each_key` |
| AC-06-n | Pass | `PanelBaseTests`, `SetupPageTests`, `SignInPageTests`, and a sign-in in a real browser, section 4 |
| AC-06-o | Pass | `AddStaffTests`, as a process of its own |
| AC-06-p | Pass | Stage `server`: `SettingDeclarationTests`, `tools/db.py check`, `No_page_is_in_the_description_of_the_interface`, ARCH-1 to ARCH-12 |
| AC-06-q | Pass | Checker 24 of 24, job `spec` |
| AC-06-r | Pass on the computer and in the first run. Last commit: on the page of the request | Section 4. The job `secrets` reads the history |
| AC-06-s | After this commit | The merge is on the page of the request, the run on `main` on the page of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. Request, CI and the trial in a browser

- Request: <https://github.com/omardefdev/taxi/pull/6>
- First run, green: <https://github.com/omardefdev/taxi/actions/runs/51205496018>. The run of the commit with this report is on the page of the request.

| Job | State in the first run | Time |
| --- | --- | --- |
| `spec` | Green | 6 s |
| `server` | Green, 677 tests under each culture | 488 s. After PLAN-05 it took 238 s |
| `apps` | Green | 59 s |
| `secrets` | Green | 6 s |
| `apk` | Skipped, it runs on `main` only | |

| Time of the stage `server` on this computer | |
| --- | --- |
| Before this plan, from the prompt | 54 s |
| Before this plan, measured at the start of this work | 66 s, 516 tests under each culture |
| After this plan | 104 s, 677 tests under each culture |

The three stages of `python tools/ci.py`, started at the same time, all ended with exit code 0: `spec` 1 s, `server` 104 s, `apps` 17 s. The job in CI takes twice as long as before. No single test is the reason: the new classes start servers of their own, and every sign-in computes the real hash of a password. The limit of the job is 20 minutes.

**A real browser.** With a server in `Development` and a database of its own, `add-staff` printed the link. The setup, a wrong and a right password, the code of an authenticator, the switch to English and the sign-out worked in the browser of the desktop app, on a wide screen and in the width of a phone. The codes came from a script and not from a phone: **nobody has scanned the QR picture with a phone yet.** A test compares the picture with what the QR library draws for the right address.

## 5. Choices of PLAN-06 section 7, and where section 3 was left

1. An own store puts accounts, credentials and roles into the tables of this system (D-091, D-092).
2. The library does the hash, the code of the app and the recovery codes. The lock, the store and the check of a new password are own code, because the library reads the clock of the computer and would keep secrets as plain text (D-094).
3. The lock reads its settings at each failure, the idle time at each request (D-095).
4. The 10,000 most frequent passwords of 12 characters or more, from SecLists, MIT, 140 KB (D-097).
5. The secret as a QR picture inside the page, and as text (D-098, D-099).
6. The key ring is in `identity.panel_keys`, encrypted with a key of the configuration. A change has three steps, and nobody has to sign in again (D-100).
7. A session is a row. Every request reads it with the account and the roles (D-101).
8. MVC with compiled views, one layout, two resx files without a fallback (D-103, D-104).
9. `<module>.audit.recorded.v1`, one ordering key per record. A trigger refuses every change (D-108, D-109).
10. `taxi-panel`, path `/admin`, `SameSite=Strict` (D-102).
11. The account decides about the language, then a cookie, then Arabic (D-105).
12. `add-staff` prints the path, and in `Development` the whole address (D-112).

Section 3 was not left. In these points it goes further, or fills a gap:

- Nobody resets the own sign-in, and nobody changes a role that they hold, except an administrator. Otherwise somebody could widen the own rights.
- A request without the token against forged requests leaves no audit entry, because it does not come from the staff member whose cookie it carries.
- Attempts during a lock do not make it longer, so a stranger cannot keep an account locked.
- The chosen language is a change of the account, so it leaves an entry.
- ARCH-4 did not have to change.

Conflicts between the inputs: BUILD-PLAN names policies for the pages. PLAN-06 asks for a closed default, so the check is one step of the host with a mark on each page (D-106).

Three faults were found on the way and repaired:

- Two older tests start the server as a process and gave no key of the panel. They give both keys now.
- The tests of all classes together needed more connections than the test database has. Their pools close idle connections now, and the limit is 600. The highest number seen in two full runs is 363.
- The key to type broke into two lines on the setup page. It has a line of its own now.

## 6. The search for leaks

`StaffLeakTests` goes through a whole life: the command, the setup with mistakes, sign-ins with a wrong password and a wrong code, a password typed as a user name, a refused page, a failure, a recovery code, both resets, a second setup and the sign-out.

| Where | For what | Found |
| --- | --- | --- |
| Every log line at the finest level, and the output of the command without its one line with the link | Passwords, also the wrong ones. The secret of the second step, the setup links and the keys, each as text, hex and base64. Recovery codes. The codes of the app. The three cookies | Nothing |
| Every row of every table of every module, with all events and audit entries | The same | Nothing. The database has only hashes and encrypted values |

It was seen to fail twice: with the address of the page in the line of the request, and with the recovery codes in the audit entry. The other checks that were seen to fail are in the progress log.

## 7. For the later plans

The guide, [docs/dev/README.md](../docs/dev/README.md), has the first sign-in and the keys in section 6, and in section 7 a page, a permission and an audit entry.

| Plan | What it must know |
| --- | --- |
| PLAN-13 | The server needs `Identity:PanelKeys:Current` and does not start without it. Behind the reverse proxy it must learn the real network address, or every entry shows the address of the proxy. The proxy speaks TLS to the browser, limits the attempts at `/admin/sign-in` and `/admin/setup` per address, and keeps the address of a setup link out of its log |
| PLAN-25 | A page that asks by itself keeps a session open for ever: Q-76 |
| PLAN-31 | It replaces `Views/_Layout.cshtml`, `panel.css` and `Home.cshtml` in `Api/Panel/`. The texts, the headers and the check stay. The rule of the headers allows only files of the server, so a style or script library comes from there |
| PLAN-33, PLAN-34 | A page has `[NeedsPermission]`, the service calls `actor.Require` and `IAuditLog.Record`. PLAN-34 calls `IStaffAccounts`, `IStaffRoles` and `IAuditReader`, which exist with all their rules. Phone numbers in entries are marked, and the page masks them |
| PLAN-41 | Q-78 and Q-80 |

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-07 | Yes | Q-14, Q-15, Q-43 |
| PLAN-08 | Yes | None in the register |
| PLAN-09 | Yes | Q-45 |
| PLAN-10 | Yes | None in the register |
| PLAN-11 | Yes | Q-01 |

Q-39 is still open. This plan uses its default: an authenticator app, 5 attempts, 15 minutes, 30 minutes without a request.

## 8. Timing

- Start 2026-12-23 01:52, request opened 03:11, Damascus time. The merge and its time are on the page of the request.
- Waiting for the owner: none.
- CI minutes: 9.3 in the first run, or 12 when every job is rounded up to a minute. The runs of the last commit and of `main` come after this report.
