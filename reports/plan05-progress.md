# PLAN-05 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23T00:05+03:00 |
| Branch | `plan-05-identity` |
| Input commit (P-1) | `36cc62f` |

## Versions found

| Tool | Version |
| --- | --- |
| Python | 3.15.3, as `python` |
| .NET SDK | 10.0.405 |
| Docker | Desktop, engine 29.9.3. It was not running at the start |
| Database image | `postgis/postgis:18-3.7`, the digest of `compose.dev.yaml` |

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
| P-12 | Report written. The merge comes after this commit |

The work was done in a second working tree of the repository. The code of P-2 to P-8 was written together and tested together at the end, and then committed step by step by its files. The solution builds again from the commit of P-8 on, and not at each commit between P-3 and P-8.

## P-0 Preflight

- Item 3: D-073 and D-074 are on `main`, with the merge of <https://github.com/omardefdev/taxi/pull/3>.
- Item 4: `main` equals `origin/main`, `1bb86ae` is its ancestor, and `git status` shows only the two input files.
- Item 5: the run of `54e418d` was red in `server`: one test of the start of the host was unstable, <https://github.com/omardefdev/taxi/actions/runs/51169760157>. Another session of the owner repaired it with <https://github.com/omardefdev/taxi/pull/4>. The run of `1875997` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51172846196>. The branch of this plan begins there.
- Item 6: Docker did not run. The owner was asked and answered: start it and go on. This also started the containers of another project of the owner. They were left alone. The image was there.
- Item 7: `python tools/ci.py all` on `54e418d`, with nothing changed: exit code 0. `spec` 1 s, `server` 82 s with 357 tests under each culture, `apps` 18 s.

## P-3 A vulnerable package

The JWT library asks for `Microsoft.Bcl.Cryptography` 10.0.2, and the restore stops with `NU1903`. The module names 10.0.16 directly (D-090). The check was not changed.

## P-9 and the comparisons, each seen to fail in a copy outside of the repository

| Violation | Failing test |
| --- | --- |
| A log line of the level `Debug` with the code | `After_a_full_sign_in_the_secrets_are_nowhere`, for the rider and for the driver |
| Another scope of `cfg.auth.otp_max_sends` in the settings file | `Every_declared_setting_is_in_the_specification_with_its_default_and_its_scope` |
| Another limit of `cfg.auth.otp_ttl_s` in the settings file | `The_limits_of_the_specification_are_those_of_the_declared_settings` |
| Another status of `identity.code_wrong` in the conventions | `Every_code_of_a_module_is_in_the_conventions_with_its_status` |
| Another English text of `ntf.otp_code` | `The_texts_are_those_of_the_specification` |
| Another name of `attemptsLeft` in `api/openapi.v1.json` | `The_file_in_the_repository_is_what_the_server_describes` |

## P-10 The guide, tried

The five steps of "The first sign-in" were done with a database of their own from `compose.dev.yaml`, in the environment `Development`, for a driver: `add-driver` 0, request 200, the code on `/dev/sms`, verification 200, profile 200, the profile without a token 401. The code and the tokens were not in the log of that server. The database was removed again. The server got its key from a variable, so no key file was created on the computer of the owner.

## P-11 Pipeline and checks

| Attempt | Result |
| --- | --- |
| On the computer, `e1cfc3c` | `server` red: `tuple concurrently updated` while two test databases were prepared at one moment. Repaired in `de6555a`, then six runs of the integration tests, three at a time, without a failure |
| On the computer, `de6555a` | `spec` 1 s, `server` 57 s, `apps` 15 s, all with exit code 0 |
| CI, `de6555a` | `server` red: `The_key_of_a_developer_is_created_once_and_stays`. On Linux two starts at one moment gave two keys. Repaired in `bb0344b` |
| On the computer, `bb0344b` | `spec` 1 s, `server` 54 s with 516 tests under each culture, `apps` 14 s, all with exit code 0 |
| CI, `bb0344b` | All four jobs green: <https://github.com/omardefdev/taxi/actions/runs/51179130661> |

In these rows the three stages were started as three commands at the same time. `python tools/ci.py all` as one command, on the code of `bb0344b`: exit code 0 after 68 s, with `server` in 54 s. The stage `server` took 59 s before this plan, and 82 s in the preflight.
