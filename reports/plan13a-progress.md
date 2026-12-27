# PLAN-13A — Progress log

| | |
| --- | --- |
| Start | 2026-12-26 11:56, Damascus time |
| Branch | `plan-13a-shared-host`, from `49148d6` |
| Input commit (AC-13A-b) | `8d572f5` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 to P-8 | Done, in one commit: their code stands in the same files. The checks that need a whole box come with P-9 |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Under way |

## P-0 (AC-13A-a, AC-13A-c)

| What | Found |
| --- | --- |
| The owner's lines | The host: no. Beside the neighbour: no. Port 80: no. The terms of the authority: no. The phone: no. His message held the example of the prompt with its empty place, and no line of his own. So P-13 to P-16 end as "not yet" |
| Other plans | None under way. Every branch, local and at the host of the repository, is merged into `main` |
| `main` | Equals `origin/main` at `49148d6`. Its last run, [51874516392](https://github.com/omardefdev/taxi/actions/runs/51874516392), is green in every job that ran |
| Tree | Clean, apart from the two input files of this plan. No input file of another plan lies there |
| Tools | Docker 29.9.3, Flutter 3.50.3 as pinned, .NET SDK 10.0.405, Python 3.15.3, `gh` signed in |
| Maps | Two whole builds, one of them live |
| `python tools/ci.py all` | Passed, as its four stages: `spec` 1 s, `server` 197 s alone, then `apps` 77 s and `deploy` 135 s beside each other |

The first start of this run ended at once, because the two input files were not in the repository yet. The owner then put them there. The file of the prompt is newer than the text of the first message: it names `49148d6` and the disk after the owner's own cleaning. The file counts.

## P-2 The first try (AC-13A-d)

All of it ran in scratch folders, in scratch containers and in the box of PLAN-13. Nothing of it asked the host. Its containers, its networks and the box are removed.

| Item | What the tool really did |
| --- | --- |
| Pages | Read: Caddy (the issuer ACME with `profile`, `disable_tlsalpn_challenge`, `trusted_roots`, `default_sni`, `abort`, the protocols of one server), Let's Encrypt (addresses, `shortlived`, the kinds of proof, the directory for trials, its limits), Pebble, Docker and Compose, OpenSSH. Newest stable: Caddy 2.11.9, which is the pinned one, and Pebble 2.10.3 (MPL-2.0, published by Let's Encrypt, 12.8 MB, one program) |
| Played authority | Pebble 2.10.3 knows profiles by its settings, and takes an address as an identifier. It asked `http-01` on port 80 and gave a certificate with the address as its only name, without a common name, for 160 hours. Its reuse of a proof and its refused nonces are random, and settings switch both off |
| Certificate for an address | Caddy 2.11.9 gets it with `profile shortlived` and with `disable_tlsalpn_challenge`. **It signed an address of a private network by itself instead, without a word**, as long as the site and the site for other names had the same issuer: Caddy then joins both rules and forgets for whom they are. With an issuer of its own for the other names it asks the authority. A public address does not have this fault in the code of 2.11.9, but the rehearsal and the tests use a private one |
| Client without a name | A client that opens an address sends no name in its first words of TLS. Without `default_sni` it gets no certificate |
| Renewal | With a life of 30 s and a look every 2 s the proxy renewed by itself, three times in 45 s |
| Log of the proxy | Its part for certificates writes the address of the one who asks for the proof. It gets a filter. With it no line has the address of a client |
| Plain port | `abort` ends every whole request without a byte, whatever name it has. The proxy also spoke HTTP/2 there, so the port gets HTTP/1.1 alone. What is no request at all, or one of HTTP/1.1 without a host, gets the short `400` of the library, which names nothing |
| Limits | The engine of the box takes `cpus`, `cpu_shares` and `oom_score_adj` through Compose. Ours (500) and a played neighbour (0) each wanted 700 MB of 1.1 GB: ours ended, and the neighbour got all |
| Disk | `statvfs` on the folder of the engine gives the free room without a right to look into the folder. The size of an image, `docker image inspect`, holds its packed and its unpacked form. The volumes are only seen from inside a container |
| Picture | `docker inspect --format` with fixed fields. `.State.Health` fails for a container that has no check, and `index .State "Health"` does not. A restart, a new image, a removed volume, a new network and a new port are each seen in the comparison of P-6 |
| Fence | `docker compose config --format json` with every profile shows each thing of the table in PLAN-13A 3.7 as a value. It also shows what the table does not name: `use_api_socket`, `post_start` with every right, and a volume whose options lead to a folder of the host |
| Address in an app | The check of the server address takes `https://` with an address of IPv4 and a port. The client of Dart trusts such a certificate with the right root, and refuses it with another one and with those of the system |

**Facts of PLAN-13A section 2 that P-2 corrects or adds to**

