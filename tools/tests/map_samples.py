"""Writes small files of vector tiles for the tests of the maps."""

import gzip
import json
import sqlite3
from contextlib import closing

CREDIT = ('<a href="https://www.openmaptiles.org/" target="_blank">&copy; OpenMapTiles</a> '
          '<a href="https://www.openstreetmap.org/copyright" target="_blank">&copy; OpenStreetMap contributors</a>')
STREETS = {"transportation": [{"class": "minor"}, {"class": "primary", "ramp": 1}],
           "transportation_name": [{"class": "minor", "name": "شارع", "name:ar": "شارع بغداد"},
                                   {"class": "primary", "name": "Baghdad Street", "name:en": "Baghdad Street"}],
           "place": [{"class": "city", "name": "دمشق", "name:ar": "دمشق", "name:en": "Damascus", "rank": 2}]}


def number(value):
    data = bytearray()
    while value > 0x7F:
        data.append(value & 0x7F | 0x80)
        value >>= 7
    data.append(value)
    return bytes(data)


def part(field, data):
    return number(field << 3 | 2) + number(len(data)) + data


def tile(layers):
    """`layers` is the name of a layer to the tags of its features. A feature has no geometry here."""
    blob = b""
    for name, features in layers.items():
        keys, values, body = [], [], b""
        for tags in features:
            pairs = b""
            for key, value in tags.items():
                kind = (part(1, value.encode("utf-8")) if isinstance(value, str)
                        else number(6 << 3) + number(value * 2 if value >= 0 else -value * 2 - 1))
                for known, item in ((keys, key), (values, kind)):
                    if item not in known:
                        known.append(item)
                pairs += number(keys.index(key)) + number(values.index(kind))
            body += part(2, part(2, pairs) + number(3 << 3) + number(2))
        body = part(1, name.encode("utf-8")) + body
        body += b"".join(part(3, key.encode("utf-8")) for key in keys)
        body += b"".join(part(4, value) for value in values) + number(15 << 3) + number(2)
        blob += part(3, body)
    return gzip.compress(blob)


def write(path, zooms=range(15), layers=None, tiles=None, credit=CREDIT, day="2026-12-22"):
    """An MBTiles file with one tile of every zoom, or with `tiles`: (zoom, column, row) to layers."""
    layers = STREETS if layers is None else layers
    tiles = {(zoom, 0, 0): layers for zoom in zooms} if tiles is None else tiles
    listed = [{"id": name, "fields": {key: "String" for tags in features for key in tags}}
              for name, features in layers.items()]
    path.parent.mkdir(parents=True, exist_ok=True)
    if path.exists():
        path.unlink()
    with closing(sqlite3.connect(str(path))) as file:
        file.execute("CREATE TABLE metadata (name text, value text)")
        file.execute("CREATE TABLE tiles (zoom_level integer, tile_column integer, tile_row integer, tile_data blob)")
        file.executemany("INSERT INTO metadata VALUES (?, ?)", [
            ("attribution", credit), ("json", json.dumps({"vector_layers": listed})),
            ("planetiler:osm:osmosisreplicationtime", day + "T20:21:44Z")])
        file.executemany("INSERT INTO tiles VALUES (?, ?, ?, ?)", [
            (zoom, column, (1 << zoom) - 1 - row, tile(content))
            for (zoom, column, row), content in tiles.items()])
        file.commit()
    return path
