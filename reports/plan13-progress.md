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
| P-14 | Done |
| P-15 | Done |
| P-16 | Done |
| P-17 | Done |
| P-18 | Done |
| P-19 | Not proven: no host was named |
| P-20 | Not proven: no phone was named |
| P-21 | Done with the merge |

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

## P-2 First try of the tools of others (AC-13-c)

Everything was tried in scratch folders outside the repository, in containers with the prefix `taxi-p2-`.

### Versions

| Part | Version | Licence |
| --- | --- | --- |
| Caddy | 2.11.9, of 2026-11-05 | Apache-2.0 |
| `mholt/caddy-ratelimit` | Commit `5625512f`, of 2026-06-12, held by `go.sum` | Apache-2.0 |
| Distribution registry | 3.1.5, of 2026-12-21 | Apache-2.0 |
| Docker in the box | `docker:29-dind`, engine 29.10.2, Compose 5.8.1 | Apache-2.0 |
| Image below the server | `dotnet/aspnet:10.0-noble-chiseled-extra`, ASP.NET Core 10.0.16 | MIT |

### What each tool really did

| Tool | Result |
| --- | --- |
| The proxy | Built from a `go.mod` and a `go.sum` of our own, without `xcaddy`. It did every duty of PLAN-13 section 3.5 once: a path to a played service, with forged headers replaced. A closed path. 5 requests and then 429 with `Retry-After`, in a window that slides. An own answer as a problem document, in both languages. The password of the team. A certificate of its own authority. TLS 1.3. Port 80 to 443. A WebSocket. A body of 256 KiB, and 413 above 1 MiB. It runs without root, without a capability and without a file system to write |
| Its log | With no access log one kind of line still held the address of a client: the module writes `rate limit exceeded` with it. With that logger shut out, no planted value and no address was in the log, also while both services were down |
| The server | Built in locked mode, started without root on a file system that it cannot write, without a capability, on a network without a way out. `migrate` took 2.6 s. `/health/ready` gave 200. The text of a 404 and the page of the sign-in were right in Arabic. It stopped in 0.5 s with the code 0 |
| Forwarded headers | A listed sender is believed, for one hop. The header of a sender that is not listed is ignored. **With both lists empty the framework believes everybody**, so the server must not start outside `Development` without its proxy |
| Martin behind `/tiles` | The description of a build names its tiles with the public address, when the proxy gives the path before it was cut in `X-Rewrite-URL`. The styles come without `Cache-Control` |
| The box | An engine of its own, SSH with a key. A pull from the outside fails at once. A container on an ordinary network of the box does not reach the outside, and one on an internal network with an isolated gateway reaches neither the outside nor its host |
| A test app | A release build of the rider app with one property of Gradle: the identifier `dev.taxi.rider.test`, a name in each language and an icon of its own, and no change of the permissions |
| The registry | Its image came through SSH. Three images went as one stream of 370 MB in 4 s, and the pinned digests were the same on the other side. A second run sent only the 7 parts of 33 that were missing |

### Sizes and memory

| Container | Image on disk | Memory at rest |
| --- | --- | --- |
| The proxy | 94 MB | 15 MB |
| The server | 257 MB | 95 MB |
| The database | 1.01 GB | 83 to 140 MB |
| The map service | 126 MB | 82 MB |
| The route service | 391 MB | 424 MB |
| The search service | 407 MB | 472 MB |

### Facts of PLAN-13 section 2 that were wrong

- The three services of the maps ran already on this computer (P-0).
- The module for the limits does have a tag, `v0.1.0` of 2024. It is older than its code, so the pin is a commit.
- The module writes the address of a client into the log by itself.
- Docker 29 asks a registry for the attestation of an image too, so it travels with the image.

The scratch folders, the containers, the networks and the images with the prefix `taxi-p2-` are gone.

## P-3 The job `server` in two

- The workflow has one job for each culture, `server (ar-SA)` and `server (en-US)`. `python tools/ci.py server` still runs both, and `python tools/ci.py server en-US` runs one.
- Each job builds. To hand a build from one job to another takes as long as to make it, and a third job would pay for the setup once more. On the last run of `main` the setup and the build were a small part of 9:24, and the tests of the two cultures were the rest.
- The check of the format and the one of the database scripts do not depend on a culture. They run with the first one.
- Here: 79 s for `ar-SA` and 72 s for `en-US`, 1,035 tests in each. The first push shows the times of the pipeline (AC-13-u).

## P-4 The server in an environment (AC-13-d)

