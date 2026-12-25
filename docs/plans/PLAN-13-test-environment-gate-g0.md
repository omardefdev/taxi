# PLAN-13 — The test environment and gate G0

| | |
| --- | --- |
| Wave | 0 (Foundation). The last plan of the wave, and its gate |
| Depends on | PLAN-04 to PLAN-12. It starts from `main` after the merge of the owner's answers before this plan (`58e3fd4`) |
| Unblocks | Wave 1, which the roadmap opens after gate G0. PLAN-17 (Redis as one more container), PLAN-37 (a real provider of SMS), PLAN-41 (security), PLAN-42 (production), PLAN-43 (load) and PLAN-44 (the field trial with the test apps) build on the environment |
| Form | Gate plan: code and tests as in the build phase, and what the roadmap gathers at a gate: the deployment, the live acceptance and an independent review. The proof is the pipeline, a rehearsal on the owner's computer and, with a host and a phone of the owner, the test environment itself |
| Written | 2026-12-24 |
| Execution prompt | `docs/plans/execution/PLAN-13-AGENT-PROMPT.md` |

## 1. Goal

The system runs somewhere else than on a developer's computer for the first time: one image of the server, a reverse proxy, the database and the three services of the maps, started from a registry of our own on a host that needs nothing but Docker. A change that reaches `main` reaches that environment by itself, and the version before it comes back with one command. Then the gate of the foundation is checked there: both apps sign in with a code, a phone shows the map of the governorate in Arabic, and a location arrives while the driver app is hidden.

This plan builds no feature of a trip. It builds no production, no monitoring, no backup, no real SMS and no Redis. Each of them comes with its plan and finds its place prepared here.

The agent can build and rehearse all of it on the owner's computer. The gate itself needs what only the owner has: a host with a public name, the decision about its certificate, and a phone. Without them the plan ends with everything built and rehearsed, and with the gate open.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «البنية التشغيلية والنشر» with its tables of the containers and of the servers, «خطة الاختبار», and the package «الأساس» in «خطة العمل» |
| `docs/plans/ROADMAP.md` | The sentence about gate G0, the row of PLAN-13, the rule that no wave starts before its gate, and «طريقة العمل»: what a gate plan gathers, and what the agent does not do alone |
| `docs/spec/09-non-functional.md` | N-16, N-33 and N-34, which name this plan. N-09, N-14, N-15, N-29, N-30 and N-41, which it touches |
| `docs/spec/02-conventions.md`, `00-overview.md`, `11-open-questions.md` | Sections 5, 10, 13, 14, 15, 16 and 17 of the conventions. The closed `Q-73`, `Q-74`, `Q-83`, `Q-86`, `Q-98` and `Q-99`. The open `Q-70`, `Q-71`, `Q-75`, `Q-78`, `Q-79` and `Q-84`, which this plan leaves open |
| `docs/DECISIONS.md` | D-228 to D-234, the owner's answers before this plan. D-016, D-102, D-125, D-128, D-133, D-135, D-164 and D-195 |
| `docs/dev/README.md`, and the final reports of PLAN-05 to PLAN-12 | Sections 2, 6, 8, 9 and 10 of the guide. What each report tells this plan |
| `src/Taxi.Host`, `src/Taxi.Modules.Messaging/Api/SmsPage.cs`, `src/Taxi.Modules.Identity/Infrastructure/ConfiguredKeys.cs`, `db/bootstrap.sql`, `compose.dev.yaml`, `maps/compose.yaml`, `maps/martin.yaml` | The start of the server, its commands and its settings, and the two compose files of a developer |
| `tools/ci.py`, `tools/maps.py`, `tools/live_trial.py`, `tools/device_trial.py`, `tools/map_trial.py`, `tools/browser_trial.py`, `tools/apk_check.py`, `.github/workflows/ci.yml` | The pipeline, the tool of the maps, and the trials that this plan teaches to speak to an environment |
| `apps/rider/android`, `apps/driver/android`, `packages/core/lib/src/server_address.dart` | The identifiers, the names and the build value of the address |
| The pages of the proxy, of its module for limits, of the registry, of the images of .NET, of Martin, of GitHub Actions, of Let's Encrypt and of the flavours of Flutter, read on 2026-12-24 | The facts at the end of this section |

**Facts**

