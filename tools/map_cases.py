"""The two lists of cases: searches with the place that they must find, and trips with their bounds.

`maps/search-cases.csv` and `maps/route-cases.csv` are the check of every new part of a build. Any other
file of one of the two forms can be run against the running services and through the server.

A list is a file with commas, as a spreadsheet writes it, in UTF-8. Its first row names the columns. A line
that begins with `#` is a remark, and `# floor <kind>: <share> %` is the share of a kind that must pass.
Kinds without a floor are only counted, except the whole names of the list of the repository.
"""

import csv
import io
import math
import re
import statistics
from collections import Counter, OrderedDict

WHOLE, FIRST, WRONG, SPELLING, ENGLISH = KINDS = (
    "whole name", "first letters", "one wrong letter", "another spelling", "English name")
SEARCH = ("kind", "text", "language", "place", "city", "lat", "lng", "metres")
ROUTES = ("from", "from_lat", "from_lng", "to", "to_lat", "to_lng", "cities", "at_most_km", "slowest_kmh",
          "fastest_kmh")
WORDS = ("kind", "text", "language", "place", "city", "from", "to", "cities")
# A search of a person who is in the city, and a trip whose real time somebody measured.
MORE = {SEARCH: ("at_lat", "at_lng"), ROUTES: ("minutes",)}


class CaseError(Exception):
    """A list cannot be read, or a case did not pass."""


class Cases:
    """A list: its form, its rows with their line, and the floors of its kinds."""

    def __init__(self, form, rows, floors):
        self.form, self.rows, self.floors = form, rows, floors


def read(path):
    text = path.read_text(encoding="utf-8-sig")
    floors, lines = {}, []
    for number, line in enumerate(text.splitlines(), 1):
        if line.startswith("#"):
            found = re.match(r"# floor ([^:]+): (\d+(?:\.\d+)?) %$", line)
            if found:
                floors[found.group(1)] = float(found.group(2))
        elif line.strip(" ,;\t"):
            lines.append((number, line))
    if not lines:
        raise CaseError("{} is empty".format(path.name))
    # A spreadsheet of a country with a decimal comma separates with semicolons.
    comma = max(",;\t", key=lines[0][1].count)
    table = list(csv.reader(io.StringIO("\n".join(line for _, line in lines)), delimiter=comma))
    head = tuple(name.strip() for name in table[0])
    form = next((form for form in (SEARCH, ROUTES) if set(form) <= set(head)), None)
    if form is None:
        raise CaseError("{} has neither the columns {} nor {}".format(path.name, ", ".join(SEARCH), ", ".join(ROUTES)))
    rows = []
    for (number, _), values in zip(lines[1:], table[1:]):
        row = dict(zip(head, (value.strip() for value in values)), line=number)
        for name in head:
            if name in WORDS or name not in form + MORE[form]:
                continue
            try:
                row[name] = float(row[name].replace(",", ".")) if row.get(name) else None
            except ValueError:
                raise CaseError("{}, line {}: `{}` is no number".format(path.name, number, name))
        missing = [name for name in form if row.get(name) in (None, "")]
        if missing:
            raise CaseError("{}, line {}: {} is missing".format(path.name, number, ", ".join(missing)))
        rows.append(row)
    return Cases(form, rows, floors)


def median(values):
    return statistics.median(values) if values else None


def metres(one, other):
    """The distance as the crow flies."""
    (a, b), (c, d) = ((math.radians(value) for value in place) for place in (one, other))
    half = math.sin((c - a) / 2) ** 2 + math.cos(a) * math.cos(c) * math.sin((d - b) / 2) ** 2
    return 2 * 6371008.8 * math.asin(math.sqrt(half))


# --- The form of the two lists of the repository (PLAN-11 section 3.13)

def problems_of_search(cases):
    count = Counter(row["kind"] for row in cases.rows)
    for kind in set(count) - set(KINDS):
        yield "there is no kind `{}`".format(kind)
    for kind in KINDS:
        if not count[kind]:
            yield "no case is of the kind `{}`".format(kind)
        elif kind != WHOLE and kind not in cases.floors:
            yield "the kind `{}` has no floor".format(kind)
    if cases.floors.get(WHOLE, 100) != 100:
        yield "every whole name must pass, so its floor is 100"
    if len(cases.rows) < 40:
        yield "it has {} cases, and needs 40".format(len(cases.rows))
    if len({row["city"] for row in cases.rows}) < 5:
        yield "its cases are in fewer than 5 cities"
    if sum(bool(re.search("[\u0600-\u06ff]", row["text"])) for row in cases.rows) < 20:
        yield "fewer than 20 cases have a text in Arabic"
    if sum(row["kind"] == SPELLING for row in cases.rows) < 15:
        yield "fewer than 15 cases have another spelling"
    for row in cases.rows:
        if row["language"] not in ("ar", "en"):
            yield "line {}: the language is `ar` or `en`".format(row["line"])
        if not (-90 <= row["lat"] <= 90 and -180 <= row["lng"] <= 180 and 0 < row["metres"] <= 5000):
            yield "line {}: the place or the distance cannot be".format(row["line"])
    twice = [text for text, number in Counter((row["text"], row["city"], row["kind"]) for row in cases.rows).items()
             if number > 1]
    if twice:
        yield "a case is there twice: {}".format(twice[0][0])


def problems_of_routes(cases):
    if len(cases.rows) < 10:
        yield "it has {} trips, and needs 10".format(len(cases.rows))
    named = [row["cities"].split(" - ") for row in cases.rows]
    if len({city for cities in named for city in cities}) < 3:
        yield "its trips are in fewer than 3 cities"
    if sum(len(set(cities)) > 1 for cities in named) < 2:
        yield "fewer than 2 trips go from one city to another"
    for row in cases.rows:
        straight = metres((row["from_lat"], row["from_lng"]), (row["to_lat"], row["to_lng"])) / 1000
        if row["at_most_km"] < straight:
            yield "line {}: the bound is shorter than the straight line of {:.1f} km".format(row["line"], straight)
        if not 0 < row["slowest_kmh"] < row["fastest_kmh"] <= 130:
            yield "line {}: the two speeds cannot be".format(row["line"])