- **The table of PLAN-13 section 3.1.** `/dev/sms` answers in `Staging` too. The test that held the old rule has the new one in its name. Missing tests were added: the key of the panel in all three environments, the page of the trial map in `Staging` and `Production`, and the three commands of the team in `Staging`.
- **The version** is a part of the program: the build writes the property `TaxiVersion` into it. The log has it at the start, and `/health` and `/health/ready` give it. A build without one says so in both places.
- **The proxy** has two settings, `Public:Address` and `Public:Proxy`. Outside `Development` the server does not start without them. It believes that one sender for one hop, and answers another host name with 421. `/health` is the exception. The switch of the framework that believes everybody changes nothing here.
- **A secret as a file:** the setting `Secrets:Folder` names a folder with one file for each setting, and a file goes before every other source. A broken connection string is no longer repeated in a message: the library names the part that it does not understand, and that can be a part of the password.
- **The stop:** open requests have 20 seconds, new ones are refused. Tested on a real port.
- **The command `ready`** asks the server beside it whether it is ready, for the check of its container. The image has no other program that could ask.
- **Seen to fail** in a scratch copy: a server that believes every sender, in all three environments, and the page of the codes in `Production`.
- 1,089 tests in each culture. `tools/api.py check` and `tools/db.py check` pass: no path and no table changed.

## P-5 The image of the server (AC-13-e)

- `deploy/server/Dockerfile` builds it from the repository, with locked packages, on the chiseled .NET image with culture data. 257 MB on the disk, 77 MB to carry. Its ignore file names what the build may see, so nothing else can reach it.
- `python tools/deploy.py build` builds it with its version and then reads the finished image: the user, the settings, the labels and every file. **Seen to fail** with a planted image: the user root, a key as a setting, a source file, a test and a setting of `Development` were each named.
- **The version** is the first 12 characters of the commit. A tree with changes adds `-changed-` and a short hash of what changed, so one tree gives one version twice, and a file that `git add` takes changes nothing.
- **An image has one digest** in the whole repository: `python tools/deploy.py check`.
- **The new stage** is `python tools/ci.py deploy`. It starts the image beside a database, with a file system that it cannot write, without a capability and on a network without a way out. It asks a 404 and the sign-in page in Arabic, and a search with letters in another form than those of the table. Here: 127 s with the build, 40 s of it for the tests.
- **A fault that the stage found:** a request whose body was still on its way when the stop began got a 500, which an app does not send again. It is now `common.temporarily_unavailable` with `Retry-After`. A test holds it on a real port, and the stage holds it with the image.

## P-6 The proxy (AC-13-f to AC-13-j)

- **The image** is Caddy 2.11.9 with its standard modules and the module for the limits, built from a `go.mod` and a `go.sum` of our own. The licence of every module lies in it, and a module without one stops the build. It runs as a user that is not root, on a file system that it cannot write.
- **The settings** are one file in the image, `deploy/proxy/Caddyfile`. What differs between environments comes as a setting, and a setting that is missing stops the start. The door of the team follows from the name of the environment: only `Staging` has one, and no setting opens it elsewhere.
- **Its own answers** are written by `python tools/deploy.py answers` from the texts of the server, and a test refuses a difference. A test of `taxi_core` reads all eight documents as an app does.
- **Three things the tests found:** a failure of the map must not carry the long lifetime of a tile, or a phone keeps it for a month. The path of a limit must also hold for the ways to write it that the server takes: a slash at the end, other letters, a percent sign. The library of the certificates writes the address of contact into the log, so a filter takes it out.
- **Seen to fail:** without the rules all four limits; with one more open path the list of closed ones; with a believed header the table of the paths.
- **The certificate from an authority** is tested too, against an authority that the test plays with the same program. Nobody outside is asked. Then the same certificate is served from two files.
- **The real map service** stands behind the proxy in a test, with a build of one tile and the styles and fonts of the repository: from the address of a style alone a client reaches the description, a tile and a glyph.
- The limits run with the real rules and numbers, and with windows of 8 seconds. In no window more than the number passed. The whole stage took 122 s, and one minute of it is the quiet connection of a hub.

## P-7 The containers of an environment (AC-13-l, first half)

