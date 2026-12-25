# PLAN-14 — Progress log

| | |
| --- | --- |
| Start | 2026-12-25 12:24, Damascus time |
| Branch | `plan-14-services-vehicles-zones`, from `525a74d` |
| Input commit (AC-14-b) | `3ae696c` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Open |
| P-3 | Open |
| P-4 | Open |
| P-5 | Open |
| P-6 | Open |
| P-7 | Open |
| P-8 | Open |
| P-9 | Open |
| P-10 | Open |
| P-11 | Open |
| P-12 | Open |
| P-13 | Open |
| P-14 | Open |
| P-15 | Open |
| P-16 | Open |

## P-0 (AC-14-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-14` |
| `main` | Equals `origin/main` at `525a74d` |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/51701770944>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk` |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| Builds of the map | `syria-2026-12-22`, live, and `syria-2026-12-22-2`. Their three services are stopped |
| Browsers | Chrome 159.0.8154.113, Edge 159.0.4402.78 |
| `python tools/ci.py all` | Passed on the untouched tree: `spec` 0 s, `server` 131 s with 1,090 tests in each culture, `apps` 123 s, `deploy` 113 s |

Another project of the owner runs containers on this computer. They are not touched.

## P-1 (AC-14-c)

The decision of the owner is D-259. `reports/gate-g0.md` has a new section 6 with one line, and its three conditions still say `Not proven`. The checker passes with 24 of 24.