- `main` equals `origin/main` at `58e3fd4`, the merge of the owner's answers before this plan. The merge of PLAN-12 stands before it.
- The owner named the governorate of Aleppo (D-228) and left the other answers to the agent: the first view of a map (D-229), the phone of the gate (D-230), 30 code requests of one address in 10 minutes (D-231), `/dev/sms` behind the access control of the proxy (D-232), the test app with `.test` (D-233), and 300 new connections of one address to the hubs in a minute (D-234).
- The repository has no image of the server, no proxy and no file for a host. Its two compose files are for a developer: the database, and the maps with their images pinned by digest.
- The server knows `Development` and `Production` by name. The tests call a third environment `Staging`: there the server does not migrate by itself and has no page of the description, and `/dev/sms` answers 404, which D-232 changes. Only `Production` refuses the test provider of SMS and the commands `add-driver`, `send-test-event` and `location-report`.
- Outside `Development` the server does not start without these settings: the connection to the database, the signing key, the key of the panel, the addresses of the route service and of the search service, the address of the map service as a client reaches it, and the first view.
- The server takes the address of the connection for the address of the client, and writes it into the audit log. The hub of the panel compares the site of a browser with the scheme and the host of the request. Behind a proxy both are wrong until the server believes the proxy.
- The server answers under `/api/v1/`, `/hubs/` with WebSockets alone, `/admin/`, `/health` and `/health/ready`, and in `Development` under `/dev/sms` and the page of the description.
- The map service answers more than a client needs: a client needs `/style/`, `/font/`, `/<build>` and `/<build>/{z}/{x}/{y}`, and the service has also `/catalog`, `/_/metrics`, `/ogc` and a web page. The route service and the search service need no port that others reach. The three need about 1.5 GB of memory together.
- PLAN-12 found: with exactly `Cache-Control: must-revalidate` on the two styles, a phone draws the live build at each opening.
- The earlier reports ask this of the proxy: WebSockets over HTTP/1.1 for the three hubs, and a quiet connection that lives longer than 15 seconds; the scheme and the host of the browser for the hub of the panel; a body of 256 KiB on `/api/v1/driver/locations`; `Retry-After` as the server sent it; a limit of the attempts at the sign-in and the setup of the panel per address; `Access-Control-Allow-Origin` of the map service as it is; and a log without a body, without `Authorization` and `Cookie`, without the query of `/api/v1/maps/`, without a setup link, and without a line that joins a client with a tile.
- An app gets the address of the server from the build value `TAXI_SERVER_URL` (D-125), and only a debug build takes one without TLS. The identifiers are `dev.taxi.rider` and `dev.taxi.driver`. A release is signed with the debug key until the keys of `Q-71` exist. The stage `apk` builds debug builds and gives Gradle a property through Flutter.
- The trials start a server of their own on the developer's computer and read a code at its `/dev/sms`: `tools/live_trial.py` with the code of the apps, `tools/device_trial.py` and `tools/map_trial.py` with a device on a cable, `tools/browser_trial.py` with a browser.
- In the request of PLAN-12 the job `server` took 9:41 and 12:33 of its 20 minutes. Its report asks to divide the job before a plan adds tests of the server.
- The repository is private and `main` is not protected, which fits the free plan of its host.
- On the owner's computer stand two whole builds of the map, `syria-2026-12-22`, which is live, and `syria-2026-12-22-2`, each about 0.7 GB with the program of the search. The services are stopped. The emulator `Medium_Phone` has Android 17. The owner has named no host and no real phone so far.

These facts were read on the pages of the tools on 2026-12-24. P-2 confirms each one with the tool itself.

- **Caddy** is a web server with a reverse proxy, under Apache-2.0. The newest release that was seen is 2.11.9 of 5 November 2026, and its line 2.11 had several security releases in 2026. Its project publishes an image, and a variant of it that builds Caddy with modules.
- Its standard build gets a certificate through ACME by itself and keeps it in a folder that must stay. It has an authority of its own for a name that is not public. It asks for a user name and a password and holds hashes. It writes no line for a request unless a site asks for that, its log can delete fields, and it hides `Authorization` and `Cookie` by default.
- The standard build has no limit of requests. The module `github.com/mholt/caddy-ratelimit`, under Apache-2.0 and outside the organisation of Caddy, counts in a window that slides: a zone has a key, a number of events and a window. Above the number it gives the error 429 to the error routes of the site and sets `Retry-After`. Its page shows no numbered release.
- **HAProxy** gets certificates through ACME since 3.2 and, without a helper, holds a new one in its memory alone. **nginx** has a module for ACME, and a thread of its forum says that its published image lacks it. Both count requests per address without a module.
- **The images of .NET 10** come from `mcr.microsoft.com/dotnet`, and their plain tags are Ubuntu. Each has the user `app` with the number 1654, and the server listens on port 8080 there. The chiseled variants have no shell and run as that user. Of them only the one with `-extra` has the culture data and the time zones.
- In ASP.NET Core 10 the list `KnownNetworks` of the forwarded headers is obsolete, and `KnownIPNetworks` takes its place. Headers of a proxy that is not listed are ignored.
- **Martin** writes the addresses of the tiles into a description from `X-Forwarded-Proto`, `X-Forwarded-Host` and `X-Rewrite-URL`, or from its option `base_path`. It checks no host name and speaks no TLS.
- **The registry** of the Distribution project has the image `registry:3`. It brings no tool that writes a password file.
- **Let's Encrypt** gives certificates for six days, and for an address without a name, since 15 January 2026, through its profile `shortlived`. Its subscriber agreement 1.7, in force since 4 June 2026, asks a subscriber to warrant that it is not in a country under comprehensive sanctions of the United States. A thread of its forum reports a refused request for a name under `.sy`. Which countries the agreement means today, and whether it touches the company, the owner reads himself. This is no legal opinion.
- **GitHub:** a private repository on the free plan has secrets and variables for its pipeline. It has no environments and no required reviewers.
- **Android** refuses a product flavour whose name begins with `test`. Flutter builds a flavour with `--flavor` and gives Gradle a property with `--android-project-arg`.
- A Docker engine that runs inside a virtual machine, as on Windows, may not see a tunnel that listens on the side of Windows.
- A proxy that is built with a module needs the module servers of its language at the build, and not every network reaches them.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 Three environments, one set of images

An environment is one running copy of the system with its own data, its own secrets and its own address.

| Environment | Name for the server | Where | Built by |
| --- | --- | --- | --- |
| Development | `Development` | A developer's computer | As today |
| The test environment | `Staging` | One host | This plan |
| Production | `Production` | PLAN-42 decides | PLAN-42, with the files of this plan |

- Environments differ in their settings and their secrets, never in their images. The image of the server that production gets is the one that the test environment ran: the same bytes, with the same digest.
- What the server does depends on the name alone:

| What | `Development` | `Staging` | `Production` |
| --- | --- | --- | --- |
| Migrates by itself at its start | Yes | No | No |
| Makes its own keys when none is set | Yes | No | No |
| The description of the interface as a page | Yes | No | No |
| `/dev/sms` (D-232) | Yes | Yes, and the proxy asks for the password of the team before it | Never |
| The test provider of SMS | Yes | Yes | Refused at the start |
| `add-driver`, `send-test-event`, `location-report` | Yes | Yes | Refused |
| The trial page of the map of the panel | Yes | No | No |
| Believes what a proxy says about the client (§3.6) | Never | Its own proxy alone | Its own proxy alone |

