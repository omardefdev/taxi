# PLAN-12 — Final report

## 1. Summary

1. Both apps have a map of our own now, over `maplibre_gl`: with markers, the line of a route, a pin, the credit line, and words for a map that cannot be shown.
2. A temporary screen in both apps shows all of it on a phone: «الخريطة» on the home, a start, an end, and the route between them.
3. The panel has a map component over MapLibre GL JS, the page `/admin/map` for every staff member, and a trial page for developers.
4. Two trials with the real services passed: both apps on an emulator, and the panel in Chrome. The Arabic names are joined and run from right to left. The apps and the pages asked nobody but the server and the map service.
5. No real phone and no iOS has drawn the map yet.

## 2. What exists

| What | Content |
| --- | --- |
| Server | `Maps:MapService` and `Maps:FirstView`, and `map` in `GET /public/app-config`. Without both values a server outside `Development` does not start |
| `packages/maps` | `TaxiMap`, its controller, `MapMarker`, `MapView`, `readRouteLine`, the credit, the temporary part and screen, and the played map for tests. One file imports the library |
| `packages/core`, `packages/ui` | `AppSettings.map`, the event `mapRefused`, and the texts in both languages |
| The panel | Four files of the library with `files.json`, the part `_Map` with `PanelMap`, `map.mjs`, `[ShowsMap]` with the second content policy, `/admin/map`, `/admin/map/trial` |
| Checks | APP-1 for the map library. The order of the names in the style. No Google Play services in the rider app. The hashes of the library. The content policy of every page. No script inside a view |
| Trials | `tools/map_trial.py` on a device, `tools/browser_trial.py` in a browser |
| Tests | Server: 1,035 cases under each culture, 47 more than before. Apps: 25 in `taxi_maps`, 96 rider, 117 driver, 146 core, 59 ui. Tools: 109, 5 more than before |
| Documents | Guide, 3 words, conventions 14 to 16, N-15 and N-38, 19 decisions (D-209 to D-227), 3 questions (Q-98 to Q-100) |

## 3. Acceptance criteria of PLAN-12

| ID | Result | Evidence |
| --- | --- | --- |
| AC-12-a, AC-12-c | Pass | Progress log, P-0 and P-2 |
| AC-12-b | Pass | `c18f9ae`, and the diff of the read-only files against it is empty |
| AC-12-d | Pass | `ClientMapTests`, `api/openapi.v1.json`, stage `apps` |
| AC-12-e | Pass | `map_settings_test.dart` |
| AC-12-f | Pass | `app_rules.py`, `test_app_rules.py`. Seen to fail with a second member and with a second file |
| AC-12-g, AC-12-i | Pass | `taxi_map_test.dart`, `map_view_test.dart` |
| AC-12-h | Pass | `route_line_test.dart`, with the sample of `RouteLineTests` |
| AC-12-j, AC-12-t | Pass | `map_screen_test.dart` and the search of the log in both apps, 28 pictures of the screen |
| AC-12-k | Pass | Stage `apk`. Section 9. Seen to fail with a rider app that has Google Play services |
| AC-12-l | Pass | `maps.py check`, `test_map_style.py`. Both cases seen |
| AC-12-m, AC-12-n | Pass | Section 7. The first map after an exchange is a special case, see section 6 |
| AC-12-o | Pass | `PanelFileTests`. Seen to fail with one changed byte |
| AC-12-p | Pass | `MapPageTests`, and `PanelRuleTests` for ARCH-11 and ARCH-12 |
| AC-12-q | Pass | `MapPageTests`, in both languages |
| AC-12-r | Pass | Section 8 |
| AC-12-s | Pass | Sections 7 and 8, N-15 |
| AC-12-u | Pass | Section 5 |
| AC-12-v | Pass | 24 of 24, job `spec` |
| AC-12-w | Pass | Stages `apps` and `server`. `device_trial.py --quick trip`: 13 points, 12 expected, none lost |
| AC-12-x | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

## 4. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/14>. Run A of the commit `47d98c0`: <https://github.com/omardefdev/taxi/actions/runs/51637795046>. Run B of `35e43c6`, which changed two reports alone: <https://github.com/omardefdev/taxi/actions/runs/51639462070>.

