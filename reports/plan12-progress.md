# PLAN-12 — Progress log

| | |
| --- | --- |
| Start | 2026-12-24 18:50, Damascus time |
| Branch | `plan-12-maps-in-clients`, from `23dfcbb` |
| Input commit (AC-12-b) | `c18f9ae` |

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
| P-14 | Done |
| P-15 | Done |
| P-16 | Done |
| P-17 | Done |

## P-0 Preflight (AC-12-a)

- `main` equals `origin/main` at `23dfcbb`, the merge of PLAN-11. `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-12`, here or on the host.
- The run of `23dfcbb` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51609809381>. `server` took 9:39 there, `apps` 3:54, `apk` 10:09.
- Python 3.15.3, `gh` signed in, the pinned Flutter 3.50.3, .NET SDK 10.0.405.
- The Java that builds the apps is the one of Android Studio, 21.0.13.1.
- Docker 29.9.3 runs. About ten containers of another project of the owner run too. This plan leaves them alone.
- `maps.py list`: `syria-2026-12-22` is live, `syria-2026-12-22-2` stands beside it, both with three parts. `maps.py start` and `maps.py ask` passed.
- **Device:** the owner named no phone, and none is connected. The emulator `Medium_Phone` started without a window and with `-read-only`: `emulator-5554`, Android 17, x86_64, 1080 by 2400, 2 GB of memory. The program of the emulator is 37.3.10.
- **Browsers of the computer:** Google Chrome 159.0.8154.113 and Microsoft Edge 159.0.4402.78. No Firefox.
- The three stages of `tools/ci.py all` passed before any change, side by side as three processes: `spec` 1 s, `apps` 65 s, `server` 222 s.

## P-1 Branch and input commit (AC-12-b)

`c18f9ae` holds the plan and the prompt, unmodified, as the first commit of the branch.

## P-2 First try of the two libraries (AC-12-c)

Both were tried in scratch folders outside the repository. The folders and the app on the device are gone.

### Versions

| Library | Version | Licence | From |
| --- | --- | --- | --- |
| `maplibre_gl` | 0.28.1, the newest on 2026-12-24. It draws with MapLibre Native Android 13.7.1 | BSD-3-Clause | pub.dev, publisher maplibre.org |
| MapLibre GL JS | 6.23.1, the newest stable one, of 2026-12-21 | BSD-3-Clause | The registry of npm. The package equals the SHA-512 that the registry publishes |

Every fact of PLAN-12 section 2 about the two libraries was right, except one that is incomplete: the package brings five permissions, and not only those of the location.

### `maplibre_gl` on the device

- **Drawing.** With the software renderer of the emulator, which it takes by itself without a window (`-gpu auto`, SwiftShader), areas and roads are there, but no name, no dashed line and no picture. The names had arrived: the app had asked for the glyphs, also for the joined forms. The same app with `-gpu host`, the graphics card of the computer, draws everything. So the emulator of the trials starts with `-gpu host`.
- **Ways of drawing.** With `-gpu host` these work: `surfaceView` and `textureView`, each with the composition `flutter` and with `hybridComposition`. The package takes `surfaceView` with `flutter` by default, and this plan keeps that.
- **Pictures that I looked at.** The first view in Arabic (دمشق, الميدان, ركن الدين, المزة), a street of the old city (الجامع الأموي, سوق البهارات, شارع حسن الخراط), and the same in English. The Arabic names are joined and run from right to left, also along a bent street.
- **Own line and picture** below the first layer with `name-` (`name-other-place`): the names stay above both. After a new style both are gone, so the package has to give them again.
- **Permissions.** The package brings `ACCESS_NETWORK_STATE`, `ACCESS_WIFI_STATE`, `ACCESS_COARSE_LOCATION`, `ACCESS_FINE_LOCATION`, with its property and without it. The app without the last three draws the map. Without `ACCESS_NETWORK_STATE` it dies: the library asks for the state of the network when Android says that the network changed (`ConnectivityReceiver`, a `SecurityException`). So this one stays, as the table of PLAN-12 section 3.3 allows.
- **Parts.** With `maplibre_gl.playServicesLocation=false` no part of Google Play services is there. Without it: `GoogleApiActivity`, `com.google.android.gms.version` and four libraries `play-services-*`. In both cases one more entry of `androidx.startup` for `okhttp3`. No service, no receiver.
- **Oldest Android.** 24 for the package, below the 26 of the apps.
- **Size.** `libmaplibre.so` has 11.0 MB for arm64, 8.1 MB for arm and 11.4 MB for x86_64, before the compression.
- **Loaded, at rest, failed.** `onStyleLoadedCallback` comes after each style, `onMapIdle` when everything is drawn, `onCameraIdle` after each movement. A style that does not arrive says nothing to Dart, and the library does not ask again. `setStyle` with the same address asks again, and the map came. So the package needs its own limit of time. With tiles that do not arrive, `onMapIdle` does not come.
- **The log of the phone.** While everything arrives: no place and no address. When something fails, the library writes `Failed to load tile 14/9882/6422`, and the number of a tile is a place. The plugin sets this level itself when it starts. `Logger.setVerbosity(Logger.NONE)` in the activity, after the plugins have started, ends it: the same outage left no line.
- **Kept on the phone.** One file, `files/mbgl-offline.db`, with styles, tiles and glyphs: 0.4 MB after the first view, 1.1 MB after the whole try. The library keeps at most 50 MB unless the app says another number. With this file the map also comes without the service, for a view that was there before.
- **What it asks.** The style, the description, tiles and glyphs, all of the one address. The headers name the app, its version, the library and the version of Android, and nothing of a person.

