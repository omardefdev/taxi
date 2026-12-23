#!/usr/bin/env python3
"""The maps: sources, tiles, styles, service, pictures. docs/dev/README.md says when to use what.

Usage, from any folder:

  python tools/maps.py fetch [newest | yymmdd]   the extract of the area and the other sources
  python tools/maps.py build [yymmdd]            tiles from the newest extract that is there, with
                                                 their checks and their record, beside the live build
  python tools/maps.py use <build> [address]     both styles for this build: the first time, at every
                                                 exchange, and at the way back
  python tools/maps.py list                      the builds that are there, and the live one
  python tools/maps.py start | stop              the map service of this computer
  python tools/maps.py ask                       asks the service for everything that a client needs
  python tools/maps.py pictures [build]          draws both styles
  python tools/maps.py trial <build>             an exchange and the way back, under requests
  python tools/maps.py inspect [build]           the checks of a build once more
  python tools/maps.py layers                    writes maps/layers.json, after a wanted change
  python tools/maps.py check                     letters, styles, and no output in git. The pipeline
                                                 runs it: no container and no download

The outputs are in maps/out, or in the folder that TAXI_MAPS_OUT names. Standard library only,
Python 3.8 or later, Windows and Linux.
"""

import html
import json
import os
import re
import shutil
import subprocess
import sys
import threading
import time
import urllib.request
from collections import Counter
from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timezone
from pathlib import Path

import map_fonts
import map_sources
import map_style
import map_tiles

ROOT = Path(__file__).resolve().parent.parent
MAPS = ROOT / "maps"
OUT = Path(os.environ.get("TAXI_MAPS_OUT") or MAPS / "out").resolve()
SOURCES, TILES, STYLES, WORK, PICTURES = (
    OUT / name for name in ("sources", "tiles", "styles", "work", "pictures"))
# What Planetiler wrote. It gets the name of a build after its checks.
RAW = WORK / "build.mbtiles"
FONTS = ROOT / "packages/ui/fonts"
# The address in the styles of a developer's computer: the browser and `adb reverse` know it.
ADDRESS = "http://localhost:3200"
# The same service, as the tool asks it, and the one that draws the pictures: maps/compose.yaml. Not
# `localhost`, which Windows tries with IPv6 first, and that costs two seconds each time.
SERVICE, DRAWER = "http://127.0.0.1:3200", "http://127.0.0.1:3201"
ZOOMS = range(0, 15)
OPTIONS = ("--offline", "--languages=ar,en", "--transliterate=false", "--use_wikidata=false",
           "--minzoom=0", "--maxzoom=14")
DATA_TIME = "planetiler:osm:osmosisreplicationtime"

# Name, longitude, latitude, zoom. The first ones are the views of PLAN-10 AC-10-j.
DAMASCUS = (36.2765, 33.5138)
VIEWS = [("country", 38.6, 34.9, 6), *(("damascus-{}".format(zoom), *DAMASCUS, zoom) for zoom in (9, 12, 14, 16)),
         ("coast", 35.78, 35.52, 12), ("river", 40.14, 35.33, 12),
         ("world-5", 38.6, 34.9, 5), ("governorates-7", 36.9, 34.6, 7), ("airport-11", 36.51, 33.41, 11),
         ("damascus-13", *DAMASCUS, 13), ("damascus-15", *DAMASCUS, 15), ("damascus-18", 36.3065, 33.5115, 18)]
PICTURE = (1024, 768)


class MapError(Exception):
    """Something that the person who runs the tool must know. It ends the run."""


# --- Files

def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def write_text(path, text):
    """The file is the old one or the new one, never a half."""
    path.parent.mkdir(parents=True, exist_ok=True)
    part = path.with_name(path.name + ".part")
    part.write_bytes(text.encode("utf-8"))
    for attempt in range(50):
        try:
            os.replace(str(part), str(path))
            return
        except PermissionError:  # Windows, while another program reads the file.
            if attempt == 49:
                raise
            time.sleep(0.1)


def write_json(path, value):
    write_text(path, json.dumps(value, ensure_ascii=False, indent=2) + "\n")


