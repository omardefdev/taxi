# PLAN-13A — The test environment on a host that it shares

| | |
| --- | --- |
| Wave | 0 (Foundation). An addition to its last plan, PLAN-13 |
| Depends on | PLAN-13: the tool of the environments, the containers, the pipeline, the trials and the record of gate G0. It starts from `main` after the merge of PLAN-15 (`49148d6`) |
| Unblocks | The check of gate G0 with a real phone. PLAN-43 and PLAN-44, which need the test environment, and every later trial that runs against an environment |
| Form | An addition to a gate plan: code and tests, a rehearsal with a played neighbour on the owner's computer, and then the host itself. The proof is the pipeline, the rehearsal, the host, and a phone |
| Written | 2026-12-26 |
| Execution prompt | `docs/plans/execution/PLAN-13A-AGENT-PROMPT.md` |

## 1. Goal

The test environment runs on a host of the owner. That host belongs first to another system, which this plan calls the neighbour. Ours stands beside it: it takes a folder, a few ports and a fixed share of memory, processor and disk, and it never touches, stops, reads or asks anything that is not ours.

A person releases the first version. Then the pipeline releases `main` by itself. The team installs the two test apps on real phones, and with a phone on a cable the three conditions of gate G0 are checked. The owner alone declares the gate.

PLAN-13 built the tool for a host of its own. This plan teaches it to be a guest: a public address without a name, a certificate for that address, limits that protect the neighbour, a guard that stops the work when something of the neighbour changes, and a rehearsal with a played neighbour before the real host is touched.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/plans/PLAN-13-test-environment-gate-g0.md` with its prompt, `reports/plan13-final-report.md`, `reports/gate-g0.md`, `reports/gate-g0-review.md` | What an environment is, how a release goes, and what the gate still asks |
| `docs/dev/README.md` sections 8, 9 and 11 | The pipeline, the merge flow, and the environments with the description of a host |
| `docs/spec/02-conventions.md` section 18, `09-non-functional.md` at N-16, N-33 and N-34, `11-open-questions.md` | The environments, and the three requirements that a host proves. `Q-70`, `Q-71`, `Q-75`, `Q-104`, `Q-106` and `Q-107`, which stay open |
| `docs/DECISIONS.md` | D-230 (the phone of the gate), D-232 (the door of the team), D-233 (the test apps), D-235 to D-258 (PLAN-13), D-259 (wave 1 before the gate) |
| `tools/deploy.py` with its parts, `deploy/` with `compose.yaml`, `environments/test.env`, `host/`, `proxy/`, `registry/`, `box/` and `tests/` | The tool, what runs on a host, the proxy, and the stage `deploy` |
| `.github/workflows/ci.yml`, `tools/ci.py`, `tools/live_trial.py`, `tools/browser_trial.py`, `tools/map_trial.py`, `tools/device_trial.py`, `tools/apk_check.py` | The jobs `release`, `map` and `apk`, and the trials against an environment |
| `apps/rider`, `apps/driver`, `packages/core/lib/src/server_address.dart` | The test apps and the build value of their address |
| A look at the host on 2026-12-26, which read and changed nothing | The facts about the host below |
| The pages of Let's Encrypt and of Caddy about a certificate for an address, read on 2026-12-26 | The facts at the end of this section |

**Facts about the tool, as PLAN-13 left it**

- `main` equals `origin/main` at `49148d6`, the merge of PLAN-15, and its tree is clean. Since the merge of PLAN-13 nothing changed under `deploy/`, in the tools of the environments and in the workflows.
- The description of a host is `deploy/test.local.json`, which git ignores. It has the SSH name, the public name, the way of the certificate (`authority`, `files` or `own`), a contact, the folder (`taxi-test`), the ports `httpPort`, `httpsPort`, `publicPort` and `registryPort`, and `mayStandBeside`.
- The check before a setup reads the host and changes nothing. It asks for Linux on x86-64, Python 3.8, Docker Engine 28, Compose 2.24, 2 cores, 3.5 GB of memory and 20 GB of free disk. It refuses a host with containers of others unless `mayStandBeside` is true, and a host on which one of our ports is taken.
- Every container has a limit of its memory, of its processes and of its log. Together they may take 3.5 GB. None has a limit of the processor. The inner network has no way out, with the addresses 172.29.13.0/24.
- The proxy is Caddy 2.11.9 with the module for the limits. Its site is `https://<public name>`. Its plain port sends every request on to the public address. The way `authority` asks the authority of `deploy/environments/test.env`, Let's Encrypt, for the usual kind of certificate, with every kind of proof that the proxy knows.
- A release takes the compose file of its own version, so a commit decides what runs on a host.
- `connect-pipeline` makes a key for the pipeline, adds one line with limits to the keys of the account, and sets the secrets and the variable of the repository. The job `release` runs on `main` when that variable says yes.
- `scan` asks 1,179 ports of a host from outside.
- A test app takes the address of its server from a build value. The trials take `--environment`.
- An account that reaches Docker has every right of its host. PLAN-13 therefore asked for a host without other work, unless its owner says that ours may stand beside it.
- The record of the gate gives each of its three conditions the word `Not proven`, and D-259 lets wave 1 go on meanwhile.

