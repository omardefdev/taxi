# PLAN-11 — Progress log

| | |
| --- | --- |
| Start | 2026-12-24 12:09, Damascus time |
| Branch | `plan-11-routes-search`, from `0365f22` |
| Input commit (AC-11-b) | `c793b5e` |

## Steps

| Step | State |
| --- | --- |
| P-0 | Done |
| P-1 | Done |
| P-2 | Done |
| P-3 to P-7 | Done, in one commit, because the lists check the parts and the parts need the services |
| P-8 | Done |
| P-9, P-10 | Done, in one commit, because the tests of a call ask through the routes |
| P-11 | Done |
| P-12 | Done |
| P-13 | Done |
| P-14 | Done |
| P-15 | Done |
| P-16 | Done |
| P-17 | The report is written. The merge and the run on `main` come after this commit |

## P-0 Preflight (AC-11-a)

- `main` equals `origin/main` at `0365f22`, the merge of PLAN-10. `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-11`, here or on the host.
- The run of `0365f22` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51447683274>. The job `server` took 8:25 there.
- Python 3.15.3, `gh` signed in, the pinned Flutter 3.50.3.
- Docker (Docker Desktop, Linux containers) runs. It keeps its data in `/var/lib/docker` of its own Linux machine, and may use 15.5 GiB of memory and 32 processors.
- The disk has 586 GB free.
- `maps.py list` shows both builds of PLAN-10, `syria-2026-12-22` as the live one, and both extracts are there. The map service was stopped.
- The three stages of `tools/ci.py all` passed before any change: `spec` 2 s, `server` 138 s, `apps` 144 s. They ran side by side, as three processes, so `apps` is slower than alone.
- About twenty containers of another project of the owner run on this computer. This plan leaves them alone, and uses none of their ports.

## P-1 Branch and input commit

- `c793b5e` holds the two input files, unmodified.

## P-2 First try of the two tools (AC-11-c)

| What | Version | Digest or hash | Size | Licence |
| --- | --- | --- | --- | --- |
| `ghcr.io/project-osrm/osrm-backend` | `v26.11.0-debian` | `sha256:e1929ae2818226284d7ef007329098a30851c11528ab3712bc9c8d68da78278b` | 391 MB | BSD-2-Clause |
| `eclipse-temurin` | `21-jre-noble`, Java 21.0.13.1 | `sha256:24993b031606539deb2743c4623a63285995177fcabbf8f99378a241dddab5f7` | 403 MB | GPL-2.0 with the Classpath Exception |
| `photon-1.3.0.jar` | 1.3.0 of 2026-08-07 | SHA-256 `a89707c0045e4807b2a1180e132e68e108d998709f48b6c94b98a6e281f571a5` | 98 MB | Apache-2.0 |

- The newest OSRM is v26.11.0 of 2026-11-01, not v26.10.0. Its tag in the registry ends with `-debian`. The run "osrm-backend CI" of that tag is red on its host, the build of the image is green, and the release is published as a stable one.
- The project of Photon still publishes no image.

### The file of the search data

- The host `download1.graphhopper.com` answered this computer. **A file for Syria alone exists:** `public/asia/syria/photon-dump-syria-release-261220.jsonl.zst`, 6,369,030 bytes, data of 2026-12-19 23:59 UTC, MD5 `6ab7e467b846600ca5f31b31a14cbdb7` in a file beside it. It is the smallest one that covers the country. `photon-dump-syria-1.0-latest.jsonl.zst` is the same file.
- The page of the folder lists the files of about four weeks, each with its day. An `ETag` there is no MD5.
- The file holds 45,906 places of the country, 178 MB unpacked: 25,655 houses and named places, 6,988 streets, 6,522 towns and villages, 2,475 quarters and hamlets. 23,167 have an Arabic name and 20,618 an English one.
- Python 3.15 reads it with `compression.zstd`. No new program is needed.

### OSRM, with the extract of the Maldives (3.7 MB, 2026-12-23)

| Step | Time with the start of the container | Memory |
| --- | --- | --- |
| `osrm-extract -p /opt/car.lua --data_version osmosis` | 3.5 s | 281 MB |
| `osrm-partition` | 1.5 s | 27 MB |
| `osrm-customize` | 1.7 s | 28 MB |

- `osrm-routed --list-inputs` names the files that the service needs. `osrm-routed --trial=yes` loads them all and ends with 0. With one cut file it ended with 2 and "Fingerprint did not match". `--trial` without a value takes the name of the data for its value.
- An error has the status 400 and a body with `code` and `message`:

| Question | Status | Body |
| --- | --- | --- |
| `route` between two islands with a bridge, `overview=full&geometries=polyline6` | 200 | `code` `Ok`, `routes[0]` with `distance`, `duration` and `geometry` |
| `route` to a place in the sea, radius 1,000 | 400 | `NoSegment` |
| `route` between two islands without a bridge | 400 | `NoRoute` |
| `route` with a wrong number | 400 | `InvalidQuery` |
| `route` from a place to itself | 200 | `Ok`, distance 0, a line of two equal places |
| `table` from 3 places to 1 | 200 | `Ok`, `durations` and `distances`, `null` in both for the island without a bridge |
| `table`, the arrival is farther than its radius | 400 | `NoSegment` for the whole table |
| `table`, a departure in the sea without a radius | 200 | `Ok`, with its time from the nearest road |

- An empty entry in `radiuses` means no limit. `skip_waypoints=true` leaves out what nobody reads.
- Every answer has `data_version`, the time of the map data from the extract. So a running service says which data it has.
- Its log: one line for each request, with the whole path and so with every coordinate. With `DISABLE_ACCESS_LOGGING` set, nothing.

### Photon, with the file of Syria

- `import -country-codes sy -languages ar,en` took 29 s with the start of Java, 14 s of them for 45,766 places, and 1.4 GB of memory. The data folder has 31 MB, its archive with gzip 20 MB.
- **`import` ends with 0 also when it failed.** Only the line "Database has been successfully set up" and the number of the places say that it is whole.
- The archive, unpacked into a `tmpfs` of a container that is read-only and has no rights, starts and answers after 11 s. `/status` gives `import_date`, the time of the data in the file.
- Memory of the service: 530 to 930 MB with 512 MB for Java.

| Question | Status | Body |
| --- | --- | --- |
| `/api` with a text | 200 | GeoJSON, `features` with `name`, `street`, `housenumber`, `locality`, `district`, `city`, `county`, `state`, `osm_key`, `osm_value`, `type` |
| A text with one wrong letter | 200 | The place is there: "مشتشفى المواساة", "Umayad Square" |
| A text that nothing has, or 6,000 letters | 200 | Empty `features` |
| `lang=fr` | 400 | "Language is not supported. Supported are: default, ar, en" |
| No text, an unknown kind of place, a wrong number | 400 | The name of the parameter |
| `/reverse` with `radius=0.1`, in kilometres | 200 | The nearest places first. Empty in the desert |
| `/status` | 200 | `status`, `import_date`, `version` |

- Its log, on the output and in the files of its data folder: no line for a request, and nothing of a text or a coordinate, also after the refused ones.
- **One fact of PLAN-11 section 2 is wrong for the release:** `import` of 1.3.0 has no option for token filters. The option `-normalization-filters` is only in the unreleased `master`, since September. Another way works with the unmodified release: OpenSearch takes a template for an index, and Photon keeps templates when it makes its index anew. A template that gives the name `german_normalization`, which Photon puts into every analysis, to the filter `arabic_normalization` reaches every name and every request. The client inside Photon cannot read that type by itself, so the template wraps it in a `multiplexer`. The import then took 53 s with its two more starts, and has the same 45,766 places. The words "أحمد إلى مستشفى مدرسة" and "احمد الي مستشفي مدرسه" have the same form there.
- So nothing of PLAN-11 section 3 is out of reach, and no stop was needed.

## P-3 Sources, pins, checks

- `maps/search.json` names the program with its version and SHA-256, the page of the search data, the country, the languages and the filter. `maps/compose.yaml` has the two images with their digests.
- `maps.py fetch` got the search data and the program. The program came in the third try: the host closed the connection twice, and the download went on where it had stopped. That took 265 s. A second run fetched nothing and took 3 s.
- In a scratch clone, `maps.py check` failed for an image without its digest, for a file of route data, for the program, and for the SHA-256 of the program.

## P-4 Route data of `syria-2026-12-22`

| Step | Time | Memory |
| --- | --- | --- |
| `osrm-extract` | 33.8 s | 1,941 MB |
| `osrm-partition` | 10.2 s | 1,043 MB |
| `osrm-customize` | 15.4 s | 689 MB |

- 496.9 MB in the files that the service needs. With another file under the name of the extract the command refused: "is not the extract of syria-2026-12-21: its MD5 is not …".

## P-5 Search data of `syria-2026-12-22`

- 45,766 places in 42.0 s with the filter, at most 1,576 MB of memory. The archive has 20.2 MB.
- The measure of the Arabic spellings, with the 74 cases of `maps/search-cases.csv`:

| Kind | Without the filter | With the filter |
| --- | --- | --- |
| Whole name | 23 of 23 | 23 of 23 |
| First letters | 10 of 10 | 10 of 10 |
| One wrong letter | 9 of 10 | 9 of 10 |
| Another spelling | 9 of 21 | 17 of 21 |
| English name | 10 of 10 | 10 of 10 |

