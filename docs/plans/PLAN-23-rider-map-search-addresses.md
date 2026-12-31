# PLAN-23 — The rider: the main map, the search and the saved addresses

| | |
| --- | --- |
| Wave | 1 (The first release). Its tenth plan, and the second one of the rider app |
| Depends on | PLAN-11 (the search and the name of a point), PLAN-12 (the map in the apps) and PLAN-22 (the account of a rider with its deletion, and the first screens). It starts from `main` at `5df693c`, which is PLAN-22 with a repaired test |
| Unblocks | PLAN-24 (the service, the estimate and the request take the two points of a trip), PLAN-25 and PLAN-26 (the other screens of the rider stand behind this home), PLAN-27 (the home of the driver, after which the temporary home goes), PLAN-34 (the riders in the panel), PLAN-43 (the load of the search), PLAN-44 (the main map on a real phone) and PLAN-45 (the change file of the app, with its new permission) |
| Form | Build phase: code and tests, in the rider app and at the server. The proof is the pipeline on the owner's computer, the checks of the request, widget tests with a played map, a played server and a played location, and a trial that saves addresses at a running server. After the merge the agent releases it in the test environment of the owner, when his message names that. No phone takes part |
| Written | 2026-12-31 |
| Execution prompt | `docs/plans/execution/PLAN-23-AGENT-PROMPT.md` |

## 1. Goal

Since PLAN-22 a rider registers, reads the profile and deletes the account, and the home of the app is a temporary one with two buttons. The server finds places and names points since PLAN-11, and both apps can show a map since PLAN-12. Nothing joins them, and a rider can keep no address.

With this plan the home of the rider app is the main map. A pin in its middle is the pickup point, and the app says what the point is called. The rider finds the destination by typing, by the pin or with one tap on a saved address, and the home then shows both points. PLAN-24 takes them from there for the service, the estimate and the request.

The rider keeps addresses with a type: the home, the work and others. The server stores them for their owner alone, and they go with the account.

The app may know where the phone is, when the rider allows it: to mark the place on the map, to set the pickup point and to sort the results. The permission is optional, and the app works without it.

Not built here: the service types, the estimate, the request, the state "outside the service area" and the link to an open trip. PLAN-24 does that.

After the merge the agent brings the test environment of the owner to this state (§3.20), so that the owner runs no command. That release brings PLAN-22 there too. Gate G0 is still open, by his decision D-259, and this plan does not touch its record.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «نموذج البيانات» with the saved address, «تطبيقا Flutter» with the screens of the rider, «الخرائط المفتوحة المصدر» with the search, and «الأمان والامتثال لشروط الترخيص» with the row for the permissions of an app |
| `docs/plans/ROADMAP.md` | The row of PLAN-23, and the rows of PLAN-24 to PLAN-27, PLAN-34, PLAN-43, PLAN-44 and PLAN-45 |
| `docs/spec/features/F-03-address-search.md` | The whole of it: F-03.1 with the search, the pin and the current location, and F-03.2 with the saved addresses |
| `docs/spec/features/F-01-phone-sign-in.md`, `docs/spec/features/F-12-notifications-account-deletion.md`, `docs/spec/capabilities/C-06-consent.md` | The main map of F-01/AC-1 and of C-06/AC-1, and the saved addresses of F-12/BR-8 and F-12/AC-9 |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `C-10-retention-privacy.md`, `C-11-security-controls.md`, `C-12-remote-config.md` | The two languages on a screen, what goes with an account, the permissions of an app, and what an app reads of the settings |
| `docs/spec/01-glossary.md`, `02-conventions.md`, `04-roles-permissions.md`, `06-settings.md`, `08-screens.md`, `09-non-functional.md`, `10-compliance.md`, `11-open-questions.md` | The words `Pickup`, `Dropoff`, `SavedAddress`, `Pin` and the words of the location. Sections 1, 5, 15, 16 and 17 of the conventions. RL-1 and RL-6. The rows `cfg.maps.*`. S-R-05, S-R-06 and S-R-13. N-15 and N-38. R-08. `Q-01`, `Q-10` and `Q-95` |
| `docs/DECISIONS.md` | D-114 to D-132, D-184 to D-208, D-259, D-480, D-482, D-514, and D-536 to D-554 |
| `docs/dev/README.md`, `reports/plan22-final-report.md`, `reports/plan12-final-report.md`, `reports/plan11-final-report.md`, `reports/plan09-final-report.md`, `reports/plan07-final-report.md` | Sections 2 to 11 of the guide. What each of the five plans tells this one |
| `src/Taxi.Modules.Identity`, `src/Taxi.Modules.Catalog`, `src/Taxi.Shared`, `src/Taxi.Persistence` | The account of a rider with the step of its deletion, the settings, the two paths of the search, and the migrations that are written by hand |
| `apps/rider`, `packages/core`, `packages/ui`, `packages/maps`, `packages/driver_location` | The home of today, the client, the places, the map with its pin, its markers and its played form, and how the driver's member reads the phone |
| `tools/live_trial.py`, `packages/core/tool`, `tools/app_rules.py`, `tools/ci.py`, `apps/permissions.json` | The trials `apps` and `maps`, the rules of the apps, the members of the workspace, and the permissions with their reasons |
| `docs/plans/PLAN-13A-shared-host.md`, `reports/gate-g0.md` | The rules of a host with a neighbour |

