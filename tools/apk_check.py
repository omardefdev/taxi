#!/usr/bin/env python3
"""Checks what Android reads of the built apps.

Usage, from any folder, after `python tools/ci.py apk`:

  python tools/apk_check.py                   the debug APK of each app, and the manifest of the release
                                              that Gradle wrote beside it
  python tools/apk_check.py test <address>    the test app of each app (PLAN-13 section 3.12): the release
                                              APK, its manifest, and the address of the server inside

It reads an APK with aapt2 of the Android SDK and compares:

  the identifier      the one of the app. A test app has `.test` at its end
  the permissions     exactly those of apps/permissions.json, where each one has its reason. One
                      that a package brings along fails here (R-08)
  minSdk              26, Android 8.0 (N-36)
  the name            the one that the app shows by itself, in Arabic and in English. A test app has one
                      more word, and an icon of its own
  backup and copy     off
  the release         no connection without TLS, and no debugging
  the services        the driver app has one foreground service, of the type location. The rider app
                      has none (PLAN-09)
  Google Play services  the rider app holds no part of them (PLAN-12)

Standard library only, Python 3.8 or later, Windows and Linux.
"""

import json
import os
import re
import struct
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LIST = "apps/permissions.json"
MIN_SDK = "26"
ANDROID = "{http://schemas.android.com/apk/res/android}"
PERMISSIONS = ("uses-permission", "uses-permission-sdk-23")
# The key of the name in the ARB files.
NAMES = {"rider": "appOfRider", "driver": "appOfDriver"}
IDENTIFIERS = {"rider": "dev.taxi.rider", "driver": "dev.taxi.driver"}
# What a test app has more, and the start of the name of the picture of its icon.
TEST_IDENTIFIER, TEST_NAME = ".test", {"ar": " تجريبي", "en": " Test"}
OFF = {"allowBackup": "false", "fullBackupContent": "false"}
# The type of each foreground service. Since version 14 Android starts none without a type.
SERVICES = {"rider": [], "driver": ["location"]}
# The apps that hold no part of Google Play services. In the driver app the package of the location
# brings them.
WITHOUT_PLAY = ("rider",)
PLAY = "com.google.android.gms"


def compare_permissions(found, allowed, where):
    """What is wrong with the permissions, as lines."""
    problems = ["{}: the permission {} is not in {}".format(where, name, LIST)
                for name in sorted(set(found) - set(allowed))]
    problems += ["{}: the permission {} of {} is not in the app".format(where, name, LIST)
                 for name in sorted(set(allowed) - set(found))]
    problems += ["{}: the permission {} has no reason".format(LIST, name)
                 for name, reason in sorted(allowed.items()) if not reason.strip()]
    return problems


def check_badging(text, allowed, names, where, identifier, is_test=False):
    """Checks the output of `aapt2 dump badging`. `names` has the name of the app per language."""
    shown = re.findall(r"^package: name='([^']+)'", text, flags=re.M)
    own = [] if shown == [identifier] else ["{}: the identifier is {}, not {}".format(where, shown, identifier)]
    # The icon of a test app is drawn, and the other one is a picture for each kind of screen.
    icons = re.findall(r"^application: .* icon='([^']*)'", text, flags=re.M)
    if [icon.endswith(".xml") for icon in icons] != [is_test]:
        own.append("{}: the icon {} is not the one of this kind of app".format(where, icons))
    found = re.findall(r"^(?:{}): name='([^']+)'".format("|".join(PERMISSIONS)), text, flags=re.M)
    problems = own + compare_permissions(found, allowed, where)
    oldest = re.findall(r"^(?:minSdkVersion|sdkVersion):'([^']+)'", text, flags=re.M)
    if oldest != [MIN_SDK]:
        problems.append("{}: minSdk is {}, not {}".format(where, oldest, MIN_SDK))
    # The first one is for every language without a name of its own.
    for language, label in (("ar", "application-label"), ("ar", "application-label-ar"),
                            ("en", "application-label-en")):
        shown = re.findall(r"^{}:'(.*)'$".format(label), text, flags=re.M)
        if shown != [names[language]]:
            problems.append("{}: {} is {}, not {}".format(where, label, shown, names[language]))
    return problems


