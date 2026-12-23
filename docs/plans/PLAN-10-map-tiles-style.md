# PLAN-10 — Maps: tiles and style

| | |
| --- | --- |
| Wave | 0 (Foundation), gate G0 |
| Depends on | PLAN-03. It starts from `main` after the merge of PLAN-09 (`f63fa7f`) |
| Unblocks | PLAN-11 (routes and search, from the same map data), PLAN-12 (the map in the apps and in the panel), PLAN-13 (gate G0: the map in Arabic on a phone), PLAN-14 (zones on the map) |
| Form | Build-phase (light): a tool with tests, configuration, and a real build. The proof is the pipeline on the owner's computer, a green CI run, and pictures of the map that the agent looked at |
| Written | 2026-12-23 |
| Execution prompt | `docs/plans/execution/PLAN-10-AGENT-PROMPT.md` |

## 1. Goal

The system has its own map: vector tiles of the whole country on the company's server, with Arabic names, in a style of this project, built from open data with open tools. Nothing asks an outside map service at run time.

This plan builds the way from the public map data to a running map service: the download, the build of the tiles with Planetiler, the style in Arabic and in English, the fonts, the service with Martin, and the exchange of an old build for a new one. It builds no route, no search, and no map in an app or in the panel.

## 2. Inputs and facts

| Input | Use |
| --- | --- |
| `docs/reference/BUILD-PLAN.md` | «الخرائط المفتوحة المصدر» with «خطة التشغيل». The row of the map server in «القرارات التقنية». «البنية التشغيلية والنشر»: the containers and the server of the maps |
| `docs/plans/ROADMAP.md` | The rows of PLAN-10 to PLAN-13 |
| `docs/spec/capabilities/C-01-arabic-first-ui.md`, `docs/spec/features/F-03-address-search.md`, `F-08-driver-trip-control.md` | C-01 BR-2 and BR-7: the map keeps its direction and shows Arabic names first. F-03 BR-5 and BR-7, and F-08 BR-3: the credit on every map |
| `docs/spec/08-screens.md`, `09-non-functional.md`, `11-open-questions.md` | The credit in the rules of the screens. N-14, N-15 and N-16. `Q-29` |
| `docs/DECISIONS.md` | D-010, D-011 and D-016. D-119 and D-120: the font and the theme of the apps. D-123: the one text that APP-3 lets stand in the code |
| `docs/dev/README.md`, and section "For the later plans" of the final report of PLAN-09 | The repository as PLAN-09 left it |
| `packages/maps`, `packages/ui/fonts` | The credit line of the apps, and the two files of their font |
| The pages of the tools, read on 2026-12-23 | The guide of Planetiler. The guide of Martin: its recipe for a map on an own server, and its pages about fonts, styles, pictures, MBTiles files and Docker. The page of the extract of Syria at Geofabrik |

**Facts**

- `main` equals `origin/main` at `f63fa7f`, the merge of PLAN-09. The repository has nothing of a map but the member `taxi_maps`, which holds one line: the credit.
- The repository does not name the governorate of the company. The company fills it in (`Q-29`, open). BUILD-PLAN cuts the map at the borders of the governorate with a margin, and §3.2 builds the whole country instead.
- Geofabrik publishes the extract of Syria about every day, with a checksum. Its file has 81 MB. The data has the licence ODbL.
- Planetiler runs as a container, so the computer needs no Java for it. Its own profile makes tiles in the schema of OpenMapTiles, as BUILD-PLAN asks. With that profile it also fetches about 1 GB of other sources by itself: the sea and Natural Earth.
- Its guide says that a map from this profile must show the credit of OpenMapTiles beside the one of OpenStreetMap. The specification and `taxi_maps` name only OpenStreetMap today.
- Martin serves tiles from MBTiles files, styles, and the glyphs that it makes from font files. Its guide names version 2.1.0. A variant of its image, with the ending `-full`, also draws a style into a picture.
- Martin watches a folder of MBTiles files: a new file becomes a source without a restart. A changed style is served at once, and a new style needs a restart.
- The recipe of Martin writes whole addresses into the style, and tells the reader to change them for the public address. This plan takes it that a client needs whole addresses, and PLAN-12 confirms it on a phone.
- The font of the apps, IBM Plex Sans Arabic 1.005 (D-119), has a glyph for every form of every letter of the Arabic alphabet, for the digits of both kinds, and for the Latin letters of English. It lacks most Latin letters with marks, the isolated forms of a few Persian and Kurdish letters, and every other script. This was read from the tables of its two files on 2026-12-23.
- MapLibre joins Arabic letters by their presentation forms, so a font needs a glyph for each form. The first try of this plan confirms it with a picture.
- A CI run uses about 15 minutes, and this plan adds no test of the server.

