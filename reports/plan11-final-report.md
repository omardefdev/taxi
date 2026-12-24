# PLAN-11 — Final report

## 1. Summary

1. The server knows routes, travel times and addresses now. OSRM and Photon give them from public map data, on servers of the company, and only the server asks them.
2. A map build has three parts, tiles, routes and search. One command makes all three in three minutes, and one command exchanges them together.
3. A signed-in rider or driver has three new paths, and the other modules have one interface. When a service is down, the search still gives the places of the company, and a route says that it is not available for now.
4. The company can add places of its own by three commands. Its Arabic names are found in every usual spelling, also with one wrong letter.
5. Nobody has measured the search and the times with real addresses and trips of the company (N-12, N-13). The tool is ready for its two lists.

## 2. What exists

| What | Content |
| --- | --- |
| `tools/maps.py` | New: `routes`, `search`, `cases`, `measure`. `fetch`, `build`, `use`, `list`, `start`, `stop`, `ask` and `trial` work on all three parts. New files: `map_services.py`, `map_cases.py` |
| `maps/` | `compose.yaml` with the services `routes` (3202) and `search` (3203), `search.json`, `import.sh`, `search-cases.csv` with 74 searches, `route-cases.csv` with 15 trips |
| `Taxi.Shared/Maps` | `IRoutes`, `RouteLine`, `IPlaces`, `PlaceName`. No package was added |
| `Taxi.Modules.Catalog` | The calls to both services with their limit and their pause, the table `catalog.places`, the comparison of names, the search, the name of a point, the three paths, two settings, two codes |
| `Taxi.Host` | `add-places`, `list-places`, `remove-place`, and the two addresses in the configuration |
| Paths | `GET /maps/search`, `GET /maps/reverse`, `GET /maps/route`, with their methods in the Dart client |
| `tools/live_trial.py maps` | A rider asks both lists through a real server, with the times, and with each service stopped once |
| Tests of the server | 63 new ones: calls 7, addresses 3, routes 8, table 5, commands 6, memory 2, search 14, paths 7, names 7, lines 4. In total 988 cases, under `ar-SA` and `en-US` |
| Tests of the tool | 26 new ones, 104 in total. No container, no download |
| Documents | Guide sections 7, 8 and 10, 3 words, conventions sections 1, 13 and 17, F-03, limits of 2 settings, N-12 and N-13, 25 decisions (D-184 to D-208), 4 questions (Q-94 to Q-97) |

## 3. Acceptance criteria of PLAN-11

| ID | Result | Evidence |
| --- | --- | --- |
| AC-11-a | Pass | Progress log, P-0 |
| AC-11-b | Pass | `c793b5e`, and the diff of the two files against it is empty |
| AC-11-c | Pass | Progress log, P-2 |
| AC-11-d | Pass | `test_map_sources.py`. A second `fetch` fetched nothing |
| AC-11-e | Pass | The record of `syria-2026-12-22`. Another file under the name of the extract was refused |
| AC-11-f | Pass | The record. Section 7 has the measure with and without the filter |
| AC-11-g | Pass | Section 8. A place that does not exist and a bound of 5 km for 6.7 km each stopped a build |
| AC-11-h | Pass | `maps.py ask`: the data of both services, 100 requests with planted values, a folder that nobody can write |
| AC-11-i | Pass | Section 9, `test_maps.py` |
| AC-11-j | Pass | `maps.py check`. Seen to fail with route data, with the program, and with each pin |
| AC-11-k | Pass | `MapAddressTests` |
| AC-11-l | Pass | `MapServiceTests`, under both cultures |
| AC-11-m | Pass | `RouteTests`, `RouteLineTests` |
| AC-11-n | Pass | `PlaceTableTests`, `PlaceCommandTests`, `db/catalog.sql` |
| AC-11-o | Pass | `PlaceTextTests`, `PlaceMemoryTests` |
| AC-11-p | Pass | `PlaceSearchTests` |
| AC-11-q | Pass | `MapPathTests`, `DescriptionTests`, `test_client.py`, `api_base_test.dart` |
| AC-11-r | Pass | `MapPathTests` and `MapServiceTests`, with the log at its finest level |
| AC-11-s | Pass | `SettingTests`, `MapPathTests`, job `spec` |
| AC-11-t | Pass | Section 10 |
| AC-11-u | Pass | Sections 7 and 10, guide section 10 |
| AC-11-v | Pass | Section 5 |
| AC-11-w | Pass | 24 of 24. The tests of ARCH and APP are unchanged |
| AC-11-x | Pass once merged | The run on `main` and the state of the tree are checked after this file is committed, and are in the answer to the owner |

Each new check was seen to fail once, in copies outside of the repository: 67 changes of the server, 36 of the tool, 3 of the trial. This found two checks of the tool without a test, and two tests of the server that a mistake would have held for ever. All four are repaired.

## 4. Pipeline

Request: <https://github.com/omardefdev/taxi/pull/13>. Run of the commit `f3ac9db`: <https://github.com/omardefdev/taxi/actions/runs/51606301872>.