- The filter stays. The four that miss with it are the names without ال.

## P-6 The two lists

- 74 searches in 13 towns, 62 of them in Arabic, and 15 trips, 5 of them between two cities. All places are in the map data.
- The floors are the shares of the first build: 100, 100, 90, 81 and 100 %.
- The cases of the first letters needed 2, 3, 2, 2, 6, 2, 2, 2, 2 and 2 letters, with the position of a person in the city. The middle one is 2.
- All 15 trips passed: 35 to 56 km/h in a city, 76 to 87 km/h between two.
- Seen to fail a build: a whole name of a place that does not exist, and a trip with a bound of 5 km for a way of 6.7 km. Neither left a part.

## P-7 The two services

- `maps.py start` starts all three on the live build, `maps.py ask` asks them. After 100 requests with planted values to each, none of them is in a log. The route service could not write into its data.
- Measured on this computer with `maps.py measure`, with a new connection for each request:

| Question | The middle one | 95 of 100 below |
| --- | --- | --- |
| A route | 4.5 ms | 30.6 ms |
| Travel times from 100 places | 14.4 ms | 41.5 ms |
| A search | 10.8 ms | 41.9 ms |
| The address of a point | 5.5 ms | 32.3 ms |

- Memory: the route service 448 MB at rest and 552 MB after the requests, the search service 444 MB and 768 MB.

## P-8 Builds and the exchange

- `syria-2026-12-21` got its two parts, side by side: routes 497.7 MB, search 20.2 MB.
- `maps.py trial syria-2026-12-21`: 53,365 requests for styles, descriptions, tiles and glyphs, 0 failed. The route service gave no answer for 5.1 s at the exchange and 5.2 s at the way back, the search service for 15.7 s and 15.1 s.
- `maps.py build` made the whole build `syria-2026-12-22-2` with one command in 178 s, from files that were all there: tiles 117.6 MB, routes 497.5 MB, search 20.2 MB. Both lists passed with the shares of the first build. It removed the three parts of `syria-2026-12-21`. The live build stayed `syria-2026-12-22`, and its three services kept running.

## P-9 The server: configuration and calls

- The two addresses are `Maps:RouteService` and `Maps:SearchService`. `Development` has those of the compose file, and a test compares them with it. Elsewhere the server does not start without them.
- `MapService` makes every call of one service. The HTTP client is the one of the platform, `IHttpClientFactory`, which ASP.NET Core has already. No package was added. The limit of time and the pause are code of our own, about 60 lines, on `TimeProvider`.
- The client writes no log, uses no proxy of the computer, follows no redirect and keeps no cookie: a question holds places of people, and it goes to the configured address alone.
- The clock of the tests can now also hold the timers that ring once. So a test of a limit moves the clock by 3 s and waits for nothing.
- `TaxiHost` gives every test an address where nobody listens. A test that forgot its played service gets no answer, also on a computer where the real services run.

## P-10 The server: routes for the other modules

- `IRoutes` in `Taxi.Shared/Maps`, with `FindRouteAsync` and `FindTravelTimesAsync`. `RouteLine` reads and writes the line. `GeoPoint.MetresTo` is the distance as the crow flies.
- Metres and seconds are both rounded up.
- The answers that the tests play were recorded from the running services. Two are written by the documentation, and the file beside them says which.

## P-11 The server: the places table

- The schema `catalog` with the table `places`, and beside it `outbox_events`, the table of the base through which the entries of the audit log leave a module. `db/catalog.sql` has both.
- `IPlaces` in `Taxi.Shared/Maps` lists, adds, changes and removes. A change locks the table for other changes, so three adds at once for the last two places gave two new places and one `catalog.place_limit_reached`.
- `add-places` reads the CSV of a spreadsheet: comma, semicolon or tab, with or without the mark at its start, with quotes, and with digits of both kinds. It names each wrong line with its number and then adds nothing.
- The three commands ran as processes in the environment `Production`.

## P-12 The server: the search and the address of a point

- The form of a text, the ranks and the order as in PLAN-11 section 3.10. `PlaceTextTests` has a case for each row of both tables.
- The question to Photon is the one of `maps/search.json`. A test compares the constants of the server with that file. The path `/reverse` takes the same `layer` and `exclude`, so a point is never named after a governorate or a river. The tool of the maps asks so too.
- The name of a result is its name in the data, or its street with the number. The description is the street, the quarter, the town and the governorate, without repeats. The governorate is in it because two villages of one name look the same without it.
- A result of the map is left out when a place of the table **in this answer** has its name within 50 metres. When the table's place is not in the answer, leaving out the one of the map would lose the place.
- When the table alone fills the answer, the map is not asked.
- Six more played answers, all recorded from the live service of P-8.