| Job | State | Run A | Run B | Here |
| --- | --- | --- | --- | --- |
| `spec`, `secrets` | Green | 0:08 and 0:11 | 0:06 each | 1 s |
| `server` | Green | 9:41 | **12:33, above the 12 minutes of the prompt** | 147 s |
| `apps` | Green | 5:19 | 4:02 | 133 s, beside the two others |
| `apk` | Runs on `main` after the merge | | | 46 s. The first build with the map took 100 s for both apps |

**The job `server` has to be divided by a later plan, before it reaches its limit of 20 minutes.** Both runs had the same code and the same 1,035 tests. In run B the build, the check of the database and both rounds of the tests all took longer, by a quarter to two fifths, so the computer of the host was slower. The tests are about three quarters of the job: 7:01 of 9:41, and 9:03 of 12:33. They run once under each culture, and that is the natural place to divide it.

The commit that adds run B to this report has a run of its own. It, the merge and the run on `main` come after this file.

## 5. Packages, the library and the files from outside (AC-12-u)

| What | Version | SHA-256 | Size | Licence | From |
| --- | --- | --- | --- | --- | --- |
| `maplibre_gl` | 0.28.1 | `9a2ad95061ba64a57a229cf551700ad4c47e0287ae64f8c9013a7213d183680a` | 4.0 MB | BSD-3-Clause | pub.dev |
| `maplibre_gl_platform_interface` | 0.28.1 | `464dc15d62334011aa66cf90decf047a18411bbb98d0612b6dd51d10e132170e` | 0.3 MB | BSD-3-Clause | pub.dev |
| `maplibre_gl_web`, not in an app of Android | 0.28.1 | `4273d83e2bfc9b9643df04677d774255a396476c8c713f15405038cc4be69e6d` | 1.1 MB | BSD-3-Clause | pub.dev |
| `image`, which the web part names | 4.14.0 | `c67d4eaad33702d3f0a9fb4becd90bc770ef2b9ffd10410a73335d8ce00b0b05` | 3.3 MB | MIT | pub.dev |
| `archive`, the same | 4.8.0 | `57670d6054bd89d25a1ad52c56ffb8e126e2bef28302e0d36c9a1368a7e74cce` | 2.0 MB | MIT | pub.dev |
| `posix`, the same | 6.5.4 | `613646d076944f3acc125830af935b48d4b8a57a388691547bbfd25b434f4d63` | 2.4 MB | MIT | pub.dev |
| MapLibre Native, `android-sdk-opengl` | 13.7.1 | `4a6762e878ae8f392a27d89138c19196a519121d1449f824e542058147a8a072` | 15.9 MB | BSD-2-Clause | Maven Central, through Gradle |
| `maplibre-android-gestures` | 0.0.4 | `44ff4fc2dd8bfbcf54a06f219e7ab40a2062eb6b4a10dcbf1f4e02b4a30c61af` | 43 KB | BSD-2-Clause | The same. `geojson` and `turf` 6.0.1 come too, under Apache-2.0 |
| `maplibre-gl.mjs` | 6.23.1 | `f99eb3be858d8282bb7d02c7b5523e733b5a1dbd2ed9fcd80ca0439d9ee2b2f5` | 1,040,808 bytes | BSD-3-Clause | registry.npmjs.org |
| `maplibre-gl-worker.mjs` | 6.23.1 | `e3fcb6ebf12f6192267019387b9d430c84303a78102e8270340f5366099dbd57` | 506,836 bytes | BSD-3-Clause | The same |
| `maplibre-gl.css` | 6.23.1 | `f93fe18e5d97ae0253cd2466781e5fb0f44504f89506b8d7a6eb5913c10a5f08` | 71,325 bytes | BSD-3-Clause | The same |
| `LICENSE.txt` of it | 6.23.1 | `ee5fc05a0677eaf69601d2c7db0d9ecd6cc27c3abc1d0733bc9ed34707cf8ef2` | 5,984 bytes | | The same |

For the packages of Dart the hash is the one of `pubspec.lock`, and the size the one on this computer. The package of npm equals the SHA-512 that the registry publishes. The scan for secrets needed no exception.

## 6. Choices of PLAN-12 section 7, and the first try

