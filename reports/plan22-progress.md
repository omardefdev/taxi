# PLAN-22 progress log

One line for each step, with what a later step or a second session needs. Start: 2026-12-30, 22:47 Damascus time.

| Step | State | Commit |
| --- | --- | --- |
| P-0 Preflight | Done | with the commit of P-2 |
| P-1 Branch and input commit | Done | `3ebea0f` |
| P-2 First try | Done | with this line |
| P-3 The ground: the SMS kind, the words, the tables, the event | Done | `ee08cbc` |
| P-4 The documents and the sample texts | Done | `a93ea39` |
| P-5 The acceptance and the registration | Done | `8e59303` |
| P-6 The number key and the number fingerprint | Done | `e539f9e` |
| P-7 The deletion code | Done | `4b034a9` |
| P-8 The deletion | Done | `7822210` |
| P-9 The other modules | Done | `b3255fd` |
| P-10 At one moment, restarts and two servers | Done | `f862e38` |
| P-11 The descriptions, the client and the core | Done | `7e25f48` |
| P-12 The app: the registration with the terms | Done | `e99b153` |
| P-13 The app: the profile, the deletion and the blocked account | Done | `e99b153` |
| P-14 The app: leaks, pictures and rules | Done | `57b6753` |
| P-15 The trial, and the tools that register a rider | Done | `57b6753` |
| P-16 Logs, the version of before, and what must not have changed | Done | `2cb026c` |
| P-17 Guide, specification, decisions, questions | Done | `2cb026c` |
| P-18 Pipeline, request and checks | Done. The checks of the last commit stand at the request | `1c18e47`, `b628d5a`, and the commits up to the request |
| P-19 Final report and merge | The report is written. The merge comes after the checks | The last commit of the branch |
| P-20 The test environment | Not yet: the message that started the run is the prompt alone and does not name the environment | |

The message that started the run also holds no word about a merge without checks of GitHub, and none about a change or a restart of the neighbour. PLAN-22 §3.17 and §3.18 decide what follows from that.

## P-0 Preflight (AC-22-a)

- `main` = `origin/main` = `b693283e9bdcd03668d2235c3cbe7c63fa13fe7d`. The tree held the two input files and nothing else. No branch `owner-decisions-before-plan-22` exists.
- **GitHub gave the last run on `main` no machine.** Run 52824979383 (`b693283`) was created at 22:36 and had every job in the state `queued` at 22:47, 22:57 and 23:08. The last green run on `main` is 52605695307, of PLAN-20. No run was started by hand.
- `gh` is signed in. Python 3.15.3, .NET SDK 10.0.405, Flutter 3.50.3 as pinned, Docker 29.9.3.
- `python tools/ci.py all` passed at the first run: `spec` 1 s, `server` 987 s, `apps` 132 s, `deploy` 148 s. No test failed by chance, so P-3 begins with no repair.
- This computer can run `python tools/ci.py apk`: the Android tools of Flutter are complete and their licences are accepted. Nothing was installed. P-14 runs the stage.
- The test environment runs `1eb3a2394da2` since 2026-12-30. The last step left everything of ours healthy there, the records of the trial switched off, and one invented trip in its ride. The neighbour was as before. No command went to the host.
- The image of the scanner that PLAN-21 pulled is removed, without force. The folder `C:\taxi-plan21` holds only scratch files of that plan, but its removal was not allowed here, so it stays.
- The first commit of the branch, `3ebea0f6c68050b6bafd60265c883fcd2b1e281e`, holds the two input files, unmodified.

## P-2 First try (AC-22-b)

Everything ran in `C:\taxi-plan22`, outside of the repository: one clone at `b693283` as the version of before, and one clone in which the change was built first. The databases were those of the test containers, and they are gone.

