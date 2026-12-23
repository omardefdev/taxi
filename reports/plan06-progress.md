# PLAN-06 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 01:52, Damascus time |
| Branch | `plan-06-staff`, from `19b1007` |
| Input commit (AC-06-b) | `db9a39f` |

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
| P-14 | The report is in the request. The merge follows the last checks |

## P-0 Preflight (AC-06-a)

- Item 3: no branch `owner-decisions-before-plan-06`, here or on the host. The plan builds on the default of `Q-39`.
- Item 4: `main` equals `origin/main` at `19b1007`, and `git status` showed only the two input files.
- Item 5: the run of `19b1007` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51181145606>.
- Item 6: Docker runs, and the pinned image is there.
- Item 7: the three stages of `tools/ci.py all`, started at the same time, all with exit code 0: `spec` 1 s, `server` 66 s with 516 tests under each culture, `apps` 17 s.

## P-6 item 1, looked up before the design

ASP.NET Core Identity 10.0.16, read from the assemblies of the installed framework:

- `UserManager.AccessFailedAsync` and `IsLockedOutAsync` read `DateTimeOffset.UtcNow`, and take no `TimeProvider`. So the lock is code of this system.
- `AuthenticatorTokenProvider.ValidateAsync` reads `DateTimeOffset.UtcNow` too, and its arithmetic is internal. The code of the second step is none of the limits that PLAN-06 section 3.3 puts under `TimeProvider`, so the provider is used as it is.
- The stores of the library keep the secret of the second step and the recovery codes as plain text in a table of tokens. So the store is code of this system, and it encrypts both.

## Checks that were seen to fail

Each in a scratch copy outside the repository, with one violation at a time.

| Check | Violation | Result |
| --- | --- | --- |
| `PermissionTests`, AC-06-c | `perm.admin.chart.view` renamed in `04-roles-permissions.md` | Failed, and named both spellings |
| `RoleTests`, AC-06-c | A mark more in the table of `04-roles-permissions.md` | Failed, and named the permission |
| `AuditLogTests`, AC-06-k | The migration of the log without its trigger | Failed: the update went through |
| ARCH-11 | A page `/admin/new-page` without a permission | Failed: `/admin/new-page names no permission` |
| ARCH-12 | The same page with `[Route]` instead of a method | Failed: `/admin/new-page names no method` |
| ARCH-12 | `[IgnoreAntiforgeryToken]` on the language switch | Failed: `/admin/language switches the check of the token off` |
| `PanelBaseTests`, AC-06-n | The text `SignOut` removed from the English file | Failed, and named the text |
| `StaffLeakTests`, AC-06-l | The address of the page in the line of the request, in place of its template | Failed: `first link is in the log` |
| `StaffLeakTests`, AC-06-l | The recovery codes as values of the audit entry | Failed: `recovery code 0 is in support.audit_entries` |

## P-13 The pipeline on this computer

- The three stages, started at the same time, all with exit code 0: `spec` 1 s, `server` 104 s with 677 tests under each culture, `apps` 17 s. Before this plan the stage `server` took 54 s after PLAN-05, and 66 s at the start of this work, with 516 tests.
- Two runs before it were red: three tests of a server without the key of the panel, and then two tests because the test database had no connection left. Both causes are repaired, see the final report.