- The report of January 2026 about Caddy and an address speaks of the proof over port 443 and of IPv6. Over IPv4 with `http-01`, 2.11.9 does it.
- PLAN-13A says that the server takes its public address from the description, and its prompt says that the server does not change. **Both cannot hold**: the server refuses a public address without a letter, and a test of PLAN-13 pins that refusal for an address of IPv4. The check stays, and nothing is written in a way that slips past it. The proxy gives the server a name of its own inside, and translates exactly the public address in `Host` and in `Origin`. Everything else arrives as it came, and the server refuses it as before. What the server prints for a person, the link of `add-staff`, is translated back by the tool. This is a decision of this plan and a question for the team.
- A release brings a program that runs on the host outside every container: `tools/map_style.py`. The fence of PLAN-13A 3.7 does not name it. The fence has to look at it too, or the key of the pipeline runs what it likes.

## P-3 to P-8 What the tool and the host do now

| Step | What | Where it is proven |
| --- | --- | --- |
| P-3 | `deploy.py look`. A description takes an address of IPv4. A shared host has the port 8443, and the port 80 only when its description names it. 16 wrong descriptions are refused | `tools/tests/test_deploy_host.py` |
| P-4 | The proxy with an address, the short life, `http-01` alone, the plain port that ends every other request, the directory for trials and the real one with a count of three in seven days | `deploy/tests/test_address.py`, 10 tests with a played authority. `tools/tests/test_deploy_shared.py` |
| P-5 | `cpus`, `cpu_shares` 256 and `oom_score_adj` 500 for each container, three cores together. The floor and the share of the disk before each step that writes | `deploy/tests/test_environment.py`, `test_deploy_shared.py` |
| P-6 | The pictures and their comparison around each of eleven commands. A check of the code finds a command that works on everything, and `environment.docker` refuses to run one | `test_deploy_shared.py`, nine changes of a neighbour |
| P-7 | The fence reads the compose file with every profile, and refuses what it does not know | `deploy/tests/test_fence.py`, more than 50 refused files |
| P-8 | One line in the keys, a copy, a proof with a new connection, and the way back. A scan of our ports alone | `test_deploy_shared.py` |

The test app with an address of IPv4 and a port was built in a scratch copy and passed `tools/apk_check.py` (stage `apk`, 504 s). An app needs no change for it.

## P-9 The rehearsal with a played neighbour (AC-13A-n)

`python tools/deploy.py rehearse` does both hosts now, one after the other, and `rehearse own` or `rehearse shared` one of them. The parts of the shared host ran one by one first. What they found, and what became of it:

| Found by | Fault | Repair |
| --- | --- | --- |
| `off` | **One image of ours stayed on the host after the way off**, 0.4 GB. The list of our images took names with two or three parts, and `eclipse-temurin` has one. The room of ours was counted too small for the same reason | `deploy/host/room.py`, with a test that failed before |
| `limits` | The seven containers together could take 3.6 GB of memory, and PLAN-13A 3.5 says 3.5. The six of a release stayed below it, and the registry came on top | The registry has 128 MB in place of 256. Its program takes about 50. The fence counts it now |
| `look`, once in many runs | **The picture of the neighbour ended with an error when the oldest container of the host publishes no port.** The program cut the empty field at the end of the engine's answer. Which container of the shop is the oldest changes from run to run | `deploy/host/facts.py`. Two tests read answers to the letter, and fail five times without the repair. Until then no test had read what the engine really says |
| `trials`, once in three runs | **The search was too slow for its limit of the processor.** With 0.3 cores it was ready 57 s after a start, its first answer took 4.3 s, and the server waits 2 s for one | Without the second compiler of Java and with 0.5 cores: ready after 14 s, the first answer in 1.0 s, 74 searches in 7 s in place of 41. Registry, tiles and routes gave 0.2 cores, so the sum is still 3 |
| A look at the own diff | Two containers that help for a moment, for the hash of the password and for the size of the volumes, had not all limits of ours | One function starts them, with every limit. `environment.docker` refuses one without them, and the check of the code finds it |
| A whole run | No fault of the tool: the computer lost its wireless network from 15:53 to 16:01, and Windows then did not know the name `taxi-box.localhost`. The run ended in `drills` | The guide says so. The run was started again |
| `guard` | The rehearsal itself: a second version with the images of the first one says the wrong version, and the release goes back | It builds a real second version |
| `logs` | The rehearsal itself: it read the rules of the proxy with a container that has no limits, and the new rule of `environment.docker` refused it | It takes the same function as the tool |
| `setup`, once | The rehearsal itself: its picture met the engine while that asked the shop for its health, and said that a container of the neighbour differs. Nothing of ours was there | The picture leaves that one field out. In its place a watcher writes down everything that starts inside a container of the shop, from the first part to the last. It was seen to notice an entry, and to fail when it is gone |
| `fence`, `pipeline` | The rehearsal itself: these parts could not run alone | They make the key of the pipeline when there is none |

