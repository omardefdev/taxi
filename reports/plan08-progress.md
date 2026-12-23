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
| P-7 | Done |
| P-8 | Done |
| P-9 | Done |
| P-10 | Done |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Report written. The merge follows |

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

## P-7 Client of the apps

**The package, read on pub.dev on 2026-12-23.** `signalr_netcore` 1.4.4, released on 2025-09-05, licence MIT, no verified publisher, for Android, iOS, Windows, Linux and macOS. It is Dart only: no plugin, so nothing goes into the manifest. It brings nine packages that the apps did not have: `message_pack_dart`, `pool`, `shelf`, `sse`, `sse_channel`, `tuple`, `web_socket`, `web_socket_channel` and itself. The pinned Flutter takes it.

**Tried against the server of this computer before anything was built on it.**

| Question | Found |
| --- | --- |
| Token | In the header `Authorization`. In a browser the package would put it into the address, and the server does not read it there |
| Refusal | `401` for a wrong token, `404` at the hub of the other app. The status comes through, the code of the problem document does not |
| Event | `ChannelTested` came 0.2 s to 1 s after the command had stored it |
| Silence of 20 s | The connection stays open, so the signs of life of both sides work |
| Server killed | Noticed at once. While it is away an attempt fails after 2 s on Windows |
| Server back | A new connection opens at the first attempt |
| Sign-out | The server closes, and the client notices |
| Errors that nobody catches | None |

**From its code.**

- Without a list of pauses it connects again by itself, four times. It gets an empty list, and a test fails without that.
- It has no limit of time for an attempt, so the channel gives up after 10 s.
- Its error of a refusal holds the address, and its logger writes addresses and messages. It gets no logger, and no error of it leaves the one file that names it.
- An error in the receiver of a message closes the connection. Events therefore leave through a stream.

**Seen to fail (AC-08-h).** In a copy, `api/realtime.v1.json` got the version 2 for `ChannelTested`: `client.py: packages/core/lib/src/client/realtime_events.dart is not what api/realtime.v1.json describes. Run python tools/client.py write, read the change and commit it.`

**A server that goes silent without closing.** Tried in a copy, because it needs real seconds: the client ended the connection after 15.0 s.

**Mistakes planted in a copy, one at a time.** Each of these made a test fail: the package reconnects by itself, an event is trusted before the reading, an old event or an old reading is taken, no reading while the channel is lost, no memory of events, a renewal that is never repeated, no limit of an attempt, a message before the state, a channel in the background, a channel with a required update. Two of them showed a gap. A second refusal after a renewal had no test, and it got one. A renewal without an answer could leave the channel waiting for the session although the network was back. That was a mistake in the code, and it is corrected and tested.

## P-8 Live value

- `TaxiCore.live` makes a `LiveValue` from three functions: how it is read, which version an answer has, and what an event means for it. The screen closes it.
- The interval counts from the start of a reading, so that a slow answer does not make a change late.
- The played server has no trip yet. In the tests the name of the profile plays one, with its version and its state.

## P-9 Notice and home (AC-08-m)

- The notice appears 5 s after the loss, and goes by itself. A loss that ends sooner shows nothing. The app closes the channel when it is hidden, not when it only loses the focus.
- The states `home-channel-lost` and `home-offline` are in the list that the tests of both apps go through: both languages and directions, 130 percent, 360 by 640.
- `tools/pictures.py` wrote 64 pictures. The home with and without the notice was looked at in Arabic and in English: whole texts, the icon on the side where the line begins. Without any network the notice stands above the failure of the profile, and both are readable.

## P-10 Search for leaks (AC-08-n)

- Server: `ChannelLeakTests`, for a rider, a driver and a member of staff. It searches every line of the log at its finest level and every table of every module, after connections, four refusals, a message with a change, a message at once, a renewal and a sign-out.
- Apps: `expectNoLeak` also searches for every text in the data of a played event, and a new test goes through a session with the channel: an event, the same one again, an unknown type, a newer version, one without its field, a message of no form, a loss, a renewal and a refusal.
- `PlayedApp` searches at the end of every test, so each screen test searches for the data too.

**Seen to fail, each in a copy outside the repository.**

| Planted | Found |
| --- | --- |
| The address with its query, and the data, in the log of the server | `In the log: first access token, …, data of a message at once` |
| A message at once and a token in the outbox | `In identity.outbox_events: first access token, …, data of a message at once` |
| The message of an event in the log of the phone | `a session with the channel leaves nothing`: In the log of the phone |
| The address of the hub with the token in the log of the phone | 4 tests: In the log of the phone |

**A client is open a moment before it receives.** The server answers the client, and right after that the connection joins its groups. A test that sent at once was too early on a cold server. The apps are safe, because they read through REST after they connect (rule 4 of a live value), and that takes longer. The test client now waits for it. With Redis (PLAN-17) the joining takes a round trip, so that plan has to look at it again.