**Facts about the host, from the look of 2026-12-26**

- Ubuntu 26.04 on x86-64, 8 cores with a load of about 6, 24 GB of memory of which 17 GB are available, and 8 GB of swap.
- **One disk of 145 GB, of which 14 GB were free.** That is less than the 20 GB that a setup asks for.
- Docker Engine 29.9, Compose 5.6 and Python 3.14. The clock follows a time server. A firewall of the system is active.
- The account reaches Docker and has no rights of an administrator.
- The neighbour is one compose project of 25 containers. Its own reverse proxy holds port 443 on every address, over TCP and UDP. No other port of it is open to the world.
- **Port 80 is free.** So are 8443 and, on the loopback, 5000.
- The networks of the neighbour use five private ranges. None of them is the range of our inner network.
- The engine held 170 images and 27 volumes. None is ours.
- The host has a public address of IPv6 too.
- **After the look, on the same day, the owner himself removed the images that no container used.** That freed 54 GB: the disk then had 64 GB free, the engine held 24 images, and as many containers ran as before. The removed images were eight older versions of each image of the neighbour, about 7 GB a version, and about five of the eight were less than a week old. So the free room falls again with the releases of the neighbour.

**What the owner said on 2026-12-26**

- The neighbour must not be touched and not be approached. Ours runs beside it with Docker and Compose, with a release that comes by itself.
- He has no public name for the environment: its address alone.
- The certificate comes from Let's Encrypt, whose terms he reads and accepts himself.
- A phone with Android stands on a cable at his computer, and the team has more phones with Android.

These facts were read on the pages of the tools on 2026-12-26. P-2 confirms each one with the tool itself.

- **Let's Encrypt** gives a certificate for an address since 15 January 2026. Such a certificate is of the short-lived kind alone: it lives 160 hours, and the client asks for it with the profile `shortlived`.
- The proof for an address is `http-01`, which the authority asks on port 80, or `tls-alpn-01`, which it asks on port 443. No other port serves, and there is no proof through DNS for an address.
- **Caddy** takes a profile for an issuer of the kind ACME. A report of January 2026 shows a version of that time failing for an address. Whether 2.11.9 does it is for P-2.
- The project of Let's Encrypt has a small ACME server for tests. Whether it knows profiles and addresses is for P-2.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The neighbour, and what is ours

- A host is **shared** when its description says `mayStandBeside`. Everything of this plan holds for a shared host, and a host of its own stays as PLAN-13 built it.
- What is ours on a shared host:

| Ours | How it is known |
| --- | --- |
| One folder in the home of the account | Its name in the description, `taxi-test` |
| The containers, networks and volumes of two compose projects: the environment and its registry | The label of their project |
| The images that the tool brought | The name of our registry on the loopback |
| The ports that the description names | Two for the world, one on the loopback |
| One line in the keys of the account | Its mark, for the pipeline |

- Everything else on the host is the neighbour's. The tool and the agent never do one of these to it: stop, start, restart, change, rename, remove, enter, read a log, read a file, read a setting, look into a volume, or ask one of its ports.
- No command works on everything: nothing prunes, nothing removes "all", and nothing restarts the engine or changes its settings. No package, no service, no setting of the system and no rule of the firewall changes. Nothing uses the rights of an administrator.
- One look at the neighbour is allowed, because the guard of §3.6 needs it: the list that the engine shows to every account, with a few fixed fields.
- No tracked file, no report and no log names the neighbour, its containers, its images or its address. They say "the neighbour" and give numbers.

### 3.2 What a shared host must have

