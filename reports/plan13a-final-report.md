# PLAN-13A — Final report

## 1. Summary

1. The tool of the environments can be a guest now. It takes an address of IPv4 with the port 8443 in the place of a name, and leaves the port 443 and everything else of a neighbour alone.
2. Port 80 answers the proof of an authority and nothing else. The certificate for an address lives about six days, and the proxy renews it by itself.
3. A guard compares the neighbour before and after every step, a fence reads each release before it starts, and ours has a bound for the processor, the memory and the disk.
4. All of it ran from nothing in a box on this computer, beside a played neighbour and a played authority: **826 s**. The neighbour was asked 801 times, once a second, and no answer is missing.
5. **Nothing ran on a host, no real authority was asked, and no phone was used.** The owner's message held none of the lines that allow it. The gate G0 stays as it was: three times `Not proven`.

## 2. What exists

| Where | What |
| --- | --- |
| The tool | `look`, `picture`, `ask-authority`, a fuller `state`, a description with an address and with a neighbour, `connect-pipeline` with a proof of the own access, a `scan` that asks our ports alone |
| On the host, `deploy/host/` | `facts.py` the picture, `guard.py`, `fence.py`, `room.py` the disk, `keys.py`, `certificate.py` |
| The proxy | A site for an address, the profile `shortlived` with `http-01` alone, and the plain port, which ends every other request. The port is in a file of its own, `deploy/plain-port.yaml` |
| The stage `deploy` | `test_address.py`, 10 tests with a played authority and the real image. `test_fence.py`, 9 tests with more than 50 refused files |
| The stage `apps`, which runs the tests of the tools | `test_deploy_shared.py`, 38 tests. One of them reads the code of the tool and finds a command that works on everything |
| The rehearsal | `rehearse` for both hosts, `rehearse shared` with 16 parts, a played shop as the neighbour (`deploy_neighbour.py`), and two played directories of an authority |
| The jobs | They hide the address without its port too |
| Documents | Guide section 11, conventions section 18, the words, N-16, N-33 and N-34, D-308 to D-326, Q-121 to Q-125 |

One image is new, for the tests and the rehearsal alone: Pebble 2.10.3 of Let's Encrypt, MPL-2.0. The server did not change, and no app did.

## 3. Acceptance criteria of PLAN-13A

| ID | Result | Evidence |
| --- | --- | --- |
| AC-13A-a | Pass | Progress log, P-0 |
| AC-13A-b | Pass | `8d572f5`. Neither file changed since |
| AC-13A-c | Pass | Progress log, P-0: five times no |
| AC-13A-d | Pass | Progress log, P-2 |
| AC-13A-e | Pass | `test_deploy_host.py`, and the part `look` |
| AC-13A-f, AC-13A-g | Pass | `test_address.py`, and the parts `authority` and `plain` |
| AC-13A-h | Pass | `test_fence.py`, `test_environment.py`, and the part `limits` |
| AC-13A-i | Pass | `TheRoom` in `test_deploy_shared.py`, and the parts `look`, `release` and `maps` with a small disk |
| AC-13A-j | Pass | `TheGuard`, and the part `guard` |
| AC-13A-k | Pass | `test_fence.py`, and the parts `fence` and `pipeline` |
| AC-13A-l | Pass | `TheKeys`, and the parts `keys` and `off` |
| AC-13A-m | Pass | `TheScan` and `TheCode`, and the part `scan` |
| AC-13A-n | Pass | Section 8 |
| AC-13A-o | Pass | 24 of 24, job `spec` |
| AC-13A-p | Pass | Section 4 |
| AC-13A-q to AC-13A-t | **Not yet** | No host was named. Section 11 |
| AC-13A-u, AC-13A-v | **Not yet** | No environment and no phone |
| AC-13A-w | **Not yet** | The pipeline is connected after a first release on the host |
| AC-13A-x | Pass | `reports/gate-g0.md`, section 7 |
| AC-13A-y | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

Each new rule was broken once in a copy outside the repository, 52 in all. Five were not noticed at first, and each has a test now. The list is in the progress log.

## 4. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/19>. The run of its last commit and the run on `main` come after this file, so their numbers are in the answer to the owner.

The first run, on `15a0eac`, before the last repairs: <https://github.com/omardefdev/taxi/actions/runs/51954761452>.

| Job | State | Time |
| --- | --- | --- |
| `spec`, `secrets` | Passed | 7 s and 8 s |
| `server (ar-SA)`, `server (en-US)` | Passed | 573 s and 453 s |
| `apps` | Passed | 214 s |
| `deploy` | Passed | 329 s |
| `map`, `apk`, `release` | Skipped | They start by hand, or on `main` |

On this computer: `server` 159 s for both cultures, `apps` 112 s and `deploy` 118 s beside two rehearsals, `apk` 216 s with both test apps for an address with a port, and `spec` at once.

## 5. Choices of PLAN-13A section 7