## P-11 Trials (AC-08-o, AC-08-p)

`python tools/live_trial.py`, against a server in `Development` with a database of its own. The three trials of PLAN-07 passed too. This is the part of the channel:

```
00:01 +3: the channel
rider: a code was sent. It ends in 120 s, and a new one may follow in 0 s
rider: the channel is connected, after 0 ms
driver: the channel is connected, after 22 ms
rider: the hub of the other app refuses with 404
driver: the hub of the other app refuses with 404
rider: the event ChannelTested came 750 ms after the command had ended
driver: the event ChannelTested came 387 ms after the command had ended
rider: the channel is lost, after 0 ms
driver: the channel is lost, after 0 ms
rider: a live value reads through REST, and says that nobody answers
rider: the channel is connected, after 2964 ms
driver: the channel is connected, after 0 ms
rider: the live value is current again
rider: the event ChannelTested came 412 ms after the command had ended
driver: the event ChannelTested came 409 ms after the command had ended
second phone of the driver: a code was sent. It ends in 120 s, and a new one may follow in 0 s
second phone of the driver: the channel is connected, after 22 ms
driver: the channel is closed, after 989 ms
driver: the first phone has no connection and no session any more
second phone of the driver: the event ChannelTested came 853 ms after the command had ended
rider: the channel is connected, after 21 ms
second phone of the driver: the channel is closed, after 0 ms
rider: 40 lines of the log, and no secret in them
driver: 40 lines of the log, and no secret in them
second phone of the driver: 40 lines of the log, and no secret in them
rider: no token and no note in the log of the server
00:40 +4: All tests passed!
live_trial.py: passed in 68 s
```

**What the trial showed.** In its first full run the first phone of the driver needed 15.4 s to learn that its session had ended. The server had closed the connection 16 ms after the second sign-in. The delay was in the app: its pauses had grown while the server was away, and only a connection of 30 s made them short again. Now a connection that heard one sign of life, 5 s, does that. The test `after the server was away, the next loss does not wait long` failed with the old rule. In the run above it takes 1.0 s, and the trial fails above 5 s.

**A device.** `flutter devices` shows Windows, Chrome and Edge only. The emulator that the owner made does not run, and nothing was created or installed. So nobody had seen the channel on a phone at this point. The trial after the merge is at the end of this file.

## P-12 Guide, specification, decisions, questions

- Conventions section 2 as this plan builds it, with the AdminHub at `/admin/hub`. Three words in the glossary. In `06-settings.md` only the limit of `cfg.app.poll_interval_s` is new.
- D-133 to D-148, all `Proposed (PLAN-08)`. Q-85 (Redis, before PLAN-17) and Q-86 (new connections from one address, before PLAN-13). The token does not travel in an address, so there is no question about that. `Q-58` already asks about the web.
- The files in `db/` and `api/` are what the server gives: the stage `server` compares them. `python tools/spec_check.py`: 24 of 24 (AC-08-r).

## P-13 Pipeline and request

| Stage on this computer | Before this plan | Now |
| --- | --- | --- |
| `spec` | 0 s | 1 s |
| `server` | 134 s, 677 tests under each culture | 137 s, 763 tests under each culture |
| `apps` | 54 s, 247 tests in five members | 58 s, 309 tests in five members |
| `apk` | | 131 s, no new permission |

The three stages of `all` ran at the same time, because they share nothing.

Request: <https://github.com/omardefdev/taxi/pull/9>. Its first run was green in `spec` (7 s), `server` (620 s), `apps` (235 s) and `secrets` (7 s): <https://github.com/omardefdev/taxi/actions/runs/51335982497>.

## After the merge: the emulator (AC-08-p)

On 2026-12-23 at 18:16 the owner asked for the emulator `Medium_Phone`, Android 17. It was started without a window and with `-read-only`, so nothing of the trial stays in it. The debug builds were those of P-13, against the server of `tools/live_trial.py serve`, which a script outside the repository killed and started.

| Step | Rider | Driver |
| --- | --- | --- |
| Sign-in, then `channelConnected` | Yes | Yes |
| `send-test-event`, then `event ChannelTested taken` | Yes | Yes |
| Server killed, then `channelLost` | 18:18:51 | 18:20:48.1 |
| The notice | Not in the picture about 2 s later, seen after it | 18:20:53.2, 5.1 s after the loss |
| Server started, then `channelConnected` | Yes, by itself | 18:21:04.69, by itself |
| The notice goes | Yes | 18:21:04.74 |
| A second `ChannelTested` | Yes | Yes |

- Rider only: English, airplane mode for 11 s and back, and to the background and back. The notice came and went, and its direction was right in both languages.
- No crash. No number, note, name or token was in a line of the apps, and none in the log of the server. The number of the driver is once in the log of the phone, where `adbd` repeats the command that typed it.
- Not tried: a real phone, an older Android, a release build, and a network that goes silent without a word.