### MapLibre GL JS in a browser

- **Files.** `maplibre-gl.mjs`, `maplibre-gl-worker.mjs`, `maplibre-gl.css`, and the licence. The module starts the worker from its own folder.
- **Words of the content policy.** One after the other, from the policy of PLAN-06: `script-src 'self'`, `connect-src` with the address of the map service, and `img-src data:` for the signs of the buttons. `worker-src` is not needed, because a browser takes `script-src` for a worker. `blob:` is not needed either: no picture of the style is one.
- **Drawing.** Chrome and Edge without a window draw the Arabic and the English style, with joined names from right to left, with a line below the names and with markers. No part of another site was asked for by the page.
- **Driving.** Both browsers can be driven without a new program: `--remote-debugging-port=0` with a profile of its own, and a small client of the standard library of Python for the protocol. Open, wait, read a value, list the requests, take a picture: all of it worked. The profile was removed.
- **The security program of this computer** puts a script of its own into every page that a browser of this computer loads, and its host into the content policy, also from `localhost`. The page as the server sends it has neither. The browser trial has to tell the two apart.

## P-3 The server: where the map is, and how it opens (AC-12-d)

- `Maps:MapService` is the address of the map service as a client reaches it, and `Maps:FirstView` the first view as `<latitude>,<longitude>,<zoom>`. `Development` has `http://localhost:3200`, because the styles carry this address, and `33.5138,36.2765,11`.
- Another environment does not start without both, and the message names the missing one. A wrong form is refused too, and the message does not repeat it. A value `NaN` passed the first form of the check, and a test found it.
- `GET /public/app-config` has `map` with `address`, `firstPlace` and `firstZoom`, the same for both apps. In the description the part may be missing, because a copy that a phone kept from before has none. The types are `AppMap` and `GeoPoint`.
- 80 tests of the changed classes pass under `ar-SA` and under `en-US`.

## P-4 The core of the apps: the map of the settings (AC-12-e)

- `AppSettings.map` gives one value, `MapSettings`: the style of a language, the first place and the first zoom. It is null before the first answer, with a copy that the phone kept from before, and when the map is refused.
- The check of the address is the one of the address of the server, in one function for both. The new line in the log of the app is `mapRefused`, without the address.
- A refusal of the version (`refusedBy`) keeps the map.
- `ErrorCodes` knows `catalog.route_not_found`, and the played server gives a map and a route.
- The 146 tests of `packages/core` pass.

## P-5 The map package: borders, the played map, the map itself (AC-12-f, AC-12-i)

- `taxi_maps` names `maplibre_gl` 0.28.1 (pinned), `taxi_core`, `taxi_ui`, `flutter_riverpod`, `go_router` and `material_ui`. Only `lib/src/library/maplibre.dart` imports the library. The lock file gained the packages of P-2 and no other version changed.
- APP-1 knows both. Seen to fail in a copy: `packages/ui` with the library in its pubspec, and `map_keeper.dart` with its import.
- The interface is `MapLibrary`, `DrawnMap` and `MapListener`. The played map throws when something is asked of a map without a style, when a layer comes twice, and when a marker has no picture.
- `MapKeeper` holds what a screen wants and asks one question after the other. A new style brings everything again.
- States: 15 seconds (`MapKeeper.patience`) until "not available". A map that comes later is shown all the same. "Try again" asks for the same style once more, makes a new area when none was made, and reads the settings when they have no map (`TaxiCore.readSettings`).
- The bar of the loading and the notice stand at the top, so that the pin and the map stay free.
- Found by a test: the first place under the pin came from nobody. The interface now says that a rest is told after each style.