## P-13 The server: the three paths

- `GET /maps/search`, `/maps/reverse` and `/maps/route` for a rider or a driver with a session. A number outside the earth is named with its field. A value that is missing or no number is `common.validation_failed` without a field, as for every request that the framework cannot read.
- The generator of the Dart client needed no change for the first parameters of a query. `tools/tests/test_client.py` and `api_base_test.dart` prove the Arabic text and the numbers, also `-1e-7`.
- `cfg.maps.search_min_chars` goes to the rider app, `cfg.maps.search_results` to no app. No app reads the first one yet.
- The test of the leaks plants a text in both alphabets and digits of places, and asks every path with an answer, with every kind of failure, with wrong values and without a session. The log at its finest level has none of them.

## P-14 The trial through a real server, and the measures

- `python tools/live_trial.py maps` passed in 98 s, with the live build `syria-2026-12-22`. A rider signed in through `taxi_core` and used the three methods of the generated client.
- The shares through the server are those of the tool: whole name 23 of 23, first letters 10 of 10, one wrong letter 9 of 10, another spelling 17 of 21, English name 10 of 10. All 15 trips are inside their bounds.
- Times of 1,000 requests, one after the other, from the call in the app to the read answer:

| Path | The middle one | 95 of 100 below |
| --- | --- | --- |
| `GET /maps/search` | 10.8 ms | 22.9 ms |
| `GET /maps/reverse` | 6.3 ms | 11.1 ms |
| `GET /maps/route` | 5.5 ms | 10.1 ms, 21 of the 1,000 without a road |

- With the search service stopped: the place of the company came first with `complete` false, the address of a point had no name and `complete` false, and a route was found. With the route service stopped: `common.temporarily_unavailable` for a route, and the search was complete. After each start the full answers came back.
- The planted text and the planted place are in no log of the app, of the server, of the route service or of the search service.
- Two repairs of the trial on the way. The first run did not compile. The second one took `catalog.route_not_found` for a failure, although a moved place can really be far from every road. It is an answer now, it is counted, and any other failure still stops the trial.

## Every new check, seen to fail once

All of it in copies outside of the repository, which are gone now.

- **The tool of the maps:** 36 changes, one at a time, in `map_cases.py`, `map_services.py`, `map_sources.py`, `maps.py`, `maps/compose.yaml` and `maps/search.json`. Two went unnoticed at first: a kind of cases without its floor, and an import that says nothing and makes no archive. Both have a test now, and all 36 are seen.
- **The server:** 67 changes in four copies. Each of the 63 new tests failed at least once.
- With a wrong pause two tests never ended, because a call waited for a service that says nothing. A played service now ends such a call after 10 seconds, and a test that waits for a call gives up after the same time. A right server never waits that long.
- **The trial `maps`:** a trip with half of its bound stopped it at the lists, a search that always calls itself complete at the stop of the search service, and an HTTP client with its log at the look into the log of the server.

## P-15 Guide, specification, decisions, questions

- The checker passes with 24 of 24. D-184 to D-208, and Q-94 to Q-97.

## P-16 Pipeline, request and green checks

| Stage | Here | In the report of PLAN-10 |
| --- | --- | --- |
| `spec` | 1 s | 0 s |
| `server` | 147 s, 988 tests in each culture | 129 s |
| `apps` | 58 s | 42 s |
| `apk` | 124 s, with other work beside it | 45 s |

- **The first full run failed, for a reason that the tests had before.** Under `en-US` three old tests could not connect to their database: "Only one usage of each socket address". Each culture opened about 7,700 connections. Windows keeps the port of a closed one for two minutes, and has 16,384 of them. The sixth module and the new tests had used up what was left.
- The repair is in the help of the tests alone. Two classes applied all migrations before each of their tests, and do so once now. Every question of a test to the database had a pool of its own, and now there is one for each database. A run opens about 6,300 connections now.
- Longer pauses before a pool closes its connections would save 800 more. But then up to 584 of the 600 connections of the database were open at once, so that was taken back.
- The computer slept from 15:33 to 17:27. A run of 42 tests of `Tracking` that was on its way failed, and passed afterwards.
- Request: <https://github.com/omardefdev/taxi/pull/13>. The run <https://github.com/omardefdev/taxi/actions/runs/51606301872> is green at the first try: `spec` 0:06, `secrets` 0:06, `server` 8:57, `apps` 4:00.
- The services of the maps answered `maps.py ask` once more, and are stopped, as before this plan.
