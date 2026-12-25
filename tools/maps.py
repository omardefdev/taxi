#!/usr/bin/env python3
"""The maps: sources, tiles, styles, routes, search, services, pictures. docs/dev/README.md says when to
use what.

Usage, from any folder:

  python tools/maps.py fetch [newest | yymmdd]   the extract of the area, the other sources, the search
                                                 data and the program of the search
  python tools/maps.py build [yymmdd]            all three parts from the newest extract that is there:
                                                 tiles, routes and search, with their checks and their
                                                 records, beside the live build
  python tools/maps.py routes [build]            the route data alone, for a build that has tiles
  python tools/maps.py search [build]            the search data alone, for a build that has tiles
  python tools/maps.py use <build> [address]     both styles and both services for this build: the first
                                                 time, at every exchange, and at the way back
  python tools/maps.py list                      the builds that are there, their parts, and the live one
  python tools/maps.py start | stop              the three services of this computer
  python tools/maps.py ask                       asks each service for everything that a client or the
                                                 server needs, and looks for the requests in the logs
  python tools/maps.py cases [file]              runs both lists of cases, or a file of one of their two
                                                 forms, against the running services
  python tools/maps.py measure                   the memory of both services and the times of 1,000
                                                 requests of each kind
  python tools/maps.py pictures [build]          draws both styles
  python tools/maps.py trial <build>             an exchange and the way back, under requests
  python tools/maps.py inspect [build]           the checks of a build once more
  python tools/maps.py layers                    writes maps/layers.json, after a wanted change
  python tools/maps.py check                     letters, styles, pins, lists of cases, and no output in
                                                 git. The pipeline runs it: no container, no download

The outputs are in maps/out, or in the folder that TAXI_MAPS_OUT names. Standard library only,
Python 3.8 or later, Windows and Linux. The search data need Python 3.14 or later.
"""

import html
import json
import os
import random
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

import map_cases
import map_fonts
import map_services
import map_sources
import map_style
import map_tiles

ROOT = Path(__file__).resolve().parent.parent
MAPS = ROOT / "maps"
OUT = Path(os.environ.get("TAXI_MAPS_OUT") or MAPS / "out").resolve()
SOURCES, TILES, STYLES, WORK, PICTURES, ROUTES, SEARCH = (
    OUT / name for name in ("sources", "tiles", "styles", "work", "pictures", "routes", "search"))
# What Planetiler wrote. It gets the name of a build after its checks.
RAW = WORK / "build.mbtiles"
FONTS = ROOT / "packages/ui/fonts"
# The address in the styles of a developer's computer: the browser and `adb reverse` know it.
ADDRESS = "http://localhost:3200"
# The same service, as the tool asks it, and the one that draws the pictures: maps/compose.yaml. Not
# `localhost`, which Windows tries with IPv6 first, and that costs two seconds each time.
SERVICE, DRAWER = "http://127.0.0.1:3200", "http://127.0.0.1:3201"
# The two services that only the server asks, and the ones that check new data.
ROUTE_SERVICE, SEARCH_SERVICE = "http://127.0.0.1:3202", "http://127.0.0.1:3203"
NEW_ROUTES, NEW_SEARCH = "http://127.0.0.1:3204", "http://127.0.0.1:3205"
ZOOMS = range(0, 15)
OPTIONS = ("--offline", "--languages=ar,en", "--transliterate=false", "--use_wikidata=false",
           "--minzoom=0", "--maxzoom=14")
DATA_TIME = "planetiler:osm:osmosisreplicationtime"
# The way of MLD, with the car profile of the image. The service says the time of the map data then.
ROUTE_STEPS = (("osrm-extract", "--profile=/opt/car.lua", "--data_version=osmosis",
                "--output=/out/work/routes/map.osrm"),
               ("osrm-partition", "/out/work/routes/map.osrm"), ("osrm-customize", "/out/work/routes/map.osrm"))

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


def has_routes(build):
    return (ROUTES / build).is_dir() and (ROUTES / (build + ".json")).is_file()


def has_search(build):
    return (SEARCH / (build + ".tar.gz")).is_file() and (SEARCH / (build + ".json")).is_file()


