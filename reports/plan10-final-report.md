# PLAN-10 — Final report

## 1. Summary

1. The company has its own map of Syria: vector tiles up to zoom 14 from public data, an Arabic and an English style, and one service that gives both together with the letters.
2. One tool, `tools/maps.py`, downloads, builds, checks, serves, draws and exchanges. A build takes 37 seconds and makes a file of 118 MB.
3. Arabic names are joined and run from right to left, in the pictures and in a browser. An exchange of the build and the way back failed none of 17,448 requests.
4. The extract leaves out the Golan and holds only the border line that Israel claims there. The style does not draw that line, and `Q-93` asks the company what the map shall show.
5. No app and no page has a map yet, and no phone has drawn this one. PLAN-12 brings both.

## 2. What exists

| What | Content |
| --- | --- |
| `maps/` | `area.json`, `sources.json`, `style.json` (38 layers), `layers.json` (16 layers of the tiles), `martin.yaml`, `drawer.yaml`, `compose.yaml` with three images pinned by digest |
| `tools/maps.py` | `fetch`, `build`, `use`, `list`, `start`, `stop`, `ask`, `pictures`, `trial`, `inspect`, `layers`, `check`. Its parts: `map_sources.py`, `map_tiles.py`, `map_fonts.py`, `map_style.py` |
| Styles | `taxi-ar` and `taxi-en`, written from one source. Areas, lines and text, no sprite |
| Checks in the pipeline | `maps.py check` in the stage `apps`: letters, both styles, no output in git, pinned images, the same credit in the apps |
| Checks of a build | Zooms, credit, layers and fields, names of streets, the report of the letters |
| Tests of the tool | 48: sources 9, letters 6, reader of tiles 5, style 14, tool 14. No container, no download, 4 s |
| `taxi_maps` | The credit line with its test |
| Documents | Guide section 10, 4 words, conventions section 16, 18 decisions (D-166 to D-183), 4 questions (Q-90 to Q-93) |

## 3. Acceptance criteria of PLAN-10

| ID | Result | Evidence |
| --- | --- | --- |
| AC-10-a | Pass | Progress log, P-0 |
| AC-10-b | Pass | `9c115b9`, and the diff of the two files against it is empty |
| AC-10-c | Pass | Progress log, P-2 |
| AC-10-d | Pass | `test_map_sources.py`. 25 files fetched, a second run fetched none |
| AC-10-e | Pass | The record of `syria-2026-12-22`. The container of the build has no network |
| AC-10-f | Pass | Section 7. The very first run was refused for its unknown layers, and a test does the same with one more layer |
| AC-10-g | Pass | 298 letters, forms and signs in both fonts. Seen to fail with a letter that the fonts lack |
| AC-10-h | Pass | `test_map_style.py`, and 9 violations of the style in scratch copies, each with its own message |
| AC-10-i | Pass | `maps.py ask`. The database started in a trial without the service |
| AC-10-j | Pass | 26 pictures, all looked at. Section 8. One limit: a shadda stands beside its letter |
| AC-10-k | Pass | Section 9, and `test_maps.py` for the rule of the two builds |
| AC-10-l | Pass | Stage `apps`, job `spec` |
| AC-10-m | Pass | `maps.py check`. Seen to fail with tiles, an extract, a source, a style, a picture and a third font |
| AC-10-n | Pass | Stage `apps` here on Windows, job `apps` on Linux |
| AC-10-o | Pass | Section 5 |
| AC-10-p | Pass | 24 of 24 |
| AC-10-q | Pass | Section 4 |
| AC-10-r | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

## 4. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/12>. Run of the commit `e5a9910`: <https://github.com/omardefdev/taxi/actions/runs/51443867839>.

| Job | State | Time in CI | Here |
| --- | --- | --- | --- |
| `spec` | Green | 0:06 | 0 s |
| `server` | Green | 8:23, below the 12 minutes of the prompt | 129 s |
| `apps`, with the checks of the maps on Linux | Green | 2:57 | 42 s |
| `secrets` | Green | 0:06 | |
| `apk` | Runs on `main` after the merge | | 45 s |

This report is a commit of its own. Its run, the merge and the run on `main` come after it.

## 5. Images and sources