def area():
    return read_json(MAPS / "area.json")


def builds():
    """The identifiers of the builds that are there, the newest first."""
    return sorted((path.stem for path in TILES.glob("*.mbtiles")), key=order, reverse=True)


def order(build):
    """`syria-2026-12-22-10` is newer than `syria-2026-12-22-9`."""
    return [int(part) if part.isdigit() else -1 for part in build.split("-")]


def live():
    """The build that the written styles name, and the address of the service in them."""
    found = [map_style.build_of(read_json(path)) for path in
             (STYLES / (name + ".json") for name in map_style.STYLES) if path.is_file()]
    if len(set(found)) > 1:
        raise MapError("the two styles name different builds: " + ", ".join(one[0] for one in found)
                       + ". Run `use` once more")
    return found[0] if found else (None, None)


def chosen(build):
    """The build that a command names, else the live one, else the newest."""
    build = build or live()[0] or (builds() or [None])[0]
    if build is None:
        raise MapError("there is no build yet. Run `python tools/maps.py build`")
    if build not in builds():
        raise MapError("there is no build {}. There are: {}".format(build, ", ".join(builds()) or "none"))
    return build


# --- Containers

def compose(*arguments, quiet=False, check=True):
    """Runs Docker Compose on maps/compose.yaml, and prints the command before it."""
    for folder in (SOURCES, TILES, STYLES, WORK / "styles"):
        folder.mkdir(parents=True, exist_ok=True)
    command = ["docker", "compose", "--file", str(MAPS / "compose.yaml"), "--profile", "tool", *arguments]
    print("  " + " ".join(["docker compose --file maps/compose.yaml", *command[4:]]), flush=True)
    if shutil.which("docker") is None:
        raise MapError("'docker' is not on the path. See docs/dev/README.md")
    result = subprocess.run(command, cwd=str(ROOT), env={**os.environ, "TAXI_MAPS_OUT": OUT.as_posix()},
                            stdout=subprocess.PIPE if quiet else None,
                            stderr=subprocess.STDOUT if quiet else None)
    text = (result.stdout or b"").decode("utf-8", "replace")
    if check and result.returncode:
        raise MapError("the command ended with {}\n{}".format(result.returncode, text))
    return text


def in_container(*command, **options):
    """Runs a program of the image of the build on the folder of the outputs, which is /out there."""
    # On Linux the files belong to the person who runs the tool, and not to root.
    user = ("--user", "{}:{}".format(os.getuid(), os.getgid())) if hasattr(os, "getuid") else ()
    entry = ("--entrypoint", command[0]) if command[0] != "openmaptiles" else ()
    return compose("run", "--rm", "--no-deps", "-T", *user, *entry, "build",
                   *(command[1:] if entry else command), **options)


def images():
    """The pinned images of maps/compose.yaml: name with tag and digest."""
    return re.findall(r"^\s*image: (\S+)$", (MAPS / "compose.yaml").read_text(encoding="utf-8"), flags=re.M)


def publish(build):
    """Moves a checked build to the live one, and removes every other build.

    A container does both. Docker on Windows tells the map service nothing of a change that Windows
    makes, so the service would not see the new build and would go on with a removed one.
    """
    kept = live()[0] or (builds() or [None])[0]
    old = removable(builds(), kept)
    if old:
        in_container("rm", "-f", *("/out/tiles/{}.{}".format(name, kind)
                                   for name in old for kind in ("mbtiles", "json")), quiet=True)
        print("  removed: " + ", ".join(old))
    in_container("mv", *("/out/work/{}.{}".format(build, kind) for kind in ("json", "mbtiles")),
                 "/out/tiles/", quiet=True)


def removable(there, kept):
    """At most two builds stand on a server: the live one, and the one that comes now."""
    return [name for name in there if name != kept]


# --- The commands