- The test environment has no data of real people: its numbers and its names are made up (D-232). One thing in it is real: where a phone of the team was during a trial. The reset of §3.11 removes that.
- Nothing has to survive in the test environment, and it has no backup.
- One server of the application runs in an environment.

### 3.2 The host of an environment

- A host is a 64-bit Linux computer for x86-64 with Docker Engine and its Compose, an SSH server, Python 3.8 or later, a clock that is right, and a public address that lets the ports 80 and 443 in. The test environment needs 2 cores and 4 GB of memory, as BUILD-PLAN says. This plan adds 40 GB of disk to that.
- We install nothing on a host. Everything of ours is in containers, in one folder, and in the lines of one account for SSH. What a host needs with the rights of an administrator, its owner does.
- A host is ours alone. The tools touch only what they made there, and they stop before a host that runs other work, unless the owner said in words that ours may stand beside it.
- One command takes an environment off a host again: its containers, its volumes, its folder and its lines of the account, and nothing else.
- Where the host of the test environment stands is the owner's choice. This plan touches neither N-41 nor the open decision about the place of production. This is no legal opinion.
- No tracked file names a real host: no address, no name, no account. The pipeline knows where the test environment is from variables and secrets of the repository, whose names begin with `TAXI_TEST_`. A developer knows it from a file that git ignores.
- What every test environment has in common stands in tracked files under `deploy/`: the containers, the limits, and the first view of D-229.

### 3.3 The image of the server, and the version

- One image holds the server. One file under `deploy/` builds it from the repository: with pinned images below it, with packages in locked mode, and without running the tests, which the pipeline ran.
- It runs as a user that is not root, with a file system that it cannot write, and without a capability of Linux. It has the culture data that Arabic needs. It holds no secret, no setting of `Development`, no source and no test.
- It listens on one port inside the environment and speaks no TLS there. TLS ends at the proxy.
- The version of a build is the commit of the repository that it was built from. The image carries it as its tag and in its labels, with the whole commit and the time. The server writes it into its log at the start and gives it at `/health`, which nobody outside the environment reaches.
- One commit gives one version on every computer. A build from a tree with changes says so in its version, and only the rehearsal releases such a build.
- On the signal of a stop the server ends its open requests and then itself, within the time that the environment gives it.

### 3.4 The containers and their networks

| Container | What it is | Reached by |
| --- | --- | --- |
| The proxy | §3.5 | The world, on the ports 80 and 443 over TCP |
| The server | The image of §3.3 | The proxy |
| The database | PostgreSQL with PostGIS, the image that `compose.dev.yaml` pins, with a volume | The server |
| The map service | Martin, with the tiles, the styles and the fonts | The proxy |
| The route service, the search service | OSRM and Photon, on the live build | The server |
| The registry | §3.8. It stands beside the environment and outlives it | The host itself, on its own loopback |

- Only the proxy has a port that the world reaches. The other containers of the environment stand on a network that has no way to the internet and none from it (N-16).
- Each container comes from an image with a digest, starts again by itself after a failure and after a start of the host, says when it is ready, has a bound for its memory and for its log, and gives up every right that it does not need.
- An image has one pin in the repository. A check fails when two files name different digests for one image.
- The server starts when the database is ready and the migrations of §3.9 have run. The three services of the maps start by themselves: without them the server answers as PLAN-11 says.
- Redis comes with PLAN-17 and the monitoring with PLAN-42. The guide says where a new container goes.

### 3.5 The reverse proxy

The proxy is the only door of an environment.

| Public path | Goes to | For |
| --- | --- | --- |
| `/api/v1/…` | The server | The apps |
| `/hubs/…` | The server, as WebSockets | The apps and the panel |
| `/admin/…` | The server | Staff |
| `/tiles/style/…`, `/tiles/font/…`, `/tiles/<build>` and `/tiles/<build>/{z}/{x}/{y}` | The map service, without `/tiles` | The apps and the panel, with `GET` and `HEAD` alone |
| `/dev/sms` | The server, after the password of the team | The team, in the test environment alone |
| Everything else | Nobody: 404 from the proxy | |

- "Everything else" includes `/health`, the description of the interface, the root, and every other path of the map service, such as `/catalog`, `/_/metrics`, `/ogc` and its web page.
- **TLS.** Every answer with content goes over TLS on port 443. Port 80 leads there, and serves the proof that a certificate authority asks for. Old versions of TLS are off, and the proxy tells a browser to come back over TLS alone.
- **The certificate** comes in one of two ways, and the owner chooses: from a public authority through ACME, whose terms he accepted himself, or as two files that he brings. The rehearsal uses an authority of the proxy's own, which only its checker trusts.
- **To the server** the proxy gives the address of the client, and the scheme and the host that the client used. It replaces what a client sent under these names.
- **WebSockets.** The three hubs connect over HTTP/1.1, and a quiet connection lives for 60 seconds at least.
- **Bodies.** The proxy passes a body of 256 KiB to `/api/v1/driver/locations`, and refuses one above 1 MiB anywhere, until a later plan needs more.
- **Limits**, each counted per address of a connection, in a window that slides:

| Limit | Counts | Number |
| --- | --- | --- |
| D-231 | `POST /api/v1/auth/otp/request` | 30 in 10 minutes |
| D-234 | New connections to `/hubs/…` | 300 in one minute |
| The sign-in of staff | `POST` to the sign-in and to the setup of the panel | The agent's number (§7 item 7) |
| The door of the team | Requests to `/dev/sms`, a page that reads itself again every 3 seconds | The agent's number (§7 item 7) |