| Choice | Taken |
| --- | --- |
| 1 | D-309 the new keys `acceptedTerms` and `playedAuthority`, a shared host without a port 80 until its description names one, and 16 wrong descriptions |
| 2 | D-311 `abort`, and the port in a file of its own |
| 3 | D-314 Pebble 2.10.3, by its digest |
| 4 | D-315 3 cores together, a quarter of the usual share, and ours ends first |
| 5 | D-316 `statvfs` for what is free, and the sizes of the parts before the first one is sent |
| 6 | D-317 identifiers and states in the picture, numbers alone for a person. D-318 a difference waits for a person |
| 7 | D-319 `docker compose config`, and a list of what is allowed |
| 8 | D-320 a mark at the end of our line, and a new connection as the proof |
| 9 | D-322 a small shop, whose sales have numbers in a row |
| 10 | D-323 the tool chooses no port by itself |
| 11 | D-324 nothing in an app, and the masks of the jobs |
| 12 | D-313 a folder for each directory in the store of the proxy, and orders in the record |
| 13 | D-326 no proposed limit moved |
| 14 | D-325 `state` has the use, the room, the load, the certificate and the comparison. A release has the load in its record |

Beside them: D-308 what is ours, D-310 the name of the server, D-312 the certificate for an address, D-321 no scan of a shared host.

## 6. Where this plan left PLAN-13A section 3

- **The server does not get the address (3.3).** The plan wants every place to take the public address from the description, the server too, and the prompt says that the server does not change. Both cannot hold: the server refuses an address without a letter, and a test of PLAN-13 pins that. **Nothing in `src/` changed.** The proxy gives the server the name `environment.internal` and translates exactly the public address in `Host` and `Origin`. Everything else arrives as it came and is refused as before (D-310, Q-124).
- **The fence reads one thing more than its table (3.7).** `tools/map_style.py` runs on the host outside every container, and a release brings it. The fence compares it with the one of the setup.
- **The registry has 128 MB of memory in place of 256.** With 256 the seven containers together went above the 3.5 GB of section 3.5.
- **A release of the neighbour stops the next one of ours** until a person accepts the new picture. That follows from section 3.6, and it may be often: Q-125 asks how the pipeline shall live with it.

## 7. The first try

| Tool | What it really did |
| --- | --- |
| Caddy 2.11.9 | Gets a certificate for an address over IPv4 with `http-01`. It signs a private address by itself, without a word, when two sites share an issuer. Without `default_sni` a client that opens an address gets no certificate. Its log named the one who asks for the proof, and a filter stops that |
| Pebble 2.10.3 | Knows profiles and addresses |
| Docker | Takes all three limits. A container of ours ended, and the played neighbour got the memory |
| Compose | `config --format json` shows every thing of the table of the fence, and some that the table lacks: `use_api_socket`, `post_start`, and a volume whose options lead to a folder of the host |

Wrong or incomplete in PLAN-13A section 2: that Caddy fails for an address, which holds for IPv6 and port 443 and not for this way, and the point about the server in section 6.

## 8. The rehearsal

`rehearse shared` and `rehearse own` of `tools/deploy.py`, each from nothing in a new copy of the repository, on `e51171f`: **both passed**. The shared host took 826 s, and the one of its own 915 s. The two ran at the same time, so both are slower than alone. `rehearse` without a word does them one after the other.

| The rehearsal proves | What it saw |
| --- | --- |
| The neighbour is as before | 3 containers, 6 networks, 2 volumes, the images, 7 files and the keys, byte for byte, compared 16 times |
| The neighbour was never interrupted | 801 questions, one a second, and every sale has the next number. The slowest answer took 0.38 s |
| Nobody enters the neighbour | A watcher noted all that started inside its containers. It was the shop's own question for its health, and nothing else |
| The guard works | Six changes stopped the next step. A network that came in the middle of a release took it back |
| The fence works | 13 releases with the key of the pipeline were refused, and changed nothing |
| The limits work | A small disk refused `setup`, `bring`, `bring-map` and `release`. A container of ours that wanted all the memory ended, and no other one |
| The plain port | It answered the proof. Eight other requests got no byte |
| The keys | A proof, a connection and a write that broke were each put back, and the own access was proven |

**It found three faults that no test had.** All are repaired:

- The look at a host ended with an error when its oldest container publishes no port. On the owner's host this could have been the first thing to happen. Two tests read the answers of the engine to the letter now.
- An image of ours stayed on the host after the way off, 0.4 GB. It has a test now.
- With the first share of the processor, 0.3 cores, the search took 4.3 s for its first answer after a start, and the server waits 2 s. Java compiles once in place of twice now, and the search has 0.5 cores: 1.0 s. The sum is still 3.

What it cannot prove: the network and the firewall before a host, the real authority, the speed of its disk, and a neighbour that lives.

At rest ours used 1.3 GB of memory, 2 percent of one core, and 4.6 GB of disk: 2.1 in its folder with one build of the map, 0.1 in its volumes and 2.4 in its images. The way back took 12.9 s. About 150 s of each time are the download of 518 MB of images on this line, as on the first day of a host.

## 9. The host of the owner