| Job | State | Time in CI | Here |
| --- | --- | --- | --- |
| `spec`, `secrets` | Green | 0:06 each | 1 s |
| `server` | Green | 8:57, below the 12 minutes of the prompt | 147 s |
| `apps` | Green | 4:00 | 58 s |
| `apk` | Runs on `main` after the merge | | 124 s, with other work beside it |

The first full run here failed in three old tests: Windows had no free port left for a connection to the database. The tests open fewer connections now, and nothing else changed for it.

This report is a commit of its own. Its run, the merge and the run on `main` come after it.

## 5. Images, program and sources

| What | Version or day | Digest or hash | Size | Licence |
| --- | --- | --- | --- | --- |
| `ghcr.io/project-osrm/osrm-backend` | v26.11.0-debian | `sha256:e1929ae2818226284d7ef007329098a30851c11528ab3712bc9c8d68da78278b` | 391 MB | BSD-2-Clause |
| `eclipse-temurin` | 21-jre-noble | `sha256:24993b031606539deb2743c4623a63285995177fcabbf8f99378a241dddab5f7` | 407 MB | GPL-2.0 with the Classpath Exception |
| `photon-1.3.0.jar`, from its release at GitHub | 1.3.0, 2026-08-07 | SHA-256 `a89707c0045e4807b2a1180e132e68e108d998709f48b6c94b98a6e281f571a5` | 98 MB | Apache-2.0 |
| `photon-dump-syria-release-261220.jsonl.zst`, from `download1.graphhopper.com` | 2026-12-19 | MD5 `6ab7e467b846600ca5f31b31a14cbdb7` | 6.4 MB | ODbL 1.0 |
| Extract of Syria, Geofabrik, as in PLAN-10 | 2026-12-22 | MD5 `ba3e27759f100fefbfb8f7ec0b440882` | 85 MB | ODbL 1.0 |

The images and the sources of the tiles are those of the report of PLAN-10, section 5.

## 6. Choices of PLAN-11 section 7, and the first try

| Choice | Taken |
| --- | --- |
| 1, 2 | D-185 the versions and pins. D-186 the published file for Syria alone, read by Python 3.14 or later |
| 3, 6 | D-184 three folders with a record each. D-189 one archive, unpacked into the memory of the container |
| 4, 5 | D-190 four new commands, and eight that grew. D-187 the car profile unchanged, with MLD. D-188 the Arabic filter is used |
| 7, 8 | D-191 two services with no rights and no line for a request. D-192 ready means: answers, and has the data of its build |
| 9, 10 | D-196 `Maps:RouteService`, `Maps:SearchService`. D-197 `IRoutes` with its three answers. D-195 code of our own on the clock of the server, about 60 lines |
| 11 | D-199 the table with at most 2,000 places. D-200 a CSV file with four values in a line |
| 12 | D-201 a copy in the memory for 30 seconds. D-202 the form of a text and four ranks |
| 13, 14 | D-203 the kinds of places, zoom 12 and a scale of 0.4. D-204 street, quarter, town, governorate. D-194 the two lists and their floors |
| 15, 16 | D-207 answers recorded from the real services. D-208 the trial `maps` and `maps.py measure` |

Beside them: D-193 the exchange with its pause, D-198 the line, D-205 the answer that is not complete, D-206 where the header of a feature and this plan differ.

**Where this plan left PLAN-11 section 3, or read it in its own way:**

- A result of the map is left out only when the place of the table stands in the same answer. Otherwise the place would be missing altogether.
- The description also has the governorate, because two villages of one name look the same without it.
- When the table alone fills an answer, the map is not asked. During the pause after five failures the log gets no more lines.
- The schema `catalog` has a second table, `outbox_events`. It is the one of the base through which every module sends its audit entries.
- P-3 to P-7 are one commit, and so are P-9 and P-10. Their parts test each other.

**What the tools really did in the first try:**

- **One fact of PLAN-11 section 2 was wrong for the release:** Photon 1.3.0 has no option for token filters. A template of OpenSearch does the same with the unchanged program.
- The newest OSRM was v26.11.0 and not v26.10.0. Without its switch it writes every coordinate into its log.
- A file for Syria alone exists. The import of Photon ends with 0 also when it failed, so the tool reads its output.
- Each service says which data it has: OSRM with every answer, Photon at `/status`.

## 7. The two parts of the first build, `syria-2026-12-22`

| What | Routes | Search |
| --- | --- | --- |
| Day of the data | 2026-12-22, 21:21 UTC | 2026-12-19, 23:59 UTC |
| Time | 59 s: 33.8, 10.2 and 15.4 for the three steps | 42 s, 45,766 places |
| Most memory | 1,941 MB | 1,576 MB |
| Size | 496.9 MB | 20.2 MB |

The filter for Arabic spellings, measured with the list of the repository:

| Kind | Without | With |
| --- | --- | --- |
| Whole name | 23 of 23 | 23 of 23 |
| First letters | 10 of 10 | 10 of 10 |
| One wrong letter | 9 of 10 | 9 of 10 |
| Another spelling | 9 of 21 | **17 of 21** |
| English name | 10 of 10 | 10 of 10 |

## 8. The two lists