- A way of counting that lets twice the number through in its window is not this limit. The counts live in the memory of the proxy, and a start of the proxy forgets them.
- **Its own answers.** What the proxy answers by itself under `/api/` and `/hubs/` is a problem document of conventions section 5, in Arabic unless the request asks for English, with a trace number of the proxy: 429 `common.rate_limited` with `Retry-After` in seconds, 413 `common.payload_too_large`, 404 `common.not_found`, and `common.temporarily_unavailable` with `Retry-After` while the server does not answer. Under `/admin/` it is a short page in both languages. An app never meets an answer that it cannot read.
- **The map.** The two styles leave with exactly `Cache-Control: must-revalidate`. The description of a build is kept for a short time, and tiles and glyphs for a long one, because the name of a build is never used twice. `Access-Control-Allow-Origin` of the map service stays as it is. The description names the tiles with the public address.
- **The door of the team** asks for a user name and a password over TLS. The proxy holds a hash of the password and nothing else.
- **Its log** has no line for a request. It has the start, the certificates and the failures. No line holds an address of a client, a path with a query, a header or a body, also while a service behind the proxy is down. So no place, no search, no token and no setup link can stand there, and no line joins a client with a tile.
- The interface that changes a running proxy is closed.
- The first candidate is Caddy with its module for the limits, built into an image of our own, with every part pinned by a hash (§7 item 1).

### 3.6 Who the client is, behind the proxy

- The server believes the address of the client, the scheme and the host only from the proxy of its own environment, and from one hop. `Development` believes nobody.
- A request that reaches the server another way keeps the address of its connection.
- Outside `Development` the server answers under the public name of its environment alone. What the environment itself asks at `/health` is the one exception.
- So an entry of the audit log names the address of the person, the hub of the panel accepts the browser of the public address and refuses another site, and the cookies of the panel keep the form of D-102.

### 3.7 The secrets of an environment

| Secret | Made by | Lives |
| --- | --- | --- |
| The passwords of the database: of its administrator and of the role `taxi_app` | The setup of the host | In the folder of the environment on the host |
| The signing key and the key of the panel | The same | The same |
| The password of the team | The same | As a hash with the proxy. As text in a file of the person's own computer, outside the repository |
| The key of the pipeline | The person who connects the pipeline | Its private half in the secret store of the repository and on that person's computer, outside the repository. Its public half in the account of the host |
| The key of a certificate, and the account at an authority | The proxy | In the volume of the proxy |

- A secret is made on the host from the random source of the system, and stays there. It is in no image, no tracked file, no record, no log and no output of a tool.
- A container gets a secret as a file, and not as a value of its environment. A listing of the containers shows none.
- The folder of the environment is closed to every other account of the host.
- A tool that hands a secret to a person writes it into a file outside the repository and prints the path alone.
- How a key changes is in the guide since PLAN-05 and PLAN-06. Who keeps the keys of production is `Q-75` and `Q-79`.

### 3.8 The registry, and the images of others

- An environment runs images from a registry of our own (N-34). Until PLAN-42 decides where it stays, it runs on the host of the test environment, beside the environment.
- The registry listens on the loopback of its host alone. Whoever can use the SSH account of the host can reach it, and nobody else. It has no public address and no password of its own.
- It holds our images under their version, every image of others that the environment runs under the digest that the repository pins, and the builds of the map (§3.10).
- A host pulls from its own registry alone. Even the image of the registry reaches a new host through the SSH connection.
- A build needs the outside world: the images below ours, and the packages. A release does not. N-34 is about the release, and the drill of §3.14 proves it.
- The tool keeps the registry small: what the releases of the record and the live builds name stays, with a few versions before them.

### 3.9 A release, the way back and the record

A release brings one version to one host: our images of that version, and the files under `deploy/` of the same commit.

| Step | What happens |
| --- | --- |
| 1 | The images of the version are in the registry of the host, with the digests that the build named |
| 2 | A copy of the database is taken |
| 3 | The server stops. The proxy answers `common.temporarily_unavailable` |
| 4 | The migrations run with the new image, as `Taxi.Host migrate` |
| 5 | The new server starts and says that it is ready |
| 6 | A check asks it from inside, and through the proxy as a client does |
| 7 | The record gets its line |

- A release that fails in step 4, 5 or 6 goes back by itself: to the images of before and, when step 4 ran, to the copy of step 2. The environment does not stay without a server because of a release.
- **The way back** is one command. It brings the release of before: its images and its files. It brings the copy of the database only when the person asks for that, because the test environment then loses what was written since. It takes less than 15 minutes (N-33), and the drill measures it.
- A migration is reviewed as SQL in its request, as `tools/db.py check` holds it since PLAN-04. The record names the migrations that a release ran.
- **The record** is a file of the host with one line for every release and every way back: the time, the version, the digests, the migrations, whether the pipeline or a person asked, the pause in seconds, and the end. It holds no secret. One command shows it.
- One release runs at a time.
- **The key of the pipeline** can bring images, ask for the release of a version that is in the registry, and read the record. It can do nothing else on the host: no shell, no command of §3.11, no file.
- On `main` the pipeline releases by itself, after every check of the commit is green. A person can release any commit on demand, and the record marks that.

### 3.10 The maps in an environment

- A build of the map travels as one thing with one hash, through the registry. The test environment gets the same bytes that production gets later (N-14).
- One command brings a build to an environment, one makes it live there, and the same one is the way back. The exchange writes both styles, starts the route service and the search service on the new build, and measures their pause. At most two builds stay on a host.
- The public address of the map service is the public address of the environment with `/tiles`. One setting of the environment gives it to the server as `Maps__MapService` and to the styles, so the two cannot differ.
- The first view is D-229.
- The lists of cases of PLAN-11 run in an environment through the server, as a rider asks. The two services have no other door.
- Heavy things travel from the pipeline and not over a developer's line: the images, and on demand a build of the map that the pipeline makes with `tools/maps.py`. A developer's computer can do the same when the pipeline cannot reach the host.