**Facts**

- `main` equals `origin/main` at `5df693c`: the merge of PLAN-22, and after it a small request that repaired a test of the invoice. Its tree is clean. Gate G0 is open.
- GitHub gives machines again, and the request of PLAN-22 was merged with green checks. The job `server` has three parts since then: `checks`, `ar-SA` and `en-US` (D-554). The part `ar-SA` was stopped once at its limit of 20 minutes, on a slow machine, and took 693 seconds when it was started anew.
- **The test environment runs `1eb3a2394da2`, the merge of PLAN-21.** PLAN-22 was not released there, because the message that started its agent did not name the environment.
- `GET /maps/search` takes a text and, when the app has one, the position of the person. It answers with `items`, each with a name, a place and a description that may be missing, and with `complete`. `GET /maps/reverse` names a point: a name and a description, which may both be missing, and `complete`. Both are open to a rider and to a driver with a session, and nothing of a question is written anywhere. The places of the company come first, and they still come when the search service is down.
- `cfg.maps.search_min_chars` is 2, and the server sends it to the rider app, which does not read it yet. `cfg.maps.search_results` is 10. `cfg.maps.saved_addresses_max` has a row with 20 and no limits, and no code declares it.
- No saved address exists: no table and no path. The conventions name `GET /rider/saved-addresses` as the example of the group `/rider`. `Q-01` gives `SavedAddress` to the module `Identity` by its default. `Q-10` asks for the types, with the default Home, Work and Other. `Q-95` asks for the measure of F-03/AC-1 at the server. All three are open.
- The step that deletes an account empties the name and the number, removes the codes, the sessions, the devices and the push tokens, and tells `identity.rider.deleted.v1`. The guide and D-545 expect the saved addresses to go at that event. A test of PLAN-22 searches every column of every table for what should be gone, and it finds a new table when its run fills it.
- `TaxiMap` takes markers of four kinds, a line, a pin in its middle and what covers it, and it tells the place in its middle each time it rests. It asks for no location and shows none. A test plays it, and a picture of a test has a plain area in its place.
- The home of the rider app is the temporary home of PLAN-07, with the entrance to the profile and the button of the temporary map screen. The driver app has the same temporary home.
- APP-1 lets `taxi_driver_location` alone name the package of the location, and the driver app alone name that member. The rider app has no permission for a location: its manifest removes the two that the package of the map brings.
- R-08 allows an app the location, the phone and the storage. N-38 asks that the main map can be used within 4 seconds on a phone with 3 GB of memory, and nobody has measured it.
- The interface has 46 operations.
- The phone stores the tokens and the device identifier, and nothing else of a person.
- The trial `apps` of PLAN-22 asks for four codes for one number. At an environment it waits for the pause that the server names, up to 10 minutes.
- The stage `server` runs 2,770 tests for each culture and took 983 to 1,041 seconds on the owner's computer. The stage `apps` runs 654 tests in 130 seconds, the stage `apk` passed there in 127 seconds, and `python tools/ci.py all` took 22 minutes. A run of the stage `server` left at least 15,352 of the 16,384 ports of Windows free. A run of the pipeline on the request of PLAN-22 used 33 to 45 minutes of the owner's account.
- An agent could not remove the folders `C:\taxi-plan21` and `C:\taxi-plan22`: a safety check of its program refuses a removal outside the repository. No tool of the repository reads its folder `build`, which git ignores.
- The job `secrets` reads the whole history (D-482).

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 A saved address

- A saved address, `SavedAddress`, «العنوان المحفوظ», is a point that a rider keeps: a type, a place and a description (F-03/BR-9). The module `Identity` keeps it in `identity.saved_addresses`, by the default of `Q-01`.
- The place is a point in WGS84 with six decimals, as everywhere in the interface. Every point of the earth is taken: the server asks no map about it.
- The description is the rider's own word for the address, for example «بيت أهلي». It is one line of at most 100 characters `[proposed]`, without a control character, and it may be empty. The spaces at its ends go.
- An address has an identifier, the moment of its making and the moment of its last change. It has no name from the map: the app asks for the name of a point when it shows one (§3.10).
- **A saved address tells where a person lives.** Its place and its description stand in its row and in the answers to its owner, and nowhere else: in no log, no event, no audit entry and no text of an error.

### 3.2 The types

- The types are `Home`, «المنزل», `Work`, «العمل», and `Other`, «أخرى» (F-03/BR-8, by the default of `Q-10`). The type is `AddressType`.
- A rider has at most one `Home` and at most one `Work`, and the database holds that. A second one is refused with `identity.address_type_taken`, at its making and at a change of a type.
- To replace a home, the app changes the address that is the home: its place and its description (F-03/AC-7). One home remains, with its identifier.