Every new rule was then broken once in a scratch copy outside the repository, and its tests had to fail:

| Where | Broken | Seen at first | Seen now |
| --- | --- | --- | --- |
| The guard, the room, the certificate, the keys, the description, the check of the code | 34 | 30 | 34 |
| The fence | 10 | 10 | 10 |
| The rules of the proxy | 8 | 7 | 8 |

Beside these 52, the limits of a helper, the field at the end of an answer and the watcher were each seen to fail before they were kept.

The five that nobody had seen: a container of others that is new, one that is gone, a release that does not go back at a difference, a proof of the own access that always says yes, and the certificate for a client that says no name. The proxy of the test had the public address itself, and on a host the engine sends the connections on to another one. Each has a test now.

**The last run, on `e51171f`, from nothing in two new copies of the repository.** Only documents and reports changed after it. The two hosts ran at the same time, beside each other on one computer.

| | A shared host | A host of its own |
| --- | --- | --- |
| Result | Passed, all 16 parts | Passed, all 14 parts |
| Time | 826 s | 915 s |
| The setup in it | 182 s, nearly all of it the download of 518 MB of images | 148 s, the same |
| The way back | 12.9 s | 12.0 and 14.1 s, without and with the copy of the database |
| The neighbour | 801 questions in 800 s, none without an answer, the slowest 0.38 s. Compared 16 times, byte for byte. Nobody entered its containers | There is none |
| Left on this computer | Nothing | Nothing |

An earlier whole run of the host of its own, on `9fd586e`, passed too, in 932 s.

## P-10 The apps and the jobs with an address

- No app changes. A new test in `packages/core/test/server_address_test.dart` says that a release build takes an address of IPv4 with a port, over TLS alone.
- The jobs `apk`, `release` and `map` hide the address without its port and the address of the host in their logs. GitHub hides a secret only as a whole, and a program may write a part of it.
- The trials of the apps and the one of the panel ran against `https://<address>:<port>` in the rehearsal. The two trials of a phone take the same address, and no phone was there.
- The stage `apps` passes, 59 s. A first try beside the rehearsal ended at a limit of time that the agent had set for its own command, and says nothing about a test.
- The stage `apk` passes with an address of IPv4 and a port, 216 s. It built and checked both test apps. The address is one of the range for examples, so the two files are of no use on a phone.

## P-11 The documents (AC-13A-o)

The guide has the part "A shared host" in section 11, and the words, the conventions, N-16, N-33 and N-34 have theirs. D-308 to D-326 are new, and so are Q-121 to Q-125. The checker: 24 of 24.

## P-12 The pipeline here

| Stage | Result |
| --- | --- |
| `spec` | 24 of 24 |
| `server` | Passed, 159 s, both cultures |
| `apps` | Passed, 112 s beside the rehearsals, and 59 s alone |
| `deploy` | Passed, 118 s |
| `apk` | Passed, 216 s, with both test apps |

`apps` and `deploy` ran on the final code. `server` and `apk` ran before the last repairs of the tool, which touch nothing that they read.

`git diff --stat` against `main`: nothing in `src/`, `apps/`, `docs/client/` or `docs/licensing/`. No description of a host, no picture and no key is in it. The two input files are as the owner gave them.

## The host, first run (2026-12-26, on the branch `gate-g0-host`)

The owner named the host and gave the word that ours may stand beside its neighbour, the port 80 for the proof, the word that he read and accepted the terms of the authority, and an address of contact. No phone was on the cable.

| Step | Result |
| --- | --- |
| P-13, the look (AC-13A-q) | It fits: 62.0 GB of disk free, 18.4 GB of memory available, a load of 2.4 on 8 cores, our three ports free. Docker Engine 29.9.2, Compose 5.6.1, Python 3.14.4 |
| P-13, the first picture | 25 containers, 7 networks, 27 volumes and 7 ports of others |
| P-14, `setup` | **It failed, and the part of the host ended there.** The folder, five secrets and the registry were made, and the picture after them was equal. Then the images of others travelled, 522 MB in 39 parts. After about 20 minutes the connection ended, before all of them were there |
| After it | A second look, which changes nothing: the neighbour is equal to the first picture. One container of ours runs, the registry, and it listens on the loopback alone. 61.7 GB of disk are free, and the load was 9.5 |

