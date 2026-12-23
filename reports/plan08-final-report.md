# PLAN-08 — Final report

## 1. Summary

1. The server has three SignalR hubs, for riders, drivers and staff. A connection lives as long as its session, and closes within 30 seconds after it.
2. A module sends through one interface, either with its change through the outbox or at once. A secret can only take the second way.
3. Both apps have the client with its reconnection, the live value with the fallback through REST, and a notice when the channel is lost.
4. The live trial ran the code of the apps against a real server that was killed and started again. It showed one slow reconnection, which is repaired and tested.
5. The notice was seen on an emulator with Android 17, in both apps, after the merge. Nobody has tried the channel on a real phone yet.

## 2. What exists

| What | Content |
| --- | --- |
| Hubs, in `Messaging` | `/hubs/rider`, `/hubs/driver`, `/admin/hub`. WebSockets only, one `GET`, no method that a client calls |
| Interface, in `Taxi.Shared` | `IRealtimeSender` with `SendWithChange` and `SendNowAsync`, `RealtimeReceiver`, `RealtimeSubject`, `IRealtimeEvent` |
| Event | `ChannelTested`, the only one |
| Table | `messaging.outbox_events`, the only new one |
| Command | `send-test-event rider\|driver <phone number> [<note>]`, refused in `Production` |
| Setting | `cfg.app.poll_interval_s`: 5, from 2 to 10, for both apps |
| Description | `api/realtime.v1.json`, and `realtime_events.dart` from it |
| `taxi_core` | `ChannelConnector` with `SignalRConnector`, `RealtimeChannel`, `LiveValue`, `PlayedChannel` for tests |
| `taxi_ui` | `ConnectionNotice`, `isChannelLateProvider`, three texts in both languages |
| Tests of the server | 763 under each culture, before 677 |
| Tests of the apps | `taxi_core` 133 (87), `taxi_ui` 59 (51), rider 63 (59), driver 53 (49), `taxi_maps` 1 (1). Tools 27 (25) |
| Decisions, questions | 16 (D-133 to D-148), 2 (Q-85, Q-86) |

## 3. Acceptance criteria of PLAN-08

