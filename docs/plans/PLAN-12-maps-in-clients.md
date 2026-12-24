# PLAN-12 — Maps in the clients

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-07 and PLAN-10, and the route path of PLAN-11. It starts from `main` after the merge of PLAN-11 (`23dfcbb`) |
| Unblocks | PLAN-13 (gate G0: the map in Arabic on a phone), PLAN-14 (zones and the page of the places on the map of the panel), PLAN-23 (the map of the rider), PLAN-27 and PLAN-29 (the map and the route of the driver), PLAN-31 (the live map) |
| Form | Build-phase (light): code of the apps and of the server with tests. The proof is the pipeline on the owner's computer, a green CI run, a trial on a device and a trial in a browser |
| Written | 2026-12-24 |
| Execution prompt | `docs/plans/execution/PLAN-12-AGENT-PROMPT.md` |

## 1. Goal

Both apps and the panel can show the company's own map: in Arabic or in English, with markers, with the line of a route, and with a pin that sets a point. They ask the server and the map service of the company, and nothing else.

This plan builds the map package of the apps over `maplibre_gl`, a temporary map screen in both apps, the map component of the panel over MapLibre GL JS with a first page, and the way in which a client learns where the map is. It builds no real screen of a rider or of a driver, no search, no zone and no live map, and it shows no position of a phone.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «الخرائط المفتوحة المصدر», «تطبيقا Flutter» with its table of packages, and the line of the live map in «لوحة الإدارة بـASP.NET Core MVC» |
| `docs/plans/ROADMAP.md` | The sentence about gate G0, with the map in Arabic on a phone. The rows of PLAN-12 to PLAN-14, PLAN-23, PLAN-27, PLAN-29 and PLAN-31 |
| `docs/spec/features/F-03-address-search.md`, `F-07-live-tracking.md`, `F-08-driver-trip-control.md` | What a map shows on the screens that come later: the pin, the moving vehicle, the route below the names, the credit |
| `docs/spec/02-conventions.md`, `08-screens.md`, `09-non-functional.md`, `11-open-questions.md` | Sections 13, 15, 16 and 17 of the conventions. The rule of the credit in the screens. N-15, N-36 and N-38. `Q-14`, `Q-90`, `Q-92` and `Q-93` |
| `docs/DECISIONS.md` | D-010, D-106, D-107, D-116, D-119 to D-125, D-127, D-166, D-167, D-174 to D-178, D-196 and D-198 |
| `docs/dev/README.md`, and section 13 of `reports/plan11-final-report.md`, section 11 of `reports/plan10-final-report.md` | Sections 5, 6, 7 and 10 of the guide. What the two reports tell this plan |
| `packages/maps`, `packages/ui`, `packages/core`, `apps/rider`, `apps/driver`, `apps/permissions.json`, `tools/app_rules.py`, `tools/apk_check.py`, `tools/pictures.py`, `tools/device_trial.py`, `tools/live_trial.py` | The members of the workspace, their rules, and the trials that this plan extends |
| `src/Taxi.Modules.Admin`, `src/Taxi.Host/Panel`, `src/Taxi.Shared/Panel`, `maps/style.json`, `tools/maps.py` | The panel with its headers and its rules, the settings for the apps, and the style |
| The pages of `maplibre_gl` and of MapLibre GL JS, read on 2026-12-24 | The versions, what they ask of Android and of a browser, and how they draw Arabic |

**Facts**

