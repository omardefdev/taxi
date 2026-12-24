"""Writes the two styles of the map from maps/style.json, and checks them.

A check does not compare the form of a layer. It asks the style the question that a renderer asks: is a
feature with these tags drawn at this zoom, and with which text? `evaluate` answers it for the few
operators that the style uses. An operator that it does not know fails the check.
"""

import json
import re
from urllib.parse import quote

CREDIT = "© OpenMapTiles © OpenStreetMap contributors"
SOURCE = "map"
REGULAR, SEMIBOLD = "IBM Plex Sans Arabic Regular", "IBM Plex Sans Arabic SemiBold"
# The style and the field of the name in its language. Without it the name of the map data is shown.
STYLES = {"taxi-ar": "name:ar", "taxi-en": "name:en"}
LAST_ZOOM = 19
# The beginning of every layer that writes a name (PLAN-12 section 3.5).
NAMES = "name-"
SMALLEST_TEXT, SMALLEST_LINE = 10, 0.5


class Unknown(Exception):
    """The style uses something that the checks cannot judge."""


def read_source(path):
    return json.loads(path.read_text(encoding="utf-8"))


def write(source, style, address, build):
    """The whole style of one language, for one address of the service and one build."""
    field = STYLES[style]
    values = dict(source["values"])
    values.update({"$name": ["coalesce", ["get", field], ["get", "name"]],
                   "$regular": [REGULAR], "$semibold": [SEMIBOLD]})

    def filled(item):
        if isinstance(item, str) and item.startswith("$"):
            if item not in values:
                raise Unknown("maps/style.json has no value " + item)
            return filled(values[item])
        if isinstance(item, list):
            return [filled(part) for part in item]
        if isinstance(item, dict):
            return {key: filled(part) for key, part in item.items()}
        return item

    layers = []
    for layer in filled(source["layers"]):
        if layer["type"] != "background":
            layer = {"id": layer["id"], "type": layer["type"], "source": SOURCE, **layer}
        layers.append(layer)
    address = address.rstrip("/")
    return {"version": 8, "name": style,
            "sources": {SOURCE: {"type": "vector", "url": "{}/{}".format(address, build)}},
            "glyphs": address + "/font/{fontstack}/{range}",
            "layers": layers}


def build_of(style):
    """The build that a written style names, and the address of the service before it."""
    address, _, build = style["sources"][SOURCE]["url"].rpartition("/")
    return build, address


def evaluate(item, zoom, tags, shape="Polygon"):
    """The value of an expression for one feature."""
    if not isinstance(item, list):
        return item
    name, *rest = item

    def value(part):
        return evaluate(part, zoom, tags, shape)

    if name == "literal":
        return rest[0]
    if name == "get":
        return tags.get(rest[0])
    if name == "has":
        return rest[0] in tags
    if name == "zoom":
        return zoom
    if name == "geometry-type":
        return shape
    if name == "!":
        return not value(rest[0])
    if name == "all":
        return all(value(part) for part in rest)
    if name == "any":
        return any(value(part) for part in rest)
    if name in ("==", "!="):
        return (value(rest[0]) == value(rest[1])) == (name == "==")
    if name == "in":
        return value(rest[0]) in value(rest[1])
    if name == "coalesce":
        return next((found for found in map(value, rest) if found is not None), None)
    if name == "case":
        for test, result in zip(rest[:-1:2], rest[1::2]):
            if value(test):
                return value(result)
        return value(rest[-1])
    if name == "match":
        asked = value(rest[0])
        for label, result in zip(rest[1:-1:2], rest[2::2]):
            if asked in (label if isinstance(label, list) else [label]):
                return value(result)
        return value(rest[-1])
    if name == "interpolate":
        return between_stops(rest[0], value(rest[1]), rest[2:], value)
    raise Unknown("the checks do not know the operator `{}`".format(name))


def between_stops(kind, at, stops, value):
    zooms, results = stops[::2], [value(result) for result in stops[1::2]]
    if at <= zooms[0]:
        return results[0]
    for low, high, first, last in zip(zooms, zooms[1:], results, results[1:]):
        if at <= high:
            base = kind[1] if kind[0] == "exponential" else 1
            part = ((at - low) / (high - low) if base == 1
                    else (base ** (at - low) - 1) / (base ** (high - low) - 1))
            return first + (last - first) * part
    return results[-1]


def texts(style, layer_name, zoom, tags, shape="Point"):
    """The texts that a style draws for a feature."""
    found = [evaluate(layer["layout"]["text-field"], zoom, tags, shape)
             for layer in style["layers"] if layer["type"] == "symbol"
             and draws(layer, layer_name, zoom, tags, shape)]
    return [text for text in found if text]