def check_manifest(text, allowed, services, where):
    """Checks the merged manifest of the release. `services` has the types of the services."""
    manifest = ElementTree.fromstring(text)
    found = [entry.get(ANDROID + "name") for name in PERMISSIONS for entry in manifest.iter(name)]
    problems = compare_permissions(found, allowed, where)
    oldest = [entry.get(ANDROID + "minSdkVersion") for entry in manifest.iter("uses-sdk")]
    if oldest != [MIN_SDK]:
        problems.append("{}: minSdk is {}, not {}".format(where, oldest, MIN_SDK))
    application = manifest.find("application")
    for name, wanted in {**OFF, "usesCleartextTraffic": "false"}.items():
        value = application.get(ANDROID + name)
        if value != wanted:
            problems.append("{}: android:{} is {}, not {}".format(where, name, value, wanted))
    if application.get(ANDROID + "dataExtractionRules") is None:
        problems.append("{}: android:dataExtractionRules is missing, so Android may copy the app "
                        "to a new phone".format(where))
    # It would win over usesCleartextTraffic.
    if application.get(ANDROID + "networkSecurityConfig") is not None:
        problems.append("{}: android:networkSecurityConfig may allow a connection without TLS"
                        .format(where))
    if application.get(ANDROID + "debuggable") == "true":
        problems.append("{}: the release can be debugged".format(where))
    types = [entry.get(ANDROID + "foregroundServiceType") for entry in application.iter("service")]
    types = [kind for kind in types if kind is not None]
    if types != services:
        problems.append("{}: the types of the foreground services are {}, not {}"
                        .format(where, types, services))
    return problems


def classes_of(dex):
    """The names of the classes that a file `classes.dex` holds. A class that it only names is not
    among them. The form is the one of source.android.com/docs/core/runtime/dex-format."""
    def number(place):
        return struct.unpack_from("<I", dex, place)[0]

    strings, types, count, definitions = number(0x3C), number(0x44), number(0x60), number(0x64)
    for index in range(count):
        descriptor = number(types + 4 * number(definitions + 32 * index))
        start = number(strings + 4 * descriptor)
        # The length of the text stands before it, with seven bits in a byte.
        while dex[start] & 0x80:
            start += 1
        end = dex.index(0, start + 1)
        yield dex[start + 1:end].decode("utf-8", "replace").strip("L;").replace("/", ".")


def check_play_services(apk, where):
    """Checks that an APK has neither a class nor an entry of the manifest of Google Play services.
    `apk` is a ZipFile. aapt2 has no part in it, so the names in the manifest are read as bytes."""
    classes = [name for entry in apk.namelist() if re.fullmatch(r"classes\d*\.dex", entry)
               for name in classes_of(apk.read(entry))]
    if not classes:
        yield "{}: no class was found, so nothing is known about Google Play services".format(where)
    play = [name for name in classes if name.startswith(PLAY + ".")]
    if play:
        yield "{}: {} classes of Google Play services, for example {}".format(where, len(play), min(play))
    manifest = apk.read("AndroidManifest.xml")
    if any(PLAY.encode(form) in manifest for form in ("utf-8", "utf-16-le")):
        yield "{}: the manifest names {}".format(where, PLAY)


def sdk_of(app):
    """The Android SDK that built the app. Flutter writes it into local.properties."""
    path = ROOT / "apps" / app / "android" / "local.properties"
    if path.is_file():
        found = re.search(r"^sdk\.dir=(.+)$", path.read_text(encoding="utf-8"), flags=re.M)
        if found:
            return Path(re.sub(r"\\(.)", r"\1", found.group(1).strip()))
    for name in ("ANDROID_HOME", "ANDROID_SDK_ROOT"):
        if os.environ.get(name):
            return Path(os.environ[name])
    sys.exit("apk_check.py: no Android SDK. Run python tools/ci.py apk first.")