## 3. What this plan fixes

Later plans and prompts rely on this section. Change it only through a decision in `docs/DECISIONS.md`.

### 3.1 What the map is, and what it is not

- The map is a set of vector tiles that a client draws by a style. Tiles, styles and glyphs come from one service of the company. A client asks no other address for anything of the map (N-15).
- The tiles hold public data alone: what §3.3 lists. Nothing of the company and nothing of a user ever enters them: no place of the places table, no zone, no vehicle. Those are drawn above the map by the plans that own them.
- A route, an arrival time and a search are no part of the map service. PLAN-11 builds them from the same extract.
- The map is not live. A build is a file that does not change, and a new build takes its place about once a month (N-14).

### 3.2 The area

- The map covers what the extract of the country covers.
- One file of the repository names the extract. It can also name a rectangle that cuts the build, and it names none now.
- The reason: the governorate is not in the repository, a trip may end anywhere on the covered map (the default of `Q-29`), and the whole extract is small.
- A change of the area is a change of that file and a new build.

### 3.3 Sources and credits

| What | From where | What it asks for |
| --- | --- | --- |
| The map data | The extract of Syria of OpenStreetMap, as Geofabrik publishes it | The credit of OpenStreetMap. Licence ODbL |
| The sea, and the world at the smallest scales | The sources that Planetiler fetches by itself | What their pages say. The guide lists it |
| The schema of the tiles | OpenMapTiles, as the profile of Planetiler builds it | The credit of OpenMapTiles |
| The tools | Planetiler and Martin, as container images | Nothing on the map |
| The font | The two files of the apps (D-119) | Their licence is in the apps already |

- The credit line of every map is `© OpenMapTiles © OpenStreetMap contributors`. It replaces the line that names OpenStreetMap alone, in the specification and in `taxi_maps`.
- The style is this project's own work. No layer, no list of colours and no file of another style is copied into it.
- The agent reads the licence of each source and of each tool on its own page. This table is no legal advice.

### 3.4 The build

- Planetiler builds the tiles with its profile for OpenMapTiles, from zoom 0 to zoom 14 (N-14), with the names in Arabic and in English beside the name of the map data.
- A name is never made by a machine: no transliteration, and no names from another service.
- One build is one MBTiles file. Its name carries the date of the map data, and that name is the identifier of the build.
- Beside the file stands the record of the build: the versions and the digests of the tools, each source with its size and its hash, the options, the time, the size, the number of tiles of each zoom, and the results of the checks of §3.9.
- A source is downloaded once and kept. A file that a person put there by hand is taken when its checksum is right, because a download can be slow or fail where the owner works.
- One command builds. Nobody types the options of Planetiler by hand.

### 3.5 Fonts

- The map uses the font of the apps, from the same two files: the regular one and the semi-bold one. The files are not copied.
- The service makes the glyphs from them. No glyph file is built ahead and none is committed.
- These letters must have a glyph in both files, and a check of the pipeline proves it: every letter of the Arabic alphabet in each of its forms, with the letters of the hamza, the marks of the vowels and the ligatures of lam with alef; the digits of both kinds; the Latin letters of English; and the signs of a list that the tool holds.
- A letter outside this list that a name of the tiles uses is reported by the build, with the number of names that need it. It does not stop a build.

### 3.6 The style

- One source of the style stands in the repository. A tool writes two styles from it: `taxi-ar` and `taxi-en`. They differ in the names that they show, and in nothing else.
- `taxi-ar` shows the Arabic name, and the name of the map data where there is none (C-01 BR-7). `taxi-en` shows the English name, and the name of the map data where there is none.
- The style draws with areas, lines and text. It has no sprite, no picture and no pattern.
- Its look is light and calm, near the theme of the apps (D-120). Roads and their names are what a driver reads first.
- It works when a client shows the tiles of zoom 14 at larger scales, up to zoom 19.
- A person can read these things on it, at the latest from the zoom of the row:

| What | Zoom |
| --- | --- |
| The sea, the lakes and the large rivers | 5 |
| The border of the country and its name | 5 |
| Cities | 6 |
| The borders of the governorates and their names | 7 |
| Motorways and trunk roads | 7 |
| Primary roads | 9 |
| Towns | 9 |
| Secondary roads | 11 |
| An airport with its runways and its name | 11 |
| Tertiary roads | 12 |
| Villages | 12 |
| Parks and green areas | 12 |
| Quarters of a city | 13 |
| The names of main roads | 13 |
| The streets of a quarter | 14 |
| The names of streets | 15 |
| Buildings | 15 |
| The names of places that a rider names: hospital, university, school, mosque, church, hotel, market, station | 16 |

### 3.7 The service

- Martin serves the builds, the two styles and the glyphs, from one container. Its image is pinned by its digest, like the image of the database.
- A client needs one address: the style of its language. Everything else is named inside the style.
- A written style holds the public address of the service of its environment, as whole addresses (§2). The address is one value that the tool gets. On a developer's computer it is the address of that computer.
- The file of the tiles carries the credit, and the service passes it on.
- The map is public data. The service asks nobody to sign in, holds no secret, and knows nothing of a person.
- On a developer's computer only that computer reaches the service, and the database starts as before, without it.
- The pages that the service shows to people, like its catalog, are for development. PLAN-13 decides which paths reach the internet (N-16).

### 3.8 Builds and the exchange

- A new build stands beside the live one. The service takes it up without a restart.
- The exchange is one command: it writes the two styles again, with the new build inside. A client gets the new tiles with its next reading of the style. A map that is open goes on with the build that it has.
- The way back is the same command with the build before.
- At most two builds stand on a server: the live one and the one before it. The older one goes with the next build, and never during an exchange.
- No request for a style, a tile or a glyph fails because of an exchange (N-14).

### 3.9 Checks

| Check | Where it runs | What it proves |
| --- | --- | --- |
| The letters of §3.5 against the two font files | The pipeline | A name in Arabic or in English can be drawn |
| The source of the style, and the two styles as the tool writes them | The pipeline | The rule of the names, the fonts, no sprite, no address but the one of the service, every layer and field that the style reads against the list of §3.10, and every row of the table of §3.6 |
| No output in the repository | The pipeline | No tiles, no extract and no picture is tracked |
| The content of a build | After a build | Every zoom has tiles, the layers and the fields are those of the list of §3.10, a street of a city has its name, and the file carries the credit |
| The letters of the names of a build | After a build | The report of §3.5 |
| Pictures | By one command | How an engine of MapLibre draws both styles, at the places and scales of §5 |

The checks of the pipeline need no container and no download.

### 3.10 Where things live

- The repository holds the sources: the file of the area, the source of the style, the configuration of the service, the pinned images, and one tool that does every step.
- It also holds a short list of the layers and the fields that a build has. The tool writes it from the first build. The pipeline reads it for the style, and every later build is compared with it, so that a change of the schema is seen.
- Every output is outside of what git tracks: the sources that were downloaded, the builds with their records, the written styles, and the pictures.
- The tool is Python with the standard library, and it runs the two tools of others as containers. It is the same on Windows and on Linux.

### 3.11 Words

| English | Arabic |
| --- | --- |
| Map tiles | بلاطات الخريطة |
| Map style | نمط الخريطة |
| Credit line | سطر النسبة |
| Map build | بناء الخريطة |

## 4. Deliverables