- `deploy/compose.yaml` has the proxy, the server, the database and the three services of the maps, and two networks. `deploy/environments/test.env` has what every test environment shares: the name, the limits, the first view and the bounds of memory. What one host alone knows stands on that host.
- **An image of others** stands with its digest in the compose file, behind the address of the registry of the host. The check of the digests reads these files too. **Seen to fail** with one changed digest, which it named with both files.
- **The network inside** is an internal one with an isolated gateway: a container in it has no way out, and the computer has no address in it. It needs Docker Engine 28. The proxy has a fixed address there, outside the range that the others get theirs from.
- **The database** runs as its own user from the first moment and without a capability. Its passwords are files.
- **The stage** starts the three together, as a release does: the database, the migrations, the server and the proxy. A made-up rider signs in with the code that the page of the team shows, over the proxy. Only the proxy has ports. No listing, no setting and no log holds one of the secrets. The server comes back after it ended by itself. The bounds and the rights of each container are read from the engine. 25 s.

## P-8 The host in a box: registry, images, secrets

- **The host** gets one folder, closed to every other account, with everything in it: the settings of this host, the secrets, the programs, the registry, the releases, the copies of the database, the maps, the state and the record. `deploy/host/` has the programs. They run there with Python alone, and `tools/deploy.py` calls them over the SSH of this computer. It prints each command before it runs.
- **The setup** reads the host first and changes nothing when something is missing: Linux on x86-64, Docker Engine 28 without root, Compose 2.24, Python 3.8, two cores, 4 GB, 20 GB of disk, a right clock, free ports, and no other work unless the owner says that ours may stand beside it. Each of these has a test. Then it makes the folder and five secrets, brings the registry as a file, and brings the images of others. A second run makes no secret and starts nothing anew.
- **The registry** listens on the loopback of the host. Everything travels through one SSH connection: the host says which parts it lacks, and one stream brings those alone. The registry compares each part with its hash. Four images of others with 522 MB took 93 s from Docker of this computer into the box, and a second run sent nothing.
- **The password of the team** is made on the host. The host keeps the hash alone. The text goes into a file outside the repository, and the tool prints its path.
- **The key of the pipeline** has one line in the account that names one program. That program lets four commands pass: `missing`, `bring`, `release` and `record`. A test tries 24 others.
- **The box** is `deploy/box/`, started with `python tools/deploy.py box start`. Its engine gives bounds of memory only when no process stands at the top of its tree of groups, so its start moves them.
- 21 tests of the rules that need no host.

## P-9 Release, way back, record (AC-13-o, AC-13-p)

- **The seven steps** run on the host under one lock, and each prints its number. A connection that is lost breaks nothing. Every change writes one line into the record: when, what, by whom, the versions, the digests, the migrations, the copy, the pause, the end.
- **A step that fails** brings the version of before back, and the database when the migrations had begun. A release that was killed leaves a mark, and `back` repairs it. Until then no other release begins.
- **The reload of a database** missed one variable when the preparation ran through `docker compose exec`. The first drill found it, and `prepare.sh` has the default now.
- **The key of the pipeline** brought, released and read the record. It was refused a shell, a file with `scp`, a port of the host, and nine commands of the tool.

## P-10 The maps in an environment (AC-13-q)

- A build is one entry of the registry with 27 parts and 733 MB. The first one took 18 s into the box. The hash of the entry covers every part.
- `use-map` writes the styles with the public address, starts the services again and measures the pause. One setting, `TAXI_PUBLIC_ADDRESS`, gives the address to the styles, to the description and to `GET /public/app-config`, and the rehearsal compares all three.
- Both lists of cases pass through the server of the box: 23 of 23 whole names, 10 of 10 by their first letters, and 15 of 15 trips.

## P-11 The team: codes, commands, reset (AC-13-j)

- Seven commands of the server pass through the tool. `migrate`, `ready`, a shell and a word with a semicolon were refused.
- `add-staff` prints the link with the public address, once. The record and the log of the host do not have it.
- `reset` wants the public name, empties the database, applies the migrations, and changes no other file. It refuses `Production` by the name that the server has.

## P-12 The test apps (AC-13-r)

- The Gradle property `testApp` adds `.test` to the identifier and the folder `src/testApp/res` to the release build: a name in each language and a drawn icon, a flask on orange for the rider and on violet for the driver.
- `apk_check.py test <address>` reads the built apps: the identifier, both names, the icon, the permissions of the other build, TLS alone, no authority of its own, and the address in the compiled code of each processor. It was seen to fail with another address, and its tests see it fail with a wrong identifier.
- The library `androidx.core` declares one permission with the identifier of the app, so a test app has it under its own name. The first run found that, and the check knows it.
- On the emulator all four apps stood side by side. The list of the apps shows "Taxi Driver" and "Taxi Driver Test", "Taxi Rider" and "Taxi Rider Test", each pair with two icons.
- Both test apps are 82 MB, because each has the code of three kinds of processors.