| Choice | Taken |
| --- | --- |
| 1, 2 | D-209 the versions of section 5. D-210 `Maps:MapService`, `Maps:FirstView`, `AppMap`, `GeoPoint` |
| 3, 4 | D-211 one file imports the library. D-212 `MapLibrary`, `DrawnMap`, `MapListener`; a screen holds `TaxiMap` |
| 5, 6, 7 | D-213 pictures of 32 points, the whole set in one step. D-214 a line of 6 points on an edge of 10. D-215 zoom 5 to 19, margin 48 |
| 8, 9, 10 | D-216 15 seconds. D-217 one part and one screen. D-218 the log of the library is off, at most 50 MB on the phone |
| 11, 12 | D-222 and D-223 `/admin/files/…`, a year in the browser, `[ShowsMap]`. D-224 `data-` attributes and one module |
| 13, 14 | D-226 a counting proxy, and the kernel of Android. D-227 the protocol for tools of the browser, without a driver |

Beside them: D-219 no position of the phone, D-220 permissions and Google Play services, D-221 the order of the names, D-225 the two pages.

**Where this plan left PLAN-12 section 3, and why:**

- **After an exchange the second map that is opened draws the other build, and not the first one.** The library first draws the style that the phone kept. The build before the live one is still served, so nobody sees a hole. The remedy is one header of the proxy, see PLAN-13 in section 11.
- The files of the library carry the wider content policy too, and not only the page. A worker follows the policy of its own file.
- The trial page asks for `perm.catalog.place.manage`, because its controller does not exist outside `Development` and so cannot stand in a list of `PanelRules`.
- P-11 to P-13 were built together. Their commits divide the files, and only the third one is whole.

**What the libraries really did.** The facts of PLAN-12 section 2 were right except for these:

- The package brings five permissions and not only those of the location. Without `ACCESS_NETWORK_STATE` the library ends the app.
- MapLibre GL JS needs neither `worker-src` nor `blob:` in the content policy. `script-src 'self'`, `connect-src` and `img-src data:` are enough.
- An emulator that draws by software shows areas and roads, but no name. With `-gpu host` it shows everything.
- A style that does not arrive says nothing to the app. The library writes the number of a tile that failed into the log of the phone, until its log is switched off.

## 7. The trial on a device

**Device:** the emulator `Medium_Phone` of the owner, Android 17, read-only, without a window. `python tools/map_trial.py` passed for both apps. The agent looked at all 18 pictures in `build/map_trial`; no person has looked at them yet.

| Pictures of each app | Seen |
| --- | --- |
| `ar-first`, `en-first` | Damascus with its districts. The Arabic names joined, from right to left. The tip of the pin in the middle, the credit whole |
| `ar-street`, `en-street` | The Umayyad square. The names follow the bent streets |
| `ar-route`, `en-route` | The line above the roads and below the names, both markers at its ends, 2.0 km and 5 minutes |
| `en-not-shown`, `en-again`, `en-exchanged` | The words with "Try again", then the map again, then the map of the other build |

| Number | Rider | Driver |
| --- | --- | --- |
| Time until the map is shown, first and once more | 2.7 s, 1.6 s | 2.5 s, 5.8 s |
| Style, description | 3 requests, 8,415 bytes; 3, 1,363 | The same |
| Tiles | 61 requests, 1,045,987 bytes | 59 requests, 1,045,987 bytes |
| Glyphs | 17 requests, 193,017 bytes | The same |
| All bytes of the app, and those that left the device by another way | 1,844,512, and 0 | 1,840,932, and 0 |
| Lines of the log with a place of the map | 0 of 39,793 | 0 of 34,497 |

- Nobody has found why the driver app once needed 5.8 seconds with a kept map. It is one measurement.
- Android itself asks for the name of a host, and does not count that for the app.
- With the map service stopped the screen said so, and showed the map after the start.

## 8. The trial in a browser

**Browser:** Chrome 159.0.8154.113 of this computer, without a window, with a profile of its own that is gone. `python tools/browser_trial.py` passed in 66 seconds. The agent looked at all ten pictures in `build/browser_trial`: `/admin/map` and the trial page in both languages, the pick, the page after the form, and the words without scripts and without WebGL 2.