| Deliverable | Must contain |
| --- | --- |
| A folder of the maps in the repository | The file of the area (§3.2), the source of the style (§3.6), the configuration of the service (§3.7), the pinned images, the list of the layers and the fields (§3.10) |
| The tool of the maps, in `tools/` | The download, the build with its record, the checks of §3.9, the writing of the styles, the start of the service, the pictures, the exchange and the way back |
| A compose file | The service on a developer's computer |
| Tests of the tool | §5. They run in a stage that exists |
| A first build on the owner's computer | The tiles of the whole extract, both styles, the pictures, and one exchange with its way back. None of it is committed |
| `packages/maps` | The credit line of §3.3, with its test |
| `docs/dev/README.md` | The maps step by step: the first build, the build of every month, the exchange and the way back, how to look at the map, what a server of the maps needs as measured here, the sources with their licences, and the messages of the new checks |
| `docs/spec/` | The credit line in `08-screens.md`, in N-15, in F-03 BR-7 and in F-08 BR-3. The words of §3.11 in the glossary. The addresses of the map service in the conventions |
| `docs/DECISIONS.md`, `docs/spec/11-open-questions.md` | Decisions as `Proposed (PLAN-10)`. New questions with the owner `Team`. `Q-29` stays as its owner left it |
| `reports/plan10-progress.md`, `reports/plan10-final-report.md` | Progress log and final report |

## 5. Acceptance criteria

| ID | Criterion | Evidence |
| --- | --- | --- |
| AC-10-a | Before the work: `main` equals `origin/main`, the merge of PLAN-09 is its ancestor, its last run is green with `apk`, the tree is clean except the two input files, Docker runs, `tools/ci.py all` passes, and the disk has 10 GB free | progress log |
| AC-10-b | The two input files are the first commit of the branch, unmodified | commit hash; empty diff against it |
| AC-10-c | First try, with the pinned images and before anything is built on them: Planetiler built the smallest extract of its guide, and Martin served its tiles, a style and the glyphs of the two font files. The progress log says what was seen: the names under which Martin publishes the two fonts; whether a picture of its renderer joins Arabic letters and runs them from right to left; whether a new file of tiles becomes a source without a restart on this computer; what the answers carry for compression and for caches; and what the service shows to people by default | progress log |
| AC-10-d | Sources: one command fetches the extract and every other source into a place that git does not track, and checks the extract against the checksum of Geofabrik. A second run fetches nothing. A broken download leaves no file that looks whole. A file that was put there by hand is taken when its checksum is right, and refused when it is not | tests of the tool; the output |
| AC-10-e | Build: one command builds the whole extract from zoom 0 to 14, with Arabic and English names, into one file whose name carries the date of the data, and writes the record of §3.4. The inputs of the build are the sources of §3.3 alone | the record; the report |
| AC-10-f | Content of the build: every zoom from 0 to 14 has tiles. Its layers and fields are those of the list of §3.10, and a build with another layer was seen to fail the check. The tile of zoom 14 with the most roads has streets with names. The file carries the credit. The report gives the share of named places and of named streets that have an Arabic name, and the share with an English name | the output of the tool; the report |
| AC-10-g | Letters: the check of §3.5 passes for both font files, and was seen to fail with a letter that the font lacks. The report of the build lists the other letters with their numbers, and no letter of §3.5 is among them | stage; the report |
| AC-10-h | Style: the two styles are written from the one source, and differ only in the names. Each check of the row of the style in §3.9 passes and was seen to fail: a name that breaks the rule, another font, a sprite, an outside address, a layer that the schema does not have, and a row of the table of §3.6 without its layer | stage; the violations tried |
| AC-10-i | Service: with the first build, the service answers for both styles with the style, the description of the tiles with the credit of §3.3, a tile, and the glyphs of both fonts for Latin, for Arabic and for the forms of Arabic letters. A written style names no address but the one that the tool was given. Only this computer reaches the service, and the database of a developer starts without it | the output of the tool |
| AC-10-j | Pictures: one command draws both styles at these views, into a folder that git ignores: the whole country, a large city at the zooms 9, 12, 14 and 16, a coast, and a river. The agent looked at every picture. In them the Arabic names are joined, run from right to left and have no empty box, every row of §3.6 can be read at its zoom, and nothing is drawn over a name. The service wrote no warning about the style, a tile or a glyph while it drew. The report says what was repaired | the pictures; the report |
| AC-10-k | Exchange: a second build stood beside the first. The exchange and the way back were each one command, while requests for a style, a tile and a glyph ran without a pause. None of them failed, and the report gives their number. The rule of the two builds has a test: a third build removes the first, and an exchange removes nothing | the output; the report |
| AC-10-l | The credit: `taxi_maps` has the line of §3.3 with its test, the four places of the specification say the same, and the description of the tiles carries it | stage `apps`; job `spec` |
| AC-10-m | Nothing that was built is in the repository: no tiles, no extract, no downloaded source, no written style and no picture is tracked, and the check of §3.9 for it was seen to fail. The repository still has exactly two font files | stage; `git ls-files` |
| AC-10-n | The tests of the tool run in a stage that exists, pass on Windows and on Linux, and need no container and no download | stage; job |
| AC-10-o | Every image and every source is in the report: its name, its version or date, its digest or hash, its size, its licence, and from where it comes. The images are pinned by digest in the repository | report |
| AC-10-p | The guide, the glossary, the conventions, the four places of the credit, the decisions and the questions are updated. The checker passes with 24 of 24 | job `spec` |
| AC-10-q | `tools/ci.py all` and `tools/ci.py apk` pass on the owner's computer, and the jobs `spec`, `server`, `apps` and `secrets` are green on the request. No secret is in the history | output; links to the runs |
| AC-10-r | Final report written. The request is merged after green checks, the run on `main` is green with `apk`, local `main` equals `origin/main`, and the tree is clean | links; `git status` |