## P-13 The trials against an environment (AC-13-s, AC-13-u)

| Trial | At the box |
| --- | --- |
| `live_trial.py --environment box apps sending maps` | Passed in 67 s: the sign-ins with codes from the door of the team, an event of the channel, the locations with `location-report`, and both lists of the maps |
| `browser_trial.py --environment box` | Passed in 14 s with Chrome: the setup of an account, the sign-in, `/admin/map` in both languages, 50 requests, no breach of the content policy |
| `device_trial.py` and `map_trial.py --environment` | Their parts have eight tests. They wait for the mobile network of a phone, and change no setting of it. No phone was there, so nobody has run them as a whole |

- The old ways still pass on this computer: `live_trial.py` in 100 s, `map_trial.py rider`, and `device_trial.py --quick trip` with 13 points where 12 were expected. A first run of the last one had 12 of 13, while the drills of the rehearsal ran beside it.
- The root of the certificate of the box reaches the two trials alone, as a file of their run. No app and no image has it.

## P-14 The rehearsal as one command (AC-13-g, AC-13-k to AC-13-n, AC-13-t)

`python tools/deploy.py rehearse` has fourteen parts, and a part can run alone in a box that is there. What it found in the work of the steps before:

- **The map service wrote the tile of a client.** Martin writes no line for a request, but a request that fails named its tile, its zoom or its font. `RUST_LOG` in both compose files lets only the parts of it write that name no request. The stage `deploy` has a test for it, which was seen to fail without the setting.
- **The registry ran as root**, without any capability. It runs as the account of the host now, and its data are in the folder of the environment.
- A database that is prepared through `docker compose exec` missed a variable (P-9).

The search of the logs was seen to find each kind of planted value when the proxy writes a line for each request.

**The last run from nothing, after the repairs of P-17, in a new copy of the repository where nothing was prepared, on `fbbc14e`: passed in 715 s.** Nothing of it is left but the image of the box and the images of ours. Section 11 of the guide says how to remove those.

| Part | Seconds | What came out |
| --- | --- | --- |
| `setup` | 145 | Five secrets in a closed folder, the registry on the loopback, 0.5 GB of images of others. A second setup changed nothing |
| `images` | 2 | A pull from outside fails. Another image under a pinned name was refused |
| `release` | 31 | The first version with 9 migrations |
| `maps` | 28 | Two builds, each one thing with one hash, in 11 s and 5 s |
| `team` | 34 | The password, seven commands and no other, the reset |
| `trials` | 85 | The two trials of P-13. 23 of 23, 10 of 10 and 15 of 15 cases of the maps |
| `limit` | 61 | 300 connections to a hub in one minute, then 429, free again after 60.6 s |
| `drills` | 185 | A release with a migration: pause 12.3 s. A version that does not start: back by itself after 17.1 s. The way back: 9.4 s, and 10.5 s with the copy. Two at one time, one that was killed, a registry that was stopped, the key of the pipeline |
| `exchange` | 27 | Pause of the routes and the search: 7.7 s and 6.6 s |
| `containers` | 16 | Rights, bounds, ports, networks. After a new start of the host everything was back after 8.4 s |
| `logs` | 39 | 49 planted values, none in 825 lines of 7 logs |
| `secrets` | 11 | 11 secrets, none in 981 places |
| `scan` | 9 | Of 65,535 ports 22, 80 and 443 answer. 40 hidden paths are 404 |
| `off` | 5 | The host is as before the setup |

| Container | Memory | Bound |
| --- | --- | --- |
| routes | 420 MiB | 768 MiB |
| search | 340 MiB | 1 GiB |
| registry | 214 MiB | 256 MiB |
| server | 97 MiB | 512 MiB |
| database | 87 MiB | 768 MiB |
| maps | 47 MiB | 256 MiB |
| proxy | 17 MiB | 128 MiB |

Together 1.19 GiB, without a load. The registry stands nearest to its bound, after it took several versions and two maps.

## P-15 The pipeline (AC-13-u)

- **`deploy`** runs `python tools/ci.py deploy` for every request and on `main`. **`release`** needs every other job, runs on `main` alone and only when the variable `TAXI_TEST_RELEASES` says `yes`, one at a time, and is never broken off. **`map`** builds a map on demand and brings it when a host is connected. **`apk`** builds the test apps too when the secret with the public name is there.
- A workflow that is not on `main` cannot be started on demand, so everything stands in `ci.yml`, which is there. Its start by hand has a field `work`: `checks`, `release` or `map`.
- `python tools/deploy.py connect-pipeline <name>` gives the pipeline its five secrets and its one variable through `gh`, each over the standard input. No host was named, so nobody ran it, and the repository has none of them.
- `actionlint` 1.7.8 found nothing in the workflow.

