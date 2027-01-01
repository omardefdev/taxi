#!/usr/bin/env python3
"""The rules of the apps, APP-1 to APP-5. docs/dev/README.md section 5 explains them.

Usage, from any folder:  python tools/app_rules.py [folder]

It reads the members of the Dart workspace and prints every violation with its file and line. The exit
code is 1 when there is one. The folder is the root of the repository, and only a trial gives another
one. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import json
import re
import sys
from pathlib import Path

from dart_source import line_of, read

ROOT = Path(__file__).resolve().parent.parent
CORE, UI, MAPS = "packages/core", "packages/ui", "packages/maps"
LOCATION, OWN_LOCATION = "packages/driver_location", "packages/own_location"
APPS = ("apps/rider", "apps/driver")

# APP-1. What a member may name in its pubspec.yaml, beside Flutter itself. A new package gets its line
# here, after the look at its page that PLAN-07 section 3.1 and the guide ask for.
FLUTTER = {"flutter", "flutter_test"}
MEMBERS = {
    CORE: FLUTTER | {"clock", "dio", "fake_async", "flutter_secure_storage", "package_info_plus",
                     "shared_preferences", "signalr_netcore"},
    UI: FLUTTER | {"clock", "flutter_localizations", "flutter_riverpod", "go_router", "intl",
                   "material_ui", "taxi_core", "url_launcher"},
    # The one member with the package of the map.
    MAPS: FLUTTER | {"flutter_riverpod", "go_router", "maplibre_gl", "material_ui", "taxi_core", "taxi_ui"},
    # The location of a driver: recorded, kept and sent also while the app is hidden. Only the driver app
    # names it, so nothing of its queue comes into the rider app.
    LOCATION: FLUTTER | {"clock", "fake_async", "geolocator", "sqflite", "sqflite_common_ffi", "taxi_core"},
    # The location of a rider: read only while a screen shows it, and stored nowhere (PLAN-23 section 3.8).
    # Only the rider app names it.
    OWN_LOCATION: FLUTTER | {"clock", "geolocator", "taxi_core"},
    APPS[0]: FLUTTER | {"flutter_riverpod", "go_router", "material_ui", "taxi_core", "taxi_maps",
                        "taxi_own_location", "taxi_ui"},
    APPS[1]: FLUTTER | {"flutter_riverpod", "go_router", "material_ui", "taxi_core", "taxi_driver_location",
                        "taxi_maps", "taxi_ui"},
}
# Dart itself can open a connection or a file, and Flutter can load a picture from another site.
OUTSIDE = re.compile(r"\b(?:NetworkImage|NetworkAssetBundle|Image\s*\.\s*network|FadeInImage)\b")
OUTSIDE_LIBRARIES = ("dart:io", "dart:html", "dart:js_interop", "dart:ffi")

# The one file that imports the package of the map. Everything else speaks to it through an interface,
# which the tests play.
MAP_LIBRARY = MAPS + "/lib/src/library/maplibre.dart"

# APP-2. The names of a side that do not turn with the direction of the language.
SIDES = r"(?:left|right|(?:top|center|bottom)(?:Left|Right))"
FIXED_SIDE = re.compile(r"\b{0}\s*:|\.\s*{0}\b|\b(?:fromLTRB|fromLTWH|fromRect)\b".format(SIDES))

# APP-3. The texts of both languages. A literal of the screens may be the name of a thing: small
# letters, digits and signs, and any letters after a sign, as in `packages/taxi_ui/IBMPlexSansArabic`.
TEXTS = {language: "{}/lib/src/l10n/texts_{}.arb".format(UI, language) for language in ("ar", "en")}
NAME = re.compile(r"[a-z0-9]*(?:[-_./:?=&+]+[A-Za-z0-9]*)*")
SHOWN = re.compile(r"\b(?:Text|SelectableText|text|label|title|hintText|labelText)\s*[(:]\s*$")
# The line that the licence of the map data asks for. It is the same in both languages.
CREDIT = MAPS + "/lib/src/map_credit.dart"
ESCAPE = re.compile(r"\\u\{([0-9A-Fa-f]+)\}|\\u([0-9A-Fa-f]{4})|\\x([0-9A-Fa-f]{2})|\\(.)", re.S)

# APP-4. The one folder with colours and text styles.
THEME = UI + "/lib/src/theme/"
STYLE = re.compile(
    r"\b(?:(?:Color|Colors|CupertinoColors|HSLColor|HSVColor|TextStyle|StrutStyle)\s*[.(]"
    r"|(?:fontSize|fontFamily|fontWeight|fontStyle|letterSpacing)\b)")

# APP-5. The place that writes to the log of the phone, and the helper that lets a test read it.
LOG = (CORE + "/lib/src/log/app_log.dart", CORE + "/lib/src/testing/lines_of_log.dart")
WRITES_TO_LOG = re.compile(
    r"\b(?:print|debugPrint\w*|debugDump\w+|debugLogDiagnostics|LogInterceptor|stdout|stderr"
    r"|presentError|dumpErrorToConsole)\b")
# Flutter writes this file at every build, and git ignores it.
GENERATED = "GeneratedPluginRegistrant.java"
WRITES_TO_LOG_NATIVE = re.compile(r"\b(?:Log\s*\.\s*\w+|println?|printStackTrace|Timber)\s*\(")


def main(arguments):
    root = Path(arguments[0]).resolve() if arguments else ROOT
    found = list(violations(root))
    for violation in found:
        print(violation)
    if found:
        sys.exit("app_rules.py: {} violation(s). See docs/dev/README.md, section 5.".format(len(found)))
    print("app_rules.py: APP-1 to APP-5 hold")


def violations(root):
    """Yields one line per violation: the rule, the place, and what is wrong."""
    for member, allowed in MEMBERS.items():
        yield from member_rule(root, member, allowed)
        yield from log_rule(root, member)
        yield from text_rule(root, member)
        if member != CORE:
            yield from layout_rules(root, member)
    yield from arb_rule(root)


def sources(root, member):
    """Yields the path, the code and the literals of every Dart file that a member ships."""
    for path in sorted((root / member / "lib").rglob("*.dart")):
        source = path.read_text(encoding="utf-8")
        yield (path.relative_to(root).as_posix(), source, *read(source))


# --- APP-1 -------------------------------------------------------------------------------------------

def shipped(root, member):
    """The sources that a person sees something of: no helper of the tests, and nothing generated."""
    for path, source, code, literals in sources(root, member):
        if not path.startswith((member + "/lib/src/testing/", member + "/lib/src/l10n/generated/")):
            yield path, source, code, literals


def member_rule(root, member, allowed):
    pubspec = "{}/pubspec.yaml".format(member)
    for line, name in named_packages((root / pubspec).read_text(encoding="utf-8")):
        if name not in allowed:
            yield "APP-1 {}:{}: {} may not name the package {}".format(pubspec, line, member, name)
    for path, source, code, literals in sources(root, member):
        for literal in literals:
            library = literal.text
            if not is_directive(source, literal.start):
                continue
            helper = re.search(r"/testing\.dart$|/src/testing/", library)
            if helper and not re.search(r"/testing\.dart$|/src/testing/", path):
                yield "APP-1 {}:{}: {} is for tests only".format(path, literal.line, library)
            if library.startswith("package:maplibre_gl") and path != MAP_LIBRARY:
                yield "APP-1 {}:{}: only {} may import {}".format(path, literal.line, MAP_LIBRARY, library)
            if member != CORE and library in OUTSIDE_LIBRARIES:
                yield "APP-1 {}:{}: only {} may use {}".format(path, literal.line, CORE, library)
        for match in OUTSIDE.finditer(code):
            yield "APP-1 {}:{}: {} speaks to another service".format(
                path, line_of(source, match.start()), match.group())


# --- APP-2 and APP-4 ---------------------------------------------------------------------------------

def layout_rules(root, member):
    for path, source, code, _ in shipped(root, member):
        for match in FIXED_SIDE.finditer(code):
            yield "APP-2 {}:{}: a layout names start and end, and not {}".format(
                path, line_of(source, match.start()), match.group().strip(" .:"))
        if not path.startswith(THEME):
            for match in STYLE.finditer(code):
                yield "APP-4 {}:{}: {} belongs into {}".format(
                    path, line_of(source, match.start()), match.group().strip(" .("), THEME)


# --- APP-3 -------------------------------------------------------------------------------------------

def text_rule(root, member):
    for path, source, _, literals in shipped(root, member):
        for literal in literals:
            if path == CREDIT or is_directive(source, literal.start):
                continue
            text = ESCAPE.sub(plain, literal.text)
            foreign = any(sign.isalpha() and not sign.isascii() for sign in text)
            # The core has messages for developers. The screens have no reason for a sentence.
            words = member != CORE and re.search(r"[A-Za-z]{2}", text) and not (
                NAME.fullmatch(text) and not SHOWN.search(source, 0, literal.start))
            if foreign or words:
                yield "APP-3 {}:{}: a text for a person belongs into the ARB files: {}".format(
                    path, literal.line, text)


def plain(match):
    number = next((group for group in match.groups()[:3] if group), None)
    return chr(int(number, 16)) if number else {"n": "\n", "t": "\t", "r": "\r"}.get(match[4], match[4])


def arb_rule(root):
    texts = {}
    for language, path in TEXTS.items():
        if not (root / path).exists():
            return
        content = json.loads((root / path).read_text(encoding="utf-8"))
        texts[language] = {key: text for key, text in content.items() if not key.startswith("@")}
    for language, path in TEXTS.items():
        for key in sorted(set().union(*texts.values())):
            if not texts[language].get(key, "").strip():
                yield "APP-3 {}: the text {} is missing".format(path, key)
            elif any(places(texts[language][key]) != places(other[key]) for other in texts.values() if key in other):
                yield "APP-3 {}: the text {} has other placeholders than in the other language".format(path, key)


def places(text):
    """The names of the placeholders. In a text with forms of a number each form stands in braces too, and its first
    word is no name: `{count, plural, =1{one} other{{count} more}}` has one placeholder."""
    if re.search(r"\{\w+, plural,", text):
        text = re.sub(r"(=\d+|\b(?:zero|one|two|few|many|other))\{", r"\1 ", text)
    return set(re.findall(r"\{(\w+)", text))


# --- APP-5 -------------------------------------------------------------------------------------------

def log_rule(root, member):
    message = "APP-5 {}:{}: only " + LOG[0] + " writes to the log of the phone, and not {}"
    for path, source, code, literals in sources(root, member):
        if path in LOG:
            continue
        for match in WRITES_TO_LOG.finditer(code):
            yield message.format(path, line_of(source, match.start()), match.group())
        for literal in literals:
            if literal.text == "dart:developer" and is_directive(source, literal.start):
                yield message.format(path, literal.line, literal.text)
    for path in sorted((root / member).glob("android/app/src/**/*.*")):
        if path.suffix in (".kt", ".java") and path.name != GENERATED:
            source = path.read_text(encoding="utf-8")
            for match in WRITES_TO_LOG_NATIVE.finditer(source):
                yield message.format(path.relative_to(root).as_posix(), line_of(source, match.start()),
                                     match.group().rstrip("( "))


# --- Helpers -----------------------------------------------------------------------------------------

def named_packages(pubspec):
    """The names under `dependencies:` and `dev_dependencies:`, with their lines."""
    inside = False
    for number, line in enumerate(pubspec.splitlines(), 1):
        if re.match(r"\S", line) and not line.startswith("#"):
            inside = line.split(":")[0] in ("dependencies", "dev_dependencies", "dependency_overrides")
        elif inside:
            match = re.match(r"  (\w+):", line)
            if match:
                yield number, match.group(1)


def is_directive(source, place):
    """Whether the literal at this place belongs to an import, an export or a part."""
    line = source[source.rfind("\n", 0, place) + 1:place]
    return re.match(r"\s*(?:import|export|part)\b", line) is not None


if __name__ == "__main__":
    main(sys.argv[1:])