- The connection ended at 19:04:14, and the network of the owner's computer said at 19:04:15 that a connection of it was gone and came back three seconds later. The line sent between 0.06 and 0.3 MB in a second.
- Nothing was tried a second time on the host, as PLAN-13A 3.10 wants.
- **What the box had not shown:** there the line is fast and never ends, so the tool was never seen to lose it. It sends all parts in one connection and does not go on by itself. A second `setup` sends only the parts that are not there whole.
- P-14 from the images on, P-15, P-16 and the pipeline: not yet.

## The host, second run (2026-12-26, 19:08 to 20:03)

The owner saw that the first `setup` had failed, and asked for it once more, and then for the release, the certificate and the map. After every step the picture of the neighbour was equal.

| Step | Result |
| --- | --- |
| `setup` | Passed. 28 of 39 parts were still missing, 415 MB. All four images of others are there with their digests |
| `bring` | Passed. 102 MB in 16 parts. The version is `9ec223edebab`, the commit of `main` whose checks are green |
| `password` | Passed. It is in a file of the owner's home, and nowhere else |
| `release`, with a trial certificate | Passed in 217 s. The first proof on port 80 worked, so the port is open from outside |
| `ask-authority real` | Passed with one order. This computer trusts the certificate without any help. It ends on 2027-01-02 |
| `bring-map`, `use-map` | Passed. 733 MB in 27 parts, 18 minutes on this line. The routes and the search were away for 87.7 s |
| `state` | Seven containers of ours, 0.9 GB of memory and a tenth of a core at rest. 4.6 GB of disk are ours, and 57.3 GB are free |
| Through the public address | The settings of an app, the sign-in page of the panel, the door of the team with its password and not without it, the Arabic style, a tile of Damascus: all as they should be, each within 1.7 s. Two hidden paths are 404 |
| `live_trial.py`, the code of both apps | Passed: sign-in with codes from the door of the team, the channel, a second phone |
| `live_trial.py`, the sending | Passed: 48 points of 48, and the server has the 54 points of both phones, each once |
| `live_trial.py`, the maps | **It failed at the first search, and the part of the host ended there** |

- Not done because of that: the trial in a browser, `scan`, the pipeline. Nothing on the host changed after the failure. Only the log of our server, the log of our search and `state` were read.
- **The cause, from our own logs:** the search gave no answer within the 2 s that the server waits. It was the first question of a client, nine minutes after the start. The check of the release had asked one easy search before. `The search is ready` meant only that its port was open.
- **Found again on this computer:** with 0.12 cores the first question took 2.97 s. The search was away for 88 s on the host, and starts here within 21 s with its whole share of 0.5 cores, so it seems to get about a quarter of that there.
- **The repair, D-327:** the check of the container asks three questions like those of the server, and counts only when they come back within 5 s. The slowest search was then 1.59 s, with the same 0.12 cores. It was broken in four ways in a scratch copy, and the two new tests noticed each.
- The load of the host was 2.4 at the first look, 4.7 before our first change and about 8 at the end, on 8 cores. Ours takes a tenth of a core at rest, so the rest is not ours. What it is was not looked at, because that belongs to the neighbour.
- After the repair, on this computer: `rehearse shared` passed in 843 s and `rehearse own` in 1052 s, both from nothing and at the same time. Stage `deploy` 133 s, stage `apps` 92 s, `spec` 24 of 24. Both test apps with the public address were built and checked, 192 s.

## The host, third run (2026-12-26, 20:58 to 21:20)

The owner asked for the release of the repair, for the missing trials and then for the pipeline.

| Step | Result |
| --- | --- |
| `bring`, `release` of `f94a486f4776` | Passed, with an equal picture after each. 5 MB travelled. The release took 295 s, and the server was away for 236.3 s. The limit of N-33 is 15 minutes |
| `live_trial.py`, the maps | **It failed at the first search again, and the part of the host ended there** |
| After it | Only the logs of our server and of our search and `state` were read. All containers of ours are healthy, the neighbour is equal, and the load is 5.3 |

- **The first diagnosis was not whole.** The search was warm this time, and still the answer came too late. Both times it was the first search that this server asked after its own start, and the server is slow there too: it needs 23 s to start, and 4 s here.
- **Taken apart on this computer**, with the real search and the real server: with a small share for the server alone the first search took 1.29 s, for the search alone 1.41 s, and for both 3.31 s without an answer in time. Every later one stayed at or under 1.2 s. The first use of the code of the server and the slow search share the same 2 s.
- **What it means for a person:** the first one who searches after a new start of the server can get an empty list, once. The server says itself that the answer is not complete.
- **A way that was tried in a scratch copy alone:** the server asks the search once by itself after its start. Three times each with 0.1 cores for both, the first search went from 2.39, 2.71 and 2.43 s to 1.79, 1.79 and 1.88 s. It helps, and it is no promise for a host that is busier.
- It changes `src/`, and this plan does not. So it waits for the word of the owner. D-327 stays: without it the search was cold as well.
- Not yet: the trials of the maps, of a browser and of the ports, the pipeline, and the phone.