### 3.11 The team in the test environment

- A person of the team reads a verification code at `/dev/sms`, behind the door of the team (D-232).
- One tool, `tools/deploy.py`, speaks to an environment. Through it a person runs these commands of the server and no other: `add-driver`, `add-staff`, `send-test-event`, `location-report`, `add-places`, `list-places` and `remove-place`. `add-staff` shows its link once, with the public address in front.
- The tool shows the last lines of the log of a container, and the record.
- **The reset** empties the database of the test environment and makes it new. It keeps the secrets, the images and the maps. It names the environment that it empties, and it refuses `Production`.
- After a trial with a phone, the reset removes where the phone was.

### 3.12 The apps of the test environment

| Build | Identifier | Name | Mode | Server |
| --- | --- | --- | --- | --- |
| Of a developer | `dev.taxi.rider`, `dev.taxi.driver` | As today | Debug | A developer's computer. It may speak without TLS |
| Of the test environment | The same with `.test` at its end | The name of today with «تجريبي», in English with `Test` | Release | The public address of the test environment, with TLS alone |

- A test app has an icon of its own, which a person tells from the other one at a glance (D-233). It stands beside the other build on one phone.
- The address comes from the pipeline as the build value of D-125. An app has no switch between environments.
- A test app is signed with the debug key until the keys of `Q-71` exist. So a build of the pipeline does not update a build of a developer's computer on a phone: the older one is removed first.
- A test app has exactly the permissions of the other build, and `tools/apk_check.py` checks both kinds.
- No build of an app can be told to trust another certificate authority than those of the phone.

### 3.13 The pipeline

- The job `server` becomes one job for each culture, before this plan adds a test of the server.
- A new stage builds the two images, tests the proxy against played services, and tests the containers together. It runs with every request and on `main`.
- On `main`, when the settings of the test environment exist and every job of the commit is green, the pipeline brings the images to the host and releases them. No second release starts beside it, and none is broken off.
- On demand the pipeline releases another commit, and builds a map and brings it.
- The job `apk` builds the two test apps too when the public address is set, and keeps them with the run for 7 days.
- The pipeline knows the host by its key, which a setting of the repository holds. It never trusts a host at first sight. What should not stand in the log of a run is a secret there.
- When the computers of the pipeline cannot reach the host, a person releases with the same tool. Then "by itself" of N-33 is open, and a question asks how the pipeline gets there.

### 3.14 The rehearsal

- The rehearsal is a host in a box on a developer's computer: one container with a Docker engine and an SSH server of its own, which has seen no image before, and from which nothing can open a connection to the outside.
- One command does everything in it that a real host gets: the setup, the images, a release, the maps, the checks of §3.16, a second release with a migration, a release that fails, the way back, the exchange of the map and the scan. Then it removes the box.
- It proves the drills of N-33 and N-34, and N-16 for the containers as they are built.
- It cannot prove a real network, a public certificate or a phone. No report calls a rehearsal the test environment.

### 3.15 Gate G0, and the independent review

The roadmap names three conditions, all at the test environment:

| Condition | Proven by |
| --- | --- |
| Both apps sign in with a verification code | The two test apps on a phone, over the mobile network. A person reads each code through the door of the team |
| A phone shows the map of the governorate in Arabic | The test apps on the phone of D-230: the first view of D-229 and a street, as pictures that a person looked at |
| A location arrives from the background | The driver test app, hidden and with the screen off, for 10 minutes in the mode of a trip, over the mobile network. `location-report` of the environment has 95 percent of the expected points or more |

- "At the test environment" means: a host of §3.2, a certificate that a phone trusts, and a version that the pipeline or a person released there as §3.9 says.
- The same three are first tried by the code of the apps, from a computer. That is needed, and it is not enough.
- **The record of the gate**, `reports/gate-g0.md`, gives each condition one of three words, with its evidence and its day: `Proven`, `Not proven` or `Failed`. A rehearsal, an emulator and the code of the apps never give `Proven`. The record also has the state of N-16, N-33 and N-34, the findings of the review, and the questions that stand before the plans of wave 1.
- The gate is passed when the three conditions are `Proven` and the owner says so. His sentence becomes a decision with his name and the day. The agent does not declare a gate.
- When the gate stays open, the record says what is missing. Whether wave 1 starts before it is the owner's decision.
- **The independent review** is done by somebody who did not build: an agent that starts with its brief alone, or a person whom the owner names. It proves a sample of the acceptance criteria of PLAN-03 to PLAN-13 again by its own means, the criteria about secrets, privacy and borders first. It searches the history and the outputs for a secret and for data of a person. It compares the guide and the specification with the code where it looks. It lists what stands before PLAN-14 to PLAN-20.
- The review is the file `reports/gate-g0-review.md`. Each finding says whether it must be repaired before the gate or can wait, and for which plan. The builder may repair a finding, and may not change the text of the review.

### 3.16 Checks

| Check | Where it runs | What it proves |
| --- | --- | --- |
| The tests of the server | The pipeline, one job for each culture | §3.1, §3.3 and §3.6 |
| The image | The pipeline, the new stage | §3.3: its user, its files, its culture data, its stop |
| The proxy against played services | The same | §3.5: the paths, the limits, its own answers, the headers of the map, its log |
| The containers together | The same | §3.4: the pins, the ports, the network without a way out, and a sign-in through the door of the team |
| The tests of the tools | The pipeline, stage `apps` | The parts of `tools/deploy.py` that need no host |
| The built apps | The stage `apk` | §3.12 |
| The rehearsal | By one command, on a developer's computer | §3.7 to §3.11 and §3.14, with the real map |
| The trials against an environment | By one command each | §3.15: first as the code of the apps, then as a phone |
| The scan | Inside the rehearsal, and against a host | N-16 |

