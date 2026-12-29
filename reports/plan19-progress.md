# PLAN-19 — Progress log

| | |
| --- | --- |
| Start | 2026-12-28 23:55, Damascus time |
| Branch | `plan-19-notifications`, from `afc0e41` |
| Input commit (AC-19-a) | `35d3279` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done, with tests of earlier plans that did not pass each time (below) |
| P-1 | Done |
| P-2 | Done. Its containers, its database and its scratch parts are gone |
| P-3 | Done. The older tests in a commit of their own (`9d10dfe`), the three settings, a setting that holds names, the kinds in one place, the questions of the modules, two messages, three migrations. AC-19-c |
| P-4 | Done. The reader of a text, the values, the reasons, the defaults in the code and in `07-notifications.md`. AC-19-f |
| P-5 | Done. The handlers of the eight events of a trip. AC-19-d and AC-19-e with P-9 and P-13 |
| P-6 | Done. The form of a list with a cursor and the four operations. AC-19-h. AC-19-g with P-14 |
| P-7 | Done. The push token in the module `Identity`. AC-19-m |
| P-8 | Done. The round, the interface of a push service, the test provider and its part of `/dev/sms`. AC-19-i |
| P-9 | Done. The note that a card was read, the push of an offer, the driver who fell silent. AC-19-j and AC-19-k |
| P-10 | Done. The own client of FCM. AC-19-l and AC-19-n |
| P-11 | Done. The SMS as the third step. AC-19-o |
| P-12 | Done. The alerts for staff. AC-19-p |
| P-13 | Done. The page of the texts. AC-19-q |
| P-14 | Done. The removal, restarts, two servers. AC-19-r |
| P-15 | Done. The way out through the proxy, and `push-key`. AC-19-s |
| P-16 | Done. The descriptions and the client. AC-19-v |
| P-17 | Done. The trial of the notifications. AC-19-t begins |
| P-18 | Done. The test that reads the log, the comparisons, and the faults planted on purpose. AC-19-u |
| P-19 | Done. The stage `deploy` and both rehearsals. AC-19-s, AC-19-t |
| P-20 | Done before P-19, because the rehearsals run at the commit that holds everything else. AC-19-x |
| P-21 | The pipeline and the ports are done. AC-19-w. The request is open |

## P-0 (AC-19-a)