def aapt2_of(app):
    """The newest aapt2 of the SDK that is not a preview."""
    tools = []
    for folder in (sdk_of(app) / "build-tools").glob("*"):
        if re.fullmatch(r"\d+(\.\d+)*", folder.name):
            tools += [(tuple(int(part) for part in folder.name.split(".")), path)
                      for path in (folder / "aapt2", folder / "aapt2.exe") if path.is_file()]
    if not tools:
        sys.exit("apk_check.py: the Android SDK has no build-tools with aapt2")
    return max(tools)[1]


def built(app, pattern):
    """The one file of a build."""
    found = list((ROOT / "apps" / app / "build" / "app").glob(pattern))
    if len(found) != 1:
        sys.exit("apk_check.py: apps/{} has {} files {}. Run python tools/ci.py apk first."
                 .format(app, len(found), pattern))
    return found[0]


def permissions_of(allowed, identifier, own):
    """The permissions of a test app are those of the app. One that the app declares for itself begins with its identifier."""
    return {own + name[len(identifier):] if name.startswith(identifier + ".") else name: reason for name, reason in allowed.items()}


def check_address(apk, address, where):
    """The address of the server is in the compiled code, and the one of an emulator is not used without it."""
    code = [entry for entry in apk.namelist() if entry.endswith("/libapp.so")]
    if not code:
        yield "{}: it has no compiled code, so it is no release".format(where)
    for entry in code:
        if address.encode("utf-8") not in apk.read(entry):
            yield "{}: {} does not know the address of the test environment".format(where, entry)


def main(arguments):
    is_test = arguments[:1] == ["test"] and len(arguments) == 2 and arguments[1].startswith("https://")
    if arguments and not is_test:
        sys.exit(__doc__)
    allowed = json.loads((ROOT / LIST).read_text(encoding="utf-8"))
    texts = {language: json.loads((ROOT / "packages/ui/lib/src/l10n/texts_{}.arb".format(language))
                                  .read_text(encoding="utf-8")) for language in ("ar", "en")}
    problems = []
    for app, key in NAMES.items():
        kind = "test app" if is_test else "debug APK"
        apk = built(app, "outputs/flutter-apk/app-{}.apk".format("release" if is_test else "debug"))
        badging = subprocess.run([str(aapt2_of(app)), "dump", "badging", str(apk)],
                                 stdout=subprocess.PIPE, check=True).stdout.decode("utf-8")
        own = IDENTIFIERS[app] + (TEST_IDENTIFIER if is_test else "")
        permissions = permissions_of(allowed[app], IDENTIFIERS[app], own)
        names = {language: texts[language][key] + (TEST_NAME[language] if is_test else "") for language in texts}
        problems += check_badging(badging.replace("\r\n", "\n"), permissions, names, "the {} of apps/{}".format(kind, app), own, is_test)
        with zipfile.ZipFile(apk) as archive:
            # A release has other names for its classes, so the debug APK answers this for both.
            if app in WITHOUT_PLAY and not is_test:
                problems += check_play_services(archive, "the debug APK of apps/" + app)
            if is_test:
                problems += check_address(archive, arguments[1], "the test app of apps/" + app)
        manifest = built(app, "intermediates/merged_manifests/release/*/AndroidManifest.xml")
        problems += check_manifest(manifest.read_text(encoding="utf-8"), permissions, SERVICES[app], "the release of apps/" + app)
    if problems:
        sys.exit("\n".join(["apk_check.py:"] + problems))
    if is_test:
        print("apk_check.py: both test apps have their identifier, names, icon and address, the permissions of the other "
              "build, and TLS alone")
    else:
        print("apk_check.py: identifiers, permissions, minSdk, names, backup, TLS and services of both apps are right, and "
              "the rider app has no Google Play services")


if __name__ == "__main__":
    main(sys.argv[1:])