- `main` equals `origin/main` at `23dfcbb`, the merge of PLAN-11.
- `packages/maps` holds the credit line and one test, and names Flutter alone (APP-1). No member names a map library.
- An app gets the address of the server from its build (D-125), and its settings with `GET /public/app-config`. The phone keeps the last answer.
- The rider app has the permission of the internet and no other one of Android. `tools/apk_check.py` compares the permissions, the oldest Android, which is 26, and the services of each built app. A debug build may speak without TLS, a release build never.
- The style of the map has 38 layers. Its 14 layers of names have identifiers that begin with `name-`, and they stand last. No check holds the style to this yet.
- The panel has no script at all. Its content policy is `default-src 'none'` with styles and forms of this server, and every answer is `no-store`. Its one file beside the pages, the style sheet, is a resource inside the module `Admin`.
- The server reads the two addresses of PLAN-11 from its configuration, and outside `Development` it does not start without them.
- The route path gives its line as a text with six decimals.
- On the owner's computer stand the builds `syria-2026-12-22`, which is live, and `syria-2026-12-22-2`, each with its three parts. The services are stopped. The emulator `Medium_Phone` has Android 17. The owner has named no real phone so far.
- In the request of PLAN-11 the job `server` took 8:57 and the job `apps` 4:00, each of a limit of 20 minutes. The job `apk` installs Java 21.

These facts were read on the pages of the two libraries. P-2 confirms each one with the library itself.

- **`maplibre_gl`**, of the publisher maplibre.org, under BSD-3-Clause. The newest version on its page was 0.28.1. It asks for Flutter 3.44, Dart 3.12, Android 7.0, iOS 15.5 and, for the build of Android, Java 21: with Java 17 that build fails.
- On Android and iOS it draws with MapLibre Native, on the web with MapLibre GL JS. Android draws with OpenGL ES unless a property of Gradle chooses Vulkan.
- The map is a platform view. A widget cannot stand between two layers of the map, only above the map.
- Its guide asks for the permissions of the location only to show the position of the user. The property `maplibre_gl.playServicesLocation=false` of Gradle builds it without Google Play services.
- Since 0.27.0 an app adds its own sources and layers after the style has loaded, and a map that cannot be made says so.
- **MapLibre GL JS**, under BSD-3-Clause. Version 6 is published as modules only: `maplibre-gl.mjs`, its worker `maplibre-gl-worker.mjs`, and a style sheet. It needs WebGL 2. With the worker on the server of the page, its guide names `worker-src 'self'` and `img-src data: blob:` for the content policy.
- From 6.9.0 on it joins Arabic letters and orders a text from right to left by itself, and the plugin that did this before is deprecated. The report of PLAN-10 saw the same with 6.20 in the page of the map service.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 The clients of the map, and what they ask

- The map has three clients: the rider app, the driver app and the panel. The apps draw it with `maplibre_gl` (D-010), the panel with MapLibre GL JS.
- A client asks two services and no other: the server, and the map service for the style, the description of the tiles, the tiles and the glyphs (N-15). No font, no picture, no script and no map of another site is asked for at run time.
- A client knows one address of the map: the style of its language (conventions section 16). It builds no other address of the map, and stores none.
- A request to the map service carries no token and nothing of a person.
- Every map shows the credit line, always and in full: `© OpenMapTiles © OpenStreetMap contributors`.
- No place is written into a log: of a phone, of the panel, or of a trial.
- `Q-93` is open: the map shows the border as the style of PLAN-10 draws it, on the default of that question.

### 3.2 Where the map is, and how it opens

- The server gets two more values of its configuration: the address of the map service as a client reaches it, and the first view of a map, a place and a zoom.
- `Development` has the address of the compose file of the maps, and as its first view the place of the pictures of PLAN-10, the middle of Damascus, at zoom 11. In another environment the server does not start without both values, and its message names the missing one.
- The apps get both with the settings, in a new part of the answer of `GET /public/app-config`:

| Property | Holds |
| --- | --- |
| `map.address` | The address of the map service, without a slash at its end. The style of a language is `<address>/style/taxi-ar` or `<address>/style/taxi-en` |
| `map.firstPlace` | The place in the middle of the first view, with `lat` and `lng` |
| `map.firstZoom` | The zoom of the first view |