def fetch(day=None):
    known = area()
    start = time.monotonic()
    extract, new = map_sources.fetch_extract(known, SOURCES, day)
    fetched = [extract] if new else []
    listed = list(map_sources.other_files(map_sources.read_list(MAPS / "sources.json"), SOURCES))
    for address, target, _ in listed:
        if map_sources.fetch_file(address, target):
            fetched.append(target)
    print("{} files are there and have the right MD5, {} of them fetched now, in {:.0f} s. "
          "The extract is {}.".format(len(listed) + 1, len(fetched), time.monotonic() - start, extract.name))
    return extract


def build_arguments(known, extract, target):
    """What Planetiler gets. The folder of the outputs is /out inside the container."""
    inside = ["--osm-path=/out/sources/" + extract.name, "--download-dir=/out/sources",
              "--output=/out/work/" + target.name, "--tmpdir=/tmp/planetiler", "--force"]
    if known["bounds"]:
        inside.append("--bounds=" + ",".join(str(side) for side in known["bounds"]))
    return [*OPTIONS, *inside]


def name_of_build(known, about, there):
    """`syria-2026-12-22`, from the time of the map data. A second build of that day gets `-2`."""
    found = re.match(r"\d{4}-\d{2}-\d{2}", about.get(DATA_TIME, ""))
    if found is None:
        raise MapError("the file does not say the time of its map data")
    first = "{}-{}".format(known["name"], found.group(0))
    names = [first] + ["{}-{}".format(first, number) for number in range(2, 100)]
    return next(name for name in names if name not in there)


def build(day=None):
    known = area()
    extract = fetch(day)
    WORK.mkdir(parents=True, exist_ok=True)
    arguments = build_arguments(known, extract, RAW)
    start = time.monotonic()
    in_container("openmaptiles", *arguments)
    seconds = round(time.monotonic() - start)
    about = map_tiles.metadata(RAW)
    name = name_of_build(known, about, builds())
    print("\nThe checks of {}:".format(name))
    checks, problems = look(RAW)
    if problems:
        raise MapError("{} stays in {} and is no build yet:\n  {}".format(RAW.name, WORK, "\n  ".join(problems)))
    file = WORK / (name + ".mbtiles")
    os.replace(str(RAW), str(file))
    write_json(WORK / (name + ".json"), {
        "build": name,
        "map_data": about[DATA_TIME],
        "built": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "area": known,
        "tools": [image for image in images() if "planetiler" in image] + ["Python " + sys.version.split()[0]],
        "sources": sources_of(known, extract),
        "options": arguments,
        "seconds": seconds,
        "bytes": file.stat().st_size,
        "sha256": map_sources.digest(file, "sha256"),
        "checks": checks,
    })
    publish(name)
    print("\n{} is there: {:.1f} MB in {} s. `python tools/maps.py use {}` makes it the live one.".format(
        name, file_size(name) / 1e6, seconds, name))
    return name


def file_size(build):
    return (TILES / (build + ".mbtiles")).stat().st_size


def sources_of(known, extract):
    """Every file that went into a build, with its size and its hash."""
    listed = [(map_sources.GEOFABRIK + known["extract"].rsplit("/", 1)[0] + "/" + extract.name, extract,
               {"name": "The map data of OpenStreetMap", "licence": "ODbL 1.0"})]
    listed += map_sources.other_files(map_sources.read_list(MAPS / "sources.json"), SOURCES)
    return [{"name": entry["name"], "address": address, "bytes": path.stat().st_size,
             "md5": map_sources.written_md5(map_sources.mark_of(path)), "licence": entry["licence"]}
            for address, path, entry in listed]


def inspect(build=None):
    build = chosen(build)
    print("The checks of {}:".format(build))
    _, problems = look(TILES / (build + ".mbtiles"))
    if problems:
        raise MapError("\n  ".join(["{} is not right:".format(build), *problems]))


def layers():
    """From the file that the last build refused, else from the live build."""
    path = RAW if RAW.is_file() else TILES / (chosen(None) + ".mbtiles")
    found = map_tiles.layer_list(map_tiles.metadata(path))
    lines = ["  {}: {}".format(json.dumps(name), json.dumps(found[name])) for name in sorted(found)]
    write_text(MAPS / "layers.json", "{\n" + ",\n".join(lines) + "\n}\n")
    print("maps/layers.json has the {} layers of {}. Read the difference.".format(len(found), path.name))