## P-6 The map package: markers, line, pin, view (AC-12-g, AC-12-h)

- The whole set of markers goes to the map in one step, in one source, and the names stay the same. So a marker that stays never leaves.
- The package computes where the map looks to show the whole of a line: zoom and middle, from the size of the part that nothing covers. The library gets one place and one zoom. The nearest zoom for a whole is 16.
- The test of the server and the test of the apps now both name the three places of the sample.
- The pictures are drawn when the library asks for them. The played map never asks.
- 25 tests in `packages/maps`, all pass.

## P-7 The style and its clients (AC-12-l)

- `tools/map_style.py` has `order_problems`. `maps/style.json` passes as it is, so no style was written again.
- Seen to fail in a copy with `python tools/maps.py check`: `street-name` in place of `name-street`, and `name-city` below the roads.

## P-8 The temporary map screen (AC-12-j, AC-12-t)

- `MapPart` (the button on the temporary home) and `MapScreen` live in `packages/maps/lib/src/temporary`. Both apps name them in their parts and routes. The words of the home no longer promise the map.
- The tests of the screen stand once, in `taxi_maps/testing.dart`, and run in both apps and both languages (`map_screen_test.dart`). The search of the log goes through every state of the screen, with places that nothing else has.
- Found by a test: the view of the whole route was computed before the panel below grew by two lines. The view now waits for the end of the frame.
- Found by a test: the first view of the played server had the numbers of the played vehicle of the driver. It has others now.
- Found in the pictures: the notice "The map cannot be shown" filled the whole area. It is now as high as its words, and a test holds it.
- `python tools/pictures.py`: 100 pictures, 28 of them of the map screen. Looked at by the agent in both languages: home, loading, not shown, start, route, no road, service down.
- Tests: rider 96, driver 117, maps 25, core 146, ui 59, all pass.

## P-9 The built apps (AC-12-k)

- Both apps build the package with `maplibre_gl.playServicesLocation=false`. Removed in the manifests: `ACCESS_WIFI_STATE` in both, and both permissions of the location in the rider app. The driver keeps its own.
- `ACCESS_NETWORK_STATE` stays, with its reason in `apps/permissions.json`: without it the library ends the app (P-2).
- `MainActivity` of both apps switches the log of the library off, because it writes the tiles that it could not load. For that the build names the library once more, `compileOnly`.
- `tools/apk_check.py` reads the classes of the dex files and the manifest of the rider app. Seen to fail with a rider app built with the property set to true: 1,134 classes and the entry of the manifest.
- `python tools/ci.py apk`: builds rider 56.5 s and driver 42.3 s, checks pass. minSdk 26.
- Sizes of the debug APK, with three processors in one file:

| App | Before, bytes | After, bytes | More |
| --- | --- | --- | --- |
| Rider | 208,149,641 | 247,588,086 | 39.4 MB |
| Driver | 209,672,693 | 249,116,747 | 39.4 MB |

- Of that `libmaplibre.so` is 30.5 MB: 11.0 for arm64, 8.1 for arm and 11.4 for x86_64. A phone needs one of the three.

## P-10 The device trial (AC-12-m, AC-12-n, AC-12-w)

`python tools/map_trial.py` on the emulator `Medium_Phone` of the owner (Android 17, `-read-only`, `-gpu host`), with a server of its own and the three running services. Both apps passed. The pictures are in `build/map_trial`.

| | Rider | Driver |
| --- | --- | --- |
| First map, seconds until the picture stands still | 2.7 | 2.5 |
| The same when the phone has it | 1.6 | 5.8 |
| Style | 3 requests, 8,415 bytes | 3 requests, 8,415 bytes |
| Description | 3 requests, 1,363 bytes | 3 requests, 1,363 bytes |
| Tiles | 61 requests, 1,045,987 bytes | 59 requests, 1,045,987 bytes |
| Glyphs | 17 requests, 193,017 bytes | 17 requests, 193,017 bytes |
| All bytes of the app | 1,844,512 | 1,840,932 |
| Bytes that left the device by a network of its own | 0 | 0 |

