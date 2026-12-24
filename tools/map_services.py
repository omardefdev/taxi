"""The questions to the route service and to the search service, as the server of the company asks them.

`tools/maps.py` uses it for the checks of a build and for the running services. An address holds
coordinates or a text of a search, so no message of this module names one.
"""

import json
import re
import unicodedata
import urllib.error
import urllib.parse
import urllib.request

# A place of a route that is farther from every road is not reached (PLAN-11 section 3.8).
RADIUS = 1000


class Refused(Exception):
    """A service did not answer, or not with what its guide says."""


def ask(address, path, words="", seconds=10):
    """The JSON of an answer. OSRM answers "no route" with the status 400 and a body."""
    request = urllib.request.Request("{}{}{}".format(address, path, "?" + words if words else ""))
    try:
        with urllib.request.urlopen(request, timeout=seconds) as answer:
            blob = answer.read()
    except urllib.error.HTTPError as error:
        with error:
            blob = error.read()
        if error.code != 400:
            raise Refused("the status {}".format(error.code))
    except OSError as error:
        raise Refused(type(getattr(error, "reason", None) or error).__name__)
    try:
        return json.loads(blob.decode("utf-8"))
    except ValueError:
        raise Refused("an answer that is no JSON")


# --- The route service. A place is (latitude, longitude), as everywhere but in these addresses.

def written(places):
    return ";".join("{:.6f},{:.6f}".format(longitude, latitude) for latitude, longitude in places)


def route(address, places, seconds=10):
    """Metres and seconds, or None for "no road"."""
    found = ask(address, "/route/v1/driving/" + written(places),
                "overview=full&geometries=polyline6&radiuses=" + ";".join([str(RADIUS)] * len(places)), seconds)
    if found.get("code") in ("NoRoute", "NoSegment"):
        return None
    if found.get("code") != "Ok":
        raise Refused("the code {}".format(found.get("code")))
    return found["routes"][0]["distance"], found["routes"][0]["duration"]


def travel_times(address, departures, arrival):
    """The seconds from each place, or None for the ones without a road."""
    count = len(departures)
    found = ask(address, "/table/v1/driving/" + written([*departures, arrival]),
                "sources={}&destinations={}&annotations=duration,distance&skip_waypoints=true&radiuses={}{}".format(
                    ";".join(map(str, range(count))), count, ";" * count, RADIUS))
    if found.get("code") == "NoSegment":
        return [None] * count
    if found.get("code") != "Ok":
        raise Refused("the code {}".format(found.get("code")))
    return [row[0] for row in found["durations"]]


def day_of_routes(address, place):
    """The time of the map data in a running route service."""
    return ask(address, "/nearest/v1/driving/" + written([place])).get("data_version")


# --- The search service

YEH_AND_KAF = str.maketrans({"\u06cc": "\u064a", "\u06a9": "\u0643"})
SPELLINGS = str.maketrans({"\u0623": "\u0627", "\u0625": "\u0627", "\u0622": "\u0627", "\u0671": "\u0627",
                           "\u0649": "\u064a", "\u0629": "\u0647"})


def as_asked(text, spellings):
    """The text as the service gets it (PLAN-11 section 3.10). `spellings`: the index has the filter."""
    text = unicodedata.normalize("NFKC", text)
    text = "".join(letter for letter in text
                   if letter != "\u0640" and not (unicodedata.category(letter) == "Mn" and "\u0600" <= letter <= "\u06ff"))
    text = text.translate(YEH_AND_KAF)
    return text.translate(SPELLINGS) if spellings else text


def kinds(known):
    """The kinds of places that the server asks for. `known` is maps/search.json."""
    question = known["question"]
    return [("layer", layer) for layer in question["layer"]] + [("exclude", kind) for kind in question["exclude"]]


def search(address, known, text, language, limit=10, position=None):
    """The features for a text."""
    question = known["question"]
    words = [("q", as_asked(text, known["arabic_spellings"])), ("lang", language), ("limit", limit)] + kinds(known)
    if position:
        words += [("lat", "{:.6f}".format(position[0])), ("lon", "{:.6f}".format(position[1])),
                  ("zoom", question["zoom"]), ("location_bias_scale", question["location_bias_scale"])]
    return features(ask(address, "/api", urllib.parse.urlencode(words)))


def reverse(address, known, place, language, limit=1, seconds=10):
    """What the service knows within 100 metres of a place."""
    return features(ask(address, "/reverse", urllib.parse.urlencode([
        ("lat", "{:.6f}".format(place[0])), ("lon", "{:.6f}".format(place[1])), ("lang", language),
        ("radius", "0.1"), ("limit", limit)] + kinds(known)), seconds))


def features(found):
    """(name, latitude, longitude) of each result."""
    if "features" not in found:
        raise Refused("an answer without places")
    return [(one["properties"].get("name") or one["properties"].get("housenumber"),
             one["geometry"]["coordinates"][1], one["geometry"]["coordinates"][0]) for one in found["features"]]


def day_of_search(address):
    return ask(address, "/status").get("import_date")


def same_time(one, other):
    """The two services and the records write one time in more than one way."""
    def plain(text):
        return re.sub(r"(\.0+)?(Z|\+00:00)$", "", text or "")
    return bool(one) and plain(one) == plain(other)
