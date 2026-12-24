# PLAN-11 — Maps: routes and search

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-04 and PLAN-10. It starts from `main` after the merge of PLAN-10 (`0365f22`) |
| Unblocks | PLAN-13 (gate G0: routes of ten known trips, the search for twenty addresses in Arabic), PLAN-15 (the fare estimate), PLAN-18 (dispatch by arrival time), PLAN-21 (the actual distance), PLAN-23 (the search of the rider), PLAN-29 (the route of the driver) |
| Form | Build-phase (light): a tool with tests, real builds of map data, and code of the server with tests. The proof is the pipeline on the owner's computer, a green CI run, and a trial through a real server with both services |
| Written | 2026-12-24 |
| Execution prompt | `docs/plans/execution/PLAN-11-AGENT-PROMPT.md` |

## 1. Goal

The server can plan a route between places, give the travel times of many drivers to one place, find a place by a text in Arabic or in English, and name the address of a point. All of it runs on the company's servers, from open data with open tools, on the map data of the tiles. No app asks an outside service, and no app asks a map service of the company directly.

This plan builds the route data with OSRM and the search data with Photon as two more parts of a build of PLAN-10, the two services, the exchange of all parts together, the part of the server that calls them, the places table of the company, and three paths for the apps. It builds no screen, no page of the panel, no fare, no dispatch and no matching of a driven trace.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «الخرائط المفتوحة المصدر» with «خطة التشغيل». The server of the maps in «البنية التشغيلية والنشر». The two lines about routes and the search in the list of gate G0 |
| `docs/plans/ROADMAP.md` | The rows of PLAN-11 to PLAN-15, PLAN-18, PLAN-21, PLAN-23 and PLAN-29 |
| `docs/spec/features/F-03-address-search.md`, `F-04-fare-estimate.md`, `F-07-live-tracking.md`, `F-08-driver-trip-control.md`, `docs/spec/capabilities/C-02-dispatch-modes.md` | F-03 whole. The failure flows and BR-6 of F-04. BR-5 of F-07. BR-1, BR-2 and the interfaces of F-08. Step 3 of the main flow of C-02, and its failure flow for the route service |
| `docs/spec/02-conventions.md`, `06-settings.md`, `04-roles-permissions.md`, `08-screens.md`, `09-non-functional.md`, `11-open-questions.md` | Sections 1, 4, 5, 13, 15 and 16 of the conventions. The rows `cfg.maps.*`. The row of `perm.catalog.place.manage`. S-A-14. N-12, N-13 and N-16. `Q-01`, `Q-29` and `Q-90` |
| `docs/DECISIONS.md` | D-011 and D-024. D-166 to D-183: the maps as PLAN-10 left them |
| `docs/dev/README.md`, and the part of the final report of PLAN-10 for the later plans | Sections 4, 5, 7 and 10 of the guide. Where the extract of a build lies |
| `maps/`, `tools/maps.py` with its parts and its tests | The folder and the tool that this plan extends |
| `src/Taxi.Modules.Catalog`, `src/Taxi.Modules.Tracking`, `src/Taxi.Host`, `tools/client.py`, `tools/live_trial.py` | The empty module, a module with a table, a path and settings as the example, the commands of the host, the generator of the Dart client, and the trials through a real server |
| The pages of OSRM and of Photon, read on 2026-12-24 | The releases, the guides, the command lines, the HTTP interfaces, and the announcement of the data files of Photon |

**Facts**

- `main` equals `origin/main` at `0365f22`, the merge of PLAN-10.
- On the owner's computer, outside git, stand the live build `syria-2026-12-22` and the build `syria-2026-12-21`. Each has tiles alone. The two extracts that their records name are there too, with 85 MB each.
- The module `Catalog` is an entry type and nothing else. The specification already has the permission `perm.catalog.place.manage`, the words `Place` and `PlacesTable`, the codes `catalog.route_not_found` and `common.temporarily_unavailable`, and the rows of `cfg.maps.search_min_chars` and `cfg.maps.search_results`. The two settings have no limits yet.
- The server has never called another service: no source project has an HTTP client.
- The line that the server logs for a request names the template of the route and never the address. The HTTP client of the platform writes the address of every call into the log unless that is switched off.
- `tools/client.py` knows parameters of a query. No path has one yet, so nothing has tried it.
- CI runs the tool of the maps with Python 3.12. The owner's computer has Python 3.15. Python reads Zstandard files with its standard library from version 3.14 on.
- The job `server` took 8 minutes and 23 seconds of its limit of 20 in the request of PLAN-10.