| What | Version or date | Digest or MD5 | Size | Licence |
| --- | --- | --- | --- | --- |
| `ghcr.io/onthegomap/planetiler` | 0.11.2 | `sha256:8700aa6806247a3272fca820f99559ff3ec8b313bb54192edad9565c9880b3cc` | 768 MB | Apache-2.0 |
| `ghcr.io/maplibre/martin` | 2.1.0 | `sha256:9c65d7f9cff64805d9cc0a1e7d36ce37e5ed525949d1c9a1ea19f8dcbc7d1493` | 126 MB | Apache-2.0 |
| `ghcr.io/maplibre/martin` | 2.1.0-full, for the pictures | `sha256:c10e14dee70550248544e5624d53d1c56b539fd909ee9eea0301cdcbaa2f3d36` | 472 MB | Apache-2.0 |
| Extract of Syria, Geofabrik | 2026-12-22 | `ba3e27759f100fefbfb8f7ec0b440882` | 85 MB | ODbL 1.0 |
| Extract of Syria, for the exchange | 2026-12-21 | `da01dd1bfa9576b1482d39785b6e65ee` | 85 MB | ODbL 1.0 |
| Sea, osmdata, from `planetiler.onthegomap.com` | 2026-12-16 | `1610a625daa26708d58198fa4cc434e4` | 792 MB | ODbL 1.0 |
| Middle lines of lakes, from the same host | 2026-11-11 | `b1f28f2917a54399c3355e2450f3bc88` | 68 MB | ODbL 1.0 |
| Natural Earth, 22 files from `naciscdn.org` | Fetched 2026-12-24 | One each, in the record of the build | 40 MB | Public domain |
| Schema OpenMapTiles, inside Planetiler | With 0.11.2 | With the image | | CC-BY 4.0, its code BSD |
| IBM Plex Sans Arabic | The files of the apps | Unchanged | | OFL 1.1 |

## 6. Choices of PLAN-10 section 7, and the first try

| Choice | Taken |
| --- | --- |
| 1, 2, 3 | D-168 the versions, D-169 the folder and `maps/out/`, D-170 the commands |
| 4, 5 | D-171 and D-172 the download, the options and the name of a build. D-173 the record |
| 6, 7 | D-175 one source with `$` names. D-176 and D-177 the look, and what it leaves out |
| 8, 9 | D-178 `IBM Plex Sans Arabic Regular` and `… SemiBold`. D-179 the forms from the data of Unicode |
| 10, 11 | D-180 a compose file of its own on port 3200. D-181 13 views, drawn by Martin with its renderer |
| 12, 13 | D-182 six clients without a pause for 15 s. D-183 the stage `apps` |

**PLAN-10 section 3 was kept.** One line of BUILD-PLAN section 9 names OpenStreetMap alone as the credit. The prompt and PLAN-10 come first, so the longer line is used, and BUILD-PLAN stays as it is.

What the tools really did in the first try:

- Planetiler keeps a file that it fetched in part with the size of the whole one. So the tool fetches whole files itself, and the build has no network.
- Martin publishes the fonts under the two names above. A changed style is served at once, a new file of tiles within half a second. On Windows this holds only when a container moves the file, so the tool does that.
- Styles, descriptions and glyphs come with brotli, tiles with gzip. Every answer has an `ETag`. Only a tile has a `cache-control`, and it asks for a new check each time.
- By default Martin shows its catalog, its metrics and an OGC interface to everybody, and its web page to the same computer.

## 7. The first build

| What | Value |
| --- | --- |
| Data | 2026-12-22, 21:21 UTC |
| Time, size | 37 s, and 5 s for the checks. 117.6 MB, 58,958 tiles |
| Tiles of the zooms 0 to 14 | 1, 1, 1, 1, 1, 1, 4, 12, 28, 92, 294, 1,042, 3,629, 12,240, 41,611 |
| 8,035 names of places | 88.0 % have an Arabic name, 95.8 % are shown in Arabic letters, 93.2 % have an English name |
| 3,122 names of streets | 50.1 % have an Arabic name, 92.7 % are shown in Arabic letters, 52.1 % have an English name |
| Busiest tile | 14/9843/6571 in Damascus: 494 roads, 153 names of streets |
| Letters that the font lacks | 88, in 45,439 names: ş in 58 names, ā 53, ī 51, ğ 38, ū 26, Hebrew letters in at most 11 each, then Cyrillic, Syriac, Chinese. The only Arabic one is the alef wasla, in 2 names |