| # | Try | What it showed |
| --- | --- | --- |
| 1 | Ports and times | Right after the stage `server` 472 ports were in use, so **15,912 of 16,384 were free**. The stage took 987 s |
| 2 | An account without a number, at `b693283` | A sign-in with the old number makes a new account in `Registering`. With an old token whose session still lives, the profile and the change of the language answer `500`, and `IAccountContacts` throws `InvalidCastException`; a path that reads no rider answers 200. `IFirstNames` has no entry, `IAccountSearch` finds nobody. Without its session the old token gets `401 identity.session_expired`, and so does the refresh. **So the rows of the sessions have to go in the step of the deletion.** The check of the database that says it best: without `deleted_at` there is a number, and with it there is neither a number nor a name |
| 3 | The sessions | They end with their events, and their rows, devices and push tokens go, in one transaction. The outbox needs nothing of the rows: an event holds its whole body. The connection of the channel closes at once |
| 4 | The codes | The purpose is a column with the default `SignIn` in the database, so a row of the version of before is the code of a sign-in. The limit and the open code ask by number and app, whatever the purpose. A kind that `cfg.messaging.sms_events` does not name is not sent, and a stored value from before does not name the new one: it has to be completed when it is read. The two texts have 62 and 77 characters with a code of 8 digits and 60 minutes. That is one SMS each (70 and 160) |
| 5 | The number key | 32 bytes are 176 bytes when they are protected. They are the same after a restart, after a new signing key, and after each of the three steps of a change of the panel key. With another panel key reading throws `CryptographicException`, and so does protecting. Three servers that asked 30 times at one moment made one row. The HMAC of a number takes 0.6 microseconds |
| 6 | The samples | Two servers at one moment write them once, with one statement that inserts nothing when the type has a version. The tests start `Staging` and `Production` with a fast store and a silent provider: a server in `Production` also stops without the address of a store, and with the provider of the tests |
| 7 | The registration that needs the acceptances, with the helper as it was | 504 of 1,896 tests of the server failed in 64 classes: 500 of them at the helper `AppUser.EnterAsync`, and the rest in the test of the registration, the tests of the description and the page of the notification texts. **Decided:** the helper accepts after the name, and it demands `Registering` before the last acceptance. The host of the tests writes the samples with the code of the server |
| 8 | Every place with something of a rider | See below |
| 9 | The search | The name stands in `identity.riders.name` alone, and the number in `identity.riders.phone` and `identity.verification_codes.phone`. One search of every column of every table takes 0.3 to 0.4 s |
| 10 | A notification on its way while its row goes | The round finds no row and leaves it alone. No SMS follows a push that failed. An event of a trip that comes after the deletion made a row again, and with the push switched off it stayed as `Impossible`: so the round removes the rows of an account that nobody knows |
| 11 | An unknown event at `b693283` | It is marked as handled, without an attempt that failed, and the event behind it is handled too |
| 12 | The descriptions and the client | Both tools write the seven operations without being taught. Of the operations of before only the summary of `RegisterRider` differs |
| 13 | The places of the app | `Places.of` sends every session that is registering to `/registration`, and every blocked account to `/blocked`. It needs one more place, the deletion, that both may reach, and that only an app with a deletion has. `navigation_test.dart` walks a list of all places, which gets it too |
| 14 | A long text | 30,000 characters at 130 percent on 360 by 640: as one text 487 ms for the first build in Arabic, with a text for each paragraph 97 ms, and 15 ms for a step of scrolling. A list that builds lazily is faster still, but then neither a test nor a screen reader finds the button. **Decided:** one text for each paragraph |
| 15 | The proxy | The zone `codes` takes a second path in its matcher. `test_proxy.py` needs a client of its own for the new test, and section 18 of the conventions one row |
| 16 | The trial | `message_on(page, phone, kind)` reads any kind from the page of the team, on the computer and with `--environment`. The trial asks for the kind of the deletion code there |

**What holds something of a rider (item 8).** Nothing else in the models, the migrations and the code has an identifier, a number, a name or a text of a rider.

