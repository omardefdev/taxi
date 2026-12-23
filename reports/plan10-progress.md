# PLAN-10 — Progress log

| | |
| --- | --- |
| Start | 2026-12-23 23:51, Damascus time |
| Branch | `plan-10-map-tiles`, from `f63fa7f` |
| Input commit (AC-10-b) | `9c115b9` |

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
| P-13 | Report written. The merge follows |

## P-0 Preflight (AC-10-a)

- `main` equals `origin/main` at `f63fa7f`, the merge of PLAN-09. `git status` showed only the two input files. There is no branch `owner-decisions-before-plan-10`, here or on the host.
- The run of `f63fa7f` is green in all five jobs, with `apk`: <https://github.com/omardefdev/taxi/actions/runs/51425053162>.
- Python 3.15.3, `gh` signed in. `flutter --version` shows the pinned 3.50.3.
- Docker 29.9.3 (Docker Desktop, Linux containers) runs. It keeps its data in `/var/lib/docker` of its own Linux machine, and may use 15.5 GiB of memory and 32 processors.
- The disk has 587 GB free.
- `python tools/ci.py all` passed before any change: `spec` 0 s, `server` 119 s, `apps` 41 s.
- Containers of another project of the owner run on this computer, also a Martin. They hold the ports 80, 443, 5432, 8080, 8081 and 8443 to 8445. This plan leaves them alone and takes none of these ports.

## P-1 Branch and input commit

- `9c115b9` holds the two input files, unmodified.

## P-2 First try of the two tools (AC-10-c)

| Image | Digest | Size |
| --- | --- | --- |
| `ghcr.io/onthegomap/planetiler:0.11.2`, of 2026-12-08 | `sha256:8700aa6806247a3272fca820f99559ff3ec8b313bb54192edad9565c9880b3cc` | 768 MB |
| `ghcr.io/maplibre/martin:2.1.0`, of 2026-12-07 | `sha256:9c65d7f9cff64805d9cc0a1e7d36ce37e5ed525949d1c9a1ea19f8dcbc7d1493` | 126 MB |
| `ghcr.io/maplibre/martin:2.1.0-full` | `sha256:c10e14dee70550248544e5624d53d1c56b539fd909ee9eea0301cdcbaa2f3d36` | 472 MB |

**Planetiler** built Monaco in 41 s, with the downloads: 246 tiles, 413 kB. Options: `--download --area=monaco --minzoom=0 --maxzoom=14 --languages=ar,en --transliterate=false --use_wikidata=false --output=… --force`.

| Question | What was seen |
| --- | --- |
| What the file says about itself | The credit of OpenMapTiles and of OpenStreetMap with their links, the layers with their fields, and the time of the map data in `planetiler:osm:osmosisreplicationtime` |
| What it fetches by itself | The extract, 22 files of Natural Earth, only the parts of the two files of the sea and the lakes that the area needs, and from GitHub a list that weighs tiles for a statistic |
| A file that was fetched in part | **It has the size of the whole one.** Only two small files beside it say what is missing. So the tool of this plan fetches whole files itself, and lets Planetiler work without a network |
| Without a network (`--offline`, `--network none`) | The same tiles in 8 s. It needs nothing from outside |
| Checksums of the sources | Geofabrik has an `.md5` file for each extract. The two other hosts give the MD5 of a file as its `ETag`, compared with a file |

**Martin** served that file, a small style and the two font files.

| Question | What was seen |
| --- | --- |
| Names of the two fonts | `IBM Plex Sans Arabic Regular` and `IBM Plex Sans Arabic SemiBold` |
| Arabic in a picture of its renderer | Joined, from right to left, in two lines too, with digits of both kinds and beside Latin words. No empty box. So the renderer draws the pictures of P-8 |
| A new file in a folder of Windows, written by Windows | Not seen, 10 s long |
| The same file, moved into the folder by a container | A source within half a second. Its removal by a container is seen as fast |
| A new file in a volume of Docker | A source within half a second, after warnings about the half copied file |
| A changed style | Served at once |
| Compression | Tiles as they are in the file, gzip. Styles, descriptions and glyphs with brotli |
| Caches | Every answer has an `ETag`, and a repeated question gets 304. Only a tile has `cache-control: max-age=0, stale-while-revalidate=86400` |
| Other sites | Every origin may read every answer |
| Letters that the font lacks | An empty range with 200, no error |
| What it shows to people | `/catalog`, the numbers of `/_/metrics`, `/ogc`, and a web page for connections from the same computer, which inside a container is nobody. `web_ui: disable` switches the page off, `--webui enable-for-all` on for everybody, and the option wins over the file |
| Its web page | Shows a style as a map, with Arabic joined and with the credit. It asked no other host |

So the outputs live in one folder of the computer, on Windows as on Linux, and a container does the last move into the folder that Martin watches. The containers and the scratch folder of this try are gone.

## P-3 Folder, tool and sources (AC-10-d)

- `maps/` has the area, the list of the sources, the compose file with the three pinned images, and the configuration of the service. The outputs are in `maps/out/`, which git ignores.
- `fetch` brought 25 files, 985 MB, in 6 minutes: the extract `syria-261222.osm.pbf` with 85 MB in 53 s, the sea with 792 MB in 5 minutes, the rest in one minute. Each has the MD5 of its host. A second run fetched nothing, in 2 s.
- The tests play the hosts in the same process: a second run, a download that breaks three times and goes on later, a download with another MD5, a file put there by hand with the right and with a wrong MD5, a host without an MD5.