- The part is the same for both apps. A copy of the settings that the phone kept from before has none: then the map is not available until the next answer.
- An app takes the address only when it is whole: `http` or `https`, a host, no user, no query and no fragment. Only a debug build takes one without TLS. Otherwise the map is not available, and the log of the app gets an event.
- The panel reads the same two values on the server.
- The first view is a value of the environment, and no setting of the staff. It can follow the zones when they exist (PLAN-14).
- An emulator or a phone on a cable reaches the map service of a developer through `adb reverse`, as the report of PLAN-10 says.

### 3.3 Borders, permissions and libraries of the apps

- `packages/maps` is the one member that names `maplibre_gl`, and inside of it one file imports that package. Both apps name `taxi_maps`. `taxi_maps` may name `taxi_core` and `taxi_ui`. APP-1 says so from now on, and changes in nothing else.
- The map shows no position of the phone by itself, and asks for no location. A screen that knows a position gives it to the map as a marker. Whether and how a screen knows one is decided by PLAN-23 and PLAN-27.
- So the map brings no permission of the location:

| App | Permissions before | With the map |
| --- | --- | --- |
| Rider | The internet, and the one that `androidx.core` declares | The same, and `ACCESS_NETWORK_STATE` only if the map does not work without it |
| Driver | Its eight of PLAN-09 | The same, and `ACCESS_NETWORK_STATE` under the same condition |

- A permission or a component that the package brings beyond this table is removed in the manifest of the app, if the map works without it.
- Both apps build the package with its property for a build without Google Play services. The rider app holds no part of these services at all, and the stage `apk` checks that.
- The oldest Android stays 26. The apps still build with the pinned Flutter.
- The map library keeps tiles and glyphs that it drew on the phone, up to a limit. They are public data. The apps keep the backup closed (D-128).

### 3.4 What the map package gives

A screen gets the map from `taxi_maps` and never from the library.

| Ability | What it is |
| --- | --- |
| The map | The style of the language of the app, at the first view or at a view that the screen names. A person moves it and zooms. It does not turn and does not tilt unless a screen asks for that |
| Markers | A set that the screen gives: each marker has an identifier, a place, a kind and, for a vehicle, a direction. The screen may change the set at any time, and a marker that stays does not flicker |
| A line | The line of a route, from the text of the server with six decimals. It lies above the roads and below every name of the map |
| The pin | It stands in the middle of the map. The screen learns the place under it each time the map comes to rest |
| The view | The screen moves the map to a place, or shows the whole of a line or of some places with a margin. It can say which part of the map something covers, such as a sheet, so that the middle is the middle of what a person sees |
| The credit | The line of §3.1, above the map, by the package itself. No screen can hide it |
| The states | Loading, shown, and not available. "Not available" has its words and a way to try again, and the rest of the screen keeps working |

- The kinds of a marker are: start, end, vehicle and place.
- The package draws the pictures of the markers itself, with the colours of the theme. It has no picture file and no sprite, and the style needs none (`Q-92`).
- When the language of the app changes, the map takes the other style and shows the same markers and the same line again.
- The package reads the text of a line into places. The sample of the tests of the server gives the same places here.
- The words of "not available" come from the texts of `taxi_ui`. The credit is the one text that stands in the code (APP-3).

### 3.5 The style and its clients

- A line of a client goes below the first layer of names. So the style keeps this order from now on: every layer that writes a name has an identifier that begins with `name-`, and all such layers come after every other layer.
- `tools/maps.py check` holds `maps/style.json` to it. A client finds the first such layer in the style that it loaded, and names no other layer of the style.
- The style changes in nothing else.

### 3.6 Tests without a phone

- The one file that imports the library stands behind an interface of `taxi_maps`. The tests play that interface: they see what the package asked for, and they send what a map would send: loaded, at rest, failed.
- Every test of a screen with a map runs with the played map, in Arabic from right to left and in English from left to right. `tools/pictures.py` shows a plain area in the place of the map.
- No test and no stage of the pipeline starts the real map. The device trial does (§3.9).