| Place | What it holds | How long | What a deletion does |
| --- | --- | --- | --- |
| `identity.riders` | Number, name, language, state | For good | Empties the number and the name |
| `identity.verification_codes` | Number, hash of a code | Until PLAN-40 | Removes the rows of the rider app |
| `identity.sessions`, `devices`, `push_tokens` | Account, device, token of a push service | Until the end or PLAN-40 | Removes the rows |
| `messaging.notifications` | Account, texts, the first name of a driver | `cfg.messaging.inbox_days` | Removes the rows |
| `trips.trips`, `trip_events`, `ratings` | Account, places, words of the rider about a trip | F-12/BR-7 | Nothing |
| `trips.trip_codes` | The protected code of an open trip | Until the trip ends | Nothing: no trip is open |
| `payments.payments` | Account | C-10/BR-1 | Nothing |
| `catalog.estimates`, `estimate_requests` | Account, two points | `cfg.fare.estimate_ttl_min`, and the round of the catalog | Nothing: they go by themselves within minutes |
| `trips.kept_answers`, `dispatch.kept_answers` | Account, the answer of a request, without a name or a number of the rider | `cfg.security.idempotency_ttl_h` | Nothing |
| The outbox and the inbox of each module | Identifiers alone | 7 days and 30 days | Nothing |
| `support.audit_entries` | Identifiers of accounts, never a number or a name | For good | Nothing |
| The fast store | Messages of the channel to an account for seconds, nothing by the number or the name | Seconds | Nothing |

**Facts of PLAN-22 that were wrong:** the limit of `cfg.messaging.sms_events` demanded only the code of a sign-in, and not both codes as before (D-470). It demands the code of a sign-in and the deletion code now, and the trip code stays free.

## P-3 to P-10 The server (AC-22-c to AC-22-p)

The steps lean on each other: a registration without documents, or a deletion without its fingerprint, is no state worth a test. So the server was built and tested as a whole in the scratch clone, and came here as one commit for each step. Each of these commits builds. The tests ran on the finished state.

**Tests of earlier plans that changed,** each because this plan changes its rule by a decision:

| Test or helper | Why |
| --- | --- |
| `Support/TaxiHost.cs`, `Support/Http.cs`, `Identity/AppUser.cs`, `Identity/IdentityServer.cs` | The helper accepts both documents after the name, and demands `Registering` before the last acceptance. The host writes the samples with the code of the server |
| `Identity/AccountTests.cs`, `CallerTests.cs` | A name alone finishes no registration. A session that is registering reaches the documents, the acceptances and the deletion |
| `Identity/CodeTests.cs`, `LeakTests.cs`, `Messaging/PlayedSms.cs`, `CodeMessageTests.cs` | A code has a purpose, and the deletion code is a kind of its own |
| `Identity/PublishedEventTests.cs` | A registration takes three requests, so its event has the sequence 3 |
| `Messaging/NotificationSmsTests.cs`, `NotificationLeakTests.cs`, `Panel/NotificationTextPageTests.cs`, `UnitTests/NotificationTextTests.cs` | The setting of the SMS kinds demands both codes, and the page has one more text |
| `Realtime/AppHubTests.cs` | One new test: the connection closes at a deletion |
| `OpenApi/DescriptionTests.cs`, `UnitTests/IdentityRuleTests.cs` | The new operations, and the rules of the new types |
| `packages/core/test`: the session, the channel, the client | An account is active after a name and both acceptances |
| `apps/rider/test/sign_in_test.dart` | The same, and a start without a connection offers to try again, because only the server knows the missing step |

**Every new rule was seen to fail,** in the scratch clone, with one broken rule at a time. 22 rules of the server: a version before its moment, a sample in `Production`, another number than the one in force, a name alone, a closed deletion while registering, a code for every purpose, a code to a number without a rider, a limit that forgets a deleted account, a block that is not seen, an open trip that is no obstacle, sessions that keep their rows, old fingerprints that stay, a key that stops everybody, a list that stays, a late notification that stays, a contact for a deleted account, a stored setting that is not completed, a database that lets an acceptance be changed, a deleted rider with a name, two deletions and two acceptances side by side, and the number key in the log. **The first run let one of them pass:** a stored list of the SMS kinds from before was replaced by the default, and no test saw it. The test says now that the choice of the staff stays.

