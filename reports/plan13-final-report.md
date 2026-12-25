# PLAN-13 — Final report

## 1. Summary

1. The system can leave a developer's computer: an image of the server, a reverse proxy, seven containers, a registry on the host itself, and one tool, `tools/deploy.py`, that sets a host up, releases, goes back and brings the maps.
2. A rehearsal does all of it in a box on this computer, from nothing, in 715 s. A release with a migration has a pause of 12.3 s, and the way back takes 9.4 s, or 10.5 s with the copy of the database.
3. Both test apps are built and stand beside the other builds on one phone. All four trials can go to an environment. Two of them went to the box, and the two for a phone wait for one.
4. An independent review found nine things. Two stood before the gate, and both were true: a release was checked less than promised, and the rehearsal failed in a fresh copy. Eight are repaired.
5. **The gate G0 is open.** The owner's message named no host, no certificate and no phone, so nothing here ran at a real test environment.

## 2. What exists

| What | Content |
| --- | --- |
| Server | `Staging` shows the codes too. `Public:Address` and `Public:Proxy`, `Secrets:Folder`, the version in the log and at `/health`, the command `ready`, a stop within 20 s. No path of the API and no table changed |
| Images | `taxi/server`, 257 MB, without root and without a shell. `taxi/proxy`, 94 MB: Caddy with the module for the limits |
| Containers | `deploy/compose.yaml`: proxy, server, database, maps, routes, search. The registry in a file of its own. Two networks, the inner one without a way out |
| `tools/deploy.py` | `version`, `build`, `answers`, `check`; `setup`, `others`, `certificate`, `take-off`; `bring`, `release`, `back`, `state`, `record`, `log`, `clean`; `connect-pipeline`; `password`, `server`, `reset`; `bring-map`, `use-map`; `rehearse`, `box`, `scan` |
| Pipeline | `server` once for each culture, `deploy`, `release`, `map`, and `apk` with the test apps |
| Test apps | `dev.taxi.rider.test` and `dev.taxi.driver.test`, with names in both languages and an icon of their own |
| Trials | `live_trial.py`, `browser_trial.py`, `device_trial.py` and `map_trial.py`, each with `--environment <name>` |
| Tests | Server: 1,090 under each culture, 55 more than before. Apps: 516, 1 more than before. Tools: 172, 63 more than before. Stage `deploy`: 40 against real containers |
| Documents | Guide section 11, conventions section 18, eight words, the overview, N-16, N-33, N-34, 24 decisions (D-235 to D-258), 7 questions (Q-101 to Q-107) |

## 3. Acceptance criteria of PLAN-13

| ID | Result | Evidence |
| --- | --- | --- |
| AC-13-a, AC-13-c | Pass | Progress log, P-0 and P-2 |
| AC-13-b | Pass | `b2f8555`, and the diff of the read-only files against it is empty |
| AC-13-d | Pass | `EntranceTests`, `ProxyTests`, `SecretFileTests`, `StopTests`, `VersionTests`, under both cultures. Seen to fail with a server that believes every sender |
| AC-13-e | Pass | Stage `deploy`, `test_server.py`. Seen to fail with a planted image |
| AC-13-f to AC-13-i | Pass | Stage `deploy`, `test_proxy.py`, `test_certificate.py`, `test_map.py`; the test of `taxi_core`; the rehearsal. D-234 once with its real minute |
| AC-13-j | Pass | `test_environment.py`, `SmsTests`, the rehearsal, part `team` |
| AC-13-k | Pass | The rehearsal, part `logs`: 49 planted values, none in 7 logs. Seen to fail with a line for a request switched on |
| AC-13-l | Pass | `tools/deploy.py check`, `test_environment.py`, the rehearsal, part `containers` |
| AC-13-m | Pass | The rehearsal, part `secrets`: 11 secrets, none in 981 places |
| AC-13-n | Pass | The rehearsal, parts `images`, `drills`, `exchange`. `test_deploy_host.py` for the cleaning |
| AC-13-o, AC-13-p | Pass | The rehearsal, part `drills` |
| AC-13-q | Pass | The rehearsal, parts `maps`, `trials`, `exchange` |
| AC-13-r | Pass | Stage `apk`, `test_apk_check.py`, and a picture of the emulator that the agent looked at |
| AC-13-s | Pass | The rehearsal, part `trials`, with Chrome as the browser |
| AC-13-t | Pass | The rehearsal, parts `scan` and `off`, and its end |
| AC-13-u | Pass, but the release has never run for a host | Section 4. `live_trial.py`, and `device_trial.py --quick trip` with 13 points where 12 were expected |
| AC-13-v | **Not proven** | No host. Section 12 |
| AC-13-w | The record is there. All three conditions are **Not proven** | `reports/gate-g0.md` |
| AC-13-x | Pass | `reports/gate-g0-review.md`, section 11 |
| AC-13-y | Pass | 24 of 24, job `spec` |
| AC-13-z | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