- The 5.8 seconds are one measurement, and nobody has found their cause.
- **Every connection.** Android counts the bytes of each app in the kernel (`dumpsys netstats`), also of the part that is not Dart. The apps reach the server and the map service through the cable alone, so a single byte by another way shows. Seen the other way round with an app of before this plan, which asks `10.0.2.2`: 280 bytes. A question for the name of a host is not counted, because Android asks it itself.
- **Stopped and started.** The screen says "The map cannot be shown" with "Try again", and shows the map after the start.
- **Exchanged and back.** The first map that is opened after an exchange comes from the style that the phone kept, whose build is still served. The second one draws the other build. The same on the way back.
- **A kept style whose build is gone** (tried apart, with a 404): the first map says that it cannot be shown, and "Try again" draws the live build. PLAN-13 can avoid it: with exactly `Cache-Control: must-revalidate` on the style, every opening asked for the style first (4 of 4). `no-cache` and `max-age=0, must-revalidate` did not have this effect.
- **Logs.** 39,793 and 34,497 lines of the device and the log of the server: no place of the route, and no number of a tile.
- `python tools/device_trial.py --quick trip`: 13 points, 12 expected, none missing on the server, no gap.

What I saw in the pictures, for both apps:

| Picture | Seen |
| --- | --- |
| `ar-first` | Damascus with its districts (دمشق, الميدان, ركن الدين, المزة). Joined, from right to left. The tip of the pin in the middle. The credit whole, at the left end |
| `ar-street` | The Umayyad square with its streets (شارع فايز منصور, نفق الأمويين). The names follow the bent streets, joined |
| `ar-route` | The blue line with a white edge above the roads and below the names, the round start and the square end on its ends, 2.0 km and 5 minutes |
| `en-first`, `en-street`, `en-route` | The same with English names. A street without an English name has its Arabic one, joined |
| `en-not-shown` | The notice with its button at the top. The credit stays |
| `en-again`, `en-exchanged` | The same map as `en-first` |

## P-11 The panel: the files of the library (AC-12-o)

- `src/Taxi.Modules.Admin/Api/Panel/MapLibre` holds the module, the worker, the style and the licence of MapLibre GL JS 6.23.1 from the npm registry. The package equals the SHA-512 that the registry publishes. `files.json` has the version, the place, the sizes and a SHA-256 for each file. `.gitattributes` keeps git from changing a byte.
- The server gives them under `/admin/files/maplibre-gl-6.23.1/…`, and our own script under `/admin/files/map-<hash>/map.mjs`, with the type of each kind. A browser may keep them for a year. A page stays `no-store`, and so does an unknown file.
- The check of the hashes is a test, so it runs in the stage `server`. Seen to fail in a copy with one changed byte (`12px` to `13px` in the style).
- Steps P-11 to P-13 were built together. Their commits divide the files, and only the third one is whole.

## P-12 The panel: the content policy (AC-12-p)

- The mark `[ShowsMap]` on a page. The step of the host that writes the headers gives such a page `script-src 'self'; connect-src <map service>/; img-src data:` beside the policy of PLAN-06, and only with a status of 200. An error, a redirect and every other page keep the policy of PLAN-06 word for word.
- The files of the library carry the mark too, because a worker takes the policy of its own file and not of the page.
- One test goes through every address of the panel that the server knows. Another reads every view for the text of a script or of a style, for `style=`, for a handler and for `javascript:`.
- Seen to fail in a copy: the wider policy on every page but the sign-in (three tests), and `style="color: red"` in `Map.cshtml`.

## P-13 The panel: the component and its two pages (AC-12-q)

- The component is the part `_Map` with the record `PanelMap`, and `map.mjs`. It shows, sets markers, draws a line below the names, and picks. Every value goes through an attribute.
- `/admin/map` answers every signed-in staff member and has a link on the home. `/admin/map/trial` exists in `Development` alone, for the permission to manage places, and shows each ability with the values of its query. Values that are no place, no zoom or no line are left out.
- The notice "The map cannot be shown" is in the page, and the script hides it. So it is there without scripts, without WebGL 2, and when the style does not come within 15 seconds.
- Found by a test: `<partial>` stayed a word in the page, because the panel uses no tag helpers. The pages call the part from code.
- Seen to fail in a copy: the trial page in another environment.
- 83 tests of the panel pass under `ar-SA` and under `en-US`.

## P-14 The browser trial (AC-12-r)