| What | Least | Why |
| --- | --- | --- |
| System, engine, Compose, Python, clock | As PLAN-13 section 3.2 | Nothing of the host is upgraded for us |
| Memory | 6 GB that are available at the look, and not the whole memory `[proposed]` | Ours may take 3.5 GB, and the neighbour keeps room |
| Disk before the setup | 20 GB free, as PLAN-13 says | The images, a build of the map, and the copies of the database |
| Disk at every later step | The step leaves at least 10 GB free `[proposed]` | A full disk stops the neighbour |
| Disk of ours | At most 10 GB in all `[proposed]` | Ours stays a guest |
| Ports | The ones of §3.3 are free | The neighbour keeps its own |

- Where the host lacks one of these, the part of the host ends there, and the report gives the numbers. Nothing of the neighbour is removed to make room. Only the owner frees space.
- At the look the disk had 14 GB free, and 64 GB after the owner had removed the unused images himself. The look at the host reads the number again, and that number decides.
- The free room falls with each release of the neighbour. So the tool shows it wherever it shows what ours uses, and a step of ours that would cross the floor is refused with the numbers.

### 3.3 The ports and the public address

| Port of the host | What it is | Who reaches it |
| --- | --- | --- |
| 8443 `[proposed]` | The port of the clients: the apps, the panel, the door of the team and the tiles | The world, over IPv4 |
| 80 | The proof of the authority, and nothing else | The world, over IPv4 |
| 5000 | The registry | The host itself |

- The public address is `https://<address of the host>:8443`. Every place that names it takes it from the description: the server, the hubs, the map service, the proxy, the trials and the build value of the test apps.
- On a shared host the plain port answers the proof of the authority alone. Every other request gets no answer: the connection ends. Nothing is sent on to another address. So a person who types the name of the neighbour without `https` sees what they saw before: nothing.
- The plain port is open only where the way of the certificate needs it. With the way `files` a shared host has no plain port.
- Port 443 is the neighbour's and stays so. Ours never listens there and never asks it.
- Our ports listen over IPv4 alone, as PLAN-13 says.
- The port 80 of a shared host is taken only with the word of its owner.

### 3.4 A certificate for an address

- The public name of a description may be an address of IPv4. The way `authority` then asks for the short-lived kind, with the profile `shortlived`, and proves itself with `http-01` alone. The proxy never tries a proof over port 443.
- The authority is asked only when the owner's message says that he read and accepted its terms himself.
- The first order goes to the directory of the authority for trials, whose certificates nobody trusts. Only when that worked, the real directory is asked. A run asks the real directory at most three times `[proposed]`.
- Such a certificate lives about six days, and the proxy renews it by itself. `state` shows when the certificate ends, and says so loudly when fewer than two days are left.
- An address that changes makes every installed test app useless. A name for the environment is a question of this plan.

### 3.5 The limits of ours

| Limit | Value, `[proposed]` |
| --- | --- |
| Memory | As PLAN-13 has it: a limit for each container, 3.5 GB together |
| Processor | A limit for each container. Together at most 3 of the cores of the host |
| Share of the processor | A quarter of what a container gets by default, so the neighbour goes first when both want it |
| Who ends first | When the host runs out of memory, the system ends a container of ours before one of the neighbour |
| Disk | The two numbers of §3.2. `setup`, `bring`, `bring-map` and `release` refuse before they write |
| Logs | As PLAN-13 has it |

- The tool says for each of our containers what it uses, what all of ours use on the disk, and how much of the disk is free.
- A limit that our own work reaches is our fault, and never a reason to raise it on this host.

### 3.6 The guard of the neighbour

- Before the first change and after every step that changes a shared host, the tool takes a **picture** of what is not ours:

| In the picture | Fields |
| --- | --- |
| Each container of others | Its identifier, the identifier of its image, its state, when it started, how often it started again, and its health |
| The networks and the volumes of others | Their names |
| The ports of the host that listen | The port, and whether the world or the host alone reaches it |

- A release on the host takes both pictures itself, so the pipeline has the guard too.
- A difference stops the work: the step that runs is ended or taken back, nothing more is changed, and the record of the host and the report say so. Whether the neighbour changed by itself or through us is for the owner to judge.
- The pictures stay on the host in our folder and on the owner's computer in a folder that git ignores. A report gives numbers: so many containers of others, so many of them equal.

### 3.7 The fence of a release

- The part of the tool that runs on the host is put there by `setup`, which only a person runs. The key of the pipeline cannot change it.
- Before a container of a release starts, that part reads the compose file of the release as the engine understands it, and refuses a file that reaches beyond ours:

| Refused in a compose file | Why |
| --- | --- |
| A container with every right, with a right that PLAN-13 does not give, with a device, or with the network, the processes or the memory of the host | It could reach the neighbour |
| A folder of the host outside our own, or the socket of the engine | The same |
| A port of the host that the description does not name | The ports of the neighbour |
| A container without a limit of memory or of the processor | §3.5 |
| A project, a network or a volume with a name that is not ours | §3.1 |

- A refused release changes nothing, and the record says why.

### 3.8 The keys of the account

- The account of a shared host may serve the neighbour too. Its file of keys is the one file of the host outside our folder that the tool changes.
- The tool makes a copy first, adds exactly one line with our mark, and leaves every other byte as it was. Then it proves with a new connection that the owner's own access still works. When that fails, it puts the copy back through the connection that is still open.
- `take-off` removes our line alone.

### 3.9 No scan of a shared host

- Nothing of ours asks a port of a shared host that is not ours. `scan` asks our two ports and the hidden paths behind them, and nothing else.
- What N-16 wants to know, that no service of ours is open to the world, is read from inside: the listening ports of the picture, with ours told apart.

### 3.10 The order on the host

| Step | What | Changes the host |
| --- | --- | --- |
| 1 | The look: §3.2 and §3.3, with the numbers | No |
| 2 | The first picture | No |
| 3 | `setup`: the folder, the secrets, the registry, the images of others | Yes |
| 4 | Our images of the commit, and the password of the team | Yes |
| 5 | The first release, by a person, with a certificate of the directory for trials | Yes |
| 6 | The certificate of the real directory | Yes |
| 7 | A build of the map, made live | Yes |
| 8 | The checks from outside, through the public address | No |
| 9 | The pipeline is connected | Yes |

- After each step that changes the host comes a picture, and the comparison of §3.6.
- The first failure on the host ends the part of the host. Its cause is found in the box, and never by trying again on the host.
- What stands on the host at the end is listed in the report, with the one command that removes it.

### 3.11 The pipeline

- The pipeline is connected only after a person released once and the checks from outside passed.
- The job `release` stays as PLAN-13 built it. On the host it meets the fence of §3.7, the limits of §3.5 and the guard of §3.6, because all three live there.
- The pipeline can then run what `main` says on a host that has a neighbour. The fence is what keeps that inside ours, and the report says so plainly.

### 3.12 The test apps on real phones

- The job `apk` builds both test apps with the public address of the environment, which is a secret of the repository and stands in no log.
- A phone gets a test app from a file: by the cable of a developer, or from a person who may read the runs of the repository. `Q-106` stays open.
- A test app takes an address that is an address of IPv4 with a port, over TLS alone.
- Only Android. An app for iOS needs what the roadmap leaves to people.

### 3.13 Gate G0

- With the phone of D-230 on a cable, the two trials of PLAN-13 run against the test environment: the sign-in of both apps with the map in Arabic, and the location for ten minutes while the driver app is hidden.
- `reports/gate-g0.md` gets a new part with the three conditions, each with its word, its evidence and its day. `Proven` comes from the test environment and a phone alone. The state of N-16, N-33 and N-34 at a host of the owner stands beside them.
- Nobody but the owner declares the gate. His sentence becomes a decision.

### 3.14 The rehearsal with a played neighbour

- Before the real host is touched, the box of PLAN-13 plays a shared host. A played neighbour stands in it: a compose project of its own with a proxy on port 443, a database with a volume, networks of its own beside the range of ours, and a line of another pipeline in the keys of the account.
- A played authority stands beside the box, so the certificate for an address is rehearsed as well.
- The whole order of §3.10 runs there, and after it `back`, `clean` and `take-off`.

| The rehearsal proves | How |
| --- | --- |
| The neighbour is as before | Its containers, volumes, networks, files and its line of keys are equal, byte for byte where bytes can be compared |
| The neighbour was never interrupted | Something asks its port every second during the whole rehearsal, and no answer is missing |
| The guard works | A change that the rehearsal makes to the played neighbour stops the next step |
| The fence works | A release with each refused thing of §3.7 changes nothing |
| The limits work | A small disk refuses a step, and a container that wants too much is the one that ends |
| The plain port | It answers the proof, and nothing else gets an answer |
| The keys | The owner's access is proven, and a broken write is put back |

### 3.15 Checks

