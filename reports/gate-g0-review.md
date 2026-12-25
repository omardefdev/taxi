# Gate G0 — independent review

Written before gate G0 (PLAN-13 section 3.15) by an agent that started from the brief alone
(`reports/gate-g0-review-brief.md`). I changed no file of the repository but this one, and pushed
nothing. I read the plans, reports and code; ran the pipeline and the rehearsal in a clone outside the
repository; planted ten faults in a second clone to see the checks fail; and attacked a running "host in
a box" as a stranger, a curious rider and driver, and the holder of the pipeline key. Repository HEAD was
`38d8c99`, the tree clean. The owner alone declares the gate; this is not that.

## 1. What I proved again

Each line is work I did myself, not a test I merely re-ran. The ten faults were planted in a fresh clone
and the server suite was run against it; every row below names a real test that turned red on the fault.

| Criterion | What I did | What came out |
| --- | --- | --- |
| AC-05-k (who is calling) | Sent 11 forged access tokens to `/api/v1/rider/profile` in the box: alg=none, kind swapped, another session's body with the old signature, empty-key and key-id signatures, cut/absent signature, a refresh token as access token | Every one refused 401 `identity.session_expired` |
| AC-05-h/i (refresh) | Replayed an old refresh token, used it from another device and the other app, fired 12 refreshes at once | Old token 401; other device/app 401; the 12 returned one new token; a two-steps-old token 401 |
| AC-05-d (the code) | 40 wrong codes at once for one number, then the right one | Never more than 5 attempts counted; the extra attempts 409 expired; 4th message in the window 429 |
| AC-05-c (phone forms) | `+963…`, `00963…`, Arabic-Indic digits, spaced, and a foreign number | All local forms the same number; foreign refused, no account, no code |
| AC-05-m / AC-13-j (`/dev/sms`) | Fault: open the SMS page in every environment | `SmsTests` red for Production (404) and Testing (404) |
| AC-13-d (one hop) | Fault: trust every sender and two hops | `ProxyTests.The_server_believes_its_own_proxy_alone` red in every environment |
| AC-06-h (permissions) | Fault: open a refused page anyway | `PanelAccessTests` red (refused changes nothing, leaves an entry, removed permission) |
| AC-06-i / ARCH-11 | Fault: a panel page that names no permission | `PanelRuleTests.ARCH_11…` and the sample test red |
| AC-08-c (hubs) | Fault: accept a foreign Origin on the panel hub | `PanelHubTests` red for 5 origins; `AppHubTests.The_hub_of_the_other_app…` red |
| AC-04-l / AC-09 / AC-11 (leaks) | Fault: log an unreadable request | `LogTests` (phone in query), `LocationLeakTests`, `MapPathTests` red |
| AC-03-e / ARCH-5 | Fault: a domain type using `HttpContext` | `ARCH_5_the_domain_uses_no_web…` red |
| AC-13-f (proxy paths) | As a stranger: 60 spellings of hidden paths, the registry (`/v2/_catalog`), OSRM (`/route`,`/table`), `/metrics`, dot-segment and `%2e` tricks, wrong Host and SNI | Every non-listed path 404; `/tiles` with PUT/POST 404, TRACE/OPTIONS/PROPFIND 405; wrong Host 404/421 |
| AC-13-g (limits) | 60 code requests with 60 different forged `X-Forwarded-For`, and path-spelling variants | The limit keys on the real connection, not the header: all shared one bucket; spellings did not escape it |
| AC-13-j (team door) | 70 wrong passwords with 70 forged addresses; then the right one | All 401; the right password returns `no-store` and shows codes; the door cannot be opened without it |
| AC-13-n/o/q (rehearsal) | Ran `tools/deploy.py rehearse` from a clone | setup, images, release (7 steps, 9 migrations), maps (two builds + exchange), team all passed; a wrong image under a pinned name was refused (AC-13-n) |

