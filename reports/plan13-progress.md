# PLAN-13 — Progress log

| | |
| --- | --- |
| Start | 2026-12-24 23:37, Damascus time |
| Branch | `plan-13-test-environment`, from `58e3fd4` |
| Input commit (AC-13-b) | `b2f8555` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Open |

## P-0 (AC-13-a)

| What | Found |
| --- | --- |
| The owner's message | A host: no. A certificate: no. A phone: no. So the parts of P-19 and P-20 end as "not proven" |
| `main` | Equals `origin/main` at `58e3fd4`. `owner-decisions-before-plan-13` is merged |
| Last run of `main` | <https://github.com/omardefdev/taxi/actions/runs/51651108672>, green in `spec`, `server`, `apps`, `secrets` and `apk` |
| Tree | Clean except the two input files |
| Tools | Docker 29.9.3 with Compose 5.7.0 and buildx 0.38.1 (containerd image store, 32 processors, 15.5 GB), .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Python 3.15.3, Java 21 for the apps, OpenSSH 10.6 of Git and the one of Windows |
| Builds of the map | `syria-2026-12-22`, live, and `syria-2026-12-22-2`, both with three parts |
| Phone | `adb devices` shows none |
| Emulators and browsers | `Medium_Phone` with Android 17. Chrome 159.0.8154.113, Edge 159.0.4402.78 |
| `tools/ci.py` | `spec`, `server` and `apps` pass, started side by side: 0, 146 and 160 seconds. 1,035 tests of the server in each culture |

Not as PLAN-13 section 2 says: **the three services of the maps ran already**, since about 21:30, and nobody of this session started them. They stay as they are. Another project of the owner runs containers on this computer and holds the ports 80 and 443. They are not touched, and nothing of this plan uses those ports.