| What | Found |
| --- | --- |
| Decisions of the owner before this plan | No branch `owner-decisions-before-plan-19` |
| `main` | Equals `origin/main` at `afc0e41`. The tree has the two input files of this plan and nothing else |
| The last run on `main` | [52375745565](https://github.com/omardefdev/taxi/actions/runs/52375745565), green: `spec`, `server` twice, `apps`, `secrets`, `deploy` and `apk`. `map` and `release` did not run, as they should |
| Tools | Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3, `gh` signed in |
| The four folders of PLAN-18 | `C:\taxi-faults-0`, `-1`, `-2` and `C:\taxi-rehearsal-18` were copies of this repository, and nobody had changed them since that plan. They are gone |
| What stood on the computer | Containers of other projects of the owner run. The database of the development stands still. Images of earlier plans. All of it stays |
| `python tools/ci.py all` | **Not in one run.** See the next table |

| Run | Result |
| --- | --- |
| 1 to 3, with `python tools/ci.py all` | Failed, each time on an older test: `FastStoreTests.A_store_that_is_full…` or `StopTests.On_the_signal…`. `spec`, `apps` and `deploy` passed |
| 4, the stage `server` alone, in the unchanged copy | **Passed**, 1,982 of 1,982 tests for each culture, in 643 s |

## P-2 (AC-19-b)

Tried in a scratch copy of `afc0e41` and in scratch containers of the pinned images, all under one folder outside the repository.

| Item | What it showed |
| --- | --- |
| 1. Ports | Right after run 4 of P-0, **15,211 of 16,384 were free**. This is the number before the plan |
| 2. A handler that fails | One more handler of `trips.trip.accepted.v1` that always throws. `Dispatch` still hears that event, because each handler is called for itself. Every later event of the trip waits for every module: the arrival, the start, the end and the completion were handled only when the event was parked after 12 tries, about 29 minutes later. Until then `Payments` made no payment. An event of another trip was handled at once |
| 3. The events | Each event names what its kind needs, except the name, the arrival time and the number, which are asked. `TripEnded` has the fare, `TripCancelled` the actor, the reason and the driver or none. At `trips.trip.accepted.v1` the offer may still be `Open`, so its result says nothing. The last offer of this driver for this trip tells the arrival time, also for an offer of staff and for a trip that searched twice |
| 4. The inbox | `MapEvents` adds `messaging.inbox_events` and nothing else. The transaction of a handler is open while it asks another module, and the handlers of `Dispatch` do the same. Each question reads one row by its key |
| 5. Rows that are due | 1,000 rows, two workers, a service of 50 ms, ten side by side for each worker: 3.3 s, each row once, and no transaction was open while the service was asked. A worker takes a row by moving its moment into the near future, `FOR UPDATE SKIP LOCKED`, and commits. A row whose worker stopped is due again when that moment comes |
| 6. The list | A million notifications of 10,000 persons, 484 MB. The newest 20 in 0.2 ms, the 20 after a cursor in 3.7 ms, the unread ones in 1.4 ms, reading up to one in 2 ms. The removal reads the whole table, 0.2 s when nothing is old and 0.4 s for 100,000 rows. It needs an index over the moment, or few rounds |
| 7. The note beside an offer | The guard refuses every change of an offer but its result, so the note is a row of its own table. 1,000 acceptances with 5 readings of the card at the same moment: none failed. The median went from 2.2 to 3.2 ms, on a busy computer |
| 8. The texts | Every text of PLAN-19 §3.3 fills in right with and without its values, and the wrong ones are refused. With the longest values each needs one SMS, but the acceptance and the alert, which need two. A verification code fits into one, with 59 signs |
| 9. FCM on 2026-12-29 | As PLAN-19 §2 says. `fid` is the field for an installation. `token` is deprecated and takes an installation too for some time. `android_v2` is a preview. A refusal with 400 has an `FcmError` in its details when the installation is wrong, and a `BadRequest` when the message is. The documentation asks for at least 10 seconds before a second try, for 60 seconds after a 429 without `Retry-After`, and for pauses that grow. An access token lives for at most an hour |
| 10. The signature | `RSA.ImportFromPem` reads the key of the file with its `\n`, `SignData` with SHA-256 and PKCS #1 signs, and the public half agrees. No package is needed |
| 11. A played service | `PlayedMapService` is a small server on a free port of the loopback, with an answer that a test chooses, a silence and a break. The played push service is made the same way, and checks the signature |
| 12. `/dev/sms` | Each reader looks for the number of a phone and takes the next six digits after it. A second table below the SMS that names no phone number changes nothing for them |
| 13. The way out | A second address of the proxy on the inner network, with two paths, each with one method and one name outside. Both questions pass with their body and their key, everything else got 404, nobody outside reached the address, and the log had no line about it. A question with a query passed in the first form, and must be refused. The proxy trusts the authority that `SSL_CERT_FILE` names, so a test gives it a played one |
| 14. A setting with a list | A setting has one text and one check. A list needs its known names, those that must be there, and one order for its text. No app gets it. The limits table needs a row for it |
| 15. Descriptions and client | Both tools write a `GET` with `limit` and `cursor`, a `PUT` that answers 204, a `DELETE`, an event for both apps, and one for the panel alone, which the client leaves out. No tool has to learn anything. Three tests hold lists of the operations and the events |
| 16. The page of the texts | `RecordPages` finds a record by a UUID, adds and deletes. A kind has a key and does neither, so its page derives from `PanelPages` and takes the views and the parts of a form |

Facts of PLAN-19 §2 that were wrong: none.

## Tests of earlier plans that changed

| Test | Why |
| --- | --- |
| `Deployment/StopTests.cs` | Named by P-3. The second client has a limit of 5 seconds, so a question without an answer is asked again |
| `Panel/VehiclePageTests.cs` | Named by P-3. It makes the record that it expects |
| `Store/FastStoreTests.cs` | **Not named by P-3.** The test of a full store failed in two runs of P-0, before any change. When its filling is repeated, it goes on at the next number. It expects what it expected before |
| `Messaging/SmsTests.cs`, `Identity/CodeTests.cs` | The text of a verification code has the counted noun now, «دقيقتين» (PLAN-19 §3.3) |
| `Trips/TripNewsTests.cs` | A connected app hears `NotificationCreated` beside the state of its trip |
| `Trips/ChannelJoinTests.cs` | The same. It also waits until the messages of `Messaging` are out, and not only those of `Trips` |
| `Realtime/RealtimeDescriptionTests.cs`, `OpenApi/DescriptionTests.cs`, `packages/core/test/client/taxi_client_test.dart` | Their lists of the messages, the paths and the methods got the new ones |
| `deploy/tests/test_address.py`, `test_certificate.py`, `test_map.py`, `test_proxy.py`, `test_environment.py` | The inner network has addresses of its own, because the proxy listens at one of them. `test_environment.py` has the whole way of a push once |
| `Identity/AppUser.cs`, `Support/TaxiHost.cs`, `deploy/tests/stage.py` | Helpers, no tests |

## The commits

The prompt asks for a commit after every step. P-3 to P-14 and P-16 are **one** commit: the kinds, the texts, the tables and the round were built into each other, and no step of them would have built alone afterwards. From P-15 on each step has its own.

## The steady tests (AC-19-w)

`StopTests.On_the_signal…`, `VehiclePageTests.A_vehicle_type_is_added_changed_and_deleted` and `FastStoreTests.A_store_that_is_full…` passed 20 times of 20, each in a row.

## Times

| What | Time |
| --- | --- |
| From the acceptance of a trip to `NotificationCreated` in a connected app, with a server that works by itself (AC-19-h) | 98 ms |
| 1,000 acceptances without a reading of the card (AC-19-j) | Median 56.9 ms, 99 of 100 below 90.1 ms, 59.5 s together |
| 1,000 acceptances with a reading at the same moment | Median 56.7 ms, 99 of 100 below 93.3 ms, 59.6 s together. Each got its trip |

What the handlers of this plan add to an event of a trip, in a scratch copy, 100 trips each and two runs of each kind:

| The step | Without them, median | With them, median |
| --- | --- | --- |
| Accepted | 19.0 and 21.4 ms | 25.0 and 27.4 ms |
| Arrived | 13.5 and 14.8 ms | 18.0 and 19.6 ms |
| Started | 12.9 and 14.7 ms | 17.7 and 19.2 ms |
| Ended | 13.1 and 15.3 ms | 17.7 and 18.5 ms |
| Completed | 21.4 and 24.6 ms | 25.7 and 28.1 ms |

So a step of a trip takes 3 to 6 ms more until every module has heard of it.

## P-16 (AC-19-v)

- The description of the interface: exactly six new operations with six new schemas and the group `devices`. The one of the channel: two new events with four new schemas. Nothing else changed. `TripNeedsAttention` is for the panel, so the client of the apps leaves it out.
- The client: 238 and 31 lines more, all written by the tool. No tool had to learn anything.
- The stage `apps` failed once, because the list in a test of the client did not have the six methods yet.

## P-17 The trials on this computer

| Trial | Result | Time |
| --- | --- | --- |
| `apps` | Passed | 52 s |
| `sending` | Passed | 31 s |
| `notifications` | Passed. The push went out 63 s after the last place | 69 s |

All three with the start of the server: 272 s.

## P-18 What must not have changed

`git diff --stat afc0e41`: no screen of an app, neither the list of the permissions nor the roles, no step of a trip, no table of the module `Trips`, and no result of an offer. In `Trips` only the number of a trip for another module is new. `python tools/db.py check` finds no difference between a model and its migrations, and the three new migrations only add.

`NotificationLeakTests` and the test of the page passed 20 times of 20 under each culture.

The page of the texts was opened once in a browser of the agent from its saved HTML: the list, the form with its examples, and a refusal.

### Faults planted on purpose

Every new rule was broken once in a copy outside the repository, 110 faults in the server, and the tests of its part ran. 93 were seen at the first try.

| What | Count | What became of it |
| --- | --- | --- |
| A rule that no test saw | 14 | Twelve tests or assertions are new, for thirteen of them: an SMS after a later try, the share of a pause, the language of an SMS, from when an offer and a notification wait, the longest name, a second reading of a card, a push token that comes with the end of its session, a text that equals the default, the proxy, the trace number and the other address of the client of FCM, and the call of the round for a push that goes at once |
| One of these 14 | 1 | The rule said the same as the library: a cursor whose last sign has other bits. The line is gone, and its test stays |
| A fault that did not build | 4 | Planted in another form. One of them is among the 14 |

After that each of them was seen. The new tests are in the commits of P-18.

The way out has eleven rules in the proxy: the address, the method, the path, the question, the length, the name outside, the certificate of that name, the removed headers, the time and the log. Each was broken for itself, and exactly one test saw each.

## P-19 The tools and the rehearsals (AC-19-t)

The stage `deploy` alone passed in 146 s. The rehearsals ran in a new copy outside the repository, each from nothing.

| Rehearsal | Result | Time |
| --- | --- | --- |
| A host of its own, at `b796548` | Passed, with every part: setup, images, release, maps, team, trials, limit, drills, exchange, containers, logs, secrets, scan, off | 1,123 s |
| A host with a neighbour, at `e7d70fb` | Passed, with every part, the new one `push` among them. The neighbour was asked 933 times in 932 s and answered each time. It was as before after each part | 956 s |

- The trial of the notifications passed in both.
- `push`: `push-key` with a made-up key took 8 s with the new start of the server. One push went out through the proxy to the played service. No log and no output of the tool had a part of the key, the push token or the text. Then the key went.
- The first start ended at the part `maps`, because a new copy has no map. The first run of the shared one ended in the part `push`, which had never run before and had three mistakes of its own: how it put a path together, where it looked for the text of a push, and a file name that its own check found again. Nothing outside this part changed between the two commits.

## P-21 The pipeline and the ports (AC-19-w)

`python tools/ci.py all` passed at `b716a1f`, at the second try. The first one stopped at the order of the imports of one file.

| Stage | Time |
| --- | --- |
| `spec` | 1 s |
| `server` | 847 s, 2,293 tests for each culture. Before the plan 643 s with 1,982 |
| `apps` | 123 s |
| `deploy` | 142 s |

The stage `server` ran once more alone and passed in 828 s. **15,722 of 16,384 ports were free** right after it, and 15,211 before the plan. AC-19-w asks for 5,000.

The request is [omardefdev/taxi#34](https://github.com/omardefdev/taxi/pull/34). [Its first run](https://github.com/omardefdev/taxi/actions/runs/52424699758), at `24d781c`, had two red jobs:

| Job | Cause | State |
| --- | --- | --- |
| `deploy` | `test_environment` changed the rights of files that a container had made. On Linux they belong to another user | Repaired in `db2e1fd` |
| `secrets` | The scan of the whole history names two lines of `c2d1845`. **Neither is a secret:** the marks of a private key around bytes that the test makes from one repeated value, and the text `assertion=planted-assertion`. `db2e1fd` writes both in another way, but the commit stays in the history, so the job stayed red | The owner allowed an exception for exactly these two lines on 2026-12-29. It stands in `.gitleaksignore` (D-482), and with them the same version of the scan on this computer found nothing up to `db2e1fd`. Later commits hold texts alone, and Docker was closed when they were written, so the job on the request scans them first. Every other job was green in [the second run](https://github.com/omardefdev/taxi/actions/runs/52427222584) |

## After the merge: a shorter pause of a release (D-483)

The release of PLAN-19 on the test environment, on 2026-12-29, left the server away for 93.6 s. The guide said about ten seconds. The owner asked for a shorter pause on the same day, in a request of its own.

| Where the 93.6 s went | Time |
| --- | --- |
| The stop of the server | 3 s |
| The container of the database, made again because the path of its files has the version in it | 9 s |
| The migrations, most of it the start of their program | 25 s |
| The database and the fast store | 14 s |
| The new server | 23 s |
| The proxy and the maps, after the server | 12 s |
| The checks | 7 s |

**What changed:** the database runs on, the program of the migrations starts before the stop and waits for a word, the server waits only for what it needs, and its image is compiled ahead of time.

One container with three tenths of the usual share of a processor, on this computer, both images side by side, the middle of two rounds:

| | Before | Now |
| --- | --- | --- |
| `migrate` with nothing pending | 20.7 s | 14.9 s |
| The server until Compose calls it ready | 36.2 s | 19.0 s |
| The size of the image | 264 MB | 299 MB |

The rehearsal of a host of its own:

| | Before | Now, first run | Now, second run |
| --- | --- | --- | --- |
| Pause of a release with a migration | 24.5 s | 8.1 s | 7.8 s |
| Pause of a release without a migration | Not measured | 7.7 s | 9.6 s |
| A release that fails and goes back | 32.6 s | 15.7 s | 20.4 s |

- The first run stood beside the shared rehearsal, and the second one beside the stage `server`. The second one has the guard for a changed network, which came after a review.
- **The step from the older programs was tried in the box with a neighbour**, because no rehearsal has it. It ran at `8840e2d`:

| Step | The server was away |
| --- | --- |
| The new version, released by the programs of PLAN-19 | 16.2 s |
| After `setup`, the first release with the new programs. The container of the database is made again | 11.8 s |
| A release after the way back to a version from before. The container is made again too | 10.8 s |

- The rehearsal compares the container of the database and its last start before and after two releases. Both stayed the same.
- A release that is killed while the program waits leaves no container behind and changes nothing: tried once by hand with the real image. The container was gone after half a second.
- 16 rules of the release and two of the server were broken once in a copy. Four of the first ones were not seen at first, and have a test now.
- The stages passed here on the repaired code: `server` in 634 s with 2,296 tests for each culture, and `deploy` in 152 s. The first run of `server` stopped at ARCH-10, because the wait of `ready` read a clock. It ends by a timer now. `apk` did not run, because nothing of the apps changed.
- **Not measured: the pause on the test environment.** The first release there needs `setup` before it, and makes the container of the database again one last time. Both need the word of the owner.