### 3.3 The limit

- A rider has at most `cfg.maps.saved_addresses_max` saved addresses: 20, from 1 to 50 `[proposed]` (F-03/BR-10). One more is refused with `identity.address_limit_reached` (F-03/AC-8).
- A lower value removes nothing. A rider above it adds none until he is below it.
- The module `Identity` declares the setting. No app receives it: the refusal of the server tells the limit.

### 3.4 The four paths

| Path | Takes | Answers | Refuses with |
| --- | --- | --- | --- |
| `GET /rider/saved-addresses` | Nothing | The addresses of the rider: the home, the work, then the others, the newest first `[proposed]` | Nothing of its own |
| `POST /rider/saved-addresses` | An identifier that the app made, a type, a place and a description | The address | `identity.address_limit_reached`, `identity.address_type_taken`, `common.validation_failed` |
| `PATCH /rider/saved-addresses/{id}` | A type, a place or a description: one of them, or more | The address | `identity.address_type_taken`, `common.validation_failed`, `common.not_found` |
| `DELETE /rider/saved-addresses/{id}` | Nothing | 204 | `common.not_found` |

- Four operations are new: the interface has 50 instead of 46. No operation of before changes its form. Two codes of an error are new, both with the status 409.
- Only a rider whose account is active calls them. A rider who is registering gets `identity.consent_required`, and for a driver the paths do not exist.
- The list has no pages: a rider has few addresses.

### 3.5 A request that comes twice

- **The app makes the identifier of a new address,** a UUID, when the person presses the button, and it sends the same one with every repeat. A second `POST` with an identifier that the rider has already changes nothing, and answers with the address as it stands.
- An identifier belongs to its rider. Two riders may have the same one, and neither meets the other's address.
- A change that comes twice leaves the same address. A `DELETE` of an address that is gone answers `common.not_found`, and the app takes that for done.
- None of the four takes an `Idempotency-Key`, and no answer is kept.

### 3.6 Only its owner, and what goes with the account

- Only its owner reads, changes or deletes a saved address (F-03/BR-11, RL-1). The identifier of another rider's address answers `common.not_found` on every path, exactly as one that does not exist (F-03/AC-9).
- Staff have no path and no page for a saved address, and no other module asks for one.
- **The saved addresses go with the account, at once** (F-12/BR-8), **and the database itself removes them:** at the moment in which the row of an account gets its deletion, a trigger removes its saved addresses. So no path of the server and no version of it leaves an address behind. This takes the place of the event that D-545 and the guide named for it, because the addresses and the account stand in one module.
- So the number that registers again has an empty list (F-12/AC-9).

### 3.7 The own location

- The own location, «موقعي», is where the phone of the rider is now, as the phone says it. The rider app reads it for three things: the mark on the main map, the pickup point as long as the rider set none, and the order of the results of a search.
- **The permission is optional** (F-03 section 2). Without it the map opens at the first view of the settings, and the pin, the search and the saved addresses work as with it.
- The app asks the phone for the permission only after the home said in words what the location is for, and only when the rider presses the button for it. It asks for the precise location while the app is in use, and never for more: no location in the background, and no service.
- The app reads the location only while the home, the search or the pin is on the screen and the app is in front. It stops when the screen goes or the app is hidden.
- An approximate location is taken as what it is: the map goes there, and **only a location that is accurate to 100 metres or better `[proposed]` sets the pickup point by itself.**
- **The location is stored nowhere on the phone, and it is written into no log.** It leaves the phone only as the position of a question to the server of the company: a search, the name of a point, and from PLAN-24 on the pickup point of a request. The server keeps none of the first two.

| What stands in the way | What the home shows |
| --- | --- |
| Nobody was asked yet | What the location is for, and the button that asks |
| The rider refused | The same, with the button again |
| The rider refused for good, so the phone asks no more | That the permission can be given in the settings of the phone, with the way there |
| The location is switched off on the phone | «الموقع مطفأ في الهاتف», with the way to its switch |
| Allowed, and no location has come yet | The map as it is, and a sign that the location is on its way |
| Allowed | The mark of the own location |

### 3.8 The member, the rule and the permissions

- A sixth member of the workspace reads the location: `packages/own_location`, with the name `taxi_own_location`. It names the package of the location in one file, and gives the rider app an interface, the states of §3.7 and a played source for tests. The package is the one that `taxi_driver_location` has, in the same version.
- **APP-1 changes by this decision:** `taxi_own_location` names the package of the location too, and only the rider app names `taxi_own_location`. The driver app and `taxi_driver_location` stay as they are.
- The rider app gets two permissions of Android, `ACCESS_FINE_LOCATION` and `ACCESS_COARSE_LOCATION`, each with its reason in `apps/permissions.json`. It gets no other one: no location in the background, no service in the foreground and no notification. R-08 allows the location.
- The guide says what a project for iOS needs for it. No such project exists yet.
- The map stays as it is: it asks for no location and shows none by itself. The home gives it the own location as a marker of a kind of its own.