def draws(layer, layer_name, zoom, tags, shape):
    """Whether a layer draws a feature so that a person can see it."""
    if layer.get("source-layer") != layer_name:
        return False
    if not layer.get("minzoom", 0) <= zoom < layer.get("maxzoom", 24):
        return False
    if "filter" in layer and not evaluate(layer["filter"], zoom, tags, shape):
        return False
    layout, paint = layer.get("layout", {}), layer.get("paint", {})
    if layout.get("visibility") == "none":
        return False

    def number(place, name, default):
        return evaluate(place.get(name, default), zoom, tags, shape)

    if layer["type"] == "line":
        return number(paint, "line-width", 1) >= SMALLEST_LINE and number(paint, "line-opacity", 1) > 0.2
    if layer["type"] == "symbol":
        return number(layout, "text-size", 16) >= SMALLEST_TEXT and number(paint, "text-opacity", 1) > 0.2
    return shape == "Polygon" and number(paint, "fill-opacity", 1) > 0.2


AREA, LINE, POINT = "Polygon", "LineString", "Point"
NAMED = {"name": "اسم", "name:ar": "اسم عربي", "name:en": "English name"}


def of_class(*names, **more):
    return [{"class": name, **more} for name in names]


# PLAN-10 section 3.6: what a person can read, from which zoom and up to which one, as
# (layer of the tiles, form, tags). A name of a large place ends where the place fills the screen.
ROWS = [
    ("the sea and the lakes", 5, LAST_ZOOM, "water", AREA, of_class("ocean", "lake")),
    ("the large rivers", 5, LAST_ZOOM, "waterway", LINE, of_class("river")),
    ("the border of the country", 5, LAST_ZOOM, "boundary", LINE,
     [{"admin_level": 2, "maritime": 0, "disputed": 0}, {"admin_level": 2, "disputed": 1, "claimed_by": "SY;IL;JO"}]),
    ("the name of the country", 5, 6, "place", POINT, of_class("country", **NAMED)),
    ("cities", 6, 13, "place", POINT, of_class("city", **NAMED)),
    ("the borders of the governorates", 7, LAST_ZOOM, "boundary", LINE, [{"admin_level": 4, "maritime": 0}]),
    ("the names of the governorates", 7, 8, "place", POINT, of_class("state", **NAMED)),
    ("motorways and trunk roads", 7, LAST_ZOOM, "transportation", LINE, of_class("motorway", "trunk")),
    ("primary roads", 9, LAST_ZOOM, "transportation", LINE, of_class("primary")),
    ("towns", 9, 15, "place", POINT, of_class("town", **NAMED)),
    ("secondary roads", 11, LAST_ZOOM, "transportation", LINE, of_class("secondary")),
    ("the area of an airport", 11, LAST_ZOOM, "aeroway", AREA, of_class("aerodrome")),
    ("runways", 11, LAST_ZOOM, "aeroway", LINE, of_class("runway")),
    ("the name of an airport", 11, LAST_ZOOM, "aerodrome_label", POINT, of_class("international", "other", "military", iata="DAM", **NAMED)),
    ("tertiary roads", 12, LAST_ZOOM, "transportation", LINE, of_class("tertiary")),
    ("villages", 12, LAST_ZOOM, "place", POINT, of_class("village", **NAMED)),
    ("parks and green areas", 12, LAST_ZOOM, "landcover", AREA, of_class("grass", "wood")),
    ("quarters of a city", 13, 16, "place", POINT, of_class("suburb", "quarter", "neighbourhood", **NAMED)),
    ("the names of main roads", 13, LAST_ZOOM, "transportation_name", LINE,
     of_class("motorway", "trunk", "primary", "secondary", **NAMED)),
    ("the streets of a quarter", 14, LAST_ZOOM, "transportation", LINE, of_class("minor", "service")),
    ("bridges and tunnels", 14, LAST_ZOOM, "transportation", LINE,
     of_class("primary", "minor", brunnel="bridge") + of_class("primary", "minor", brunnel="tunnel")),
    ("the names of streets", 15, LAST_ZOOM, "transportation_name", LINE, of_class("minor", **NAMED)),
    ("buildings", 15, LAST_ZOOM, "building", AREA, [{}]),
    ("the places that a rider names", 16, LAST_ZOOM, "poi", POINT, [
        {**NAMED, "class": name, "subclass": more, "rank": 1} for name, more in (
            ("hospital", "hospital"), ("college", "university"), ("school", "school"),
            ("place_of_worship", "muslim"), ("place_of_worship", "christian"), ("lodging", "hotel"),
            ("grocery", "marketplace"), ("shop", "mall"), ("railway", "station"), ("bus", "bus_station"))]),
]
KINDS = {AREA: ("fill",), LINE: ("line", "symbol"), POINT: ("symbol",)}


def row_problems(style):
    for title, first, last, layer_name, shape, samples in ROWS:
        for tags in samples:
            kinds = ("symbol",) if "name" in tags else ("fill", "line")
            dark = [zoom for zoom in range(first, last + 1) if not any(
                layer["type"] in kinds and layer["type"] in KINDS[shape]
                and draws(layer, layer_name, zoom, tags, shape) for layer in style["layers"])]
            if dark:
                yield "nothing shows {} at zoom {} ({} {})".format(
                    title, dark[0], layer_name, tags.get("class", tags.get("admin_level", "")))


