# PLAN-20 — The trip code, the invoice and the rating

| | |
| --- | --- |
| Wave | 1 (The first release). Its seventh plan |
| Depends on | PLAN-16 (the trip with its states) and PLAN-19 (the texts, the SMS and the alerts). It takes the accounts of PLAN-05, the key ring of PLAN-06 and the acceptance of PLAN-18 as they are. It starts from `main` at `2c13bfb`, the merge after PLAN-19 |
| Unblocks | PLAN-25 (the code and the rating in the rider app), PLAN-26 (the history and the invoice), PLAN-29 (the driver types the code), PLAN-30 (the history of the driver), PLAN-32 (the trip page of staff), PLAN-33 (the average of a driver) and PLAN-65 (the driver rates the rider) |
| Form | Build phase: code and tests. The proof is the pipeline on the owner's computer, the green run, and a trial that runs one whole trip with the code of the apps. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-29 |
| Execution prompt | `docs/plans/execution/PLAN-20-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-16 a trip can be requested, and since PLAN-18 a driver takes it and arrives. There it ends, because every code is wrong and no ride starts. With this plan a trip goes its whole way at the server.

Each acceptance makes a code of four digits. The rider gets it by SMS and reads it in his trip, the driver types it, and the ride begins. After five wrong codes nobody can type another one, and staff hear of it at once and issue a new code.

At the end the confirmed cash issues an invoice, and the numbers of the invoices have no gap. Both parties have a list of their past trips. The rider rates the driver with stars, four criteria and a comment, and the riders after him see the average.

No screen of an app and no page of the panel is built here: PLAN-25, PLAN-26, PLAN-29, PLAN-30 and PLAN-32 do that. The SMS goes to the test provider until PLAN-37, and the final fare counts the planned distance until PLAN-21.

After the merge the agent brings the test environment of the owner to this state (§3.16) and runs one whole trip there, so that the owner runs no command. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «وحدات الخادم» in the row of `Trips`, «نموذج البيانات» with `Trip`, `Rating` and `Driver`, the transitions of a trip, and the row of the regulator's requirement for a code |
| `docs/plans/ROADMAP.md` | The row of PLAN-20, and the rows of PLAN-21, PLAN-22, PLAN-25, PLAN-26, PLAN-29, PLAN-30, PLAN-32, PLAN-33, PLAN-37 and PLAN-65 |
| `docs/spec/capabilities/C-05-trip-code.md`, `docs/spec/features/F-10-trip-history.md`, `docs/spec/features/F-11-driver-rating.md` | The three that name this plan: the code, the history with the invoice, and the rating |
| `docs/spec/05-trip-lifecycle.md` | T-03, T-06, T-08 and T-09, the order of the checks, the help from staff, and section 8 with what is still to come |
| `F-05`, `F-08`, `F-09`, `F-12` and `F-16`, and the capabilities C-10, C-14, C-15 and C-16 | The criteria that wait for a code, an invoice or a name |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `07-notifications.md`, `08-screens.md`, `10-compliance.md`, `11-open-questions.md` | Sections 1 to 5, 7, 9 and 13 of the conventions. RL-1 to RL-8 and `perm.trips.trip_code.view`. Three rows `cfg.trip.*`. The row `ntf.trip_code_rider`. S-R-09, S-R-11, S-R-12, S-D-07, S-D-11 and S-A-05. R-07. `Q-08`, `Q-32`, `Q-43`, `Q-126` and `Q-131` |
| `docs/DECISIONS.md` | D-080, D-100, D-108, D-259, D-333 to D-368, D-429, and D-441 to D-483 |
| `docs/dev/README.md`, `reports/plan19-final-report.md`, `reports/plan16-final-report.md` | Sections 4 to 9 and 11 of the guide. What each of the two plans tells this one |
| `src/Taxi.Modules.Trips`, `src/Taxi.Modules.Messaging`, `src/Taxi.Modules.Identity`, `src/Taxi.Modules.Dispatch`, `src/Taxi.Modules.Payments`, `src/Taxi.Shared`, `src/Taxi.Persistence`, `src/Taxi.Host` | The trip with its one function, the SMS and the texts, the names and the key ring, the acceptance, the payment, the lists with a cursor, the kept answers, and the commands of the server |
| `tools/live_trial.py`, `packages/core/tool`, `deploy/host/host.py` | The trials with the code of the apps, and the commands that a person of the team may run |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `2c13bfb`, the merge of the shorter pause of a release (D-483). Its tree is clean. Gate G0 is open.
- `ITripCodes` in the module `Trips` says of every code that it is wrong. So outside the tests no ride has ever started, and no trip is completed anywhere.
- One function moves a trip, `Trip.Take`, and one service calls it, `TripSteps`. A step is saved in one transaction with its trip event, its event for the modules, its message for the apps and the audit entry of staff. When somebody else changed the trip meanwhile, the step is tried again, at most five times.
- An exception takes a transaction back. So a refusal of today stores nothing.
- A completed trip keeps the five parts of its fare, its metres and seconds, the received amount and what is uncollected, and the vehicle as it was at the acceptance. The module `Payments` stores its own row from the event, in its own transaction, a moment later.
- The answer of a trip has no code, no name of anybody, no number of an invoice and no rating. It shows the vehicle to the rider while a driver holds the trip. `GET /trips/current` has the open trips, and nothing lists the past ones.
- The account of a rider and of a driver has one field for the name, 2 to 60 letters. RL-4 and RL-8 speak of a first name, and no rule says what that is. The notification of an acceptance has the whole name of the driver.
- PLAN-19 left a shared form for a list with a cursor. It is ordered by identifiers that grow with the time.
- `ntf.trip_code_rider` has its row and its key, and no kind in the code. `cfg.messaging.sms_events` names it by default. `ISmsSender` asks for every value of a kind, and does not ask that setting.
- The Arabic text of that row needs a second SMS as soon as the first name and the plate have more than 17 signs together. «عبد الرحمن» with a plate of ten signs has 20. C-16/BR-7 wants one SMS where that is possible.
- An acceptance took 57 ms in the median in a test of PLAN-19. A provider of SMS may need seconds. D-080 and the guide say that a code goes out inside the request that makes it. That was written for the verification code, whose sender waits for it.
- The framework has a key ring for the cookies of the panel and for the second step of staff. It stands in `identity.panel_keys`, encrypted with a key that only the configuration has, and every server of an environment has it.
- `attemptsLeft` is a member of an error already. The conventions have `trips.code_wrong`, `trips.already_rated` and `trips.rating_closed`, and nothing answers with the last two yet.
- `perm.trips.trip_code.view` exists. A system administrator, an operations supervisor and customer service hold it.
- `trips.trip.attention_needed.v1` has three reasons and `TripNeedsAttention` four. The handler of the module `Messaging` fails on a reason that it does not know, and a handler that fails holds back every later event of its trip.
- The database refuses to delete a trip, and to change or delete a trip event and a payment. It lets an ended trip be changed.
- A way back of a release keeps the database as it is, so the version of before must work with the new tables.
- Three pieces of code read a verification code from the page `/dev/sms`, as the first six digits in the newest row of a number: `live_server.dart` in `packages/core`, `code_on` in `tools/live_trial.py`, and `sign_in` in `deploy/tests/stage.py`. A plate can have six digits, and the SMS of a trip code names one.
- `/public` and the panel have no page about an invoice, and `Q-43` still asks for the name of the company.
- `Q-08` and `Q-32` belong to the company and come before this plan: the criteria of a rating, and the length and the attempts of a code with the help from staff. Both are open, with defaults.
- A trial of a trip needs records of the catalog: a zone, because `cfg.maps.service_area_required` is on, a service type, a vehicle type, a vehicle that a driver has, and a published version of a fare rule. Such a version cannot start in the past. It also needs the route service. A live build of the maps is on the owner's computer.
- The test environment runs `2c13bfb63bf9` since the morning of 2026-12-29. All seven containers of ours are healthy, and the neighbour was as before after each step. The server was away for 76.5 seconds in that release. Without what happened only once, the next one should take it away for about 40. That is a calculation and no measurement.
- The stage `server` runs 2,296 tests for each culture, and took 634 seconds on the owner's computer at its last run. In the request of PLAN-19 its two jobs took 13:07 and 11:00, the job `deploy` 3:16 and the job `apps` 2:05. A run of the stage left 15,722 of the 16,384 ports of Windows free. The pipeline stops a job `server` after 20 minutes.
- The job `secrets` reads the whole history. A made-up value that looks like a key made it red in PLAN-19, and only the word of the owner could allow it.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The code of a trip

- **Every acceptance makes one code** (T-03), in the transaction of the step, also for an offer of staff. A trip that went back to the search gets a new one with its next driver.
- A code is a text of random digits, as many as the trip keeps from its request. It can begin with a zero. The digits come from the source that the platform has for secrets.
- **A new code is different from the code of every other open trip, and from every earlier code of its own trip.** Two acceptances at one moment choose one after the other.
- **It counts in `Accepted` and in `Arrived`.** It ends with the start, with a cancellation, and when the driver gives the trip back. After that it opens nothing.
- **No table holds a code that somebody can read.** It stands encrypted with the key ring of the server. A copy of the database alone shows none. When the trip has ended, the encrypted code is gone too. What stays is when it was made, which staff member issued it, how many attempts were left, and what became of its SMS.
- A trip in `Accepted` or `Arrived` whose code is not there, or cannot be opened, counts as one with a locked code (§3.2). Its rider reads no code then. Staff hear of it as soon as its driver types one, and issue a new one. It can come from an older version, or from a key ring that was lost.

### 3.2 The attempts

- `POST /trips/{id}/start` keeps its form. The state is asked before the code, so a driver who types it too early gets `trips.invalid_transition` (C-05/AC-3).
- Digits count in both forms, and spaces around them do not count. A text that can be no code of this trip, because of a letter or of another number of digits, is `common.validation_failed` and takes no attempt.
- **A wrong code takes one attempt.** The answer is `trips.code_wrong` with `attemptsLeft`. The attempt is stored although the request is refused.
- **With the last attempt the code is locked.** From then on every code is refused with `trips.code_locked`, the right one too, until staff issue a new one (§3.5).
- **Requests of one moment are compared one after the other.** A hundred at once try no more codes than attempts are left.
- Staff hear of a lock at once: `trips.trip.attention_needed.v1` gets the reason `CodeLocked`, once for a code, and `TripNeedsAttention` brings it to the open pages. No page listens before PLAN-31.
- The driver can still report that the rider did not come, or give the trip back.

### 3.3 Who sees a code

| Who | What he sees | Where |
| --- | --- | --- |
| The rider of the trip | The code, in `Accepted` and `Arrived` | His trip, as `code`, and the SMS |
| Its driver | How many digits it has and how many attempts are left, in `Arrived`. **Never the code** (C-05/BR-4) | His trip, as `codeEntry` |
| Staff with `perm.trips.trip_code.view` | The code while it counts, with an audit entry for each reading | §3.5 |
| The team, in `Development` and in the test environment | The SMS of the test provider | The page `/dev/sms` |

- **Nobody else, and nowhere else:** no log, no text of an error, no event, no message of the channel, no push, no list of notifications, no kept answer and no audit entry holds a code.
- The rider app reads the code in its trip when it hears `TripStatusChanged`. When a code is new and the state is not, `TripCodeRenewed` tells both apps to read the trip again. It holds no code either.

### 3.4 The SMS of a code

- `ntf.trip_code_rider` goes out by SMS **once for each code**: at an acceptance, and for a new code of staff. So a usual trip has exactly one SMS (F-12/AC-5).
- **The driver who accepts does not wait for it.** It goes out right after the transaction in which the code was made, from the table in which the code stands encrypted. No event carries it.
- It is noted before it goes out, so it never goes twice. When a server stops before that, another one sends it, as long as the code counts.
- What became of it stands beside the code: `Waiting`, `Sending`, `Taken`, `Impossible` or `Failed`. `Sending` stays when a server stopped in the middle, and then nobody knows.
- A provider that fails or does not answer in 10 seconds `[proposed]` holds nothing back. Nobody tries again: the rider has the code in his trip, and staff can read it to him (C-05/AC-8). PLAN-37 brings the second provider.
- It is `Impossible` while `cfg.messaging.sms_events` does not name the kind, and when the code ended before its turn came. `ISmsSender` asks that setting, and says whether the message goes to a provider.
- It has the language of the rider's account (C-16/AC-7). Its values are the code, the first name of the driver and the plate. A name that is missing or has more than 30 signs `[proposed]` is left out.
- The Arabic text becomes shorter, so that it needs one SMS with a first name and a plate of 20 signs together. Staff can change it on the page of the texts. The English one stays:

| Kind | Arabic |
| --- | --- |
| `ntf.trip_code_rider` | رمز رحلتك {code}. أعطه للسائق[ {driverName}] عند الركوب.[ المركبة {plate}.] |

### 3.5 What staff do

`IStaffTrips` gets two acts, both with `perm.trips.trip_code.view`:

| Act | What it gives | Its audit entry |
| --- | --- | --- |
| Read the code | The code, or that there is none that can be read, when it was made, the attempts that are left, and what became of its SMS | `trips.trip_code.opened` |
| Issue a new code | The same of the new one | `trips.trip_code.renewed` |

- Both ask for the permission before they say whether the trip exists. They work in `Accepted` and `Arrived`. In every other state the answer is `trips.invalid_transition`.
- A new code can be issued whether the old one is locked or not. The old one ends at that moment, the new one has all its attempts, it goes out by SMS, and both apps hear `TripCodeRenewed`.
- **No entry holds a code** (C-14/BR-6). When the entry cannot be stored, nobody gets the code.
- No page is built. PLAN-32 shows the code after a click, and staff check the phone number of the caller before they read it out (C-05 section 4).

### 3.6 First names

- **The other party of a trip sees a first name and never a whole one** (RL-4, RL-8).

| Who | Sees | When |
| --- | --- | --- |
| The rider | The first name of the driver and the vehicle | While a driver holds the trip, and in a completed trip, because its invoice names both |
| The rider | The average of the driver (§3.11) | While a driver holds the trip |
| The driver | The first name of the rider | In every trip that he holds or held at its end |

- No answer has a phone number. The call comes with PLAN-25 and PLAN-29 (`Q-36`).
- The trip keeps the first name of the driver as it was at the acceptance, as it keeps the vehicle. It leaves the trip when the driver gives it back.
- The first name of the rider is asked of the module `Identity` at each reading. The trip does not keep it, so a changed or a deleted account changes what the driver sees.
- **The first name is the first word of a name.** The second word belongs to it after «عبد», «أبو» and «أم», after `Abd`, `Abdul`, `Abdel` and `Abu`, and when it is «الدين» or «الله». So it is «أحمد», «عبد الرحمن», «نور الدين» and «أبو بكر».
- The notification of an acceptance names the driver in the same way from now on.

### 3.7 What the answer of a trip gets

| Member | For | When it is there |
| --- | --- | --- |
| `code` | The rider | In `Accepted` and `Arrived` |
| `codeEntry` with `length` and `attemptsLeft` | The driver | In `Arrived`. 0 attempts say that the code is locked |
| `driver` with `firstName` and `averageRating` | The rider | As §3.6 says. The average is null before the fifth rating and in a completed trip |
| `rider` with `firstName` | The driver | Always |
| `invoiceNumber` | Both | In `Completed` |
| `rating` with `stars`, `criteria` and `comment` | The rider | When he has rated the trip |
| `ratingOpenUntil` | The rider | In `Completed`, while he can still rate it |

- As before, a member that is not for the reader or not there yet is null. `vehicle` is there for the rider in a completed trip too.
- Every other member stays as it is, and so does every path of PLAN-16.

### 3.8 The invoice

- **T-08 issues the invoice in its own transaction** (F-10/BR-6). A completed trip has exactly one, at once, and it does not wait for the module `Payments`.
- **The numbers begin with 1, grow by one, and have no gap.** A completion that is refused, fails or is tried again leaves none. Completions of one moment wait for each other, for the few milliseconds of their transactions.
- `GET /trips/{id}/invoice` is open to both parties. A trip that is not completed has no invoice: `common.not_found`.

| What it has | Members |
| --- | --- |
| What it is | `number`, `tripNumber`, `issuedAt` |
| Who drove | `driverFirstName`, `plate` |
| The way | `pickup`, `dropoff`, `distanceMetres`, `durationSeconds` |
| The fare | `flagFall`, `distance`, `time`, `minimum`, `rounding` and `total`. The first five add up to the last |
| The payment | `paymentMethod` and `received`. An app shows the received amount when it differs from the total (F-09/BR-5) |

- **It is a view of its trip and never changes** (F-10/BR-9): the database refuses every change of a trip that has ended (§3.13).
- It has no word in a language, so it is the same in both. The name of the company is no member of it: the apps show the name that they carry (`Q-43`, PLAN-26).
- No PDF and no print.

### 3.9 The trip history

`GET /trips` has the past trips of the caller, with `limit` and `cursor` as conventions section 9 says. The newest request comes first.

| `result` | For the rider | For the driver |
| --- | --- | --- |
| `Completed` | Yes | Yes, when he drove it |
| `Cancelled` | Yes | Yes, when he held it at its end |
| `NoDriverFound` | Yes | No |
| `GivenBack` | No. The rider sees the trip with its final result alone | Yes: he gave it back, and the app calls it "cancelled by you" (F-10/BR-4) |

- An item has `id`, `number`, `result`, `requestedAt`, `endedAt`, `serviceTypeName`, `pickup`, `dropoff`, `finalFare` for a completed trip, and for a rider `canBeRated`. `endedAt` is the moment at which the trip ended for the caller.
- **A trip that the driver gave back has no places in his list,** and `GET /trips/{id}` still does not know it for him. The trip went on without him.
- An open trip is not in the history. A trip stays there without a limit of time (F-10/BR-5).

### 3.10 The rating

- `POST /trips/{id}/rating` with `stars` from 1 to 5, `criteria` and `comment`. The answer is the trip with its rating.
- **The four criteria** are `SafeDriving`, `GoodTreatment`, `CleanVehicle` and `Punctuality` (`Q-08`). The rider marks each as good or not good, or leaves it out.
- A comment has at most 500 characters. It is one line, cleaned as the text of a reason is, and an empty one is none.

| The checks, in this order | Answer |
| --- | --- |
| The caller is a driver. The path belongs to the riders | `common.not_found` |
| The stars, a criterion that nobody knows or that comes twice, the length of the comment | `common.validation_failed` |
| The trip belongs to another rider, or is not there | `common.not_found` |
| The trip is not completed | `trips.invalid_transition` |
| It has a rating already | `trips.already_rated` |
| The window has ended | `trips.rating_closed` |

- The window is `cfg.trip.rating_window_h` hours from the completion on. The trip keeps the hours from its request.
- **A rating never changes** (F-11/BR-5). No path changes or deletes one.
- The driver sees no rating in this release (F-11/BR-8). His answers have neither the stars nor the average, and nobody tells him that a rating came.
- The comment stands in its row and in the answer to its rider. No log, no event, no message and no audit entry has it. Staff read it with PLAN-32.
- The row names who rated, because the driver rates too from release 3 on (F-28). This plan takes a rating of the rider alone.

### 3.11 The average of a driver

- The mean of all stars that he ever got, with one decimal. A half goes up: 4.65 is 4.7.
- **A rider gets it from the fifth rating on.** Before that it is null, and the app says «جديد» (F-11/BR-7).
- It is calculated from the ratings when somebody asks, so it can never differ from them.

### 3.12 Settings, codes, messages and questions between the modules

| Setting | Default | Allowed `[proposed]` |
| --- | --- | --- |
| `cfg.trip.code_length` | 4 | 4 to 6 |
| `cfg.trip.code_max_attempts` | 5 | 3 to 10 |
| `cfg.trip.rating_window_h` | 72 | 1 to 720 |

- **A trip keeps all three from its request on.** No app receives one: the answer of a trip says what an app needs.

| New | Where | What it holds |
| --- | --- | --- |
| `trips.code_locked`, 409 | The errors | That staff have to issue a new code |
| `TripCodeRenewed` | The channel, to the rider and to the driver | Nothing. Its envelope names the trip |
| `CodeLocked` | The reasons of `trips.trip.attention_needed.v1` and of `TripNeedsAttention` | §3.2 |
| The first name of an account | `Taxi.Shared/Identity` | §3.6 |
| Whether the kind of a message goes by SMS | `ISmsSender` | §3.4 |
| The two acts of staff | `IStaffTrips` | §3.5 |

- The new operations of REST are three: `ListTrips`, `GetInvoice` and `RateTrip`.
- A type that holds a code, a name or a comment is a class and no record.
- No event tells of a rating or of an invoice, because no module needs one yet.

### 3.13 What the database refuses

- A change of a trip in `Completed`, `Cancelled` or `NoDriverFound`, whoever asks for it. So a final fare and an invoice stay as they are (C-15/AC-7).
- Two invoices with one number, two codes of one trip that count, two ratings of one trip by one party, and stars outside 1 to 5.
- As before: the deletion of a trip, and every change of a trip event and of a payment.
- **The version of before works with the new tables.** A new column of an old table has a default in the database, or may be empty.

### 3.14 At one moment, and when something is away

| What | What happens |
| --- | --- |
| Two acceptances | Two different codes |
| The right code, and a cancellation by the rider | One of them wins, and the other one gets `trips.invalid_transition` |
| The right code, and a new code of staff | The ride starts with the old code and staff get `trips.invalid_transition`, or the old code is wrong |
| Two completions | Two numbers, one after the other |
| Two ratings of one trip | One counts, and the other one gets `trips.already_rated` |
| A restart between an acceptance and its SMS | The SMS goes out after the restart, while the code counts |
| Two servers | One of them sends the SMS of a code |
| The provider of SMS is away or slow | §3.4: the acceptance answers as fast as ever |
| The channel carries nothing | The apps read the trip through REST (N-08) |

### 3.15 The trial of a whole trip

- `python tools/live_trial.py trip` runs one trip through the client of the apps, with a rider and a driver whom it makes: an estimate, the request, the offer, the acceptance, the code of the SMS and of the trip, the arrival, one wrong code, the start with the right one, the end, the cash, the invoice, the rating, and the history of both. It is no part of the usual three.
- It needs the map services, as the trial `maps` does. It runs on the computer with a server of its own, and with `--environment` against an environment.
- **A new command of the server, `trial-catalog`,** makes the records that such a trip needs, when they are not there: a zone when none covers the pickup point, a vehicle type, a service type with a name that says what it is for, a vehicle, and a version of a fare rule. It gives the vehicle to the driver whose number it gets. `trial-catalog off` switches the service type, the vehicle and the zone of the trial off again. It works through the same services as the panel, and `Production` refuses it.
- The trial ends with `off`, so the riders of an environment never see the service type of the trial for longer than it runs. Its trip stays there, because no trip is ever deleted.
- It prints no phone number, no code, no place and no token.

### 3.16 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the program of the host that knows `trial-catalog`, our images, and the release with its copy of the database, its migrations and its checks |
| `state`, `log`, and the trials `apps`, `sending`, `notifications` and `trip` | That the merge runs, that everything of ours is healthy, and that one whole trip works there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). It is one when all of this holds: at least as many of its containers run as before, no more of them have ended than before, none is unhealthy, each one that stayed is in the state in which it was, no network, no volume and no port is gone, and nothing of ours was at work there since the last picture.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- The command says for how long the server was away. This is the first measurement of D-483, and it has migrations.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.17 Checks

| Check | What it guards |
| --- | --- |
| Tests of the codes, with a source of digits that the test chooses | §3.1: the length, the difference from every kept code, each way in which a code ends, what the table holds then |
| Tests of the attempts, also a hundred at one moment | §3.2 |
| Tests that read every answer, message and push for a driver through a whole trip | §3.3, C-05/AC-5 |
| Tests of the SMS with a moved clock, a provider that fails, one that needs 10 seconds, a restart and two servers | §3.4 |
| Tests of the acts of staff with each of the five roles | §3.5 |
| Tests of the first name without a server, in both scripts | §3.6 |
| Tests of the answer of a trip for both parties in each state, and for a stranger | §3.6 and §3.7 |
| Tests of the invoice, and a hundred completions at one moment | §3.8 |
| Tests of the history through three parts, for a rider and for a driver who gave a trip back | §3.9 |
| Tests of the rating at each edge, and of the average | §3.10 and §3.11 |
| Races, a hundred of each pair, in which both sides meet each time | §3.14, and that no order of the locks ends in a deadlock |
| Tests that send the forbidden SQL to the database | §3.13 |
| The version of before on the new tables | §3.13 |
| The trial of a whole trip | The whole way at a running server, on the computer and in the test environment |
| A test that reads the log, the events, the messages, the kept answers and the audit entries | No code, no name, no place and no comment where none belongs |

- Every new rule and every new check is seen to fail once, in a scratch copy outside the repository.
- **A search for a code looks for it as a whole word.** Four digits stand by chance in an identifier or in a time.

### 3.18 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Locked code | الرمز المقفل | A trip code that takes no attempt any more, until staff issue a new one |
| First name | الاسم الأول | The part of a name that the other party of a trip sees |
| Invoice number | رقم الفاتورة | The number of an invoice that people see. It grows by one, without a gap |
| Trip history | سجل الرحلات | The trips of a person that have ended |
| Given back | أُعيدت إلى البحث | How a trip stands in the history of the driver who gave it back |
| Average rating | متوسط التقييم | The mean of all stars of a driver, with one decimal |
| Comment | التعليق | What a rider writes beside the stars |

These names are fixed: `trips.code_locked`, `TripCodeRenewed`, `CodeLocked`, the five states of an SMS in §3.4, the two audit entries of §3.5, the members of §3.7 and §3.8, the four results of §3.9, the four criteria of §3.10, the operations `ListTrips`, `GetInvoice` and `RateTrip`, the trial `trip`, the command `trial-catalog`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Trips` | The codes with their attempts and their SMS, the two acts of staff, the new members of a trip, the invoice with its number, the history, the rating with the average, three settings, and the guards of the database, with their migrations |
| `src/Taxi.Modules.Identity` | The first name of an account, for other modules. No table changes |
| `src/Taxi.Modules.Messaging` | The kind `ntf.trip_code_rider` with its shorter text, the answer of `ISmsSender`, the first name in the notification of an acceptance, and the words of the alert for a locked code. No table changes |
| `src/Taxi.Shared` | The questions and the messages of §3.12, the criteria of a rating with their names, and the two acts in `IStaffTrips` |
| `src/Taxi.Host`, `deploy/host/host.py`, `tools/deploy.py` | The command `trial-catalog`, and its name among those that a person of the team may run |
| `tools/live_trial.py`, `packages/core/tool`, and the three readers of `/dev/sms` | The trial of a whole trip, and a verification code that nobody takes for a trip code |
| `api/openapi.v1.json`, `api/realtime.v1.json`, `packages/core` | Three new operations, the new members of a trip, one new event, one new reason, and the client that is written from them |
| `tests/` | The tests of §3.17 |
| `docs/dev/README.md` | Sections 2, 3, 6, 7, 8 and 11: the code of a trip, its SMS, the first name, the invoice and its number, the history, the rating, the trial and its command |
| `docs/spec/`, `docs/DECISIONS.md` | C-05, F-10 and F-11 as they are built, the lifecycle, the conventions, RL-4, the settings, the notifications, the glossary, F-05, F-08, F-09, F-12, F-16, C-14, C-15 and C-16 where a line waits for this plan, R-07 with what this plan built, the decisions, and the new questions |
| `reports/` | `plan20-progress.md` and `plan20-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-20-a | Before any change `main` equals `origin/main`, `2c13bfb` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-20-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-20-c | The three settings of §3.12 are declared with their limits. A trip keeps its three values from the request on: a change counts for the next trip and never for an open one | Tests |
| AC-20-d | Every acceptance makes one code with the digits of the trip, also for an offer of staff, and one that begins with a zero stays whole. It differs from every code that another open trip has, and from every earlier one of its trip. With 1,000 open trips 50 acceptances of one moment get 50 codes, and the median of an acceptance grows by at most 30 ms `[proposed]` (C-05/AC-6) | Tests |
| AC-20-e | The right code starts the ride in both forms of the digits (C-05/AC-2). In `Accepted` it is refused with `trips.invalid_transition` (C-05/AC-3). A text that can be no code takes no attempt | Tests |
| AC-20-f | A wrong code answers with the attempts that are left. After five the right one is refused with `trips.code_locked`, and the trip stays in `Arrived` (C-05/AC-4). Of 100 wrong requests at one moment five are compared. Staff hear of the lock once, in both languages, and the later events of the trip are handled | Tests |
| AC-20-g | Staff read a code and issue a new one as §3.5 says, with the entry of the audit log and without the code in it, for each of the five roles (C-05/AC-7, C-05/AC-9 and C-14/AC-5). When the entry cannot be stored, nobody gets the code | Tests |
| AC-20-h | A code ends in each way of §3.1 and opens nothing after that. A copy of the tables shows no code, and an ended trip has no encrypted one. A held trip without a code, and one whose code cannot be opened, is locked, and a new code of staff opens it | Tests |
| AC-20-i | From the request to the invoice a trip has exactly one SMS. It holds the code, the first name of the driver and the plate, in the language of the rider's account (C-05/AC-1, F-12/AC-5 and C-16/AC-7). The Arabic text needs one SMS with a name and a plate of 20 signs together. Without the kind in the setting none goes out | Tests |
| AC-20-j | With a provider that fails the rider reads the code in his trip and the ride starts with it (C-05/AC-8). With one that needs 10 seconds an acceptance is as fast as before. After a restart a waiting SMS goes out while its code counts. Two servers send one SMS for each code, in 100 meetings | Tests, with a moved clock |
| AC-20-k | The first name follows the rule of §3.6 for a list of names in both scripts. Each party sees of the other one what the table of §3.6 says, in each state, and no answer has a phone number or a whole name (F-10/AC-3) | Tests |
| AC-20-l | The answer of a trip has the members of §3.7 for its reader in each state, and null for the others. Through a whole trip no answer, no message and no push for the driver has the code (C-05/AC-5) | Tests |
| AC-20-m | The invoice of a completed trip has what §3.8 says, for both parties and for nobody else. Its parts add up, also with a rounding below zero, and it has the received amount when that is lower (F-10/AC-5). A trip that is not completed has none (F-10/AC-6) | Tests |
| AC-20-n | 100 trips that are completed at one moment have 100 numbers without a gap (F-10/AC-7). A refused completion, one that fails in the middle, one that is tried again after a note, and a request that is sent twice leave none | Tests |
| AC-20-o | The history of a rider follows §3.9: 45 past trips come in three parts without a repeated or a missing one (F-10/AC-1), each result is there, an open trip is not, and the trip of another rider is `common.not_found` (F-10/AC-2). Among a million trips a part takes less than 50 ms `[proposed]` | Tests, and the times of P-2 |
| AC-20-p | The history of a driver has the trips that he drove, the ones that were cancelled while he held them, and the ones that he gave back, without their places. It has no trip without a driver | Tests |
| AC-20-q | The rating follows §3.10 at each edge: the order of the checks, the criteria, 500 and 501 characters, the last moment of the window and the next one, a second rating, and two at one moment (F-11/AC-1 and F-11/AC-3 to F-11/AC-6) | Tests, with a moved clock |
| AC-20-r | Four ratings of 5 stars and one of 3 make 4.6, and the next rider reads it in his trip (F-11/AC-2). With four ratings he reads null. No answer to the driver has a star, a comment or an average | Tests |
| AC-20-s | The database refuses each point of §3.13, also for the owner of the table. The version at `2c13bfb` requests, accepts, gives back and cancels a trip on the new tables | Tests, and the progress log |
| AC-20-t | The trial of a whole trip passes twice on the computer. `trial-catalog` makes its records once, also when it runs again, and after `off` no rider gets an estimate for its service type | The trial with its times, and tests |
| AC-20-u | No code, no name and no comment stands in the log, in an event, in a message of the channel or in an audit entry, and no place beside the one that `DriverLocationUpdated` holds. No kept answer has a code | A test that reads them |
| AC-20-v | The descriptions have three new operations, the new members of a trip, one new event of the channel and one new reason, and no other change, and the client has them | The differences, and the stage `apps` |
| AC-20-w | No screen of an app changed, no page of the panel, no permission and no role, no state and no way between two states. The new migrations add. After a run of the stage `server`, with its two cultures, at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, and the numbers in the progress log |
| AC-20-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-20-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-20-z | The test environment runs the merge of this plan, as §3.16 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trial of a whole trip passed there. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.16 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The screens with the code, the driver and his average, the call, the payment and the rating | PLAN-25 |
| The screens of the history and of the invoice, with the name of the company | PLAN-26 for the rider, PLAN-30 for the driver |
| The field in which the driver types the code, with the attempts and the phone number of the support | PLAN-29 |
| The page on which staff read a code after a click, issue a new one, and see an invoice and a rating | PLAN-32 |
| The average on the page of a driver, and the past trips on the page of a rider | PLAN-33 and PLAN-34 |
| The measured distance in the final fare and in the invoice | PLAN-21 |
| The real provider of SMS, its second provider and its delivery page | PLAN-37 |
| The deletion of an account, with its name and with what becomes of its comments | PLAN-22, F-12/BR-7 |
| The driver rates the rider, and favorite drivers | PLAN-65 |
| A start without a code, a code that a camera reads, and an invoice as a PDF | Nowhere: C-05 section 11 and F-10 section 11 exclude them |
| A measure against a driver with a low average | Nowhere in this release: F-11 section 11 |
| Reports of ratings and invoices | PLAN-36 |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-20)`.

