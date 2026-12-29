# PLAN-20 — Progress log

| | |
| --- | --- |
| Start | 2026-12-29 19:06, Damascus time |
| Branch | `plan-20-trip-code-invoice-rating`, from `2c13bfb` |
| Input commit (AC-20-a) | `204357b` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done. The pipeline passed in its second run (below) |
| P-1 | Done |
| P-2 | In progress |
| P-3 | |
| P-4 | |
| P-5 | |
| P-6 | |
| P-7 | |
| P-8 | |
| P-9 | |
| P-10 | |
| P-11 | |
| P-12 | |
| P-13 | |
| P-14 | |
| P-15 | |
| P-16 | |
| P-17 | |
| P-18 | |
| P-19 | |
| P-20 | |
| P-21 | |

## P-0 (AC-20-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-20` |
| `main` | Equals `origin/main` at `2c13bfb`. The tree had the two input files of this plan and nothing else |
| The last run on `main` | [52462504440](https://github.com/omardefdev/taxi/actions/runs/52462504440), green, with `apk`. `map` and `release` did not run, as they should |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3, `gh` signed in |
| The folder of PLAN-19 | `C:\taxi-plan19` holds scratch scripts, logs and drafts, and nobody changed it since that plan. Its removal was refused on this computer, so it stays. The command stands in the final reply |
| What stood on the computer | Containers of other projects of the owner run. The database of the development stands still. All of it stays |

| `python tools/ci.py all` | Result |
| --- | --- |
| 1 | **Failed**, 2,294 of 2,296 tests in the culture `en-US`, after 2,296 of 2,296 in `ar-SA`. The two were `FastStoreTests.A_store_that_hangs_costs_one_wait_of_two_seconds_and_no_second_one` (4.1 s in place of at most 4) and `StoreAwayTests.After_its_return_every_driver_who_sends_is_known_again_and_nobody_was_lost`. Both measure times, and at that minute a scratch database of P-2 wrote a million trips on the same computer |
| 2, with nothing beside it | **Passed**: 2,296 of 2,296 tests in each culture, and the stages `apps` and `deploy`, in 860 s |

The first run was disturbed by this plan and not by the tests, and neither of the two failed again. So P-3 has no test to repair.