## The practice of the search in the server (2026-12-26, D-328)

The owner allowed this one change in `src/`, asked for its tests, and then for the release and for all that is left.

- **What it does:** after its start the server asks the search 24 fixed questions by itself, and begins again after 5 s when one has no answer in time, at most 60 times. No failure of it counts for the pause of the people or writes a warning, and no text of a question is in the log. The tests of the server switch it off, and `SearchPracticeTests` switches it on.
- **One question alone was built first and was not enough.** With 0.1 cores for each, the first search of a person took 2.47, 2.38 and 2.78 s, the last without an answer in time. The earlier 1.8 s were measured with the text of the practice itself, and so they promised too much.
- **With the 24 questions**, and texts that are not among them, each pair one after the other: 2.76, 2.78 and 2.82 s without the practice, and 0.96, 0.87 and 1.39 s with it. The practice was done 68 to 77 s after the start there.
- **What stays:** who searches before the practice is done can still get only the places of the company.
- Two slips on the way, both found by the whole stage: the practice asked for its settings too early and so hid the name of another missing one, and one test raced with its own clock.
- Each rule was broken in a copy outside the repository, in eight ways, and the tests noticed each.
- **Checks of the same commit on this computer:** stage `server` 1450 tests in each culture, 232 s. `apps` 225 s, `deploy` 116 s, `spec` 24 of 24. `rehearse shared` 949 s and `rehearse own` 1054 s, each from nothing.
- `rehearse own` stopped at its first run, in the part `secrets`. Both rehearsals had the same commit, so the first one to end removed the images that the other one still needed. That was the order of the work and not the code. The second run was alone and passed.

## The host, fourth run (2026-12-26, 22:32): the guard stopped it before its first step

- The server with D-328 is on `main` as `84f41cf462da`. **It is not on the host.** There `f94a486f4776` runs on, and all seven containers of ours are healthy.
- `state` was the only command of this run, and it changes nothing. It said: 25 containers, 7 networks, 27 volumes and 7 ports of others, and **one container of the neighbour has another start and more new starts than after our last step**.
- The number of new starts grows when the engine starts a container again by itself after its end. A person who restarts it by hand does not change that number.
- Our last step ended at 21:20 with an equal picture, and nothing of ours ran on the host between then and this look. 17.5 GB of memory were available, and the load was 5.1 on 8 cores. What ended that container was not looked at, because it belongs to the neighbour.
- **By the rule of the first sign the part of the host ended there.** Only the owner can tell whether the neighbour changed by itself. After his word: `python tools/deploy.py picture test --accept`, and then the release, the three trials and the pipeline.

## The host, fifth run (2026-12-26, 22:54 to 22:59)

The owner looked at the difference of the neighbour, accepted it, and asked for the rest. The picture was asked once more before: the same one container and nothing else.

| Step | Result |
| --- | --- |
| `picture --accept`, `bring`, `release` of `84f41cf462da` | Passed, with an equal picture after each. The release took 110 s, and the server was away for 85.5 s. The limit of N-33 is 15 minutes |
| The practice of the search, D-328 | All 24 questions had their answer at the first try, within 4.2 s after the start |
| `live_trial.py`, the maps | **It failed at the 36th search, and the part of the host ended there** |
| After it | Only the logs of our server, search and proxy were read. All containers of ours are healthy, and the neighbour is equal |

- **The practice does what it was built for.** The first search of the trial took 378 ms. In the two runs before it took 2390 and 2636 ms.
- **This failure is another one.** 35 searches had their answer, most of them within 0.2 s. The 35th took 1323 ms, and the 36th had none within the 2 s. They are number three and number one of all 62 Arabic cases by weight, both with one wrong letter.
- **What it is not, tried on this computer:** a kind that the practice left out (with such questions in the practice the times were the same), the way in which Java compiles (the present one is the cheapest, 0.1 s of a core for a wrongly spelled question), and memory on the disk (259 MB here, 250 to 282 MB there).
- **What fits:** the containers of ours have a small share of the processor on purpose, so that the neighbour goes first (PLAN-13A section 3.5). With the real limits of ours on eight cores, and one busy loop in each container of others:

| Busy containers of others | A common search, middle and slowest | One wrong letter, middle and slowest |
| --- | --- | --- |
| 8 | 0.12 and 0.72 s | 0.46 and 0.76 s |
| 16 | 0.25 and 0.61 s | 0.92 and 1.43 s |
| 24 | 0.46 and 1.38 s | 1.18 and 1.81 s |