These facts were read on the pages of the two tools. Some pages were copies of a few weeks before, so P-2 confirms each one with the tool itself.

- **OSRM.** Its versions carry the year and the month, with a release about every month. The newest one on the page of its releases was v26.10.0. Its project publishes the image `ghcr.io/project-osrm/osrm-backend`, with a tag for each release.
- Its guide recommends the way of MLD: the steps `osrm-extract` with the car profile of the image, `osrm-partition` and `osrm-customize`, and then the service `osrm-routed` with the algorithm MLD.
- The service has `route`, `table`, `nearest` and `match`. A request names its places in the path, the longitude first. An error is HTTP 400 with a `code` in the body, and "no route" and "no road near a place" are such errors. A cell of a table without a route is `null`. A table takes 100 places unless the service is started with a higher limit. A place snaps to the nearest road at any distance unless the request gives a radius.
- The service writes a line for every request to its standard output. Its guide names an environment variable that stops this.
- **Photon.** The newest release on the page was 1.3.0, under Apache-2.0. It needs Java 21 and carries its own OpenSearch. Its project publishes a program for each release. No container image of the project itself was found, only images of others.
- Its commands are `import` and `serve`, among others. `import` reads a file of JSON lines, also from the standard input, and takes a list of countries, a list of languages, and a list of token filters of OpenSearch that normalise names. The list of languages also bounds the languages of a request. `serve` listens on its own computer alone unless it is told otherwise.
- The service has `/api` for a text, with a language, a limit, a position that weighs the results and the kinds of places; `/reverse` for a point, with a radius; and `/status`, with the day of the data.
- The host that the guide of Photon names publishes such files of JSON lines every week, with an MD5 file beside each: for the planet, for continents and for countries, and small countries are joined into regions. Ready databases exist for fewer areas, and with fewer languages. The files for Photon 1 carry `1.0` in their names. The announcement of the files lists Arabic among their languages.
- That host refused the reading tool with which this plan was written. So it is not known whether a file for Syria alone exists, and how large the smallest file is that covers the country. For countries of Europe, guides of others show addresses of the form `<host>/public/<continent>/<country>/photon-dump-<country>-1.0-latest.jsonl.zst`.
- OpenSearch has a token filter for Arabic spellings, `arabic_normalization`.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 What the two services are, and what they are not

- The route service answers two questions: a route between places, and the travel times from many places to one. The search service answers two: places for a text, and the address of a point. They are OSRM and Photon (D-011), each in a container of the company.
- Nothing but the server asks them. An app or a page asks the server, and the server asks them (F-03 BR-6). They cannot be reached from the internet (N-16).
- They hold public map data alone. The places table is in the database of the server, and never in the search service.
- They keep nothing of a request. No search text is stored anywhere. No search text and no coordinate is in a log: of a service, of the server, or of a tool.
- A duration comes from the speeds of the profile. There is no live traffic and no factor of our own (BUILD-PLAN).
- Not here: the matching of a driven trace to the roads (PLAN-21), and the turns of a route as texts (PLAN-29).

### 3.2 One build, three parts

- A build keeps the identifier of PLAN-10, `syria-<day of the map data>`. From now on it has three parts: the tiles, the route data and the search data.
- A build is whole when it has all three and each passed its checks. Only a whole build becomes the live one.
- The route data are built from the extract that the record of the tiles names. The tool compares the MD5 of the file with that record, and refuses another file.
- The search data come from a file of their own (§3.4). Their day can differ from the day of the extract by some days.
- Each new part has a record beside it, as the tiles have: the tools with their digests or hashes, each source with its size and its hash, the options, the time, the size, and the results of the checks.
- Every output is outside of what git tracks, in the folder of the outputs of PLAN-10.

### 3.3 The route data

- OSRM in its newest stable release, as the image of its project, pinned by its digest.
- The profile is the car profile of that image, unchanged. It decides which roads a car may use, in which direction, and how fast. This plan changes no speed: that needs real trips (§3.13).
- The way of MLD, which the guide of OSRM recommends. A later change of the speeds repeats only its last step.
- The data of a build are the files that the service needs, in a folder of that build. The service only reads them.
- One command builds them. Nobody types the options of OSRM by hand.