def require_whole(build):
    """Only a build with all three parts becomes the live one."""
    missing = ["`python tools/maps.py {} {}`".format(name, build)
               for name, has in (("routes", has_routes), ("search", has_search)) if not has(build)]
    require(not missing, "{} is not whole. Run {}".format(build, " and ".join(missing)))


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

def search_settings():
    return read_json(MAPS / "search.json")


def program():
    """The program of the search, in its place."""
    return SOURCES / search_settings()["program"]["address"].rsplit("/", 1)[-1]


def compose(*arguments, quiet=False):
    """Runs Docker Compose on maps/compose.yaml, and prints the command before it. The two services that
    only the server asks get the data of the live build."""
    for folder in (SOURCES, TILES, STYLES, ROUTES, SEARCH, WORK / "styles"):
        folder.mkdir(parents=True, exist_ok=True)
    command = ["docker", "compose", "--file", str(MAPS / "compose.yaml"), "--profile", "tool", *arguments]
    print("  " + " ".join(["docker compose --file maps/compose.yaml", *command[4:]]), flush=True)
    if shutil.which("docker") is None:
        raise MapError("'docker' is not on the path. See docs/dev/README.md")
    values = {"TAXI_MAPS_OUT": OUT.as_posix(), "TAXI_MAPS_PROGRAM": program().name,
              "TAXI_MAPS_BUILD": live()[0] or "none"}
    result = subprocess.run(command, cwd=str(ROOT), env={**os.environ, **values},
                            stdout=subprocess.PIPE if quiet else None,
                            stderr=subprocess.STDOUT if quiet else None)
    text = (result.stdout or b"").decode("utf-8", "replace")
    if result.returncode:
        raise MapError("the command ended with {}\n{}".format(result.returncode, text))
    return text


def in_container(*command, service="build", **options):
    """Runs a program of an image of the builds on the folder of the outputs, which is /out there."""
    # On Linux the files belong to the person who runs the tool, and not to root.
    user = ("--user", "{}:{}".format(os.getuid(), os.getgid())) if hasattr(os, "getuid") else ()
    entry = ("--entrypoint", command[0]) if command[0] != "openmaptiles" else ()
    return compose("run", "--rm", "--no-deps", "-T", *user, *entry, service,
                   *(command[1:] if entry else command), **options)


def images():
    """The pinned images of maps/compose.yaml: name with tag and digest."""
    return re.findall(r"^\s*image: (\S+)$", (MAPS / "compose.yaml").read_text(encoding="utf-8"), flags=re.M)


def publish(build):
    """Moves a checked build to the live one, and removes all parts of every other build.

    A container does both. Docker on Windows tells the map service nothing of a change that Windows
    makes, so the service would not see the new build and would go on with a removed one.
    """
    # At most two builds stand on a server: the live one, and the one that comes now.
    kept = live()[0] or (builds() or [None])[0]
    # Also a part whose tiles are gone.
    old = [path for folder in (TILES, ROUTES, SEARCH) if folder.is_dir() for path in sorted(folder.iterdir())
           if not path.name.startswith(".") and build_of(path) != kept]
    if old:
        in_container("rm", "-rf", *("/out/{}/{}".format(path.parent.name, path.name) for path in old), quiet=True)
        print("  removed: " + ", ".join(sorted({build_of(path) for path in old})))
    publish_routes(build)
    publish_search(build)
    in_container("mv", *("/out/work/{}.{}".format(build, kind) for kind in ("json", "mbtiles")),
                 "/out/tiles/", quiet=True)


def build_of(path):
    """The build to which a file or a folder of the outputs belongs."""
    return re.sub(r"\.(mbtiles|json|tar\.gz)$", "", path.name)


def publish_routes(build):
    """The record goes first and comes last, so that half a part never looks whole."""
    in_container("rm", "-rf", "/out/routes/{}.json".format(build), "/out/routes/{}".format(build), quiet=True)
    in_container("mv", "/out/work/routes", "/out/routes/{}".format(build), quiet=True)
    in_container("mv", "/out/work/routes.json", "/out/routes/{}.json".format(build), quiet=True)