### 3.9 The main map (S-R-05)

- S-R-05, «الخريطة الرئيسية», is the home of the rider app from now on (F-01/AC-1, C-06/AC-1).
- The map fills the screen. **The screen can be used before the location, the name of a point or a saved address is there:** it waits for the settings of the app alone (N-38).
- **While no destination is chosen, a pin stands in the middle. It is the pickup point,** «نقطة الانطلاق». The rider moves the map below it, and each time the map rests the home shows what the point is called (§3.10).
- At the first location that §3.7 lets count, the map goes there, and the pickup point with it, unless the rider moved the map before. A button brings the map back to the own location at any time.
- The home leads to the search for the destination, «إلى أين؟», to the search for the pickup point, to the saved addresses and to the profile.
- With both points chosen the home shows them (§3.13).
- The loading of the map and "the map cannot be shown" belong to the map, and the rest of the home works without it. Without a connection the home says so, and the pin still sets a point.
- The state "outside the service area" and the link to an open trip are PLAN-24.

### 3.10 The name of a point

- The app asks `GET /maps/reverse` for the name of the point under a pin when the map has rested for 400 ms `[proposed]`, and it shows the answer to the newest question alone.
- A point without a name, an answer with `complete` false, a failure and no connection all show «نقطة على الخريطة», and the point is taken (F-03 section 4).
- A name comes in the language of the app. After a change of the language the name under a pin is asked again.

### 3.11 The search (S-R-06)

- S-R-06, «البحث واختيار النقطتين», has one field for the pickup point and one for the destination. A choice fills the field that has the cursor.
- Before a text has `cfg.maps.search_min_chars` letters, no question goes out. Then the app asks `GET /maps/search` after a pause of 300 ms `[proposed]` in the typing, with the own location as the position of the person, or with the middle of the map when it has none. Only the answer to the newest text is shown.
- Below the fields stand the saved addresses of the rider and the way to the pin, «تحديد على الخريطة», before anything is typed. While results show, both stay within reach.
- A result shows its name and its description, and one tap chooses it. One tap on a saved address fills the field in the same way (F-03/AC-6).

| State | What the screen shows |
| --- | --- |
| Loading | A sign of it. The results of before stay until the new ones come |
| No result | That nothing was found, and the way to the pin (F-03/AC-4) |
| `complete` is false | What the server sent, and the notice that the search is not available (F-03 section 4) |
| A failure, or no connection | The notice of the failure. The saved addresses that were read and the pin stay (F-03/AC-5, F-03/BR-1) |

- The app keeps no text of a search and no result after its screen has gone. No list of last places exists (F-03 section 6).

### 3.12 The pin

- The pin, «الدبوس», sets a point by hand, always (F-03/BR-1): a map with the pin in its middle, the name of the point below it (§3.10), and the button that takes the point.
- It opens at the point that its field had, or at the own location, or at the first view of the settings.
- It needs no answer of the server. Without one the point is «نقطة على الخريطة».

### 3.13 The trip points

- The trip points are the pickup point and the destination that the rider chose. Each is a chosen place: a point, and what the app knows of it. That is the name and the description of a result, the name under a pin, the type and the description of a saved address, or the own location.
- They live in the memory of the app. The rider changes or clears each of them, and they go with the sign-out and with the end of the app. **Nothing of them is stored on the phone.**
- With both chosen, the home shows a marker for each, both names, and the whole of both on the map. It offers to change each of them, and to begin anew.
- **It shows no route, no distance, no fare and no button for a request.** PLAN-24 takes the trip points from here.
- The app refuses no pair of points. What the server refuses, it refuses at the estimate of PLAN-24.

### 3.14 The saved addresses in the app (S-R-13)

- S-R-13, «العناوين المحفوظة», shows the list with the type and the description of each address, the home and the work first, and the ways to add, to change and to delete one.
- A new address begins with its point, chosen as in §3.11 and §3.12, and then asks for the type and the description. A place that was chosen in the search can be saved in the same way (F-03 section 3, step 5).
- When the rider chooses `Home` or `Work` and has one already, the app asks whether the new point replaces the old one, and then changes the old address (F-03/AC-7).
- A deletion asks once before it happens.

| State | What the screen shows |
| --- | --- |
| Loading | A sign of it |
| Empty | That no address is kept yet, and the way to add one |
| A failure, or no connection | The notice of the failure, and what was read before |
| The limit is reached | The words of the server. Nothing was added |

### 3.15 The places of the app

- The home of the rider app is S-R-05, at the place of the home. The search, the pin and the saved addresses are screens behind it, as the profile is.
- The entrance to the profile and the button of the temporary map leave the home of the rider app. The temporary home and the temporary screen of the map stay for the driver app, until PLAN-27.
- The state of the account decides the place, as before: nobody who is registering or blocked reaches the map. `navigation_test.dart` has the cases.