| ID | Result | Evidence |
| --- | --- | --- |
| AC-08-a | Pass | Progress log, P-0 |
| AC-08-b | Pass | `8d44376`. `git diff 8d44376 -- docs/plans docs/reference docs/client docs/licensing` is empty |
| AC-08-c | Pass | `AppHubTests`, `PanelHubTests`: the first part of each, who may connect |
| AC-08-d | Pass | The same classes: the life of a connection, with a clock that the test moves |
| AC-08-e | Pass | `SendingTests`, "With a change" |
| AC-08-f | Pass | `A_message_at_once_reaches_the_open_connections_and_leaves_no_row`, `A_secret_never_goes_through_the_outbox`, `ChannelLeakTests` |
| AC-08-g | Pass | `ARCH_13_…`, seen to fail with a hub in `Catalog`. ARCH-1 to ARCH-12 pass unchanged |
| AC-08-h | Pass | `RealtimeDescriptionTests`, `tools/client.py check`. Both were seen to fail with another version of the event |
| AC-08-i | Pass | `TestEventCommandTests` |
| AC-08-j | Pass | `SettingTests`, and the comparison of the defaults in `taxi_core` |
| AC-08-k | Pass | `realtime_channel_test.dart`, 26 tests |
| AC-08-l | Pass | `live_value_test.dart`: the groups 1 to 5 and three tests of N-08 |
| AC-08-m | Pass | `connection_test.dart`, `home-channel-lost` in `screens_test.dart` of both apps, the pictures |
| AC-08-n | Pass | Section 9. `tools/app_rules.py` |
| AC-08-o | Pass | Section 8. The output is in the progress log, P-11 |
| AC-08-p | Pass, on an emulator | Section 8. No real phone was connected |
| AC-08-q | Pass | Section 5. The stage `apk` found the permissions unchanged |
| AC-08-r | Pass | Checker 24 of 24, job `spec` |
| AC-08-s | Pass | Section 4. The job `secrets` reads the history |
| AC-08-t | The merge and the run on `main` come after this commit | Pages of the [request](https://github.com/omardefdev/taxi/pull/9) and of the [CI runs](https://github.com/omardefdev/taxi/actions) |

## 4. Request and CI

Request: <https://github.com/omardefdev/taxi/pull/9>

| Job | [Run of the request](https://github.com/omardefdev/taxi/actions/runs/51335982497) | [Last run on `main` before](https://github.com/omardefdev/taxi/actions/runs/51309892806) | On this computer |
| --- | --- | --- | --- |
| `spec` | Green, 7 s | 5 s | 1 s |
| `server` | Green, 620 s | 308 s | 137 s, before 134 s |
| `apps` | Green, 235 s | 175 s | 58 s, before 54 s |
| `secrets` | Green, 7 s | 7 s | |
| `apk` | Skipped, it runs on `main` or by hand | 634 s | 131 s |

The job `server` stays below the 12 minutes at which a later plan has to divide it, and its limit is 20. On this computer it grew by 3 s with 86 more tests. On the machines of GitHub the same tests of PLAN-07 took between 308 and 490 s, so most of the difference is the machine. A slow one can pass the 12 minutes soon. The runs of this last commit and of the merge come after this report, and are on the page of the [CI runs](https://github.com/omardefdev/taxi/actions).

## 5. Packages

One new direct package, read on pub.dev on 2026-12-23.

| Package | Version | Licence | Publisher | Platforms | Android manifest |
| --- | --- | --- | --- | --- | --- |
| `signalr_netcore` | 1.4.4, of 2025-09-05 | MIT | Not verified | Android, iOS, Windows, Linux, macOS | Nothing, it is no plugin |

It brings eight others into `pubspec.lock`, all in Dart only: `message_pack_dart` 2.0.1, `pool`, `shelf` 1.4.3, `sse` 4.2.0, `sse_channel` 0.1.1, `tuple` 2.0.2, `web_socket` 1.0.1 and `web_socket_channel` 3.0.3. The client of .NET for SignalR is in the test project only.

## 6. Choices of PLAN-08 section 7

1. The interface, the event `<module>.realtime_message.sent.v1`, and `RealtimeDelivery` in `Messaging` (D-138).
2. A hub is an endpoint with the marks of a path, and the token is in the header only (D-135).
3. A list per server, 3 and 10 connections of a session, a look every 10 seconds and at once after `SessionEnded` (D-136).
4. A sign of life every 5 seconds, dead after 15 (D-137).
5. The description with the schemas of OpenAPI, written and compared by the two tools of the other description (D-142).
6. `signalr_netcore` 1.4.4 stays (D-144).
7. 1, 2, 4, 8, 16 and 30 seconds, each shortened by up to a half at random (D-145).
8. `TaxiCore.live` with three functions (D-146).
9. `rider|driver`, the phone number, a note (D-147).
10. One group per permission. A changed permission closes the connection (D-139).
11. The types that the built assemblies name, read with Mono.Cecil (D-143).
12. "Connection lost" after 5 seconds (D-148).

Beside them: the direction and WebSockets only (D-133), `/admin/hub` (D-134), no activity of staff (D-140), one server until Redis (D-141).

## 7. Where section 3 was left, and conflicts

Section 3 was not left. In these points it needed a reading, or changed something outside of the channel:

- `identity.account_blocked` now answers on every path after a block, and not only at the hubs. Before, the person got `identity.session_expired` and learned the reason at the next sign-in. F-16 AC-2 asks for it.
- Only the end of a session closes a connection. The plan that suspends a driver therefore ends the sessions in the same step, with `Sessions.EndAllAsync`, as for REST.
- The state of the channel has a fourth value, `closed`, for an app in the background or without a session.
- A connection that dies without a word is noticed after 15 seconds. In this one case a change can be later than the 10 seconds of N-08, because the fallback begins with the loss.

Conflict between the inputs: the conventions had `/hubs/admin`, marked as decided, and PLAN-08 moves the hub to `/admin/hub`. PLAN-08 was followed (D-134).

## 8. The trials

**First try of the package**, before anything was built on it: the token travels in the header, a refusal gives its status, a killed server is noticed at once, and a silent one after 15 s. Its own reconnection ends after four attempts, and its logger writes addresses. Both are off.

**Live trial, 68 s.** A rider and a driver connect. The hub of the other app refuses with 404. Each receives `ChannelTested` less than 1 s after the command. The server is killed: both are lost at once, and the live value says that nobody answers. It starts: both connect by themselves after 3 s, and receive again. The driver signs in on a second phone: after 1 s the first one has no connection and no session. No token and no note was in a log of the apps or of the server.

**What it showed.** In its first full run the first phone needed 15.4 s for that. Its pauses had grown while the server was away, and only a connection of 30 s made them short again. Now one sign of life, 5 s, is enough. A test failed with the old rule and passes with the new one.

**Emulator, Android 17**, the one that the owner had made before, started read-only on the word of the owner, after the merge. Both apps connect after the sign-in and take `ChannelTested`. The server is killed: the notice comes 5.1 s after the loss. The server starts: the app connects by itself, and the notice goes at once. In the rider app also English, airplane mode and back, and the way to the background and back. No crash and no defect. The number, the note and the tokens were in no line of the apps or of the server.

**Pictures.** The home with and without the notice, in both languages, was looked at. Nothing was cut.

## 9. The searches for leaks

| Search | Covers | Found |
| --- | --- | --- |
| `ChannelLeakTests`, server | Connections of a rider, a driver and staff, four refusals, one with the token in the address, both ways of sending. Every line of the log at its finest level, every table of every module | Nothing. The data of a message with a change is in the outbox, as section 3.11 allows |
| `expectNoLeak`, both apps | Every screen test, and a session with six kinds of events, a loss, a renewal and a refusal. The log and both stores | Nothing |

Each new part was seen to fail in a copy: the address with the token and the data in the log of the server, both in a table, both in the log of the phone.

## 10. For the later plans

The [guide](../docs/dev/README.md) says how to add an event, how to send it and how a screen reads a live value.

| Plan | What it must know |
| --- | --- |
| PLAN-09 | The core closes the channel with `goToBack`, and `TaxiApp` calls that when the app is hidden. A service in the background opens a `TaxiCore` of its own, calls `comeToFront` and has a connection of its own. A session may have 3. Each side sends a sign of life every 5 s, which costs battery |
| PLAN-12 | The first event with `Money` or a point teaches their schemas to `RealtimeDescription`, and a schema in both descriptions to `tools/client.py`. Until then both tools fail with a message that says so |
| PLAN-13 | The reverse proxy passes WebSockets over HTTP/1.1 for the three hubs, and lets a quiet connection live longer than 15 s. It passes on the scheme and the host that the browser used, because `/admin/hub` compares them with the site. No address holds a token. The log of the proxy still leaves out the headers `Authorization` and `Cookie`. One server of the application runs. Q-86: the limit of new connections |
| PLAN-16 to PLAN-19 | An event of a trip has `RealtimeSubject.Trip(id, row version)`. The trip code goes with `HoldsSecret: true` and `SendNowAsync`. A position goes at once too |
| PLAN-17 | Redis joins in `HubEndpoints.AddHubs`, and no module changes. A connection joins its groups a moment after the client knows that it is open, and with Redis that is a round trip: test that no event is lost between the two. Q-85 |
| PLAN-19 | `OpenConnections` in `Messaging` knows the connections of this server by their session. A dead one stays in it for up to 15 s, so only a confirmation of the app proves that something arrived |
| PLAN-25, PLAN-28 | The trip and the offer on a screen are a `LiveValue`, with `ConnectionNotice` beside them |
| PLAN-31 | A page connects to `/admin/hub` with its cookie and the official client of JavaScript, WebSockets only and without negotiation. The policy of the panel for scripts and connections needs both. The page reconnects by itself after a changed permission, and reads through its own page first |
| PLAN-72 | In a browser a WebSocket has no header, so the package puts the token into the address. The server does not read it there. The web needs another way, for example the cookie of `Q-58` |

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-09 | Yes | Q-45 |
| PLAN-10 | Yes | None in the register |
| PLAN-11 | After PLAN-10 | Q-01 |
| PLAN-12 | After PLAN-10 | None in the register |
| PLAN-13 | After PLAN-09 to PLAN-12 | Q-73, Q-74, Q-83, Q-86 |

## 11. Timing

- Start 2026-12-23 14:15, request opened 15:47, its checks green 15:58, Damascus time.
- Waiting for the owner: none.
- CI minutes until this commit: 14.5 in one run, or 17 when every job is rounded up to a minute. The run of this commit and the one on `main` with `apk` come after it.
