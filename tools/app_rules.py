#!/usr/bin/env python3
"""The rules of the apps, APP-1 to APP-5. docs/dev/README.md section 5 explains them.

Usage, from any folder:  python tools/app_rules.py [folder]

It reads the members of the Dart workspace and prints every violation with its file and line. The exit
code is 1 when there is one. The folder is the root of the repository, and only a trial gives another
one. Standard library only, Python 3.8 or later, Windows and Linux.
"""

import re
import sys
from pathlib import Path

from dart_source import line_of, read

ROOT = Path(__file__).resolve().parent.parent
CORE, UI, MAPS = "packages/core", "packages/ui", "packages/maps"
APPS = ("apps/rider", "apps/driver")

# APP-1. What a member may name in its pubspec.yaml, beside Flutter itself. A new package gets its line
# here, after the look at its page that PLAN-07 section 3.1 and the guide ask for.
FLUTTER = {"flutter", "flutter_test"}
MEMBERS = {
    CORE: FLUTTER | {"clock", "dio", "fake_async", "flutter_secure_storage", "package_info_plus",
                     "shared_preferences"},
    UI: FLUTTER | {"clock", "flutter_localizations", "flutter_riverpod", "go_router", "intl",
                   "material_ui", "taxi_core", "url_launcher"},
    MAPS: FLUTTER,
    APPS[0]: FLUTTER | {"flutter_riverpod", "go_router", "material_ui", "taxi_core", "taxi_ui"},
    APPS[1]: FLUTTER | {"flutter_riverpod", "go_router", "material_ui", "taxi_core", "taxi_ui"},
}
# Dart itself can open a connection or a file, and Flutter can load a picture from another site.
OUTSIDE = re.compile(r"\b(?:NetworkImage|NetworkAssetBundle|Image\s*\.\s*network|FadeInImage)\b")
OUTSIDE_LIBRARIES = ("dart:io", "dart:html", "dart:js_interop", "dart:ffi")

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
    print("app_rules.py: APP-1 and APP-5 hold")


def violations(root):
    """Yields one line per violation: the rule, the place, and what is wrong."""
    for member, allowed in MEMBERS.items():
        yield from member_rule(root, member, allowed)
        yield from log_rule(root, member)


def sources(root, member):
    """Yields the path, the code and the literals of every Dart file that a member ships."""
    for path in sorted((root / member / "lib").rglob("*.dart")):
        source = path.read_text(encoding="utf-8")
        yield (path.relative_to(root).as_posix(), source, *read(source))


# --- APP-1 -------------------------------------------------------------------------------------------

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
            if library.endswith("/testing.dart") and not path.endswith("/testing.dart"):
                yield "APP-1 {}:{}: {} is for tests only".format(path, literal.line, library)
            if member != CORE and library in OUTSIDE_LIBRARIES:
                yield "APP-1 {}:{}: only {} may use {}".format(path, literal.line, CORE, library)
        for match in OUTSIDE.finditer(code):
            yield "APP-1 {}:{}: {} speaks to another service".format(
                path, line_of(source, match.start()), match.group())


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