## P-11 to P-14 The core and the rider app (AC-22-q to AC-22-u)

- The seven operations came into the description and the client without a change of the tools, and no operation of before has another form.
- 20 rules of the apps were broken in scratch copies in the same way, and a test failed at each. Two tests had to become sharper first: a text that changed begins at its first line, and the number of a blocked rider is in the search for leaks.
- The search for leaks knows the text of a document, the name that was typed, the number and the code. After a deletion the secure store of the phone is empty.
- The pictures of all new screens and states were looked at in both languages. One was wrong and is repaired: the ended code of a deletion showed the limit of the messages. The failure of a sending stands at its button now, and only an open trip at the top.
- `tools/texts.py check`, `tools/app_rules.py` and `tools/pictures.py` passed.

**The proxy** was broken too: without the second path in the zone `codes`, the test of the deletion codes failed, and the one of the sign-in codes passed.

**The build for Android.** `python tools/ci.py apk` passed on this computer in 127 s, with both apps and their check. No device has started either of them.

## P-15 The trial and the tools (AC-22-w)

| Trial | Result | Time |
| --- | --- | --- |
| `apps` | Passed twice | 85 s and 77 s |
| `sending` | Passed | 55 s |
| `notifications` | Passed | 92 s |
| `trip`, beside the map services | Passed | 192 s |

- **The pause at an environment** was tried once in a scratch copy, whose server kept the limit of three messages in ten minutes. The fourth code of the number came after 600 seconds, although the account had been deleted in between, and the trial passed in 683 s.
- The map services did not run before. `python tools/maps.py start` took 45 s, and `stop` ended them.
- The 280 tests of the tools passed in 24 s.
- **The rehearsal of a host of its own** passed in 27 min 57 s, and **the one of a shared host** in 26 min 11 s, side by side in two copies on two commits. In the first one a release with a migration held the server away for 8.6 s, one without for 8.1 s, one that fails and goes back for 19.1 s, and the ways back took 9.4 s without the copy of the database and 11.8 s with it. In the second one the played neighbour was as before after every part.
- The first release of a box has every migration, so it does not begin with riders of the version of before. `RidersFromBeforeTests` and P-16 are the proof for them.

## P-16 The version of before (AC-22-p, AC-22-v, AC-22-w)

- **A server of this branch left a database** with 5 riders, 3 of them deleted and one of these blocked, 8 acceptances, 3 fingerprints, and one event of a deletion that nobody had handled.
- **The server of `b693283` ran on it.** A rider signed in and read the profile. The number of a deleted account registered as a new one. A rider who had been registering finished with a name alone. The trial `trip` of that version took a trip from the request to the invoice, 6,407 m for 6,401 m of the line. The event that waited was handled.
- **The server of this branch ran again.** The three riders signed in and were active, also the two without an acceptance. The rider of the trip deleted the account, and the trip had the same content before and after. No event failed, and neither log has an error.
- `DeletionLeakTests` searched the log at its finest level, the events, the messages, the kept answers and the audit entries. It found nothing that does not belong there.
- `git diff --stat main` names no page of the panel, no permission, no role, no state of a trip, and nothing under `apps/driver/lib`. The modules Trips, Dispatch, Tracking, Payments and Catalog have no change. `python tools/db.py check` passed.

## P-17 The documents (AC-22-x)

Decisions D-536 to D-553, and D-554 in P-18, questions Q-167 to Q-175. The checker says 24 of 24. One question more than the prompt names: `Q-175`, about the time of an answer at the deletion with a number alone.

## P-18 Pipeline, request and checks (AC-22-w, AC-22-y)