### 3.4 The search data

- Photon in its newest stable release, as the program that its project publishes. The repository names its version and its SHA-256, and the tool refuses a file with another hash. It runs in a container of a pinned image that has the Java it needs and nothing of ours. If the project publishes an image of its own by now, that image is taken instead.
- The data are the file of JSON lines that the project publishes every week, from the host that its guide names: the smallest file that covers the country, checked against the MD5 of its host. The import takes the country alone, with the names in Arabic and in English beside the name of the map data, and nothing more: no other tags and no outlines.
- The search data of a build are one archive of the data folder of Photon, as its project publishes ready ones for other areas. The archive never changes after it is written, and its record carries its SHA-256.
- The running service unpacks the archive at its start into a place of its own. It writes there and nowhere else, and nothing of it is kept for the next start.
- Arabic spellings: a measure decides whether the import uses the token filter of OpenSearch for them. The list of §3.13 is run against an index with the filter and against one without, and the better one stays.
- The record names the file of the data with its day and its MD5, so that the difference of §3.2 can be read.

### 3.5 The two services

- Each is one container of `maps/compose.yaml`, with a pinned image, started by the tool on the data of the live build.
- On a developer's computer each has one port that only this computer reaches, because the server of a developer runs outside the containers. On a server neither has a port outside the network of the containers. PLAN-13 builds and proves that (N-16).
- Neither writes a request into its log. The route service gets the switch of its guide. For the search service P-2 shows what it writes and what stops it.
- The route service takes at least 101 places in one table: 100 places of departure and one of arrival.
- They ask nobody to sign in, because nothing but the server reaches them.
- The tool knows that a service is ready by asking it a real question, and it can tell which data a running service has.

### 3.6 Builds and the exchange

- The exchange is still one command, and it names a whole build.
- First it writes the two styles, as in PLAN-10: no request for a style, a tile or a glyph fails.
- Then it starts the two services again, on the data of that build. While a service starts, the server answers as §3.7 says for a failure. The tool measures this pause for each service, and the report gives it. PLAN-42 decides whether production needs an exchange without it.
- The way back is the same command with the build before.
- At most two builds stand on a server, with all their parts: the live one and one other. The tool removes the parts of an older build, never during an exchange, and never a part of the live one.
- A build of PLAN-10 that has tiles alone gets its other two parts by commands of the tool, from the extract of its record.

### 3.7 The server and the two services

- The module `Catalog` holds everything of this plan on the server. This is the default of `Q-01` (D-024), and the question stays open. `SavedAddress` is not built here.
- Only `Catalog` knows that the two services exist, and what their answers look like.
- Their addresses are two values of the configuration, and no secret. `Development` has the addresses of the compose file. In another environment the server does not start without them, and its message names the missing value.
- These are the first calls of the server to another service. Their rules:

| Rule | Value |
| --- | --- |
| Longest wait for a search, or for the address of a point | 2 seconds |
| Longest wait for a route, or for travel times | 3 seconds |
| A second try inside one request | None. The app or the caller tries again |
| A failure | No connection, no answer in time, a status that the guide of the tool does not name, or a body that cannot be read |
| After 5 failures of one service in a row | The server does not ask it for 10 seconds, and answers at once as for a failure. The first call after that is a new try |
| What a failure writes | One line of the log, as a warning, with the service and the kind of the failure, and nothing of the request |

- The address of a call is never in a log and never in the text of an exception, because it carries coordinates or the search text. The log that the HTTP client of the platform writes for a call is switched off for the two services.
- `GET /health/ready` does not ask them. A map service that is down must not take the whole server out of use.
- The tests play the two services. No test and no stage of the pipeline starts a real one.

### 3.8 Routes for the other modules

Other modules get routes through one interface of `Taxi.Shared`. They never call the service.

| Question | Input | Answer |
| --- | --- | --- |
| A route | 2 to 5 places, in their order | The distance in whole metres, the duration in whole seconds, rounded up, and the line of the whole way |
| Travel times to one place | 1 to 100 places of departure, and the place of arrival | For each place of departure, in the order of the input: the duration and the distance, or "no road" |

