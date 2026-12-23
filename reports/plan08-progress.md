# PLAN-08 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 14:15, Damascus time |
| Branch | `plan-08-realtime`, from `b18c210` |
| Input commit (AC-08-b) | `8d44376` |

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

## P-0 Preflight (AC-08-a)

- `main` equals `origin/main` at `b18c210`, and `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-08`, here or on the host.
- The run of `b18c210` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51309892806>.
- Python 3.15.3, .NET SDK 10.0.405, `gh` signed in. `flutter --version` shows the pinned 3.50.3 with Dart 3.14.3.
- Docker 29.9.3 runs, and the pinned image `postgis/postgis:18-3.7` is there with its digest.
- `flutter devices`: Windows, Chrome and Edge. No phone and no running emulator. `flutter emulators` lists one that the owner made before, `Medium_Phone`, and it does not run.
- The stages of `python tools/ci.py all` passed. They share nothing, so they ran at the same time: `spec` 0 s, `server` 119 s with 677 tests under each culture, `apps` 145 s beside it.

## P-2 Contracts

- ARCH-13 was seen to fail (AC-08-g). A hub in the module `Catalog`, in a copy outside the repository, gave: `ARCH_13_only_Messaging_and_the_host_use_a_type_of_SignalR(project: "Taxi.Modules.Catalog")`, `Collection: ["Microsoft.AspNetCore.SignalR.Hub"]`.
- The sample module of the architecture tests names SignalR on purpose, so the rule cannot go silent.

## P-3 Hubs of the apps

- The hubs and everything that names SignalR are in the layer `Api` of `Messaging`. The marks `ForRiders` and `ForDrivers` of PLAN-05 stand on the hubs, so the same step of the host checks the caller of a hub and of a path.
- Only the `GET` of a hub exists. The address of the protocol that chooses between several ways (`/negotiate`) is taken out, because there is one way.
- `CallerCheck` now answers `403 identity.account_blocked` when staff blocked the account, on every path and at the hubs. Before, such a token got `401 identity.session_expired`, and the person learned the reason only at the next sign-in. PLAN-08 section 3.2 asks for the code at the hubs, and F-16 AC-2 on every path. One line of an old test changed with it.
- The clock of the tests can now move a timer with a period too, so that a check every ten seconds needs no real second.

## P-4 AdminHub

- The hub is one more line in the list of what any session may open, so ARCH-11 and ARCH-12 hold without a change of a rule.
- A mark (`NoActivity`) says that a request is no activity of the staff member. The step of the panel then reads the session without moving its time, and refuses without a session with 403 instead of a redirect. The cookie stays, so that the next page can still say that the session has ended.
- A connection notes the permissions with which it opened. When they differ from those of now, it closes, and the page connects again with the new ones.

## P-5 Sending

- `IRealtimeSender` has the two ways. A message with a change is the event `<module>.realtime_message.sent.v1` in the outbox of the module, like an audit record. The event says on itself whether it holds a secret, and then this way refuses it.
- A receiver is one group of one hub: the identifier of the account, or the name of the permission. Nothing that a second server would have to know stays in memory.
- An event has to be registered with `AddRealtimeEvent`. One that is not, or that goes to a hub whose clients do not know it, fails when it is sent.

## P-6 Description, command, setting

- `api/realtime.v1.json` is written by `python tools/api.py write` together with `api/openapi.v1.json`, and the same test compares both in the stage `server`. Its schemas have the form of the other file, so that `tools/client.py` reads both. It also names the hubs, the method of the client, and the times after which a side takes a connection for dead, so that the apps cannot have other ones.
- **Seen to fail (AC-08-h).** In a copy outside the repository, `ChannelTested` got the version 2: `api/realtime.v1.json is not what the server describes. Run: python tools/api.py write. Then read the change.`
- `Taxi.Host send-test-event rider|driver <phone number> [<note>]` finds the account by its number, stores the message, and ends. The running server sends it. It ran as a process of its own beside a server of the tests, and `Production` refuses it.
- `cfg.app.poll_interval_s`: the existing tests compare the default and the limits with `docs/spec/06-settings.md`, and the answer of `app-config` for both apps.