def publish_search(build):
    in_container("rm", "-rf", "/out/search/{}.json".format(build), quiet=True)
    in_container("mv", "/out/work/search/search.tar.gz", "/out/search/{}.tar.gz".format(build), quiet=True)
    in_container("mv", "/out/work/search.json", "/out/search/{}.json".format(build), quiet=True)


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
    known = search_settings()
    places, new = map_sources.fetch_search_data(known["data"], SOURCES, newest=day == "newest")
    fetched += [places] if new else []
    tool, new = map_sources.fetch_program(known["program"], SOURCES)
    fetched += [tool] if new else []
    print("{} files are there and have the right MD5 or SHA-256, {} of them fetched now, in {:.0f} s. "
          "The extract is {}, the search data are {}, the program of the search is {}.".format(
              len(listed) + 3, len(fetched), time.monotonic() - start, extract.name, places.name, tool.name))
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
    """All three parts. Nothing of a new build is in its place before every part passed its checks."""
    began = time.monotonic()
    name = build_tiles(day)
    record = read_json(WORK / (name + ".json"))
    make_routes(name, record)
    make_search(name)
    publish(name)
    sizes = part_sizes(name)
    print("\n{} is there: tiles {:.1f} MB, routes {:.1f} MB, search {:.1f} MB, in {:.0f} s. "
          "`python tools/maps.py use {}` makes it the live one.".format(
              name, *(size / 1e6 for size in sizes), time.monotonic() - began, name))
    return name


def build_tiles(day):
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
    return name


def part_sizes(build):
    """The bytes of the tiles, of the routes and of the search. A part that is not there has none."""
    return [read_json(folder / (build + ".json"))["bytes"] if (folder / (build + ".json")).is_file() else 0
            for folder in (TILES, ROUTES, SEARCH)]


# --- The route data

def extract_of(record):
    """The extract that the record of the tiles names. Another file is refused."""
    source = next(one for one in record["sources"] if one["address"].endswith(".osm.pbf"))
    path = SOURCES / source["address"].rsplit("/", 1)[-1]
    day = re.search(r"\d{6}", path.name).group(0)
    require(path.is_file(), "the extract {} of {} is not there. `python tools/maps.py fetch {}` gets it, "
                            "as long as its host keeps it".format(path.name, record["build"], day))
    require(map_sources.digest(path) == source["md5"], "{} is not the extract of {}: its MD5 is not {}".format(
        path, record["build"], source["md5"]))
    return path, source


def peak_of(text):
    """The most memory of a step, in bytes, as the tool or the container says it."""
    found = re.findall(r"(?:RAM: peak bytes used|peak memory): (\d+)", text)
    return int(found[-1]) if found else 0


def emptied(folder):
    if folder.exists():
        shutil.rmtree(str(folder))
    folder.mkdir(parents=True)