- Each answer is one of three: found, no road, or not available. "Not available" is an answer and no exception, because each caller goes on in its own way: the estimate refuses (F-04), and dispatch orders by the straight line (C-02).
- For a route, "no road" means that no road connects the places, or that a place is more than 1,000 metres from every road that a car may use.
- For travel times, that distance holds for the place of arrival alone, and then every place of departure gets "no road". A place of departure is the measured position of a vehicle, so it snaps to its nearest road at any distance.
- The travel times of all places of departure are one request to the service (C-02).
- More places than the table allows are a mistake of the caller, and none of the three answers.
- The line is one text: an encoded polyline with six decimals, the form that the route service gives. `Taxi.Shared` reads such a text into places and writes it.
- `Taxi.Shared` also gives the distance between two places as the crow flies, for the order of results and for a caller that falls back to it.

### 3.9 The places table

- A place of the company has a name in Arabic, a name in English that may be missing, and a point. The Arabic name has 1 to 100 characters, the English one at most 100.
- The table is the first one of `Catalog`. It holds at most 2,000 places, because every search looks through all of them (§3.10). One more is refused with the code of §3.12.
- One service adds, changes, removes and lists places, behind an interface of `Taxi.Shared`. Each of the four needs `perm.catalog.place.manage`, and each change writes an entry of the audit log with the values before and after.
- The page of the panel for the places, S-A-14, is not built here. It picks a point on the map of the panel, which PLAN-12 brings. So it comes with the other pages of `Catalog` in PLAN-14, and calls this service.
- Until then three commands of the host serve the team, in every environment, with the system as the actor:

| Command | What it does |
| --- | --- |
| `add-places <file>` | Reads a UTF-8 file with one place in a line: the Arabic name, the English name or nothing, the latitude, the longitude. It checks every line before it writes anything, and names the line that is wrong. A place that is there already, with the same Arabic name within 50 metres, is left out, so a second run of one file adds nothing |
| `list-places` | Prints the identifier, the names and the point of every place |
| `remove-place <identifier>` | Removes one place |

### 3.10 The search

One form of a text serves every comparison, for what a person typed and for the names of the places table:

| Step | Rule |
| --- | --- |
| 1 | The compatibility form of Unicode, so that a presentation form of an Arabic letter is the letter |
| 2 | Latin letters in lower case |
| 3 | The marks of the vowels and the tatweel go |
| 4 | أ, إ, آ and ٱ become ا. ى becomes ي. ة becomes ه. The yeh and the kaf of other keyboards become ي and ك |
| 5 | Arabic-Indic digits become Western digits |
| 6 | Everything that is no letter and no digit becomes one space, and no space stands at an end |

A place of the table matches a text by the best of these ranks, with either of its names:

| Rank | The place matches when |
| --- | --- |
| 1 | Its name equals the text |
| 2 | Its name begins with the text |
| 3 | Every word of the text is a word of the name, or the beginning of one |
| 4 | The same, and a word of 4 letters or more may have one wrong letter: another letter, one too many, one too few, or two neighbours in the wrong order |

- A word that begins with ال counts with it and without it, on both sides.
- Places of one rank are ordered by the distance from the position of the request, when it has one, and then by the name.
- The server keeps the places in its memory, and reads the table again when its copy is older than 30 seconds. The process that changed the table reads it again at once.

The answer to a search:

- The places of the table come first, in their order. The results of the search service follow, in the order of that service. A result of the map with the name of a place of the table, within 50 metres of it, is left out.
- The answer has at most `cfg.maps.search_results` places.
- A text with fewer than `cfg.maps.search_min_chars` letters and digits gets an empty answer, and no service is asked. A text of more than 100 characters is a wrong field.
- The search service is asked for places that a taxi can drive to: a house, a street, a quarter, a town, a village, and a named place such as a hospital or a school. A country, a governorate and a district of the administration are not asked for.
- The text goes to the search service without the marks of the vowels, without the tatweel, and with the yeh and the kaf of other keyboards changed as step 4 says. The three rules for ا, ي and ه are applied to it only when the index was built with the filter of §3.4: both sides must treat a spelling alike.
- A name is in the language of the request when the data have it, and else as the map data have it. A place of the table without an English name shows its Arabic one.
- When the search service fails, the answer still has the places of the table, and says that it is not complete. The path itself does not fail: the pin and the saved addresses of F-03 work without the search.

The address of a point:

- The nearest place of the table within 50 metres names the point. Otherwise the search service names it, when it knows something within 100 metres. Otherwise the point has no name, and the app shows its own words for that (F-03).
- When the search service fails and no place of the table is near, the answer has no name and says that it is not complete.