# --- The run of a list. `ask` is the question to a service or to the server.

def run_search(cases, ask):
    """`ask(text, language, position)` gives (name, latitude, longitude) of each result."""
    done = []
    for row in cases.rows:
        position = (row.get("at_lat"), row.get("at_lng"))
        position = None if None in position else position
        found = ask(row["text"], row["language"], position)
        near = [number for number, (_, latitude, longitude) in enumerate(found, 1)
                if metres((latitude, longitude), (row["lat"], row["lng"])) <= row["metres"]]
        done.append((row, near[0] if near else None))
    return done


def letters_needed(row, ask):
    """How many letters of the name of a place it takes until the place is among the results."""
    name = row["place"]
    for count in range(2, len(name) + 1):
        if name[count - 1] == " ":
            continue
        if run_search(Cases(SEARCH, [dict(row, text=name[:count])], {}), ask)[0][1]:
            return count
    return None


def shares(done):
    """Kind to (passed, all), in the order of the kinds."""
    found = OrderedDict((kind, [0, 0]) for kind in KINDS if any(row["kind"] == kind for row, _ in done))
    for row, rank in done:
        share = found.setdefault(row["kind"], [0, 0])
        share[0] += rank is not None
        share[1] += 1
    return found


def misses(cases, done):
    """What must not be: a whole name that is not found, or a kind below its floor."""
    for row, rank in done:
        if rank is None and row["kind"] == WHOLE and cases.floors:
            yield "line {}: the whole name of a place in {} does not find it".format(row["line"], row["city"])
    for kind, (passed, every) in shares(done).items():
        # A floor is written as a whole number, so a share is compared as one.
        if round(100 * passed / every) < cases.floors.get(kind, 0):
            yield "{}: {:.0f} % is below the floor of {:g} %".format(kind, 100 * passed / every, cases.floors[kind])


def report_search(cases, ask, letters=False):
    """Runs a list of searches. The result for the record, and what must not be. No text is in either."""
    done = run_search(cases, ask)
    report = {"cases": len(done), "kinds": {
        kind: {"cases": every, "passed": passed, "percent": round(100 * passed / every)}
        for kind, (passed, every) in shares(done).items()}}
    missed = [row["line"] for row, rank in done if rank is None]
    if missed:
        report["lines_that_missed"] = missed
    if letters:
        needed = [letters_needed(row, ask) for row, _ in done if row["kind"] == FIRST]
        report["letters_needed"] = {"each": needed, "middle": median([count for count in needed if count])}
    return report, list(misses(cases, done))


def report_routes(cases, ask):
    """Runs a list of trips. The result for the record, and what must not be."""
    done = list(run_routes(cases, ask))
    problems = ["line {}: {}".format(row["line"], problem) for row, _, problem in done if problem]
    report = {"cases": len(done), "passed": len(done) - len(problems), "trips": [
        {"line": row["line"], "km": round(found[0], 1), "minutes": round(found[1], 1), "kmh": round(found[2])}
        for row, found, _ in done if found]}
    # N-13: the trips whose real time somebody measured.
    timed = [100 * abs(found[1] - row["minutes"]) / row["minutes"] for row, found, _ in done
             if found and row.get("minutes")]
    if timed:
        report["difference_to_the_real_time"] = {"trips": len(timed), "median_percent": round(median(timed), 1)}
    return report, problems


def report(cases, ask, letters=False):
    return report_search(cases, ask, letters) if cases.form == SEARCH else report_routes(cases, ask)


def lines_of(report):
    """The report for a person."""
    if "kinds" in report:
        for kind, share in report["kinds"].items():
            yield "{:17} {passed:3} of {cases:3} found their place, {percent} %".format(kind, **share)
        if report.get("lines_that_missed"):
            yield "without their place: the lines " + ", ".join(map(str, report["lines_that_missed"]))
        if "letters_needed" in report:
            yield "letters until the place was there: {}, the middle one {:g}".format(
                ", ".join(str(count or "never") for count in report["letters_needed"]["each"]),
                report["letters_needed"]["middle"] or 0)
        return
    for trip in report["trips"]:
        yield "line {line}: {km} km, {minutes} min, {kmh} km/h".format(**trip)
    yield "{passed} of {cases} trips are inside their bounds".format(**report)
    if "difference_to_the_real_time" in report:
        yield "{trips} trips have a real time. The median difference is {median_percent} %".format(
            **report["difference_to_the_real_time"])


def run_routes(cases, ask):
    """`ask(from, to)` gives metres and seconds, or None. Each case with its numbers and its problem."""
    for row in cases.rows:
        start, end = (row["from_lat"], row["from_lng"]), (row["to_lat"], row["to_lng"])
        found, straight, problem = ask(start, end), metres(start, end) / 1000, None
        if found is None:
            yield row, None, "no road"
            continue
        length, minutes = found[0] / 1000, found[1] / 60
        speed = length / (minutes / 60) if minutes else 0
        if not straight <= length <= row["at_most_km"]:
            problem = "{:.1f} km is not between {:.1f} and {:g}".format(length, straight, row["at_most_km"])
        elif not row["slowest_kmh"] <= speed <= row["fastest_kmh"]:
            problem = "{:.0f} km/h is not between {:g} and {:g}".format(speed, row["slowest_kmh"], row["fastest_kmh"])
        yield row, (length, minutes, speed), problem