### 3.16 What the phone keeps, and what a test plays

- **The phone stores nothing new.** No place, no text of a search, no result, no description of a saved address and no own location is in a store of the phone or in its log. The saved addresses are read from the server each time.
- The app reads the setting `cfg.maps.search_min_chars`.
- Every text of a screen is in both ARB files, with the words of the glossary. The words of a refusal come from the server.
- A test plays three things: the server, the map and the location. The played server knows the four paths and the two paths of the search. The played map tells what was asked of it. The played location gives each state of §3.7, and the locations that a test chooses.
- Every new screen and state is in `playedScreens`, so the tests try it in both languages at 130 percent on 360 by 640, and search it for leaks.

### 3.17 What the database refuses, and the version of before

- A second home and a second work of one rider.
- A saved address for an account that is deleted, also by a statement that goes around the server.
- As before: every change of an ended trip, of an acceptance and of a version of a document, and a deleted account that has a number or a name.
- **The version of before works on the new database.** It does not know the table of the saved addresses. When it deletes an account, the database removes the addresses of that account all the same.
- No column of an old table changes. The table of the riders gets a trigger.
- An app that was built before this plan works with the new server as it did.

### 3.18 At one moment, and when something is away

| What | What happens |
| --- | --- |
| Two homes of one rider at one moment | One is stored. The other one gets `identity.address_type_taken` |
| The last free place, and two new addresses | One is stored. The other one gets `identity.address_limit_reached` |
| A change and a deletion of one address | The change happened before the deletion, or it answers `common.not_found` |
| A new address at the moment in which its account is deleted | It goes with the account, or it is refused. None stays |
| The search service is away | §3.11: the places of the company, the saved addresses and the pin |
| The server does not answer | The pin sets a point, and the trip points stay as they are |
| The location does not come | The map stays where it is, and nothing waits for it |
| The fast store is away | Nothing of this plan needs it |

### 3.19 The trial

- `python tools/live_trial.py apps` goes on after its registration: the rider saves a home and another address, reads both, is refused a second home, changes one and deletes one. After the deletion of the account and the new registration of the number the list is empty.
- With `--environment` it does the same against an environment.
- `python tools/live_trial.py maps` stays as it is, and passes.
- A trial prints no place, no description, no code, no number and no token.

### 3.20 The test environment after the merge

The agent releases the merge of this plan in the test environment, on the host of the owner, when the message that started it names that environment. The owner runs no command there.

| Commands of the tool, in their order | What they bring |
| --- | --- |
| `state`, `picture` | What runs there, and whether the neighbour is as the last step left it |
| `build`, `setup`, `bring`, `release` | The images of the merge, the programs of the host, our images, and the release with its copy of the database, its migrations and its checks |
| `state`, `log`, and the trials `apps`, `sending`, `notifications` and `trip` | That the merge runs, that everything of ours is healthy, and that a rider registers, saves addresses and deletes the account there |

- The rules of PLAN-13A hold: the tool alone reaches the host, and nothing of the neighbour is touched, entered or asked.
- **The agent accepts a change of the neighbour only with the word of the owner in his message, and only when it is a release of the neighbour's own** (D-480). A restart of the whole host is none, and D-553 says when an agent may accept one.
- Everything else ends this part at once: another change of the neighbour, a host that lacks something, or a step that fails. A release that fails goes back by itself, and nobody tries it a second time. The merge stays, and the owner hears what happened.
- **This release brings PLAN-22 there too:** its migrations, the sample texts that a server writes at its first start, and the proxy with one more path in a zone. The trial `apps` is the first registration with the documents there, and it waits up to 10 minutes for the limit of the messages.
- The command says for how long the server was away. It was 21.3 seconds the last time.
- This part shows one release on one host. It proves no condition of gate G0.

### 3.21 Checks

| Check | What it guards |
| --- | --- |
| Tests of the four paths: each type, the rules of a description, the order of the list, and the same request twice | §3.1 to §3.5 |
| Tests of the owner: another rider, a driver, a rider who is registering, and nobody without a session | §3.6 |
| Tests of the limit at its edge and with a changed setting, and of one home and one work | §3.2 and §3.3 |
| A test that deletes an account with saved addresses and searches every column of every table for a planted place and a planted description, with this server and with the version of before | §3.6 and §3.17 |
| Tests that send the forbidden SQL to the database | §3.17 |
| Races, a hundred of each pair | §3.18 |
| A test that reads the log, the events, the messages, the kept answers and the audit entries of the server | No place and no description where none belongs |
| Tests of the member for the location with its played source, and of APP-1 with a member that breaks it | §3.7 and §3.8 |
| The stage `apk` | The permissions of both apps, as they stand in the built apps |
| Widget tests of every screen and state with the three played parts, the cases of the navigation, and the search for leaks | §3.9 to §3.16 |
| The pictures of the screens | What a person sees, in both languages |
| The trial | The saved addresses at a running server through `packages/core`, on the computer and in the test environment |