### 3.11 The three paths of the apps

All three are for a signed-in rider or driver, under `/api/v1`. Each is a `GET` that an app may repeat.

| Path and operation | Query | Answer |
| --- | --- | --- |
| `GET /maps/search`, `SearchPlaces` | `q`, and `lat` with `lng` or neither | `items` and `complete`. An item has `name`, `description`, which may be missing, and `place` |
| `GET /maps/reverse`, `FindAddress` | `lat`, `lng` | `name` and `description`, which may both be missing, and `complete` |
| `GET /maps/route`, `FindRoute` | `fromLat`, `fromLng`, `toLat`, `toLng` | `distanceMetres`, `durationSeconds`, `line` |

- `description` says where a place is, from what the map data have: the street, the quarter, the town.
- `complete` is false when the search service did not answer.
- `GET /maps/route` answers `catalog.route_not_found` for "no road" and `common.temporarily_unavailable` for "not available". It takes two places. More places come with the stops of F-26.
- A missing or wrong value of the query is `common.validation_failed`.
- These are the first paths with a query. The description of the interface and the Dart client are written from them, and no app calls them yet.
- The server sets no limit of its own on the number of requests. PLAN-13 sets it at the reverse proxy, and keeps the query of these paths out of the log of the proxy.

### 3.12 Settings and codes

| Setting | Default | Allowed | Who receives it |
| --- | --- | --- | --- |
| `cfg.maps.search_min_chars` | 2 | 1 to 5 | The rider app, which asks only from this length on |
| `cfg.maps.search_results` | 10 | 3 to 20 | Nobody. The server uses it |

- `cfg.maps.saved_addresses_max` and `cfg.maps.service_area_required` are not built here.
- One new code: `catalog.place_limit_reached`, 409, for the place after the last one that the table takes.
- Every other failure uses a code that the conventions have.

### 3.13 Lists and measures

Two lists stand in the folder of the maps, and the tool runs them.

| List | Holds | A case passes when |
| --- | --- | --- |
| Search cases | At least 40 cases from the map data of the first build, in at least 5 cities, at least 20 of them with a text in Arabic. Their kinds: a whole name, the first letters of a name, a name with one wrong letter, a name in another spelling of ا, ي or ه, and an English name | The expected place is among the first `cfg.maps.search_results` results, within the distance that the case names |
| Route cases | At least 10 trips between places that the map data name, in at least 3 cities, and at least 2 of them from one city to another | A route is found, its distance is between the straight line and the bound of the case, and its duration fits a speed between the two bounds of the case |

- Both lists are the check of a new part. They also run against the running services and through the server (§3.14).
- Every case of the kind "whole name" must pass. For each other kind the list holds the share of the first build as a floor, and a later build below it fails its check.
- The route cases prove that routes are found and are not absurd. They do not prove that a duration is right.
- N-12 and N-13 stay open after this plan. They need 100 addresses and 50 trips with real times from the company, and neither list exists. The tool runs any file of the two forms and reports it, so the lists can be run on the day they arrive. The speeds are calibrated then (§3.3).
- F-03/AC-1 asks for a place among the results after its first two letters. On the map of a whole country two letters cannot single out one place. The report gives, for the cases of the kind "first letters", how many letters were needed. A question asks which measure takes the place of that criterion.

### 3.14 Checks

| Check | Where it runs | What it proves |
| --- | --- | --- |
| The tests of the tool | The pipeline | The new commands, with files that the tests write, and with downloads and containers that they play |
| The pins | The pipeline | Every image of the compose file is pinned by its digest, and the program of the search by its hash |
| The two lists | The pipeline | Their form, their numbers and their kinds (§3.13) |
| No output in the repository | The pipeline | No route data, no search data, no program and no downloaded file is tracked |
| The tests of the server | The pipeline | §3.7 to §3.12, with played services, under both cultures |
| The lists against a new part | After the build of a part | §3.13 |
| The running services | By one command | Each answers, has the data of the live build, and writes no request into its log |
| The exchange | By one command | §3.6, with the pause of each service |
| The trial through a real server | By one command | A rider who signed in through the code of the apps gets places, addresses and routes, and the answers of §3.10 and §3.11 when a service is stopped |

The checks of the pipeline need no container but the database, and no download.

### 3.15 Words