- A single core of this computer may well be faster than one of the host. How busy the host was in that second is not known, only its load of 5.8 on 8 cores two minutes before.
- **What it means for a person:** in a busy moment a search with a typing error can show the places of the company alone. The server says that the answer is not complete.
- The section 3.5 forbids to raise a limit of ours there, and it was not raised. The 2 s are D-195 and PLAN-11 section 3, in `src/`, so a longer wait needs the word of the owner. The trial was not made easier.
- Not yet: the rest of the trial of the maps, a browser, the ports, the pipeline, and the phone.

## Four seconds for a search (2026-12-26, D-329)

The owner chose it, asked for its tests, and then for the release and for all that is left.

- The wait for a search and for the name of a point is 4 s in the place of 2. The 3 s for a route stay. An app waits 20 s for an answer.
- A new test holds the search to its own wait. The old wait, and the wait of a route in its place, were tried in copies outside the repository. Before that test the second one went unnoticed.
- **`RecordLeakTests` failed once** in the whole stage, far from this change. It plants numbers in forms and looks for them in the log, and one of them had five digits. The log has about 230 different numbers of five digits in its random trace identifiers, so one of them is the planted one in 1 of 430 runs. Thirty runs of the test alone, ten at a time, found nothing. That it was chance is likely and not proven, because the test does not print the line. The number has nine digits now, so the next failure would be a real one.
- **`rehearse shared` failed once**, at a route and not at a search: it had no answer within 3 s while the tests of the apps began on the same computer beside two rehearsals. It ran again from nothing without them, and passed.
- **Passed on this computer, for the same commit:** stage `server` 1451 tests in each culture, 141 s. Stage `deploy` 119 s, `apps` 94 s, `spec` 24 of 24. `rehearse own` 1001 s, `rehearse shared` 694 s.

## The host, sixth run (2026-12-26 23:55 to 2026-12-27 00:03)

| Step | Result |
| --- | --- |
| `state`, `bring`, `release` of `818113819874` | Passed, with an equal picture before and after. The release took 100 s, and the server was away for 73.4 s |
| The practice of the search | All 24 questions had their answer at the first try |
| `live_trial.py`, the maps | **Passed, for the first time on the host**, in 134 s. 76 searches: middle 94 ms, slowest 927 ms, none over 2 s. 15 of 15 trips in their bounds: middle 648 ms, slowest 2390 ms. No warning, and no planted text in a log |
| `scan` | **Passed**, 97 s. 8443 answers, 40 hidden paths are 404, port 80 gives no answer to anybody, and inside nothing else of ours listens for the world. The other ports of the host were not asked |
| `browser_trial.py` | **It failed at the first map, and the part of the host ended there.** The account was made and signed in through the pages before |
| After it | Only our own logs were read. The neighbour was equal after the last command |

- **The slowest route took 2.39 s of the 3 s that it may wait.** That margin is narrow, and a busy moment can use it up. The 3 s are a decision (D-195), and nothing changed there.

## The trial in a browser waits for the map (2026-12-27, D-330)

- **The cause was in our trial, and not in the environment.** It took its picture when nothing had changed for a second. The log of the server shows about six seconds between the library of the map and the file of its worker. The page stood still and empty meanwhile, and the trial looked for the credit in it.
- **It was seen again on this computer**, with every request 400 ms later and 150 kB in a second. There the old way was worse: it passed, with a grey area in the place of the map.
- The trial now waits until no request of the page or of its worker is under way, and a map without one tile fails. `rehearse shared` runs it on the slow line. No check became easier.
- **The slow line showed three faults of the first tries**, the last one in the rehearsal: the start of a worker is not the end of its file; what the browser renews behind a page must not count; and a page that is left goes on asking until the new one is there, and nobody says what became of those requests. Only the requests of the page that is there count now.
- For the third one the first explanation was wrong, the renewed tiles. The order of the events in the box showed the right one, and the whole trial passes on the slow line since then.
- Once in about seventy pages the browser had no picture and said `Internal error`. It is asked again within the same minute.
- Fifteen new tests. Twelve breaks in copies outside the repository, and each is noticed.
- **Passed on this computer:** the whole trial on the fast line and on the slow one, with a look at both maps. Stage `deploy`, stage `spec`. `rehearse shared` failed once by the third fault. From nothing again it passed in 687 s.
- **`rehearse own` failed once, and not by this change.** Eight of its fourteen parts had passed, the trial in a browser among them. Then this computer lost its wireless network from 01:20 to 01:44, and without a network Windows does not know the name of the box: `getaddrinfo failed`, a known one in the guide. From nothing again it passed in 839 s.
- **A finding beside it, not repaired:** the part `secrets` does not run without `team` and `drills` before it in the same call, because it takes a link and a key from them. The message does not say so.
- Not yet: this trial on the host, the pipeline, and the phone. The host waits for the word of the owner.

## The host, seventh run (2026-12-27, 04:22 to 04:25)