def name_problems(name, style):
    """Every text is the name in the language of the style, else the name of the map data."""
    own = STYLES[name]
    samples = [({"name": "data", "name:ar": "ar", "name:en": "en"}, own[-2:]),
               ({"name": "data", "name:ar" if own == "name:en" else "name:en": "other"}, "data"),
               ({own: "only"}, "only"), ({"ref": "M5", "name:latin": "latin"}, None)]
    for layer in style["layers"]:
        if layer["type"] != "symbol":
            continue
        for tags, wanted in samples:
            shown = evaluate(layer["layout"].get("text-field"), 14, tags)
            if shown != wanted:
                yield "`{}` shows {!r} in place of {!r} for {}".format(layer["id"], shown, wanted, tags)
                break


def fields_of(item):
    """Every field that an expression reads."""
    if isinstance(item, list) and len(item) == 2 and item[0] in ("get", "has"):
        yield item[1]
    elif isinstance(item, list) and item[:1] != ["literal"]:
        for part in item:
            yield from fields_of(part)
    elif isinstance(item, dict):
        for part in item.values():
            yield from fields_of(part)


def order_problems(style):
    """A line of a client goes below the first name. A client finds that layer by its beginning."""
    first = None
    for layer in style["layers"]:
        name, writes = layer["id"], layer["type"] == "symbol"
        if writes and not name.startswith(NAMES):
            yield "`{}` writes a name, and does not begin with `{}`".format(name, NAMES)
        if not writes and name.startswith(NAMES):
            yield "`{}` begins with `{}`, and writes no name".format(name, NAMES)
        if writes:
            first = first or name
        elif first:
            yield "`{}` stands above `{}`, which writes a name".format(name, first)


def addresses(item):
    if isinstance(item, str):
        yield from re.findall(r"[a-zA-Z][a-zA-Z0-9+.-]*://[^\s\"'<>]*|^//[^\s\"'<>]+", item)
    elif isinstance(item, dict):
        for part in item.values():
            yield from addresses(part)
    elif isinstance(item, list):
        for part in item:
            yield from addresses(part)


def schema_problems(style, schema):
    """`schema` is maps/layers.json: layer of the tiles to its fields."""
    for layer in style["layers"]:
        if layer["type"] == "background":
            continue
        name = layer.get("source-layer")
        if name not in schema:
            yield "`{}` reads the layer `{}`, which the tiles do not have".format(layer["id"], name)
            continue
        read = {field for part in ("filter", "layout", "paint") for field in fields_of(layer.get(part))}
        for field in sorted(read - set(schema[name])):
            yield "`{}` reads the field `{}`, which `{}` does not have".format(layer["id"], field, name)


def form_problems(style, address):
    """Areas, lines and text, in the two fonts, from one address."""
    if set(style) != {"version", "name", "sources", "glyphs", "layers"}:
        yield "the style has other parts than a name, a source, the glyphs and the layers"
    identifiers = [layer["id"] for layer in style["layers"]]
    for repeated in sorted({one for one in identifiers if identifiers.count(one) > 1}):
        yield "two layers have the name `{}`".format(repeated)
    for layer in style["layers"]:
        if layer["type"] not in ("background", "fill", "line", "symbol"):
            yield "`{}` is no area, no line and no text: {}".format(layer["id"], layer["type"])
        settings = {**layer.get("layout", {}), **layer.get("paint", {})}
        for name in settings:
            if name.startswith("icon-") or name.endswith("-pattern"):
                yield "`{}` needs a picture: {}".format(layer["id"], name)
        if layer["type"] == "symbol" and settings.get("text-font") not in ([REGULAR], [SEMIBOLD]):
            yield "`{}` uses the font {}".format(layer["id"], settings.get("text-font"))
    for found in addresses(style):
        if found != address and not found.startswith(address + "/"):
            yield "the style names an address outside the service: " + found


def problems(source, schema, address="http://localhost:3200", build="build"):
    """Everything that is wrong with the two styles, as the tool writes them."""
    if "sprite" in source or set(source) - {"about", "values", "layers"}:
        yield "maps/style.json has other parts than its values and its layers"
    written = {}
    for name in STYLES:
        try:
            style = written[name] = write(source, name, address, build)
            for check in (form_problems(style, address), order_problems(style), schema_problems(style, schema),
                          name_problems(name, style), row_problems(style)):
                yield from ("{}: {}".format(name, found) for found in check)
        except Unknown as unknown:
            yield "{}: {}".format(name, unknown)
    if len(written) == len(STYLES) and len({without_names(name, style) for name, style in written.items()}) > 1:
        yield "the two styles differ in more than the names"


def without_names(name, style):
    """The text of a style with the field of its language taken out."""
    text = json.dumps({**style, "name": ""}, sort_keys=True)
    return text.replace(json.dumps(["coalesce", ["get", STYLES[name]], ["get", "name"]]), '"$name"')


def glyph_path(font, first):
    return "/font/{}/{}-{}".format(quote(font), first, first + 255)