## 6. Out of scope

| What | Plan |
| --- | --- |
| Routes, arrival times, the search and the places table. The 100 addresses and the 50 routes of N-12 and N-13 | PLAN-11 |
| The map in the apps and in the panel, the part of MapLibre for right-to-left text in a browser, markers, the pin, the view with which a map opens | PLAN-12 |
| Zones on the map | PLAN-14 |
| The test environment, the reverse proxy, the public address, the lifetime of answers in a cache, and which paths reach the internet | PLAN-13 |
| The server of the maps in production, the build of every month by itself, the copy of the files, a second copy of the service | PLAN-42 |
| The credit line in the technical file | PLAN-45 |
| A map that is cut at the governorate | `Q-29`, then a change of one file |
| Icons on the map, arrows of one-way streets, a dark style, pictures from above | Not planned. A question where a later plan needs one |
| Names from another service, and a second font | A question, with the report of the letters |
| A map that a phone keeps for a time without a network | Not planned |

## 7. Choices that the agent makes and records

Each one becomes a decision `Proposed (PLAN-10)` with its reason. A tool of others must be maintained and free for commercial use.

1. The versions of the two images, with their digests.
2. The folder of the maps in the repository and the names of its files, and where the outputs live on Windows and on Linux so that the service sees a new build.
3. The commands of the tool.
4. The options of the build beyond §3.4, and how the tool reads the date of the map data.
5. What the record of a build holds beyond §3.4, and its form.
6. The form of the source of the style, and how the two styles are written from it.
7. The layers, the colours and the sizes of the style, inside §3.6.
8. The names under which the service publishes the two fonts, and how the style names them.
9. How the tool reads the letters of the names of a build, and the forms of a letter.
10. The compose file of the service, its port, and its configuration.
11. The places of the pictures, and what draws them.
12. How the exchange is measured.
13. Which stage runs the tests of the tool.

## 8. Risks

| Risk | Handling |
| --- | --- |
| The downloads are slow or fail where the owner works | A source is fetched once and kept, a broken download is seen, and a file put there by hand is taken (§3.4). The first try uses the smallest extract |
| A font cannot draw a name, and nobody sees it before a phone shows it | The check of the letters in the pipeline, the report of every build, and pictures by an engine of MapLibre |
| The style looks wrong, and a mechanical check cannot say so | The pictures of AC-10-j, which the agent looks at. PLAN-12 sees it on a phone, and the style can change without a new build |
| The credit of the schema was missing | §3.3 puts it on every map, and the report tells PLAN-45 |
| A change of the map service breaks an old build or an old style | Both images are pinned by digest, and the record of a build names them |
| An exchange leaves a client without tiles | The build before stays until the next build, and the exchange only writes two styles (§3.8) |
| Only one person knows how the maps are built | One tool does every step, and the guide has every step (BUILD-PLAN names this risk) |
| The files of a build enter the repository by mistake | Outputs live outside of what git tracks, and a check of the pipeline looks for them |
| The whole country is more than the company needs | The extract is small. The file of the area can cut it later, and a question stands for PLAN-42 |
| The watch for new files does not work on the owner's computer | The first try finds out, and §7 item 2 chooses the place of the outputs by it |