def look(path):
    """The checks of the content of a build, and the report of its letters: results and problems."""
    about = map_tiles.metadata(path)
    zooms = map_tiles.tiles_of_zooms(path)
    labels, busiest = map_tiles.read_all(path)
    schema = read_json(MAPS / "layers.json") if (MAPS / "layers.json").is_file() else {}
    problems = list(content_problems(about, zooms, busiest, schema))
    texts = shown_names(labels)
    letters = map_fonts.report(texts, [map_fonts.characters(path) for path in font_files()])
    checks = {
        "tiles": {str(zoom): zooms[zoom] for zoom in sorted(zooms)},
        "layers": sorted(map_tiles.layer_list(about)),
        "busiest_tile": {"tile": "/".join(map(str, busiest[1] or ())), "roads": busiest[0],
                         "streets_with_a_name": busiest[2]},
        "names": map_tiles.shares(labels),
        "names_that_a_style_shows": len(texts),
        "letters_without_a_glyph": {map_fonts.describe(letter): count for letter, count in letters.items()},
    }
    print("  {:,} tiles, zoom {} to {}".format(sum(zooms.values()), min(zooms), max(zooms)))
    print("  the tile with the most roads is {tile}: {roads} roads, {streets_with_a_name} names of streets"
          .format(**checks["busiest_tile"]))
    for title, share in checks["names"].items():
        print("  {}: {:,} names, {} with an Arabic name, {} shown in Arabic letters, {} with an English name"
              .format(title, share["names"], *(percent(share[key], share["names"])
                                               for key in ("arabic", "shown_in_arabic", "english"))))
    few = ["{} ({})".format(map_fonts.describe(letter), count) for letter, count in list(letters.items())[:5]]
    print("  {:,} names can be shown. The font lacks {} letters that they use{}".format(
        len(texts), len(letters), ". The record lists them all, first " + ", ".join(few) if few else ""))
    return checks, problems


def percent(part, whole):
    return "{:.1f} %".format(100 * part / whole) if whole else "none"


def shown_names(labels):
    """Every text that one of the two styles can show."""
    return {arabic or name for some in labels.values() for _, name, arabic, _ in some if arabic or name} | {
        english or name for some in labels.values() for _, name, _, english in some if english or name}


def content_problems(about, zooms, busiest, schema):
    """What is wrong with a build. `schema` is maps/layers.json."""
    for zoom in ZOOMS:
        if not zooms.get(zoom):
            yield "zoom {} has no tile".format(zoom)
    credit = html.unescape(re.sub(r"<[^>]*>", "", about.get("attribution", "")))
    if credit != map_style.CREDIT:
        yield "the credit of the file is `{}`, not `{}`".format(credit, map_style.CREDIT)
    if not busiest[2]:
        yield "the tile with the most roads has no street with a name"
    found = map_tiles.layer_list(about)
    changes = ["the layer `{}` is {}".format(name, "new" if name in found else "gone")
               for name in sorted(set(found) ^ set(schema))]
    changes += ["the field `{}` of `{}` is {}".format(field, name, "new" if field in found[name] else "gone")
                for name in sorted(set(found) & set(schema)) for field in sorted(set(found[name]) ^ set(schema[name]))]
    if changes:
        yield ("maps/layers.json differs: {}. When the change is wanted, `python tools/maps.py layers` "
               "writes the list again".format(", ".join(changes)))


def write_styles(folder, build, address):
    source = map_style.read_source(MAPS / "style.json")
    texts = {name: map_style.write(source, name, address, build) for name in map_style.STYLES}
    for name, style in texts.items():
        write_json(folder / (name + ".json"), style)


def use(build, address=None):
    """The exchange. It writes two files and removes nothing."""
    build = chosen(build)
    before, address_before = live()
    address = (address or address_before or ADDRESS).rstrip("/")
    if not re.fullmatch(r"https?://[^\s/]+(/[^\s]*)?", address):
        raise MapError("the address of the service is a whole one, like https://example.org/map")
    if answers(SERVICE + "/health"):
        wait_until(lambda: answers("{}/{}".format(SERVICE, build)),
                   "the service does not know {} after 30 s. Run `stop` and `start`".format(build))
    write_styles(STYLES, build, address)
    print("Both styles name {} at {}. {}".format(build, address, "Before it was {}: `use {}` is the way back."
                                                 .format(before, before) if before not in (None, build) else ""))