The owner asked for the trial in a browser alone, and not for the pipeline.

| Step | Result |
| --- | --- |
| `state` | `818113819874` runs, all containers of ours are healthy, and the neighbour is equal |
| `browser_trial.py --environment test` | **Passed**, 89 s. A staff member set an account up and signed in through the pages. `/admin/map` has its map in Arabic and in English, and both pictures were looked at. 49 requests: 43 to the one public address, 12 of them for tiles, and 6 for pictures inside a file of the library. No breach of the content policy |
| `state` after it | The same version, all healthy, and the neighbour is equal. A load of 7.4 on 8 cores, 17.2 GB of memory available |

- **The first map was there 15.5 s after its page**, and the second one, with the files in the browser, after 0.7 s. In the box it is 1.0 s. The way from the owner's computer to the host is a part of that, and how large a part was not measured.
- Nothing was released and no setting changed. The staff account of this trial stays in the environment beside the one of the failed trial, and `reset` removes both.
- **AC-13A-t has all its parts now, on two versions:** the apps and the sending passed on `9ec223edebab`, the maps, the ports and the browser on `818113819874`. Between them only the search changed (D-327 to D-329).
- Not yet: the pipeline, which the owner left out of this run, and the phone.

## The port of the clients leads elsewhere (2026-12-27, seen at 09:44)

- **From the owner's computer nobody reaches the environment since then.** A connection to 8443 of the public address ends at the SSH service of the same host: it says so by itself, and has the same key. At 04:24 the trial in a browser still went through. At 10:32 it was unchanged.
- All containers of ours are healthy, the port still listens for our proxy, and `state` calls the neighbour equal. The record of the host has nothing of ours between the trial and this look.
- **Likely, and not seen:** a new rule that forwards the port, in the firewall of the host or at its provider. To read it takes the rights of an administrator, so it is the owner's to look. The guard compares the engine and the ports that listen, and not the firewall, so it cannot notice this.
- About fifty connections of ours broke at that service before the cause was known. Whether the port is as wrong from another network was not tried.

## The files of the map are compressed (2026-12-27, D-331)

The owner asked why the first map took 15.5 s, and then for the repair, without a release.

- **The cause:** the library of the map went out whole, 1.62 MB, and neither the server nor the proxy compressed it. The log of our server shows 9.4 s between the start of the library and that of its worker file, so the line gave about 115 kB in a second. Why the line is so slow was not found.
- **Measured on this computer** with that line and 150 ms for each request, three times each, from the request for the page: 18.7 s as it was, 8.0 s with gzip, 7.8 s with an earlier start of the library as well. The last one was left out.
- **The first numbers of this measurement were wrong and are not used:** the page of the trial gave 404 for the worker file, so no map came.
- The proxy compresses `/admin/files/` alone, and only the answer 200. One new test asks eleven other addresses that must stay whole. Another one compares the three real files behind the real server. Six breaks in copies outside the repository, and each was noticed.
- **Passed on this computer, for the same commit:** stage `deploy` 116 s, `spec` 24 of 24. `rehearse shared` 811 s: on its slow line the map was there 7.5 s after the page, and the same line without a proxy gave 14.1 to 14.5 s before. `rehearse own` 985 s.
- Not on the host: it runs `818113819874` without this.

## The port was never wrong on the host (2026-12-27, 11:04 to 14:20)

- The owner asked for the port to be put right. So commands beside the tool ran on the host this once, with the rights of an administrator, and they only read. Nothing changed there.
- **No rule of the host redirects 8443.** The one rule that names it is the engine's, and it leads to our proxy. Five connections that the owner's computer sent to 8443 arrived at the network card already addressed to port 22.
- **It is the way through the VPN of that computer.** On a phone with mobile data the sign-in page opens, as the owner says. Through a second server of the VPN the port still answered as the SSH service. Why the VPN does this was not found, and the night before the same way worked.
- So the guess of the section above, a rule of the firewall or of the provider, was wrong.
- **What follows:** a release goes over SSH and works. A trial from this computer through the public address does not, until the owner leaves the host out of the VPN.

## The host, eighth run (2026-12-27, 14:26 to 14:30)

The owner asked for the release of the compressed files, and looks at the map on his phone himself.

| Step | Result |
| --- | --- |
| `state` before | `818113819874`, all healthy, the neighbour equal |
| `bring` of `1f0a1b1d6e50` | Passed, 61 s. 5 of 16 parts were missing there, 5 MB. The neighbour equal |
| `release` | Passed, 101 s, and the server was away for 80.8 s. The neighbour equal |
| `state` and our logs after it | All healthy, the neighbour equal, and the search answered the practice at the first try. No warning of the server |

- The images differ from those of the two rehearsals in nothing but the version: only reports changed between the commits.
- **Not tried on this version:** the trials of the apps, of the maps, of the ports and in a browser, because they go through the public address. How long the first map takes there now is not measured.