## 4. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/16>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

| Run | Commit | Result |
| --- | --- | --- |
| [51689697632](https://github.com/omardefdev/taxi/actions/runs/51689697632), request | `38d8c99` | `deploy` failed: two tests that only Windows let pass |
| [51689750866](https://github.com/omardefdev/taxi/actions/runs/51689750866), `map` | `38d8c99` | Failed: OSRM closes a file that the route service has to read |
| [51691125317](https://github.com/omardefdev/taxi/actions/runs/51691125317), `map` | `38d8c99` | Cancelled by the agent after 40 s. It had started it on the old commit |
| [51691241653](https://github.com/omardefdev/taxi/actions/runs/51691241653), request | `c1ae797` | **Green:** `spec` 4 s, `server` 8:19 under `ar-SA` and 6:24 under `en-US`, `apps` 4:00, `secrets` 6 s, `deploy` 5:27 |
| [51691272573](https://github.com/omardefdev/taxi/actions/runs/51691272573), `map` | `c1ae797` | **Green**, 7:25. A computer of the pipeline can build a map. It was brought to nobody |

No job took more than 12 minutes. `release` runs only when the variable `TAXI_TEST_RELEASES` says `yes`, and nobody has set it. **So neither `release` nor the host half of `map` has ever run**: `actionlint` read them, and the rehearsal ran the same commands with a key of the same kind.

## 5. Tools and images of others

| What | Version | Digest or hash | To download | Licence | From |
| --- | --- | --- | --- | --- | --- |
| Caddy | 2.11.9 | `h1:bhZtcRKQOq0fuLvEgCdPYvUxXyGn9kzjG4lh2332DTE=` | In our image | Apache-2.0 | proxy.golang.org |
| `mholt/caddy-ratelimit` | Commit `5625512f` | `h1:XLJEIxNlf80gg+nc7Oea070+veJffHYKiX6UaYVY+tM=` | In our image | Apache-2.0 | The same. `go.sum` holds the rest |
| `golang`, only for the build | 1.26-alpine | `sha256:4d2cf55d4188…` | 72 MB | BSD-3-Clause | Docker Hub |
| `alpine`, below the proxy | 3.24 | `sha256:f59abe656b69…` | 4 MB | Its packages have their own | Docker Hub |
| `dotnet/sdk`, only for the build | 10.0-noble | `sha256:20ea3ff66cb4…` | 357 MB | MIT | mcr.microsoft.com |
| `dotnet/aspnet`, below the server | 10.0-noble-chiseled-extra | `sha256:d423e62cc928…` | 73 MB | MIT | The same |
| `registry` | 3.1.5 | `sha256:b16f50434f3f…` | 18 MB | Apache-2.0 | Docker Hub |
| `docker`, only for the box | 29-dind | `sha256:2e5afaf0dca6…` | 116 MB | Apache-2.0 | Docker Hub |
| `python`, only for tests | 3.14-alpine | `sha256:9d944bbbe74e…` | 18 MB | PSF-2.0 | Docker Hub |
| `actions/setup-python` | 7.1.0 | `6d4fd22b2046…` | | MIT | GitHub |

The files under `deploy/` have the whole digests. The database and the three services of the maps keep their images and digests.

## 6. Choices of PLAN-13 section 7

| Choice | Taken |
| --- | --- |
| 1, 2 | D-236 Caddy in an image of our own. D-237 the chiseled image of .NET with the culture data |
| 3, 4 | D-238 twelve signs of the commit, and a mark for a changed tree. D-239 `Public:Address` and `Public:Proxy` |
| 5, 6 | D-240 and D-241 secrets as files, and the password of the team in a file of the person. D-242 seven containers and two networks |
| 7, 8 | D-244 60 sign-ins of staff in 10 minutes, 120 requests to `/dev/sms` in a minute, TLS from 1.2 on. D-245 the answers of the proxy from the texts of the server |
| 9, 10 | D-247 Distribution on the loopback, one stream through SSH. D-248 one tool here and one program on the host |
| 11, 12 | D-249 and D-250 seven steps, three copies, the checks. D-251 one build is one entry of the registry |
| 13, 14 | D-253 a container with its own engine. D-254 a property of Gradle, and a flask as the icon |
| 15, 16 | D-255 `--environment` for all four trials. D-256 everything in `ci.yml` |
| 17, 18 | D-257 all ports of the box, 1,179 of a host. D-258 the record and the brief |

Beside them: D-235 the names of the environments, D-243 the stop, D-246 the logs, D-252 the reset.

**Where this plan left PLAN-13 section 3, and why:**

- The setup asks a host for 20 GB of **free** disk. A host with the 40 GB of section 3.2 has that after its system and its engine.
- The commits P-9 to P-11 share code: the way back, the maps and the commands of the team grew in one tool. The progress log divides them.
- The proxy runs one line of a module of others that is changed at the build (`deploy/proxy/limits.sh`). Without it a request on the edge of a window was not counted.
- The review proposed another range for the examples of phone numbers. They stay (section 11, R-8).

## 7. The first try

| Tool | What it really did |
| --- | --- |
| The proxy | Every duty of section 3.5. The module for the limits writes the address of a client into the log by itself, so its lines are off |
| Forwarded headers of .NET | With both lists empty the framework believes everybody. So the server does not start without its proxy |
| Martin | Names its tiles with the public address when the proxy gives the path in `X-Rewrite-URL`. A request that fails was in its log, found in P-14 and off now |
| The box | Works, and reaches nothing outside |

Facts of PLAN-13 section 2 that were wrong: the services of the maps ran already. The module for the limits has a tag, which is older than its code. Docker 29 also asks a registry for the attestation of an image, so that travels with it.

## 8. The rehearsal

One command, from nothing, in a new copy of the repository, on `fbbc14e`: **passed in 715 s**, and nothing of it is left. The progress log has every part (P-14).

| What | Seconds | Limit |
| --- | --- | --- |
| Setup of an empty host | 145 | |
| A release with a migration: pause | 12.3 | |
| A version that does not start: back by itself, with the database | 17.1 | |
| The way back, without and with the copy | 9.4 and 10.5 | 15 minutes (N-33) |
| An exchange of the map: pause of the routes and the search | 7.7 and 6.6 | |
| Everything back after a new start of the host | 8.4 | |

The seven containers use 1.19 GiB together, without a load. **The box is no host:** it has no public name, no certificate of an authority, and the speed of this computer.

## 9. The host of the owner

None was named. Nothing was done on any host.

## 10. N-16, N-33 and N-34

| Requirement | Proven in the box | PLAN-42 repeats |
| --- | --- | --- |
| N-16 | 22, 80 and 443 alone answer, of 65,535 ports. 40 hidden paths are 404. The inner network has no way in and none out | The scan from another network |
| N-33 | Release, a release that goes back by itself, both ways back, the limited key of the pipeline | Both with a person who approves. "By itself" needs a host first |
| N-34 | A release, both ways back and an exchange of the map without the outside world | The same, and where the registry stays (Q-103) |

## 11. The review

A new agent wrote `reports/gate-g0-review.md` from the brief alone. It planted ten faults, which the tests all saw, and attacked a running box. **No secret was found, and no way past a permission, the door of the team or a limit.** Nine findings, two of them "before the gate":

| Finding | What became of it |
| --- | --- |
| R-1, before the gate: a release was checked less than the guide promised | Repaired, `1bea353` and `fbbc14e`. The new check found that the map was gone for up to 5 s after each release. It is 2 s now |
| R-2, before the gate: the rehearsal failed from a fresh copy | Repaired, `ea6906c`. The review was right, and the builder's own runs had hidden it. The rehearsal of section 8 ran in a new copy with nothing prepared |
| R-3: two decisions said too much about the key of the pipeline | The words are corrected, `c6354a1` |
| R-4, R-5, R-6, R-9: what is left when something fails in the middle | Repaired, `0425d00` |
| R-7: the stage left networks behind | Repaired, `6c09539` |
| R-8: the examples of phone numbers use a prefix that exists | **Not repaired.** The proposed one is in use too, as far as the agent knows. The sheets of the client have the same numbers. Nothing sends an SMS before PLAN-37 |

While repairing, the agent found that the module for the limits let one request too many through on the very edge of a window. Repaired in our image, `2a90ed3`.

## 12. What is not proven, and what the owner has to bring

| Not proven | What he has to bring |
| --- | --- |
| The test environment (AC-13-v), and a release by itself on `main` | A host as in `docs/dev/README.md` section 11, a public name, the way of the certificate |
| The three conditions of the gate (AC-13-w) | The same, and the phone of D-230 with mobile data and a cable |
| The two trials of a phone at an environment, as a whole | The same |

## 13. What is on the computer now

| What | How it goes |
| --- | --- |
| The base images `golang` and `python`, about 440 MB | `docker image ls`, then `docker image rm` with their number |
| The store of Docker for builds. It also holds what other projects of the owner built, so the agent did not empty it | `docker builder prune` |
| Logs, pictures and builds of the trials under `build/`, about 0.7 GB, which git ignores | Delete the folder |
| Packages of the test apps in the store of Gradle | They stay for the next build |
| Six images and two networks of the review agent | The commands are in the answer to the owner. That agent was refused their removal, so the builder left them to the owner |

Nothing that the plan started still runs. The database of a developer and the services of the maps run as before. On no host stands anything.

## 14. What a later plan must know

- **PLAN-14:** a new page under `/admin/` and a new path under `/api/v1/` need nothing at the proxy. A path beside these, a body above 1 MiB and a new limit do: guide section 7.
- **PLAN-17:** Redis is one more container in `deploy/compose.yaml`, on the inner network, with a digest, a bound, a check of its health, no right and a password as a file.
- **PLAN-37:** the server has no way to the outside. A provider of SMS needs one, for that address alone.
- **PLAN-41:** the limits (D-231, D-234, D-244), the log without a request (D-246, Q-105), and what the proxy forgets at its start.
- **PLAN-42:** production has no door of the team, and needs its host, its rights (Q-107), its certificate (Q-104), its registry (Q-103), the rule for migrations (Q-101), its pause (Q-102), backups in a second place, and an approval.
- **PLAN-43 and PLAN-44:** the test environment with its reset, the test apps and their way to a phone (Q-106), and the two trials of a phone with `--environment`.

## 15. Readiness

PLAN-14 can start: Q-12, Q-29 and Q-37 have defaults that the owner left to the agent. Before PLAN-15: Q-05, Q-06. PLAN-16: Q-02, Q-03, Q-04, Q-33. PLAN-17: Q-18, Q-59, Q-85, Q-89. PLAN-18: Q-27, Q-28. PLAN-19: Q-20. PLAN-20: Q-08, Q-32. **Whether wave 1 starts while the gate is open is the owner's decision.**

## 16. Timing

Start 2026-12-24 23:37 Damascus time. This file: 2026-12-25, 04:18. The last rehearsal took 11:56. No time was spent waiting for the owner. The five runs above used 56 minutes of the pipeline, or 65 as GitHub counts them, with each job rounded up. The whole number is in the answer to the owner.