`python tools/browser_trial.py` with Chrome 159.0.8154.113 of this computer, without a window, with a profile of its own that is gone afterwards. It passed in 66 seconds. `add-staff` made the staff member, who set the password and the second step and signed in through the pages.

Requests of the pages and of their workers: 218.

| Who | What | Requests |
| --- | --- | --- |
| This server | the pages: map 4, trial 5, language 3 | 12 |
| This server | `map.mjs`, `maplibre-gl.mjs`, `maplibre-gl-worker.mjs`, `maplibre-gl.css`, `panel.css`, each 9 | 45 |
| The map service | style 9, description 9, tiles 89, glyphs 27 | 134 |
| Inside a file of the library | the signs of the buttons, as `data:` | 18 |
| Not of this system | the security program of this computer puts a script of its own into every page of a browser. The same pages, asked for without a browser, have neither this script nor its address | 9 |

- No breach of the content policy. Seen the other way round in a copy: without `img-src data:` the trial fails and names the breach.
- The policy of these pages: `default-src 'none'; style-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'; script-src 'self'; connect-src http://localhost:3200/; img-src data:`.
- A click filled both fields with six decimals, on the side of the click, and the form brought the same place to the server.
- Without scripts and without WebGL 2 the page says that the map cannot be shown.

What I saw in the pictures (`build/browser_trial`):

| Picture | Seen |
| --- | --- |
| `map-ar`, `map-en` | Damascus with its surroundings. The Arabic names joined, from right to left. The buttons at the left in Arabic and at the right in English, the credit below them |
| `abilities-ar`, `abilities-en` | The route of the server from the start to the end, below the names, with both markers and their words |
| `pick-ar`, `pick-en` | A third marker, "The picked place", where the click was, and the latitude in its field |
| `sent-ar`, `sent-en` | The page after the form: the map with the picked place, and the latitude still in its field |
| `without-scripts`, `without-webgl` | The notice in red above an empty area |

Found in the first pictures, and corrected: in Arabic the first sign of the credit stood at its end, the words of the markers had the font of the library, and the card touched the edge of the window. The trial now also looks at the direction of the credit.

## P-15 Guide, specification, decisions, questions (AC-12-s, AC-12-v)

- `docs/dev/README.md`: APP-1, the map on a device and in a browser with both trials, how a screen and a page show a map, the rules of a script of the panel, a new version of its library, what iOS needs, the commands, the new paths, the messages of the new checks, the two new values, the licences. The Java for an APK is 21 or later now, because the map library asks for it.
- Glossary: the map, the marker, "The map cannot be shown". Conventions: sections 14, 15 and 16. N-15 says what the two lists prove, and that a public page with a map repeats them. N-38 has a first number.
- Decisions D-209 to D-227, `Proposed (PLAN-12)`. D-103 names its successor, because it said "no script".
- Questions Q-98, Q-99 and Q-100. `Q-93` stays as it was.
- `python tools/spec_check.py`: 24 of 24.
- The scan for secrets ran over the whole history with gitleaks 8.30.1, from an image that was on this computer already: nothing found. So the files of the library need no exception.

## P-16 Pipeline, request and green checks

On this computer, with `spec`, `apps` and `server` side by side as three processes, and `apk` after them:

| Stage | Seconds | In the report of PLAN-11 |
| --- | --- | --- |
| `spec` | 1 | |
| `server` | 147. 1,035 tests under each culture, 988 before | 147 |
| `apps` | 133 | 58 |
| `apk` | 46. Gradle built only the rider app again, because the driver app of the last trial had the same inputs | 124 |

- Against `main`: 124 files. The largest new one is `maplibre-gl.mjs` with 1.0 MB. Beside the four files of the library nothing in the request was fetched.
- Request: <https://github.com/omardefdev/taxi/pull/14>. Run <https://github.com/omardefdev/taxi/actions/runs/51637795046>, all green: `spec` 0:08, `secrets` 0:11, `server` 9:41, `apps` 5:19.

## P-17 Final report and merge

- `reports/plan12-final-report.md` is written.
- The emulator, the browser and the three map services are stopped. The profile of the browser, the scratch folders and the APKs that the trials kept are gone.
- This commit, its run, the merge and the run on `main` are in the answer to the owner.
- Run <https://github.com/omardefdev/taxi/actions/runs/51639462070> of the commit `35e43c6`, all green: `spec` 0:06, `secrets` 0:06, `server` 12:33, `apps` 4:02. `server` is above the 12 minutes of the prompt, so the report says it now, in a commit of its own.