- 218 requests: 57 to this server, 134 to the map service (9 styles, 9 descriptions, 89 tiles, 27 glyphs), 18 pictures inside the style sheet, and 9 that the security program of this computer adds to every page of a browser. The server sends neither that script nor its address.
- No breach of the content policy. Seen the other way round: without `img-src data:` the trial fails.
- The pick filled both fields with six decimals, and the form brought the same place to the server.
- The first pictures showed three mistakes of the page, now corrected: the first sign of the credit stood at its end in Arabic, the words of the markers had another font, and the card touched the edge of the window.

**N-15.** The two lists prove it for both apps on an emulator and for the panel. Open are a real phone, iOS, and the public pages: the first one with a map (F-29) repeats the list.

## 9. Permissions and sizes

| | Rider | Driver |
| --- | --- | --- |
| Added | `ACCESS_NETWORK_STATE` | `ACCESS_NETWORK_STATE` |
| Brought by the package and removed | `ACCESS_WIFI_STATE`, both of the location | `ACCESS_WIFI_STATE` |
| Debug APK before | 208,149,641 bytes | 209,672,693 bytes |
| Debug APK after | 247,588,086 bytes | 249,116,747 bytes |

The debug APK holds three processors, 30.5 of the 39.4 MB more are the library for them. A phone needs one, between 8 and 11 MB. The oldest Android is 26.

## 10. What is not proven, and what is on the computer now

- No real phone has drawn the map (`Q-99`), and nothing is built for iOS (`Q-14`, `Q-100`). The times are those of a fast computer.
- `Q-93` is open: the map shows the border as the style of PLAN-10 draws it.

| What is new here | Size | How it goes |
| --- | --- | --- |
| The packages in the stores of Dart and Gradle | 29 MB | `flutter pub cache clean` and deleting `.gradle/caches`. Both also remove what other projects use |
| Pictures in `build/map_trial`, `build/browser_trial`, `build/pictures` and `build/device_trial` | 30 MB | Delete these folders |
| Both apps in `apps/*/build` | | `flutter clean` in each app |

The emulator, the browser and the three map services are stopped, the profile and the scratch folders are gone, and nothing was installed. The map builds in `maps/out` are those of PLAN-11.

## 11. What later plans must know

- **PLAN-13:** `Maps__MapService` has to be the address that the styles carry: `maps.py use <build> https://…`. `Maps__FirstView` is the first view (`Q-98`). For a cable: `adb reverse` for 5135 and 3200. The proxy must not join the address of a client with the tiles that it asked in its log, and keeps `Access-Control-Allow-Origin` for `/admin/map`. With exactly `Cache-Control: must-revalidate` on the two styles, each opening drew the live build, 4 of 4. `no-cache` and `max-age=0, must-revalidate` did not do it.
- **The next plan that adds tests to the server:** divide the job `server` first, see section 4.
- **PLAN-14:** `PanelMap.Pick` fills two fields, `Markers` take a kind, a place and a text. A page with a drawing needs an ability of its own in `map.mjs`, and no new word in the content policy.
- **PLAN-23, PLAN-27:** `TaxiMap` as in guide section 7. A position of the phone on the map changes a rule of PLAN-09 and the permissions.
- **PLAN-29:** `line` and `canTurn` are there. A map that follows a direction needs one more value in `MapCamera`.
- **PLAN-31:** `[ShowsMap]`, the rules of a script in the guide, and `connect-src 'self'` for the realtime channel, with a decision.
- **PLAN-41:** the two content policies are in `PanelHeadersMiddleware`. The guide says how the library gets a new version.
- **PLAN-44:** give each phone the part of its processor alone, and measure N-38 on a real one.
- **PLAN-45:** the licences of section 5. Flutter puts those of its packages into the app, but nothing puts in the one of MapLibre Native, and BSD asks for it.

| Ready | Questions that come before it |
| --- | --- |
| PLAN-13 | `Q-73`, `Q-74`, `Q-83`, `Q-86`, and from this plan `Q-98` and `Q-99` |
| PLAN-14 | `Q-12`, `Q-29`, `Q-37`, all for the company |

## 12. Timing

- 2026-12-24, Damascus time: start 18:50, request opened 20:49, its first checks green 20:59, those of run B 21:12.
- Waiting for the device: about 12 minutes for the two full trials, with other work beside them. Waiting for the owner: none.
- CI minutes until this commit: 32.1 in two runs, or 38 when every job is rounded up to a minute. The run of this commit and the one on `main` with `apk` come after it.