### 3.17 Words

| English | Arabic |
| --- | --- |
| Test environment | بيئة الاختبار |
| Test, in the name of a test app | تجريبي |
| The rider test app, the driver test app | تكسي الزبون تجريبي، تكسي السائق تجريبي |

The texts of what the proxy answers by itself are the texts that the server has for the same code.

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `src/Taxi.Host` and the modules that it touches | The table of §3.1, the version at the start and at `/health`, the proxy of §3.6 with the public name, the stop, and the secrets as files |
| `deploy/` | The file that builds the image of the server, the image and the settings of the proxy, the containers of an environment, the tracked settings of the test environment, what a host runs when the key of the pipeline asks, and the box of the rehearsal |
| `tools/deploy.py`, with its parts and its tests | The setup of a host and its removal, the images of others, a release, the way back, the record, the maps, the commands of §3.11, the reset, the scan and the rehearsal |
| `tools/ci.py`, `.github/workflows/` | The job `server` for each culture, the new stage, the release on `main` and on demand, the build of a map on demand, and the test apps in `apk` |
| `apps/rider`, `apps/driver`, `tools/apk_check.py` | The test apps of §3.12 and their check |
| `tools/live_trial.py`, `tools/device_trial.py`, `tools/map_trial.py`, `tools/browser_trial.py` | Each one speaks to an environment too, and what it does on a developer's computer stays |
| Tests | §5. The server under both cultures, the answers of the proxy in two languages |
| `docs/dev/README.md` | A section about the environments: a host, the setup, a release and the way back, the maps, the team, the rehearsal, the gate. How to add a container, a public path, a limit, a secret and a setting of an environment. The jobs, the commands, and the messages of the new checks |
| `docs/spec/` | The glossary. The conventions: the environments, the public paths, the limits, what the proxy answers and logs, and who the client is. The overview. N-16, N-33 and N-34 with what is proven and what PLAN-42 repeats |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-13)`. New questions with the owner `Team`. D-228 to D-234 as the owner left them |
| `reports/plan13-progress.md`, `reports/plan13-final-report.md`, `reports/gate-g0.md`, `reports/gate-g0-review.md` | Progress log, final report, the record of the gate, and the independent review |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-13-a | Before the work: `main` equals `origin/main`, the merge of the owner's answers is its ancestor, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, `tools/ci.py all` passes, the two builds of the map are whole, and the progress log says whether the owner's message named a host, a certificate and a phone | progress log |
| AC-13-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-13-c | First try, before anything is built on the tools of others, in scratch folders outside the repository. The proxy of §7 item 1 was built with its parts pinned, and did each duty of §3.5 once: a path to a played service, a closed path, a limit in a window that slides with `Retry-After`, an own answer as a problem document, the password of the team, a certificate of its own authority, a WebSocket, and a log without a line for a request while a service was down. The image of the server ran as §3.3 says and answered in Arabic. Martin behind `/tiles` named its tiles with the public address. A box of §3.14 ran an engine of its own, took an image through SSH into a registry on its loopback, and could open no connection to the outside. An image of others arrived there with its pinned digest. A release build of an app with the identifier of a test app was built. The progress log says what each tool really did, and which fact of §2 was wrong | progress log |
| AC-13-d | The server by the table of §3.1, in the three environments and under both cultures. Its version is in its log and at `/health`. Behind a played proxy it takes the address, the scheme and the host from the proxy of its setting alone, from one hop, and never in `Development`: an entry of the audit log has the address of the client, the hub of the panel accepts the public address and refuses another site, and another host name is refused. A server that believes every sender was seen to fail the test | tests |
| AC-13-e | The image of §3.3: it runs as a user that is not root, with a file system that it cannot write and without a capability; it answers in Arabic and takes a search with an Arabic text; it ends within its time after the signal of a stop. A check lists its files and its settings: no secret, no setting of `Development`, no source, no test. The check was seen to fail with a planted file. One commit gives the same version twice, and a tree with a change gives a marked one | the new stage |
| AC-13-f | The proxy, the paths: every row of the table of §3.5 reaches its played service, which sees the address of the client, the scheme and the host, and a header that a client forged is replaced. Every other path is 404 from the proxy: the list of §3.5 and twenty more. A method beyond `GET` and `HEAD` is refused under `/tiles/`. Port 80 leads to 443. Seen to fail with one more open path | the new stage |
| AC-13-g | The proxy, the limits: with the real rules and short windows, each limit of §3.5 lets its number through and refuses the next request with 429 and `Retry-After`; another address is not touched; after the window the address is free; twice the number never passes in one window. Each limit was seen to fail without its rule. The rehearsal counts D-234 once with its real minute | the new stage; the rehearsal |
| AC-13-h | The proxy, its own answers: 429, 413, 404 and the answer while the server is down are problem documents that the client of the apps reads with their code, in Arabic and in English, and pages under `/admin/`. Their words are those of the server, and a check fails when they differ. `Retry-After` of the server passes. A body of 256 KiB reaches the path of the locations, and one above 1 MiB is refused. The three hubs connect through the proxy, and a quiet connection lives 60 seconds | the new stage; tests of `taxi_core`; the rehearsal |
| AC-13-i | The map through the proxy: from the address of a style alone a client reaches the description, a tile and a glyph, all under the public address with `/tiles`. The two styles have exactly `Cache-Control: must-revalidate`, the others the lifetimes of the decision, and `Access-Control-Allow-Origin` is there | the new stage; the rehearsal |
| AC-13-j | The team: `/dev/sms` answers 401 without the password and shows a code with it, and too many requests there are refused. The proxy of `Production` has no such door: the path is 404 there and the server is not asked, and the tests of the server hold 404 in `Production`. The commands of §3.11 run through the tool, `add-staff` shows its link once, and no other command passes. The reset empties the database, keeps the rest, and refuses `Production` | the new stage; tests; the rehearsal |
| AC-13-k | The logs: after the trials of the rehearsal, with planted values and with a service stopped once, no log of the proxy, of the server, of the three services of the maps or of the registry holds the query of a search, a coordinate, the tile of a client, a token, a cookie, a code, a setup link, a body or the address of a client. Seen to fail with a line for a request switched on in the proxy | the rehearsal |
| AC-13-l | The containers of §3.4: every image has one pin, and the check was seen to fail with two; only the proxy has a port; a container of the inner network cannot open a connection to an outside address, and nothing outside reaches it; every container says when it is ready, has its bounds, and runs with the fewest rights. After a new start of the engine the environment is back on the live build without a hand | the new stage; the rehearsal |
| AC-13-m | The secrets of §3.7: the setup makes them on the host; the folder is closed to others; a listing of the containers and of the images shows none. The rehearsal knows its own secrets and searches for each one in the repository, the images, the record, the logs and every output of the tool. It finds none. The password of the team reaches a file outside the repository, and the tool prints its path alone | the rehearsal |
| AC-13-n | The registry of §3.8 and N-34: it listens on the loopback of the host alone; every image of others in it has the pinned digest, and the check was seen to fail with another image under a pinned name; the tool keeps what the releases name and removes older versions. In the rehearsal a pull of a public image from the box fails, and a release, the way back and an exchange of the map pass without the outside world | the rehearsal |
| AC-13-o | A release of §3.9: its seven steps in their order, with the copy of the database, the migrations with the new image, the check, and the line of the record. A second version with a migration that the first one lacks is released over the first. A version whose server does not start goes back by itself, with its database, and the record says so. Of two releases at one time, the second one waits or is refused | the rehearsal |
| AC-13-p | The way back and N-33: one command brings the release of before, with and without the copy of the database, and the time from the command until the server is ready is below 15 minutes and stands in the report. The key of the pipeline brings images, releases and reads the record. A shell, a command of §3.11 and a file of the host are each refused to it, and each was tried | the rehearsal |
| AC-13-q | The maps of §3.10: a build of this computer reaches the box as one thing with its hash and goes live; the second build is exchanged for it and back, with the measured pause. The rule that at most two builds stay has a test of the tool. The address in both styles and `Maps__MapService` come from one setting, and `GET /public/app-config` gives it with the first view of D-229. Both lists of cases pass their floors through the server | the rehearsal |
| AC-13-r | The test apps of §3.12: both are built in release mode with the identifier, the names in both languages and the icon of the table. `tools/apk_check.py` checks them: the permissions of the other build, TLS alone, no added authority. It was seen to fail with a wrong identifier. On the emulator a test app stands beside the build of a developer | stage `apk`; tests of the tool; a picture |
| AC-13-s | The trials against an environment, in the rehearsal. With the code of the apps: a rider and a driver sign in with codes that are read through the door of the team, the realtime channel carries an event through the proxy, the locations of a driver arrive and `location-report` counts them, and places, addresses and routes answer. In a browser: a staff member sets the account up and signs in through the proxy, and `/admin/map` draws the map. If no browser can be driven, that part is "not proven" | the output; the report |
| AC-13-t | The scan and the rehearsal: among all ports of the box only 22, 80 and 443 answer over TCP; no path of the route service, of the search service, of the registry or of the hidden paths of §3.5 answers with content. Before its end, the command that takes an environment off a host leaves the box as it was before the setup. The rehearsal passes as one command from nothing after the last change, removes its box, and leaves no container, no volume and no file of its own behind | the output; the report |
| AC-13-u | The pipeline of §3.13: `server` is one job for each culture, each below 12 minutes; the new stage runs with every request; the release runs on `main` only with the settings of the test environment and after green jobs, and on demand; `apk` builds the test apps when the address is set. ARCH-1 to ARCH-13 and APP-1 to APP-5 are unchanged and pass, and `python tools/live_trial.py` and `python tools/device_trial.py --quick trip` still pass on a developer's computer | the runs; the output |
| AC-13-v | The host of the owner, when his message named one. The setup ran there and touched nothing but its own. The pipeline, or a person when the pipeline cannot reach the host, released a version. A build of the map is live. The certificate is one that a phone trusts, by the way that the owner chose. The scan from the owner's computer finds 80, 443 and the port of SSH. The trials of AC-13-s pass against the public address. Without a host this criterion is "not proven", and the report says what the owner has to bring | the output; the record of the host; the report |
| AC-13-w | The gate: `reports/gate-g0.md` exists and is true to §3.15. With the host and a phone, each of the three conditions has its word, its evidence, the phone with its model and its Android, and the pictures that the agent looked at and the owner can look at. Without them each condition is `Not proven`, with what is missing. In no case does the record declare the gate | the record; the pictures |
| AC-13-x | The independent review: `reports/gate-g0-review.md` was written by an agent that started with the brief alone. Or the report says that no such agent could be started, and the brief stands in the repository for the owner. Every finding that must be repaired before the gate is repaired, or stands in the record of the gate | the review; the record |
| AC-13-y | The guide, the glossary, the conventions, the overview, N-16, N-33 and N-34, the decisions and the questions are updated. `docs/licensing/` and `docs/client/` are unchanged. The checker passes with 24 of 24 | job `spec` |
| AC-13-z | `tools/ci.py all`, the new stage and `tools/ci.py apk` pass on the owner's computer, and every job of the request is green. The final report is written. The request is merged after green checks, the run on `main` is green with `apk`, with the settings of the test environment it released `main` by itself, local `main` equals `origin/main`, and the tree is clean | output; links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| Production: its hosts, the place of its hosting, the approval before a release, backups, the restore drill, monitoring and alarms | PLAN-42 |
| Redis | PLAN-17 |
| A real provider of SMS, and a way from the server to the outside | PLAN-37 |
| The limits per user and per rider, the security test, the scan of the dependencies, a role of the database for the migrations (`Q-78`), pinning of the certificate (`Q-84`) | PLAN-41 |
| The load test in the test environment | PLAN-43 |
| The field trial, the signing keys (`Q-71`), the final identifiers (`Q-70`), and the channel that brings a test app to the phone of a driver | PLAN-44 |
| A release without a pause, several servers of the application, and a rule that a migration keeps the version before it working | PLAN-42 decides. A question records it |
| The build of the map every month by itself | PLAN-42 |
| A public page at the root, and the page of the complaints | Their plans |
| An iOS build of a test app | With the answer to `Q-14` |
| The licensing file | PLAN-45 writes it again from what was built. This plan does not touch it |
| Every feature of a trip | Wave 1 |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-13)` with its reason. A tool of others must be maintained and free for commercial use, and it is pinned by a digest or a hash.