I also confirmed by reading that the audit-log trigger (`20261222231245_AuditLogNeverChanges`) refuses
UPDATE/DELETE/TRUNCATE even from the table owner, and that no secret, key, token, JWT, hash or
fingerprint sits in the history, the tracked files, the tool output or the built images (my own scan of
every blob reachable from every ref, plus the rehearsal's own secret search).

## 2. Findings

Worst first. "Before the gate" means I think it should be settled before G0; "can wait" means it can be
recorded and carried.

- **R-1 — The release health-check is far thinner than the guide promises.** `deploy/host/release.py`
  `check()` (lines ~150-171) asks only `/health` inside, `/api/v1/public/app-config` through the proxy,
  and that `/health` is 404 outside. The guide's step 6 (`docs/dev/README.md:931`) promises "the version,
  a sign-in page, the door of the team, the hidden paths, a tile and a search when a map is live." A
  release that breaks the panel sign-in, the team door, or the map would still pass and be recorded
  "done". **Before the gate** (PLAN-13): either bring the check up to the sentence or correct the
  sentence; the gate rests on releases being self-checking.
- **R-2 — I could not reproduce a fully green rehearsal.** My run passed setup→team but failed at the
  Flutter live-trial step with `cannot run without a dependency on either "package:flutter_test"` (log in
  `build/deploy/rehearsal.log`). The browser half of the trial had already passed (49 requests, no CSP
  breach). This may be only my clone's locked-dependency state, but AC-13-t/s and the gate lean on "the
  rehearsal passes as one command from nothing", so the owner should run it clean on the real machine.
  **Before the gate** — to confirm, not necessarily to fix. Uncertain whether environmental.
- **R-3 — A release runs its own code on the host, so the pipeline key is in effect host access.**
  `write_styles` (release.py ~363-377) loads and executes the release's `tools/map_style.py` with the
  host's Python (`exec_module`) on every release and map-exchange while a map is live; and any brought
  image runs under `docker compose up`. Whoever holds `TAXI_TEST_KEY`, or can change the workflow on a
  released branch, can thus run code on the host. This is acknowledged (Q-107, `docs/dev/README.md:645`),
  but D-248/D-251 ("opens no shell, no file and no port"; "cannot change what people see") read as
  stronger than the truth. **Can wait** (PLAN-42), but the decisions' wording should be softened.
- **R-4 — A map exchange that fails in an unexpected way leaves no way back and no record.** `use_map`
  (release.py ~400-414) catches only `Trouble`, while `exchange()` reaches `ask_through`, which can raise
  `OSError`, `ssl`, `http.client` or `ValueError`/`KeyError`. Such an error escapes past the recovery and
  the record line, with `maps/live.env` already pointing at the half-switched build. Section 3.9 wants a
  line for every release and way back. **Can wait** (PLAN-13 follow-up): widen the `except`.
- **R-5 — `reset` can leave a database copy behind while reporting the database empty.**
  `copy_database` (environment.py:190-196) writes `copies/<time>.dump.new` then renames it; a release
  killed during step 2, before `state.running` is written, can leave the `.new` draft with real data.
  `reset` deletes only `copies/*.dump` (release.py:297) and says "empty and new". Section 3.11 says the
  reset removes where a phone was. Narrow window. **Can wait**: also delete `*.dump.new`.
- **R-6 — A failed way back writes no record.** An exception out of `go_back` during a release, or any
  failure inside `back`, ends without an `add_record`, against section 3.9's "one line for every release
  and way back". **Can wait**.
- **R-7 — The deployment tests leak networks onto the owner's computer.** Running the server suite (the
  Deployment tests) left `taxi-stage-environment-<hash>_inner`/`_outer` pairs behind; a new pair appeared
  from my own run. They are never collected. **Can wait**: have the stage helper remove its compose
  networks; a `prune` is out of the question here. (I did not remove any, to avoid touching work I did
  not start.)
- **R-8 — Example phone numbers use a real Syrian prefix.** The guide (`docs/dev/README.md:37-40`),
  C-01/AC-5 and F-01 use numbers of the `0944123…` series; `0944` is a live MTN Syria prefix, and
  guide section 11 itself says to take test numbers from `0955000100` on. The numbers look fabricated
  (sequential), so the risk is small, but they should move to the `0955000…` range. **Can wait**.
