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