Not named. Nothing was asked there and nothing was done there. No number of a look exists from this run.

## 10. The gate

The three conditions keep the word **Not proven**, and N-16, N-33 and N-34 are proven in the box alone. `reports/gate-g0.md` section 7 has the new evidence.

## 11. What is "not yet", and what the owner has to bring

| Not yet | What is missing |
| --- | --- |
| The look, the setup and the first release (AC-13A-q, AC-13A-r) | The name of the host for SSH, and the sentence that ours may stand beside its neighbour |
| A certificate that phones trust (AC-13A-s) | The word for port 80 of that host, the word that he read and accepted the terms of Let's Encrypt, and an address of contact. The ports 80 and 8443 open at the provider |
| The checks through the public address (AC-13A-t), and a release by itself (AC-13A-w) | The same |
| The phone (AC-13A-u, AC-13A-v) | The same, and the word for the phone on the cable, with mobile data |

With these lines the same prompt runs again, for P-13 to P-17 alone.

## 12. What stands where now

| Where | What | How it goes |
| --- | --- | --- |
| A host | Nothing | |
| The owner's computer | No container, no image and no box of this run | |
| The owner's computer | Logs and pictures of the trials under `build/`, which git ignores | Delete the folder |

Nothing that the plan started still runs. Nothing was installed.

## 13. What a later plan must know

- **PLAN-37:** the server of the environment has no way to the outside, on a shared host as on its own.
- **PLAN-41:** the fence and the guard live on the host, and only a person's `setup` changes them. The key of the pipeline can still run any image inside the limits.
- **PLAN-42:** production needs a host of its own. A shared one proves neither a scan of all ports nor the behaviour under a load, and an account that reaches Docker has every right there.
- **PLAN-43:** ours has 3 cores, 3.5 GB of memory and the last place in the queue. A load trial would measure these limits (Q-122).
- **PLAN-44:** a test app goes to a phone as a file of the job `apk` or of `build/test_apps`. A new address of the host makes every installed one useless (Q-121).

## 14. Timing

Start 2026-12-26 11:56 Damascus time. This file: the same day, 17:40. The two last rehearsals took 826 s and 915 s. No time was spent waiting for the owner after his two files came. The first run of the pipeline used 26 minutes, or 30 as GitHub counts them, with each job rounded up. The whole number is in the answer to the owner.

## 15. The host of the owner, on the branch `gate-g0-host`

Sections 1, 9, 11 and 12 describe the first run, without a host. This part takes their place for AC-13A-q to AC-13A-w.

**The environment stands on the host with D-327 to D-329, and all its trials passed.** The trial in a browser failed there once, because it looked at the map too early on a slow line: a fault of our trial, repaired and rehearsed (D-330). In the seventh run it passed. The progress log has the numbers. The pipeline is open, and so is the phone on mobile data.

| ID | Result | Evidence |
| --- | --- | --- |
| AC-13A-q | Pass | 8 cores, 18.4 GB of memory available, 62.0 GB of disk free, our ports free |
| AC-13A-r | Pass | Every step of the order, with an equal picture after each. The first `setup` failed when the connection of the owner's computer broke, and he asked for a second one |
| AC-13A-s | Pass | One order at the real authority. The certificate ends on 2027-01-02, and the proxy renews it |
| AC-13A-t | Pass | The apps and the sending on `9ec223edebab`; the maps, the ports and the browser on `818113819874`. Between them only the search changed |
| AC-13A-u | Pass | Both apps on the owner's phone, over his Wi-Fi: signed in with a code, with the first view and a street in Arabic as pictures |
| AC-13A-v | **Not yet** | Over his Wi-Fi 121 of 121 points arrived in ten minutes with the screen off. The mobile network is missing |
| AC-13A-w | **Not yet** | The pipeline is not connected. The owner left it out of the seventh run |

- **On the host now:** the folder `taxi-test`, seven containers, 1.0 GB of memory, 6.0 GB of disk, 57.4 GB free. `python tools/deploy.py take-off test <address>` removes it all.
- **On the owner's computer:** `deploy/test.local.json` and the file with the password of the team. Both are needed to go on.
- **`1f0a1b1d6e50` runs there since 2026-12-27, 14:28.** The trials of AC-13A-t ran on the versions before it.
- **From the owner's computer 8443 ends at the SSH service of the host, but only through his VPN.** On a phone with mobile data the page opens. A trial from that computer needs the host left out of the VPN.
- **Next:** the phone on mobile data, and the word of the owner for the pipeline. With his word the database was emptied on 2026-12-27, 20:23: no account, number or place of the trials is left.
- **A narrow margin:** the slowest of 15 routes took 2.39 s of the 3 s that a route may wait.
- **A slow first map:** the panel showed it 15.5 s after its page. The proxy compresses its files now (D-331). On the owner's phone the map appeared, with its last file from our server after 4.2 s. Another line, so no fair comparison.
- Rehearsals with D-331: 811 s with a neighbour, 985 s alone. The numbers and the causes are in the progress log.
