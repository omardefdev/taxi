"""The sources of the map: the extract of the area, and what maps/sources.json lists.

`tools/maps.py fetch` uses it. A file is downloaded once and kept. It gets its own name only after its
MD5 was right, and the file `<name>.md5` beside it says so. A file that a person put there by hand is
taken when its MD5 is the one of the host, or the one of an `.md5` file that the person put beside it.

The program of the search has no MD5 of a host: maps/search.json names its SHA-256, and no other file is
taken. The page of the search data lists the files of some weeks, and the newest one is found there.

Planetiler could fetch the sources too, but it keeps a file of which it needs a part with the size of
the whole one. So it works without a network, on files that this module checked.
"""

import hashlib
import json
import re
import time
import urllib.error
import urllib.parse
import urllib.request

GEOFABRIK = "https://download.geofabrik.de/"
# Files whose host has their MD5 in a file `<name>.md5`.
BESIDE = (".osm.pbf", ".jsonl.zst")
TRIES = 3
BLOCK = 1 << 20
# Some hosts refuse the name that Python gives itself.
HEADERS = {"User-Agent": "map-build/1"}


class SourceError(Exception):
    """A source is not there and cannot be fetched, or is not what its host has."""


def ask(address, method="GET", first=0):
    headers = dict(HEADERS)
    if first:
        headers["Range"] = "bytes={}-".format(first)
    return urllib.request.urlopen(urllib.request.Request(address, method=method, headers=headers),
                                  timeout=60)


def digest(path, kind="md5"):
    found = hashlib.new(kind)
    with open(str(path), "rb") as file:
        for block in iter(lambda: file.read(BLOCK), b""):
            found.update(block)
    return found.hexdigest()


def mark_of(path):
    return path.with_name(path.name + ".md5")


def written_md5(path):
    """The sum in an .md5 file, as `md5sum` and Geofabrik write it."""
    if not path.is_file():
        return None
    found = re.match(r"\s*([0-9a-fA-F]{32})\b", path.read_text(encoding="utf-8", errors="replace"))
    if found is None:
        raise SourceError("{} does not begin with an MD5".format(path))
    return found.group(1).lower()


def md5_of_host(address):
    """The MD5 that the host gives for a file, or none: in a file beside the data of OpenStreetMap,
    and else as ETag."""
    if address.startswith(GEOFABRIK) or address.endswith(BESIDE):
        with ask(address + ".md5") as answer:
            text = answer.read(4096).decode("utf-8", "replace")
    else:
        with ask(address, "HEAD") as answer:
            text = (answer.headers.get("ETag") or "").strip('"')
    found = re.match(r"\s*([0-9a-fA-F]{32})(\s|$)", text)
    return found.group(1).lower() if found else None


def download(address, part):
    """Goes on where an earlier try stopped."""
    have = part.stat().st_size if part.exists() else 0
    try:
        answer = ask(address, first=have)
    except urllib.error.HTTPError as error:
        if error.code == 416:  # The whole file is there already.
            return
        raise
    with answer:
        going_on = answer.status == 206
        expected = answer.headers.get("Content-Length")
        written = 0
        with open(str(part), "ab" if going_on else "wb") as file:
            for block in iter(lambda: answer.read(BLOCK), b""):
                file.write(block)
                written += len(block)
    if expected is not None and written != int(expected):
        raise OSError("the connection ended after {} of {} bytes".format(written, expected))


def fetch_file(address, target, sha256=None, pause=time.sleep, say=print):
    """Makes sure that `target` is the file of `address`. Returns whether something was downloaded.

    `sha256` is the hash that the repository names. Without it the MD5 of the host counts.
    """
    mark, kind = mark_of(target), "sha256" if sha256 else "md5"
    by_hand = "Put the file there by hand{}:\n  {}\n  as {}".format(
        "" if sha256 else ", with its MD5 in " + mark.name, address, target)
    known = sha256 or (written_md5(mark) if target.exists() else None)
    problem = None
    for number in range(TRIES):
        if number:
            say("  again in {} s: {}".format(5 * number, problem))
            pause(5 * number)
        try:
            wanted = known or md5_of_host(address)
            if wanted is None:
                raise SourceError("the host gives no MD5 for this file. " + by_hand)
            if target.exists():
                if digest(target, kind) != wanted:
                    raise SourceError("{} is not the file whose {} is {}. Remove it{}".format(
                        target, kind.upper(), wanted,
                        "" if sha256 else ", or the .md5 file beside it when that one is old"))
                if known is None:
                    mark.write_bytes("{}  {}\n".format(wanted, target.name).encode("utf-8"))
                return False
            target.parent.mkdir(parents=True, exist_ok=True)
            # The name holds the MD5, so a newer file of the host never goes on in an older part.
            part = target.with_name("{}.{}.part".format(target.name, wanted[:8]))
            say("  downloading " + address)
            download(address, part)
            if digest(part, kind) != wanted:
                part.unlink()
                raise OSError("the downloaded file has another " + kind.upper())
            part.replace(target)
            if not sha256:
                mark.write_bytes("{}  {}\n".format(wanted, target.name).encode("utf-8"))
            for old in target.parent.glob(target.name + ".*.part"):
                old.unlink()
            return True
        except (OSError, urllib.error.URLError) as error:
            problem = "{}: {}".format(address, error)
    raise SourceError("{} tries failed. {}\n{}".format(TRIES, problem, by_hand))


