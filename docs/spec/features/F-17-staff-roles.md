# F-17 — Staff roles and permissions

| Field | Value |
| --- | --- |
| ID | F-17 |
| Arabic name | أدوار الموظفين وصلاحياتهم |
| Release | 1 |
| Surfaces | A |
| Modules | Identity, Admin |
| Plans | 06, 34 |
| Parity basis | Row 17 of the parity matrix in BUILD-PLAN |
| Status | Proposed |

## 1. Summary

The administrator creates staff accounts, gives them roles, and decides what each role may do. The server checks the permission on every page and every action.

## 2. Actors and preconditions

- `SystemAdmin` with `perm.identity.staff.manage` and `perm.identity.role.manage`.
- The first administrator account is created when the system is installed.

## 3. Main flow

1. The administrator creates an account with a name, a user name and one or more roles. The panel shows a setup link once, and the administrator hands it over.
2. The staff member opens the link, sets a password and sets up the second step of the sign-in.
3. The staff member signs in with the password and the second step.
4. The panel shows only the areas that the roles allow.
5. The administrator changes roles or creates a new role from the permission list.

## 4. Alternate and failure flows

- Wrong password: a general message that does not say whether the account exists. After `cfg.auth.staff_lockout_attempts` the account is locked for `cfg.auth.staff_lockout_min`.
- The second device is lost: the administrator resets the second step, and the staff member sets it up again.
- No action for `cfg.auth.staff_idle_min`: the session ends.
- The setup link was used or is older than 72 hours: it does not open, and the administrator creates a new one. The system sends no e-mail, because BUILD-PLAN has no mail service.
- A page without the permission: the panel shows "access denied" and writes the attempt to the security log.

## 5. Business rules

- **BR-1** — The five initial roles and their permissions are in [04-roles-permissions.md](../04-roles-permissions.md).
- **BR-2** — Every staff account uses two-step verification. [proposed] The second step is an authenticator app with a 6-digit code, and 10 recovery codes.
- **BR-3** — An account is locked after repeated failed attempts.
- **BR-4** — The permission is checked on the server for every page and every action, and not only by hiding a button.
- **BR-5** [proposed] — A changed role takes effect at the next request of its members.
- **BR-6** [proposed] — Nobody edits their own roles, and the last active `SystemAdmin` cannot be disabled.
- **BR-7** [proposed] — A password has at least 12 characters and is not in the list of common passwords.
- **BR-8** — Creating or changing an account or a role is written to the audit log.
- **BR-9** [proposed] — A staff account is disabled and never deleted, so the audit log keeps its owner.

## 6. Data

- `StaffUser`: account, role, status. `Role`: name, permissions.
- `AuditLog`: user, action, entity, value before and after, time.

## 7. Interfaces

- `/admin/sign-in`, `/admin/staff`, `/admin/roles`

## 8. Permissions

- `perm.identity.staff.view`, `perm.identity.staff.manage`, `perm.identity.role.manage`

## 9. Settings

- `cfg.auth.staff_lockout_attempts`, `cfg.auth.staff_lockout_min`, `cfg.auth.staff_idle_min`

## 10. Acceptance criteria

- **F-17/AC-1** — Given a new account with the role `Accountant`, when its owner signs in with both steps, then the panel shows the cash area and no staff area.
- **F-17/AC-2** — Given a correct password and a wrong code of the second step, when the staff member signs in, then the sign-in is refused.
- **F-17/AC-3** — Given 5 wrong passwords in a row, when the correct one is entered within 15 minutes, then the sign-in is refused.
- **F-17/AC-4** — Given a customer-service member, when they send the request that publishes a fare rule, then it is refused and no version is published.
- **F-17/AC-5** — Given a signed-in supervisor, when the administrator removes `perm.trips.trip.cancel` from the role, then the next cancellation of this supervisor is refused without a new sign-in.
- **F-17/AC-6** — Given one active administrator, when they try to disable their own account, then it is refused.
- **F-17/AC-7** — Given a session without any action for 31 minutes, when the staff member opens a page, then the panel asks for a new sign-in.
- **F-17/AC-8** — Given a role that was changed, when an auditor opens the audit log, then it shows who changed it, when, and the permissions before and after.

## 11. Out of scope

- Sign-in through an external identity provider.
- Permissions per region or per group of drivers.

## 12. Open questions

- `Q-39` confirms the second step, the lock and the session time.