- Every new rule and every new check is seen to fail once, in a scratch copy.
- A test that depends on time moves a clock of its own.

### 3.22 Words

| English | Arabic | Meaning |
| --- | --- | --- |
| Main map | الخريطة الرئيسية | The home of the rider app: the map with the pickup point and the way to the destination |
| Own location | موقعي | Where the phone of the rider is now, as the phone says it |
| Trip points | نقطتا الرحلة | The pickup point and the destination that the rider chose in the app |
| Chosen place | المكان المختار | A point with what the app knows of it: a name, a description, or the type of a saved address |
| Point on the map | نقطة على الخريطة | What the app calls a point that has no name |
| Address type | نوع العنوان | Home, Work or Other |
| Description of an address | وصف العنوان | The rider's own word for a saved address |

The glossary has «نقطة الانطلاق» for the pickup point, «نقطة الوصول» for the destination, «العنوان المحفوظ» for a saved address, «الدبوس» for the pin, and «إذن الموقع» and «الموقع مطفأ في الهاتف» for the permission and for the switch of the phone already.

These names are fixed: the four paths of §3.4, the type `AddressType` with `Home`, `Work` and `Other`, the table `identity.saved_addresses`, the codes `identity.address_limit_reached` and `identity.address_type_taken`, the member `packages/own_location` with the name `taxi_own_location`, the trial `apps`, and the words of this table.

## 4. Deliverables