- `python tools/ci.py all` passed at its first run, at `1c18e47`: `spec` 1 s, `server` 1,041 s with 2,770 tests under each culture, `apps` 130 s, `deploy` 138 s, 1,310 s in all. Right after the stage `server` **15,432 of 16,384 ports were free**, and 15,912 before the plan.
- The scan for secrets runs the archive that `ci.yml` names, checked by its hash, in the image of the .NET SDK that `deploy/server/Dockerfile` pins, without a network. No image of the scanner was pulled.
- **GitHub gives machines again.** Run 52824979383 on `main` began at 00:25 and ended red: `server (ar-SA)` failed in one test of PLAN-21, `CompactionStopTests.A_partition_that_cannot_leave_stays_and_the_next_round_goes_on`, and every other job was green, `apk` too. The test reads two runs that began at one moment of its clock, so their order is chance. Request 39, from another session of the owner, repairs it in the test alone. See the next points.
- The request is [omardefdev/taxi#40](https://github.com/omardefdev/taxi/pull/40). [Its first run](https://github.com/omardefdev/taxi/actions/runs/52850686798), at `2d994c2`, began within seconds: `spec` 6 s, `secrets` 6 s, `apps` 143 s and `deploy` 216 s were green. **Both jobs `server` failed after 11 min 33 s, in 1 of 2,770 tests: the same one of PLAN-21 as on `main`.** Request 39 was still open, and it belongs to another session. So this branch took its commit as it is (`96e66e9`, from `5a1cfd1`), and the merge of the one or the other changes nothing twice.
- **The second run of the stage `server` on this computer** left 15,417 ports free after 995 s, and failed in one test of PLAN-18 under `en-US`: `OfferRoundTests.An_offer_that_finds_its_driver_taken_is_left_out_and_the_next_one_gets_the_slot`. It passed in every earlier run. The test makes a second trip while a round asks the played route service, and the round waits 3 real seconds for that answer. The second trip takes 0.3 s on a quiet computer. In a scratch copy one of 2.9 s passed, and one of 3.4 s failed with the same message. That is how it can fail, and nobody saw how long it took in the failed run. `SearchHost` now lets this wait go by the clock of the test (`b6a4f48`): with 3.8 s and with 8.3 s the test passes, and it expects the same as before.
- Neither repair belongs to a rule of this plan. P-0 and P-18 of the prompt allow them, and both change tests alone.
- **With both repairs the stage `server` passed** in 983 s, with 2,770 tests under each culture. 15,352 ports were free at its end. The three runs of the stage at the end of this plan left 15,432, 15,417 and 15,352 free, and at least 5,000 are asked.
- [The second run of the request](https://github.com/omardefdev/taxi/actions/runs/52856970766), at `b628d5a`: every job was green but `server (ar-SA)`, which GitHub stopped after 20 minutes in the middle of the integration tests. Its log names no test. Its build took 73 s against 35 s in the first run, and its two checks 127 s against 66 s. **Started anew at the same commit it passed in 693 s.**
- The search for a hang: the 138 tests of the dispatch, which the repair touches, passed six times under load. All 1,977 integration tests passed on four cores in 658 s under `ar-SA`, and none took longer than 32 s. So the machine was slow, as far as anybody can see. It is not proven.
- That run had the time of each test: 2,357 s in all, and 114 s of them are new tests of this plan. The longest new ones are races of 100, which the plan demands.
- P-18 asks to make a job faster that took more than 17 minutes. The format check (40 s here) and the check of the database scripts (18 s here) need no culture, so they are a job of their own now, `server (checks)`: D-554. `python tools/ci.py server` runs everything as before. The tests of the tools passed, 280 of 280.

## P-19 Final report and merge (AC-22-y)

- `reports/plan22-final-report.md` is written, and the scan passed again over the first 20 commits of the branch. The commit after them changes the two reports alone, and the job `secrets` reads it.
- Removed: the six images `taxi/server` and `taxi/proxy` of this plan and the image of the .NET SDK. No container, no box and no map service of this plan runs. The removal of `C:\taxi-plan22` was refused by the same safety check as the one of `C:\taxi-plan21`, so both folders stay.
- The checks of the last commit, the merge and the run on `main` come after this line. They stand at the request and in the answer to the owner.

## P-20 The test environment (AC-22-z)

Not yet: the message that started the run does not name it.