| English | Arabic |
| --- | --- |
| Route | المسار |
| Route service | خدمة المسارات |
| Search service | خدمة البحث |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| The folder of the maps | The two services in the compose file with their pinned images, the version and the hash of the program of the search, and the two lists of §3.13 |
| The tool of the maps | The fetching of the program and of the data of the search, the build of each part with its record and its checks, the whole build, the start of all services, the questions to them, the exchange and the way back with its measure, and the run of a list from a file |
| Tests of the tool | §3.14. They run in the stage where the tests of PLAN-10 run |
| Two whole builds on the owner's computer | The route data and the search data for both builds of PLAN-10, and one exchange with its way back. None of it is committed |
| `src/Taxi.Shared` | The interface of §3.8 with its types, the line, the distance, and the interface of the places |
| `src/Taxi.Modules.Catalog` | The calls of §3.7, the places table with its migration and `db/catalog.sql`, the search of §3.10, the three paths, the two settings and the new code |
| `src/Taxi.Host` | The three commands of §3.9, and the addresses of the two services for `Development` |
| `api/` and `packages/core` | The description of the interface with the three paths, and the Dart client that is written from it |
| Tests of the server | §5. Under both cultures |
| A trial through a real server | One command, beside the trials that exist |
| `docs/dev/README.md` | Routes and search step by step: the first build of the two parts, the build of every month, the exchange with its pause, the lists, what a server of the maps needs as measured here, the sources with their licences, how another module asks for a route, how to add places, and the messages of the new checks |
| `docs/spec/` | The glossary. The conventions: the paths, the line, and the answer that is not complete. The failure flow of F-03. The limits of the two settings, the new code, and N-12 with N-13 |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-11)`. New questions with the owner `Team`. `Q-01` and `Q-29` stay as their owners left them |
| `reports/plan11-progress.md`, `reports/plan11-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-11-a | Before the work: `main` equals `origin/main`, the merge of PLAN-10 is its ancestor, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, `tools/ci.py all` passes, the two builds of PLAN-10 with their extracts are there or were built again, and the disk has 15 GB free | progress log |
| AC-11-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-11-c | First try, with pinned images and before anything is built on them. OSRM built a small extract and answered: a route with its line, a place farther from a road than a radius, a table from several places to one, and, where the extract has such places, a pair without a road between them. Photon imported a small file of its host with the two languages, and answered a text, a text with a wrong letter and a point, from an archive of its data that was unpacked elsewhere. The progress log says what was seen: the status and the body of each kind of answer, what each service writes into its log for a request and what stops it, how each tells that it is ready, the time and the memory of each step, whether a file for Syria alone exists, and how large the smallest file is that covers the country | progress log |
| AC-11-d | Sources: one command fetches the program of the search and the file of its data into a place that git does not track, and checks the program against the hash of the repository and the file against the MD5 of its host. A second run fetches nothing. A broken download leaves no file that looks whole, a file with a wrong hash is refused, and a file that was put there by hand is taken when its hash is right | tests of the tool; the output |
| AC-11-e | Route data: one command builds them for a build from the extract of its record, by the way of MLD with the unchanged car profile, and writes the record of §3.2. With an extract of another MD5 it refuses, and that was seen | the record; tests of the tool |
| AC-11-f | Search data: one command builds them for a build as one archive, for the country alone, with Arabic and English names, and writes the record with the day of the data. The measure of §3.4 was made with and without the filter, and the report gives both results | the record; the report |
| AC-11-g | The lists of §3.13 are in the repository, with at least their numbers and their kinds. After each build of a part its list ran. Every case of a whole name passed, and every route case. The report gives the share of each kind, and the number of letters that the cases of the first letters needed. A case with a place that does not exist, and a route case with a bound that cannot hold, were each seen to fail a build | the output of the tool; the report |
| AC-11-h | Services: one command starts the map service, the route service and the search service on the live build, and one stops them. Only this computer reaches them. One command asks each for what the server needs, and compares the data of each with the records. After 100 requests with planted digits and a planted text, neither log of the two services holds any of them. The route service cannot write into its data | the output of the tool |
| AC-11-i | Exchange: with two whole builds, the exchange and the way back were each one command, while requests to all three services ran without a pause. No request for a style, a tile or a glyph failed. The report gives the pause of the route service and of the search service. One run of the whole build made all three parts with one command, and removed the parts of the older build. Tests prove that a build with a missing part cannot become live, that a third build removes the parts of the first, and that an exchange removes nothing | the output; tests of the tool; the report |
| AC-11-j | Nothing that was built or fetched is in the repository, and the check for it was seen to fail with a file of route data and with the program of the search. Every image is pinned by its digest and the program by its hash, and the check of the pins was seen to fail | stage; `git ls-files` |
| AC-11-k | Configuration: the server reads the two addresses from its configuration. `Development` has those of the compose file. In another environment without one of them the server does not start, and the message names the value | tests |
| AC-11-l | Calls: with played services, each failure of the table in §3.7 gives the answer of a failure and one warning without anything of the request. No call waits longer than its limit, with a clock that the test moves. After 5 failures in a row the service is not asked for 10 seconds, and then again. A number in an address is written the same under both cultures | tests under `ar-SA` and `en-US` |
| AC-11-m | Routes: the interface of §3.8 gives metres, seconds and the line for a route of 2 and of 5 places; "no road" for places without a connection and for a place too far from a road; and "not available" for every failure, never an exception. The travel times of 100 places of departure are one request, a cell without a route is "no road" for its place alone, an arrival too far from a road is "no road" for every place, a departure far from a road still gets its time, and place 101 is refused before a request. A line is read into its places and written back to the same text | tests |
| AC-11-n | Places: the migration and `db/catalog.sql` are there. The service adds, changes, removes and lists. It refuses a caller without the permission, a name outside its limits, and place 2,001 with the code of §3.12, and it writes an audit entry for each change. `add-places` writes nothing when one line is wrong, names that line, and adds nothing at a second run. `list-places` and `remove-place` do what §3.9 says | tests |
| AC-11-o | The form and the ranks of §3.10: each rule of the form has its test, and each rank has one with an Arabic and one with an English case, also for the wrong letter in its four kinds and for the word with ال. A new place is found at once in the process that added it, and in another one after 30 seconds of a clock that the test moves | tests |
| AC-11-p | The search and the address: places of the table come first, a result of the map that repeats one of them is left out, the answer is cut at the setting, a short text asks no service, a long one is refused, the language of the request chooses the names, and a failure of the search service gives the places of the table with `complete` false. The address of a point follows the cases of §3.10 | tests |
| AC-11-q | Paths: the three paths answer a rider and a driver as §3.11 says, and refuse a caller who is not signed in. A missing or wrong value is `common.validation_failed`. The route path gives its two codes. `api/openapi.v1.json` and the Dart client hold the three operations, and a test of the generator proves that an Arabic text and a number of a query arrive as they were sent | tests; stage `apps` |
| AC-11-r | Leaks: after every kind of request to the three paths and to the interface of §3.8, with answers and with every failure, no planted digit of a coordinate and no planted text is in a line of the server's log at its finest level, and none is in the text of an exception | tests |
| AC-11-s | Settings and code: the two settings have the limits of §3.12, and a value outside them is refused. Only the rider app receives the first, and no app receives the second. The specification lists the limits and the new code, and the tests that compare them pass | tests; job `spec` |
| AC-11-t | Trial through a real server: one command starts a server with a database of its own beside the running services. A rider who signed in through `packages/core` gets the search cases and the route cases through the three paths, and the report gives their shares. With the search service stopped, the answer has the places of the table and `complete` false. With the route service stopped, the route path answers `common.temporarily_unavailable`. After the start both answer again. The logs of the server and of both services hold no planted digit and no planted text | the output; the report |
| AC-11-u | Measures on the owner's computer, in the report and in the guide: the time and the memory of each build of a part; the memory of each service at rest and under requests; the disk of each part; and the middle time and the time below which 95 of 100 stay, for 1,000 requests of each of the four questions to the services themselves, and of each of the three paths through the server | the report |
| AC-11-v | Every image, the program and every source is in the report: its name, its version or day, its digest or hash, its size, its licence, and from where it comes | report |
| AC-11-w | The guide, the glossary, the conventions, F-03, the settings, the codes, N-12 with N-13, the decisions and the questions are updated. ARCH-1 to ARCH-13 and APP-1 to APP-5 are unchanged and pass, and no member of the Dart workspace got a package. The checker passes with 24 of 24 | job `spec`; stage `server`; stage `apps` |
| AC-11-x | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. The final report is written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | output; links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| The map and the line of a route in the apps, the reading of a line in Dart, the pin | PLAN-12 |
| The test environment, the two services without a port, the reverse proxy and its log, a limit on the number of requests, the scan of N-16 | PLAN-13 |
| The page of the places in the panel (S-A-14), zones, the service area and `cfg.maps.service_area_required` | PLAN-14 |
| The fare estimate and `POST /catalog/estimates` | PLAN-15 |
| The order of drivers by arrival time, and the warning for staff when the route service is down | PLAN-18 |
| The matching of a driven trace to the roads | PLAN-21 |
| The search screen of the rider, the saved addresses and `cfg.maps.saved_addresses_max` | PLAN-23 |
| The turns of a route as texts, and a new route when the driver leaves the line | PLAN-29 |
| The server of the maps in production, the build of every month by itself, an exchange without a pause | PLAN-42 |
| The 100 addresses and the 50 trips of the company, and the calibration of the speeds | A question, then PLAN-44 |
| Live traffic, and factors by the hour of the day | Not planned for release 1 (BUILD-PLAN) |
| Stops on the way in the route path | F-26 |
| An import of the search data from the extract itself, with a database of Nominatim | A decision of the owner, if no published file serves |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-11)` with its reason. A tool of others must be maintained and free for commercial use.

1. The versions of OSRM, of Photon and of the image with Java, with their digests and the hash of the program.
2. The file of the search data: which published file covers the country, how the tool finds its newest day, and how the file is read without a new program on the owner's computer.
3. The folders and the names of the outputs of the two parts, and where the running search service keeps what it unpacks.
4. The commands of the tool for the two parts, and how the commands of PLAN-10 grow.
5. The options of the three steps of the route data and of the import, beyond §3.3 and §3.4, with the decision about the filter for Arabic spellings.
6. What the two records hold beyond §3.2, and their form.
7. The two services in the compose file: their ports, their options, their limits, and what keeps a request out of their logs.
8. How the tool knows that a service is ready, and which data it has.
9. The names of the two values of the configuration, of the interface of §3.8 and of its types.
10. How the limits of time and the pause after failures are built: with code of our own, or with a package of the platform.
11. The table of the places with its columns and indexes, the form of the file of `add-places`, and what the three commands print.
12. How the places are kept in memory and matched, inside §3.10.
13. How a result of the search service becomes a name and a description, which kinds of results are asked for, and how much the position of the request weighs.
14. The cases of the two lists and their bounds, inside §3.13.
15. How the tests play the two services, and from where their answers come.
16. How the trial through a real server is built, and how the measures of AC-11-u are taken.

## 8. Risks

| Risk | Handling |
| --- | --- |
| No published file covers Syria alone, and the next larger one is large | P-2 finds out before anything is built. Above 2 GB the agent stops and tells the owner the size. The import from the extract itself is the other way, and a decision of the owner (§6) |
| The search finds Arabic names badly, because one name has several spellings | The measure of §3.4 with the filter, the form of §3.10 for the places table, the list of §3.13 in every build, and the places table as the remedy for a single address (N-12) |
| A coordinate or a search text reaches a log: through the HTTP client, an exception, or a service itself | §3.1, §3.5 and §3.7. Planted values in the tests of the server, in the check of the running services and in the trial |
| A map service is slow or down, and every request waits for it | The limits of time and the pause of §3.7, and an answer for each case in §3.8, §3.10 and §3.11 |
| The two services stop for some seconds at an exchange | The pause is measured and reported. The server answers as for a failure. PLAN-42 decides about production |
| The speeds of the profile do not fit the roads of the country | Nothing is claimed: N-13 stays open, the route cases only catch the absurd, and the tool runs the list of the company when it exists |
| The search data and the tiles are of different days | The record of the part names both days (§3.2, §3.4) |
| The program of the search is no image of its project | Its hash is in the repository, the tool refuses another file, and the image under it is pinned |
| The index of the search does not work in a folder of Windows | The data of a build are one archive, and the service unpacks it into a place of its own (§3.4). P-2 tries this first |
| The first calls of the server to another service become the pattern for the next ones | The rules of §3.7 stand in the guide as the way to add such a call |
| The job `server` comes near its limit of 20 minutes | The report gives its time. Above 12 minutes a later plan divides it |
| The downloads are slow or fail where the owner works | A file is fetched once and kept, a broken download is seen, and a file put there by hand is taken |