## P-16 Guide, specification, decisions, questions (AC-13-y)

- The guide has section 11, "The environments". Sections 1, 2, 3, 6, 7, 8 and 9 name the new commands, files, jobs and failures.
- Conventions section 18, eight words in the glossary, "Environments" in the overview, and a note on N-16, N-33 and N-34.
- D-235 to D-258, all `Proposed (PLAN-13)`, and Q-101 to Q-107.

## P-17 The independent review (AC-13-x)

A new agent got the brief alone and wrote `reports/gate-g0-review.md`. It is committed as it came, `31950ca`. It planted ten faults of its own, attacked a running box, and found nine things. **Two stood before the gate, and both were true:**

| Finding | What became of it |
| --- | --- |
| R-1 the check of a release asked less than the guide promised | Repaired, `1bea353`. It asks the sign-in page of the panel, the door of the team, two hidden paths, and with a map a style, the tile of the first view and a search. 12 wrong answers were each seen to stop a release. **In the rehearsal it stopped a good one at once:** the map was gone for up to 5 s after each release, because the proxy asked it too early and then waited. It asks every 2 s now, and the check waits for the map, `fbbc14e` |
| R-2 a rehearsal from a fresh copy failed at the apps | Repaired, `ea6906c`. The trials asked for packages that only a used copy has. **The agent had not seen it, because its own way to start the rehearsal fetched them first** |
| R-3 two decisions said too much about the key of the pipeline | The words are corrected, `c6354a1` |
| R-4 an exchange of the map that fails in an unexpected way did not go back | Repaired, `0425d00` |
| R-5 the reset could leave half a copy of the database | Repaired, `0425d00` |
| R-6 a way back that fails left no line in the record | Repaired, `0425d00` |
| R-7 the stage left networks behind | Repaired, `6c09539`. The stage fails now when it leaves something |
| R-8 the examples of phone numbers use a prefix that exists | **Not repaired.** 0955, which the review proposes, is a prefix in use too, as far as the agent knows, and it knows of no range that is kept for examples. The test sheets of the client have the same numbers and are his. Nothing sends an SMS before PLAN-37 |
| R-9 a cleaning that is killed leaves the registry stopped | Repaired, `0425d00`. A drill of the rehearsal stops it |
| The guide: the list of settings, the size of the disk | Corrected, `0425d00` |

The tests of the repairs were seen to fail with the code of before.

**Found while repairing, `2a90ed3`:** one run of the stage saw 301 requests in a window of 300. The module for the limits reads the clock twice, and a request between the two readings, on the very edge of the window, passed without being counted. Its newest code has this too. With a clock that is played it happens every time. The image changes that one line at its build, after the hash was checked, and the build stops when the line is another one. Then six clients over 100 s: never one too many. PLAN-13 forbids only twice the number, so no criterion had failed.

## P-18 Pipeline, request and green checks

| Stage | Here |
| --- | --- |
| `spec` | 1 s |
| `server`, both cultures | 147 s |
| `apps` | 112 s |
| `deploy` | 131 s |
| `apk` with both test apps | 51 s. The first time, with an empty store of Gradle for them, 6:42 |

The request is <https://github.com/omardefdev/taxi/pull/16>. Nothing in it is an image, a build of a map, a key or a certificate. Its largest new file is the plan itself.

**The first runs on Linux found three things that Windows does not show:**

- OSRM closes one file of the route data to everybody but the person who built. The route service is another user, without a right to pass over that, and did not start. The first build of a map in the pipeline stopped there, and so would one on a developer's computer with Linux. `maps.py` opens the files now. Its test was seen to fail on Linux without that.
- The test of the certificate gave a container a temporary folder, which is closed on Linux.
- The test of the log of the proxy started the services again before the proxy had asked for them once.

The run on `c1ae797` was green in every job, and so was the build of a map in the pipeline, in 7:25. The repairs of P-17 and the reports are one more run. The final report has the links and the times.

## P-19, P-20 The host and the phone (AC-13-v, AC-13-w)

The owner's message named no host, no public name, no certificate and no phone. Nothing was done on any host. The three conditions of the gate are `Not proven`.

## P-21 The record and the final report

`reports/gate-g0.md` declares nothing. `reports/plan13-final-report.md` has the evidence of every criterion.