The names count what the whole file shows, also just behind the border.

## 8. The pictures

Arabic letters are joined, from right to left, with both kinds of digits, and no box is empty. The service warned of nothing. Repaired:

- The line at the Golan stood there as the border of the country. It is no longer drawn.
- Military areas had a colour, and military airports a name. Both are gone. An airport has a name when it has a flight code.
- The name of the airport of Damascus lost its place to a town in English, and Deir ez-Zor counted as military. The check of the rows had passed, and only the picture showed it.
- Names of small parks hid streets. Suburbs looked as large as Damascus. Most governorates had no name at zoom 7.

What stays: a shadda or a vowel mark gets a place of its own beside its letter, in 177 of 45,439 names. The style cannot change it. Outside of the extract the map is empty, so the sea ends at a straight edge.

## 9. The exchange

`syria-2026-12-21` stood beside `syria-2026-12-22`. The exchange and the way back took 15 seconds, under 17,448 requests with the final styles (2,772 styles, 2,772 descriptions, 2,772 glyphs, 9,132 tiles). None failed. An earlier run had 17,402, also without a failure.

## 10. What is on the computer now

| What | Size | Where | How it goes |
| --- | --- | --- | --- |
| Three images | 1.37 GB | Docker | `docker image rm` |
| Sources | 1.07 GB | `maps/out/sources` | Delete the folder. The next build downloads it again |
| Two builds, two styles | 235 MB | `maps/out/tiles`, `maps/out/styles` | The same |
| 26 pictures | 4 MB | `maps/out/pictures` | The same |

The service is stopped. The containers and the folder of the first try are gone.

## 11. What later plans must know

- **PLAN-11:** the extract of a build lies in `maps/out/sources/syria-<yymmdd>.osm.pbf`, and the record of the build names it with its MD5. Take the identifier `syria-<day>` for the data of routes and search, so that all three change together.
- **PLAN-12:** the address is `<map service>/style/taxi-ar`. For an emulator and a phone run `adb reverse tcp:3200 tcp:3200`, and it is `http://localhost:3200/style/taxi-ar`. No phone has tried whole addresses yet. In a browser MapLibre GL JS 6.20 joined Arabic without a plugin. `mapCredit` holds the credit line. The style names no view with which a map opens.
- **PLAN-13:** a client needs `/style/`, `/font/`, `/<build>` and `/<build>/{z}/{x}/{y}`. Close `/catalog`, `/_/metrics`, `/ogc` and the web page, which only the compose file of a developer opens. Every origin may read an answer. The server needs `tiles`, `styles`, `martin.yaml` and the two fonts, and no restart for an exchange.
- **PLAN-42:** each month `fetch newest`, `build`, `pictures`, `use`. A new build removes the one before the live one. The service took 45 to 85 MB of memory, a build 2.7 GB. Disk: 1 GB of sources, two builds of 118 MB, two images of 0.9 GB. The tool has built and served only on Windows, and on Linux CI runs its tests and `check`. The container alone, run as an ordinary user as the tool does it on Linux, made the same 58,958 tiles again.
- **PLAN-45:** the credit line, and the table of the sources in section 5.

## 12. Readiness

| Plan | Ready | Questions before it |
| --- | --- | --- |
| PLAN-11 | Yes. The extract and its identifier are there | Q-01 |
| PLAN-12 | Yes. Styles, service and credit line are there | Q-93, the border and the Golan |
| PLAN-13 | Yes. The paths, the files and the needs are known | Q-73, Q-74, Q-83, Q-86 |

## 13. Timing

- Start 2026-12-23 23:51, first build 2026-12-24 00:15, request opened 00:36, its first checks green 00:45, Damascus time.
- Waiting for downloads: about 6 minutes for the sources, most of it for the file of the sea.
- Waiting for the owner: none.
- CI minutes until this commit: 11.5 in one run, or 14 when every job is rounded up to a minute. The run of this commit and the one on `main` with `apk` come after it.