- **R-9 — A collapsed registry garbage-collection blocks releases.** `collect()` stops the registry for
  the GC; if it is killed in the middle the registry stays stopped (`unless-stopped` will not restart a
  deliberately stopped container), and `bring`/`release` fail until `setup` runs again. Minor. **Can
  wait**.

## 3. The guide and the specification against the code

- `docs/dev/README.md:931` lists release checks that `release.check()` does not make — see R-1.
- D-248/D-251 understate what the pipeline key and a release can do on the host — see R-3.
- `PLAN-13 …:103` says the test environment "adds 40 GB of disk"; the guide (`docs/dev/README.md:873`)
  and the actual pre-flight check (`tools/deploy_host.py:37`, `LEAST_DISK = 20e9`) use 20 GB. One of the
  two numbers is wrong.
- `docs/dev/README.md:200` lists the settings the server needs outside Development as the connection
  string, the signing key and the panel key only. The same guide (lines 695-696, 712, 818, 821) and the
  code also refuse to start without `Public:Address`, `Public:Proxy`, `Maps:RouteService`,
  `Maps:SearchService`, `Maps:MapService` and `Maps:FirstView`. The section-6 list is incomplete.
- Smaller: the SMS door answers 401 for any wrong password but there is no per-password lockout at the
  proxy (only the shared `team` rate limit of 120/min); the guide does not claim one, so this is a note,
  not a contradiction.

Where I tried to break something and could not, I have said so above (section 1); silence elsewhere is
not a pass.

## 4. What stands before PLAN-14 to PLAN-20

- **The three gate conditions are not yet provable.** The progress log
  (`PLAN-13 …:51`) records that the owner has named no host and no real phone. So AC-13-v (the host),
  the host half of AC-13-s/t, and AC-13-w's three conditions are "Not proven". A real phone and a
  certificate a phone trusts are still outstanding; only the `Medium_Phone` emulator (Android 17) exists.
- **The gate's own papers are not written yet:** `reports/gate-g0.md` and `reports/plan13-final-report.md`
  do not exist. That is expected at this moment (this review precedes them), but they are prerequisites
  for AC-13-w/z.
- **Open questions still marked needed** (`docs/spec/11-open-questions.md`): PLAN-14 (first-view default
  until the governorate/zones are known; two more), PLAN-15 (two), PLAN-16 (four), PLAN-17 (Redis for the
  channel, positions and offer locks; clock-skew handling; presence TTL — four), PLAN-18 (two), PLAN-19
  (one), PLAN-20 (two). Defaults are proposed for most but not confirmed by the company.
- **Things later plans expect that are not here yet:** Redis arrives only with PLAN-17, so the realtime
  channel still runs in-process; and the server has no path to the outside from the inner network, which
  PLAN-19's push (FCM) will need — PLAN-13 section 6 hands that to PLAN-37. Neither is a defect now; both
  are gaps the next plans must fill.

## 5. What I did not look at

So that silence is not read as a yes:
- The Flutter apps' own widget/pixel tests, the device trial on the emulator, and `tools/pictures.py`
  output — I read the criteria but ran no Flutter test; see R-2 for the one Flutter step I did reach.
- The map data itself: tile content, glyph shaping, Arabic joining, the share of named places/streets.
  I confirmed the two builds exchange and serve, not their cartography.
- The trips, dispatch and payments modules beyond their presence — PLAN-13 does not exercise them.
- A real host, a real certificate chain, and any real phone — none exists to look at.
- The leaked `taxi-stage-environment` networks and the images my work created
  (`taxi/box:rehearsal`, and the rehearsal's `taxi/server|proxy:38d8c99cf5c7-changed-*`) are still on the
  computer: removing them needs `docker image rm`/`network rm`, which this session's guard refused. The
  box container and its volume are gone; the pre-existing `…:38d8c99cf5c7` images were untouched.