1. The reverse proxy and its version. For Caddy: its module for the limits, the version of each, and how the image of our own pins every part. If the first try refuses Caddy on a duty of §3.5, or its image cannot be built on the owner's computer and in the pipeline alike: the next candidate, and why.
2. The images below the image of the server, and how that image is built.
3. The form of the version, from where the server reads it, and how a tree with changes is marked.
4. How the server learns its proxy and its public name, and the names of these settings.
5. How a secret reaches a container as a file, the folder of an environment on a host with its rights, and how the password of the team is made and handed over.
6. The names of the containers, of the networks, of the volumes and of the project, the bounds of memory and of the logs, and how each container says that it is ready.
7. The numbers that §3.5 leaves open: the two limits, the time limits, the versions of TLS, how long a browser is told to come back over TLS alone, and how long a description, a tile and a glyph are kept.
8. The form of what the proxy answers by itself, in both languages, and how its words follow the texts of the server.
9. The registry: its version, how a computer reaches it through SSH, on Windows and on a computer of the pipeline alike, how an image of others arrives with its pinned digest, the names inside it, and what the cleaning keeps.
10. The commands of `tools/deploy.py`, what runs on a developer's side and what on the host, what the host runs when the key of the pipeline asks, and how the account limits that key.
11. How a release copies the database and brings the copy back, how many copies stay, the form of the record, and what step 6 asks.
12. How a build of the map becomes one thing in the registry, where it lives on a host, how the tool of the maps acts on an environment, and how the pipeline builds a map on demand.
13. The box of the rehearsal: its image, how nothing leaves it, how the checker trusts its certificate, and how the second version of the drill gets a migration that the first one lacks.
14. The test apps: the mechanism of the build, the icon, the names in both languages, and what `tools/apk_check.py` checks for them.
15. How a trial learns an environment and the password of the team, and what each trial proves there.
16. The jobs of the pipeline: their names, what starts them, the names of the variables and of the secrets, and what happens when these are missing.
17. What the scan tries, from where, and how calm it is against a host of the owner.
18. The form of the record of the gate, and the brief of the review.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The owner has no host or no phone when the plan runs | Everything is built and rehearsed in the box. The gate stays open, and the record says what he has to bring |
| A public authority refuses a certificate, or its terms do not fit the company | The proxy takes two files that the owner brings just as well. The agent accepts the terms of nobody |
| The module for the limits is the work of one person outside the project of the proxy | Its code is pinned by a hash and built into an image of our own. HAProxy and nginx are the next candidates, and a change is a decision |
| The owner's network does not reach what the build of the proxy needs | The first try builds it on his computer before anything rests on it. A proxy whose published image needs no build of our own is then the candidate |
| The computers of the pipeline cannot reach the host | A person releases with the same tool. N-33 says "by itself", so the report calls it open, and a question asks for the way |
| 4 GB of memory are too few for the six containers | Each container has a bound. The rehearsal measures what each one takes, and the report has the numbers before a host is rented |
| The owner's line is slow | Images and maps travel from the pipeline (§3.10). His computer sends commands |
| The box does not run on the owner's computer | The first try shows it before anything is built. Then the agent stops, because the drills of N-33 and N-34 have no other place |
| The disk of a host fills with images, copies and logs | Every one of them has a bound, and the tool cleans the registry |
| A release brings a migration that the version before it cannot live with | The way back can bring the copy of the database. A rule for production is a question for PLAN-42 |
| A secret reaches an output of the agent | No tool prints one. A secret for a person goes into a file outside the repository. The rehearsal searches every output for its own secrets |
| `/dev/sms` is open to everybody by a mistake | The proxy of `Production` has no such path. The checks ask it without the password in the stage, in the rehearsal and at the host |
| Somebody takes a test app for the real one, or one replaces the other | Another identifier, another name and another icon (D-233) |
| A limit locks out an office or a network that shares one address | The numbers of D-231 and D-234 are the owner's defaults. A start of the proxy forgets the counts. PLAN-41 measures again |
| The reset or the removal hits the wrong thing | It names what it empties, refuses `Production`, and touches only what the tool made |
| The mode of a trial for a phone at an environment runs for the first time at the gate | Its parts have tests, and the same steps run on the emulator against a developer's server. A failure there is a finding, and no reason to call a condition `Proven` |
| The new stage and the release use many minutes of the owner's account | The report gives the minutes of every job. Images are built once for a commit |
