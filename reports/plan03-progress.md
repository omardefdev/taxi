# PLAN-03 — Progress log

| Field | Value |
| --- | --- |
| Start | 2026-12-22T20:10+03:00 |
| Python command | `python3` |
| Branch | `plan-03-repo` |
| Input commit (P-1) | `9ce7ff6` |
| Question to the owner | Sent at the start, in P-0: the address of an empty private repository, and a signed-in `gh` or `glab` |

## Preflight

- `e16cdc2` is an ancestor of `main`.
- The working tree held only the seven files of the PLAN-02 follow-up and the two input files of this plan.
- The checker passed with 24 of 24 before the follow-up was committed as `7865c5b`, and nothing else was in that commit.

## Toolchain

| Tool | Found |
| --- | --- |
| Operating system | Windows 11 Pro 10.0.26300 |
| git | 2.56.1.windows.1 |
| Python | 3.15.3, command `python3` |
| .NET SDK | 10.0.405 and 11.0.101. PLAN-03 §2 names 10.0.400: the computer was updated since PLAN-01 |
| Flutter | 3.50.3 stable, Dart 3.14.3 |
| Android toolchain | SDK found, platform `android-37.0`, build-tools `38.0.0-rc1`, all licences accepted |
| Java that Flutter uses | JetBrains Runtime 21.0.13.1, set in the configuration of Flutter |
| Java on the path | 1.8.0_251. Flutter does not use it |
| Docker | 29.9.3, not running |
| `gh`, `glab` | Not found |

## Steps

| Step | Status | Commit | Note |
| --- | --- | --- | --- |
| P-0 Preflight | Done | `7865c5b` | Follow-up of PLAN-02 committed on `main` |
| P-1 Input commit and branch | Done | `9ce7ff6` | Two input files, unmodified |
| P-2 Repository base | Done | this step | Also a `nuget.config`: this computer has a second package source, and central versions with two sources stop the restore |
| P-3 Server skeleton | Done | this step | Eleven source projects. `Taxi.slnx` is the format that the pinned SDK creates. CA1716 is off, because it refuses the name `Taxi.Shared` that BUILD-PLAN fixes |
| P-4 Unit and integration tests | Done | this step | Both cultures pass. The guard was seen to fail: `ar-SA` asked, `en-US` run, 3 failed tests |
| P-5 Architecture tests | Done | this step | 21 violations tried, each one in its own scratch copy. The list is below |