| Where | What |
| --- | --- |
| `src/Taxi.Modules.Identity` | The saved addresses with their four paths, their rules, their setting, their two codes of an error, the trigger that removes them with their account, and what the database refuses, with their migration |
| `packages/own_location` | The new member: the location of the phone while a screen shows it, its states, and its played source |
| `packages/maps` | The marker of the own location |
| `packages/core` | The client that is written from the description, the setting of the search, and the played server with the saved addresses |
| `packages/ui` | The texts in both languages, and the played screens |
| `apps/rider` | S-R-05 as the home, S-R-06 with the pin, S-R-13, the trip points, the two permissions in the manifest, their tests and their pictures |
| `tools/app_rules.py`, `tools/ci.py`, `apps/permissions.json`, the workspace | APP-1 with the new member, the member in the stages, and the two permissions with their reasons |
| `tools/live_trial.py`, `packages/core/tool` | The trial `apps` with the saved addresses |
| `api/openapi.v1.json` | Four new operations |
| `tests/` | The tests of §3.21 |
| `docs/dev/README.md` | Sections 2, 3, 5, 6 and 7: what the trial `apps` does now, the new member, APP-1 as it stands, the location of a rider on a device, a saved address and what goes with its account by the database, the location of the phone on a screen, a screen with a map and a sheet, the search on a screen, and what a project for iOS needs |
| `docs/spec/`, `docs/DECISIONS.md` | F-03 as it is built, F-01, F-12 and C-06 where a line waited for the main map or for the saved addresses, the conventions, the settings, the screens, the glossary, N-38 and R-08 with what this plan built, the decisions, and the new questions |
| `reports/` | `plan23-progress.md` and `plan23-final-report.md` |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-23-a | Before any change `main` equals `origin/main`, `5df693c` is its ancestor, its last run is green, and `python tools/ci.py all` passes. The first commit of the branch holds the two input files, unmodified | The progress log, with the hash of the commit |
| AC-23-b | P-2 confirmed or corrected every fact of §2 that it could try, before anything was built on it | The progress log |
| AC-23-c | A rider saves an address of each type with a place and a description, reads the list in the order of §3.4, changes each part of an address and deletes one (F-03/AC-6 at the server, F-03/BR-9). A description at each edge of §3.1 is taken or refused as it says | Tests |
| AC-23-d | A second home and a second work are refused with `identity.address_type_taken`, at the making and at a change of a type. A change of the home leaves one home, with its identifier (F-03/AC-7 at the server, F-03/BR-8) | Tests |
| AC-23-e | With 20 saved addresses one more is refused with `identity.address_limit_reached` (F-03/AC-8). The setting is declared with its limits, a change counts for the next request, and a lower value removes nothing | Tests |
| AC-23-f | The identifier of another rider's address answers `common.not_found` for a change and for a deletion, and no list holds it (F-03/AC-9, F-03/BR-11). For a driver the paths do not exist, a rider who is registering gets `identity.consent_required`, and nobody without a session passes | Tests |
| AC-23-g | A `POST` with an identifier that the rider has already stores nothing new and answers with the address as it stands. Two riders with the same identifier keep their own addresses. A second `DELETE` answers `common.not_found` | Tests |
| AC-23-h | When an account is deleted, its saved addresses are gone at once, by the database: with the server of this plan, and with the version at `5df693c` on the new database. A planted place and a planted description stand in no column of any table afterwards. The number that registers again has an empty list (F-12/BR-8, F-12/AC-9) | Tests, and the progress log |
| AC-23-i | A hundred times each: two homes of one rider at one moment, two new addresses for the last free place, a change and a deletion of one address, and a new address at the moment in which its account is deleted. Each ends as §3.18 says, and the rows say the same as the answers | Tests |
| AC-23-j | The database refuses each point of §3.17, also for the owner of the table. No place and no description of a saved address stands in the log of the server at its finest level, in an event, in a message of the channel, in a kept answer or in an audit entry | Tests |
| AC-23-k | The description of the interface has four new operations and two new codes of an error, no operation of before has another form, the description of the channel has no change, and the client has the four. The app reads `cfg.maps.search_min_chars` with the default of the settings file | The differences, and the stage `apps` |
| AC-23-l | The member `taxi_own_location` gives each state of §3.7, asks the phone only when it is told to, gives locations only while somebody listens, and stops when the app is hidden. It stores nothing and writes nothing into the log. APP-1 holds the new line, and a member that breaks it is found | Tests of the member with its played source, and the tests of the rules |
| AC-23-m | The rider app has the two permissions of §3.8 with their reasons, and no other new one. The driver app has what it had. The stage `apk` builds both apps and finds the permissions of each as `apps/permissions.json` says | The stage `apk` on the owner's computer |
| AC-23-n | After the sign-in and after a registration the rider app shows the main map (F-01/AC-1, C-06/AC-1). The screen can be used before a location, a name or a saved address has come. The pin is the pickup point, and its name follows each rest of the map, with «نقطة على الخريطة» where §3.10 says so | Widget tests with the played parts, and the pictures |
| AC-23-o | The home shows each state of the table in §3.7, and asks the phone only after the rider pressed the button. The first location that is accurate enough moves the map and the pickup point, an approximate one moves the map alone, and neither moves a map that the rider moved before. The button brings the map back to the own location | Widget tests with the played location |
| AC-23-p | In the search no question goes out below the letters of the setting, one goes out after the pause, and an older answer never replaces a newer one. A result is shown with its name and its description, and the position of the person goes with the question. Each state of the table in §3.11 is there, with the saved addresses and the pin in reach (F-03/AC-4, F-03/AC-5, F-03/BR-1) | Widget tests with a moved clock, and the pictures |
| AC-23-q | The pin sets a point with its name, and without an answer of the server with «نقطة على الخريطة». It opens where §3.12 says | Widget tests |
| AC-23-r | The rider chooses the pickup point and the destination by the search, by the pin, by a saved address and by the own location. The home then shows both markers, both names and the whole of both, changes each and begins anew. It shows no route, no fare and no button for a request, and the trip points are gone after a sign-out | Widget tests, and the pictures |
| AC-23-s | S-R-13 lists, adds, changes and deletes addresses with their type and their description, asks before it replaces a home and before a deletion, and shows each state of the table in §3.14 with the words of the server at the limit. One tap on a saved address in the search fills the field (F-03/AC-6, F-03/AC-7) | Widget tests, and the pictures |
| AC-23-t | The home of the rider app is S-R-05, with the ways to the search, to the saved addresses and to the profile. The driver app shows what it showed. Nobody who is registering or blocked reaches the map, and the navigation has a case for each | `navigation_test.dart`, and the tests of both apps |
| AC-23-u | Nothing new is stored on the phone. No place, no text of a search, no result, no description and no own location is in the log of an app or in a store. Every new screen and state is in `playedScreens`, every text is in both ARB files, and `python tools/app_rules.py` and the stage `apps` pass | The tests of the leaks, and the stage |
| AC-23-v | The trial `apps` passes twice on the computer with what §3.19 says, and the trials `maps`, `sending`, `notifications` and `trip` pass after it | The trials with their times |
| AC-23-w | No page of the panel changed, no permission of staff and no role, no state of a trip and no way between two states. Of the server only the module `Identity` and what is written from the descriptions changed. After a run of the stage `server` at least 5,000 of the 16,384 ports are free | `git diff`, `python tools/db.py check`, and the numbers in the progress log |
| AC-23-x | The guide, the specification, the register and the questions hold what §4 says, and the checker passes with 24 of 24 | The checker |
| AC-23-y | The request is merged with green checks, the final report has at most 200 lines, nothing that the plan started still runs on the owner's computer, the scratch folder of the plan is gone, and `main` equals `origin/main` with a clean tree | The links, and the final report |
| AC-23-z | The test environment runs the merge of this plan, as §3.20 says: the release passed with its checks, everything of ours there is healthy, the neighbour was as before after each step, and the trials passed there, with a registration, saved addresses and a deletion. It is "not yet", with its reason, when the message of the owner did not name the test environment or a stop of §3.20 came | What the commands answered, in `build/deploy/test-releases.md` and in the reply to the owner |

## 6. Out of scope