- **Searches:** the table above, column "With". The four spellings that miss are names without ال. The cases of the first letters needed 2, 3, 2, 2, 6, 2, 2, 2, 2 and 2 letters.
- **Trips:** 15 of 15 are inside their bounds, 10 inside a city with 35 to 56 km/h, 5 between two cities with 76 to 87 km/h. The times know no traffic.

## 9. The exchange

There and back between `syria-2026-12-22` and `syria-2026-12-21`, under 53,365 requests for styles, descriptions, tiles and glyphs: **0 failed**. The route service was away for 5.1 and 5.2 seconds, the search service for 15.7 and 15.1. `maps.py build` then made `syria-2026-12-22-2` with all three parts in 178 seconds, and removed the parts of `syria-2026-12-21`.

## 10. The trial through the server, and the measures

`python tools/live_trial.py maps`, 98 seconds. The shares of both lists were those of section 8. A place of the company was found with its address.

| Stopped | What the rider got |
| --- | --- |
| The search service | The place of the company with `complete` false. The name of a point: nothing, with `complete` false. A route as always |
| The route service | `common.temporarily_unavailable` for a route. The search as always |

After each start everything answered again. No planted text and no planted place was in the log of the app, of the server or of one of the two services.

| 1,000 requests, middle time and the time of 95 of 100 | The service itself | Through the server |
| --- | --- | --- |
| Search | 10.8 ms, 41.9 ms | 10.8 ms, 22.9 ms |
| Address of a point | 5.5 ms, 32.3 ms | 6.3 ms, 11.1 ms |
| Route | 4.5 ms, 30.6 ms | 5.5 ms, 10.1 ms |
| Travel times from 100 places | 14.4 ms, 41.5 ms | No path |

The first column has a new connection for each request, and the server keeps its own. Memory: routes 448 MB at rest and 552 MB after the requests, search 444 MB and 768 MB.

## 11. What is not proven

- **N-12 and N-13.** The lists of this plan hold places that the map knows, and no real times. The company must give 100 addresses that people use, and 50 trips with their real times (`Q-94`). `maps.py cases <file>` runs both.
- F-03/AC-1, a place after 2 letters, cannot hold for every place. `Q-95` proposes another measure.
- No phone has used the three paths yet. The trial runs the code of the apps on this computer.

## 12. What is on the computer now

| What | Size | Where | How it goes |
| --- | --- | --- | --- |
| Two new images | 0.8 GB | Docker | `docker image rm` with the names of section 5 |
| The program and the search data | 105 MB | `maps/out/sources` | Delete the files. `fetch` gets them again |
| Builds `syria-2026-12-22` (live) and `syria-2026-12-22-2` | 1.27 GB | `maps/out/tiles`, `routes`, `search` | Delete `maps/out`. This also removes the sources of PLAN-10, 1 GB |

The services are stopped. Nothing was installed outside of Docker, and the containers and the folder of the first try are gone.

## 13. What later plans must know

- **PLAN-12:** `GET /maps/route` gives `line`, an encoded polyline with **six** decimals. With five the places are ten times too large.
- **PLAN-13:** neither service needs a port that others reach. They need the files of the live build in `routes` and `search`, the program, and 1.4 GB of memory together. The server needs `Maps__RouteService` and `Maps__SearchService`, or it does not start. The query of `/maps/` must stay out of the log of the proxy. `maps.py cases` is there for gate G0.
- **PLAN-14:** the page S-A-14 calls `IPlaces`, with the permission `perm.catalog.place.manage` and the version of the row.
- **PLAN-15, PLAN-18:** `IRoutes` answers found, no road, or not available, and never throws for a service. A route has 2 to 5 places, travel times up to 100 places of departure. A route is one question of at most 3 seconds.
- **PLAN-21:** the matching of a trace joins `RouteService` in `Catalog`, behind `IRoutes`. OSRM has it as `match`.
- **PLAN-23:** show `items` also when `complete` is false. The app gets `cfg.maps.search_min_chars`.
- **PLAN-29:** a route has no turns and no names of streets yet. OSRM gives them with `steps`.
- **PLAN-42:** `fetch newest`, `build`, `use` once in a month. Plan the pause (`Q-96`) and the source of the search data (`Q-97`).
- **PLAN-44:** the lists of the company, and then the speeds. Only `osrm-customize` must run again for them.

**Readiness.** From the side of this plan all three can start.

| Plan | Questions that come before it |
| --- | --- |
| PLAN-12 | `Q-93`, the border and the Golan on the map |
| PLAN-13 | `Q-73`, `Q-74`, `Q-83` and `Q-86`: the limits of the network, the codes and the app in the test environment |
| PLAN-15 | `Q-05` and `Q-06`: the currency with its rounding, and prices by zone or time of day. The company decides both |

## 14. Timing

- 2026-12-24, Damascus time: start 12:09, request opened 17:37, its first checks green 17:46. Two breaks lie in between: 12:17 to 13:22, and 15:33 to 17:27, when the computer slept.
- Waiting for downloads: about 7 minutes. Waiting for the owner: none.
- CI minutes until this commit: 13.2 in one run, or 15 when every job is rounded up to a minute.