def make_routes(build, record):
    """The three steps of OSRM and the checks. What they made stays in `work` until it is published."""
    print("\nThe route data of {}:".format(build))
    extract, source = extract_of(record)
    folder, steps = WORK / "routes", []
    emptied(folder)
    for name, *options in ROUTE_STEPS:
        inside = ["/out/sources/" + extract.name] if name == "osrm-extract" else []
        start = time.monotonic()
        text = in_container(name, *options, *inside, service="build-routes", quiet=True)
        steps.append({"step": name, "options": [*options, *inside], "seconds": round(time.monotonic() - start, 1),
                      "peak_memory": peak_of(text)})
        print("  {step}: {seconds} s, at most {} MB of memory".format(steps[-1]["peak_memory"] // 1000000, **steps[-1]))
    listed = re.findall(r"^(required|optional) (\.osrm\S*)$",
                        in_container("osrm-routed", "--list-inputs", service="build-routes", quiet=True), flags=re.M)
    needed = {"map" + kind: how for how, kind in listed}
    missing = [name for name, how in needed.items() if how == "required" and not (folder / name).is_file()]
    require(needed and not missing, "the steps made no {}".format(", ".join(missing) or "files that the service needs"))
    for path in list(folder.iterdir()):
        if path.name not in needed:  # For another step, or for another algorithm.
            path.unlink()
    files = sorted(path for path in folder.iterdir())
    for path in files:  # OSRM closes one of them, and on Linux the service is not the person who built.
        path.chmod(0o644)
    checks = check_new("check-routes", NEW_ROUTES, record["map_data"])
    write_json(WORK / "routes.json", {
        "build": build,
        "map_data": record["map_data"],
        "built": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "tools": [image for image in images() if "osrm" in image][:1] + ["Python " + sys.version.split()[0]],
        "profile": "/opt/car.lua of the image, unchanged",
        "sources": [source],
        "steps": steps,
        "seconds": round(sum(step["seconds"] for step in steps)),
        "bytes": sum(path.stat().st_size for path in files),
        "files": {path.name: map_sources.digest(path, "sha256") for path in files},
        "checks": checks,
    })


# --- The search data

def make_search(build):
    """The import of Photon, packed into one archive, and the checks."""
    print("\nThe search data of {}:".format(build))
    known = search_settings()
    files = map_sources.search_files(SOURCES, known["data"])
    require(files, "the search data are not there. Run `python tools/maps.py fetch`")
    source, tool = files[0], known["program"]
    md5 = map_sources.written_md5(map_sources.mark_of(source))
    require(md5 is not None and map_sources.digest(source) == md5, "{} is not the file of its host: its MD5 is not {}"
            .format(source, md5))
    require_program()
    emptied(WORK / "search")
    lines = WORK / "search" / "places.jsonl"
    map_sources.unpack(source, lines)
    with open(str(lines), encoding="utf-8") as file:
        day = json.loads(file.readline())["content"]["data_timestamp"]
    options = ["/out/work/search/places.jsonl", "/out/work/search/search.tar.gz", known["country"],
               ",".join(known["languages"]), *(["spellings"] if known["arabic_spellings"] else [])]
    start = time.monotonic()
    text = in_container("sh", "/maps/import.sh", "/out/sources/" + program().name, *options,
                        service="build-search", quiet=True)
    seconds = round(time.monotonic() - start, 1)
    lines.unlink()
    archive = WORK / "search" / "search.tar.gz"
    found = re.search(r"Finished import of (\d+) photon documents", text)
    require(archive.is_file() and found, "the import made no archive:\n" + text)
    places = int(found.group(1))
    print("  {:,} places of {} in {} s, at most {} MB of memory, {:.1f} MB".format(
        places, source.name, seconds, peak_of(text) // 1000000, archive.stat().st_size / 1e6))
    checks = check_new("check-search", NEW_SEARCH, day)
    write_json(WORK / "search.json", {
        "build": build,
        "map_data": day,
        "built": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%SZ"),
        "tools": ["{name} {version}, SHA-256 {sha256}".format(**tool)]
                 + [image for image in images() if "temurin" in image][:1] + ["Python " + sys.version.split()[0]],
        "sources": [{"name": known["data"]["name"], "address": known["data"]["page"] + source.name,
                     "bytes": source.stat().st_size, "md5": md5, "licence": known["data"]["licence"]}],
        "country": known["country"],
        "languages": known["languages"],
        "arabic_spellings": known["arabic_spellings"],
        "options": options,
        "places": places,
        "seconds": seconds,
        "peak_memory": peak_of(text),
        "bytes": archive.stat().st_size,
        "sha256": map_sources.digest(archive, "sha256"),
        "checks": checks,
    })


def require_program():
    tool = search_settings()["program"]
    require(program().is_file(), "the program of the search is not there. Run `python tools/maps.py fetch`")
    require(map_sources.digest(program(), "sha256") == tool["sha256"],
            "{} is not the program whose SHA-256 is in maps/search.json. Remove it and run `fetch`".format(program()))


def check_new(service, address, day):
    """Starts a service on data in `work`, and runs its list."""
    try:
        try:
            compose("up", "--detach", "--wait", service, quiet=True)
        except MapError:
            compose("logs", "--no-log-prefix", "--tail", "20", service)
            raise
        wait_until_ready(service, address, day)
        return run_list(address, service.endswith("routes"))
    finally:
        compose("rm", "--stop", "--force", service, quiet=True)


def build_routes(build=None):
    build = chosen(build)
    make_routes(build, read_json(TILES / (build + ".json")))
    publish_routes(build)
    say_part(build, "routes", ROUTES)


def build_search(build=None):
    build = chosen(build)
    make_search(build)
    publish_search(build)
    say_part(build, "search", SEARCH)


def say_part(build, name, folder):
    print("\n{} has its part `{}`: {:.1f} MB.{}".format(
        build, name, read_json(folder / (build + ".json"))["bytes"] / 1e6,
        " `python tools/maps.py start` gives it to a running service." if build == live()[0] else ""))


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
    """The exchange. It writes two files, starts the two services of the server again, and removes nothing."""
    build = chosen(build)
    require_whole(build)
    before, address_before = live()
    address = (address or address_before or ADDRESS).rstrip("/")
    if not re.fullmatch(r"https?://[^\s/]+(/[^\s]*)?", address):
        raise MapError("the address of the service is a whole one, like https://example.org/map")
    running = answers(SERVICE + "/health")
    if running:
        wait_until(lambda: answers("{}/{}".format(SERVICE, build)),
                   "the service does not know {} after 30 s. Run `stop` and `start`".format(build))
    write_styles(STYLES, build, address)
    if running:
        serve(build)
    print("Both styles name {} at {}. {}".format(build, address, "Before it was {}: `use {}` is the way back."
                                                 .format(before, before) if before not in (None, build) else ""))


def show_list():
    current = live()[0]
    for build in builds():
        record = read_json(TILES / (build + ".json"))
        parts = ["{} {:.1f} MB".format(name, size / 1e6) if size else "no " + name
                 for name, size in zip(("tiles", "routes", "search"), part_sizes(build))]
        print("{} {:28} {}, built {}".format(
            "live" if build == current else "    ", build, ", ".join(parts), record["built"]))
    if not builds():
        print("There is no build yet.")


def start():
    build = live()[0]
    if build not in builds():
        raise MapError("no style names a build that is there. Run `use <build>` first")
    require_whole(build)
    require_program()
    compose("up", "--detach", "--wait", "service")
    serve(build)
    print("Look at the map: {}/?tab=styles&style=taxi-ar#map=13/33.5138/36.2765\n"
          "The styles: {}\nFor the server: routes at {}, search at {}".format(
              ADDRESS, " ".join("{}/style/{}".format(ADDRESS, name) for name in map_style.STYLES),
              ROUTE_SERVICE, SEARCH_SERVICE))


def serve(build):
    """Starts the route service and the search service on the live build, and waits for both."""
    compose("up", "--detach", "--wait", "--force-recreate", "routes", "search")
    wait_until_ready("routes", ROUTE_SERVICE, read_json(ROUTES / (build + ".json"))["map_data"])
    wait_until_ready("search", SEARCH_SERVICE, read_json(SEARCH / (build + ".json"))["map_data"])


def day_of(service, address):
    """The time of the data that a service has, by a real question to it, or None while it starts."""
    try:
        if service.endswith("routes"):
            return map_services.day_of_routes(address, DAMASCUS[::-1])
        return map_services.day_of_search(address)
    except map_services.Refused:
        return None


def wait_until_ready(service, address, day):
    """A container that runs is not enough: the service answers, and has the data of its build."""
    wait_until(lambda: map_services.same_time(day_of(service, address), day),
               "the service `{0}` does not answer with the data of {1} after 120 s. Its log: "
               "docker compose -f maps/compose.yaml --profile tool logs {0}".format(service, day), seconds=120)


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
    ask_for_the_server(build)
    for service, inside in (("service", "3200"), ("routes", "5000"), ("search", "2322")):
        port = compose("port", service, inside, quiet=True).strip()
        require(port.startswith("127.0.0.1:"), "other computers reach `{}` at {}".format(service, port))
        print("  only this computer reaches `{}`: {}".format(service, port))
    ask_the_logs()


def ask_for_the_server(build):
    """What the server asks of the two other services, and whose data they have (PLAN-11 AC-11-h)."""
    labels = compose("ps", "--format", "json", "routes", "search", quiet=True)
    for service, folder, address in (("routes", ROUTES, ROUTE_SERVICE), ("search", SEARCH, SEARCH_SERVICE)):
        day, record = day_of(service, address), read_json(folder / (build + ".json"))
        require(day is not None, "the service `{}` does not answer. Run `start`".format(service))
        require(map_services.same_time(day, record["map_data"]) and labels.count("taxi.maps.build=" + build) == 2,
                "the service `{}` has other data than {}. Run `start`".format(service, build))
        print("  {}: the data of {}, of {}".format(service, build, day))
    trip = map_cases.read(MAPS / "route-cases.csv").rows[0]
    places = [(trip["from_lat"], trip["from_lng"]), (trip["to_lat"], trip["to_lng"])]
    found = map_services.route(ROUTE_SERVICE, places)
    require(found, "the route service finds no road for the first trip of the list")
    print("  routes: a route of {:.1f} km and {:.0f} minutes".format(found[0] / 1000, found[1] / 60))
    times = map_services.travel_times(ROUTE_SERVICE, [places[0]] * 100, places[1])
    require(len(times) == 100 and None not in times, "the route service has no travel times from 100 places")
    print("  routes: travel times from 100 places in one request")
    known, case = search_settings(), map_cases.read(MAPS / "search-cases.csv").rows[0]
    for language in known["languages"]:
        found = map_services.search(SEARCH_SERVICE, known, case["text"], language)
        require(found, "the search service finds nothing for the first case of the list")
        near = map_services.reverse(SEARCH_SERVICE, known, found[0][1:], language)
        require(near, "the search service has no address for a place that it found itself")
        print("  search: {} places for a text in `{}`, and the address of the first one".format(len(found), language))


# A place and a text that nothing else has. They must not be in a log of the two services.
PLANTED, PLANTED_TEXT = (33.517483, 36.291357), "zmrdh qasr 730519"


def logs_of_the_services():
    """What the two services of the server have written, also into files of their own."""
    return {"routes": compose("logs", "--no-color", "routes", quiet=True),
            "search": compose("logs", "--no-color", "search", quiet=True) + compose(
                "exec", "-T", "search", "sh", "-c", "find /data /tmp -name '*.log' -exec cat {} +", quiet=True)}


def ask_the_logs():
    """100 requests to each of the two services, and then a look into their logs."""
    known = search_settings()
    nowhere = (34.517483, 33.291357)  # In the sea: it has no road, and that is another answer.
    for number in range(100):
        language = (*known["languages"], "xx")[number % 3]  # The last one is refused.
        try:
            if number % 2:
                map_services.route(ROUTE_SERVICE, [PLANTED, nowhere if number % 3 else (33.5, 36.3)])
                map_services.search(SEARCH_SERVICE, known, PLANTED_TEXT, language, position=PLANTED)
            else:
                map_services.travel_times(ROUTE_SERVICE, [PLANTED, nowhere], PLANTED)
                map_services.reverse(SEARCH_SERVICE, known, PLANTED, language)
        except map_services.Refused:
            require(language == "xx", "a request with planted values has no answer")
    for service, text in logs_of_the_services().items():
        found = [planted for planted in ("517483", "291357", "33.51", "36.29", "zmrdh", "qasr", "730519")
                 if planted in text]
        require(text and not found, "the log of `{}` has something of a request, or nothing at all: {}".format(
            service, found))
        print("  {}: 100 requests with planted values, and none of them in its log of {} lines".format(
            service, len(text.splitlines())))
    text = compose("exec", "-T", "routes", "sh", "-c",
                   "touch /maps/routes/written 2>/dev/null && echo written || echo refused", quiet=True)
    require("refused" in text, "the route service can write into its data")
    print("  routes: it cannot write into its data")


# --- The two lists of cases

def questions(form, routes=ROUTE_SERVICE, search=SEARCH_SERVICE):
    """The question of a case to the running services, or to the ones that check new data."""
    known = search_settings()
    if form == map_cases.ROUTES:
        return lambda start, end: map_services.route(routes, [start, end])
    return lambda text, language, position: map_services.search(search, known, text, language, position=position)


def run_list(address, of_routes):
    """The check of a new part (PLAN-11 section 3.13)."""
    cases = map_cases.read(MAPS / ("route-cases.csv" if of_routes else "search-cases.csv"))
    report, problems = map_cases.report(cases, questions(cases.form, address, address), letters=True)
    print("\n".join("    " + line for line in map_cases.lines_of(report)))
    require(not problems, "\n  ".join(["the list of cases does not pass, so the part is no part yet:", *problems]))
    return report


def cases(path=None):
    """Both lists, or a file of the company, against the running services."""
    problems = []
    for path in [Path(path)] if path else [MAPS / "route-cases.csv", MAPS / "search-cases.csv"]:
        require(path.is_file(), "there is no file {}".format(path))
        listed = map_cases.read(path)
        print("{}, {} cases:".format(path.name, len(listed.rows)))
        report, found = map_cases.report(listed, questions(listed.form), letters=True)
        print("\n".join("  " + line for line in map_cases.lines_of(report)))
        problems += ["{}: {}".format(path.name, problem) for problem in found]
    require(not problems, "\n  ".join(["not every case passed:", *problems]))


# --- The measures

def memory_of(service):
    """The memory of a running service in bytes, as Docker counts it: without files that can go."""
    text = compose("exec", "-T", service, "cat", "/sys/fs/cgroup/memory.current", "/sys/fs/cgroup/memory.stat",
                   quiet=True)
    return int(text.split()[0]) - int(re.search(r"^inactive_file (\d+)$", text, flags=re.M).group(1))


def times_of(question, count=1000):
    """The middle time in milliseconds, and the one below which 95 of 100 stay."""
    taken = []
    for number in range(count):
        start = time.perf_counter()
        question(number)
        taken.append(1000 * (time.perf_counter() - start))
    taken.sort()
    return taken[len(taken) // 2], taken[len(taken) * 95 // 100]


def measure():
    """Starts both services again, so that "at rest" means the same each time (PLAN-11 AC-11-u)."""
    build = live()[0]
    require(build in builds(), "there is no live build. Run `use <build>` first")
    require_whole(build)
    serve(build)
    time.sleep(10)
    rest = {service: memory_of(service) for service in ("routes", "search")}
    chance, known = random.Random(11), search_settings()
    trips, texts = (map_cases.read(MAPS / name).rows for name in ("route-cases.csv", "search-cases.csv"))

    def near(row, side, by=0.02):
        return row[side + "lat"] + chance.uniform(-by, by), row[side + "lng"] + chance.uniform(-by, by)

    def table(number):
        row = trips[number % len(trips)]
        map_services.travel_times(ROUTE_SERVICE, [near(row, "from_") for _ in range(100)], near(row, "from_"))

    def text_of(number):
        row = texts[number % len(texts)]
        map_services.search(SEARCH_SERVICE, known, row["text"], row["language"], position=near(row, ""))

    for title, question in (
            ("a route", lambda number: map_services.route(
                ROUTE_SERVICE, [near(trips[number % len(trips)], side) for side in ("from_", "to_")])),
            ("travel times from 100 places", table), ("a search", text_of),
            ("the address of a point", lambda number: map_services.reverse(
                SEARCH_SERVICE, known, near(trips[number % len(trips)], "to_"), "ar"))):
        print("  1,000 requests for {}: the middle one {:.1f} ms, 95 of 100 below {:.1f} ms".format(
            title, *times_of(question)))
    for service in ("routes", "search"):
        print("  {}: {:.0f} MB of memory at rest, {:.0f} MB after the requests".format(
            service, rest[service] / 1e6, memory_of(service) / 1e6))
    print("  on the disk: tiles {:.1f} MB, routes {:.1f} MB, search {:.1f} MB".format(
        *(size / 1e6 for size in part_sizes(build))))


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

def pauses(times, starts):
    """The longest time between two answers, for each exchange. `times` are the moments of the answers."""
    ends = [*starts[1:], float("inf")]
    return [max([after - before for before, after in zip(times, times[1:]) if start <= after < end] or [float("inf")])
            for start, end in zip(starts, ends)]


def trial(other):
    """Goes to another build and back, while clients ask without a pause (PLAN-10 AC-10-k)."""
    first, other = live()[0], chosen(other)
    require(first in builds() and other != first, "the trial needs a live build and another one")
    require_whole(other)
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

    heard, starts, known = {"routes": [], "search": []}, [], search_settings()
    trip = map_cases.read(MAPS / "route-cases.csv").rows[0]
    start, end = (trip["from_lat"], trip["from_lng"]), (trip["to_lat"], trip["to_lng"])

    def server(service):
        """Asks one of the two services as the server does. They may be away for a moment."""
        while not over.is_set():
            try:
                if service == "routes":
                    map_services.route(ROUTE_SERVICE, [start, end], seconds=1)
                else:
                    map_services.reverse(SEARCH_SERVICE, known, start, "ar", seconds=1)
                heard[service].append(time.monotonic())
            except map_services.Refused:
                pass
            time.sleep(0.02)

    clients = [threading.Thread(target=client, args=(name,)) for name in map_style.STYLES for _ in range(2)]
    clients += [threading.Thread(target=open_map, args=(build,)) for build in (first, other)]
    clients += [threading.Thread(target=server, args=(service,)) for service in heard]
    for one in clients:
        one.start()
    try:
        for build in (None, other, first):
            if build:
                starts.append(time.monotonic())
                use(build)
            time.sleep(5)
    finally:
        over.set()
        for one in clients:
            one.join()
    print("{:,} requests ({}), {} failed.".format(sum(done.values()), ", ".join(
        "{} {:,}".format(kind, count) for kind, count in sorted(done.items())), len(failures)))
    for service, times in heard.items():
        print("{}: {:,} answers. The longest time without one: {}.".format(service, len(times), ", ".join(
            "{:.1f} s at the {}".format(pause, title)
            for pause, title in zip(pauses(times, starts), ("exchange", "way back")))))
    require(not failures, "\n  ".join(failures[:20]))
    require(other in seen and seen[-1] == first, "the clients did not see both changes: {}".format(seen))


# --- The checks of the pipeline

# Everything that git may track in maps/. The rest of what the tool makes stays outside.
KEPT = {"area.json", "compose.yaml", "drawer.yaml", "import.sh", "layers.json", "martin.yaml", "route-cases.csv",
        "search-cases.csv", "search.json", "sources.json", "style.json"}
BUILT = re.compile(r"\.(mbtiles|pmtiles|pbf|parquet|mvt|part|jar|zst|jsonl|gz|osrm(\.\w+)*)$", flags=re.I)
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
        elif BUILT.search(path):
            yield "{} is tracked, but tiles, map data and the program of the search stay outside of git".format(path)
    found = sorted(path for path in tracked if path.lower().endswith(FONT_KINDS))
    if found != sorted(fonts):
        yield "the repository has other font files than the two of the apps: {}".format(found)


def pin_problems(names):
    for name in names:
        if not re.fullmatch(r"[a-z0-9./-]+:[A-Za-z0-9._-]+@sha256:[0-9a-f]{64}", name):
            yield "maps/compose.yaml does not pin {} by its digest".format(name)


def program_problems(known):
    """The program of the search is no image, so its hash is its pin."""
    tool = known["program"]
    if not re.fullmatch(r"[0-9a-f]{64}", tool.get("sha256", "")):
        yield "maps/search.json does not pin the program of the search by its SHA-256"
    if not re.fullmatch(r"https://\S+/{0}/\S+-{0}\.jar".format(re.escape(tool["version"])), tool["address"]):
        yield "the address of the program of the search does not have its version {}".format(tool["version"])


def list_problems(folder):
    """The form, the numbers and the kinds of the two lists."""
    for name, form, look_at in (("search-cases.csv", map_cases.SEARCH, map_cases.problems_of_search),
                                ("route-cases.csv", map_cases.ROUTES, map_cases.problems_of_routes)):
        try:
            listed = map_cases.read(folder / name)
        except (map_cases.CaseError, OSError) as problem:
            yield str(problem)
            continue
        if listed.form != form:
            yield "{} has the columns of the other list".format(name)
            continue
        for problem in look_at(listed):
            yield "{}: {}".format(name, problem)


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
                *tracked_problems(tracked, fonts), *pin_problems(images()), *program_problems(search_settings()),
                *list_problems(MAPS), *credit_problems((ROOT / "packages/maps/lib/src/map_credit.dart").read_text(encoding="utf-8"))]
    if problems:
        raise MapError("\n  ".join(["{} problems:".format(len(problems)), *problems]))
    print("maps.py: {} letters and signs in both fonts, both styles, the pins, both lists of cases, no output "
          "in git".format(len(map_fonts.required())))


COMMANDS = {"fetch": (fetch, 0, 1), "build": (build, 0, 1), "routes": (build_routes, 0, 1),
            "search": (build_search, 0, 1), "use": (use, 1, 2), "list": (show_list, 0, 0), "start": (start, 0, 0),
            "stop": (stop, 0, 0), "ask": (ask, 0, 0), "cases": (cases, 0, 1), "measure": (measure, 0, 0),
            "pictures": (pictures, 0, 1),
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
    except (MapError, map_cases.CaseError, map_sources.SourceError, map_style.Unknown) as problem:
        sys.exit("maps.py: {}".format(problem))
    except map_services.Refused as problem:
        sys.exit("maps.py: a service gave no answer that counts: {}. Run `start`, or read its log".format(problem))


if __name__ == "__main__":
    main(sys.argv[1:])
