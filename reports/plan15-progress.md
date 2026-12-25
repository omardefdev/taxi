# PLAN-15 — Progress log

| | |
| --- | --- |
| Start | 2026-12-26 02:15, Damascus time |
| Branch | `plan-15-fare-rules-estimate`, from `3245ae8` |
| Input commit (AC-15-b) | `f5a3886` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |

## P-0 (AC-15-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-15` |
| `main` | Equals `origin/main` at `3245ae8`, the merge of PLAN-14 |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/51779998772>, green in `spec`, both jobs of `server`, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tree | Clean except the two input files |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Docker 29.9.3, Flutter 3.50.3 as `pubspec.yaml` pins it, `gh` signed in |
| Browsers | Chrome 159.0.8154.113, Edge 159.0.4402.78. None was started |
| The four stages of `python tools/ci.py all` | Passed on the untouched tree. They ran side by side, each as a call of its own: `spec` 0 s, `server` 194 s with 1,302 tests in each culture, `apps` 187 s, `deploy` 149 s |

Another project of the owner runs containers on this computer. They are not touched.
