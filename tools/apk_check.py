#!/usr/bin/env python3
"""Checks what Android reads of the built apps.

Usage, from any folder, after `python tools/ci.py apk`:  python tools/apk_check.py

For each app it reads the debug APK with aapt2 of the Android SDK, and the manifest of the release
that Gradle wrote beside it:

  the permissions     exactly those of apps/permissions.json, where each one has its reason. One
                      that a package brings along fails here (R-08)
  minSdk              26, Android 8.0 (N-36)
  the name            the one that the app shows by itself, in Arabic and in English
  backup and copy     off
  the release         no connection without TLS, and no debugging
  the services        the driver app has one foreground service, of the type location. The rider app
                      has none (PLAN-09)

Standard library only, Python 3.8 or later, Windows and Linux.
"""

import json
import os
import re
import subprocess
import sys
import xml.etree.ElementTree as ElementTree
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
LIST = "apps/permissions.json"
MIN_SDK = "26"
ANDROID = "{http://schemas.android.com/apk/res/android}"
PERMISSIONS = ("uses-permission", "uses-permission-sdk-23")
# The key of the name in the ARB files.
NAMES = {"rider": "appOfRider", "driver": "appOfDriver"}
OFF = {"allowBackup": "false", "fullBackupContent": "false"}
# The type of each foreground service. Since version 14 Android starts none without a type.
SERVICES = {"rider": [], "driver": ["location"]}


def compare_permissions(found, allowed, where):
    """What is wrong with the permissions, as lines."""
    problems = ["{}: the permission {} is not in {}".format(where, name, LIST)
                for name in sorted(set(found) - set(allowed))]
    problems += ["{}: the permission {} of {} is not in the app".format(where, name, LIST)
                 for name in sorted(set(allowed) - set(found))]
    problems += ["{}: the permission {} has no reason".format(LIST, name)
                 for name, reason in sorted(allowed.items()) if not reason.strip()]
    return problems


def check_badging(text, allowed, names, where):
    """Checks the output of `aapt2 dump badging`. `names` has the name of the app per language."""
    found = re.findall(r"^(?:{}): name='([^']+)'".format("|".join(PERMISSIONS)), text, flags=re.M)
    problems = compare_permissions(found, allowed, where)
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


def main():
    allowed = json.loads((ROOT / LIST).read_text(encoding="utf-8"))
    texts = {language: json.loads((ROOT / "packages/ui/lib/src/l10n/texts_{}.arb".format(language))
                                  .read_text(encoding="utf-8")) for language in ("ar", "en")}
    problems = []
    for app, key in NAMES.items():
        apk = built(app, "outputs/flutter-apk/app-debug.apk")
        badging = subprocess.run([str(aapt2_of(app)), "dump", "badging", str(apk)],
                                 stdout=subprocess.PIPE, check=True).stdout.decode("utf-8")
        names = {language: texts[language][key] for language in texts}
        problems += check_badging(badging.replace("\r\n", "\n"), allowed[app], names,
                                  "the debug APK of apps/" + app)
        manifest = built(app, "intermediates/merged_manifests/release/*/AndroidManifest.xml")
        problems += check_manifest(manifest.read_text(encoding="utf-8"), allowed[app],
                                   SERVICES[app], "the release of apps/" + app)
    if problems:
        sys.exit("\n".join(["apk_check.py:"] + problems))
    print("apk_check.py: permissions, minSdk, names, backup, TLS and services of both apps are right")


if __name__ == "__main__":
    main()