| What | Where it belongs |
| --- | --- |
| The service types, the estimate with its route, the request and the wait for a driver | PLAN-24 |
| The state "outside the service area" of S-R-05, and the link to an open trip | PLAN-24, with F-05 |
| The tracking of a trip, the history and the notification screen | PLAN-25 and PLAN-26 |
| The home of the driver app, and the end of the temporary home | PLAN-27 |
| A page of staff with the saved addresses of a rider | Nowhere: RL-1 |
| The measure of F-03/AC-1 at the server | The owner of `Q-95`. This plan changes nothing of the search at the server |
| A limit of the server for the questions of a search, and the load of a city on it | PLAN-41 and PLAN-43 |
| The main map on a real phone, with the time of N-38 and the location of a real phone | PLAN-44 |
| The change file of the app with its new permission (N-42) | PLAN-45 |
| A list of last places, and the texts of old searches | Nowhere in this release: F-03 section 6 |
| Vehicles near the rider on the main map | Nowhere in release 1 |
| The search on the web | Wave 3, with F-35 |
| A project for iOS | Not before the company wants iOS. The guide says what it needs |

## 7. Choices that the agent makes and records

Each choice becomes a decision with the status `Proposed (PLAN-23)`.

1. The table: its columns, the form of a place in it, its key and its indexes, the trigger that removes the rows of a deleted account, what refuses a row for such an account, and the migration.
2. The forms of the four operations: their names, their bodies and their answers, the order of the list, and what a repeat answers.
3. The rules of a description: its longest length, what is trimmed and what is refused.
4. The two new codes of an error: their words in both languages.
5. The setting `cfg.maps.saved_addresses_max`: where it is declared, and its limits.
6. The member for the location: its interface, how it tells the states of §3.7, how often it asks the phone, and what it does when the app is hidden and comes back.
7. The permissions: the lines of the manifest, the reasons in `apps/permissions.json`, the words of the home before it asks, and what the guide says for a project for iOS.
8. The home: where the pickup point, the way to the destination, the buttons and the ways to the other screens stand, what covers the map, and what it shows with both points.
9. When a location sets the pickup point by itself, what an approximate one does, and what a location far from the map does.
10. The name of a point: when it is asked, what shows while it is on its way, and what happens when the language changes.
11. The search: the pause before a question, what becomes of an older answer, which position goes with a question, and how the results, the saved addresses and the pin share the screen.
12. The trip points: their form in the rider app, what a chosen place keeps, and when they are cleared.
13. S-R-13 with the form of an address: the steps of adding and changing, the question before a home is replaced, and the question before a deletion.
14. The places of the app: where the search, the pin and the saved addresses stand in the navigation, and what becomes of the entrance to the profile.
15. The marker of the own location: its kind and its picture in `taxi_maps`.
16. The texts of the screens: their keys and their words in both languages, with the words of the glossary.
17. What the tests play: the saved addresses in the played server, the played location, and what the trial `apps` does and prints.
18. A limit that is marked `[proposed]` in §3 or §5 may move when P-2 or a test shows that it is wrong. The decision gives the reason.

## 8. Risks

| Risk | What limits it |
| --- | --- |
| The place where a person lives reaches somebody else | Only the owner reads an address, another identifier answers as one that does not exist, staff have no path, and a test reads the log, the events and every table |
| A saved address outlives its account | The database removes it with the account, whatever version of the server deletes, and the test of the whole database finds a row that stayed |
| The location of a rider is kept or followed | It is read only while a screen with the map is in front, it is stored nowhere on the phone, and the server keeps no question of a search |
| A rider refuses the permission and cannot use the app | The permission is optional: the first view, the pin, the search and the saved addresses work without it |
| An approximate location sets a wrong pickup point | Only a location that is accurate enough sets it, and the rider always sees and moves the pin |
| The package of the location brings more permissions or a service into the rider app | The stage `apk` compares the built app with `apps/permissions.json`, and P-2 reads what the package brings |
| No phone has read a location or shown the main map | The report says so. The played parts prove the screens, and PLAN-44 has the phone and the time of N-38 |
| Every letter of a search asks the server | The letters of the setting, the pause, and one question for the newest text. PLAN-43 measures the load |
| The answers of two questions come in the wrong order | Only the answer to the newest question is shown, and a test lets the older one come last |
| The new member breaks a rule of the apps or a stage | P-2 tries an empty member through the stage `apps` before anything is built in it |
| The scratch folder inside the repository disturbs a stage | P-2 tries it first, and with a stage that reads it the folder stands outside as before |
| The release brings two plans to the test environment at once | The rehearsal of PLAN-22 covered its release, the release goes back by itself when a step fails, and the record says what came |
| The stage `server` grows towards the limit of its job | This plan adds few tests of the server. The time of each job stands in the report, and above 17 minutes it gets faster before the merge, without a weaker test |
| The release in the test environment meets a change of the neighbour | §3.20: only a release of the neighbour's own is accepted, and only with the word of the owner |