## P-4 The first build (AC-10-e, AC-10-f)

| What | Value |
| --- | --- |
| Build | `syria-2026-12-22`, from map data of 2026-12-22 21:21 UTC |
| Time and size | 37 s and 5 s for the checks. 117,645,312 bytes, 58,958 tiles |
| Tiles of the zooms 0 to 14 | 1, 1, 1, 1, 1, 1, 4, 12, 28, 92, 294, 1,042, 3,629, 12,240, 41,611 |
| Names of places | 8,035: 88.0 % with an Arabic name, 95.8 % shown in Arabic letters, 93.2 % with an English name |
| Names of streets | 3,122: 50.1 % with an Arabic name, 92.7 % shown in Arabic letters, 52.1 % with an English name |
| Tile of zoom 14 with the most roads | 14/9843/6571 in Damascus: 494 roads, 153 names of streets |
| Memory | Java with 4 GB: 40 s and 4.1 GB for the container. 2 GB: 40 s and 2.7 GB. 1 GB: 41 s and 1.9 GB. So 2 GB is fixed |

- The very first run was refused, because `maps/layers.json` did not exist and all 16 layers were new. That is the failure that AC-10-f asks for.
- A test found that the tool left the file of the tiles open. Windows would not have renamed it.

## P-5 The letters (AC-10-g)

- 298 letters, forms and signs are in both fonts.
- The names use 88 letters that the font lacks, none of them among the 298: 58 names with ş, 53 with ā, 51 with ī, 38 with ğ, 26 with ū, then Hebrew letters in at most 11 names each, Cyrillic, Syriac and Chinese ones, and four small pictures. The one Arabic letter is the alef wasla, in 2 names. The record lists them all.

## P-6 The style (AC-10-h)

- `maps/style.json` has 38 layers. Both styles are written from it.
- Eighteen violations in scratch copies outside the repository, one at a time. Each one failed `maps.py check` with its own message, and the unchanged copy passed: a letter that the font lacks, the order of the names, a Latin name in one layer, another font, a sprite, a picture on a layer, an outside address, a layer and a field that the tiles do not have, a row that begins too late, tiles, an extract, a source, a written style and a picture in git, a third font file, an image without a digest, another credit in the apps.

## P-7 The service (AC-10-i)

- `ask` passed for both styles: the style, the description with the credit, the tile 14/9843/6571 with 13 layers, and the glyphs of both fonts for Latin (193), Arabic (252) and the forms of Arabic letters (140). Only `127.0.0.1` reaches the service.
- The database of a developer started without the service, in a trial project of its own that is gone again.

## P-8 The pictures (AC-10-j)

- 13 views in both styles, 35 s for all. The service warned of nothing. With a font that does not exist the command failed with the words of the service.
- What the pictures showed, and what was repaired:

| Seen | Repair |
| --- | --- |
| The line at the Golan stood there as the border of the country. The data mark it as claimed by Israel alone | A border that only another country claims is not drawn. `Q-93` asks the rest |
| Military areas had a colour, and military airports a name | Both are gone. An airport has a name when it has a flight code |
| With the first form of that rule the airport of Deir ez-Zor lost its name, and in English the one of Damascus lost its place to a town | The flight code in place of the class, and airports before towns |
| Names of small parks hid the names of streets at zoom 14 | They begin at zoom 15 |
| Suburbs looked as large as Damascus, and most governorates had no name | The size follows the rank, and the name of a governorate moves aside for its city |

- A shadda or a vowel mark gets a place of its own beside its letter. The letters stay joined. 177 of 45,439 names have such a mark. The style cannot change it.
- The web page of the service shows both styles in a browser, with joined Arabic and the credit. It asked no other host, and its own check of the style found nothing.

## P-9 The exchange (AC-10-k)

- Second build: `syria-2026-12-21`, from the extract of the day before, in 38 s. It has the same layers and fields.
- `trial` went there and back in 15 s: 17,402 requests, none failed. Repeated with the final style: 17,448 requests, none failed.
- The first run made only 72 requests. Windows tries `localhost` with IPv6 first and loses two seconds each time, so the tool asks `127.0.0.1`.

## P-10 The credit, P-11 the documents (AC-10-l, AC-10-p)

- `taxi_maps`, its test and the four places of the specification have the new line. `maps.py check` compares `taxi_maps` with the tiles.
- Guide section 10, 4 words, the conventions section 16, 18 decisions (D-166 to D-183), 4 questions (Q-90 to Q-93). The checker passes 24 of 24.

## P-12 Pipeline (AC-10-n)

| Stage | Here | In the report of PLAN-09 |
| --- | --- | --- |
| `spec` | 0 s | |
| `server` | 129 s | 191 s |
| `apps`, now with the checks of the maps | 49 s | 80 s |
| `apk` | 45 s | 43 s |

- `server`, `apps` and `apk` ran partly at the same time. All passed.
- The request holds 34 text files. The largest new one is `tools/maps.py`. The only font files in git are the two of the apps, and no tile, extract, source, written style, map picture or glyph file is there.
- The 18 violations of P-6 were repeated against the state that was pushed. All failed again, and the good copy passed.
- On Linux the tool runs the containers as the person who calls it. Tried here with the container of the build and the user 1000: 41 s, no error, and the same 58,958 tiles as the live build, compared by a hash over all of them.
- Request <https://github.com/omardefdev/taxi/pull/12>, first run <https://github.com/omardefdev/taxi/actions/runs/51443867839>: `spec` 0:06, `server` 8:23, `apps` 2:57, `secrets` 0:06, all green.