def show_list():
    current = live()[0]
    for build in builds():
        record = read_json(TILES / (build + ".json"))
        print("{} {:28} {:7.1f} MB, built {}".format(
            "live" if build == current else "    ", build, record["bytes"] / 1e6, record["built"]))
    if not builds():
        print("There is no build yet.")


def start():
    if live()[0] not in builds():
        raise MapError("no style names a build that is there. Run `use <build>` first")
    compose("up", "--detach", "--wait", "service")
    print("Look at the map: {}/?tab=styles&style=taxi-ar#map=13/33.5138/36.2765\n"
          "The styles: {}".format(ADDRESS, " ".join("{}/style/{}".format(ADDRESS, name)
                                                     for name in map_style.STYLES)))


def stop():
    compose("down")


# --- Questions to the service

def get(address):
    request = urllib.request.Request(address, headers={"Accept-Encoding": "gzip"})
    try:
        with urllib.request.urlopen(request, timeout=30) as answer:
            return answer.read(), answer.headers
    except OSError as error:  # Also a status that is not 200.
        raise MapError("{}: {}".format(address, error))


def get_json(address):
    return json.loads(map_tiles.unpacked(get(address)[0]).decode("utf-8"))


def answers(address):
    try:
        get(address)
        return True
    except MapError:
        return False


def wait_until(ready, problem, seconds=30):
    end = time.monotonic() + seconds
    while not ready():
        if time.monotonic() > end:
            raise MapError(problem)
        time.sleep(0.2)


def here(address, public):
    """A public address, asked at the service of this computer."""
    return SERVICE + address[len(public):]


def glyphs_of(blob):
    """The letters that an answer with glyphs draws."""
    data = map_tiles.unpacked(blob)
    return {chr(dict(map_tiles.fields(glyph))[1])
            for part, stack in map_tiles.fields(memoryview(data)) if part == 1
            for field, glyph in map_tiles.fields(stack) if field == 3}