### 3.7 The temporary map screen

- The temporary home of both apps gets a part with one button, «الخريطة». It opens a screen with the map.
- The screen shows the map at the first view, the pin, and the place under the pin as two numbers.
- Two buttons set the start and the end at the pin. With both, the app asks `GET /maps/route`, draws the line with its two markers, shows the whole line, and writes the length and the time. One button clears everything.
- `catalog.route_not_found` and `common.temporarily_unavailable` get their own words, and the map stays as it was.
- The screen shows no position of the phone.
- PLAN-23 and PLAN-27 replace the part and the screen.

### 3.8 The map component of the panel

- The library is MapLibre GL JS in the newest stable release of its version 6, as the files that its project publishes. They stand in the repository unchanged, with their version, their hashes and their licence, and the server itself serves them. A check of the pipeline compares the files with the hashes.
- The address of such a file carries its version or its hash, and a browser may keep it. A page of the panel stays `no-store`.
- One component serves every page with a map: a part of a view, and one script of our own. A page gives it values in attributes. The text of a script or of a style never stands inside a page.
- The component can do four things:

| Ability | What it is |
| --- | --- |
| Show | The style of the language of the staff member, at the first view or at a view that the page names, with buttons for the zoom, and with the credit in full |
| Markers | Places with a kind and a text, which the page gives |
| A line | The text of a route with six decimals, below the names |
| Pick | A click sets a point. Its two numbers go into two fields of a form on the page, and the form is sent as every form of the panel |

- The buttons of the map stand on the side that the language of the page gives them.
- Without scripts, or in a browser without WebGL 2, the page says in its language that the map cannot be shown. The two fields of a pick stay, and take numbers by hand.
- A page with a map carries a mark. Only such a page gets a wider content policy. It adds to the policy of PLAN-06 what P-2 proves to be needed and nothing more: scripts and workers of this server, pictures that the library makes itself, and connections to the map service. Every other page keeps the policy of PLAN-06 word for word.
- Two pages use the component:

| Page | For whom | What it shows |
| --- | --- | --- |
| «الخريطة», at `/admin/map` | Every signed-in staff member | The map at the first view. PLAN-31 replaces it with the live map |
| A trial page | `Development` alone. Elsewhere its address is unknown | Every ability of the table above, with values of its query |

- These are the first scripts of the panel. The guide gets their rules: a module of this server, no script inside a page, no outside address, values through attributes.

### 3.9 The two trials

Neither trial is a test, and neither runs in the pipeline.

| Trial | Where | What it does |
| --- | --- | --- |
| The map on a device | The emulator of the owner, or a phone that he names | For each app, in Arabic and in English: it signs in, opens the temporary screen, takes pictures of the first view and of a street, sets a start and an end, and takes a picture of the route. A real server and the three real services stand behind it |
| The map in a browser | A browser that is on the owner's computer | A staff member of the trial signs in. It opens `/admin/map` in both languages and the trial page with markers, a line of the route path and a pick, and takes pictures |

- A person or the agent looks at every picture: the Arabic names are joined and run from right to left, the line lies below the names, the markers and the credit are there.
- The device trial counts what each app asked of the map service: the style, the description, tiles and glyphs, with their numbers and sizes. It proves by a means that sees every connection of the app that the app asked nothing but the server and the map service.
- It stops the map service once: the screen says that the map is not available, and shows it again after the start.
- It exchanges the build once: a map that is opened again draws the other build.
- It measures the time from the opening of the screen until the map is shown, as a first number for N-38.
- It searches the log of the phone for the places of its route.
- The browser trial lists every request of the two pages. All go to this server or to the map service, and the browser reports no breach of the content policy.
- The two lists are the evidence of N-15 for the apps and for the panel. No public page has a map yet.

### 3.10 Checks