## The map of the panel on the owner's phone (2026-12-27, 18:32 to 18:41)

The owner opened the panel of `1f0a1b1d6e50` in the browser of his phone, and says that the map appeared. An account of its own was made for it through the tool, with a role that only reads. He set it up and signed in through the pages.

The log of our server, read through the tool, has his first map. The times count from the request for the page:

| What | After |
| --- | --- |
| The page is made | 0.5 s |
| The file of the worker, the last one that the page takes from our server | 4.2 s |
| From the start of the library to that of its worker file | 2.5 s, and in the seventh run 9.4 s |

- **The moment when the map stood there was not measured.** The style, the letters and the tiles come after the worker file and do not pass our server, and the owner gave no number.
- **The two runs are no fair comparison:** the line of a phone against that of the owner's computer through his VPN. How much of the gain is the compression is not known.
- 400 lines of the log, from 18:32 to 18:42, have no warning and no error.
- **This is not AC-13A-u:** it was the panel in a browser, not the test apps, and nobody kept a picture. The three conditions of the gate stay as they are.
- The account stays in the environment beside the two of the trials, and `reset` removes all three.

## The test apps on the owner's phone (2026-12-27, 19:27 to 19:57)

The owner put his phone on a cable: a Xiaomi with Android 16. Both test apps carry the public address, and the server was `1f0a1b1d6e50`. He asked for the last run over his Wi-Fi.

| Run | Rider app | Driver app |
| --- | --- | --- |
| First, asked for mobile data | Signed in with a code over mobile data. The map was there, and the part failed: a video in a small window moved over it | The trial stopped with an error: it read the code before the app had asked for one |
| Second, asked for mobile data | Not installed: nobody answered the question of the phone in time | Passed, with two pictures. The phone went back to its Wi-Fi as this part began, so its map most likely came over the Wi-Fi |
| Third, asked for mobile data | Signed in, and the page after it came too late for the trial. The phone was on its Wi-Fi again | Not run |
| Fourth, with `--any-network`, over the Wi-Fi | Passed, with two pictures | The location for ten minutes, below |

The four pictures show Aleppo in the first view of D-229 and a street, with joined Arabic names. The owner saw the map in both apps too.

| The location over the Wi-Fi, with the screen off, 19:45:15 to 19:55:20 | |
| --- | --- |
| Points | 121 of 121, 100.0 percent. The limit is 95 |
| Delay | 0.7 s for half, 1.3 s for 95 percent, 11.9 s at most |
| Gaps longer than 7.5 s | None |
| In the whole trial | The app recorded 139 points and sent 139, and the server has 139 |

- **AC-13A-u passes. AC-13A-v does not yet:** it asks for the mobile network.
- **The phone was charging on its cable.** Android saves less then, so a phone on its battery may send worse. That was not tried.
- **Three faults of our trial are repaired.** It waits for the page of the code before it reads one. A missing code fails one part and not the tool. The trial of the maps asks for the network again at its end (D-332). Each has a test that failed without its repair.
- The environment took all of it without a warning in 3,500 lines of our log. The neighbour was equal after every step. Both apps are off the phone.
- **One code was asked for by hand** in the first run, at 19:28:52, for a number that the trial did not choose. Nobody signed in with it, and nobody read the number. It may be a real one, which the environment must not have. It stays there until a `reset`, and so do the places of the ten minutes, which are those of the owner's phone.

## The database of the test environment is empty (2026-12-27, 20:03 to 20:25)

The owner asked for all accounts and places of the test environment to go for good, and for no new trial now.

- **First in the box.** The reset had passed on a host of its own, and never beside a neighbour. `rehearse shared` has the part `reset` now: a driver, a place and a requested code are there before it and gone after it, and nothing else of ours changes. With a reset that does nothing the part failed, as it should. It ran with `look`, `setup`, `release`, `authority`, `maps` and `off`, in 594 s: the neighbour was asked 537 times, and no answer is missing. The other parts did not run again.
- **Then on the host:** `reset`, 67 s as seen from the owner's computer. The neighbour was equal before and after it.
- **What went:** the whole database, with the accounts of the staff, the riders and the drivers, the places of the owner's phone, and the number that somebody typed by hand. The copies of the database that the releases had made went too. The codes in the memory of the server went with its new start.
- **Looked at after it:** the page of the codes shows no number, and the list of the places has none. The panel, the settings of an app and the style of the map answer through the public address. All services are healthy, and 400 lines of our log have no warning.
- **What stays:** `1f0a1b1d6e50`, the map, the certificate, the secrets and the password of the team. No version before this one can bring the old data back.
- Nobody has an account for the panel there now. `add-staff` makes the next one.