def ask():
    """Everything that a client asks for, with the first address alone (PLAN-10 AC-10-i)."""
    build, public = live()
    if build is None:
        raise MapError("there is no written style. Run `use <build>` first")
    tile = read_json(TILES / (build + ".json"))["checks"]["busiest_tile"]["tile"]
    credits = set()
    for name in map_style.STYLES:
        style = get_json("{}/style/{}".format(SERVICE, name))
        outside = [found for found in map_style.addresses(style)
                   if found != public and not found.startswith(public + "/")]
        require(not outside, "{} names an address outside the service: {}".format(name, outside))
        about = get_json(here(style["sources"][map_style.SOURCE]["url"], public))
        credits.add(html.unescape(re.sub(r"<[^>]*>", "", about.get("attribution", ""))))
        zoom, column, row = tile.split("/")
        address = re.sub(r"^https?://[^/]+", SERVICE, about["tiles"][0])
        blob, headers = get(address.replace("{z}", zoom).replace("{x}", column).replace("{y}", row))
        found = map_tiles.layers(blob)
        require("transportation" in found, "the tile {} has no roads".format(tile))
        print("  {}: style, description of {}, tile {} with {} layers and {:,} bytes ({})".format(
            name, build, tile, len(found), len(blob), headers.get("Content-Encoding")))
    require(credits == {map_style.CREDIT}, "the description of the tiles has the credit {}".format(credits))
    print("  the credit: " + map_style.CREDIT)
    for font in (map_style.REGULAR, map_style.SEMIBOLD):
        for title, letters in (("Latin", "Az09"), ("Arabic", "ابي٣"), ("forms of Arabic letters", "\ufe91\ufefb\ufeea")):
            blob, _ = get(SERVICE + map_style.glyph_path(font, ord(letters[0]) // 256 * 256))
            drawn = glyphs_of(blob)
            require(set(letters) <= drawn, "{} has no glyphs for {}".format(font, title))
            print("  {}: {}, {} glyphs".format(font, title, len(drawn)))
    port = compose("port", "service", "3200", quiet=True).strip()
    require(port.startswith("127.0.0.1:"), "other computers reach the service at " + port)
    print("  only this computer reaches it: " + port)


def require(right, problem):
    if not right:
        raise MapError(problem)


# --- Pictures

def pictures(build=None):
    """Draws both styles. Every word of warning of the service fails the command."""
    build = chosen(build)
    # The renderer asks its own container, whatever the address of the live styles is.
    write_styles(WORK / "styles", build, ADDRESS)
    folder = PICTURES / build
    folder.mkdir(parents=True, exist_ok=True)
    try:
        compose("up", "--detach", "--wait", "pictures")
        with ThreadPoolExecutor(max_workers=4) as pool:
            problems = [found for found in pool.map(draw, [
                (folder, name, view) for name in map_style.STYLES for view in VIEWS]) if found]
        log = compose("logs", "--no-color", "--no-log-prefix", "pictures", quiet=True)
    finally:
        compose("rm", "--stop", "--force", "pictures", quiet=True)
    log = re.sub(r"\x1b\[[0-9;]*m", "", log)
    problems += [line for line in log.splitlines() if re.search(r"\b(WARN|ERROR)\b", line)]
    require(not problems, "\n  ".join(["the pictures are not right:", *problems[:20]]))
    print("{} pictures are in {}. The service warned of nothing.".format(
        len(VIEWS) * len(map_style.STYLES), folder))


def draw(task):
    """Draws one picture. Returns the problem, or nothing."""
    folder, name, (view, longitude, latitude, zoom) = task
    try:
        blob, _ = get("{}/style/{}/static/{},{},{}/{}x{}.png".format(
            DRAWER, name, longitude, latitude, zoom, *PICTURE))
        require(blob[:4] == b"\x89PNG", "the answer for {} is no picture".format(view))
        (folder / "{}-{}.png".format(view, name)).write_bytes(blob)
    except MapError as problem:
        return str(problem)


# --- The trial of an exchange

def trial(other):
    """Goes to another build and back, while clients ask without a pause (PLAN-10 AC-10-k)."""
    first, other = live()[0], chosen(other)
    require(first in builds() and other != first, "the trial needs a live build and another one")
    done, failures, seen = Counter(), [], []
    over, lock = threading.Event(), threading.Lock()
    tile = read_json(TILES / (first + ".json"))["checks"]["busiest_tile"]["tile"]
    glyphs = map_style.glyph_path(map_style.REGULAR, 0x600)

    def asked(kind, address):
        try:
            blob, _ = get(address)
            require(blob, "an empty answer")
            with lock:
                done[kind] += 1
            return blob
        except MapError as error:
            with lock:
                done[kind] += 1
                failures.append("{}: {}".format(address, error))

    def client(name):
        """Reads the style each time, as a client that starts."""
        while not over.is_set():
            blob = asked("style", "{}/style/{}".format(SERVICE, name))
            if blob is None:
                continue
            build = map_style.build_of(json.loads(map_tiles.unpacked(blob).decode("utf-8")))[0]
            with lock:
                if not seen or seen[-1] != build:
                    seen.append(build)
            asked("description", "{}/{}".format(SERVICE, build))
            asked("tile", "{}/{}/{}".format(SERVICE, build, tile))
            asked("glyphs", SERVICE + glyphs)

    def open_map(build):
        """Goes on with the build that it has."""
        while not over.is_set():
            asked("tile", "{}/{}/{}".format(SERVICE, build, tile))

    clients = [threading.Thread(target=client, args=(name,)) for name in map_style.STYLES for _ in range(2)]
    clients += [threading.Thread(target=open_map, args=(build,)) for build in (first, other)]
    for one in clients:
        one.start()
    try:
        for build in (None, other, first):
            if build:
                use(build)
            time.sleep(5)
    finally:
        over.set()
        for one in clients:
            one.join()
    print("{:,} requests ({}), {} failed.".format(sum(done.values()), ", ".join(
        "{} {:,}".format(kind, count) for kind, count in sorted(done.items())), len(failures)))
    require(not failures, "\n  ".join(failures[:20]))
    require(other in seen and seen[-1] == first, "the clients did not see both changes: {}".format(seen))


# --- The checks of the pipeline

# Everything that git may track in maps/. The rest of what the tool makes stays outside.
KEPT = {"area.json", "compose.yaml", "drawer.yaml", "layers.json", "martin.yaml", "sources.json", "style.json"}
BUILT = (".mbtiles", ".pmtiles", ".pbf", ".parquet", ".mvt", ".part")
FONT_KINDS = (".ttf", ".otf", ".ttc", ".woff", ".woff2")


def font_files():
    return [FONTS / "IBMPlexSansArabic-Regular.ttf", FONTS / "IBMPlexSansArabic-SemiBold.ttf"]


def letter_problems(files):
    for path in files:
        for letter in map_fonts.missing(map_fonts.required(), map_fonts.characters(path)):
            yield "{} has no glyph for {}".format(path.name, letter)


def tracked_problems(tracked, fonts):
    """`tracked` are the paths of `git ls-files`, `fonts` the paths of the two font files."""
    for path in tracked:
        if path.startswith("maps/") and path[len("maps/"):] not in KEPT:
            yield "{} is tracked, but an output of the maps stays outside of git".format(path)
        elif path.lower().endswith(BUILT):
            yield "{} is tracked, but tiles and map data stay outside of git".format(path)
    found = sorted(path for path in tracked if path.lower().endswith(FONT_KINDS))
    if found != sorted(fonts):
        yield "the repository has other font files than the two of the apps: {}".format(found)


def pin_problems(names):
    for name in names:
        if not re.fullmatch(r"[a-z0-9./-]+:[A-Za-z0-9._-]+@sha256:[0-9a-f]{64}", name):
            yield "maps/compose.yaml does not pin {} by its digest".format(name)


def credit_problems(text):
    """`text` is the credit line of the apps in packages/maps."""
    if "'{}'".format(map_style.CREDIT) not in text:
        yield "packages/maps/lib/src/map_credit.dart has another credit than the tiles: {}".format(map_style.CREDIT)


def check():
    listed = subprocess.run(["git", "ls-files", "-z"], cwd=str(ROOT), stdout=subprocess.PIPE, check=True)
    tracked = listed.stdout.decode("utf-8").split("\0")[:-1]
    fonts = [path.relative_to(ROOT).as_posix() for path in font_files()]
    problems = [*letter_problems(font_files()),
                *map_style.problems(map_style.read_source(MAPS / "style.json"), read_json(MAPS / "layers.json")),
                *tracked_problems(tracked, fonts), *pin_problems(images()),
                *credit_problems((ROOT / "packages/maps/lib/src/map_credit.dart").read_text(encoding="utf-8"))]
    if problems:
        raise MapError("\n  ".join(["{} problems:".format(len(problems)), *problems]))
    print("maps.py: {} letters and signs in both fonts, both styles, no output in git".format(
        len(map_fonts.required())))


COMMANDS = {"fetch": (fetch, 0, 1), "build": (build, 0, 1), "use": (use, 1, 2), "list": (show_list, 0, 0),
            "start": (start, 0, 0), "stop": (stop, 0, 0), "ask": (ask, 0, 0), "pictures": (pictures, 0, 1),
            "trial": (trial, 1, 1), "inspect": (inspect, 0, 1), "layers": (layers, 0, 0), "check": (check, 0, 0)}


def main(arguments):
    command, least, most = COMMANDS.get(arguments[0] if arguments else "", (None, 0, 0))
    if command is None or not least <= len(arguments) - 1 <= most:
        sys.exit(__doc__)
    # Names of places are printed, also on a computer whose console has another encoding.
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    try:
        command(*arguments[1:])
    except (MapError, map_sources.SourceError, map_style.Unknown) as problem:
        sys.exit("maps.py: {}".format(problem))


if __name__ == "__main__":
    main(sys.argv[1:])