| Check | What it guards |
| --- | --- |
| The stage `deploy` | §3.3 to §3.5 and §3.7 to §3.9 with the real images: the description with an address, the plain port, the certificate with a played authority, the limits, the fence, the keys, the scan |
| A check of the code | No command of the tool and of what runs on a host works on everything, and none names a thing that is not ours |
| The rehearsal | §3.14, from nothing, as one command |
| The host itself | §3.10, with the picture after every step |
| The trials against the environment | The code of the apps, a browser, and the phone on its cable |

Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.

### 3.16 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Neighbour | النظام المجاور | What runs on a shared host and is not ours |
| Shared host | خادم مشترك | A host on which ours stands beside a neighbour |
| Picture | صورة الحال | The list of what is not ours, before and after a step |
| Fence | السياج | The check of a compose file on the host |
| Plain port | منفذ الإثبات | The port 80 of a shared host, for the proof of the authority alone |

These names are fixed: the keys of the description that PLAN-13 named, the word `shared` for a host with `mayStandBeside`, and the words of this table. The names of new keys and commands are the agent's to choose.

## 4. Deliverables

| Where | What |
| --- | --- |
| `tools/deploy.py` and its parts | The description with an address, the look with the limits of §3.2, the limits of §3.5, the scan of §3.9, and the rehearsal of §3.14 |
| `deploy/host/` | The guard of §3.6, the fence of §3.7, the floor of the disk, and the keys of §3.8 |
| `deploy/proxy/`, `deploy/compose.yaml`, `deploy/environments/test.env` | The plain port, the certificate for an address, and the limits of the processor |
| `deploy/box/`, `deploy/tests/` | The played neighbour, the played authority, and the tests of the stage |
| `apps/`, `packages/core`, `.github/workflows/ci.yml` | Only what an address in the place of a name needs |
| `docs/dev/README.md` | Section 11: a shared host from the look to the removal |
| `docs/spec/`, `docs/DECISIONS.md` | Conventions section 18, N-16, N-33 and N-34, the decisions of this plan, and the new questions |
| `reports/` | `plan13a-progress.md`, `plan13a-final-report.md`, and the new part of `gate-g0.md` |
| The host of the owner | The test environment, or "not yet" with what is missing |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-13A-a | Before any change no other plan is under way, `main` equals `origin/main` with `49148d6` as an ancestor, its last run is green, and `python tools/ci.py all` passes | The progress log |
| AC-13A-b | The first commit of the branch holds the two input files, unmodified | The hash of the commit |
| AC-13A-c | The progress log says which lines the owner's message has, with yes or no, and nothing of their content | The progress log |
| AC-13A-d | P-2 confirmed or corrected every fact of §2 that is marked for it, before anything was built on it | The progress log |
| AC-13A-e | The description takes an address as its public name and the ports of §3.3. A shared host with the way `authority` and without the plain port is refused, and so is a port that something else holds | Tests of the tool |
| AC-13A-f | On a shared host the plain port answers the proof alone, ends every other connection, and sends nothing on. With the way `files` it is not open | Tests of the stage `deploy` |
| AC-13A-g | With a played authority the proxy gets a certificate for an address, with the short-lived profile and with `http-01` alone, and renews it. A client trusts it with the root of that authority alone | Tests of the stage `deploy` |
| AC-13A-h | Every container of ours has the limits of §3.5, and the tool shows what each one uses | Tests, and the rehearsal |
| AC-13A-i | `setup`, `bring`, `bring-map` and `release` refuse before they write when the disk would fall below its floor or ours above its share | Tests with a small disk |
| AC-13A-j | The guard takes its pictures, and a changed container, volume, network or port of others stops the next step and stands in the record | Tests, and the rehearsal |
| AC-13A-k | The fence refuses each row of the table in §3.7, changes nothing then, and cannot be changed with the key of the pipeline | Tests, and the rehearsal |
| AC-13A-l | The keys of the account keep every other byte, the owner's access is proven after the change, a broken write is put back, and `take-off` removes our line alone | Tests, and the rehearsal |
| AC-13A-m | On a shared host `scan` asks our ports alone. A check of the code finds no command that works on everything | Tests |
| AC-13A-n | The rehearsal of §3.14 passes from nothing, as one command: every row of its table | The log of the rehearsal |
| AC-13A-o | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-13A-p | Every job is green on the request before the host is touched | The link to the run |
| AC-13A-q | The look at the host gave the numbers of §3.2 and §3.3, and changed nothing. Where one is missing, the part of the host ended there | The progress log, without a name |
| AC-13A-r | The environment stands on the host by the order of §3.10, each step with an equal picture after it. Or the report says "not yet" with what is missing | The record of the host |
| AC-13A-s | The public address shows a certificate of the real authority that a computer outside trusts, and `state` shows its end. Or "not yet" | The check from outside |
| AC-13A-t | Through the public address: the settings of an app, the sign-in of the panel, the door of the team with its password, a style and a tile of the live map, and the trial with the code of both apps. Or "not yet" | The logs of the trials |
| AC-13A-u | Both test apps with the address of the environment are installed on the phone of the cable, sign in with a code of the door of the team, and show the map in Arabic. Or "not yet" | The pictures of the trial |
| AC-13A-v | The driver test app sends its location for ten minutes with the screen off, over the mobile network, and the report of the server counts 95 percent or more. Or "not yet" | The report of the trial |
| AC-13A-w | The pipeline released `main` on the host by itself once, with an equal picture after it. Or "not yet" | The record of the host |
| AC-13A-x | `reports/gate-g0.md` has its new part with a word for each condition and for N-16, N-33 and N-34. Nothing declares the gate | The file |
| AC-13A-y | The request is merged with green checks, the final report has at most 200 lines and lists what stands on the host, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree, apart from input files of another plan that has not started | The links, and the final report |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| Production, its host, its monitoring and its copies | PLAN-42. This host is for the test environment alone |
| A public name for the environment, and a proof through DNS | A question of this plan. A later change of the description is enough |
| A real provider of SMS | PLAN-37. The codes come from the door of the team |
| An app for iOS, and the way of a test app to many phones | People, and `Q-106` |
| The keys that sign a release of the apps | `Q-71` |
| Anything of the neighbour: its space on the disk, its images, its proxy, its releases | Its owner |
| A scan of the host from another network | PLAN-42, for a host of its own |
| A feature of a trip | The plans of wave 1 |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-13A)`.

1. The new keys of the description and their names, and what the tool refuses in a description.
2. How the proxy ends a connection on the plain port, and how the plain port is left out where no proof needs it.
3. The played authority of the tests and of the rehearsal, pinned as every image of others.
4. The numbers of the processor for each container, inside the sum of §3.5.
5. How the tool measures what ours uses on the disk, and how each step knows what it will write.
6. What exactly a picture holds, how two pictures are compared, and where they are kept.
7. How the part on the host reads a compose file as the engine understands it, and the list of rights that PLAN-13 gives.
8. The form of our line in the keys of the account, and how the proof of the owner's access is made.
9. The played neighbour of the box: what it runs and how it is asked every second.
10. The port of the clients, if 8443 is taken on the day of the setup.
11. What the apps and their checks need for an address in the place of a name.
12. How the tool tells the certificate of the directory for trials from the real one, and how it counts its orders.
13. A limit that is marked `[proposed]` in §3.2 to §3.5 may move when P-2 or the rehearsal shows that it is wrong. It never moves to make this host fit.
14. Whether `state` and the record say more for a shared host, such as the load of the host at a release.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A mistake of ours stops the neighbour, which people use | §3.1 names what is ours. The rehearsal with a played neighbour comes first. The guard stops at the first difference, and the first failure ends the part of the host |
| The disk of the host fills again with the releases of the neighbour, and ours adds to it | The setup asks for 20 GB. Every step keeps a floor, ours has a fixed share, and the tool shows the free room. Only the owner frees space |
| The neighbour and ours want the processor together | Ours has limits and a small share, and the report gives the load at each step |
| The account has every right of the host, and so has a release of the pipeline | The key of the pipeline runs one command. The fence on the host refuses a compose file that reaches beyond ours, and the pipeline cannot change the fence |
| The keys of the account break, and nobody reaches the host | A copy, one added line, a proof with a new connection, and the way back through the open one |
| The plain port is in the way when the neighbour wants port 80 later | It is taken only with the owner's word, it answers the proof alone, and `take-off` frees it |
| The certificate lives six days, and a renewal fails | `state` shows its end, and the trials fail loudly. A name with a certificate of the usual kind is a question |
| The authority refuses, or the provider of the host closes a port from outside | The directory for trials is asked first. The report says what the owner has to open |
| The address of the host changes | Every installed test app is useless then. The question about a name stands before PLAN-44 |
| The pipeline cannot reach the host | A person releases with the same tool, and "by itself" stays open in the record |