| Check | Where it runs | What it proves |
| --- | --- | --- |
| The rules of the apps | The pipeline, stage `apps` | APP-1 as §3.3 has it, and APP-2 to APP-5 unchanged |
| The tests of `taxi_maps` and of both apps | The pipeline, stage `apps` | §3.4 and §3.7 with the played map, in both languages |
| The order of the names in the style | The pipeline, stage `apps` | §3.5 |
| The files of the library | The pipeline | They equal their hashes, and their licence is beside them |
| The tests of the server | The pipeline, stage `server` | §3.2, the content policy of every page, the files as the server gives them, and the two pages |
| The built apps | The stage `apk` | The permissions of §3.3, no part of Google Play services in the rider app, and the oldest Android |
| The device trial | By one command | §3.9 |
| The browser trial | By one command | §3.9 |

### 3.11 Words

| English | Arabic |
| --- | --- |
| The map: the part, the screen and the page | الخريطة |
| Marker | العلامة |
| The map cannot be shown | تعذّر عرض الخريطة |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| `src/Taxi.Host`, `src/Taxi.Modules.Admin` | The two values of §3.2, the part `map` of the settings for the apps, the files of the library with their check, the wider content policy for a page with a map, the component, and the two pages |
| `api/` and `packages/core` | The description of the interface with `map`, the Dart client that is written from it, and the map of the settings as the apps read it |
| `packages/maps` | The package of §3.4 with the played map, the reading of a line, and the temporary part and screen |
| `packages/ui`, `apps/rider`, `apps/driver` | The texts in both languages, the part and the screen in both apps, the property of Gradle, and the permissions |
| `tools/app_rules.py`, `tools/apk_check.py`, `tools/maps.py` | APP-1 as §3.3 has it, the checks of the built apps, and the order of the names in the style |
| The device trial and the browser trial | One command each, beside the trials that exist |
| Tests | §5. The screens in two languages, the server under both cultures |
| `docs/dev/README.md` | How a screen shows a map, how a page of the panel shows one, how a script of the panel is added, the map on an emulator and on a phone, the two trials, what an iOS project needs for the map, and the messages of the new checks |
| `docs/spec/` | The glossary. The conventions: what a client asks, where the map is and how it opens, and the scripts of the panel. N-15 with what is still open |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-12)`. New questions with the owner `Team`. `Q-93` stays as its owner left it |
| `reports/plan12-progress.md`, `reports/plan12-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-12-a | Before the work: `main` equals `origin/main`, the merge of PLAN-11 is its ancestor, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, `tools/ci.py all` passes, the Java that builds the apps is 21 or newer, the three services of the maps start on the live build, a device is there, and the log names the browsers of the computer | progress log |
| AC-12-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-12-c | First try, before anything is built on the two libraries. On the device, an app of a scratch folder showed the style of `Development` through `adb reverse`, with Arabic names that are joined and run from right to left, and drew a line and a picture of its own below the first layer of names. In a browser, the files of the library from a folder of this computer showed the same style under the content policy of §3.8. The progress log says what was seen: the ways of drawing that work on the device, the permissions and the parts that the package brings with and without its property, what it writes into the log of the phone and keeps on the phone, how it says that a map is loaded, at rest or failed, the size that it adds to an app, the words of the content policy that were needed, and whether a browser of the computer can be driven without a new program | progress log |
| AC-12-d | The server reads the two values of §3.2. `Development` has them, and in another environment without one of them the server does not start and names it. `GET /public/app-config` gives `map` with its three properties to both apps. The description of the interface and the Dart client hold it | tests; stage `apps` |
| AC-12-e | An app reads `map` from an answer and from a kept copy, and a copy without it gives "not available". An address that is not whole is refused, and one without TLS is taken by a debug build alone | tests |
| AC-12-f | APP-1 as §3.3 has it: only `taxi_maps` names the library, one file imports it, and both apps name `taxi_maps`. The rule was seen to fail with a second member that names the library and with a second file that imports it | stage `apps`; tests of the tool |
| AC-12-g | The package with the played map: the style follows the language and its change; nothing is asked of a map before its style is loaded, and everything is asked again after a new style; a set of markers is shown, changed and emptied, and a marker that stays is not made again; a vehicle has its direction; the pin gives the place at each rest; the view moves to a place and to the whole of a line, with a margin and with a covered part | tests |
| AC-12-h | A line: the text of the sample of the server gives the same places, the line is put below the first layer whose identifier begins with `name-`, and a text that is no line gives "no line" and no crash | tests |
| AC-12-i | The states: a map that does not arrive in time, and a map that says that it failed, give "not available" with the words of §3.11 and a way to try again, which works. The credit is on every map in both languages, with the words of `mapCredit`, and no state hides it | tests |
| AC-12-j | The temporary screen in both apps, in Arabic and in English: the part on the home, the place under the pin, the start, the end, the route with its length and its time, the clearing, the two codes with their words, and the map that is not available. `tools/pictures.py` has a picture of each | tests; pictures |
| AC-12-k | The built apps: the permissions are those of §3.3, each with its reason in `apps/permissions.json`. The rider app holds no part of Google Play services, and the check for it was seen to fail. The oldest Android is 26. The report gives the size of each app before and after | stage `apk`; the report |
| AC-12-l | The style: `tools/maps.py check` refuses a layer of names without the beginning `name-`, and one that stands before another layer. Both were seen | stage `apps`; tests of the tool |
| AC-12-m | The device trial, the pictures: for each app and each language, the first view, a street and a route. In each the Arabic names are joined and in their order, the credit is there, the line lies below the names, and both markers stand at its ends. The report lists the pictures and says who looked at them | the output; the pictures; the report |
| AC-12-n | The device trial, the numbers: what each app asked of the map service, by kind, with numbers and sizes; the proof that it asked nothing but the server and the map service; "not available" with the service stopped, and the map again after its start; the other build after an exchange; the time until the map is shown; and no place of the route in the log of the phone | the output; the report |
| AC-12-o | The files of the library equal the hashes of the repository, their licence stands beside them, and the check was seen to fail with one changed byte. The server gives them with the type of their kind, under an address with their version or hash, and a browser may keep them. A page stays `no-store` | stage; tests |
| AC-12-p | The content policy: every page without a map has the header of PLAN-06 word for word, and a page with a map has exactly the policy of its decision. No view holds the text of a script or of a style, or a handler of an event. ARCH-11 and ARCH-12 pass with the new pages | tests |
| AC-12-q | The pages: `/admin/map` answers every signed-in staff member in both languages and sends everybody else to the sign-in. Its component carries the style of the language and the first view in attributes. The trial page exists in `Development` alone. Without scripts each says that the map cannot be shown, and the fields of a pick take numbers | tests |
| AC-12-r | The browser trial: a staff member of the trial signed in as a person does. `/admin/map` in both languages and the trial page with markers, a line and a pick have pictures, with Arabic names that are joined. The pick filled the two fields. The report lists every request of the pages, says which browser ran them, and names no breach of the content policy. If no browser of the computer can be driven, this criterion is "not proven", and the report has its steps for the owner | the output; the pictures; the report |
| AC-12-s | N-15: the report has the two lists of §3.9. The specification says what they prove, and that a public page with a map repeats them | report; job `spec` |
| AC-12-t | The tests of the apps that search the log still pass with the map: no place of a marker, of a line or of the pin is in a line of the log of an app | tests |
| AC-12-u | Every package, every library and every file that comes from outside is in the report: its name, its version, its hash, its size, its licence, and from where it comes | report |
| AC-12-v | The guide, the glossary, the conventions, N-15, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-12-w | APP-2 to APP-5 and ARCH-1 to ARCH-13 are unchanged and pass. The driver app sends its location as before: its tests pass, and `python tools/device_trial.py --quick trip` passes on the device | stage `apps`; stage `server`; the output |
| AC-12-x | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. The final report is written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | output; links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The test environment, the public address of the map there, the reverse proxy and its log | PLAN-13 |
| Zones drawn on the map of the panel, and the page of the places (S-A-14) | PLAN-14 |
| The main map of the rider, the search, the address under the pin, the position of the rider | PLAN-23 |
| The moving vehicle that a rider sees | PLAN-25 |
| The map of the driver with the own position, and the permission that it needs | PLAN-27 |
| The route of the driver with its turns, and a map that turns with the vehicle | PLAN-29 |
| The live map of the panel with the realtime channel, and the trip on a map | PLAN-31, PLAN-32 |
| An iOS project. The guide says what the map needs there | With the answer to `Q-14` |
| A map on a public page or on the web | F-29, PLAN-72 |
| Maps that work without a network, and a second font | Not planned for release 1. `Q-91` |
| A change of the look of the map, of the border, or of the area | `Q-93`, `Q-90` |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-12)` with its reason. A package or a library of others must be maintained and free for commercial use.

1. The versions of `maplibre_gl` and of MapLibre GL JS, from where the files of the library come, and their hashes.
2. The names and the form of the two values of the configuration, and the names of the types of `map` in the description of the interface.
3. Which packages `taxi_maps` names beside the library, and how its files are divided.
4. The interface between the package and the library, which the tests play, and what a screen holds of the package: its widget, its controller and its values.
5. How the markers are drawn and changed, and their sizes.
6. The look of the line, of the pin and of the credit, from the theme.
7. The smallest and the largest zoom, and the margins of a view.
8. How the package notices that the map does not arrive, and how long it waits.
9. The parts and the texts of the temporary screen, in both languages.
10. What the map library writes into the log of the phone and keeps on the phone, and how both are bounded.
11. The folder and the addresses of the files of the panel, how long a browser may keep them, the mark of a page with a map, and the words of its content policy.
12. The attributes and the script of the component, the place of its buttons, and its notice.
13. How the device trial grows, how it counts what an app asks of the map service, and how it proves that an app asked nothing else.
14. The browser of the browser trial, how it is driven, how the staff member of the trial signs in, and how the requests of a page are listed.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The map does not draw on the emulator, or draws Arabic names unjoined | P-2 tries it before anything is built. If no way of drawing works, the agent stops: what takes the place of D-010 is a decision of the owner |
| The package brings permissions, parts of Google Play services or a newer oldest Android | §3.3 with the stage `apk`. What cannot be removed stops the agent |
| The build of Android needs Java 21 and the owner's computer has an older one | P-0 looks. Installing a Java is the owner's decision |
| A place reaches the log of the phone through the map library | P-2 reads that log, §7 item 10 bounds it, and the device trial searches it |
| The first scripts of the panel open it to scripts of others | Only a page with a map gets the wider policy, with scripts of this server alone. No script stands inside a page. The files of the library are compared with their hashes |
| A large file of others in the repository trips the scan for secrets | The file stays unchanged. The narrowest exception of the scan names this one file, and the report says so |
| No browser of the computer can be driven without a new program | The browser trial is then a list of steps for the owner, and its criterion is "not proven". Nothing is installed |
| No real phone has drawn the map | The report says so. The emulator is the device of this plan, and PLAN-13 and PLAN-44 bring phones |
| The phone keeps a style after an exchange | The device trial exchanges once. The build before the live one stays for a month, so an old style still finds its tiles |
| The first view names the wrong city for the company | It is a value of the environment. A question asks for the place before PLAN-13 |
| The job `apps` or the job `apk` grows near its limit | The report gives their times. Above 12 minutes a later plan divides the job |
| The map package needs iOS 15.5, and N-36 names iOS 15 | Nothing is built for iOS. A question records it for the plan that makes the iOS project |