1. The tables and the columns: where a code, the number of an invoice, the first name of a driver and a rating with its criteria stand, their indexes and guards, and how many migrations there are.
2. How a code is encrypted and compared, how an acceptance finds one that nobody else has, and in which order the steps take their locks.
3. How a wrong attempt is stored although its request is refused, and what the trip notes of a locked code and of a new one.
4. The round that sends the codes: its pause, its signal, how many go side by side, and how a server takes one.
5. What `ISmsSender` answers, and how a value that may be missing reaches it.
6. The rule of the first name in detail: its words in both scripts, marks and joined signs, where it stands, and the longest one in a text.
7. The shape of the question for a name, and the fields that the two acts of staff give.
8. The types behind the new members of a trip, and the body of a rating.
9. How a completion takes the next number of an invoice, and where in the step it does.
10. The question of the history with its two sources for a driver, and its indexes.
11. How the average is read and rounded, and its form in the description.
12. The words: the two texts of `trips.code_locked`, the alert for a locked code, and the names of the four criteria in both languages.
13. `TripCodeRenewed`: its subject and its `sequence`, so that no app takes it for an old one.
14. The trial: its places, its records with their names, what `trial-catalog` prints, and how the trial waits until the fare rule counts.
15. How the three readers of `/dev/sms` tell a verification code from a trip code.
16. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| A driver learns the code without the rider, and a ride without a passenger is charged | §3.3: no answer, message or push for him has it, and a test reads all of them. Who reads a code in the panel stands in the audit log |
| Somebody tries codes until one fits | Five attempts of ten thousand, counted one after the other, and then a lock that only staff open |
| A rider stands beside the vehicle with a locked code | Staff hear of it at once, and issue a new one. The driver can still give the trip back |
| Every acceptance waits for one that hangs, because they choose their codes one after the other | The turn begins after everything else of the step, and ends with its transaction. P-2 measures it with 1,000 open trips |
| Two steps wait for each other for ever | One order of the locks for all steps, and a hundred meetings of each pair |
| The SMS needs seconds, and the driver waits | It goes out after the transaction, beside the request |
| An SMS is lost with a server | The code stands in the trip. The state `Sending` says that nobody knows |
| A gap in the numbers of the invoices | The number is taken in the transaction that completes the trip, and 100 completions of one moment are tried |
| A later plan has to change an ended trip, and the database refuses | It changes the guard with a migration and a decision of its own. PLAN-22 and PLAN-40 read this section before they delete anything |
| The company wants other criteria, another form of the number, or more on the invoice | The defaults of `Q-08` and of the new questions. Criteria are rows, and an invoice is a view |
| The rule of the first name cuts a name in a wrong place | The other party sees one word too few. A new question asks for a field of its own |
| The release goes back, and the version of before meets the new tables | §3.13, and AC-20-s |
| The key ring is lost | The codes of the open trips cannot be read, and staff issue new ones. The guide says so where it speaks of that key |
| The trial leaves records in the test environment | They are named for the trial and switched off at its end |
| The stage `server` grows | The time of each job stands in the report. Above 17 minutes it gets faster before the merge, without a weaker test |
| The release in the test environment meets a change of the neighbour | §3.16: only a release of the neighbour's own is accepted, and only with the word of the owner |