def extracts(folder, name):
    """The extracts of the area that are there, the newest first. Their names end with yymmdd."""
    found = [path for path in folder.glob(name + "-*.osm.pbf")
             if re.fullmatch(re.escape(name) + r"-\d{6}\.osm\.pbf", path.name)]
    return sorted(found, reverse=True)


def newest_day(area):
    """The day of the newest extract: the host leads from `latest` to a file with its day."""
    address = "{}{}-latest.osm.pbf".format(GEOFABRIK, area["extract"])
    with ask(address, "HEAD") as answer:
        found = re.search(r"-(\d{6})\.osm\.pbf$", urllib.parse.urlparse(answer.geturl()).path)
    if found is None:
        raise SourceError("Geofabrik did not name the day of " + address)
    return found.group(1)


def fetch_extract(area, folder, day=None, **options):
    """`day` is yymmdd, or `newest`. Without it an extract that is there is enough."""
    there = extracts(folder, area["name"])
    if day is None and there:
        day = there[0].name[len(area["name"]) + 1:][:6]
    elif day in (None, "newest"):
        try:
            day = newest_day(area)
        except (OSError, urllib.error.URLError) as error:
            raise SourceError("Geofabrik does not say which extract is the newest: {}\nPut one there by "
                              "hand, with its .md5 file, as {}-<yymmdd>.osm.pbf in {}".format(
                                  error, area["name"], folder))
    target = folder / "{}-{}.osm.pbf".format(area["name"], day)
    return target, fetch_file("{}{}-{}.osm.pbf".format(GEOFABRIK, area["extract"], day), target, **options)


def fetch_program(program, folder, **options):
    """The program of the search, whose hash is in the repository."""
    target = folder / program["address"].rsplit("/", 1)[-1]
    return target, fetch_file(program["address"], target, program["sha256"], **options)


def search_files(folder, data):
    """The files of the search data that are there, the newest first."""
    before, after = data["file"].split("{day}")
    found = [path for path in folder.glob(before + "*" + after)
             if re.fullmatch(r"\d{6}", path.name[len(before):-len(after)])]
    return sorted(found, reverse=True)


def newest_search_day(data):
    """The day of the newest file that the page of the search data lists."""
    with ask(data["page"]) as answer:
        text = answer.read().decode("utf-8", "replace")
    days = re.findall(re.escape(data["file"]).replace(re.escape("{day}"), r"(\d{6})") + r"(?![.\w])", text)
    if not days:
        raise SourceError("{} lists no file of the form {}".format(data["page"], data["file"]))
    return max(days)


def fetch_search_data(data, folder, newest=False, **options):
    """The file of the search data. One that is there is enough, unless the newest is asked for."""
    there = search_files(folder, data)
    if there and not newest:
        name = there[0].name
    else:
        try:
            name = data["file"].format(day=newest_search_day(data))
        except (OSError, urllib.error.URLError) as error:
            raise SourceError("the host does not say which search data are the newest: {}\nPut a file of {} "
                              "there by hand, with its .md5 file, in {}".format(error, data["page"], folder))
    return folder / name, fetch_file(data["page"] + name, folder / name, **options)


def unpack(source, target):
    """Reads a Zstandard file. Python has that from 3.14 on, and only a build needs it."""
    try:
        from compression import zstd
    except ImportError:
        raise SourceError("the search data need Python 3.14 or later, because they are a Zstandard file")
    try:
        with zstd.open(str(source), "rb") as packed, open(str(target), "wb") as file:
            for block in iter(lambda: packed.read(BLOCK), b""):
                file.write(block)
    except (zstd.ZstdError, EOFError) as error:
        raise SourceError("{} cannot be unpacked: {}".format(source, error))


def other_files(listed, folder):
    """Address, path and entry of every file that maps/sources.json lists."""
    for entry in listed:
        for name in entry["files"]:
            yield entry["from"] + name, folder / entry["into"] / name.rsplit("/", 1)[-1], entry


def read_list(path):
    return json.loads(path.read_text(encoding="utf-8"))
