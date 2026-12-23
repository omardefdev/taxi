"""Reads a file of vector tiles: what it says about itself, its tiles, and the names in them.

An MBTiles file is a database of SQLite. A tile is a small binary form, the Mapbox Vector Tile 2.1,
which is read here without a package. The geometry is not read, because no check needs it.
"""

import gzip
import json
import os
import sqlite3
import struct
from collections import Counter
from concurrent.futures import ProcessPoolExecutor
from contextlib import closing
from pathlib import Path

# The names of a feature that a style may show: of the map data, Arabic, English.
NAMES = ("name", "name:ar", "name:en")
ROADS, STREET_NAMES, PLACES = "transportation", "transportation_name", "place"


def number(data, at):
    """A number of variable length, and the place behind it."""
    value = shift = 0
    while True:
        byte = data[at]
        at += 1
        value |= (byte & 0x7F) << shift
        if byte < 0x80:
            return value, at
        shift += 7


def fields(data):
    """Field number and value of a message: bytes for a part, a number for everything else."""
    at, end = 0, len(data)
    while at < end:
        key, at = number(data, at)
        kind = key & 7
        if kind == 2:
            size, at = number(data, at)
            yield key >> 3, data[at:at + size]
            at += size
        elif kind == 0:
            value, at = number(data, at)
            yield key >> 3, value
        elif kind in (1, 5):
            size = 8 if kind == 1 else 4
            yield key >> 3, data[at:at + size]
            at += size
        else:
            raise ValueError("no vector tile: a field of the kind {}".format(kind))


def value_of(data):
    for field, value in fields(data):
        if field == 1:
            return str(value, "utf-8")
        if field in (2, 3):
            return struct.unpack("<f" if field == 2 else "<d", value)[0]
        if field == 6:  # Signed: 0, -1, 1, -2, 2 are written as 0, 1, 2, 3, 4.
            return value >> 1 ^ -(value & 1)
        return bool(value) if field == 7 else value
    return None


def unpacked(blob):
    return gzip.decompress(blob) if blob[:2] == b"\x1f\x8b" else blob


def layers(blob):
    """Name to (keys, values, features) of each layer. A feature is a list of its tags."""
    found = {}
    for field, layer in fields(memoryview(unpacked(blob))):
        if field != 3:
            continue
        name, keys, values, features = None, [], [], []
        for part, value in fields(layer):
            if part == 1:
                name = str(value, "utf-8")
            elif part == 2:
                features.append(value)
            elif part == 3:
                keys.append(str(value, "utf-8"))
            elif part == 4:
                values.append(value_of(value))
        found[name] = (keys, values, features)
    return found


def tags(layer):
    """The tags of every feature of a layer."""
    keys, values, features = layer
    for feature in features:
        found = {}
        for field, value in fields(feature):
            if field == 2:
                at = 0
                while at < len(value):
                    key, at = number(value, at)
                    which, at = number(value, at)
                    found[keys[key]] = values[which]
        yield found


def open_file(path):
    # `immutable` keeps SQLite from writing files of its own beside the build. A file that stays open
    # cannot be moved on Windows, and `with` alone does not close it.
    return closing(sqlite3.connect("{}?mode=ro&immutable=1".format(Path(path).resolve().as_uri()), uri=True))


def metadata(path):
    with open_file(path) as file:
        return dict(file.execute("SELECT name, value FROM metadata"))


def layer_list(about):
    """Layer to its sorted fields, as the file says it."""
    return {layer["id"]: sorted(layer["fields"])
            for layer in json.loads(about.get("json", "{}")).get("vector_layers", [])}


def tiles_of_zooms(path):
    with open_file(path) as file:
        return dict(file.execute("SELECT zoom_level, count(*) FROM tiles GROUP BY zoom_level"))


def read_part(task):
    """The labels of some columns of one zoom, and the tile with the most roads among them."""
    path, zoom, first, last = task
    labels, busiest = set(), (0, None, 0)
    with open_file(path) as file:
        rows = file.execute("SELECT tile_column, tile_row, tile_data FROM tiles "
                            "WHERE zoom_level = ? AND tile_column BETWEEN ? AND ?", (zoom, first, last)).fetchall()
    for column, row, blob in rows:
        found = layers(blob)
        named_streets = 0
        for name, layer in found.items():
            if not any(key in NAMES for key in layer[0]):
                continue
            for item in tags(layer):
                label = tuple(item.get(key) for key in NAMES)
                if any(label):
                    labels.add((name,) + label)
                    named_streets += name == STREET_NAMES
        roads = len(found[ROADS][2]) if ROADS in found else 0
        if roads > busiest[0]:
            busiest = (roads, (zoom, column, (1 << zoom) - 1 - row), named_streets)
    return zoom, labels, busiest


def read_all(path, workers=None):
    """Zoom to its labels, and the tile with the most roads of the last zoom with its named streets."""
    tasks = []
    with open_file(path) as file:
        for zoom, count, first, last in file.execute(
                "SELECT zoom_level, count(*), min(tile_column), max(tile_column) "
                "FROM tiles GROUP BY zoom_level ORDER BY zoom_level DESC"):
            step = max(1, (last - first + 1) * 250 // count)
            tasks += [(str(path), zoom, column, min(column + step - 1, last))
                      for column in range(first, last + 1, step)]
    # Processes, because only one thread of Python computes at a time.
    workers = workers or min(os.cpu_count() or 1, 16)
    if workers == 1:
        return together(map(read_part, tasks))
    with ProcessPoolExecutor(max_workers=workers) as pool:
        return together(pool.map(read_part, tasks))


def together(parts):
    """The parts come with the deepest zoom first."""
    labels, busiest, deepest = {}, (0, None, 0), None
    for zoom, some, busy in parts:
        deepest = zoom if deepest is None else deepest
        labels.setdefault(zoom, set()).update(some)
        if zoom == deepest:
            busiest = max(busiest, busy, key=lambda item: item[0])
    return labels, busiest


def is_arabic(text):
    return any("\u0600" <= letter <= "\u06ff" or "\u0750" <= letter <= "\u077f" for letter in text or "")


def shares(labels):
    """Of the different names of places and of streets: how many are Arabic, and how many English."""
    result = {}
    for title, layer in (("places", PLACES), ("streets", STREET_NAMES)):
        found = {label[1:] for some in labels.values() for label in some if label[0] == layer}
        count = Counter()
        for name, arabic, english in found:
            count["arabic"] += bool(arabic)
            count["shown_in_arabic"] += is_arabic(arabic or name)
            count["english"] += bool(english)
        result[title] = {"names": len(found), **{key: count[key] for key in
                                                 ("arabic", "shown_in_arabic", "english")}}
    return result
